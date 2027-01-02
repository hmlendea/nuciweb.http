using System;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;

using NUnit.Framework;

namespace NuciWeb.HTTP.IntegrationTests
{
    [TestFixture]
    public sealed class UserAgentFetcherIntegrationTests
    {
        private Func<Task<string>> originalFetchHtmlAsync = null!;

        [SetUp]
        public void SetUp()
            => originalFetchHtmlAsync = GetFetchHtmlAsync();

        [TearDown]
        public void TearDown()
            => SetFetchHtmlAsync(originalFetchHtmlAsync);

        [Test]
        public async Task GivenMatchingFirefoxMarkup_WhenGettingUserAgent_ThenLinuxFirefoxValueIsReturned()
        {
            string expectedUserAgent = "Mozilla/5.0 (X11; Linux x86_64; rv:151.0) Gecko/20100101 Firefox/151.0";
            SetFetchHtmlAsync(() => Task.FromResult($"<html><body>{expectedUserAgent}</body></html>"));

            UserAgentFetcher fetcher = new();
            string userAgent = await fetcher.GetUserAgent();

            Assert.That(userAgent, Is.EqualTo(expectedUserAgent));
        }

        [Test]
        [TestCase("")]
        [TestCase("<html>no match</html>")]
        [TestCase("Mozilla/5.0 (Windows NT 10.0; Win64; x64) Firefox/151.0")]
        public async Task GivenNonMatchingMarkup_WhenGettingUserAgent_ThenFallbackValueIsReturned(string html)
        {
            SetFetchHtmlAsync(() => Task.FromResult(html));

            UserAgentFetcher fetcher = new();
            string userAgent = await fetcher.GetUserAgent();

            Assert.That(
                userAgent,
                Is.EqualTo("Mozilla/5.0 (X11; Linux x86_64; rv:148.0) Gecko/20100101 Firefox/148.0"));
        }

        [Test]
        public async Task GivenMatchingMarkup_WhenGettingUserAgentTwice_ThenSourceIsReadOnce()
        {
            int invocationCount = 0;
            string expectedUserAgent = "Mozilla/5.0 (X11; Linux x86_64; rv:152.0) Gecko/20100101 Firefox/152.0";
            SetFetchHtmlAsync(() =>
            {
                invocationCount += 1;
                return Task.FromResult(expectedUserAgent);
            });

            UserAgentFetcher fetcher = new();
            string firstValue = await fetcher.GetUserAgent();
            string secondValue = await fetcher.GetUserAgent();

            Assert.Multiple(() =>
            {
                Assert.That(firstValue, Is.EqualTo(expectedUserAgent));
                Assert.That(secondValue, Is.EqualTo(expectedUserAgent));
                Assert.That(invocationCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GivenSourceFailure_WhenGettingUserAgent_ThenFallbackValueIsReturned()
        {
            SetFetchHtmlAsync(() => throw new HttpRequestException("Source unavailable."));

            UserAgentFetcher fetcher = new();
            string userAgent = await fetcher.GetUserAgent();

            Assert.That(
                userAgent,
                Is.EqualTo("Mozilla/5.0 (X11; Linux x86_64; rv:148.0) Gecko/20100101 Firefox/148.0"));
        }

        private static Func<Task<string>> GetFetchHtmlAsync()
        {
            FieldInfo fieldInfo = typeof(UserAgentFetcher).GetField("FetchHtmlAsync", BindingFlags.NonPublic | BindingFlags.Static)!;

            return (Func<Task<string>>)fieldInfo.GetValue(null)!;
        }

        private static void SetFetchHtmlAsync(Func<Task<string>> fetchHtmlAsync)
        {
            FieldInfo fieldInfo = typeof(UserAgentFetcher).GetField("FetchHtmlAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
            fieldInfo.SetValue(null, fetchHtmlAsync);
        }
    }
}
