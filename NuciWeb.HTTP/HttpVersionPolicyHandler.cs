using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace NuciWeb.HTTP
{
    /// <summary>
    /// Applies the configured HTTP version and version policy to every outgoing request,
    /// including requests created manually rather than through the <see cref="HttpClient"/> shortcut methods.
    /// </summary>
    /// <remarks>
    /// Requests that leave the version and policy untouched are upgraded to the configured version
    /// with <see cref="HttpVersionPolicy.RequestVersionOrLower"/> semantics, so the preference is
    /// applied first and falls back to a lower version when the server cannot honour it.
    /// A request that explicitly specifies a higher version or a non-default policy keeps its own settings.
    /// </remarks>
    internal sealed class HttpVersionPolicyHandler : DelegatingHandler
    {
        private readonly Version defaultHttpVersion;

        /// <summary>
        /// Initialises a new instance of the <see cref="HttpVersionPolicyHandler"/> class.
        /// </summary>
        /// <param name="defaultHttpVersion">The HTTP version to prefer for requests that do not specify one explicitly.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="defaultHttpVersion"/> is <see langword="null"/>.</exception>
        internal HttpVersionPolicyHandler(Version defaultHttpVersion)
        {
            ArgumentNullException.ThrowIfNull(defaultHttpVersion);

            this.defaultHttpVersion = defaultHttpVersion;
        }

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            ApplyVersion(request);

            return base.SendAsync(request, cancellationToken);
        }

        /// <summary>
        /// Applies the configured version and fallback semantics to a request that retains the defaults.
        /// </summary>
        /// <param name="request">The outgoing request to adjust.</param>
        internal void ApplyVersion(HttpRequestMessage request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.Version > HttpVersion.Version11 ||
                request.VersionPolicy != HttpVersionPolicy.RequestVersionOrLower)
            {
                return;
            }

            request.Version = defaultHttpVersion;
            request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
        }
    }
}