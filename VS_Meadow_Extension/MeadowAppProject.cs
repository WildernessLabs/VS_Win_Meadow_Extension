using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Meadow
{
    /// <summary>
    /// Decides from the files on disk whether a project is a Meadow app that can be deployed.
    /// </summary>
    internal static class MeadowAppProject
    {
        public static bool LooksLikeMeadowApp(string projectFile, string projectDirectory)
        {
            var hasMeadowConfig = File.Exists(Path.Combine(projectDirectory, "meadow.config.yaml"));
            var hasAppConfig = File.Exists(Path.Combine(projectDirectory, "app.config.yaml"));

            if (!hasMeadowConfig || !hasAppConfig)
            {
                return false;
            }

            try
            {
                var doc = XDocument.Load(projectFile);
                var sdk = doc.Root?.Attribute("Sdk")?.Value;

                var hasMeadowSdk = !string.IsNullOrWhiteSpace(sdk)
                    && sdk.IndexOf("Meadow.Sdk", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!hasMeadowSdk)
                {
                    hasMeadowSdk = doc
                        .Descendants()
                        .Any(x => x.Name.LocalName == "Import"
                            && x.Attribute("Sdk")?.Value?.IndexOf("Meadow.Sdk", StringComparison.OrdinalIgnoreCase) >= 0);
                }

                var assemblyName = doc
                    .Descendants()
                    .FirstOrDefault(x => x.Name.LocalName == "AssemblyName")
                    ?.Value
                    ?.Trim();

                var isAppAssembly = string.Equals(assemblyName, "App", StringComparison.OrdinalIgnoreCase);

                return hasMeadowSdk && isAppAssembly;
            }
            catch
            {
                return false;
            }
        }
    }
}
