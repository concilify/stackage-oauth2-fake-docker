namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using NUnit.Framework;

public class AuthorizationResponseModeTests
{
   [Test]
   public async Task authorize_redirects_with_code_and_state_in_fragment_when_response_mode_is_fragment()
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(responseMode: "fragment", state: "ArbitraryState"));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

      var location = httpResponse.Headers.Location!;
      var fragment = ParseFragment(location);

      Assert.That(location.GetLeftPart(UriPartial.Path), Is.EqualTo("http://arbitrary-host/callback"));
      Assert.That(location.Query, Is.Empty);
      Assert.That(Guid.TryParse(fragment["code"], out _), Is.True);
      Assert.That(fragment["state"].ToString(), Is.EqualTo("ArbitraryState"));
   }

   [Test]
   public async Task authorize_redirects_with_error_in_fragment_when_response_mode_is_fragment()
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(responseMode: "fragment", state: "ArbitraryState", clientId: null));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

      var location = httpResponse.Headers.Location!;
      var fragment = ParseFragment(location);

      Assert.That(location.Query, Is.Empty);
      Assert.That(fragment["error"].ToString(), Is.EqualTo("invalid_request"));
      Assert.That(fragment["error_description"].ToString(), Is.EqualTo("The client_id parameter is required"));
      Assert.That(fragment["state"].ToString(), Is.EqualTo("ArbitraryState"));
   }

   [TestCase("query")]
   [TestCase(null)]
   [TestCase("form_post")]
   [TestCase("unsupported_response_mode")]
   public async Task authorize_redirects_with_code_and_state_in_query_when_response_mode_is_not_fragment(string? responseMode)
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(responseMode: responseMode, state: "ArbitraryState"));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

      var location = httpResponse.Headers.Location!;
      var query = QueryHelpers.ParseQuery(location.Query);

      Assert.That(location.Fragment, Is.Empty);
      Assert.That(Guid.TryParse(query["code"], out _), Is.True);
      Assert.That(query["state"].ToString(), Is.EqualTo("ArbitraryState"));
   }

   [Test]
   public async Task authorize_redirects_with_error_in_query_when_response_mode_is_not_given()
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(responseMode: null, state: "ArbitraryState", clientId: null));

      var query = QueryHelpers.ParseQuery(httpResponse.Headers.Location!.Query);

      Assert.That(query["error"].ToString(), Is.EqualTo("invalid_request"));
      Assert.That(query["error_description"].ToString(), Is.EqualTo("The client_id parameter is required"));
      Assert.That(query["state"].ToString(), Is.EqualTo("ArbitraryState"));
   }

   // MSAL compares the returned state exactly with the state it sent, which may contain reserved characters
   [TestCase("query")]
   [TestCase("fragment")]
   public async Task authorize_returns_state_containing_reserved_characters_unchanged(string responseMode)
   {
      var httpClient = CreateHttpClient();

      const string arbitraryState = "eyJpZCI6ImFiYyJ9==|Arbitrary State/With+Reserved&Characters";

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(responseMode: responseMode, state: arbitraryState));

      var location = httpResponse.Headers.Location!;
      var parameters = responseMode == "fragment" ? ParseFragment(location) : QueryHelpers.ParseQuery(location.Query);

      Assert.That(parameters["state"].ToString(), Is.EqualTo(arbitraryState));
   }

   [Test]
   public async Task authorize_keeps_redirect_uri_query_when_response_mode_is_fragment()
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(
         CreateAuthorizeUri(responseMode: "fragment", state: "valid-state", redirectUri: "http://arbitrary-host/callback?arbitrary=ArbitraryValue"));

      var location = httpResponse.Headers.Location!;

      Assert.That(location.Query, Is.EqualTo("?arbitrary=ArbitraryValue"));
      Assert.That(ParseFragment(location).ContainsKey("code"), Is.True);
   }

   private static HttpClient CreateHttpClient()
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.ClientOptions.AllowAutoRedirect = false;

      return factory.CreateClient();
   }

   private static string CreateAuthorizeUri(
      string? responseMode,
      string state,
      string? clientId = "ValidClientId",
      string redirectUri = "http://arbitrary-host/callback")
   {
      var requestQuery = new Dictionary<string, string?>
      {
         ["response_type"] = "code",
         ["client_id"] = clientId,
         ["redirect_uri"] = redirectUri,
         ["state"] = state,
         ["response_mode"] = responseMode,
      };

      return QueryHelpers.AddQueryString("/oauth2/authorize", requestQuery);
   }

   private static Dictionary<string, StringValues> ParseFragment(Uri location) => QueryHelpers.ParseQuery(location.Fragment.TrimStart('#'));
}
