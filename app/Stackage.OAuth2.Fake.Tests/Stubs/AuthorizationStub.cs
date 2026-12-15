namespace Stackage.OAuth2.Fake.Tests.Stubs;

using Moq;
using Stackage.OAuth2.Fake.Model;
using Stackage.OAuth2.Fake.Model.Authorization;

public static class AuthorizationStub
{
   public static IAuthorization Valid() => With();

   public static IAuthorization Unauthenticated()
   {
      var mock = new Mock<IAuthorization>();

      mock.Setup(m => m.IsAuthenticated).Returns(false);

      return mock.Object;
   }

   public static IAuthorization With(
      string? clientId = null,
      Scope? scope = null,
      string? subject = null)
   {
      clientId ??= "ValidClientId";
      scope ??= Scope.Empty;
      subject ??= string.Empty;

      var mock = new Mock<IAuthorization>();

      mock.Setup(m => m.ClientId).Returns(clientId);
      mock.Setup(m => m.Scope).Returns(scope);
      mock.Setup(m => m.IsAuthenticated).Returns(true);
      mock.Setup(m => m.Subject).Returns(subject);

      return mock.Object;
   }

   public static IAuthorizationWithAudiences WithAudiences(
      string[]? audiences,
      Scope? scope = null)
   {
      scope ??= Scope.Empty;

      var mock = new Mock<IAuthorizationWithAudiences>();

      mock.Setup(m => m.ClientId).Returns("ValidClientId");
      mock.Setup(m => m.Scope).Returns(scope);
      mock.Setup(m => m.IsAuthenticated).Returns(true);
      mock.Setup(m => m.Subject).Returns(string.Empty);
      mock.Setup(m => m.Audiences).Returns(audiences);

      return mock.Object;
   }
}
