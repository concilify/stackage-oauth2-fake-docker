namespace Stackage.OAuth2.Fake.Endpoints;

using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using Microsoft.Extensions.Primitives;
using Stackage.OAuth2.Fake.Model;

// Renders the account picker shown when the authorization request includes prompt=select_account. The form submits back to
// the authorization endpoint with the chosen email as login_hint and without select_account, so the request then proceeds as
// though login_hint had been given (or, when left blank, as though the default subject had been used).
public static class SelectAccountPage
{
   public const string LoginHintInputName = "login_hint";

   public static string Render(
      string formAction,
      IEnumerable<KeyValuePair<string, StringValues>> query,
      string? loginHint,
      IEnumerable<User> users)
   {
      var hiddenInputs = new StringBuilder();

      foreach (var (name, values) in GetForwardedParameters(query))
      {
         foreach (var value in values)
         {
            hiddenInputs.Append($"""
                        <input type="hidden" name="{Encode(name)}" value="{Encode(value ?? string.Empty)}">

               """);
         }
      }

      var options = new StringBuilder();

      foreach (var account in GetAccounts(users))
      {
         options.Append($"""
                           <li role="option" data-value="{Encode(account.Email)}" data-search="{Encode(account.SearchText)}"><span class="name">{Encode(account.DisplayName)}</span><span class="email">{Encode(account.Email)}</span></li>

            """);
      }

      return $$"""
         <!doctype html>
         <html lang="en">
         <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Select an account</title>
            <style>
               :root { color-scheme: light dark; --bg: #f5f5f7; --card: #fff; --text: #1d1d1f; --muted: #6e6e73; --border: #d2d2d7; --accent: #0067c0; --hover: #e8f0fb; }
               @media (prefers-color-scheme: dark) { :root { --bg: #1c1c1e; --card: #2c2c2e; --text: #f5f5f7; --muted: #a1a1a6; --border: #48484a; --accent: #4ca2f5; --hover: #3a3a3c; } }
               * { box-sizing: border-box; }
               body { margin: 0; min-height: 100vh; display: flex; align-items: center; justify-content: center; padding: 16px; background: var(--bg); color: var(--text); font: 15px/1.4 system-ui, -apple-system, "Segoe UI", sans-serif; }
               main { width: 100%; max-width: 420px; background: var(--card); border: 1px solid var(--border); border-radius: 12px; padding: 28px; }
               h1 { margin: 0 0 4px; font-size: 22px; }
               p { margin: 0 0 20px; color: var(--muted); }
               label { display: block; margin-bottom: 6px; font-weight: 600; }
               .combobox { position: relative; }
               input[type=text] { width: 100%; padding: 10px 12px; font: inherit; color: inherit; background: transparent; border: 1px solid var(--border); border-radius: 8px; }
               input[type=text]:focus { outline: 2px solid var(--accent); outline-offset: -1px; }
               ul { position: absolute; z-index: 1; left: 0; right: 0; margin: 4px 0 0; padding: 4px; list-style: none; max-height: 260px; overflow-y: auto; background: var(--card); border: 1px solid var(--border); border-radius: 8px; box-shadow: 0 6px 20px rgb(0 0 0 / 0.15); }
               ul[hidden] { display: none; }
               li { display: flex; flex-direction: column; padding: 8px 10px; border-radius: 6px; cursor: pointer; }
               li[hidden] { display: none; }
               li[aria-selected=true], li:hover { background: var(--hover); }
               li .email { color: var(--muted); font-size: 13px; }
               .hint { margin: 8px 0 20px; font-size: 13px; color: var(--muted); }
               button { width: 100%; padding: 10px; font: inherit; font-weight: 600; color: #fff; background: var(--accent); border: 0; border-radius: 8px; cursor: pointer; }
            </style>
         </head>
         <body>
            <main>
               <h1>Select an account</h1>
               <p>Stackage OAuth2 Fake</p>
               <form method="get" action="{{Encode(formAction)}}">
         {{hiddenInputs}}         <label for="login_hint">Email</label>
                  <div class="combobox">
                     <input type="text" id="login_hint" name="{{LoginHintInputName}}" value="{{Encode(loginHint ?? string.Empty)}}" autocomplete="off" autofocus
                        role="combobox" aria-autocomplete="list" aria-expanded="false" aria-controls="accounts" placeholder="Type to filter accounts">
                     <ul id="accounts" role="listbox" hidden>
         {{options}}            </ul>
                  </div>
                  <div class="hint">Leave blank to sign in as the default subject.</div>
                  <button type="submit">Continue</button>
               </form>
            </main>
            <script>
               (() => {
                  const input = document.getElementById("login_hint");
                  const list = document.getElementById("accounts");
                  const options = Array.from(list.querySelectorAll("li"));
                  let active = -1;

                  const visible = () => options.filter(o => !o.hidden);

                  const setActive = index => {
                     const items = visible();
                     options.forEach(o => o.setAttribute("aria-selected", "false"));
                     active = items.length === 0 ? -1 : (index + items.length) % items.length;
                     if (active >= 0) {
                        items[active].setAttribute("aria-selected", "true");
                        items[active].scrollIntoView({ block: "nearest" });
                     }
                  };

                  const open = showAll => {
                     const term = input.value.trim().toLowerCase();
                     options.forEach(o => { o.hidden = !showAll && term !== "" && !o.dataset.search.includes(term); });
                     const any = visible().length > 0;
                     list.hidden = !any;
                     input.setAttribute("aria-expanded", String(any));
                     setActive(Math.max(0, visible().findIndex(o => o.dataset.value.toLowerCase() === term)));
                  };

                  const close = () => {
                     list.hidden = true;
                     input.setAttribute("aria-expanded", "false");
                     active = -1;
                  };

                  const choose = option => {
                     input.value = option.dataset.value;
                     close();
                  };

                  // On focus every account is shown, so a preselected login_hint doesn't hide the others
                  input.addEventListener("focus", () => { input.select(); open(true); });
                  input.addEventListener("input", () => open(false));
                  input.addEventListener("blur", () => setTimeout(close, 150));
                  input.addEventListener("keydown", e => {
                     if (e.key === "ArrowDown" || e.key === "ArrowUp") {
                        e.preventDefault();
                        if (list.hidden) { open(true); return; }
                        setActive(active + (e.key === "ArrowDown" ? 1 : -1));
                     } else if (e.key === "Enter" && !list.hidden && active >= 0) {
                        e.preventDefault();
                        choose(visible()[active]);
                     } else if (e.key === "Escape") {
                        close();
                     }
                  });
                  options.forEach(o => o.addEventListener("mousedown", e => { e.preventDefault(); choose(o); }));
               })();
            </script>
         </body>
         </html>

         """;
   }

   // Every parameter of the original request is forwarded, except login_hint (replaced by the input) and select_account
   // (removed from prompt, so that submitting the form doesn't show this page again)
   private static IEnumerable<KeyValuePair<string, StringValues>> GetForwardedParameters(IEnumerable<KeyValuePair<string, StringValues>> query)
   {
      foreach (var (name, values) in query)
      {
         if (name == LoginHintInputName)
         {
            continue;
         }

         if (name == "prompt")
         {
            var remaining = string.Join(' ', values.SelectMany(Prompts.Parse).Where(p => p != Prompts.SelectAccount));

            if (remaining.Length != 0)
            {
               yield return new KeyValuePair<string, StringValues>(name, remaining);
            }

            continue;
         }

         yield return new KeyValuePair<string, StringValues>(name, values);
      }
   }

   // Accounts are chosen by email because that is what login_hint is matched against
   private static IEnumerable<Account> GetAccounts(IEnumerable<User> users)
   {
      foreach (var user in users)
      {
         var email = user.GetClaims(["email"]).FirstOrDefault()?.Value;

         if (string.IsNullOrWhiteSpace(email))
         {
            continue;
         }

         var displayName = user.GetClaims(["name"]).FirstOrDefault()?.Value ?? user.GetClaims(["nickname"]).FirstOrDefault()?.Value ?? user.Subject;

         // Filtering matches only the fields shown for each account, so a match is always visible in the list
         var searchText = string.Join(' ', displayName, email).ToLowerInvariant();

         yield return new Account(email, displayName, searchText);
      }
   }

   private static string Encode(string value) => WebUtility.HtmlEncode(value);

   private record Account(string Email, string DisplayName, string SearchText);
}
