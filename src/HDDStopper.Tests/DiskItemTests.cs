using HDDStopper.Models.Disks;
using HDDStopper.ViewModels.Models;

using Xunit;

namespace HDDStopper.Tests;

public class DiskItemTests
{
    private static DiskItem Create(ulong size = 0, bool isSystem = false, params string[] letters) =>
        new(new DiskInfo { Number = 1, Name = "Model", SizeBytes = size, IsSystem = isSystem, DriveLetters = letters });

    [Fact]
    public void Title_WithLetters_ListsThem() =>
        Assert.Equal("Диск 1 (C:, D:)", Create(0, false, "C:", "D:").Title);

    [Fact]
    public void Title_System_HasSuffix() =>
        Assert.Equal("Диск 1 — системный", Create(0, true).Title);

    [Theory]
    [InlineData(500UL * 1024 * 1024 * 1024, "500 ГБ")]
    [InlineData(2UL * 1024 * 1024 * 1024 * 1024, "2 ТБ")]
    public void SizeText_FormatsUnits(ulong bytes, string expected) =>
        Assert.Equal(expected, Create(bytes).SizeText);

    [Theory]
    [InlineData(SpinState.Spinning, "Вращается")]
    [InlineData(SpinState.Stopped, "Остановлен")]
    [InlineData(SpinState.Unknown, "Неизвестно")]
    public void StatusText_FollowsState(SpinState state, string expected)
    {
        var item = Create();
        item.State = state;
        Assert.Equal(expected, item.StatusText);
    }
}
