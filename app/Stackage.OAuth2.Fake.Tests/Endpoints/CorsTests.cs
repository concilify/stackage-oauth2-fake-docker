namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;

public class CorsTests
{
   private const string AllowOriginHeader = "Access-Control-Allow-Origin";

   private static readonly object[] CorsEnabledRequests =
   [
      new object[] { "POST", "/oauth2/token" },
      new object[] { "GET", "/.well-known/openid-configuration" },
      new object[] { "GET", "/.well-known/jwks.json" },
   ];

   [TestCaseSource(nameof(CorsEnabledRequests))]
   public async Task request_from_allowed_origin_returns_allow_origin_header(string method, string path)
   {
      var allowedOrigin = "http://arbitrary-origin:5173";

      var httpClient = CreateHttpClient(corsAllowedOrigins: allowedOrigin);

      var httpResponse = await httpClient.SendAsync(CreateRequest(method, path, origin: allowedOrigin));

      Assert.That(GetAllowOrigin(httpResponse), Is.EqualTo(allowedOrigin));
   }

   [TestCaseSource(nameof(CorsEnabledRequests))]
   public async Task preflight_request_from_allowed_origin_returns_allow_origin_and_method_headers(string method, string path)
   {
      var allowedOrigin = "http://arbitrary-origin:5173";

      var httpClient = CreateHttpClient(corsAllowedOrigins: allowedOrigin);

      var httpRequest = CreateRequest("OPTIONS", path, origin: allowedOrigin);
      httpRequest.Headers.Add("Access-Control-Request-Method", method);
      httpRequest.Headers.Add("Access-Control-Request-Headers", "content-type");

      var httpResponse = await httpClient.SendAsync(httpRequest);

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
      Assert.That(GetAllowOrigin(httpResponse), Is.EqualTo(allowedOrigin));
      Assert.That(GetHeader(httpResponse, "Access-Control-Allow-Methods"), Does.Contain(method));
   }

   [TestCaseSource(nameof(CorsEnabledRequests))]
   public async Task request_from_unknown_origin_does_not_return_allow_origin_header(string method, string path)
   {
      var httpClient = CreateHttpClient(corsAllowedOrigins: "http://valid-origin:5173");

      var httpResponse = await httpClient.SendAsync(CreateRequest(method, path, origin: "http://unknown-origin:5173"));

      Assert.That(GetAllowOrigin(httpResponse), Is.Null);
   }

   [TestCaseSource(nameof(CorsEnabledRequests))]
   public async Task request_does_not_return_allow_origin_header_when_no_origins_are_configured(string method, string path)
   {
      var httpClient = CreateHttpClient(corsAllowedOrigins: string.Empty);

      var httpResponse = await httpClient.SendAsync(CreateRequest(method, path, origin: "http://valid-origin:5173"));

      Assert.That(GetAllowOrigin(httpResponse), Is.Null);
   }

   [TestCase("http://arbitrary-origin-a:5173,http://arbitrary-origin-b:5174", "http://arbitrary-origin-a:5173")]
   [TestCase("http://arbitrary-origin-a:5173,http://arbitrary-origin-b:5174", "http://arbitrary-origin-b:5174")]
   [TestCase("http://arbitrary-origin-a:5173 http://arbitrary-origin-b:5174", "http://arbitrary-origin-b:5174")]
   [TestCase(" http://arbitrary-origin-a:5173 , http://arbitrary-origin-b:5174 ", "http://arbitrary-origin-b:5174")]
   [TestCase("http://arbitrary-origin-a:5173/", "http://arbitrary-origin-a:5173")]
   public async Task allowed_origins_can_be_comma_or_space_separated(string corsAllowedOrigins, string allowedOrigin)
   {
      var httpClient = CreateHttpClient(corsAllowedOrigins: corsAllowedOrigins);

      var httpResponse = await httpClient.SendAsync(CreateRequest("GET", "/.well-known/openid-configuration", origin: allowedOrigin));

      Assert.That(GetAllowOrigin(httpResponse), Is.EqualTo(allowedOrigin));
   }

   [Test]
   public async Task request_to_varied_token_path_from_allowed_origin_returns_allow_origin_header()
   {
      var allowedOrigin = "http://arbitrary-origin:5173";
      var tokenPath = "/alternate/token-path";

      var factory = new OAuth2FakeWebApplicationFactory();
      factory.Settings = factory.Settings with { CorsAllowedOrigins = allowedOrigin, TokenPath = tokenPath };

      var httpClient = factory.CreateClient();

      var httpResponse = await httpClient.SendAsync(CreateRequest("POST", tokenPath, origin: allowedOrigin));

      Assert.That(GetAllowOrigin(httpResponse), Is.EqualTo(allowedOrigin));
   }

   private static HttpClient CreateHttpClient(string corsAllowedOrigins)
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.Settings = factory.Settings with { CorsAllowedOrigins = corsAllowedOrigins };
      factory.ClientOptions.AllowAutoRedirect = false;

      return factory.CreateClient();
   }

   private static HttpRequestMessage CreateRequest(string method, string path, string origin)
   {
      var httpRequest = new HttpRequestMessage(new HttpMethod(method), path);
      httpRequest.Headers.Add("Origin", origin);

      if (method == "POST")
      {
         httpRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
         {
            ["grant_type"] = "authorization_code",
         });
      }

      return httpRequest;
   }

   private static string? GetAllowOrigin(HttpResponseMessage httpResponse) => GetHeader(httpResponse, AllowOriginHeader);

   private static string? GetHeader(HttpResponseMessage httpResponse, string name) =>
      httpResponse.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
}
