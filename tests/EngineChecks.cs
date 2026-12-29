using System;

namespace VantaGlass
{
    // Pure checks. No windows, desktop host, timers, media devices or settings.
    internal static class EngineChecks
    {
        internal static int Run()
        {
            int checkedCases = 0;
            var flags = new[] { false, true };
            foreach (bool manual in flags)
            foreach (bool locked in flags)
            foreach (bool battery in flags)
            foreach (bool covered in flags)
            foreach (string policy in new[] { "Normal", "Half", "Pause" })
            {
                bool expectedPause = manual || locked || covered || (battery && policy == "Pause");
                string reason = WallpaperEngine.HoldReason(manual, locked, battery, policy, covered);
                double speed = WallpaperEngine.PlaybackRate(battery, policy);
                if (expectedPause != !String.IsNullOrEmpty(reason) ||
                    (!expectedPause && speed != (battery && policy == "Half" ? .5 : 1.0)))
                    throw new InvalidOperationException(String.Format(
                        "Unexpected playback policy for manual={0}, locked={1}, battery={2}, covered={3}, mode={4}.",
                        manual, locked, battery, covered, policy));
                checkedCases++;
            }
            return checkedCases;
        }
    }
}
