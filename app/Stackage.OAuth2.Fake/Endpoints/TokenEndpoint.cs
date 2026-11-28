namespace Stackage.OAuth2.Fake.Endpoints;

using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Stackage.OAuth2.Fake.GrantTypeHandlers;

public static class TokenEndpoint
{
   public static void MapTokenEndpoint(this WebApplication app)
   {
      var settings = app.Services.GetRequiredService<Settings>();

      app.MapPost(
         settings.TokenPath,
         IResult (
            HttpContext httpContext,
            IEnumerable<IGrantTypeHandler> grantTypeHandlers) =>
         {
            if (!httpContext.Request.Form.TryGetValue("grant_type", out var grantType))
            {
               return OAuth2Results.InvalidRequestBadRequest("The grant_type parameter was missing");
            }

            var grantTypeHandler = grantTypeHandlers.FirstOrDefault(h => h.GrantType == grantType);

            if (grantTypeHandler == null)
            {
               return OAuth2Results.UnsupportedGrantTypeBadRequest();
            }

            return grantTypeHandler.Handle(httpContext.Request);
         })
         .DisableAntiforgery()
         .RequireCors(CorsPolicies.AllowedOrigins);
   }
}
