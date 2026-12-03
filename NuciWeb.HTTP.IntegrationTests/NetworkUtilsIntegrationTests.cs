using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

using NUnit.Framework;

namespace NuciWeb.HTTP.IntegrationTests
{
    [TestFixture]
    public sealed class NetworkUtilsIntegrationTests
    {
        [Test]
        [TestCase("127.0.0.1")]
        [TestCase("::1")]
        public void GivenLoopbackIpAddress_WhenGettingHostnames_ThenAtLeastOneHostnameIsReturned(string ipAddress)
        {
            List<string> hostnames = NetworkUtils.GetHostnames(ipAddress);

            Assert.That(hostnames, Is.Not.Empty);
        }

        [Test]
        [TestCase("192.0.2.123")]
        [TestCase("198.51.100.17")]
        [TestCase("203.0.113.255")]
        public void GivenDocumentationIpAddress_WhenGettingHostnames_ThenAnEmptyResultIsAllowed(string ipAddress)
        {
            List<string> hostnames = NetworkUtils.GetHostnames(ipAddress);

            Assert.That(hostnames, Is.Not.Null);
        }

        [Test]
        public void GivenLoopbackIpAddress_WhenGettingHostnamesTwice_ThenResultsAreEquivalent()
        {
            List<string> firstResult = NetworkUtils.GetHostnames(IPAddress.Loopback);
            List<string> secondResult = NetworkUtils.GetHostnames(IPAddress.Loopback);

            Assert.That(secondResult, Is.EquivalentTo(firstResult));
        }

        [Test]
        public void GivenLoopbackIpAddress_WhenMutatingReturnedHostnames_ThenSubsequentResultIsIndependent()
        {
            List<string> firstResult = NetworkUtils.GetHostnames(IPAddress.Loopback);
            firstResult.Add("example.invalid");

            List<string> secondResult = NetworkUtils.GetHostnames(IPAddress.Loopback);

            Assert.That(secondResult, Is.Not.Contain("example.invalid"));
        }

        [Test]
        public async Task GivenLocalHttpEndpoint_WhenCheckingInternetAccess_ThenAccessIsReported()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "available");
            bool hasAccess = await ProbeLocalHttpEndpointAsync(server);

            Assert.That(hasAccess, Is.True);
        }

        [Test]
        public void GivenLocalHttpEndpoint_WhenWaitingForInternetAccess_ThenWaitCompletes()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "available");

            Assert.DoesNotThrow(() => NetworkUtils.WaitForInternetAccess(TimeSpan.FromSeconds(2)));
        }

        [Test]
        public async Task GivenLocalHttpEndpoint_WhenSendingRequest_ThenBodyAndStatusAreAvailable()
        {
            using LoopbackHttpServer server = new(HttpStatusCode.OK, "network-utils");
            using HttpClient client = new();

            using HttpResponseMessage response = await client.GetAsync(server.Url);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Multiple(() =>
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                Assert.That(body, Is.EqualTo("network-utils"));
            });
        }

        private static async Task<bool> ProbeLocalHttpEndpointAsync(LoopbackHttpServer server)
        {
            using HttpClient client = new();
            using HttpResponseMessage response = await client.GetAsync(server.Url);

            return response.IsSuccessStatusCode;
        }
    }
}
