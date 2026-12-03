using System.Globalization;

namespace EwonFlexySdPrep;

/// <summary>
/// Textes affichés par le wrapper, dans la langue de Windows (FR/EN/ES/IT), le français
/// par défaut comme dans l'application.
/// </summary>
static class WrapperText
{
    const string DefaultLanguage = "fr";

    static readonly Dictionary<string, Dictionary<string, string>> Strings = new()
    {
        ["fr"] = new()
        {
            ["CheckingTitle"] = "Recherche de mise à jour…",
            ["CheckingDetail"] = "Connexion au serveur de mises à jour",
            ["UpdateTitle"] = "Mise à jour vers la version {0}",
            ["DownloadProgress"] = "Téléchargement : {0:F1} Mo sur {1:F1} Mo",
            ["DownloadProgressUnknownSize"] = "Téléchargement : {0:F1} Mo",
            ["SignInSuccess"] = "Connexion réussie. Vous pouvez fermer cet onglet et revenir à l'application.",
            ["SignInFailed"] = "Échec de la connexion. Vous pouvez fermer cet onglet.",
            ["AuthFailedTitle"] = "Connexion requise",
            ["AuthFailedDetail"] = "Cette application nécessite le réseau Clauger et une authentification Microsoft Entra. Vérifiez votre connexion au réseau Clauger, puis relancez l'application.",
        },
        ["en"] = new()
        {
            ["CheckingTitle"] = "Checking for updates…",
            ["CheckingDetail"] = "Connecting to the update server",
            ["UpdateTitle"] = "Updating to version {0}",
            ["DownloadProgress"] = "Downloading: {0:F1} MB of {1:F1} MB",
            ["DownloadProgressUnknownSize"] = "Downloading: {0:F1} MB",
            ["SignInSuccess"] = "Signed in successfully. You can close this tab and return to the application.",
            ["SignInFailed"] = "Sign-in failed. You can close this tab.",
            ["AuthFailedTitle"] = "Sign-in required",
            ["AuthFailedDetail"] = "This application requires the Clauger network and Microsoft Entra authentication. Check your connection to the Clauger network, then restart the application.",
        },
        ["es"] = new()
        {
            ["CheckingTitle"] = "Buscando actualizaciones…",
            ["CheckingDetail"] = "Conectando con el servidor de actualizaciones",
            ["UpdateTitle"] = "Actualización a la versión {0}",
            ["DownloadProgress"] = "Descargando: {0:F1} MB de {1:F1} MB",
            ["DownloadProgressUnknownSize"] = "Descargando: {0:F1} MB",
            ["SignInSuccess"] = "Conexión correcta. Puede cerrar esta pestaña y volver a la aplicación.",
            ["SignInFailed"] = "Error de conexión. Puede cerrar esta pestaña.",
            ["AuthFailedTitle"] = "Conexión requerida",
            ["AuthFailedDetail"] = "Esta aplicación requiere la red Clauger y la autenticación de Microsoft Entra. Compruebe su conexión a la red Clauger y reinicie la aplicación.",
        },
        ["it"] = new()
        {
            ["CheckingTitle"] = "Ricerca aggiornamenti…",
            ["CheckingDetail"] = "Connessione al server degli aggiornamenti",
            ["UpdateTitle"] = "Aggiornamento alla versione {0}",
            ["DownloadProgress"] = "Download: {0:F1} MB di {1:F1} MB",
            ["DownloadProgressUnknownSize"] = "Download: {0:F1} MB",
            ["SignInSuccess"] = "Accesso riuscito. Puoi chiudere questa scheda e tornare all'applicazione.",
            ["SignInFailed"] = "Accesso non riuscito. Puoi chiudere questa scheda.",
            ["AuthFailedTitle"] = "Accesso richiesto",
            ["AuthFailedDetail"] = "Questa applicazione richiede la rete Clauger e l'autenticazione Microsoft Entra. Verifica la connessione alla rete Clauger, quindi riavvia l'applicazione.",
        },
    };

    public static string Get(string key)
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var strings = Strings.TryGetValue(language, out var found) ? found : Strings[DefaultLanguage];
        return strings[key];
    }
}
