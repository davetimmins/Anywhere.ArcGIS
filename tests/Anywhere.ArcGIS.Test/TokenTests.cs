namespace ArcGIS.Test
{
    using System;
    using Anywhere.ArcGIS;
    using Anywhere.ArcGIS.Operation;
    using Xunit;

    public class TokenTests
    {
        [Fact]
        public void TokenWithoutValueIsNotExpired()
        {
            Assert.False(new Token().IsExpired);
        }

        [Fact]
        public void TokenWithZeroExpiryIsNotExpired()
        {
            Assert.False(new Token { Value = "abc" }.IsExpired);
        }

        [Fact]
        public void TokenWithPastExpiryIsExpired()
        {
            var token = new Token
            {
                Value = "abc",
                Expiry = DateTime.UtcNow.AddMinutes(-5).ToUnixTime()
            };

            Assert.True(token.IsExpired);
        }

        [Fact]
        public void TokenWithFutureExpiryIsNotExpired()
        {
            var token = new Token
            {
                Value = "abc",
                Expiry = DateTime.UtcNow.AddMinutes(5).ToUnixTime()
            };

            Assert.False(token.IsExpired);
        }

        [Fact]
        public void ExpiresAtFallsBackToNowWhenThereIsNoToken()
        {
            var expiresAt = new Token().ExpiresAt;

            Assert.True(Math.Abs((expiresAt - DateTime.Now).TotalSeconds) < 5);
        }

        [Fact]
        public void ExpiresAtConvertsTheExpiryToLocalTime()
        {
            var expiry = DateTime.UtcNow.AddMinutes(10).ToUnixTime();
            var token = new Token { Value = "abc", Expiry = expiry };

            Assert.Equal(expiry.FromUnixTime().ToLocalTime(), token.ExpiresAt);
        }

        [Fact]
        public void OAuthTokenConvertsToTokenWithAbsoluteSslExpiry()
        {
            var before = DateTime.UtcNow.AddSeconds(3600);

            var token = new OAuthToken { Value = "abc", Expiry = 3600 }.AsToken();

            var after = DateTime.UtcNow.AddSeconds(3600);

            Assert.True(token.AlwaysUseSsl);
            Assert.Equal("abc", token.Value);
            Assert.InRange(token.Expiry.FromUnixTime(), before.AddSeconds(-2), after.AddSeconds(2));
        }

        [Fact]
        public void OAuthTokenConversionCarriesTheError()
        {
            var error = new ArcGISErrorDetail { Code = 400, Message = "nope" };
            var token = new OAuthToken { Value = "abc", Expiry = 10, Error = error }.AsToken();

            Assert.Same(error, token.Error);
        }

        [Fact]
        public void ArcGISErrorDetailFormatsItself()
        {
            var detail = new ArcGISErrorDetail
            {
                Code = 400,
                Message = "Bad request",
                Description = "desc",
                Details = "x"
            };

            Assert.Equal("Code 400: Bad request.desc\nx", detail.ToString());
        }
    }
}
