namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;

// Exercises the authorization code flow as used by MSAL, whose APIs check the scp claim of the access token.
public class EntraScopeClaimTests
{
   [Test]
   public async Task access_token_contains_scp_and_scope_claims_in_entra_mode()
   {
      var httpClient = CreateHttpClient(providerMode: "Entra");

      var accessToken = await GetAccessTokenAsync(httpClient, scope: "openid profile api://valid-app-id/access_as_user");

      Assert.That(ReadClaim(accessToken, "scp"), Is.EqualTo("access_as_user"));
      Assert.That(ReadClaim(accessToken, "scope"), Is.EqualTo("api://valid-app-id/access_as_user openid profile"));
   }

   [Test]
   public async Task access_token_contains_scp_claim_in_entra_mode_when_subject_is_not_a_known_user()
   {
      var httpClient = CreateHttpClient(providerMode: "Entra", defaultSubject: "unknown-subject");

      var accessToken = await GetAccessTokenAsync(httpClient, scope: "openid api://valid-app-id/access_as_user");

      Assert.That(ReadClaim(accessToken, "scp"), Is.EqualTo("access_as_user"));
   }

   [Test]
   public async Task access_token_does_not_contain_scp_claim_in_default_mode()
   {
      var httpClient = CreateHttpClient(providerMode: "Default");

      var accessToken = await GetAccessTokenAsync(httpClient, scope: "openid api://valid-app-id/access_as_user");

      Assert.That(ReadClaim(accessToken, "scp"), Is.Null);
   }

   private static HttpClient CreateHttpClient(string providerMode, string defaultSubject = "valid-subject")
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.Settings = factory.Settings with { ProviderMode = providerMode, DefaultSubject = defaultSubject };
      factory.ClientOptions.AllowAutoRedirect = false;

      return factory.CreateClient();
   }

   private static async Task<string> GetAccessTokenAsync(HttpClient httpClient, string scope)
   {
      var authorizeQuery = new Dictionary<string, string?>
      {
         ["response_type"] = "code",
         ["client_id"] = "ValidClientId",
         ["redirect_uri"] = "http://valid-host/callback",
         ["scope"] = scope,
         ["nonce"] = "valid-nonce",
      };

      var authorizeResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/oauth2/authorize", authorizeQuery));

      var code = QueryHelpers.ParseQuery(authorizeResponse.Headers.Location!.Query)["code"].ToString();

      var httpResponse = await httpClient.PostAsync("/oauth2/token", new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["grant_type"] = "authorization_code",
         ["client_id"] = "ValidClientId",
         ["code"] = code,
      }));

      var tokenResponse = await httpResponse.ParseAsync<TokenResponse>();

      return tokenResponse.AccessToken;
   }

   private static string? ReadClaim(string accessToken, string type) =>
      ((JwtSecurityToken)new JwtSecurityTokenHandler().ReadToken(accessToken)).Claims.SingleOrDefault(c => c.Type == type)?.Value;

   private record TokenResponse(
      [property: JsonPropertyName("access_token")] string AccessToken);
}
