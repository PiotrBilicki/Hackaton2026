using UnityEngine;

public class SoundManager : MonoBehaviour
{

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Event Channels")]
    [SerializeField] private SoundBroadcastSO playSFXEvent;

    private bool isPrimary;

    
    [SerializeField] private SoundBroadcastSO playMusicEvent;
    private void Awake()
    {
        isPrimary = true;

        if (playSFXEvent != null)
            playSFXEvent.eventBroadcast += PlaySFX;

        if (playMusicEvent != null)
            playMusicEvent.eventBroadcast += SwitchMusic;
    }

    private void OnDestroy()
    {
        if (!isPrimary)
            return;

        if (playSFXEvent != null)
            playSFXEvent.eventBroadcast -= PlaySFX;

        if (playMusicEvent != null)
            playMusicEvent.eventBroadcast -= SwitchMusic;

    }

    private void PlaySFX(Audio cue)
    {
        if (cue == null || cue.Clip == null)
            return;

        sfxSource.PlayOneShot(
            cue.Clip,
            cue.Volume
        );
    }

    public void PlayMusic(AudioClip clip, bool loop = true)
    {
        if (clip == null)
            return;

        // Don't restart the same track
        if (musicSource.clip == clip && musicSource.isPlaying)
            return;

        musicSource.Stop();

        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public void SwitchMusic(Audio cue)
    {
        Debug.Log("Dfgdf");
        PlayMusic(cue.Clip);
    }
    public void StopMusic()
    {
        musicSource.Stop();
    }

    public void PauseMusic()
    {
        musicSource.Pause();
    }

    public void ResumeMusic()
    {
        musicSource.UnPause();
    }
}

