namespace Anywhere.ArcGIS
{
    using System;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Operation;
    using Operation.Admin;

    /// <summary>
    /// ArcGIS Server token provider
    /// </summary>
    public class TokenProvider : ITokenProvider, IDisposable
    {
        HttpClient _httpClient;
        readonly bool _ownsHttpClient;
        protected GenerateToken TokenRequest;
        Token _token;
        PublicKeyResponse _publicKey;
        protected bool CanAccessPublicKeyEndpoint = true;
        readonly ILogger _logger;

        /// <summary>
        /// Create a token provider to authenticate against ArcGIS Server
        /// </summary>
        /// <param name="rootUrl">Made up of scheme://host:port/site</param>
        /// <param name="username">ArcGIS Server user name</param>
        /// <param name="password">ArcGIS Server user password</param>
        /// <param name="serializer">Used to (de)serialize requests and responses</param>
        /// <param name="referer">Referer url to use for the token generation</param>
        /// <param name="cryptoProvider">Used to encrypt the token request. If not set it will use the default from CryptoProviderFactory</param>
        /// <param name="httpClientFunc">Optional factory used to create the HTTP client for the request.</param>
        public TokenProvider(string rootUrl, string username, string password, ISerializer serializer = null, string referer = "", ICryptoProvider cryptoProvider = null, Func<HttpClient> httpClientFunc = null)
            : this((ILogger)null, rootUrl, username, password, serializer, referer, cryptoProvider, httpClientFunc)
        { }

        internal TokenProvider(ILogger logger, string rootUrl, string username, string password, ISerializer serializer = null, string referer = "", ICryptoProvider cryptoProvider = null, Func<HttpClient> httpClientFunc = null)
        {
            if (string.IsNullOrWhiteSpace(rootUrl))
            {
                throw new ArgumentNullException(nameof(rootUrl), "rootUrl is null.");
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentNullException(nameof(username), "username is null.");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentNullException(nameof(password), "password is null.");
            }

            Serializer = serializer ?? SerializerFactory.Get();

            RootUrl = rootUrl.AsRootUrl();
            CryptoProvider = cryptoProvider ?? CryptoProviderFactory.Get();
            var httpFunc = httpClientFunc ?? HttpClientFactory.Get;
            _ownsHttpClient = httpClientFunc == null;
            _httpClient = httpFunc();
            TokenRequest = new GenerateToken(username, password) { Referer = referer };
            UserName = username;

            _logger = logger ?? ArcGISLogging.For<TokenProvider>();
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

        public bool CancelPendingRequests { get; set; }

        public ICryptoProvider CryptoProvider { get; private set; }

        public string RootUrl { get; private set; }

        public string UserName { get; private set; }

        public ISerializer Serializer { get; private set; }

        void CheckRefererHeader()
        {
            if (_httpClient == null || string.IsNullOrWhiteSpace(TokenRequest.Referer)) return;

            bool validReferrerUrl = Uri.TryCreate(TokenRequest.Referer, UriKind.Absolute, out Uri referer);
            if (!validReferrerUrl)
            {
                throw new HttpRequestException(string.Format("Not a valid url for referrer: {0}", TokenRequest.Referer));
            }
            _httpClient.DefaultRequestHeaders.Referrer = referer;
        }

        //Token _token;
        /// <summary>
        /// Generates a token using the username and password set for this provider.
        /// </summary>
        /// <returns>The generated token or null if not applicable</returns>
        /// <remarks>This sets the Token property for the provider. It will be auto appended to
        /// any requests sent through the gateway used by this provider.</remarks>
        public async Task<Token> CheckGenerateToken(CancellationToken ct = default(CancellationToken))
        {
            if (TokenRequest == null)
            {
                return null;
            }

            if (_token != null && !_token.IsExpired)
            {
                return _token;
            }

            _token = null; // reset the Token
            _publicKey = null;

            CheckRefererHeader();

            var url = TokenRequest.BuildAbsoluteUrl(RootUrl).Split('?').FirstOrDefault();
            bool validUrl = Uri.TryCreate(url, UriKind.Absolute, out Uri uri);
            if (!validUrl)
            {
                throw new HttpRequestException(string.Format("Not a valid url: {0}", url));
            }
            _logger.LogDebug("Token request {Url}", uri.AbsoluteUri);

            if (CryptoProvider != null && _publicKey == null && CanAccessPublicKeyEndpoint)
            {
                var publicKey = new PublicKey();
                var encryptionInfoEndpoint = publicKey.BuildAbsoluteUrl(RootUrl) + PortalGatewayBase.AsRequestQueryString(Serializer, publicKey);
                _logger.LogDebug("Encrypted token request {Url}", encryptionInfoEndpoint);

                string publicKeyResultString = null;
                try
                {
                    if (CancelPendingRequests)
                    {
                        _httpClient.CancelPendingRequests();
                    }
                    using var response = await _httpClient.GetAsync(encryptionInfoEndpoint, ct).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();
                    publicKeyResultString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
                catch (TaskCanceledException tce)
                {
                    _logger.LogWarning(tce, "Token request cancelled (exception swallowed)");
                    return default(Token);
                }
                catch (HttpRequestException hex)
                {
                    _logger.LogWarning(hex, "Token request exception (exception swallowed)");
                    CanAccessPublicKeyEndpoint = false;
                }

                if (ct.IsCancellationRequested) return null;

                if (CanAccessPublicKeyEndpoint)
                {
                    _publicKey = Serializer.AsPortalResponse<PublicKeyResponse>(publicKeyResultString);
                    if (_publicKey.Error != null)
                    {
                        throw new InvalidOperationException(_publicKey.Error.ToString());
                    }

                    TokenRequest = CryptoProvider.Encrypt(TokenRequest, _publicKey.Exponent, _publicKey.Modulus);
                }
            }

            if (ct.IsCancellationRequested)
            {
                return null;
            }

            using var content = new FormUrlEncodedContent(Serializer.AsDictionary(TokenRequest));

            if (CancelPendingRequests)
            {
                _httpClient.CancelPendingRequests();
            }

            string resultString = string.Empty;
            try
            {
                _logger.LogDebug("Token request POST {Url}", uri);
                using var response = await _httpClient.PostAsync(uri, content, ct).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();

                resultString = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                _logger.LogDebug("Token response received for {Url}", uri);
            }
            catch (TaskCanceledException tce)
            {
                _logger.LogWarning(tce, "Token request cancelled (exception swallowed)");
                return default(Token);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Token request failed");
                return default(Token);
            }
            // TODO ; add verbose logging
            Token result = null;

            try
            {
                result = Serializer.AsPortalResponse<Token>(resultString);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "unable to deserialize token");
                return default(Token);
            }

            if (result?.Error != null)
            {
                throw new InvalidOperationException(result.Error.ToString());
            }

            if (!string.IsNullOrWhiteSpace(TokenRequest.Referer))
            {
                result.Referer = TokenRequest.Referer;
            }

            _token = result;
            return _token;
        }
    }
}
