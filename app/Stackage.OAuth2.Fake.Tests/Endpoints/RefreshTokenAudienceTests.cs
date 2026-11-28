namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;

public class RefreshTokenAudienceTests
{
   [TestCase("Default")]
   [TestCase("Entra")]
   public async Task refreshed_access_token_audience_is_from_original_audience_parameter(string providerMode)
   {
      var httpClient = CreateHttpClient(providerMode);

      var tokenResponse = await GetTokenAsync(httpClient, scope: "offline_access api://valid-app-id/access_as_user", audience: "ArbitraryAudience");

      var refreshedTokenResponse = await RefreshTokenAsync(httpClient, tokenResponse.RefreshToken!);

      Assert.That(ReadAudiences(refreshedTokenResponse.AccessToken), Is.EqualTo(new[] { "ArbitraryAudience" }));
   }

   [Test]
   public async Task refreshed_access_token_has_no_audience_when_original_had_no_audience_parameter_in_default_mode()
   {
      var httpClient = CreateHttpClient("Default");

      var tokenResponse = await GetTokenAsync(httpClient, scope: "offline_access", audience: null);

      var refreshedTokenResponse = await RefreshTokenAsync(httpClient, tokenResponse.RefreshToken!);

      Assert.That(ReadAudiences(refreshedTokenResponse.AccessToken), Is.Empty);
   }

   private static HttpClient CreateHttpClient(string providerMode)
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.Settings = factory.Settings with { ProviderMode = providerMode };
      factory.ClientOptions.AllowAutoRedirect = false;

      return factory.CreateClient();
   }

   private static async Task<TokenResponse> GetTokenAsync(HttpClient httpClient, string scope, string? audience)
   {
      var authorizeQuery = new Dictionary<string, string?>
      {
         ["response_type"] = "code",
         ["client_id"] = "ValidClientId",
         ["redirect_uri"] = "http://valid-host/callback",
         ["scope"] = scope,
         ["audience"] = audience,
      };

      var authorizeResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/oauth2/authorize", authorizeQuery));

      var code = QueryHelpers.ParseQuery(authorizeResponse.Headers.Location!.Query)["code"].ToString();

      var httpResponse = await httpClient.PostAsync("/oauth2/token", new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["grant_type"] = "authorization_code",
         ["client_id"] = "ValidClientId",
         ["code"] = code,
      }));

      return await httpResponse.ParseAsync<TokenResponse>();
   }

   private static async Task<TokenResponse> RefreshTokenAsync(HttpClient httpClient, string refreshToken)
   {
      var httpResponse = await httpClient.PostAsync("/oauth2/token", new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["grant_type"] = "refresh_token",
         ["client_id"] = "ValidClientId",
         ["refresh_token"] = refreshToken,
      }));

      return await httpResponse.ParseAsync<TokenResponse>();
   }

   private static IEnumerable<string> ReadAudiences(string accessToken) =>
      ((JwtSecurityToken)new JwtSecurityTokenHandler().ReadToken(accessToken)).Audiences;

   private record TokenResponse(
      [property: JsonPropertyName("access_token")] string AccessToken,
      [property: JsonPropertyName("refresh_token")] string? RefreshToken);
}
