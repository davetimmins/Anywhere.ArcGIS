namespace Anywhere.ArcGIS
{
    using System;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Anywhere.ArcGIS.Operation;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// ArcGIS Server token provider for a federated server
    /// </summary>
    public class FederatedTokenProvider : ITokenProvider, IDisposable
    {
        HttpClient _httpClient;
        readonly bool _ownsHttpClient;
        protected readonly GenerateFederatedToken TokenRequest;
        Token _token;
        readonly ILogger _logger;

        /// <summary>
        /// Create a token provider to authenticate against an ArcGIS Server that is federated
        /// </summary>
        /// <param name="tokenProvider"></param>
        /// <param name="rootUrl"></param>
        /// <param name="serverUrl"></param>
        /// <param name="serializer">Used to (de)serialize requests and responses</param>
        /// <param name="referer">Referer url to use for the token generation. For federated servers this will be the portal rootUrl</param>
        /// <param name="httpClientFunc">Optional factory used to create the HTTP client for the request.</param>
        public FederatedTokenProvider(ITokenProvider tokenProvider, string rootUrl, string serverUrl, ISerializer serializer = null, string referer = null, Func<HttpClient> httpClientFunc = null)
            : this((ILogger)null, tokenProvider, rootUrl, serverUrl, serializer, referer, httpClientFunc)
        { }

        internal FederatedTokenProvider(ILogger logger, ITokenProvider tokenProvider, string rootUrl, string serverUrl, ISerializer serializer = null, string referer = null, Func<HttpClient> httpClientFunc = null)
        {
            if (tokenProvider == null)
            {
                throw new ArgumentNullException(nameof(tokenProvider));
            }

            if (string.IsNullOrWhiteSpace(rootUrl))
            {
                throw new ArgumentNullException(nameof(rootUrl), "rootUrl is null.");
            }

            if (string.IsNullOrWhiteSpace(serverUrl))
            {
                throw new ArgumentNullException(nameof(serverUrl), "serverUrl is null.");
            }

            Serializer = serializer ?? SerializerFactory.Get();

            RootUrl = rootUrl.AsRootUrl();
            var httpFunc = httpClientFunc ?? HttpClientFactory.Get;
            _ownsHttpClient = httpClientFunc == null;
            _httpClient = httpFunc();
            TokenRequest = new GenerateFederatedToken(serverUrl, tokenProvider) { Referer = referer };

            _logger = logger ?? ArcGISLogging.For<FederatedTokenProvider>();
            _logger.LogDebug("Created new token provider for {RootUrl}", RootUrl);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_httpClient != null)
                {
                    // Only dispose clients this library created; caller-supplied clients are
                    // owned by the caller and may be shared across gateways.
                    if (_ownsHttpClient)
                    {
                        _httpClient.Dispose();
                    }
                    _httpClient = null;
                }
                _token = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);
        }

        public ISerializer Serializer { get; private set; }

        public ICryptoProvider CryptoProvider { get { return null; } }

        public bool CancelPendingRequests { get; set; }

        public string RootUrl { get; private set; }

        public string UserName { get { return null; } }

        public async Task<Token> CheckGenerateToken(CancellationToken ct)
        {
            if (TokenRequest == null) return null;

            if (_token != null && !_token.IsExpired) return _token;

            _token = null; // reset the Token

            TokenRequest.FederatedToken = await TokenRequest.TokenProvider.CheckGenerateToken(ct).ConfigureAwait(false);

            using var content = new FormUrlEncodedContent(Serializer.AsDictionary(TokenRequest));

            if (CancelPendingRequests)
            {
                _httpClient.CancelPendingRequests();
            }

            var url = TokenRequest.BuildAbsoluteUrl(RootUrl).Split('?').FirstOrDefault();
            bool validUrl = Uri.TryCreate(url, UriKind.Absolute, out Uri uri);
            if (!validUrl)
            {
                throw new HttpRequestException(string.Format("Not a valid url: {0}", url));
            }
            _logger.LogDebug("Token request {Url}", uri.AbsoluteUri);

            string resultString = string.Empty;
            try
            {
                using var response = await _httpClient.PostAsync(url, content, ct).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();

                resultString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
            catch (TaskCanceledException tce)
            {
                _logger.LogWarning(tce, "Token request cancelled (exception swallowed)");
                return default(Token);
            }

            var result = Serializer.AsPortalResponse<Token>(resultString);

            if (result.Error != null)
            {
                throw new InvalidOperationException(result.Error.ToString());
            }

            _token = result;
            return _token;
        }
    }
}
