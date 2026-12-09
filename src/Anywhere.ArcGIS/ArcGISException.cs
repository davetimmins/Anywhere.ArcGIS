namespace Anywhere.ArcGIS
{
    using System;

    /// <summary>
    /// Represents an error that occurred while communicating with, or configuring access to,
    /// an ArcGIS Server or Portal.
    /// </summary>
    public class ArcGISException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ArcGISException"/> class.
        /// </summary>
        public ArcGISException()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ArcGISException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public ArcGISException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ArcGISException"/> class with a specified error message
        /// and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="innerException">The exception that is the cause of the current exception.</param>
        public ArcGISException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
