namespace ArcGIS.Test
{
    using System.Net.Http;
    using Anywhere.ArcGIS;
    using Xunit;

    public class HttpClientOwnershipTests
    {
        [Fact]
        public void GatewayDoesNotDisposeCallerSuppliedHttpClient()
        {
            var client = new TrackingHttpClient();

            var gateway = new PortalGateway("http://example.test/arcgis/", httpClientFunc: () => client);
            gateway.Dispose();

            Assert.False(client.Disposed);
        }

        [Fact]
        public void TokenProviderDoesNotDisposeCallerSuppliedHttpClient()
        {
            var client = new TrackingHttpClient();

            var provider = new TokenProvider("http://example.test/arcgis/", "user", "password", httpClientFunc: () => client);
            provider.Dispose();

            Assert.False(client.Disposed);
        }

        [Fact]
        public void SharedCallerSuppliedHttpClientSurvivesMultipleDisposals()
        {
            var client = new TrackingHttpClient();

            var first = new PortalGateway("http://example.test/arcgis/", httpClientFunc: () => client);
            var second = new PortalGateway("http://example.test/arcgis/", httpClientFunc: () => client);
            first.Dispose();
            second.Dispose();

            Assert.False(client.Disposed);
        }

        [Fact]
        public void DefaultFactoryReturnsDistinctClientsOverSharedHandler()
        {
            var first = HttpClientFactory.Get();
            var second = HttpClientFactory.Get();

            Assert.NotSame(first, second);

            // Disposing one pooled client must not tear down the shared handler used by the other.
            first.Dispose();
            Assert.NotNull(second.DefaultRequestHeaders);
            second.Dispose();
        }

        private sealed class TrackingHttpClient : HttpClient
        {
            public bool Disposed { get; private set; }

            protected override void Dispose(bool disposing)
            {
                Disposed = true;
                base.Dispose(disposing);
            }
        }
    }
}
