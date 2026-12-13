using RepairGame.Core.Days;

namespace RepairGame.Core.Tests.Days;

public class GameTimeTests
{
    [Theory]
    [InlineData(540, "09:00")]
    [InlineData(605, "10:05")]
    [InlineData(1019, "16:59")]
    public void Format_ReturnsHoursAndMinutes(int minute, string expected)
    {
        Assert.Equal(expected, GameTime.Format(minute));
    }
}