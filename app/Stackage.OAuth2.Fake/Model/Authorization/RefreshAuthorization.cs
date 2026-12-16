namespace Stackage.OAuth2.Fake.Model.Authorization;

using System;

public record RefreshAuthorization(string RefreshToken, string ClientId, Scope Scope, string Subject, string[]? Audiences = null)
   : IAuthorizationWithCode, IAuthorizationWithAudiences
{
   public string Code => RefreshToken;

   public bool IsAuthenticated => true;

   public int? TokenExpirySeconds => null;

   public static RefreshAuthorization Create(string refreshToken, IAuthorization authorization)
   {
      if (!authorization.IsAuthenticated)
      {
         throw new InvalidOperationException($"{authorization.GetType().Name} has not been authenticated.");
      }

      // Explicit audiences are carried over so that refreshed access tokens have the same aud as the original.
      return new RefreshAuthorization(
         RefreshToken: refreshToken,
         ClientId: authorization.ClientId,
         Scope: authorization.Scope,
         Subject: authorization.Subject,
         Audiences: (authorization as IAuthorizationWithAudiences)?.Audiences);
   }
}
