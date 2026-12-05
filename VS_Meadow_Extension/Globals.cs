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

        public static string SettingsFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WildernessLabs", ".meadowsettings");
        public static string ExtensionLogFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WildernessLabs", "extension.log");
        public static string FirmwareDownloadsFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WildernessLabs", "Firmware");

        public static CancellationTokenSource DebugDeployTokenSource { get; set; }
    }
}