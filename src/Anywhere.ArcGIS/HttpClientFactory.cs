using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace Anywhere.ArcGIS
{
    /// <summary>
    /// Creates the <see cref="HttpClient"/> instances used by the gateways and token providers.
    /// </summary>
    /// <remarks>
    /// The default and Windows-integrated factories reuse a single process-wide
    /// <see cref="HttpClientHandler"/> and hand out cheap, disposable <see cref="HttpClient"/>
    /// wrappers over it (the same pooling strategy used by <c>IHttpClientFactory</c>). This avoids
    /// creating a new connection pool per gateway, which previously risked socket exhaustion.
    /// <para>
    /// To use your own client (including one from <c>IHttpClientFactory</c>) prefer passing
    /// <c>httpClientFunc</c> to the gateway/provider constructors, e.g.
    /// <c>httpClientFunc: () => serviceProvider.GetRequiredService&lt;IHttpClientFactory&gt;().CreateClient("arcgis")</c>.
    /// A client supplied this way is owned by the caller and is never disposed by this library.
    /// </para>
    /// </remarks>
    public static class HttpClientFactory
    {
        private static readonly HttpClientHandler SharedHandler = CreateHandler();
        private static readonly HttpClientHandler SharedWindowsIntegratedHandler = CreateWindowsIntegratedHandler();

        public static Func<HttpClient> Get { get; set; }

        public static Func<IWebProxy, HttpClient> GetSecureProxyConnection { get; set; }

        public static Func<HttpClient> GetWindowsIntegrated { get; set; }

        public static Func<string, string, string, HttpClient> GetWindowsNamedUser { get; set; }

        static HttpClientFactory()
        {
            // The handler is shared and lives for the lifetime of the process, so disposing the
            // returned client (which happens when a gateway is disposed) does not tear it down.
            Get = (() => CreateClient(SharedHandler, disposeHandler: false));

            GetWindowsIntegrated = (() => CreateClient(SharedWindowsIntegratedHandler, disposeHandler: false));

            // Proxy and named-user credentials vary per call, so these keep their own handlers.
            GetSecureProxyConnection = (IWebProxy wp) =>
            {
#pragma warning disable IDISP001 // handler ownership is transferred to the returned client (disposeHandler: true)
                var httpClientHandler = CreateHandler();
                if (wp != null)
                {
                    httpClientHandler.Proxy = wp;
                    httpClientHandler.PreAuthenticate = true;
                    httpClientHandler.UseDefaultCredentials = false;
                }

                return CreateClient(httpClientHandler, disposeHandler: true);
#pragma warning restore IDISP001
            };

            GetWindowsNamedUser = ((username, password, domain) =>
            {
#pragma warning disable IDISP001 // handler ownership is transferred to the returned client (disposeHandler: true)
                var httpClientHandler = CreateHandler();
                httpClientHandler.PreAuthenticate = true;
                httpClientHandler.UseDefaultCredentials = false;

                // check for domain in username
                httpClientHandler.Credentials = string.IsNullOrWhiteSpace(domain)
                    ? new NetworkCredential(username, password)
                    : new NetworkCredential(username, password, domain);

                return CreateClient(httpClientHandler, disposeHandler: true);
#pragma warning restore IDISP001
            });
        }

        private static HttpClientHandler CreateHandler()
        {
            var httpClientHandler = new HttpClientHandler();
            if (httpClientHandler.SupportsAutomaticDecompression)
            {
                httpClientHandler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            }

            if (httpClientHandler.SupportsProxy)
            {
                httpClientHandler.UseProxy = true;
            }

            if (httpClientHandler.SupportsRedirectConfiguration)
            {
                httpClientHandler.AllowAutoRedirect = true;
            }

            httpClientHandler.PreAuthenticate = true;
            return httpClientHandler;
        }

        private static HttpClientHandler CreateWindowsIntegratedHandler()
        {
            var httpClientHandler = CreateHandler();

            // TODO : check this works httpClientHandler.UseDefaultCredentials = true; is the current context which
            // would be the app pool user
            httpClientHandler.Credentials = CredentialCache.DefaultNetworkCredentials;
            return httpClientHandler;
        }

        private static HttpClient CreateClient(HttpMessageHandler handler, bool disposeHandler)
        {
            var httpClient = new HttpClient(handler, disposeHandler);
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/jsonp"));
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
            return httpClient;
        }
    }
}
