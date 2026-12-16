namespace Stackage.OAuth2.Fake.OutsideIn.Tests;

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;
using Stackage.OAuth2.Fake.OutsideIn.Tests.Model;

public static class Support
{
   public static async Task<TResponse> ParseAsync<TResponse>(this HttpResponseMessage httpResponseMessage)
   {
      var response = JsonSerializer.Deserialize<TResponse>(await httpResponseMessage.Content.ReadAsStringAsync());

      if (response == null)
      {
         throw new JsonException("Failed to deserialize the response content.");
      }

      return response;
   }

   public static async Task<OpenIdConfigurationResponse> GetWellKnownOpenIdConfigurationAsync(this HttpClient httpClient)
   {
      var httpResponse = await httpClient.GetAsync(".well-known/openid-configuration");

      return await httpResponse.ParseAsync<OpenIdConfigurationResponse>();
   }

   public static async Task<JsonWebKeySet> GetJsonWebKeySetAsync()
   {
      using var httpClient = new HttpClient();
      httpClient.BaseAddress = new Uri(Configuration.AppUrl);

      var httpResponse = await httpClient.GetAsync(".well-known/jwks.json");

      return await httpResponse.ParseAsync<JsonWebKeySet>();
   }

   public static async Task<AuthorizationResponse> StartAuthorizationAsync(
      this HttpClient httpClient,
      OpenIdConfigurationResponse openIdConfigurationResponse,
      string clientId = "ValidClientId",
      string[]? scopes = null,
      string? audience = null,
      string? nonce = null)
   {
      scopes ??= [];

      var requestQuery = new Dictionary<string, string?>
      {
         ["response_type"] = "code",
         ["client_id"] = clientId,
         ["state"] = "ValidState",
         ["redirect_uri"] = "http://valid-host/callback",
      };

      if (scopes.Length != 0)
      {
         requestQuery["scope"] = string.Join(" ", scopes);
      }

      if (audience != null)
      {
         requestQuery["audience"] = audience;
      }

      if (scopes.Contains("openid") && nonce == null)
      {
         nonce = "ValidNonce";
      }

      if (nonce != null)
      {
         requestQuery["nonce"] = nonce;
      }

      var httpResponse = await httpClient.GetAsync(
         QueryHelpers.AddQueryString(openIdConfigurationResponse.AuthorizationEndpoint, requestQuery));

      var queryString = QueryHelpers.ParseNullableQuery(httpResponse.Headers.Location?.Query);

      Assert.That(queryString?.Keys, Contains.Item("code"));

      return new AuthorizationResponse(Code: queryString!["code"].ToString());
   }

   public static async Task<DeviceAuthorizationResponse> StartDeviceAuthorizationAsync(
      this HttpClient httpClient,
      OpenIdConfigurationResponse openIdConfigurationResponse,
      string clientId = "ValidClientId",
      string[]? scopes = null,
      string? audience = null)
   {
      scopes ??= [];

      var requestQuery = new Dictionary<string, string?>
      {
         ["client_id"] = clientId,
      };

      if (scopes.Length != 0)
      {
         requestQuery["scope"] = string.Join(" ", scopes);
      }

      if (audience != null)
      {
         requestQuery["audience"] = audience;
      }

      var content = new FormUrlEncodedContent(requestQuery);

      var httpResponse = await httpClient.PostAsync(
         openIdConfigurationResponse.DeviceAuthorizationEndpoint,
         content);

      return await httpResponse.ParseAsync<DeviceAuthorizationResponse>();
   }

   public static async Task<TokenResponse> ExchangeAuthorizationCodeAsync(
      this HttpClient httpClient,
      OpenIdConfigurationResponse openIdConfigurationResponse,
      string code,
      string clientId = "ValidClientId")
   {
      var content = new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["client_id"] = clientId,
         ["grant_type"] = "authorization_code",
         ["code"] = code,
      });

      var httpResponse = await httpClient.PostAsync(
         openIdConfigurationResponse.TokenEndpoint,
         content);

      return await httpResponse.ParseAsync<TokenResponse>();
   }

   public static async Task<TokenResponse> ExchangeDeviceCodeAsync(
      this HttpClient httpClient,
      OpenIdConfigurationResponse openIdConfigurationResponse,
      string deviceCode,
      string clientId = "ValidClientId")
   {
      var content = new FormUrlEncodedContent(new Dictionary<string, string>
      {
         ["client_id"] = clientId,
         ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code",
         ["device_code"] = deviceCode,
      });

      var httpResponse = await httpClient.PostAsync(
         openIdConfigurationResponse.TokenEndpoint,
         content);

      return await httpResponse.ParseAsync<TokenResponse>();
   }

   public static async Task<TokenResponse> CreateTokenAsync(
      this HttpClient httpClient,
      string clientId = "ValidClientId",
      string subject = "valid-subject",
      string[]? scopes = null)
   {
      var body = new JsonObject
      {
         ["clientId"] = clientId,
         ["subject"] = subject,
         ["claims"] = new JsonObject(),
      };

      body.AddScopes(scopes);

      var httpResponse = await PostAsync(httpClient, ".internal/create-token", body);

      return await httpResponse.ParseAsync<TokenResponse>();
   }

   public static async Task SeedUserAuthorizationAsync(
      this HttpClient httpClient,
      string code,
      string clientId = "ValidClientId",
      string[]? scopes = null,
      string? subject = null,
      string? nonce = null)
   {
      var body = new JsonObject
      {
         ["code"] = code,
         ["clientId"] = clientId,
      };

      body.AddScopes(scopes);
      body.AddSubject(subject);
      body.AddNonce(nonce);

      await PostAsync(httpClient, ".internal/user-authorization", body);
   }

   public static async Task SeedDeviceAuthorizationAsync(
      this HttpClient httpClient,
      string deviceCode,
      string userCode = "ValidUserCode",
      string clientId = "ValidClientId",
      string[]? scopes = null,
      string? subject = null)
   {
      var body = new JsonObject
      {
         ["deviceCode"] = deviceCode,
         ["userCode"] = userCode,
         ["clientId"] = clientId,
      };

      body.AddScopes(scopes);
      body.AddSubject(subject);

      await PostAsync(httpClient, ".internal/device-authorization", body);
   }

   public static async Task SeedRefreshTokenAsync(
      this HttpClient httpClient,
      string refreshToken,
      string[]? scopes = null,
      string clientId = "ValidClientId",
      string? subject = null,
      string[]? audiences = null)
   {
      var body = new JsonObject
      {
         ["refreshToken"] = refreshToken,
         ["clientId"] = clientId,
      };

      body.AddScopes(scopes);
      body.AddSubject(subject);
      body.AddAudiences(audiences);

      await PostAsync(httpClient, ".internal/refresh-token", body);
   }

   public static async Task SeedUserAsync(
      this HttpClient httpClient,
      string subject,
      IDictionary<string, string> claims)
   {
      var body = new
      {
         subject,
         claims,
      };

      var content = JsonContent.Create(body);

      await PostAsync(httpClient, ".internal/users", content);
   }

   public static void AssertAccessTokenIsSigned(
      this TokenResponse tokenResponse,
      JsonWebKey jsonWebKey,
      string[]? audiences = null)
   {
      AssertTokenIsSigned(tokenResponse.AccessToken, jsonWebKey, audiences);
   }

   public static void AssertIdTokenIsSigned(
      this TokenResponse tokenResponse,
      JsonWebKey jsonWebKey,
      string[]? audiences = null)
   {
      Assert.That(tokenResponse.IdToken, Is.Not.Null);

      AssertTokenIsSigned(tokenResponse.IdToken!, jsonWebKey, audiences);
   }

   public static JwtSecurityToken ParseAccessTokenAsJwtSecurityToken(this TokenResponse tokenResponse)
   {
      var securityToken = new JwtSecurityTokenHandler().ReadToken(tokenResponse.AccessToken);

      Assert.That(securityToken, Is.InstanceOf<JwtSecurityToken>());

      return (JwtSecurityToken)securityToken;
   }

   public static JwtSecurityToken ParseIdTokenAsJwtSecurityToken(this TokenResponse tokenResponse)
   {
      var securityToken = new JwtSecurityTokenHandler().ReadToken(tokenResponse.IdToken);

      Assert.That(securityToken, Is.InstanceOf<JwtSecurityToken>());

      return (JwtSecurityToken)securityToken;
   }

   public static IDictionary<string, StringValues> ParseAccessTokenClaims(this TokenResponse tokenResponse, params string[] names)
   {
      var jwtSecurityToken = tokenResponse.ParseAccessTokenAsJwtSecurityToken();

      return ParseClaims(jwtSecurityToken, names);
   }

   public static Claim? ParseAccessTokenClaim(this TokenResponse tokenResponse, string name)
   {
      var jwtSecurityToken = tokenResponse.ParseAccessTokenAsJwtSecurityToken();

      return jwtSecurityToken.Claims.SingleOrDefault(c => c.Type == name);
   }

   public static IDictionary<string, StringValues> ParseIdTokenClaims(this TokenResponse tokenResponse, params string[] names)
   {
      var jwtSecurityToken = tokenResponse.ParseIdTokenAsJwtSecurityToken();

      return ParseClaims(jwtSecurityToken, names);
   }

   public static IDictionary<string, string?> ParseQueryString(this JsonNode request)
   {
      var bodyBytes = Convert.FromBase64String(request["bodyBase64"]?.GetValue<string>() ?? string.Empty);

      var queryString = HttpUtility.ParseQueryString(Encoding.UTF8.GetString(bodyBytes));

      return queryString.AllKeys
         .OfType<string>()
         .ToDictionary(key => key, key => queryString[key]);
   }

   private static async Task<HttpResponseMessage> PostAsync(
      HttpClient httpClient,
      string path,
      JsonObject body)
   {
      var content = JsonContent.Create(body);

      return await PostAsync(httpClient, path, content);
   }

   private static async Task<HttpResponseMessage> PostAsync(
      HttpClient httpClient,
      string path,
      JsonContent content)
   {
      var httpResponse = await httpClient.PostAsync(path, content);

      httpResponse.EnsureSuccessStatusCode();

      return httpResponse;
   }

   private static void AssertTokenIsSigned(
      string token,
      JsonWebKey jsonWebKey,
      string[]? audiences = null)
   {
      var parameters = new TokenValidationParameters
      {
         IssuerSigningKey = jsonWebKey,
         ValidIssuer = Configuration.IssuerUrl,
         ValidateAudience = audiences is { Length: > 0 },
         ValidAudiences = audiences,
      };

      new JwtSecurityTokenHandler().ValidateToken(
         token,
         parameters,
         out var securityToken);

      Assert.That(securityToken, Is.InstanceOf<JwtSecurityToken>());
   }

   private static void AddScopes(
      this JsonObject body,
      string[]? scopes = null)
   {
      scopes ??= [];

      if (scopes.Length != 0)
      {
         body["scopes"] = new JsonArray(scopes.Select(s => (JsonNode)s).ToArray());
      }
   }

   private static void AddSubject(
      this JsonObject body,
      string? subject = null)
   {
      if (subject != null)
      {
         body["subject"] = subject;
      }
   }

   private static void AddAudiences(
      this JsonObject body,
      string[]? audiences = null)
   {
      if (audiences != null)
      {
         body["audiences"] = new JsonArray(audiences.Select(a => (JsonNode)a).ToArray());
      }
   }

   private static void AddNonce(
      this JsonObject body,
      string? nonce = null)
   {
      if (nonce != null)
      {
         body["nonce"] = nonce;
      }
   }

   private static IDictionary<string, StringValues> ParseClaims(JwtSecurityToken jwtSecurityToken, params string[] names)
   {
      return jwtSecurityToken.Claims
         .Where(c => names.Contains(c.Type))
         .GroupBy(c => c.Type)
         .ToDictionary(
            c => c.Key,
            claims => new StringValues(claims.Select(c => c.Value).ToArray()));
   }
}
