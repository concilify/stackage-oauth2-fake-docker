namespace Stackage.OAuth2.Fake.OutsideIn.Tests.Scenarios.OAuth2.Authorization;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;

// ReSharper disable once InconsistentNaming
public class user_authorization_happy_path_with_select_account_prompt
{
   private static readonly Regex FormActionRegex = new("""<form method="get" action="(?<action>[^"]*)">""");
   private static readonly Regex HiddenInputRegex = new("""<input type="hidden" name="(?<name>[^"]*)" value="(?<value>[^"]*)">""");

   private HttpResponseMessage? _pageHttpResponse;
   private string? _pageHtml;
   private HttpResponseMessage? _submitHttpResponse;
   private string? _authorizationCode;

   [OneTimeSetUp]
   public async Task setup_before_all_tests()
   {
      using var handler = new HttpClientHandler();
      handler.AllowAutoRedirect = false;

      var httpClient = new HttpClient(handler);
      httpClient.BaseAddress = new Uri(Configuration.AppUrl);

      var openIdConfigurationResponse = await httpClient.GetWellKnownOpenIdConfigurationAsync();

      var authorizationUri =
         $"{openIdConfigurationResponse.AuthorizationEndpoint}?response_type=code&client_id=ValidClientId&state=ArbitraryState&redirect_uri=http://arbitrary-host/callback&prompt=select_account&login_hint=user-a@example.com";

      _pageHttpResponse = await httpClient.GetAsync(authorizationUri);
      _pageHtml = await _pageHttpResponse.Content.ReadAsStringAsync();

      // Submit the form as a browser would, having changed the preselected user A to user B
      var action = WebUtility.HtmlDecode(FormActionRegex.Match(_pageHtml).Groups["action"].Value);
      var parameters = HiddenInputRegex.Matches(_pageHtml)
         .ToDictionary(m => WebUtility.HtmlDecode(m.Groups["name"].Value), m => (string?)WebUtility.HtmlDecode(m.Groups["value"].Value));
      parameters["login_hint"] = "user-b@example.com";

      _submitHttpResponse = await httpClient.GetAsync(QueryHelpers.AddQueryString(action, parameters));

      var queryString = HttpUtility.ParseQueryString(_submitHttpResponse.Headers.Location!.Query);
      _authorizationCode = queryString["code"];
   }

   [Test]
   public void page_response_status_should_be_ok()
   {
      Assert.That(_pageHttpResponse?.StatusCode, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(_pageHttpResponse?.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/html"));
   }

   [Test]
   public void page_should_list_configured_users()
   {
      Assert.That(_pageHtml, Does.Contain("data-value=\"user-a@example.com\""));
      Assert.That(_pageHtml, Does.Contain("data-value=\"user-b@example.com\""));
   }

   [Test]
   public void page_should_preselect_login_hint()
   {
      Assert.That(_pageHtml, Does.Contain("name=\"login_hint\" value=\"user-a@example.com\""));
   }

   [Test]
   public void submit_response_headers_should_contain_location_with_code_and_state_query_parameters()
   {
      Assert.That(_submitHttpResponse?.StatusCode, Is.EqualTo(HttpStatusCode.Found));
      Assert.That(_submitHttpResponse?.Headers.Location?.Host, Is.EqualTo("arbitrary-host"));
      Assert.That(_submitHttpResponse?.Headers.Location?.AbsolutePath, Is.EqualTo("/callback"));

      var queryString = HttpUtility.ParseQueryString(_submitHttpResponse!.Headers.Location!.Query);

      Assert.That(Guid.TryParse(queryString["code"], out _), Is.True);
      Assert.That(queryString["state"], Is.EqualTo("ArbitraryState"));
   }

   [Test]
   public async Task submit_response_should_seed_internal_authorization_with_selected_user_subject()
   {
      using var httpClient = new HttpClient();
      httpClient.BaseAddress = new Uri(Configuration.AppUrl);
      Assert.That(_authorizationCode, Is.Not.Null);

      var httpResponse = await httpClient.GetAsync($".internal/user-authorization?code={_authorizationCode}");
      var authorizationResponse = await httpResponse.ParseAsync<AuthorizationResponse>();

      Assert.That(authorizationResponse.Subject, Is.EqualTo("user-b-subject"));
   }

   private record AuthorizationResponse([property: JsonPropertyName("subject")] string Subject);
}
