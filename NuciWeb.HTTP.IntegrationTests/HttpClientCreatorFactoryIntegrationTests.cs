using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

using NUnit.Framework;

namespace NuciWeb.HTTP.IntegrationTests
{
    [TestFixture]
    public sealed class HttpClientCreatorFactoryIntegrationTests
    {
        [Test]
        public async Task GivenFixedUserAgentFetcher_WhenCreatingClientAsync_ThenFetchedValueIsUsedOnce()
        {
            FixedUserAgentFetcher fetcher = new("Mozilla/5.0 (X11; Linux x86_64) Firefox/151.0");

            using HttpClient client = await HttpClientCreator.CreateAsync(fetcher, HttpVersion.Version11);

            Assert.Multiple(() =>
            {
                Assert.That(client.DefaultRequestHeaders.UserAgent.ToString(), Is.EqualTo("Mozilla/5.0 (X11; Linux x86_64) Firefox/151.0"));
                Assert.That(client.DefaultRequestVersion, Is.EqualTo(HttpVersion.Version11));
                Assert.That(fetcher.InvocationCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GivenFixedUserAgentFetcher_WhenSendingRequest_ThenFetchedHeaderReachesServer()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "factory");
            FixedUserAgentFetcher fetcher = new("IntegrationFetcher/8.0");
            using HttpClient client = await HttpClientCreator.CreateAsync(fetcher);

            using HttpResponseMessage response = await client.GetAsync(server.Url);

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(server.LastUserAgent, Is.EqualTo("IntegrationFetcher/8.0"));
                Assert.That(fetcher.InvocationCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GivenThrowingUserAgentFetcher_WhenCreatingClientAsync_ThenFailureIsPropagated()
        {
            ThrowingUserAgentFetcher fetcher = new();

            InvalidOperationException? exception = await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await HttpClientCreator.CreateAsync(fetcher));

            Assert.That(exception!.Message, Is.EqualTo("Simulated user-agent retrieval failure."));
        }

        [Test]
        public void GivenNullHttpVersion_WhenCreatingClient_ThenArgumentNullExceptionIsThrown()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => HttpClientCreator.Create("IntegrationTests/1.0", null!))!;

            Assert.That(exception.ParamName, Is.EqualTo("httpVersion"));
        }

        [Test]
        public void GivenExplicitHttpVersion_WhenCreatingClient_ThenDefaultRequestVersionMatches()
        {
            using HttpClient client = HttpClientCreator.Create("IntegrationTests/1.0", HttpVersion.Version11);

            Assert.That(client.DefaultRequestVersion, Is.EqualTo(HttpVersion.Version11));
        }
    }
}
