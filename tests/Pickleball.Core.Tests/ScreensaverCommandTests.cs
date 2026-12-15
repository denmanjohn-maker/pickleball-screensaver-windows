using Pickleball.Core;

namespace Pickleball.Core.Tests;

public class ScreensaverCommandTests
{
    [Fact]
    public void NoArgumentsOpensOptions() =>
        Assert.Equal(new ScreensaverCommand(ScreensaverMode.Configure, 0), ScreensaverCommand.Parse([]));

    [Theory]
    [InlineData("/s")]
    [InlineData("/S")]
    [InlineData("-s")]
    [InlineData(" /s ")]
    public void SRunsFullScreen(string arg) =>
        Assert.Equal(ScreensaverMode.Fullscreen, ScreensaverCommand.Parse([arg]).Mode);

    [Fact]
    public void PreviewTakesTheHandleFromTheNextArgument() =>
        Assert.Equal(new ScreensaverCommand(ScreensaverMode.Preview, 123456), ScreensaverCommand.Parse(["/p", "123456"]));

    [Theory]
    [InlineData("/p:654321")]
    [InlineData("/P:654321")]
    [InlineData("-p654321")]
    public void PreviewTakesAnAttachedHandle(string arg) =>
        Assert.Equal(new ScreensaverCommand(ScreensaverMode.Preview, 654321), ScreensaverCommand.Parse([arg]));

    [Theory]
    [InlineData(new object[] { new[] { "/p" } })]
    [InlineData(new object[] { new[] { "/p", "0" } })]
    [InlineData(new object[] { new[] { "/p", "abc" } })]
    [InlineData(new object[] { new[] { "/p", "-5" } })]
    public void PreviewWithoutAUsableHandleIsInvalid(string[] args) =>
        Assert.Equal(new ScreensaverCommand(ScreensaverMode.Invalid, 0), ScreensaverCommand.Parse(args));

    [Fact]
    public void PreviewReadsHandlesWithTheHighBitSet()
    {
        var command = ScreensaverCommand.Parse(["/p", ulong.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        Assert.Equal(ScreensaverMode.Preview, command.Mode);
        Assert.Equal(unchecked((nint)ulong.MaxValue), command.WindowHandle);
    }

    [Theory]
    [InlineData(new[] { "/c" }, 0)]
    [InlineData(new[] { "/c:4242" }, 4242)]
    [InlineData(new[] { "/C", "4242" }, 4242)]
    [InlineData(new[] { "/c:notahandle" }, 0)]
    public void ConfigureKeepsAnOptionalOwner(string[] args, long owner) =>
        Assert.Equal(new ScreensaverCommand(ScreensaverMode.Configure, (nint)owner), ScreensaverCommand.Parse(args));

    [Theory]
    [InlineData("/a")]
    [InlineData("hello")]
    [InlineData("/")]
    [InlineData("")]
    public void UnknownArgumentsOpenOptions(string arg) =>
        Assert.Equal(new ScreensaverCommand(ScreensaverMode.Configure, 0), ScreensaverCommand.Parse([arg]));
}
