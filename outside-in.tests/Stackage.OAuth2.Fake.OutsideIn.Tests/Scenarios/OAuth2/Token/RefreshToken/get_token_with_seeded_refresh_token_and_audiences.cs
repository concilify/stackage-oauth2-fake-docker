namespace Stackage.OAuth2.Fake.OutsideIn.Tests.Scenarios.OAuth2.Token.RefreshToken;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;
using Stackage.OAuth2.Fake.OutsideIn.Tests.Model;

// ReSharper disable once InconsistentNaming
public class get_token_with_seeded_refresh_token_and_audiences
{
   private HttpResponseMessage? _httpResponse;

   [OneTimeSetUp]
   public async Task setup_before_all_tests()
   {
      using var httpClient = new HttpClient();
      httpClient.BaseAddress = new Uri(Configuration.AppUrl);

      var openIdConfigurationResponse = await httpClient.GetWellKnownOpenIdConfigurationAsync();

      var refreshToken = Guid.NewGuid().ToString();

      await httpClient.SeedRefreshTokenAsync(
         refreshToken: refreshToken,
         scopes: ["offline_access"],
         clientId: "ArbitraryClientId",
         audiences: ["ArbitraryAudienceA", "ArbitraryAudienceB"]);

      var content = new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["client_id"] = "ArbitraryClientId",
         ["grant_type"] = "refresh_token",
         ["refresh_token"] = refreshToken,
      });

      _httpResponse = await httpClient.PostAsync(
         openIdConfigurationResponse.TokenEndpoint,
         content);
   }

   [Test]
   public void response_status_should_be_okay()
   {
      Assert.That(_httpResponse?.StatusCode, Is.EqualTo(HttpStatusCode.OK));
   }

   [Test]
   public async Task response_content_should_contain_access_token_with_seeded_audiences()
   {
      var tokenResponse = await _httpResponse!.ParseAsync<TokenResponse>();

      var jwtSecurityToken = tokenResponse.ParseAccessTokenAsJwtSecurityToken();

      Assert.That(jwtSecurityToken.Audiences, Is.EqualTo(new[] { "ArbitraryAudienceA", "ArbitraryAudienceB" }));
   }
}
