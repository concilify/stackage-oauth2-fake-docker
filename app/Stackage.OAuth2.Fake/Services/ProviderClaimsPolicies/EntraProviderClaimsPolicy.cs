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
   private const string ScpClaimName = "scp";
   private const string PreferredUsernameClaimName = "preferred_username";
   private const string DefaultPermission = ".default";

   public override string ProviderMode => ProviderModes.Entra;

   public override ImmutableArray<Claim> GetAccessTokenClaims(User user, Scope scope) =>
   [
      .. base.GetAccessTokenClaims(user, scope),
      .. Optional(TidClaimName, user.TenantId),
      .. Optional(OidClaimName, user.ObjectId),
   ];

   // Entra includes preferred_username (used by MSAL as the account username) in the ID token when profile is requested.
   public override ImmutableArray<Claim> GetIdTokenClaims(User user, Scope scope) =>
   [
      .. base.GetIdTokenClaims(user, scope),
      .. Optional(TidClaimName, user.TenantId),
      .. scope.Contains("profile") ? Optional(OidClaimName, user.ObjectId) : [],
      .. scope.Contains("profile") ? user.GetClaims([PreferredUsernameClaimName]) : [],
      .. Optional(XmsEdovClaimName, user.Verified),
   ];

   // Entra derives the audience from the resource of each resource scope, e.g. api://{app-id}/access_as_user has the
   // audience api://{app-id}. The resource is used as given, matching v1 access tokens (the Entra default).
   public override ImmutableArray<string> GetAccessTokenAudiences(Scope scope) =>
   [
      .. scope
         .Select(TryParseResourceScope)
         .OfType<ResourceScope>()
         .Select(resourceScope => resourceScope.Resource)
         .Distinct(StringComparer.Ordinal),
   ];

   // Entra lists the permissions granted for the resource in the scp claim, without the resource prefix, e.g.
   // api://{app-id}/access_as_user gives an scp of access_as_user. The .default scope is excluded, as it stands for
   // every permission consented to, which the fake cannot know.
   public override ImmutableArray<Claim> GetAccessTokenScopeClaims(Scope scope)
   {
      var permissions = scope
         .Select(TryParseResourceScope)
         .OfType<ResourceScope>()
         .Select(resourceScope => resourceScope.Permission)
         .Where(permission => permission != DefaultPermission)
         .Distinct(StringComparer.Ordinal)
         .ToArray();

      return permissions.Length == 0 ? [] : [new Claim(ScpClaimName, string.Join(' ', permissions))];
   }

   // A resource scope takes the form {resource}/{permission}, where the resource is an api:// or https:// URI or a GUID.
   private static ResourceScope? TryParseResourceScope(string scope)
   {
      var separatorIndex = scope.LastIndexOf('/');

      if (separatorIndex <= 0 || separatorIndex == scope.Length - 1)
      {
         return null;
      }

      var resource = scope[..separatorIndex];
      var permission = scope[(separatorIndex + 1)..];

      if (Guid.TryParse(resource, out _))
      {
         return new ResourceScope(resource, permission);
      }

      var isResourceUri = Uri.TryCreate(resource, UriKind.Absolute, out var uri) &&
         uri.Scheme is "api" or "https" &&
         !string.IsNullOrEmpty(uri.Host);

      return isResourceUri ? new ResourceScope(resource, permission) : null;
   }

   private record ResourceScope(string Resource, string Permission);
}
