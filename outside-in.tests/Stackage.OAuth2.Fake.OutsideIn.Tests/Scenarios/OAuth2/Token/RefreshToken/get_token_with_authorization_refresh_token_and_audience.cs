namespace Stackage.OAuth2.Fake.OutsideIn.Tests.Scenarios.OAuth2.Token.RefreshToken;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;
using Stackage.OAuth2.Fake.OutsideIn.Tests.Model;

// ReSharper disable once InconsistentNaming
public class get_token_with_authorization_refresh_token_and_audience
{
   private HttpResponseMessage? _httpResponse;

   [OneTimeSetUp]
   public async Task setup_before_all_tests()
   {
      using var handler = new HttpClientHandler();
      handler.AllowAutoRedirect = false;

      var httpClient = new HttpClient(handler);
      httpClient.BaseAddress = new Uri(Configuration.AppUrl);

      var openIdConfigurationResponse = await httpClient.GetWellKnownOpenIdConfigurationAsync();

      var authorizationResponse = await httpClient.StartAuthorizationAsync(
         openIdConfigurationResponse,
         clientId: "ArbitraryClientId",
         scopes: ["offline_access"],
         audience: "ArbitraryAudience");

      var tokenResponse = await httpClient.ExchangeAuthorizationCodeAsync(
         openIdConfigurationResponse,
         authorizationResponse.Code,
         clientId: "ArbitraryClientId");

      var content = new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["client_id"] = "ArbitraryClientId",
         ["grant_type"] = "refresh_token",
         ["refresh_token"] = tokenResponse.RefreshToken ?? string.Empty,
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
   public async Task response_content_should_contain_access_token_with_audience_of_original_authorization()
   {
      var tokenResponse = await _httpResponse!.ParseAsync<TokenResponse>();

      var jwtSecurityToken = tokenResponse.ParseAccessTokenAsJwtSecurityToken();

      Assert.That(jwtSecurityToken.Audiences, Is.EqualTo(new[] { "ArbitraryAudience" }));
   }
}
