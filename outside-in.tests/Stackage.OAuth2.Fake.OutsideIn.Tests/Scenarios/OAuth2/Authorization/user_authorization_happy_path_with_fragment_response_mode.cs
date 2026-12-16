namespace Stackage.OAuth2.Fake.OutsideIn.Tests.Scenarios.OAuth2.Authorization;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;
using Stackage.OAuth2.Fake.OutsideIn.Tests.Model;

// ReSharper disable once InconsistentNaming
public class user_authorization_happy_path_with_fragment_response_mode
{
   // MSAL-style state: base64url-encoded JSON followed by a separator, which must be returned unchanged
   private const string ArbitraryState = "eyJpZCI6ImFiYyJ9==|arbitrary-user-state";

   private HttpClient? _httpClient;
   private OpenIdConfigurationResponse? _openIdConfigurationResponse;
   private HttpResponseMessage? _httpResponse;

   [OneTimeSetUp]
   public async Task setup_before_all_tests()
   {
      var handler = new HttpClientHandler();
      handler.AllowAutoRedirect = false;

      _httpClient = new HttpClient(handler);
      _httpClient.BaseAddress = new Uri(Configuration.AppUrl);

      _openIdConfigurationResponse = await _httpClient.GetWellKnownOpenIdConfigurationAsync();

      var requestQuery = new Dictionary<string, string?>
      {
         ["response_type"] = "code",
         ["response_mode"] = "fragment",
         ["client_id"] = "ArbitraryClientId",
         ["scope"] = "openid",
         ["nonce"] = "ValidNonce",
         ["state"] = ArbitraryState,
         ["redirect_uri"] = "http://arbitrary-host/callback",
      };

      _httpResponse = await _httpClient.GetAsync(QueryHelpers.AddQueryString(_openIdConfigurationResponse.AuthorizationEndpoint, requestQuery));
   }

   [OneTimeTearDown]
   public void teardown_after_all_tests()
   {
      _httpClient?.Dispose();
   }

   [Test]
   public void response_status_should_be_redirect()
   {
      Assert.That(_httpResponse?.StatusCode, Is.EqualTo(HttpStatusCode.Found));
   }

   [Test]
   public void response_headers_should_contain_location_with_redirect_uri_and_no_query()
   {
      var location = _httpResponse!.Headers.Location!;

      Assert.That(location.GetLeftPart(UriPartial.Path), Is.EqualTo("http://arbitrary-host/callback"));
      Assert.That(location.Query, Is.Empty);
   }

   [Test]
   public void response_headers_should_contain_location_with_code_and_unchanged_state_in_fragment()
   {
      var fragment = HttpUtility.ParseQueryString(_httpResponse!.Headers.Location!.Fragment.TrimStart('#'));

      Assert.That(Guid.TryParse(fragment["code"], out _), Is.True);
      Assert.That(fragment["state"], Is.EqualTo(ArbitraryState));
   }

   [Test]
   public async Task code_from_fragment_can_be_exchanged_for_tokens()
   {
      var fragment = HttpUtility.ParseQueryString(_httpResponse!.Headers.Location!.Fragment.TrimStart('#'));

      var tokenResponse = await _httpClient!.ExchangeAuthorizationCodeAsync(
         _openIdConfigurationResponse!,
         fragment["code"]!,
         clientId: "ArbitraryClientId");

      Assert.That(tokenResponse.IdToken, Is.Not.Null);
   }
}
