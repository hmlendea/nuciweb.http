using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace NuciWeb.HTTP
{
    /// <summary>
    /// Creates <see cref="HttpClient"/> instances configured with a user-agent header.
    /// </summary>
    public static class HttpClientCreator
    {
        /// <summary>
        /// Gets the default HTTP version used by created clients.
        /// </summary>
        /// <remarks>
        /// The version applies to every request, including requests created manually with
        /// <see cref="HttpRequestMessage"/>: HTTP/2 is requested first and the request falls back
        /// to a lower version when the server cannot honour it. A request that explicitly specifies
        /// a higher version, or a policy other than <see cref="HttpVersionPolicy.RequestVersionOrLower"/>, supersedes this default.
        /// </remarks>
        public static Version DefaultHttpVersion => HttpVersion.Version20;

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using a dynamically retrieved user-agent value.
        /// </summary>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static async Task<HttpClient> CreateAsync()
        {
            string userAgent = await new UserAgentFetcher().GetUserAgent().ConfigureAwait(false);

            return Create(userAgent, DefaultHttpVersion);
        }

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using a user-agent value retrieved by the specified fetcher.
        /// </summary>
        /// <param name="uaFetcher">The user-agent fetcher used to retrieve the header value.</param>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static async Task<HttpClient> CreateAsync(IUserAgentFetcher uaFetcher)
        {
            string userAgent = await uaFetcher.GetUserAgent().ConfigureAwait(false);

            return Create(userAgent, DefaultHttpVersion);
        }

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using a dynamically retrieved user-agent value and the specified HTTP version.
        /// </summary>
        /// <param name="httpVersion">The HTTP version to request by default.</param>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static async Task<HttpClient> CreateAsync(Version httpVersion)
        {
            string userAgent = await new UserAgentFetcher().GetUserAgent().ConfigureAwait(false);

            return Create(userAgent, httpVersion);
        }

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using a user-agent provider and the specified HTTP version.
        /// </summary>
        /// <param name="uaFetcher">The user-agent fetcher used to retrieve the header value.</param>
        /// <param name="httpVersion">The HTTP version to request by default.</param>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static async Task<HttpClient> CreateAsync(
            IUserAgentFetcher uaFetcher,
            Version httpVersion)
        {
            string userAgent = await uaFetcher.GetUserAgent().ConfigureAwait(false);

            return Create(userAgent, httpVersion);
        }

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using the provided user-agent value.
        /// </summary>
        /// <param name="userAgent">The user-agent value to assign to the default request headers.</param>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static HttpClient Create(string userAgent)
            => Create(userAgent, DefaultHttpVersion);

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using the provided user-agent value and HTTP version.
        /// </summary>
        /// <param name="userAgent">The user-agent value to assign to the default request headers.</param>
        /// <param name="httpVersion">The HTTP version to prefer by default, falling back to a lower version when unavailable.</param>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static HttpClient Create(string userAgent, Version httpVersion)
        {
            ArgumentNullException.ThrowIfNull(httpVersion);

            HttpVersionPolicyHandler versionPolicyHandler = new(httpVersion)
            {
                InnerHandler = new HttpClientHandler()
            };

            HttpClient httpClient = new(versionPolicyHandler)
            {
                DefaultRequestVersion = httpVersion,
                DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower
            };

            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);

            return httpClient;
        }

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using a dynamically retrieved user-agent value.
        /// </summary>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static HttpClient Create()
            => CreateAsync()
                .ConfigureAwait(false)
                .GetAwaiter()
                .GetResult();

        /// <summary>
        /// Creates a new <see cref="HttpClient"/> instance using a dynamically retrieved user-agent value and the specified HTTP version.
        /// </summary>
        /// <param name="httpVersion">The HTTP version to request by default.</param>
        /// <returns>A configured <see cref="HttpClient"/> instance.</returns>
        public static HttpClient Create(Version httpVersion)
            => CreateAsync(httpVersion)
                .ConfigureAwait(false)
                .GetAwaiter()
                .GetResult();
    }
}
