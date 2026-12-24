using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace BasiliskBattery.Module
{
    /// <summary>UI text in English (default) and Brazilian Portuguese, following the host's language. Every key exists in both tables (tested).</summary>
    internal static class Strings
    {
        internal static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            ["Searching"] = "Looking for the mouse…",
            ["Charging"] = "Charging",
            ["Full"] = "Fully charged",
            ["NotCharging"] = "Not charging",
            ["ChargingUnknown"] = "On",
            ["NoAnswer"] = "No answer",
            ["NotFound"] = "Not connected",
            ["Hint.Searching"] = "The first reading takes a moment.",
            ["Hint.Charging"] = "Power is reaching the mouse. The level rises slowly, so several minutes can pass between two changes.",
            ["Hint.Full"] = "The battery is full.",
            ["Hint.NotCharging"] = "The mouse is running on its battery. If it is on a cable or a dock right now, no power is reaching it: check the cable, the USB port and the contacts.",
            ["Hint.NotChargingWired"] = "The cable is connected, but the mouse says it is not charging. Try another USB port or cable.",
            ["Hint.ChargingUnknown"] = "The mouse gave its level, but not whether it is charging.",
            ["Hint.NoAnswer"] = "The mouse is off, asleep, out of range or on a charging dock, where it can stop answering the receiver. The reading comes back when it answers again: compare the level then to see whether it charged.",
            ["Hint.NotFound"] = "Connect the USB receiver or the cable of a Basilisk V3 Pro or V3 Pro 35K.",
            ["Usb"] = "USB cable",
            ["Wireless"] = "2.4 GHz receiver",
            ["CheckedAt"] = "Checked at {0}",
            ["LastReading"] = "Last reading: {0}% at {1}",
            ["Since"] = "{0}% since {1}",
            ["SinceFrom"] = "{0}% since {1}, was {2}%",
            ["Standalone"] = "The Basilisk Battery app is open too, with an icon of its own. The module replaces it: you can quit the app and turn off its start with Windows.",
            ["Refresh"] = "Refresh now",
        };

        internal static readonly Dictionary<string, string> Pt = new Dictionary<string, string>
        {
            ["Searching"] = "Procurando o mouse…",
            ["Charging"] = "Carregando",
            ["Full"] = "Carga completa",
            ["NotCharging"] = "Não está carregando",
            ["ChargingUnknown"] = "Ligado",
            ["NoAnswer"] = "Sem resposta",
            ["NotFound"] = "Desconectado",
            ["Hint.Searching"] = "A primeira leitura leva um instante.",
            ["Hint.Charging"] = "O mouse está recebendo energia. A carga sobe devagar: podem passar vários minutos entre uma mudança e outra.",
            ["Hint.Full"] = "A bateria está cheia.",
            ["Hint.NotCharging"] = "O mouse está usando a bateria. Se ele está no cabo ou na base agora, a energia não está chegando: confira o cabo, a porta USB e os contatos.",
            ["Hint.NotChargingWired"] = "O cabo está conectado, mas o mouse informa que não está carregando. Tente outra porta USB ou outro cabo.",
            ["Hint.ChargingUnknown"] = "O mouse informou a carga, mas não se está carregando.",
            ["Hint.NoAnswer"] = "O mouse está desligado, em repouso, fora de alcance ou na base de carregamento, onde pode parar de responder ao receptor. A leitura volta quando ele responder de novo: compare a carga nessa hora para saber se carregou.",
            ["Hint.NotFound"] = "Conecte o receptor USB ou o cabo de um Basilisk V3 Pro ou V3 Pro 35K.",
            ["Usb"] = "Cabo USB",
            ["Wireless"] = "Receptor 2,4 GHz",
            ["CheckedAt"] = "Verificado às {0}",
            ["LastReading"] = "Última leitura: {0}% às {1}",
            ["Since"] = "{0}% desde {1}",
            ["SinceFrom"] = "{0}% desde {1}, antes {2}%",
            ["Standalone"] = "O app Basilisk Battery também está aberto, com um ícone próprio. O módulo o substitui: você pode sair do app e desativar o início dele com o Windows.",
            ["Refresh"] = "Atualizar agora",
        };

        private static Dictionary<string, string> _table = En;

        internal static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en");

        internal static void SetLanguage(string language)
        {
            bool portuguese = language != null && language.StartsWith("pt", System.StringComparison.OrdinalIgnoreCase);
            _table = portuguese ? Pt : En;
            Culture = CultureInfo.GetCultureInfo(portuguese ? "pt-BR" : "en");
        }

        /// <summary>The module's data folder is &lt;home&gt;\data\&lt;id&gt;; the host's settings.json sits in &lt;home&gt;.</summary>
        internal static void UseHostLanguage(string dataDirectory)
        {
            string language = null;
            try
            {
                string settings = Path.Combine(dataDirectory, "..", "..", "settings.json");
                if (File.Exists(settings))
                {
                    Match match = Regex.Match(File.ReadAllText(settings), "\"language\"\\s*:\\s*\"([^\"]*)\"");
                    language = match.Success ? match.Groups[1].Value : null;
                }
            }
            catch (IOException) { }
            catch (System.UnauthorizedAccessException) { }
            SetLanguage(language);
        }

        internal static string Get(string key) => _table.TryGetValue(key, out string text) ? text : key;

        internal static string Format(string key, params object[] args) => string.Format(Culture, Get(key), args);
    }
}
