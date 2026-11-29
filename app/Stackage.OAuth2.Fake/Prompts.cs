namespace Stackage.OAuth2.Fake;

using System;
using System.Collections.Generic;
using System.Linq;

// OpenID Connect Core 1.0 Section 3.1.2.1: prompt is a space delimited, case sensitive list of ASCII string values
public static class Prompts
{
   public const string SelectAccount = "select_account";

   public static IEnumerable<string> Parse(string? prompt) =>
      (prompt ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);

   public static bool Contains(string? prompt, string value) => Parse(prompt).Contains(value);
}
