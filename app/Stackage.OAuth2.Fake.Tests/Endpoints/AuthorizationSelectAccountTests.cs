namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using NUnit.Framework;
using Shouldly;

public class AuthorizationSelectAccountTests
{
   private static readonly Regex FormActionRegex = new("""<form method="get" action="(?<action>[^"]*)">""");
   private static readonly Regex HiddenInputRegex = new("""<input type="hidden" name="(?<name>[^"]*)" value="(?<value>[^"]*)">""");
   private static readonly Regex LoginHintInputRegex = new("""<input type="text" id="login_hint" name="login_hint" value="(?<value>[^"]*)""");
   private static readonly Regex AccountOptionRegex = new("""<li role="option" data-value="(?<value>[^"]*)""");
   private static readonly Regex AccountSearchRegex = new("""<li role="option" data-value="(?<value>[^"]*)" data-search="(?<search>[^"]*)">""");

   [Test]
   public async Task authorize_returns_select_account_page_when_prompt_is_select_account()
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(prompt: "select_account"));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
      Assert.That(httpResponse.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/html"));
   }

   [Test]
   public async Task select_account_page_lists_configured_users_by_email()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account"));

      // Users are read from users.json
      Assert.That(ParseAccountEmails(html), Is.SupersetOf(new[] { "user-a@example.com", "user-b@example.com" }));
      Assert.That(html, Does.Contain("User A Nickname"));
   }

   [Test]
   public async Task select_account_page_filters_accounts_on_displayed_name_and_email()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account"));

      var searchText = AccountSearchRegex.Matches(html)
         .ToDictionary(m => WebUtility.HtmlDecode(m.Groups["value"].Value), m => WebUtility.HtmlDecode(m.Groups["search"].Value));

      Assert.That(searchText["user-a@example.com"], Is.EqualTo("user a nickname user-a@example.com"));
   }

   [Test]
   public async Task select_account_page_hides_filtered_out_accounts()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account"));

      // Options are styled display: flex, which overrides the browser's default hiding of [hidden] elements
      Assert.That(html, Does.Contain("li[hidden] { display: none; }"));
   }

   [Test]
   public async Task select_account_page_preselects_login_hint()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account", loginHint: "ArbitraryLoginHint@example.com"));

      Assert.That(ParseLoginHintInputValue(html), Is.EqualTo("ArbitraryLoginHint@example.com"));
   }

   [Test]
   public async Task select_account_page_has_empty_login_hint_when_login_hint_is_not_given()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account"));

      Assert.That(ParseLoginHintInputValue(html), Is.Empty);
   }

   [Test]
   public async Task select_account_page_forwards_request_parameters_without_select_account_or_login_hint()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(
         httpClient,
         CreateAuthorizeUri(prompt: "select_account", loginHint: "valid-login-hint@example.com", state: "ArbitraryState", responseMode: "fragment"));

      var expectedParameters = new Dictionary<string, string>
      {
         ["response_type"] = "code",
         ["client_id"] = "ValidClientId",
         ["redirect_uri"] = "http://arbitrary-host/callback",
         ["state"] = "ArbitraryState",
         ["response_mode"] = "fragment",
      };

      ParseHiddenInputs(html).ShouldBeEquivalentTo(expectedParameters);
   }

   [Test]
   public async Task select_account_page_forwards_other_prompt_values()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "consent select_account login"));

      Assert.That(ParseHiddenInputs(html)["prompt"], Is.EqualTo("consent login"));
   }

   [Test]
   public async Task select_account_page_encodes_request_parameters()
   {
      var httpClient = CreateHttpClient();

      const string arbitraryState = "\"><script>alert('state')</script>";
      const string arbitraryLoginHint = "\"><script>alert('login_hint')</script>";

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account", state: arbitraryState, loginHint: arbitraryLoginHint));

      Assert.That(html, Does.Not.Contain("<script>alert("));
      Assert.That(ParseHiddenInputs(html)["state"], Is.EqualTo(arbitraryState));
      Assert.That(ParseLoginHintInputValue(html), Is.EqualTo(arbitraryLoginHint));
   }

   [Test]
   public async Task select_account_page_form_submits_to_authorize_path()
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.Settings = factory.Settings with { AuthorizationPath = "/alternate/authorize" };
      factory.ClientOptions.AllowAutoRedirect = false;

      var httpClient = factory.CreateClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account", path: "/alternate/authorize"));

      Assert.That(FormActionRegex.Match(html).Groups["action"].Value, Is.EqualTo("/alternate/authorize"));
   }

   [Test]
   public async Task submitting_select_account_page_authenticates_selected_user()
   {
      var httpClient = CreateHttpClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account", loginHint: "user-a@example.com", state: "ArbitraryState"));

      var httpResponse = await SubmitPageAsync(httpClient, html, loginHint: "user-b@example.com");

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));

      var query = QueryHelpers.ParseQuery(httpResponse.Headers.Location!.Query);

      Assert.That(query["state"].ToString(), Is.EqualTo("ArbitraryState"));
      Assert.That(await GetSubjectAsync(httpClient, query["code"]!), Is.EqualTo("user-b-subject"));
   }

   [Test]
   public async Task submitting_select_account_page_without_login_hint_authenticates_default_subject()
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.Settings = factory.Settings with { DefaultSubject = "ArbitraryDefaultSubject" };
      factory.ClientOptions.AllowAutoRedirect = false;

      var httpClient = factory.CreateClient();

      var html = await GetPageAsync(httpClient, CreateAuthorizeUri(prompt: "select_account"));

      var httpResponse = await SubmitPageAsync(httpClient, html, loginHint: string.Empty);

      var query = QueryHelpers.ParseQuery(httpResponse.Headers.Location!.Query);

      Assert.That(await GetSubjectAsync(httpClient, query["code"]!), Is.EqualTo("ArbitraryDefaultSubject"));
   }

   [Test]
   public async Task authorize_redirects_with_error_instead_of_select_account_page_when_request_is_invalid()
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(prompt: "select_account", clientId: null));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
      Assert.That(QueryHelpers.ParseQuery(httpResponse.Headers.Location!.Query)["error"].ToString(), Is.EqualTo("invalid_request"));
   }

   [TestCase(null)]
   [TestCase("login")]
   [TestCase("unsupported_select_account")]
   public async Task authorize_redirects_with_code_when_prompt_is_not_select_account(string? prompt)
   {
      var httpClient = CreateHttpClient();

      var httpResponse = await httpClient.GetAsync(CreateAuthorizeUri(prompt: prompt));

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
      Assert.That(QueryHelpers.ParseQuery(httpResponse.Headers.Location!.Query).ContainsKey("code"), Is.True);
   }

   private static HttpClient CreateHttpClient()
   {
      var factory = new OAuth2FakeWebApplicationFactory();
      factory.ClientOptions.AllowAutoRedirect = false;

      return factory.CreateClient();
   }

   private static string CreateAuthorizeUri(
      string? prompt,
      string? loginHint = null,
      string state = "valid-state",
      string? responseMode = null,
      string? clientId = "ValidClientId",
      string path = "/oauth2/authorize")
   {
      var requestQuery = new Dictionary<string, string?>
      {
         ["response_type"] = "code",
         ["client_id"] = clientId,
         ["redirect_uri"] = "http://arbitrary-host/callback",
         ["state"] = state,
         ["response_mode"] = responseMode,
         ["prompt"] = prompt,
         ["login_hint"] = loginHint,
      };

      return QueryHelpers.AddQueryString(path, requestQuery.Where(kvp => kvp.Value != null));
   }

   private static async Task<string> GetPageAsync(HttpClient httpClient, string uri)
   {
      var httpResponse = await httpClient.GetAsync(uri);

      Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

      return await httpResponse.Content.ReadAsStringAsync();
   }

   // Submits the form as a browser would, using its action, hidden inputs and the given login_hint
   private static async Task<HttpResponseMessage> SubmitPageAsync(HttpClient httpClient, string html, string loginHint)
   {
      var action = WebUtility.HtmlDecode(FormActionRegex.Match(html).Groups["action"].Value);
      var parameters = ParseHiddenInputs(html);
      parameters["login_hint"] = loginHint;

      return await httpClient.GetAsync(QueryHelpers.AddQueryString(action, parameters!));
   }

   private static async Task<string> GetSubjectAsync(HttpClient httpClient, string code)
   {
      var httpResponse = await httpClient.GetAsync($".internal/user-authorization?code={code}");
      var authorizationResponse = await httpResponse.ParseAsync<AuthorizationResponse>();

      return authorizationResponse.Subject;
   }

   private static Dictionary<string, string> ParseHiddenInputs(string html) =>
      HiddenInputRegex.Matches(html)
         .ToDictionary(m => WebUtility.HtmlDecode(m.Groups["name"].Value), m => WebUtility.HtmlDecode(m.Groups["value"].Value));

   private static string ParseLoginHintInputValue(string html) => WebUtility.HtmlDecode(LoginHintInputRegex.Match(html).Groups["value"].Value);

   private static List<string> ParseAccountEmails(string html) =>
      AccountOptionRegex.Matches(html).Select(m => WebUtility.HtmlDecode(m.Groups["value"].Value)).ToList();

   private record AuthorizationResponse([property: JsonPropertyName("subject")] string Subject);
}
