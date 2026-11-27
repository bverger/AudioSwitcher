using System.Globalization;

namespace AudioSwitcher;

public static class Strings
{
    public static readonly (string Code, string DisplayName)[] SupportedLanguages =
    {
        ("auto", "Auto (Windows)"),
        ("en", "English"),
        ("es", "Español"),
        ("fr", "Français"),
        ("de", "Deutsch"),
        ("pt", "Português"),
        ("it", "Italiano")
    };

    private static string _configuredLanguage = "auto";

    public static string ConfiguredLanguage
    {
        get => _configuredLanguage;
        set => _configuredLanguage = string.IsNullOrWhiteSpace(value) ? "auto" : value.ToLowerInvariant();
    }

    public static string ActiveLanguage
    {
        get
        {
            string code = _configuredLanguage == "auto"
                ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant()
                : _configuredLanguage;

            return code is "es" or "fr" or "de" or "pt" or "it" ? code : "en";
        }
    }

    public static string AudioOutput => ActiveLanguage switch
    {
        "es" => "Salida de audio",
        "fr" => "Sortie audio",
        "de" => "Audioausgang",
        "pt" => "Saída de áudio",
        "it" => "Uscita audio",
        _ => "Audio output"
    };

    public static string Volume => ActiveLanguage switch
    {
        "es" => "Volumen",
        "fr" => "Volume",
        "de" => "Lautstärke",
        "pt" => "Volume",
        "it" => "Volume",
        _ => "Volume"
    };

    public static string Muted => ActiveLanguage switch
    {
        "es" => "Mute",
        "fr" => "Muet",
        "de" => "Stumm",
        "pt" => "Mudo",
        "it" => "Muto",
        _ => "Muted"
    };

    public static string MenuHeader => ActiveLanguage switch
    {
        "es" => "Salidas de audio (clic izq. para cambiar)",
        "fr" => "Sorties audio (clic gauche pour changer)",
        "de" => "Audioausgänge (Linksklick zum Wechseln)",
        "pt" => "Saídas de áudio (clique esq. para alternar)",
        "it" => "Uscite audio (clic sinistro per cambiare)",
        _ => "Audio outputs (left-click to switch)"
    };

    public static string NoActiveDevices => ActiveLanguage switch
    {
        "es" => "(No hay dispositivos activos)",
        "fr" => "(Aucun périphérique actif)",
        "de" => "(Keine aktiven Geräte)",
        "pt" => "(Nenhum dispositivo ativo)",
        "it" => "(Nessun dispositivo attivo)",
        _ => "(No active devices)"
    };

    public static string NoDevicesTooltip => ActiveLanguage switch
    {
        "es" => "AudioSwitcher (sin dispositivos)",
        "fr" => "AudioSwitcher (aucun périphérique)",
        "de" => "AudioSwitcher (keine Geräte)",
        "pt" => "AudioSwitcher (sem dispositivos)",
        "it" => "AudioSwitcher (nessun dispositivo)",
        _ => "AudioSwitcher (no devices)"
    };

    public static string CycleDevicesMenu => ActiveLanguage switch
    {
        "es" => "Dispositivos en el ciclo (1 clic)",
        "fr" => "Périphériques dans le cycle (1 clic)",
        "de" => "Geräte im Wechselzyklus (1 Klick)",
        "pt" => "Dispositivos no ciclo (1 clique)",
        "it" => "Dispositivi nel ciclo (1 clic)",
        _ => "Devices in 1-click cycle"
    };

    public static string NoneItem => ActiveLanguage switch
    {
        "es" => "(Ninguno)",
        "fr" => "(Aucun)",
        "de" => "(Keine)",
        "pt" => "(Nenhum)",
        "it" => "(Nessuno)",
        _ => "(None)"
    };

    public static string ShowPopup => ActiveLanguage switch
    {
        "es" => "Mostrar aviso al cambiar",
        "fr" => "Afficher la notification",
        "de" => "Popup beim Wechseln anzeigen",
        "pt" => "Mostrar aviso ao alternar",
        "it" => "Mostra notifica al cambio",
        _ => "Show popup on change"
    };

    public static string StartWithWindows => ActiveLanguage switch
    {
        "es" => "Iniciar con Windows",
        "fr" => "Démarrer avec Windows",
        "de" => "Mit Windows starten",
        "pt" => "Iniciar com o Windows",
        "it" => "Avvia con Windows",
        _ => "Start with Windows"
    };

    public static string LanguageMenu => ActiveLanguage switch
    {
        "es" => "Idioma",
        "fr" => "Langue",
        "de" => "Sprache",
        "pt" => "Idioma",
        "it" => "Lingua",
        _ => "Language"
    };

    public static string Exit => ActiveLanguage switch
    {
        "es" => "Salir",
        "fr" => "Quitter",
        "de" => "Beenden",
        "pt" => "Sair",
        "it" => "Esci",
        _ => "Exit"
    };

    public static string SwitchErrorPrefix => ActiveLanguage switch
    {
        "es" => "No se pudo cambiar el audio: ",
        "fr" => "Impossible de changer l'audio : ",
        "de" => "Audio konnte nicht gewechselt werden: ",
        "pt" => "Não foi possível alterar o áudio: ",
        "it" => "Impossibile cambiare l'audio: ",
        _ => "Could not switch audio: "
    };

    public static string Headphones => ActiveLanguage switch
    {
        "es" => "Auriculares",
        "fr" => "Casque",
        "de" => "Kopfhörer",
        "pt" => "Fones",
        "it" => "Cuffie",
        _ => "Headphones"
    };

    public static string Speakers => ActiveLanguage switch
    {
        "es" => "Altavoces",
        "fr" => "Haut-parleurs",
        "de" => "Lautsprecher",
        "pt" => "Alto-falantes",
        "it" => "Altoparlanti",
        _ => "Speakers"
    };
}
