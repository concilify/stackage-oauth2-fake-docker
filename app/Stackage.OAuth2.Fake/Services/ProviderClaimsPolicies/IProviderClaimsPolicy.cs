namespace Stackage.OAuth2.Fake.Services.ProviderClaimsPolicies;

using System.Collections.Immutable;
using System.Security.Claims;
using Stackage.OAuth2.Fake.Model;

public interface IProviderClaimsPolicy
{
   string ProviderMode { get; }

   ImmutableArray<Claim> GetAccessTokenClaims(User user, Scope scope);

   ImmutableArray<Claim> GetIdTokenClaims(User user, Scope scope);

   // Used only when the authorization does not specify audiences explicitly (e.g. via the audience parameter).
   ImmutableArray<string> GetAccessTokenAudiences(Scope scope);

   // Added to the access token whether or not the user is known, as they depend only on the requested scope.
   ImmutableArray<Claim> GetAccessTokenScopeClaims(Scope scope);
}
