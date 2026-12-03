using System;
using System.Threading.Tasks;

namespace NuciWeb.HTTP.IntegrationTests
{
    /// <summary>
    /// A user-agent fetcher that always fails, used to verify failure propagation.
    /// </summary>
    internal sealed class ThrowingUserAgentFetcher : IUserAgentFetcher
    {
        public Task<string> GetUserAgent()
            => throw new InvalidOperationException("Simulated user-agent retrieval failure.");
    }
}