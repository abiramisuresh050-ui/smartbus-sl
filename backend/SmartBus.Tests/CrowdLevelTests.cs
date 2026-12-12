using SmartBus.Application.Common;

namespace SmartBus.Tests;

public class CrowdLevelTests
{
    [Theory]
    [InlineData(49.9, "Low", "Low")]
    [InlineData(50.0, "Low", "Moderate")]
    [InlineData(48.1, "Moderate", "Moderate")]
    [InlineData(46.3, "Moderate", "Low")]
    [InlineData(85.0, "Moderate", "Crowded")]
    [InlineData(83.0, "Crowded", "Crowded")]
    [InlineData(81.5, "Crowded", "Moderate")]
    [InlineData(48.0, "Crowded", "Moderate")]
    [InlineData(20.0, "Crowded", "Low")]
    [InlineData(63.0, "Medium", "Moderate")] // a label saved before the levels were unified
    public void Classify_AppliesThresholdsWithHysteresis(double rate, string previous, string expected)
    {
        Assert.Equal(expected, CrowdLevels.Classify((decimal)rate, previous));
    }
}
