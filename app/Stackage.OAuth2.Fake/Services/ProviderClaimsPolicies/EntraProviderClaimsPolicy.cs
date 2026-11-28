namespace Stackage.OAuth2.Fake.Services.ProviderClaimsPolicies;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Security.Claims;
using Stackage.OAuth2.Fake.Model;

public class EntraProviderClaimsPolicy : DefaultProviderClaimsPolicy
{
   private const string TidClaimName = "tid";
   private const string OidClaimName = "oid";
   private const string XmsEdovClaimName = "xms_edov";

   public override string ProviderMode => ProviderModes.Entra;

   public override ImmutableArray<Claim> GetAccessTokenClaims(User user, Scope scope) =>
   [
      .. base.GetAccessTokenClaims(user, scope),
      .. Optional(TidClaimName, user.TenantId),
      .. Optional(OidClaimName, user.ObjectId),
   ];

   public override ImmutableArray<Claim> GetIdTokenClaims(User user, Scope scope) =>
   [
      .. base.GetIdTokenClaims(user, scope),
      .. Optional(TidClaimName, user.TenantId),
      .. scope.Contains("profile") ? Optional(OidClaimName, user.ObjectId) : [],
      .. Optional(XmsEdovClaimName, user.Verified),
   ];

   // Entra derives the audience from the resource of each resource scope, e.g. api://{app-id}/access_as_user has the
   // audience api://{app-id}. The resource is used as given, matching v1 access tokens (the Entra default).
   public override ImmutableArray<string> GetAccessTokenAudiences(Scope scope) =>
   [
      .. scope
         .Select(TryGetResource)
         .OfType<string>()
         .Distinct(StringComparer.Ordinal),
   ];

   // A resource scope takes the form {resource}/{permission}, where the resource is an api:// or https:// URI or a GUID.
   private static string? TryGetResource(string scope)
   {
      var separatorIndex = scope.LastIndexOf('/');

      if (separatorIndex <= 0 || separatorIndex == scope.Length - 1)
      {
         return null;
      }

      var resource = scope[..separatorIndex];

      if (Guid.TryParse(resource, out _))
      {
         return resource;
      }

      var isResourceUri = Uri.TryCreate(resource, UriKind.Absolute, out var uri) &&
         uri.Scheme is "api" or "https" &&
         !string.IsNullOrEmpty(uri.Host);

      return isResourceUri ? resource : null;
   }
}
