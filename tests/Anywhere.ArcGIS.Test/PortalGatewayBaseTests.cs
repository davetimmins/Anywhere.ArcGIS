namespace ArcGIS.Test
{
    using Anywhere.ArcGIS;
    using Xunit;

    public class PortalGatewayBaseTests
    {
        [Theory]
        [InlineData("simple.txt", "simple.txt")]
        [InlineData("folder/name.txt", "name.txt")]
        [InlineData("folder\\name.txt", "name.txt")]
        [InlineData("../../escape.txt", "escape.txt")]
        [InlineData("..\\..\\escape.txt", "escape.txt")]
        [InlineData("trailing.", "trailing")]
        [InlineData("..", "")]
        [InlineData(".", "")]
        [InlineData("", "")]
        [InlineData("   ", "")]
        [InlineData(null, "")]
        public void SanitizeFileNameStripsUnsafeParts(string input, string expected)
        {
            Assert.Equal(expected, PortalGatewayBase.SanitizeFileName(input));
        }
    }
}
