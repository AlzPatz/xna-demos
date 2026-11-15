using GameTest;

namespace BlackHolesAndAssSteriods.Tests;

internal sealed class RecordingSoundBackend : ISoundBackend
{
    public sealed record LoadCall(string Name, string Path, bool Loop, float Volume);

    public List<LoadCall> Loads { get; } = new();
    public List<string> Played { get; } = new();
    public int Updates { get; private set; }
    public bool Disposed { get; private set; }

    public void Load(string name, string path, bool loop, float volume) => Loads.Add(new LoadCall(name, path, loop, volume));
    public void Play(string name) => Played.Add(name);
    public List<string> Stopped { get; } = new();

    public void Stop(string name) => Stopped.Add(name);
    public void SetVolume(string name, float volume) { }
    public void SetLoop(string name, bool loop) { }
    public void SetMasterVolume(float volume) { }
    public void Update() => Updates++;
    public void Dispose() => Disposed = true;
}

public class SoundManagerTests
{
    private static readonly string[] Expected = { "IM", "BG", "fire2", "thrusters", "explosion", "exphitast" };

    [Fact]
    public void LoadsAllSixFromAssetsAudio()
    {
        var backend = new RecordingSoundBackend();
        var baseDir = Path.Combine("some", "base");
        var sm = SoundManager.Create(() => backend, baseDir);

        Assert.Same(backend, sm.Backend);
        Assert.Equal(Expected.OrderBy(n => n), backend.Loads.Select(l => l.Name).OrderBy(n => n));
        foreach (var load in backend.Loads)
        {
            Assert.Equal(Path.Combine(baseDir, "assets", "audio", load.Name + ".wav"), load.Path);
            Assert.EndsWith(Path.Combine("assets", "audio", load.Name + ".wav"), load.Path);
        }
    }

    [Theory]
    [InlineData("IM", true, 1.0f)]
    [InlineData("BG", true, 1.0f)]
    [InlineData("fire2", false, 0.25f)]
    [InlineData("thrusters", true, 0.25f)]
    [InlineData("explosion", false, 0.25f)]
    [InlineData("exphitast", false, 0.25f)]
    public void LoopAndVolumePerSound(string name, bool loop, float volume)
    {
        var backend = new RecordingSoundBackend();
        SoundManager.Create(() => backend, "base");

        var load = Assert.Single(backend.Loads, l => l.Name == name);
        Assert.Equal(loop, load.Loop);
        Assert.Equal(volume, load.Volume);
    }

    [Fact]
    public void SoundSettingsValues()
    {
        Assert.Equal(1.0f, SoundSettings.IMVolume);
        Assert.Equal(1.0f, SoundSettings.BGVolume);
        Assert.Equal(0.25f, SoundSettings.Fire2Volume);
        Assert.Equal(0.25f, SoundSettings.ThrustersVolume);
        Assert.Equal(0.25f, SoundSettings.ExplosionVolume);
        Assert.Equal(0.25f, SoundSettings.ExphitastVolume);

        Assert.True(SoundSettings.Loops("IM"));
        Assert.True(SoundSettings.Loops("BG"));
        Assert.True(SoundSettings.Loops("thrusters"));
        Assert.False(SoundSettings.Loops("fire2"));
        Assert.False(SoundSettings.Loops("explosion"));
        Assert.False(SoundSettings.Loops("exphitast"));

        foreach (var name in SoundManager.Names)
            Assert.InRange(SoundSettings.Volume(name), 0f, 1f);
    }

    [Fact]
    public void StopAllStopsEverySound()
    {
        var backend = new RecordingSoundBackend();
        var sm = SoundManager.Create(() => backend, "base");
        sm.StopAll();
        Assert.Equal(Expected.OrderBy(n => n), backend.Stopped.OrderBy(n => n));
    }

    [Fact]
    public void ThrowingFactoryFallsBackToSilent()
    {
        SoundManager? sm = null;
        var ex = Record.Exception(() =>
        {
            sm = SoundManager.Create(() => throw new InvalidOperationException("no audio device"), "base");
            sm.Play("BG");
            sm.Update();
            sm.Dispose();
        });

        Assert.Null(ex);
        Assert.NotNull(sm);
        Assert.IsType<SilentSoundBackend>(sm!.Backend);
    }

    [Fact]
    public void PassThroughsReachBackend()
    {
        var backend = new RecordingSoundBackend();
        var sm = SoundManager.Create(() => backend, "base");
        sm.Play("fire2");
        sm.Update();
        sm.Dispose();

        Assert.Equal(new[] { "fire2" }, backend.Played);
        Assert.Equal(1, backend.Updates);
        Assert.True(backend.Disposed);
    }

    [Fact]
    public void AllSoundFilesExistInBuildOutput()
    {
        foreach (var name in Expected)
            Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "assets", "audio", name + ".wav")), name);
    }
}
