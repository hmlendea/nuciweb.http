using System.Threading;
using System.Threading.Tasks;

namespace NuciWeb.HTTP.IntegrationTests
{
    /// <summary>
    /// A deterministic user-agent fetcher that returns a fixed value and counts invocations.
    /// </summary>
    internal sealed class FixedUserAgentFetcher : IUserAgentFetcher
    {
        private readonly string userAgent;
        private int invocationCount;

        internal int InvocationCount => Volatile.Read(ref invocationCount);

        internal FixedUserAgentFetcher(string userAgent)
            => this.userAgent = userAgent;

        public Task<string> GetUserAgent()
        {
            Interlocked.Increment(ref invocationCount);

            return Task.FromResult(userAgent);
        }
    }
}