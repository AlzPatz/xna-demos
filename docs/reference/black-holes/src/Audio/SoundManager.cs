namespace GameTest;

/// <summary>Loads the game's sounds by name and forwards to the active backend.</summary>
public sealed class SoundManager : IDisposable
{
    public static readonly string[] Names = { "IM", "BG", "fire2", "thrusters", "explosion", "exphitast" };

    public ISoundBackend Backend { get; }

    private SoundManager(ISoundBackend backend)
    {
        Backend = backend;
    }

    public static bool IsMusic(string name) => name == "IM" || name == "BG";

    /// <summary>
    /// Creates the backend (falling back to <see cref="SilentSoundBackend"/> if it throws)
    /// and loads every sound from {baseDir}/assets/audio/{name}.wav.
    /// </summary>
    public static SoundManager Create(Func<ISoundBackend> factory, string baseDir)
    {
        ISoundBackend backend;
        try
        {
            backend = factory();
        }
        catch (Exception)
        {
            backend = new SilentSoundBackend();
        }

        var manager = new SoundManager(backend);
        foreach (var name in Names)
            backend.Load(name, Path.Combine(baseDir, "assets", "audio", name + ".wav"), SoundSettings.Loops(name), SoundSettings.Volume(name));
        return manager;
    }

    public void Play(string name) => Backend.Play(name);
    public void Stop(string name) => Backend.Stop(name);

    /// <summary>Stops every sound; safe whether or not each one is playing (used on exit).</summary>
    public void StopAll()
    {
        foreach (var name in Names) Backend.Stop(name);
    }

    public void SetVolume(string name, float volume) => Backend.SetVolume(name, volume);
    public void SetMasterVolume(float volume) => Backend.SetMasterVolume(volume);
    public void Update() => Backend.Update();
    public void Dispose() => Backend.Dispose();
}
