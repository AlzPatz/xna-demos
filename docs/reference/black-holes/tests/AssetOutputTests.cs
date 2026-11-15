namespace BlackHolesAndAssSteriods.Tests;

/// <summary>
/// The app links assets/** as None items with CopyToOutputDirectory; those flow through the
/// ProjectReference into this test output, so their presence here is evidence for the app's output.
/// </summary>
public class AssetOutputTests
{
    [Fact]
    public void ShipTextureIsInOutput() =>
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "assets", "textures", "Ship.png")));

    [Fact]
    public void BackgroundMusicIsInOutput() =>
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "assets", "audio", "BG.wav")));
}
