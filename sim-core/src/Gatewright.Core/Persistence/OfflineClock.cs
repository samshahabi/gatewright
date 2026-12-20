#nullable disable
using System;

namespace Gatewright.Core.Persistence
{
    /// <summary>Pure time logic for offline progress. All times UTC, source is always a parameter.</summary>
    public static class OfflineClock
    {
        /// <summary>Absences shorter than this give no credit.</summary>
        public const double MinSeconds = 60.0;

        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static long ToUnixMs(DateTime utc)
        {
            DateTime u = utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : new DateTime(utc.Ticks, DateTimeKind.Utc);
            return (long)Math.Floor((u - Epoch).TotalMilliseconds);
        }

        /// <summary>Real hours away, 0 if the clock went backwards or SavedAt lies in the future.</summary>
        public static double RealHours(long savedAtMs, DateTime utcNow, out bool backwards)
        {
            long diff = ToUnixMs(utcNow) - savedAtMs;
            backwards = diff < 0;
            if (diff <= 0) return 0.0;
            return diff / 3600000.0;
        }

        public static bool TooShort(double hours) { return hours * 3600.0 < MinSeconds; }

        public static double CapHours(GatewrightParams p, bool adBoost) { return adBoost ? p.AdCapH : p.OffCapH; }
    }
}
