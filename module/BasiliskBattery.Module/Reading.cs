using System;

namespace BasiliskBattery.Module
{
    internal enum ReadStatus
    {
        /// <summary>Nothing was read yet.</summary>
        Searching,
        Ok,
        /// <summary>A supported mouse or receiver is there, but it did not answer (off, asleep, out of range).</summary>
        NoAnswer,
        /// <summary>No supported mouse or receiver is connected.</summary>
        NotFound,
    }

    /// <summary>One answer from the mouse. Immutable, so it can cross threads.</summary>
    internal sealed class Reading
    {
        public Reading(ReadStatus status, int percent = -1, bool? charging = null, ushort pid = 0, int error = 0)
        {
            Status = status;
            Percent = percent;
            Charging = charging;
            ProductId = pid;
            Error = error;
        }

        public ReadStatus Status { get; }
        public int Percent { get; }
        /// <summary>Null when the mouse gave the level but not the charging state.</summary>
        public bool? Charging { get; }
        public ushort ProductId { get; }
        public int Error { get; }
        public bool IsCharging => Charging == true;
        public bool IsWired => Protocol.Wired(ProductId);
    }

    /// <summary>What the page, the tray icon and the menu show. UI thread only.</summary>
    internal sealed class BatteryState
    {
        public Reading Current { get; private set; } = new Reading(ReadStatus.Searching);
        public DateTime CheckedAt { get; private set; }

        /// <summary>Last valid reading; kept while the mouse does not answer, and always shown with its time.</summary>
        public Reading LastGood { get; private set; }
        public DateTime LastGoodAt { get; private set; }

        /// <summary>The last level while the mouse is connected but silent (off, asleep, on a charging dock); always drawn as old.</summary>
        public Reading Stale => Current.Status == ReadStatus.NoAnswer ? LastGood : null;

        /// <summary>Level before the last change seen, or -1; <see cref="LevelSince"/> is when the current one was first read.</summary>
        public int PreviousPercent { get; private set; } = -1;
        public DateTime LevelSince { get; private set; }

        public event EventHandler Changed;

        public void Apply(Reading reading, DateTime now)
        {
            Current = reading;
            CheckedAt = now;
            if (reading.Status == ReadStatus.Ok)
            {
                if (LastGood == null || LastGood.Percent != reading.Percent)
                {
                    PreviousPercent = LastGood?.Percent ?? -1;
                    LevelSince = now;
                }
                LastGood = reading;
                LastGoodAt = now;
            }
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
