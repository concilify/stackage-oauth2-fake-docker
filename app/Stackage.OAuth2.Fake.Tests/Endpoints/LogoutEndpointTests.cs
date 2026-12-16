namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;

public class LogoutEndpointTests
{
   [TestCase("logout")]
   [TestCase("alternate/logout")]
   public async Task logout_path_can_be_varied(string path)
   {
      var factory = new OAuth2FakeWebApplicationFactory();

      factory.Settings = factory.Settings with { LogoutPath = $"/{path}" };
      factory.ClientOptions.AllowAutoRedirect = false;

      var httpClient = factory.CreateClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["client_id"] = "ValidClientId",
         ["returnTo"] = "http://arbitrary-host/logged-out",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString($"/{path}", requestQuery));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/logged-out"));
   }

   [Test]
   public async Task logout_returns_error_when_post_logout_redirect_uri_and_return_to_are_missing()
   {
      var httpClient = CreateHttpClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["client_id"] = "ValidClientId",
         ["state"] = "valid-state",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

      var errorResponse = await httpResponse.ParseAsync<ErrorResponse>();

      Assert.That(errorResponse.Error, Is.EqualTo("invalid_request"));
      Assert.That(errorResponse.ErrorDescription, Is.EqualTo("The post_logout_redirect_uri or returnTo parameter is required"));
   }

   [Test]
   public async Task logout_redirects_to_post_logout_redirect_uri()
   {
      var httpClient = CreateHttpClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["client_id"] = "ValidClientId",
         ["post_logout_redirect_uri"] = "http://arbitrary-host/logged-out",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/logged-out"));
   }

   [Test]
   public async Task logout_redirects_to_post_logout_redirect_uri_with_state()
   {
      var httpClient = CreateHttpClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["post_logout_redirect_uri"] = "http://arbitrary-host/logged-out",
         ["state"] = "ArbitraryState",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/logged-out?state=ArbitraryState"));
   }

   [Test]
   public async Task logout_redirects_to_post_logout_redirect_uri_with_existing_query_and_state()
   {
      var httpClient = CreateHttpClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["post_logout_redirect_uri"] = "http://arbitrary-host/logged-out?arbitrary=ArbitraryValue",
         ["state"] = "ArbitraryState",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(
         httpResponse.Headers.Location?.AbsoluteUri,
         Is.EqualTo("http://arbitrary-host/logged-out?arbitrary=ArbitraryValue&state=ArbitraryState"));
   }

   [Test]
   public async Task logout_redirects_to_post_logout_redirect_uri_when_id_token_hint_is_provided()
   {
      var httpClient = CreateHttpClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["post_logout_redirect_uri"] = "http://arbitrary-host/logged-out",
         ["id_token_hint"] = "valid-id-token",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/logged-out"));
   }

   [Test]
   public async Task logout_redirects_to_post_logout_redirect_uri_instead_of_return_to_when_both_are_provided()
   {
      var httpClient = CreateHttpClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["post_logout_redirect_uri"] = "http://arbitrary-host/logged-out",
         ["returnTo"] = "http://valid-host/return-to",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/logged-out"));
   }

   [Test]
   public async Task logout_redirects_to_return_to_without_state()
   {
      var httpClient = CreateHttpClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["returnTo"] = "http://arbitrary-host/callback",
         ["state"] = "valid-state",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/callback"));
   }

   [Test]
   public async Task logout_redirects_when_return_to_is_provided()
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.ClientOptions.AllowAutoRedirect = false;

      var httpClient = factory.CreateClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["client_id"] = "ValidClientId",
         ["returnTo"] = "http://arbitrary-host/callback",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/callback"));
   }

   [Test]
   public async Task logout_redirects_without_client_id()
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.ClientOptions.AllowAutoRedirect = false;

      var httpClient = factory.CreateClient();

      var requestQuery = new Dictionary<string, string?>
      {
         ["returnTo"] = "http://arbitrary-host/callback",
      };

      var httpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString("/logout", requestQuery));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
      Assert.That(httpResponse.Headers.Location?.AbsoluteUri, Is.EqualTo("http://arbitrary-host/callback"));
   }

   private static HttpClient CreateHttpClient()
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.ClientOptions.AllowAutoRedirect = false;

      return factory.CreateClient();
   }

   private record ErrorResponse(
      [property: JsonPropertyName("error")] string Error,
      [property: JsonPropertyName("error_description")] string ErrorDescription);
}
