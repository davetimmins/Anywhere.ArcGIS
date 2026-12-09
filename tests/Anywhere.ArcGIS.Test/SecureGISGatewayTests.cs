namespace ArcGIS.Test
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using Anywhere.ArcGIS;
    using Xunit;

    public class SecureGISGatewayTests
    {
        [Fact]
        public async Task TokenIsExpiredHasCorrectValue()
        {
            var expiry = DateTime.UtcNow.AddSeconds(1).ToUnixTime();
            var token = new Anywhere.ArcGIS.Operation.Token { Value = "blah", Expiry = expiry };

            Assert.NotNull(token);
            Assert.NotNull(token.Value);
            Assert.False(token.IsExpired);
            await Task.Delay(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            Assert.True(token.IsExpired);
        }

        [Fact(Skip = "Requires a configured ArcGIS Server")]
        public async Task CanStopAndStartService()
        {
            var gateway = new PortalGateway("", "", "");
            var folder = ""; // set this to only get a specific folder
            var site = await gateway.SiteReport(folder, TestContext.Current.CancellationToken);
            Assert.NotNull(site);
            var services = site.ServiceReports.Where(s => s.Type == "MapServer");
            Assert.NotNull(services);
            Assert.True(services.Any());
            foreach (var service in services)
            {
                var sd = service.AsServiceDescription();
                if (string.Equals("STARTED", service.Status.Actual, StringComparison.OrdinalIgnoreCase))
                {
                    var stoppedResult = await gateway.StopService(sd, TestContext.Current.CancellationToken);
                    Assert.NotNull(stoppedResult);
                    Assert.Null(stoppedResult.Error);
                    Assert.Equal("success", stoppedResult.Status);

                    var startedResult = await gateway.StartService(sd, TestContext.Current.CancellationToken);
                    Assert.NotNull(startedResult);
                    Assert.Null(startedResult.Error);
                    Assert.Equal("success", startedResult.Status);
                }
                else
                {
                    var startedResult = await gateway.StartService(sd, TestContext.Current.CancellationToken);
                    Assert.NotNull(startedResult);
                    Assert.Null(startedResult.Error);
                    Assert.Equal("success", startedResult.Status);

                    var stoppedResult = await gateway.StopService(sd, TestContext.Current.CancellationToken);
                    Assert.NotNull(stoppedResult);
                    Assert.Null(stoppedResult.Error);
                    Assert.Equal("success", stoppedResult.Status);
                }
            }
        }
    }
}
