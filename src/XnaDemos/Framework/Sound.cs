namespace XnaDemos.Framework;

/// <summary>
/// What a demo plays sound through. assetPath is relative to assets/ and includes the extension
/// (sounds can be .wav or .mp3), e.g. "CarPhysicsFarseer/engine.wav".
/// </summary>
public interface ISound
{
    void Load(string name, string assetPath, bool loop);
    void Play(string name);
    void Stop(string name);
    void SetVolume(string name, float volume);
    void SetPitch(string name, float pitch);
    void StopAll();
}

/// <summary>
/// The only seam between the app and the audio library. Update runs every frame and Dispose shuts
/// the backend down.
/// </summary>
public interface ISoundBackend : IDisposable
{
    void Load(string name, string path, bool loop, float volume);
    void Play(string name);
    void Stop(string name);
    void SetVolume(string name, float volume);
    void SetPitch(string name, float pitch);
    void SetLoop(string name, bool loop);
    void SetMasterVolume(float volume);
    void Update();
}

/// <summary>Used when the audio context fails to initialise (e.g. no device); the app still runs (G12).</summary>
public sealed class SilentSoundBackend : ISoundBackend
{
    public void Load(string name, string path, bool loop, float volume) { }
    public void Play(string name) { }
    public void Stop(string name) { }
    public void SetVolume(string name, float volume) { }
    public void SetPitch(string name, float pitch) { }
    public void SetLoop(string name, bool loop) { }
    public void SetMasterVolume(float volume) { }
    public void Update() { }
    public void Dispose() { }
}

/// <summary>The app's one sound manager: names to backend sounds, shared by every demo.</summary>
public sealed class SoundManager : ISound, IDisposable
{
    private readonly string _baseDir;
    private readonly HashSet<string> _loaded = new(StringComparer.Ordinal);

    private SoundManager(ISoundBackend backend, string baseDir)
    {
        Backend = backend;
        _baseDir = baseDir;
    }

    public ISoundBackend Backend { get; }

    public IReadOnlyCollection<string> LoadedNames => _loaded;

    /// <summary>Creates the backend, falling back to <see cref="SilentSoundBackend"/> if it throws (G12).</summary>
    public static SoundManager Create(Func<ISoundBackend> factory, string baseDir)
    {
        ISoundBackend backend;
        try
        {
            backend = factory();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Audio unavailable, running silent: {ex.Message}");
            backend = new SilentSoundBackend();
        }
        return new SoundManager(backend, baseDir);
    }

    public static string PathFor(string baseDir, string assetPath) =>
        Path.Combine(baseDir, "assets", assetPath.Replace('\\', '/'));

    /// <summary>Loads &lt;baseDir&gt;/assets/&lt;assetPath&gt;; a load that throws is reported and skipped.</summary>
    public void Load(string name, string assetPath, bool loop)
    {
        try
        {
            Backend.Load(name, PathFor(_baseDir, assetPath), loop, 1f);
            _loaded.Add(name);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Sound '{name}' ({assetPath}) failed to load: {ex.Message}");
        }
    }

    public void Play(string name) => Backend.Play(name);
    public void Stop(string name) => Backend.Stop(name);
    public void SetVolume(string name, float volume) => Backend.SetVolume(name, volume);
    public void SetPitch(string name, float pitch) => Backend.SetPitch(name, pitch);

    /// <summary>Stops every loaded sound (the shell calls this when a demo exits).</summary>
    public void StopAll()
    {
        foreach (var name in _loaded) Backend.Stop(name);
    }

    public void SetMasterVolume(float volume) => Backend.SetMasterVolume(volume);
    public void Update() => Backend.Update();
    public void Dispose() => Backend.Dispose();
}
