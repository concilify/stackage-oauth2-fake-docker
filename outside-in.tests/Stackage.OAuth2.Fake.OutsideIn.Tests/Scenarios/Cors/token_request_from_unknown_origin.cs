namespace Stackage.OAuth2.Fake.OutsideIn.Tests.Scenarios.Cors;

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;

// ReSharper disable once InconsistentNaming
public class token_request_from_unknown_origin
{
   private HttpResponseMessage? _httpResponse;

   [OneTimeSetUp]
   public async Task setup_before_all_tests()
   {
      using var httpClient = new HttpClient();
      httpClient.BaseAddress = new Uri(Configuration.AppUrl);

      var openIdConfigurationResponse = await httpClient.GetWellKnownOpenIdConfigurationAsync();

      var httpRequest = new HttpRequestMessage(HttpMethod.Post, openIdConfigurationResponse.TokenEndpoint);
      httpRequest.Headers.Add("Origin", "http://unknown-origin:5173");
      httpRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["client_id"] = "ValidClientId",
         ["grant_type"] = "UnsupportedGrantType",
      });

      _httpResponse = await httpClient.SendAsync(httpRequest);
   }

   [Test]
   public void response_headers_should_not_contain_allow_origin()
   {
      Assert.That(_httpResponse!.Headers.Contains("Access-Control-Allow-Origin"), Is.False);
   }
}
