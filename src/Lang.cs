using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AudioSwitch
{
    // UI strings. Column order follows Codes: de, en, fr, it, es.
    static class Tr
    {
        public static readonly string[] Codes = { "de", "en", "fr", "it", "es" };
        public static readonly string[] Names = { "Deutsch", "English", "Français", "Italiano", "Español" };

        static int cur = 1;

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "active",    new[] { "Aktiv", "Active", "Actif", "Attivo", "Activo" } },
            { "switch",    new[] { "Umschalten", "Switch", "Activer", "Attiva", "Activar" } },
            { "removeq",   new[] { "Entfernen?", "Remove?", "Retirer ?", "Rimuovere?", "¿Quitar?" } },
            { "clickapp",  new[] { "App anklicken", "Click an app", "Cliquez sur une app", "Clicca su un'app", "Haz clic en una app" } },
            { "add",       new[] { "Gerät hinzufügen", "Add device", "Ajouter un appareil", "Aggiungi dispositivo", "Añadir dispositivo" } },
            { "remove",    new[] { "Gerät entfernen", "Remove device", "Retirer un appareil", "Rimuovi dispositivo", "Quitar dispositivo" } },
            { "pin",       new[] { "Auf diesem Gerät fixieren", "Pin to this device", "Épingler à cet appareil", "Blocca su questo dispositivo", "Fijar a este dispositivo" } },
            { "mute",      new[] { "Stumm schalten", "Mute", "Couper le son", "Disattiva audio", "Silenciar" } },
            { "nomore",    new[] { "Keine weiteren Geräte", "No other devices", "Aucun autre appareil", "Nessun altro dispositivo", "No hay más dispositivos" } },
            { "autostart", new[] { "Mit Windows starten", "Start with Windows", "Lancer au démarrage de Windows", "Avvia con Windows", "Iniciar con Windows" } },
            { "exit",      new[] { "Beenden", "Exit", "Quitter", "Esci", "Salir" } },
            { "language",  new[] { "Sprache", "Language", "Langue", "Lingua", "Idioma" } },
            // Setup
            { "tagline",   new[] { "Wechselt das Ausgabegerät mit einem Klick.", "Switch your audio output with one click.", "Changez de sortie audio en un clic.", "Cambia l'uscita audio con un clic.", "Cambia la salida de audio con un clic." } },
            { "install",   new[] { "Installieren", "Install", "Installer", "Installa", "Instalar" } },
            { "done",      new[] { "AudioSwitch ist installiert. Du findest es im Infobereich der Taskleiste.", "AudioSwitch is installed. You'll find it in the system tray.", "AudioSwitch est installé. Vous le trouverez dans la zone de notification.", "AudioSwitch è installato. Lo trovi nell'area di notifica.", "AudioSwitch está instalado. Lo encontrarás en la bandeja del sistema." } },
            { "failed",    new[] { "Die Installation ist fehlgeschlagen:", "Installation failed:", "L'installation a échoué :", "Installazione non riuscita:", "La instalación ha fallado:" } },
            { "uninstq",   new[] { "AudioSwitch entfernen?", "Remove AudioSwitch?", "Désinstaller AudioSwitch ?", "Rimuovere AudioSwitch?", "¿Desinstalar AudioSwitch?" } },
        };

        public static string Code
        {
            get { return Codes[cur]; }
            set { int i = Array.IndexOf(Codes, (value ?? "").ToLowerInvariant()); if (i >= 0) cur = i; }
        }

        public static string S(string key)
        {
            string[] v;
            return T.TryGetValue(key, out v) ? v[cur] : key;
        }

        public static string SystemDefault()
        {
            string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return Array.IndexOf(Codes, two) >= 0 ? two : "en";
        }

        // The language lives in AudioSwitch.cfg as a "lang<TAB>code" line next to the device list.
        public static string Read(string cfgPath)
        {
            try
            {
                if (File.Exists(cfgPath))
                    foreach (var line in File.ReadAllLines(cfgPath))
                    {
                        var p = line.Split('\t');
                        if (p.Length >= 2 && p[0] == "lang" && Array.IndexOf(Codes, p[1]) >= 0) return p[1];
                    }
            }
            catch { }
            return null;
        }

        public static void Write(string cfgPath, string code)
        {
            var lines = new List<string>();
            lines.Add("lang\t" + code);
            if (File.Exists(cfgPath))
                foreach (var line in File.ReadAllLines(cfgPath))
                    if (!line.StartsWith("lang\t") && line.Length > 0) lines.Add(line);
            File.WriteAllLines(cfgPath, lines.ToArray());
        }
    }
}
