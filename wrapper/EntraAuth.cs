using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EwonFlexySdPrep;

/// <summary>
/// Barrière d'authentification Microsoft Entra ID exécutée au démarrage.
///
/// Flux OAuth 2.0 « Authorization Code + PKCE » sur boucle locale, ouvert dans le
/// navigateur système. Aucune dépendance externe : MSAL n'est pas compatible avec le
/// trimming de l'exe, au même titre que WinForms et WPF (cf. <see cref="UpdateProgressDialog"/>).
/// Le flux est rejoué à chaque démarrage, l'authentification du poste restant assurée
/// par la session du navigateur (SSO) sans ressaisie systématique.
///
/// L'App Registration est mono-tenant : seul un compte du tenant Clauger peut mener le
/// flux à son terme, ce qui vaut autorisation « tous les utilisateurs Clauger » sans
/// contrôle de rôle. La distribution n'étant pas protégée, seule la preuve de connexion
/// est requise : le jeton, reçu directement d'Entra en TLS, n'est pas re-validé.
/// </summary>
static class EntraAuth
{
    // App Registration Entra « ewon-flexy-sd-desktop » : client public (Mobile and
    // desktop), mono-tenant (comptes Clauger), redirect URI « http://localhost » (port
    // ignoré par Entra), « Allow public client flows » = Oui. Aucun secret.
    const string ClientId = "87dc8068-5596-4217-8991-06058588baf5";
    const string TenantId = "b5ef3a2e-706b-4bd0-85c8-b094ce3c94fa";

    // Scopes OpenID de base : seule la connexion au tenant importe, pas l'accès à une API.
    const string Scope = "openid profile";
    static readonly TimeSpan SignInTimeout = TimeSpan.FromMinutes(5);

    static string Authority => $"https://login.microsoftonline.com/{TenantId}/oauth2/v2.0";

    /// <summary>
    /// Ouvre la connexion Entra et renvoie vrai si l'utilisateur s'est authentifié.
    /// Renvoie faux si le flux échoue, expire ou est annulé — l'appelant refuse alors
    /// de démarrer l'application.
    /// </summary>
    public static async Task<bool> EnsureSignedInAsync()
    {
        try
        {
            var (verifier, challenge) = CreatePkcePair();
            var redirectUri = $"http://localhost:{GetFreeLoopbackPort()}/";

            using var listener = new HttpListener();
            listener.Prefixes.Add(redirectUri);
            listener.Start();

            var state = RandomUrlToken(32);
            var authorizeUrl =
                $"{Authority}/authorize?client_id={ClientId}" +
                $"&response_type=code&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                $"&response_mode=query&scope={Uri.EscapeDataString(Scope)}" +
                $"&state={state}&code_challenge={challenge}&code_challenge_method=S256" +
                "&prompt=select_account";

            Process.Start(new ProcessStartInfo(authorizeUrl) { UseShellExecute = true });

            var code = await WaitForCodeAsync(listener, state);
            if (code == null) return false;

            return await RedeemCodeAsync(code, verifier, redirectUri);
        }
        catch
        {
            // Réseau indisponible, port refusé, réponse inattendue : toute erreur vaut
            // « non authentifié », l'appelant affiche alors le message et quitte.
            return false;
        }
    }

    /// <summary>
    /// Attend la redirection d'Entra sur la boucle locale et en extrait le code
    /// d'autorisation. Renvoie null en cas d'expiration, d'erreur renvoyée par Entra
    /// ou d'un <c>state</c> ne correspondant pas à celui émis (protection CSRF).
    /// </summary>
    static async Task<string?> WaitForCodeAsync(HttpListener listener, string expectedState)
    {
        var contextTask = listener.GetContextAsync();
        if (await Task.WhenAny(contextTask, Task.Delay(SignInTimeout)) != contextTask)
            return null;

        var context = await contextTask;
        var query = context.Request.QueryString;
        var error = query["error"];
        var code = query["code"];
        var state = query["state"];

        RespondAndClose(context, error == null && code != null && state == expectedState
            ? WrapperText.Get("SignInSuccess")
            : WrapperText.Get("SignInFailed"));

        if (error != null || state != expectedState) return null;
        return code;
    }

    /// <summary>
    /// Échange le code d'autorisation contre un jeton au point de terminaison « token ».
    /// Un succès HTTP porteur d'un jeton vaut authentification.
    /// </summary>
    static async Task<bool> RedeemCodeAsync(string code, string verifier, string redirectUri)
    {
        using var http = new HttpClient();
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = ClientId,
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri,
            ["code_verifier"] = verifier,
            ["scope"] = Scope,
        });

        using var response = await http.PostAsync($"{Authority}/token", form);
        if (!response.IsSuccessStatusCode) return false;

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("access_token", out _)
            || doc.RootElement.TryGetProperty("id_token", out _);
    }

    /// <summary>Écrit une page de confirmation dans l'onglet du navigateur puis ferme la réponse.</summary>
    static void RespondAndClose(HttpListenerContext context, string message)
    {
        var html = Encoding.UTF8.GetBytes(
            $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head>" +
            $"<body style=\"font-family:Segoe UI,sans-serif;text-align:center;margin-top:3em\">" +
            $"<p>{WebUtility.HtmlEncode(message)}</p></body></html>");
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.OutputStream.Write(html, 0, html.Length);
        context.Response.Close();
    }

    /// <summary>Génère le couple PKCE (verifier aléatoire, challenge = SHA-256 base64url du verifier).</summary>
    static (string verifier, string challenge) CreatePkcePair()
    {
        var verifier = RandomUrlToken(64);
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        return (verifier, challenge);
    }

    static string RandomUrlToken(int byteCount) => Base64Url(RandomNumberGenerator.GetBytes(byteCount));

    static string Base64Url(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Réserve puis libère un port de boucle locale pour le laisser au <see cref="HttpListener"/>.</summary>
    static int GetFreeLoopbackPort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }
}
