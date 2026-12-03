using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using NUnit.Framework;

namespace NuciWeb.HTTP.IntegrationTests
{
    [TestFixture]
    public sealed class HttpClientCreatorIntegrationTests
    {
        [Test]
        public async Task GivenLocalHttpEndpoint_WhenSendingDefaultRequest_ThenResponseIsSuccessful()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "integration-response");
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0");

            using HttpResponseMessage response = await client.GetAsync(server.Url);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("integration-response"));
                Assert.That(server.RequestCount, Is.EqualTo(1));
                Assert.That(server.LastUserAgent, Is.EqualTo("IntegrationTests/1.0"));
            });
        }

        [Test]
        public async Task GivenLocalHttpEndpoint_WhenSendingManualRequest_ThenDefaultVersionPolicyApplies()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.NoContent, string.Empty);
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version20);
            using HttpRequestMessage request = new(HttpMethod.Get, server.Url);

            using HttpResponseMessage response = await client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(request.Version, Is.EqualTo(HttpVersion.Version20));
                Assert.That(request.VersionPolicy, Is.EqualTo(HttpVersionPolicy.RequestVersionOrLower));
                Assert.That(server.LastProtocol, Is.EqualTo("HTTP/1.1"));
            });
        }

        [Test]
        [TestCase(HttpStatusCode.OK)]
        [TestCase(HttpStatusCode.Accepted)]
        [TestCase(HttpStatusCode.NoContent)]
        [TestCase(HttpStatusCode.BadRequest)]
        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.InternalServerError)]
        public async Task GivenLocalHttpEndpoint_WhenSendingRequest_ThenOriginalStatusIsReturned(HttpStatusCode statusCode)
        {
            using LoopbackHttpServer server = new(statusCode, string.Empty);
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version11);

            using HttpResponseMessage response = await client.GetAsync(server.Url);

            Assert.That(response.StatusCode, Is.EqualTo(statusCode));
        }

        [Test]
        public async Task GivenLocalHttpEndpoint_WhenSendingPostRequest_ThenRequestBodyAndMethodArePreserved()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.Created, "created");
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version11);
            using StringContent content = new("payload");

            using HttpResponseMessage response = await client.PostAsync(server.Url, content);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
                Assert.That(server.LastMethod, Is.EqualTo(HttpMethod.Post.Method));
                Assert.That(server.LastBody, Is.EqualTo("payload"));
                Assert.That(server.LastContentType, Does.StartWith("text/plain"));
            });
        }

        [Test]
        public async Task GivenLocalHttpEndpoint_WhenSendingHeadRequest_ThenResponseContainsNoBody()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "ignored");
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version11);

            using HttpResponseMessage response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, server.Url));
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.Empty);
                Assert.That(server.LastMethod, Is.EqualTo(HttpMethod.Head.Method));
            });
        }

        [Test]
        public async Task GivenRedirectingLocalHttpEndpoint_WhenSendingRequest_ThenRedirectIsFollowed()
        {
            using LoopbackHttpServer target = new(HttpStatusCode.OK, "target");
            using LoopbackHttpServer redirect = new(HttpStatusCode.Redirect, string.Empty, target.Url);
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version11);

            using HttpResponseMessage response = await client.GetAsync(redirect.Url);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("target"));
                Assert.That(target.RequestCount, Is.EqualTo(1));
            });
        }

        [Test]
        public void GivenCancelledRequest_WhenSendingToSlowLocalEndpoint_ThenCancellationIsObserved()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "slow", TimeSpan.FromSeconds(5));
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version11);
            using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMilliseconds(50));

            Assert.ThrowsAsync<OperationCanceledException>(() =>
                client.GetAsync(server.Url, cancellationTokenSource.Token));
        }

        [Test]
        public async Task GivenLocalHttpEndpoint_WhenSendingRequestWithCustomHeader_ThenHeaderReachesServer()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "headers");
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version11);
            using HttpRequestMessage request = new(HttpMethod.Get, server.Url);
            request.Headers.Add("X-Integration-Test", "Astora");

            using HttpResponseMessage response = await client.SendAsync(request);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(server.LastIntegrationHeader, Is.EqualTo("Astora"));
            });
        }
    }
}
