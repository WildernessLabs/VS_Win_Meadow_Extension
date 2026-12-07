using System;
using System.IO;
using Xunit;

namespace Meadow.Tests
{
    public sealed class MeadowAppProjectTests : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        public MeadowAppProjectTests() => Directory.CreateDirectory(directory);

        public void Dispose() => Directory.Delete(directory, true);

        private bool Check(string projectXml, bool meadowConfig = true, bool appConfig = true)
        {
            var projectFile = Path.Combine(directory, "App.csproj");
            File.WriteAllText(projectFile, projectXml);
            if (meadowConfig) File.WriteAllText(Path.Combine(directory, "meadow.config.yaml"), "");
            if (appConfig) File.WriteAllText(Path.Combine(directory, "app.config.yaml"), "");

            return MeadowAppProject.LooksLikeMeadowApp(projectFile, directory);
        }

        private static string Project(string framework, string sdk = "Meadow.Sdk/1.1.0", string assemblyName = "App") =>
            $"<Project Sdk=\"{sdk}\"><PropertyGroup><TargetFramework>{framework}</TargetFramework>" +
            $"<AssemblyName>{assemblyName}</AssemblyName></PropertyGroup></Project>";

        [Theory]
        [InlineData("netstandard2.1")]
        [InlineData("net10.0")]
        public void AppsForBothMeadowOsGenerationsAreAccepted(string framework) => Assert.True(Check(Project(framework)));

        [Fact]
        public void LibraryAssemblyIsRejected() => Assert.False(Check(Project("net10.0", assemblyName: "Sensors.Motion")));

        [Fact]
        public void OtherSdkIsRejected() => Assert.False(Check(Project("net10.0", sdk: "Microsoft.NET.Sdk")));

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public void BothConfigFilesAreRequired(bool meadowConfig, bool appConfig) =>
            Assert.False(Check(Project("net10.0"), meadowConfig, appConfig));

        [Fact]
        public void UnreadableProjectIsRejected() => Assert.False(Check("<Project"));
    }
}
