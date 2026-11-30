using System.Net;

namespace Shop.Web;

/// <summary>Мінімальна HTML-розмітка з доступними (accessible) підписами для рольових локаторів.</summary>
internal static class Pages
{
    private const string Style = """
        <style>
          body{font-family:system-ui,sans-serif;max-width:28rem;margin:3rem auto;padding:0 1rem}
          label{display:block;margin-top:1rem} input{width:100%;padding:.4rem}
          button{margin-top:1rem;padding:.5rem 1rem} [role=alert]{color:#b00020;margin-top:1rem}
        </style>
        """;

    public static string Login(string? error, string email = "") => $$"""
        <!doctype html>
        <html lang="en"><head><meta charset="utf-8"><title>Sign in · Shop</title>{{Style}}</head>
        <body>
          <h1>Sign in</h1>
          <form method="post" action="/login" id="login-form">
            <label for="email">Email</label>
            <input id="email" name="email" type="email" autocomplete="username" value="{{WebUtility.HtmlEncode(email)}}">
            <label for="password">Password</label>
            <input id="password" name="password" type="password" autocomplete="current-password">
            <button type="submit">Sign in</button>
          </form>
          {{(error is null ? "" : $"<div role=\"alert\" id=\"login-error\">{WebUtility.HtmlEncode(error)}</div>")}}
        </body></html>
        """;

    public static string Dashboard(string email) => $$"""
        <!doctype html>
        <html lang="en"><head><meta charset="utf-8"><title>Dashboard · Shop</title>{{Style}}</head>
        <body>
          <h1>Dashboard</h1>
          <p id="greeting" aria-live="polite">Loading…</p>
          <form method="post" action="/logout"><button type="submit">Sign out</button></form>
          <script>
            fetch('/api/me').then(r => r.json()).then(me => {
              document.getElementById('greeting').textContent = 'Welcome, ' + me.email;
            });
          </script>
        </body></html>
        """;
}
