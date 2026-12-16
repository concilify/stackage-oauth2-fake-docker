namespace Stackage.OAuth2.Fake.Endpoints;

using System;
using System.Linq;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Stackage.OAuth2.Fake.Model;
using Stackage.OAuth2.Fake.Model.Authorization;
using Stackage.OAuth2.Fake.Services;

public static class AuthorizationEndpoints
{
   public static void MapAuthorizationEndpoints(this WebApplication app)
   {
      var settings = app.Services.GetRequiredService<Settings>();

      app.MapGet(
         settings.AuthorizationPath,
         Results<RedirectHttpResult, BadRequest<ErrorResponse>, ContentHttpResult> (
            HttpContext httpContext,
            [FromQuery(Name = "response_type")] string? responseType,
            [FromQuery(Name = "client_id")] string? clientId,
            [FromQuery(Name = "redirect_uri")] string? redirectUri,
            [FromQuery(Name = "scope")] string? scope,
            [FromQuery(Name = "nonce")] string? nonce,
            [FromQuery(Name = "state")] string? state,
            [FromQuery(Name = "response_mode")] string? responseMode,
            [FromQuery(Name = "audience")] string? audience,
            [FromQuery(Name = "login_hint")] string? loginHint,
            [FromQuery(Name = "prompt")] string? prompt,
            IUserStore userStore,
            AuthorizationCache<UserAuthorization> authorizationCache) =>
         {
            // RFC 6749 Section 4.1.2.1: If the request fails due to a missing, invalid, or mismatching
            // redirection URI, the authorization server SHOULD inform the resource owner of the error
            // and MUST NOT automatically redirect the user-agent to the invalid redirection URI.
            if (string.IsNullOrEmpty(redirectUri))
            {
               return OAuth2Results.InvalidRequestBadRequest("The redirect_uri parameter is required");
            }

            // RFC 6749 Section 3.1: response_type is REQUIRED
            if (string.IsNullOrEmpty(responseType))
            {
               return OAuth2Results.InvalidRequestRedirect(
                  redirectUri,
                  "The response_type parameter is required",
                  state,
                  responseMode);
            }

            // RFC 6749 Section 3.1.1: For authorization code flow, response_type must be "code"
            if (responseType != "code")
            {
               return OAuth2Results.UnsupportedResponseTypeRedirect(
                  redirectUri,
                  "The response_type must be code",
                  state,
                  responseMode);
            }

            // RFC 6749 Section 3.1: client_id is REQUIRED
            if (string.IsNullOrEmpty(clientId))
            {
               return OAuth2Results.InvalidRequestRedirect(
                  redirectUri,
                  "The client_id parameter is required",
                  state,
                  responseMode);
            }

            var parsedScope = (Scope?)scope ?? Scope.Empty;

            // OpenID Connect Core 1.0 Section 3.1.2.1 defines nonce for replay mitigation. This fake provider
            // requires nonce whenever "openid" is requested so tests can consistently validate nonce behavior.
            if (parsedScope.Contains("openid") && string.IsNullOrWhiteSpace(nonce))
            {
               return OAuth2Results.InvalidRequestRedirect(
                  redirectUri,
                  "The nonce parameter is required when the scope includes openid",
                  state,
                  responseMode);
            }

            // OpenID Connect Core 1.0 Section 3.1.2.1: select_account prompts the End-User to select a user account. The page
            // submits back to this endpoint with the chosen login_hint, at which point the authorization is created.
            if (Prompts.Contains(prompt, Prompts.SelectAccount))
            {
               var html = SelectAccountPage.Render(
                  $"{httpContext.Request.PathBase}{httpContext.Request.Path}",
                  httpContext.Request.Query,
                  loginHint,
                  userStore.GetAll());

               return TypedResults.Content(html, "text/html; charset=utf-8");
            }

            var authorization = authorizationCache.Add(
               () => UserAuthorization.Create(clientId, parsedScope, audience, nonce));

            // This would normally redirect to an intermediate URL to allow the user to logon, but the code returned here
            // can be used immediately with the /oauth2/token endpoint using grant type authorization_code
            authorization.Authenticate(ResolveSubject(loginHint, userStore, settings.DefaultSubject));

            return OAuth2Results.SuccessRedirect(redirectUri, authorization.Code, state, responseMode);
         });

      app.MapPost(
         settings.DeviceAuthorizationPath,
         Results<JsonHttpResult<PostDeviceAuthorizationResponse>, BadRequest<ErrorResponse>> (
            [FromForm(Name = "client_id")] string? clientId,
            [FromForm(Name = "scope")] string? scope,
            [FromForm(Name = "audience")] string? audience,
            AuthorizationCache<DeviceAuthorization> authorizationCache) =>
         {
            // RFC 8628 Section 3.1: client_id is REQUIRED
            if (string.IsNullOrEmpty(clientId))
            {
               return OAuth2Results.InvalidRequestBadRequest("The client_id parameter is required");
            }

            var authorization = authorizationCache.Add(
               () => DeviceAuthorization.Create(clientId, (Scope?)scope ?? Scope.Empty, audience));

            // This would normally need the user to visit the verification URL to allow the user to logon, but the code returned
            // here can be used immediately with the /oauth2/token endpoint using grant type urn:ietf:params:oauth:grant-type:device_code
            authorization.Authenticate(settings.DefaultSubject);

            var response = new PostDeviceAuthorizationResponse(
               DeviceCode: authorization.DeviceCode,
               UserCode: authorization.UserCode,
               VerificationUri: $"{settings.IssuerUrl}{settings.DeviceVerificationPath}",
               VerificationUriComplete: $"{settings.IssuerUrl}{settings.DeviceVerificationPath}?user_code={authorization.UserCode}",
               ExpiresIn: 600,
               Interval: 5);

            return TypedResults.Json(response);
         })
         .DisableAntiforgery();
   }

   private static string ResolveSubject(
      string? loginHint,
      IUserStore userStore,
      string defaultSubject)
   {
      if (string.IsNullOrWhiteSpace(loginHint))
      {
         return defaultSubject;
      }

      var user = userStore.GetAll()
         .FirstOrDefault(u => u.GetClaims(["email"]).Any(c => string.Equals(c.Value, loginHint, StringComparison.InvariantCultureIgnoreCase)));

      return user?.Subject ?? defaultSubject;
   }

   private record PostDeviceAuthorizationResponse(
      [property: JsonPropertyName("device_code")] string DeviceCode,
      [property: JsonPropertyName("user_code")] string UserCode,
      [property: JsonPropertyName("verification_uri")] string VerificationUri,
      [property: JsonPropertyName("verification_uri_complete")] string VerificationUriComplete,
      [property: JsonPropertyName("expires_in")] int ExpiresIn,
      [property: JsonPropertyName("interval")] int Interval);
}
