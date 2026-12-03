using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace NuciWeb.HTTP.IntegrationTests
{
    /// <summary>
    /// A minimal loopback HTTP/1.1 server used to exercise the production HTTP stack
    /// without external network dependencies.
    /// </summary>
    internal sealed class LoopbackHttpServer : IDisposable
    {
        private static readonly byte[] HeaderTerminator = [13, 10, 13, 10];
        private static readonly Dictionary<int, string> ReasonPhrases = new()
        {
            [200] = "OK",
            [201] = "Created",
            [202] = "Accepted",
            [204] = "No Content",
            [301] = "Moved Permanently",
            [302] = "Found",
            [304] = "Not Modified",
            [400] = "Bad Request",
            [401] = "Unauthorized",
            [403] = "Forbidden",
            [404] = "Not Found",
            [405] = "Method Not Allowed",
            [408] = "Request Timeout",
            [418] = "I'm a teapot",
            [422] = "Unprocessable Entity",
            [429] = "Too Many Requests",
            [500] = "Internal Server Error",
            [502] = "Bad Gateway",
            [503] = "Service Unavailable",
        };

        private readonly TcpListener listener;
        private readonly CancellationTokenSource cancellationTokenSource = new();
        private readonly List<Task> requestTasks = [];
        private readonly object requestLock = new();
        private readonly HttpStatusCode statusCode;
        private readonly string responseBody;
        private readonly TimeSpan responseDelay;
        private readonly string redirectLocation;
        private readonly Task acceptLoopTask;

        private string lastUserAgent = string.Empty;
        private string lastMethod = string.Empty;
        private string lastBody = string.Empty;
        private string lastPath = string.Empty;
        private string lastQuery = string.Empty;
        private string lastIntegrationHeader = string.Empty;
        private string lastContentType = string.Empty;
        private string lastProtocol = string.Empty;
        private int requestCount;

        internal LoopbackHttpServer(HttpStatusCode statusCode, string responseBody)
            : this(statusCode, responseBody, TimeSpan.Zero, string.Empty)
        {
        }

        internal LoopbackHttpServer(HttpStatusCode statusCode, string responseBody, string redirectLocation)
            : this(statusCode, responseBody, TimeSpan.Zero, redirectLocation)
        {
        }

        internal LoopbackHttpServer(HttpStatusCode statusCode, string responseBody, TimeSpan responseDelay)
            : this(statusCode, responseBody, responseDelay, string.Empty)
        {
        }

        private LoopbackHttpServer(
            HttpStatusCode statusCode,
            string responseBody,
            TimeSpan responseDelay,
            string redirectLocation)
        {
            this.statusCode = statusCode;
            this.responseBody = responseBody;
            this.responseDelay = responseDelay;
            this.redirectLocation = redirectLocation;

            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();

            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            Url = $"http://127.0.0.1:{port}";

            acceptLoopTask = AcceptLoopAsync();
        }

        internal string Url { get; }

        internal int RequestCount => Volatile.Read(ref requestCount);

        internal string LastUserAgent
        {
            get
            {
                lock (requestLock)
                {
                    return lastUserAgent;
                }
            }
        }

        internal string LastMethod
        {
            get
            {
                lock (requestLock)
                {
                    return lastMethod;
                }
            }
        }

        internal string LastBody
        {
            get
            {
                lock (requestLock)
                {
                    return lastBody;
                }
            }
        }

        internal string LastPath
        {
            get
            {
                lock (requestLock)
                {
                    return lastPath;
                }
            }
        }

        internal string LastQuery
        {
            get
            {
                lock (requestLock)
                {
                    return lastQuery;
                }
            }
        }

        internal string LastIntegrationHeader
        {
            get
            {
                lock (requestLock)
                {
                    return lastIntegrationHeader;
                }
            }
        }

        internal string LastContentType
        {
            get
            {
                lock (requestLock)
                {
                    return lastContentType;
                }
            }
        }

        internal string LastProtocol
        {
            get
            {
                lock (requestLock)
                {
                    return lastProtocol;
                }
            }
        }

        public void Dispose()
        {
            cancellationTokenSource.Cancel();
            listener.Stop();

            try
            {
                Task[] pendingTasks;

                lock (requestLock)
                {
                    pendingTasks = [.. requestTasks];
                }

                Task.WaitAll([acceptLoopTask, .. pendingTasks], TimeSpan.FromSeconds(2));
            }
            catch (AggregateException)
            {
                // Teardown races are expected when a client is cancelled mid-request.
            }

            cancellationTokenSource.Dispose();
        }

        private async Task AcceptLoopAsync()
        {
            while (!cancellationTokenSource.IsCancellationRequested)
            {
                TcpClient client;

                try
                {
                    client = await listener.AcceptTcpClientAsync(cancellationTokenSource.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException)
                {
                    return;
                }

                Task requestTask = HandleClientAsync(client, cancellationTokenSource.Token);

                lock (requestLock)
                {
                    requestTasks.Add(requestTask);
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
        {
            using (client)
            {
                NetworkStream stream = client.GetStream();
                byte[] requestBytes = await ReadUntilHeaderTerminatorAsync(stream, cancellationToken);
                string requestText = Encoding.UTF8.GetString(requestBytes);

                List<byte> bodyBytes = await ReadBodyAsync(stream, requestBytes, requestText, cancellationToken);
                string body = Encoding.UTF8.GetString([.. bodyBytes]);

                RecordRequest(requestText, body);

                if (responseDelay > TimeSpan.Zero)
                {
                    await Task.Delay(responseDelay, cancellationToken);
                }

                await WriteResponseAsync(stream, requestText, cancellationToken);
            }
        }

        private void RecordRequest(string requestText, string body)
        {
            string[] lines = requestText.Split("\r\n");

            if (lines.Length == 0)
            {
                return;
            }

            string[] requestLineParts = lines[0].Split(' ');

            if (requestLineParts.Length < 2)
            {
                return;
            }

            string method = requestLineParts[0];
            string target = requestLineParts[1];

            if (requestLineParts.Length >= 3)
            {
                lastProtocol = requestLineParts[2];
            }

            int queryIndex = target.IndexOf('?', StringComparison.Ordinal);

            if (queryIndex < 0)
            {
                lastPath = target;
                lastQuery = string.Empty;
            }
            else
            {
                lastPath = target.Substring(0, queryIndex);
                lastQuery = target.Substring(queryIndex + 1);
            }

            lastMethod = method;
            lastBody = body;

            foreach (string line in lines)
            {
                int colonIndex = line.IndexOf(':', StringComparison.Ordinal);

                if (colonIndex <= 0)
                {
                    continue;
                }

                string name = line.Substring(0, colonIndex).Trim();
                string value = line.Substring(colonIndex + 1).Trim();

                if (name.Equals("User-Agent", StringComparison.OrdinalIgnoreCase))
                {
                    lastUserAgent = value;
                }
                else if (name.Equals("X-Integration-Test", StringComparison.OrdinalIgnoreCase))
                {
                    lastIntegrationHeader = value;
                }
                else if (name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
                {
                    lastContentType = value;
                }
            }

            Interlocked.Increment(ref requestCount);
        }

        private static async Task<byte[]> ReadUntilHeaderTerminatorAsync(
            Stream stream,
            CancellationToken cancellationToken)
        {
            List<byte> buffer = [];
            byte[] singleByte = new byte[1];
            int matched = 0;

            while (matched < HeaderTerminator.Length)
            {
                int read = await stream.ReadAsync(singleByte.AsMemory(0, 1), cancellationToken);

                if (read == 0)
                {
                    break;
                }

                byte value = singleByte[0];
                buffer.Add(value);

                if (value == HeaderTerminator[matched])
                {
                    matched += 1;
                }
                else if (value == HeaderTerminator[0])
                {
                    matched = 1;
                }
                else
                {
                    matched = 0;
                }
            }

            return [.. buffer];
        }

        private static async Task<List<byte>> ReadBodyAsync(
            Stream stream,
            byte[] requestBytes,
            string requestText,
            CancellationToken cancellationToken)
        {
            List<byte> body = [];
            int contentLength = GetContentLength(requestText);
            int headerEndIndex = IndexOfHeaderTerminator(requestBytes);

            if (headerEndIndex >= 0)
            {
                int bodyStartIndex = headerEndIndex + HeaderTerminator.Length;

                for (int index = bodyStartIndex; index < requestBytes.Length; index++)
                {
                    body.Add(requestBytes[index]);
                }
            }

            byte[] chunk = new byte[8192];

            while (body.Count < contentLength)
            {
                int bytesToRead = contentLength - body.Count;

                if (bytesToRead > chunk.Length)
                {
                    bytesToRead = chunk.Length;
                }

                int read = await stream.ReadAsync(chunk.AsMemory(0, bytesToRead), cancellationToken);

                if (read == 0)
                {
                    break;
                }

                for (int index = 0; index < read; index++)
                {
                    body.Add(chunk[index]);
                }
            }

            return body;
        }

        private static int GetContentLength(string requestText)
        {
            foreach (string line in requestText.Split("\r\n"))
            {
                int colonIndex = line.IndexOf(':', StringComparison.Ordinal);

                if (colonIndex <= 0)
                {
                    continue;
                }

                string name = line.Substring(0, colonIndex).Trim();

                if (!name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string value = line.Substring(colonIndex + 1).Trim();

                if (int.TryParse(value, out int contentLength))
                {
                    return contentLength;
                }
            }

            return 0;
        }

        private static int IndexOfHeaderTerminator(byte[] requestBytes)
        {
            for (int index = 0; index <= requestBytes.Length - HeaderTerminator.Length; index++)
            {
                bool isMatch = true;

                for (int offset = 0; offset < HeaderTerminator.Length; offset++)
                {
                    if (requestBytes[index + offset] != HeaderTerminator[offset])
                    {
                        isMatch = false;
                        break;
                    }
                }

                if (isMatch)
                {
                    return index;
                }
            }

            return -1;
        }

        private async Task WriteResponseAsync(
            Stream stream,
            string requestText,
            CancellationToken cancellationToken)
        {
            bool isHeadRequest = requestText.StartsWith("HEAD ", StringComparison.Ordinal);
            byte[] bodyBytes = Encoding.UTF8.GetBytes(responseBody);

            StringBuilder headerBuilder = new();
            headerBuilder.Append("HTTP/1.1 ");
            headerBuilder.Append((int)statusCode);
            headerBuilder.Append(' ');
            headerBuilder.Append(GetReasonPhrase());
            headerBuilder.Append("\r\n");
            headerBuilder.Append("Content-Type: text/plain; charset=utf-8\r\n");
            headerBuilder.Append("Content-Length: ");
            headerBuilder.Append(bodyBytes.Length);
            headerBuilder.Append("\r\n");
            headerBuilder.Append("Connection: close\r\n");

            if (redirectLocation.Length > 0)
            {
                headerBuilder.Append("Location: ");
                headerBuilder.Append(redirectLocation);
                headerBuilder.Append("\r\n");
            }

            headerBuilder.Append("\r\n");

            byte[] headerBytes = Encoding.ASCII.GetBytes(headerBuilder.ToString());

            await stream.WriteAsync(headerBytes, cancellationToken);

            if (!isHeadRequest && bodyBytes.Length > 0)
            {
                await stream.WriteAsync(bodyBytes, cancellationToken);
            }

            await stream.FlushAsync(cancellationToken);
        }

        private string GetReasonPhrase()
        {
            int code = (int)statusCode;

            if (ReasonPhrases.TryGetValue(code, out string? phrase))
            {
                return phrase;
            }

            return "Unknown";
        }
    }
}