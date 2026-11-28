namespace XnaDemos.Tests;

/// <summary>LaunchOptions.Parse: the --script flag and the existing --demo/--capture/--frames/--list forms.</summary>
public class LaunchOptionsTests
{
    private const string ScriptError = "--script is only used with --capture <dir>.";

    [Fact]
    public void ScriptAloneIsRejected()
    {
        var ex = Assert.Throws<ArgumentException>(() => LaunchOptions.Parse(new[] { "--script" }));
        Assert.Equal(ScriptError, ex.Message);
    }

    [Fact]
    public void ScriptWithFramesButNoCaptureIsRejected()
    {
        var ex = Assert.Throws<ArgumentException>(() => LaunchOptions.Parse(new[] { "--frames", "5", "--script" }));
        Assert.Equal(ScriptError, ex.Message);
    }

    [Theory]
    [InlineData("--script", "--demo", "snake")]
    [InlineData("--list", "--script")]
    public void ScriptWithoutCaptureIsRejectedWhateverElseIsGiven(params string[] args)
    {
        var ex = Assert.Throws<ArgumentException>(() => LaunchOptions.Parse(args));
        Assert.Equal(ScriptError, ex.Message);
    }

    [Fact]
    public void CaptureFramesScriptSetsScript()
    {
        var o = LaunchOptions.Parse(new[] { "--capture", "d", "--frames", "5", "--script" });
        Assert.True(o.Script);
        Assert.True(o.Capture);
        Assert.Equal("d", o.CaptureDir);
        Assert.Equal(5, o.CaptureFrames);
        Assert.Null(o.DemoId);
        Assert.False(o.List);
    }

    [Fact]
    public void ScriptMayComeFirst()
    {
        var o = LaunchOptions.Parse(new[] { "--script", "--demo", "snake", "--capture", "d", "--frames", "150" });
        Assert.True(o.Script);
        Assert.Equal("snake", o.DemoId);
        Assert.Equal(150, o.CaptureFrames);
    }

    [Fact]
    public void WithoutTheFlagScriptIsFalse()
    {
        var o = LaunchOptions.Parse(new[] { "--capture", "d", "--frames", "5" });
        Assert.False(o.Script);
        Assert.Equal(new LaunchOptions(null, "d", 5, false, false), o);
    }

    [Fact]
    public void NoArgumentsIsNormalPlay()
    {
        var o = LaunchOptions.Parse(Array.Empty<string>());
        Assert.Equal(new LaunchOptions(null, null, 0, false, false), o);
        Assert.False(o.Capture);
    }

    [Fact]
    public void ExistingFormsStillParse()
    {
        Assert.Equal(new LaunchOptions("shmup", null, 0, false, false), LaunchOptions.Parse(new[] { "--demo", "shmup" }));
        Assert.Equal(new LaunchOptions(null, null, 0, true, false), LaunchOptions.Parse(new[] { "--list" }));
        Assert.Equal(new LaunchOptions("ripple", "out", 60, false, false),
            LaunchOptions.Parse(new[] { "--demo", "ripple", "--capture", "out", "--frames", "60" }));
    }

    [Theory]
    [InlineData("--capture needs --frames N.", "--capture", "d")]
    [InlineData("--frames is only used with --capture <dir>.", "--frames", "5")]
    [InlineData("--frames needs a positive whole number.", "--capture", "d", "--frames", "0")]
    [InlineData("--frames needs a positive whole number.", "--capture", "d", "--frames", "x")]
    [InlineData("--frames needs a positive whole number.", "--capture", "d", "--frames")]
    [InlineData("--demo needs a demo id (see --list).", "--demo")]
    [InlineData("--capture needs a directory.", "--capture")]
    public void ExistingErrorsAreUnchanged(string message, params string[] args)
    {
        var ex = Assert.Throws<ArgumentException>(() => LaunchOptions.Parse(args));
        Assert.Equal(message, ex.Message);
    }
}
