using XnaDemos.Framework;

namespace XnaDemos.Tests;

public class SoundTests
{
    [Fact]
    public void ThrowingFactoryFallsBackToSilent()
    {
        SoundManager? sm = null;
        var ex = Record.Exception(() =>
        {
            sm = SoundManager.Create(() => throw new InvalidOperationException("no audio device"), "base");
            sm.Load("x", "Demo/x.wav", false);
            sm.Play("x");
            sm.SetPitch("x", 1.5f);
            sm.StopAll();
            sm.Update();
            sm.Dispose();
        });

        Assert.Null(ex);
        Assert.NotNull(sm);
        Assert.IsType<SilentSoundBackend>(sm!.Backend);
    }

    [Fact]
    public void SetPitchReachesBackend()
    {
        var backend = new RecordingSoundBackend();
        var sm = SoundManager.Create(() => backend, "base");
        sm.SetPitch("x", 1.5f);
        Assert.Equal(new[] { ("x", 1.5f) }, backend.Pitches.ToArray());
    }

    [Fact]
    public void LoadResolvesUnderAssetsWithExtension()
    {
        var backend = new RecordingSoundBackend();
        var baseDir = Path.Combine("some", "base");
        var sm = SoundManager.Create(() => backend, baseDir);
        sm.Load("engine", "CarPhysicsFarseer/engine.wav", true);

        var load = Assert.Single(backend.Loads);
        Assert.Equal("engine", load.Name);
        Assert.Equal(Path.Combine(baseDir, "assets", "CarPhysicsFarseer/engine.wav"), load.Path);
        Assert.True(load.Loop);
    }

    [Fact]
    public void StopAllStopsEveryLoadedName()
    {
        var backend = new RecordingSoundBackend();
        var sm = SoundManager.Create(() => backend, "base");
        sm.Load("a", "A/a.wav", false);
        sm.Load("b", "B/b.mp3", true);
        sm.Load("a", "A/a.wav", false); // reloaded: still stopped once
        sm.StopAll();
        Assert.Equal(new[] { "a", "b" }, backend.Stopped.OrderBy(n => n).ToArray());
    }

    [Fact]
    public void LoadThatThrowsIsCaughtAndNotRemembered()
    {
        var backend = new ThrowingLoadBackend();
        var sm = SoundManager.Create(() => backend, "base");
        var ex = Record.Exception(() => sm.Load("bad", "Nope/bad.wav", false));
        Assert.Null(ex);
        Assert.Empty(sm.LoadedNames);
    }

    [Fact]
    public void PassThroughsReachBackend()
    {
        var backend = new RecordingSoundBackend();
        var sm = SoundManager.Create(() => backend, "base");
        Assert.Same(backend, sm.Backend);
        sm.Play("fire");
        sm.Stop("fire");
        sm.Update();
        sm.Dispose();

        Assert.Equal(new[] { "fire" }, backend.Played.ToArray());
        Assert.Equal(new[] { "fire" }, backend.Stopped.ToArray());
        Assert.Equal(1, backend.Updates);
        Assert.True(backend.Disposed);
    }

    [Fact]
    public void MiniAudioBackendLivesInHost()
    {
        var t = typeof(XnaDemos.Host.MiniAudioSoundBackend);
        Assert.Equal("XnaDemos.Host", t.Namespace);
        Assert.True(typeof(ISoundBackend).IsAssignableFrom(t));
        Assert.NotNull(t.GetMethod(nameof(ISoundBackend.SetPitch)));
    }

    private sealed class ThrowingLoadBackend : ISoundBackend
    {
        public void Load(string name, string path, bool loop, float volume) => throw new FileNotFoundException(path);
        public void Play(string name) { }
        public void Stop(string name) { }
        public void SetVolume(string name, float volume) { }
        public void SetPitch(string name, float pitch) { }
        public void SetLoop(string name, bool loop) { }
        public void SetMasterVolume(float volume) { }
        public void Update() { }
        public void Dispose() { }
    }
}
