using static GoldenBoy.Extensions;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioMixer m_audioMixer;
    [SerializeField] private AudioSource _musicSource;
    [SerializeField] private AudioSource _effectsSource;

    public void PlayMusic(AudioClip clip)
    {
        if (_musicSource.clip == clip && _musicSource.isPlaying)
            return;
        _musicSource.clip = clip;
        _musicSource.Play();
    }
    public void PlayEffect(AudioClip clip)
    {
        _effectsSource.PlayOneShot(clip);
    }
    public void SetMasterVolume(float volume)
    {
        m_audioMixer.SetFloat("Master", volume.FloatToDecibels());
    }

    public float GetMasterVolume()
    {
        m_audioMixer.GetFloat("Master", out float masterValueDb);
        return masterValueDb.DecibelsToLinear();
    }

    public void SetMusicVolume(float volume)
    {
        m_audioMixer.SetFloat("Music", volume.FloatToDecibels());
    }

    public float GetMusicVolume()
    {
        m_audioMixer.GetFloat("Music", out float musicValueDb);
        return musicValueDb.DecibelsToLinear();
    }

    public void SetSoundVolume(float volume)
    {
        m_audioMixer.SetFloat("Sound", volume.FloatToDecibels());
    }

    public float GetSoundVolume()
    {
        m_audioMixer.GetFloat("Sound", out float soundValueDb);
        return soundValueDb.DecibelsToLinear();
    }
}