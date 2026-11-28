namespace Stackage.OAuth2.Fake.Tests.Services.ProviderClaimsPolicies;

using System.Security.Claims;
using NUnit.Framework;
using Stackage.OAuth2.Fake.Model;
using Stackage.OAuth2.Fake.Services.ProviderClaimsPolicies;

public class DefaultProviderClaimsPolicyTests
{
   [Test]
   public void provider_mode_is_default()
   {
      var testSubject = new DefaultProviderClaimsPolicy();

      Assert.That(testSubject.ProviderMode, Is.EqualTo("Default"));
   }

   [Test]
   public void get_access_token_audiences_does_not_include_resource_of_resource_scope()
   {
      var testSubject = new DefaultProviderClaimsPolicy();

      var audiences = testSubject.GetAccessTokenAudiences((Scope)"openid api://valid-app-id/access_as_user");

      Assert.That(audiences, Is.Empty);
   }

   [Test]
   public void get_access_token_scope_claims_does_not_include_scp_claim_for_resource_scope()
   {
      var testSubject = new DefaultProviderClaimsPolicy();

      var claims = testSubject.GetAccessTokenScopeClaims((Scope)"openid api://valid-app-id/access_as_user");

      Assert.That(claims, Is.Empty);
   }

   [Test]
   public void get_id_token_claims_does_not_include_preferred_username_claim_when_scope_includes_profile()
   {
      var testSubject = new DefaultProviderClaimsPolicy();

      var user = new User(Subject: "valid-subject", Claims: [new Claim("preferred_username", "valid-user@example.com")]);

      var claims = testSubject.GetIdTokenClaims(user, (Scope)"openid profile");

      Assert.That(claims, Has.None.Matches<Claim>(c => c.Type == "preferred_username"));
   }
}
