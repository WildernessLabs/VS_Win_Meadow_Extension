using Xunit;

namespace Meadow.Tests
{
    public class MeadowDeviceInfoTests
    {
        [Fact]
        public void DisplayNameShowsTheDeviceAndPort() =>
            Assert.Equal("Meadow Device [COM4]", MeadowDeviceInfo.FromPort("COM4").DisplayName);

        [Fact]
        public void DisplayNameFallsBackToThePort() =>
            Assert.Equal("COM4", new MeadowDeviceInfo { Port = "COM4" }.DisplayName);

        [Fact]
        public void DisplayNameCopesWithNoPort() =>
            Assert.Equal("Unknown", new MeadowDeviceInfo().DisplayName);
    }
}
