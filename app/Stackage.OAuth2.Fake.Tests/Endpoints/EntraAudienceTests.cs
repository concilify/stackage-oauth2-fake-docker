namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;

// Exercises the authorization code flow as used by MSAL, which requests resource scopes but never sends an audience parameter.
public class EntraAudienceTests
{
   [Test]
   public async Task access_token_audience_is_derived_from_resource_scope_in_entra_mode()
   {
      var httpClient = CreateHttpClient(providerMode: "Entra");

      var tokenResponse = await GetTokenAsync(httpClient, scope: "openid profile api://arbitrary-app-id/access_as_user", audience: null);

      Assert.That(ReadAudiences(tokenResponse.AccessToken), Is.EqualTo(new[] { "api://arbitrary-app-id" }));
   }

   [Test]
   public async Task access_token_audience_is_from_audience_parameter_instead_of_resource_scope_in_entra_mode()
   {
      var httpClient = CreateHttpClient(providerMode: "Entra");

      var tokenResponse = await GetTokenAsync(httpClient, scope: "openid api://valid-app-id/access_as_user", audience: "ArbitraryAudience");

      Assert.That(ReadAudiences(tokenResponse.AccessToken), Is.EqualTo(new[] { "ArbitraryAudience" }));
   }

   [Test]
   public async Task access_token_audience_is_not_derived_from_resource_scope_in_default_mode()
   {
      var httpClient = CreateHttpClient(providerMode: "Default");

      var tokenResponse = await GetTokenAsync(httpClient, scope: "openid api://valid-app-id/access_as_user", audience: null);

      Assert.That(ReadAudiences(tokenResponse.AccessToken), Is.Empty);
   }

   [Test]
   public async Task refreshed_access_token_audience_is_derived_from_resource_scope_in_entra_mode()
   {
      var httpClient = CreateHttpClient(providerMode: "Entra");

      var tokenResponse = await GetTokenAsync(httpClient, scope: "openid offline_access api://arbitrary-app-id/access_as_user", audience: null);

      var httpResponse = await httpClient.PostAsync("/oauth2/token", new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["grant_type"] = "refresh_token",
         ["client_id"] = "ValidClientId",
         ["refresh_token"] = tokenResponse.RefreshToken!,
      }));

      var refreshedTokenResponse = await httpResponse.ParseAsync<TokenResponse>();

      Assert.That(ReadAudiences(refreshedTokenResponse.AccessToken), Is.EqualTo(new[] { "api://arbitrary-app-id" }));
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
         ["nonce"] = "valid-nonce",
         ["audience"] = audience,
      };

      var authorizeResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/oauth2/authorize", authorizeQuery));

      var code = QueryHelpers.ParseQuery(authorizeResponse.Headers.Location!.Query)["code"].ToString();

      var tokenHttpResponse = await httpClient.PostAsync("/oauth2/token", new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["grant_type"] = "authorization_code",
         ["client_id"] = "ValidClientId",
         ["code"] = code,
      }));

      return await tokenHttpResponse.ParseAsync<TokenResponse>();
   }

   private static IEnumerable<string> ReadAudiences(string accessToken) =>
      ((JwtSecurityToken)new JwtSecurityTokenHandler().ReadToken(accessToken)).Audiences;

   private record TokenResponse(
      [property: JsonPropertyName("access_token")] string AccessToken,
      [property: JsonPropertyName("refresh_token")] string? RefreshToken);
}
