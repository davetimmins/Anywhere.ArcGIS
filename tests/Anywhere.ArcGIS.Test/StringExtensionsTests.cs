namespace ArcGIS.Test
{
    using System;
    using Anywhere.ArcGIS;
    using Anywhere.ArcGIS.Common;
    using Xunit;

    public class StringExtensionsTests
    {
        [Theory]
        [InlineData(null, null)]
        [InlineData("", "")]
        [InlineData("   ", "   ")]
        [InlineData("hello world", "hello%20world")]
        [InlineData("a/b", "a%2Fb")]
        [InlineData("a?b=c&d", "a%3Fb%3Dc%26d")]
        public void UrlEncodeEscapesValuesButPassesThroughBlanks(string input, string expected)
        {
            Assert.Equal(expected, input.UrlEncode());
        }

        [Fact]
        public void UrlEncodeLeavesVeryLongValuesAlone()
        {
            var input = new string('a', 65521);

            Assert.Same(input, input.UrlEncode());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void HexToBytesReturnsNullForBlankInput(string input)
        {
            Assert.Null(input.HexToBytes());
        }

        [Fact]
        public void HexToBytesParsesEvenLengthInput()
        {
            Assert.Equal(new byte[] { 0xAB, 0xCD }, "AbCd".HexToBytes());
        }

        [Fact]
        public void HexToBytesLeftPadsOddLengthInput()
        {
            Assert.Equal(new byte[] { 0x01 }, "1".HexToBytes());
            Assert.Equal(new byte[] { 0x01, 0x23 }, "123".HexToBytes());
        }

        [Fact]
        public void BytesToHexFormatsLowercasePairs()
        {
            Assert.Equal("00ff0a", new byte[] { 0x00, 0xFF, 0x0A }.BytesToHex());
        }

        [Fact]
        public void BytesToHexReturnsEmptyForNull()
        {
            Assert.Equal(string.Empty, ((byte[])null).BytesToHex());
            Assert.Equal(string.Empty, new byte[0].BytesToHex());
        }

        [Fact]
        public void HexAndByteConversionsRoundTrip()
        {
            var bytes = new byte[] { 0x00, 0x12, 0xAB, 0xFF };

            Assert.Equal(bytes, bytes.BytesToHex().HexToBytes());
        }

        [Theory]
        [InlineData("http://example.test/arcgis/rest/services", "http://example.test/arcgis/")]
        [InlineData("http://example.test/arcgis/rest/services/", "http://example.test/arcgis/")]
        [InlineData("http://example.test/arcgis/rest/admin/services", "http://example.test/arcgis/")]
        [InlineData("http://example.test/arcgis/admin", "http://example.test/arcgis/")]
        [InlineData("http://example.test/arcgis/tokens/generateToken", "http://example.test/arcgis/")]
        [InlineData("http://example.test/arcgis", "http://example.test/arcgis/")]
        [InlineData("http://example.test/arcgis/", "http://example.test/arcgis/")]
        [InlineData("HTTPS://Example.Test/ArcGIS/REST/SERVICES", "HTTPS://Example.Test/ArcGIS/")]
        public void AsRootUrlStripsResourceSuffixes(string input, string expected)
        {
            Assert.Equal(expected, input.AsRootUrl());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AsRootUrlRejectsBlankInput(string input)
        {
            Assert.Throws<ArgumentNullException>(() => input.AsRootUrl());
        }

        [Fact]
        public void AsEndpointBuildsAServerEndpoint()
        {
            var endpoint = "rest/services/Example/MapServer".AsEndpoint();

            Assert.IsType<ArcGISServerEndpoint>(endpoint);
            Assert.Equal("rest/services/Example/MapServer", endpoint.RelativeUrl);
        }

        [Fact]
        public void AsAdminEndpointBuildsAnAdminEndpoint()
        {
            var endpoint = "admin/services/Example/MapServer".AsAdminEndpoint();

            Assert.IsType<ArcGISServerAdminEndpoint>(endpoint);
            Assert.Equal("admin/services/Example/MapServer", endpoint.RelativeUrl);
        }

        [Fact]
        public void AsArcGISOnlineEndpointBuildsAPortalEndpoint()
        {
            var endpoint = "sharing/rest/content/users".AsArcGISOnlineEndpoint();

            Assert.IsType<ArcGISOnlineEndpoint>(endpoint);
            Assert.Equal("sharing/rest/content/users", endpoint.RelativeUrl);
        }

        [Fact]
        public void AsAbsoluteEndpointKeepsTheUrlUnchanged()
        {
            var endpoint = "http://example.test/resource".AsAbsoluteEndpoint();

            Assert.IsType<AbsoluteEndpoint>(endpoint);
            Assert.Equal("http://example.test/resource", endpoint.RelativeUrl);
            Assert.Equal("http://example.test/resource", endpoint.BuildAbsoluteUrl("ignored"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AsEndpointRejectsBlankInput(string input)
        {
            Assert.Throws<ArgumentNullException>(() => input.AsEndpoint());
        }
    }
}
