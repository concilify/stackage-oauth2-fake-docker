namespace Stackage.OAuth2.Fake.OutsideIn.Tests.Scenarios.Logout;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;

// ReSharper disable once InconsistentNaming
public class logout_with_post_logout_redirect_uri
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

      var requestQuery = new Dictionary<string, string?>
      {
         ["client_id"] = "ValidClientId",
         ["post_logout_redirect_uri"] = "http://arbitrary-host:9002/logged-out",
         ["state"] = "ArbitraryState",
         ["id_token_hint"] = "valid-id-token",
      };

      _httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString(openIdConfigurationResponse.EndSessionEndpoint, requestQuery));
   }

   [Test]
   public void response_status_should_be_redirect()
   {
      Assert.That(_httpResponse?.StatusCode, Is.EqualTo(HttpStatusCode.Found));
   }

   [Test]
   public void response_headers_should_contain_location_with_post_logout_redirect_uri_and_state()
   {
      Assert.That(_httpResponse?.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host:9002/logged-out?state=ArbitraryState"));
   }
}
