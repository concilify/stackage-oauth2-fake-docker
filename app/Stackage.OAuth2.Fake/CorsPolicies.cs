namespace Stackage.OAuth2.Fake;

using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

public static class CorsPolicies
{
   // Applied to endpoints called directly by browser-based clients (e.g. SPAs using MSAL), which make cross-origin requests.
   public const string AllowedOrigins = "AllowedOrigins";

   public static IServiceCollection AddAllowedOriginsCorsPolicy(this IServiceCollection services)
   {
      services.AddCors();

      // Settings is resolved from the container so that the policy reflects any registered override.
      services
         .AddOptions<CorsOptions>()
         .Configure<Settings>((options, settings) =>
            options.AddPolicy(
               AllowedOrigins,
               policy => policy
                  .WithOrigins(settings.GetCorsAllowedOrigins())
                  .AllowAnyHeader()
                  .WithMethods("GET", "POST")));

      return services;
   }
}
