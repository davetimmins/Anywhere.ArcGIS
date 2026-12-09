namespace Anywhere.ArcGIS
{
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// Configures the logging used by the library.
    /// </summary>
    /// <remarks>
    /// The library has no hard dependency on a specific logging framework. By default it writes to
    /// <see cref="NullLoggerFactory.Instance"/>; set <see cref="LoggerFactory"/> to a framework-backed
    /// factory (for example Serilog, NLog or the Microsoft.Extensions.Logging console provider) to capture logs.
    /// </remarks>
    public static class ArcGISLogging
    {
        static ILoggerFactory _loggerFactory = NullLoggerFactory.Instance;

        /// <summary>
        /// Gets or sets the <see cref="ILoggerFactory"/> used to create loggers for the library.
        /// Defaults to <see cref="NullLoggerFactory.Instance"/> when no framework is configured.
        /// </summary>
        public static ILoggerFactory LoggerFactory
        {
            get { return _loggerFactory; }
            set { _loggerFactory = value ?? NullLoggerFactory.Instance; }
        }

        internal static ILogger<T> For<T>()
        {
            return LoggerFactory.CreateLogger<T>();
        }
    }
}
