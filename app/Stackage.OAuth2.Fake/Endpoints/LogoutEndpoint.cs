namespace Stackage.OAuth2.Fake.Endpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

public static class LogoutEndpoint
{
   public static void MapLogoutEndpoint(this WebApplication app)
   {
      var settings = app.Services.GetRequiredService<Settings>();

      app.MapGet(
         settings.LogoutPath,
         (
            [FromQuery(Name = "client_id")] string? clientId,
            [FromQuery(Name = "post_logout_redirect_uri")] string? postLogoutRedirectUri,
            [FromQuery(Name = "state")] string? state,
            [FromQuery(Name = "id_token_hint")] string? idTokenHint,
            [FromQuery(Name = "returnTo")] string? returnTo) =>
         {
            // OpenID Connect RP-Initiated Logout 1.0 Section 3: the OP redirects to post_logout_redirect_uri and, when state
            // was given, MUST include it. The id_token_hint is accepted but not validated, as there is no session to end.
            if (!string.IsNullOrEmpty(postLogoutRedirectUri))
            {
               return Results.Redirect(
                  string.IsNullOrEmpty(state) ? postLogoutRedirectUri : QueryHelpers.AddQueryString(postLogoutRedirectUri, "state", state));
            }

            // Auth0-style logout, retained for existing clients
            if (!string.IsNullOrEmpty(returnTo))
            {
               return Results.Redirect(returnTo);
            }

            return OAuth2Results.InvalidRequestBadRequest("The post_logout_redirect_uri or returnTo parameter is required");
         });
   }
}
