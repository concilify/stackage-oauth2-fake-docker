namespace Stackage.OAuth2.Fake.OutsideIn.Tests.Scenarios.Cors;

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;

// ReSharper disable once InconsistentNaming
public class token_preflight_from_allowed_origin
{
   // Must match CORS_ALLOWED_ORIGINS in docker-compose.app.yaml
   private const string AllowedOrigin = "http://localhost:5173";

   private HttpResponseMessage? _httpResponse;

   [OneTimeSetUp]
   public async Task setup_before_all_tests()
   {
      using var httpClient = new HttpClient();
      httpClient.BaseAddress = new Uri(Configuration.AppUrl);

      var openIdConfigurationResponse = await httpClient.GetWellKnownOpenIdConfigurationAsync();

      var httpRequest = new HttpRequestMessage(HttpMethod.Options, openIdConfigurationResponse.TokenEndpoint);
      httpRequest.Headers.Add("Origin", AllowedOrigin);
      httpRequest.Headers.Add("Access-Control-Request-Method", "POST");
      httpRequest.Headers.Add("Access-Control-Request-Headers", "content-type");

      _httpResponse = await httpClient.SendAsync(httpRequest);
   }

   [Test]
   public void response_status_should_be_no_content()
   {
      Assert.That(_httpResponse?.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
   }

   [Test]
   public void response_headers_should_contain_allow_origin()
   {
      Assert.That(_httpResponse!.Headers.GetValues("Access-Control-Allow-Origin").Single(), Is.EqualTo(AllowedOrigin));
   }

   [Test]
   public void response_headers_should_contain_allow_methods_with_post()
   {
      Assert.That(string.Join(",", _httpResponse!.Headers.GetValues("Access-Control-Allow-Methods")), Does.Contain("POST"));
   }
}
