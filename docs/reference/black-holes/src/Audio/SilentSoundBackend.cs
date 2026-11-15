namespace GameTest;

/// <summary>Used when the audio context fails to initialise (e.g. no device); the game still runs.</summary>
public sealed class SilentSoundBackend : ISoundBackend
{
    public void Load(string name, string path, bool loop, float volume) { }
    public void Play(string name) { }
    public void Stop(string name) { }
    public void SetVolume(string name, float volume) { }
    public void SetLoop(string name, bool loop) { }
    public void SetMasterVolume(float volume) { }
    public void Update() { }
    public void Dispose() { }
}
