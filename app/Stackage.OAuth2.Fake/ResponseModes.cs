namespace Stackage.OAuth2.Fake;

// OAuth 2.0 Multiple Response Type Encoding Practices: how authorization response parameters are returned to the client
public static class ResponseModes
{
   public const string Query = "query";

   public const string Fragment = "fragment";

   public static readonly string[] Supported = [Query, Fragment];
}
