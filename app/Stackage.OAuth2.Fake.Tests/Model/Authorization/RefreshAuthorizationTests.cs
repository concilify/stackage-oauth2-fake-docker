namespace Stackage.OAuth2.Fake.Tests.Model.Authorization;

using NUnit.Framework;
using Stackage.OAuth2.Fake.Model;
using Stackage.OAuth2.Fake.Model.Authorization;
using Stackage.OAuth2.Fake.Tests.Stubs;

public class RefreshAuthorizationTests
{
   [Test]
   public void create_copies_audiences_from_authorization_with_audiences()
   {
      var authorization = UserAuthorization.Create(clientId: "ValidClientId", scope: (Scope)"offline_access", audience: "ArbitraryAudience");
      authorization.Authenticate("valid-subject");

      var testSubject = RefreshAuthorization.Create("ValidRefreshToken", authorization);

      Assert.That(testSubject.Audiences, Is.EqualTo(new[] { "ArbitraryAudience" }));
   }

   [Test]
   public void create_audiences_are_null_when_authorization_has_no_audiences()
   {
      var authorization = UserAuthorization.Create(clientId: "ValidClientId", scope: (Scope)"offline_access", audience: null);
      authorization.Authenticate("valid-subject");

      var testSubject = RefreshAuthorization.Create("ValidRefreshToken", authorization);

      Assert.That(testSubject.Audiences, Is.Null);
   }

   [Test]
   public void create_audiences_are_null_when_authorization_does_not_support_audiences()
   {
      var authorization = AuthorizationStub.With(scope: (Scope)"offline_access", subject: "valid-subject");

      var testSubject = RefreshAuthorization.Create("ValidRefreshToken", authorization);

      Assert.That(testSubject.Audiences, Is.Null);
   }

   [Test]
   public void create_copies_client_id_scope_and_subject_from_authorization()
   {
      var authorization = UserAuthorization.Create(clientId: "ArbitraryClientId", scope: (Scope)"arbitrary_scope offline_access", audience: null);
      authorization.Authenticate("arbitrary-subject");

      var testSubject = RefreshAuthorization.Create("ArbitraryRefreshToken", authorization);

      Assert.That(testSubject.RefreshToken, Is.EqualTo("ArbitraryRefreshToken"));
      Assert.That(testSubject.ClientId, Is.EqualTo("ArbitraryClientId"));
      Assert.That(testSubject.Scope, Is.SameAs(authorization.Scope));
      Assert.That(testSubject.Subject, Is.EqualTo("arbitrary-subject"));
   }
}
