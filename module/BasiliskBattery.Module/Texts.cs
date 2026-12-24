using System;

namespace BasiliskBattery.Module
{
    /// <summary>What to say about a state; shared by the page, the tooltip and the menu.</summary>
    internal static class Texts
    {
        public static string StatusKey(Reading reading)
        {
            switch (reading.Status)
            {
                case ReadStatus.Searching: return "Searching";
                case ReadStatus.NoAnswer: return "NoAnswer";
                case ReadStatus.NotFound: return "NotFound";
            }
            if (reading.Percent == 100) return "Full";
            return reading.Charging == null ? "ChargingUnknown" : reading.IsCharging ? "Charging" : "NotCharging";
        }

        public static string HintKey(Reading reading)
        {
            string status = StatusKey(reading);
            return "Hint." + (status == "NotCharging" && reading.IsWired ? "NotChargingWired" : status);
        }

        /// <summary>At most 63 characters: the notification area cuts the rest.</summary>
        public static string ToolTip(BatteryState state)
        {
            Reading reading = state.Current;
            string status = Strings.Get(StatusKey(reading));
            if (state.Stale != null) return status + " · " + Level(state);
            return reading.Status == ReadStatus.Ok
                ? $"{Protocol.Model(reading.ProductId)} · {reading.Percent}% · {status}"
                : $"Basilisk Battery · {status}";
        }

        /// <summary>Connection and when the mouse was last asked.</summary>
        public static string Connection(BatteryState state)
        {
            if (state.Current.Status == ReadStatus.Searching) return string.Empty;
            string check = Strings.Format("CheckedAt", Time(state.CheckedAt));
            return state.Current.Status == ReadStatus.Ok
                ? Strings.Get(state.Current.IsWired ? "Usb" : "Wireless") + " · " + check
                : check;
        }

        /// <summary>How long the level has been the same: tells a slow charge from no charge.</summary>
        public static string Level(BatteryState state)
        {
            if (state.LastGood == null) return string.Empty;
            if (state.Current.Status != ReadStatus.Ok) return Strings.Format("LastReading", state.LastGood.Percent, Time(state.LastGoodAt));
            return state.PreviousPercent < 0
                ? Strings.Format("Since", state.LastGood.Percent, Time(state.LevelSince))
                : Strings.Format("SinceFrom", state.LastGood.Percent, Time(state.LevelSince), state.PreviousPercent);
        }

        private static string Time(DateTime time) => time.ToString(time.Date == DateTime.Today ? "t" : "g", Strings.Culture);
    }
}
