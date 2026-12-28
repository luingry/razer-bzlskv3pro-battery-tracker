using System;
using System.Threading;

namespace BasiliskBattery.Module
{
    /// <summary>The app in src/, which can run next to this module.</summary>
    internal static class StandaloneApp
    {
        /// <summary>Held by the app (src/main.cpp) while it runs.</summary>
        private const string MutexName = @"Local\BasiliskBattery.SingleInstance";

        public static bool IsRunning() => IsHeld(MutexName);

        internal static bool IsHeld(string mutexName)
        {
            try
            {
                if (!Mutex.TryOpenExisting(mutexName, out Mutex mutex)) return false;
                mutex.Dispose();
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true; // It exists, but belongs to an app running with other rights (as administrator).
            }
        }
    }
}
