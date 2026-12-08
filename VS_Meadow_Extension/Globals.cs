using System;
using System.IO;
using System.Threading;

namespace Meadow
{
    public static class Globals
    {
        public const string AssemblyVersion = "3.0.0.0";

        public const string MeadowCapability = "Meadow";

        public static bool DebugOrDeployInProgress { get; set; } = false;

        /// <summary>
        /// Serial port of the device the last debug launch used. The debug adapter holds that port open for the
        /// whole session, so nothing else (such as the device status probe) may open it.
        /// </summary>
        public static string ActiveDebugPort { get; set; }

        /// <summary>
        /// MSBuild property file written for the running debug session. It is only needed while the adapter
        /// starts, and is deleted when the session ends.
        /// </summary>
        public static string ActiveDebugPropertyFile { get; set; }

        /// <summary>
        /// Deletes the property file of the finished session, and any left behind by sessions that never got to
        /// clean up (older than a day, so a file another running instance still needs is left alone).
        /// </summary>
        public static void DeletePropertyFiles(bool onlyStale)
        {
            try
            {
                var finished = ActiveDebugPropertyFile;
                ActiveDebugPropertyFile = null;
                if (!string.IsNullOrEmpty(finished) && File.Exists(finished))
                {
                    File.Delete(finished);
                }

                if (!onlyStale)
                {
                    return;
                }

                foreach (var file in Directory.GetFiles(Path.GetTempPath(), "meadow_debug_*.props"))
                {
                    try
                    {
                        if (File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-1))
                        {
                            File.Delete(file);
                        }
                    }
                    catch (IOException) { /* in use, leave it */ }
                    catch (UnauthorizedAccessException) { /* not ours to delete */ }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Meadow] Could not delete property files: {ex.Message}");
            }
        }

        public static string SettingsFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WildernessLabs", ".meadowsettings");
        public static string ExtensionLogFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WildernessLabs", "extension.log");
        public static string FirmwareDownloadsFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WildernessLabs", "Firmware");

        public static CancellationTokenSource DebugDeployTokenSource { get; set; }
    }
}