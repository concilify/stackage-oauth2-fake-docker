namespace Stackage.OAuth2.Fake.Tests.Services.ProviderClaimsPolicies;

using System.Security.Claims;
using NUnit.Framework;
using Shouldly;
using Stackage.OAuth2.Fake.Model;
using Stackage.OAuth2.Fake.Services.ProviderClaimsPolicies;

public class EntraProviderClaimsPolicyTests
{
   [Test]
   public void provider_mode_is_entra()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      Assert.That(testSubject.ProviderMode, Is.EqualTo("Entra"));
   }

   [Test]
   public void get_access_token_claims_includes_tid_claim_when_user_has_tenant_id()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [], TenantId: "ArbitraryTenantId");

      var claims = testSubject.GetAccessTokenClaims(user, Scope.Empty);

      claims.ShouldContain(c => c.Type == "tid" && c.Value == "ArbitraryTenantId");
   }

   [Test]
   public void get_access_token_claims_does_not_include_tid_claim_when_user_has_no_tenant_id()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: []);

      var claims = testSubject.GetAccessTokenClaims(user, Scope.Empty);

      claims.ShouldNotContain(c => c.Type == "tid");
   }

   [Test]
   public void get_access_token_claims_includes_oid_claim_when_user_has_object_id()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [], ObjectId: "ArbitraryObjectId");

      var claims = testSubject.GetAccessTokenClaims(user, Scope.Empty);

      claims.ShouldContain(c => c.Type == "oid" && c.Value == "ArbitraryObjectId");
   }

   [Test]
   public void get_access_token_claims_does_not_include_oid_claim_when_user_has_no_object_id()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: []);

      var claims = testSubject.GetAccessTokenClaims(user, Scope.Empty);

      claims.ShouldNotContain(c => c.Type == "oid");
   }

   [Test]
   public void get_id_token_claims_includes_tid_claim_when_user_has_tenant_id()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [], TenantId: "ArbitraryTenantId");

      var claims = testSubject.GetIdTokenClaims(user, Scope.Empty);

      claims.ShouldContain(c => c.Type == "tid" && c.Value == "ArbitraryTenantId");
   }

   [Test]
   public void get_id_token_claims_does_not_include_tid_claim_when_user_has_no_tenant_id()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: []);

      var claims = testSubject.GetIdTokenClaims(user, Scope.Empty);

      claims.ShouldNotContain(c => c.Type == "tid");
   }

   [Test]
   public void get_id_token_claims_includes_oid_claim_when_user_has_object_id_and_scope_includes_profile()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [], ObjectId: "ArbitraryObjectId");

      var claims = testSubject.GetIdTokenClaims(user, (Scope)"profile");

      claims.ShouldContain(c => c.Type == "oid" && c.Value == "ArbitraryObjectId");
   }

   [Test]
   public void get_id_token_claims_does_not_include_oid_claim_when_scope_does_not_include_profile()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [], ObjectId: "ArbitraryObjectId");

      var claims = testSubject.GetIdTokenClaims(user, Scope.Empty);

      claims.ShouldNotContain(c => c.Type == "oid");
   }

   [Test]
   public void get_id_token_claims_does_not_include_oid_claim_when_user_has_no_object_id()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: []);

      var claims = testSubject.GetIdTokenClaims(user, (Scope)"profile");

      claims.ShouldNotContain(c => c.Type == "oid");
   }

   [Test]
   public void get_id_token_claims_includes_preferred_username_claim_when_user_has_preferred_username_and_scope_includes_profile()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [new Claim("preferred_username", "arbitrary-user@example.com")]);

      var claims = testSubject.GetIdTokenClaims(user, (Scope)"openid profile");

      claims.ShouldContain(c => c.Type == "preferred_username" && c.Value == "arbitrary-user@example.com");
   }

   [Test]
   public void get_id_token_claims_does_not_include_preferred_username_claim_when_scope_does_not_include_profile()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [new Claim("preferred_username", "valid-user@example.com")]);

      var claims = testSubject.GetIdTokenClaims(user, (Scope)"openid");

      claims.ShouldNotContain(c => c.Type == "preferred_username");
   }

   [Test]
   public void get_id_token_claims_does_not_include_preferred_username_claim_when_user_has_no_preferred_username()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: []);

      var claims = testSubject.GetIdTokenClaims(user, (Scope)"openid profile");

      claims.ShouldNotContain(c => c.Type == "preferred_username");
   }

   [Test]
   public void get_access_token_claims_includes_preferred_username_claim_when_user_has_preferred_username()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [new Claim("preferred_username", "arbitrary-user@example.com")]);

      var claims = testSubject.GetAccessTokenClaims(user, Scope.Empty);

      claims.ShouldContain(c => c.Type == "preferred_username" && c.Value == "arbitrary-user@example.com");
   }

   [TestCase(true, "true")]
   [TestCase(false, "false")]
   public void get_id_token_claims_includes_xms_edov_claim_when_user_has_verified(bool verified, string expectedValue)
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [], Verified: verified);

      var claims = testSubject.GetIdTokenClaims(user, Scope.Empty);

      claims.ShouldContain(c => c.Type == "xms_edov" && c.Value == expectedValue && c.ValueType == ClaimValueTypes.Boolean);
   }

   [Test]
   public void get_id_token_claims_does_not_include_xms_edov_claim_when_user_has_no_verified()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: []);

      var claims = testSubject.GetIdTokenClaims(user, Scope.Empty);

      claims.ShouldNotContain(c => c.Type == "xms_edov");
   }

   [Test]
   public void get_access_token_claims_does_not_include_xms_edov_claim_when_user_has_verified()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var user = new User(Subject: "arbitrary-subject", Claims: [], Verified: true);

      var claims = testSubject.GetAccessTokenClaims(user, Scope.Empty);

      claims.ShouldNotContain(c => c.Type == "xms_edov");
   }

   [TestCase("api://9c3e4f7a-2b1d-4e6f-8a5c-1d2e3f4a5b6c/access_as_user", "api://9c3e4f7a-2b1d-4e6f-8a5c-1d2e3f4a5b6c")]
   [TestCase("api://arbitrary.example.com/arbitrary-api/access_as_user", "api://arbitrary.example.com/arbitrary-api")]
   [TestCase("https://arbitrary.example.com/Arbitrary.Read", "https://arbitrary.example.com")]
   [TestCase("https://arbitrary.example.com/.default", "https://arbitrary.example.com")]
   [TestCase("9c3e4f7a-2b1d-4e6f-8a5c-1d2e3f4a5b6c/access_as_user", "9c3e4f7a-2b1d-4e6f-8a5c-1d2e3f4a5b6c")]
   public void get_access_token_audiences_includes_resource_of_resource_scope(string scope, string expectedAudience)
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var audiences = testSubject.GetAccessTokenAudiences((Scope)scope);

      audiences.ShouldBe([expectedAudience]);
   }

   [TestCase("openid")]
   [TestCase("profile")]
   [TestCase("email")]
   [TestCase("offline_access")]
   [TestCase("valid_scope")]
   [TestCase("api://")]
   [TestCase("api://arbitrary-app-id/")]
   [TestCase("/access_as_user")]
   [TestCase("http://unsupported-scheme.example.com/access_as_user")]
   [TestCase("unsupported://arbitrary.example.com/access_as_user")]
   [TestCase("invalid-resource/access_as_user")]
   public void get_access_token_audiences_excludes_scope_that_is_not_a_resource_scope(string scope)
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var audiences = testSubject.GetAccessTokenAudiences((Scope)scope);

      audiences.ShouldBeEmpty();
   }

   [Test]
   public void get_access_token_audiences_includes_each_distinct_resource_once()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var scope = (Scope)"openid profile api://arbitrary-app-a/access_as_user api://arbitrary-app-a/Arbitrary.Write api://arbitrary-app-b/access_as_user";

      var audiences = testSubject.GetAccessTokenAudiences(scope);

      audiences.ShouldBe(["api://arbitrary-app-a", "api://arbitrary-app-b"], ignoreOrder: true);
   }

   [TestCase("api://arbitrary-app-id/access_as_user", "access_as_user")]
   [TestCase("https://arbitrary.example.com/Arbitrary.Read", "Arbitrary.Read")]
   [TestCase("9c3e4f7a-2b1d-4e6f-8a5c-1d2e3f4a5b6c/access_as_user", "access_as_user")]
   public void get_access_token_scope_claims_includes_scp_claim_with_permission_of_resource_scope(string scope, string expectedScp)
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var claims = testSubject.GetAccessTokenScopeClaims((Scope)scope);

      claims.ShouldHaveSingleItem();
      claims[0].Type.ShouldBe("scp");
      claims[0].Value.ShouldBe(expectedScp);
   }

   [Test]
   public void get_access_token_scope_claims_includes_scp_claim_with_each_distinct_permission_separated_by_space()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var scope = (Scope)"openid profile offline_access api://arbitrary-app-a/Arbitrary.Read api://arbitrary-app-a/Arbitrary.Write api://arbitrary-app-b/Arbitrary.Read";

      var claims = testSubject.GetAccessTokenScopeClaims(scope);

      claims.ShouldHaveSingleItem();
      claims[0].Value.Split(' ').ShouldBe(["Arbitrary.Read", "Arbitrary.Write"], ignoreOrder: true);
   }

   [Test]
   public void get_access_token_scope_claims_excludes_default_permission_from_scp_claim()
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var claims = testSubject.GetAccessTokenScopeClaims((Scope)"api://arbitrary-app-id/.default api://arbitrary-app-id/access_as_user");

      claims.ShouldHaveSingleItem();
      claims[0].Value.ShouldBe("access_as_user");
   }

   [TestCase("openid profile email offline_access")]
   [TestCase("valid_scope")]
   [TestCase("https://valid.example.com/.default")]
   [TestCase("http://unsupported-scheme.example.com/access_as_user")]
   public void get_access_token_scope_claims_does_not_include_scp_claim_when_there_are_no_resource_permissions(string scope)
   {
      var testSubject = new EntraProviderClaimsPolicy();

      var claims = testSubject.GetAccessTokenScopeClaims((Scope)scope);

      claims.ShouldBeEmpty();
   }
}
