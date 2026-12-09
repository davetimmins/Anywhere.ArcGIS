namespace Anywhere.ArcGIS.Test.Integration
{
    using System;
    using System.Net;
    using System.Net.Http;
    using Serilog;
    using Xunit;

    public class IntegrationTestFixture : IDisposable
    {
        public static TestRetryPolicy TestPolicy { get; private set; }
        IDisposable _logCapture;

        static IntegrationTestFixture()
        {
            // The integration tests target some older/self-signed ArcGIS servers. This legacy switch only
            // affects the obsolete WebRequest stack on modern .NET; retained for older runtimes the suite
            // may still be run on. SYSLIB0014 is suppressed locally rather than project-wide.
#pragma warning disable SYSLIB0014
            ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
#pragma warning restore SYSLIB0014

            TestPolicy = new TestRetryPolicy(
                3,
                new[]
                {
                    TimeSpan.FromSeconds(2),
                    TimeSpan.FromSeconds(4),
                    TimeSpan.FromSeconds(8)
                });

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Verbose()
                .WriteTo.XunitTestOutput()
                .CreateLogger();
        }

        public void SetTestOutputHelper(ITestOutputHelper output)
        {
            _logCapture = XUnitTestOutputSink.Capture(output);
        }

        public void Dispose()
        {
            _logCapture.Dispose();
        }
    }
}
