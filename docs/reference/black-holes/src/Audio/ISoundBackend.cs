namespace GameTest;

/// <summary>
/// The only seam between the game and the audio library. Update runs every frame and
/// Dispose shuts the backend down (AudioContext.Update/Deinitialize for MiniAudioEx).
/// </summary>
public interface ISoundBackend : IDisposable
{
    void Load(string name, string path, bool loop, float volume);
    void Play(string name);
    void Stop(string name);
    void SetVolume(string name, float volume);
    void SetLoop(string name, bool loop);
    void SetMasterVolume(float volume);
    void Update();
}
