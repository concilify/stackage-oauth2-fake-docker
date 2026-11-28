namespace Stackage.OAuth2.Fake;

using System;
using System.Linq;
using Microsoft.Extensions.Configuration;

public record Settings
{
   [ConfigurationKeyName("ISSUER_URL")]
   public string IssuerUrl { get; init; } = string.Empty;

   [ConfigurationKeyName("TOKEN_PATH")]
   public string TokenPath { get; init; } = "/oauth2/token";

   [ConfigurationKeyName("AUTHORIZATION_PATH")]
   public string AuthorizationPath { get; init; } = "/oauth2/authorize";

   [ConfigurationKeyName("DEVICE_AUTHORIZATION_PATH")]
   public string DeviceAuthorizationPath { get; init; } = "/oauth2/device/authorize";

   [ConfigurationKeyName("DEVICE_VERIFICATION_PATH")]
   public string DeviceVerificationPath { get; init; } = "/oauth2/device/verify";

   [ConfigurationKeyName("LOGOUT_PATH")]
   public string LogoutPath { get; init; } = "/logout";

   [ConfigurationKeyName("DEFAULT_SUBJECT")]
   public string DefaultSubject { get; init; } = string.Empty;

   [ConfigurationKeyName("DEFAULT_TOKEN_EXPIRY_SECONDS")]
   public int DefaultTokenExpirySeconds { get; init; } = 20 * 60;

   [ConfigurationKeyName("PROVIDER_MODE")]
   public string ProviderMode { get; init; } = "Default";

   [ConfigurationKeyName("CORS_ALLOWED_ORIGINS")]
   public string CorsAllowedOrigins { get; init; } = string.Empty;

   public string[] GetCorsAllowedOrigins() =>
      CorsAllowedOrigins
         .Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
         .Select(origin => origin.TrimEnd('/'))
         .ToArray();
}
