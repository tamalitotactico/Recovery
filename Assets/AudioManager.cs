using UnityEngine;
using UnityEngine.Audio;
using System.Collections;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Mixer Principal")]
    [SerializeField] private AudioMixer mainMixer;

    [Header("Canales del Juego")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource voiceSource;

    [Header("Configuración general")]
    [SerializeField] private bool dontDestroyOnLoad = true;

    private readonly Dictionary<string, AudioSource> channelMap = new Dictionary<string, AudioSource>();
    private Coroutine fadeCoroutine;

    void Awake()
    {
        // Singleton seguro
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);

        // Asignar canales
        channelMap["Music"] = musicSource;
        channelMap["SFX"] = sfxSource;
        channelMap["Voice"] = voiceSource;

        // Asegurar que el volumen inicial sea 0 dB (por defecto)
        SetMixerVolume("MusicVol", 0f);
        SetMixerVolume("SFXVol", 0f);
        SetMixerVolume("VoiceVol", 0f);
    }

    //───────────────────────────────────────────────────────────────────────────────
    #region ► REPRODUCCIÓN DE AUDIO
    public void Play(string channel, AudioClip clip, bool loop = false, float volume = 1f)
    {
        if (!channelMap.ContainsKey(channel) || clip == null)
        {
            Debug.LogWarning($"AudioManager: canal '{channel}' o clip nulo.");
            return;
        }

        AudioSource src = channelMap[channel];
        src.loop = loop;
        src.volume = volume;

        if (loop)
        {
            src.clip = clip;
            src.Play();
        }
        else
        {
            src.PlayOneShot(clip, volume);
        }
    }

    /// <summary>
    /// Reproduce un clip creando un AudioSource temporal (no se interrumpe ni depende del canal SFX).
    /// </summary>
    public void PlayTemporary(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        GameObject temp = new GameObject($"TempSFX_{clip.name}");
        AudioSource tempSource = temp.AddComponent<AudioSource>();

        // Configuración básica
        tempSource.clip = clip;
        tempSource.volume = volume;
        tempSource.outputAudioMixerGroup = sfxSource != null ? sfxSource.outputAudioMixerGroup : null;

        tempSource.Play();
        Destroy(temp, clip.length);
    }

    /// <summary>
    /// Reproduce un clip 3D temporal en una posición del mundo.
    /// </summary>
    public void PlayAtPosition(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;

        GameObject temp = new GameObject($"TempSFX3D_{clip.name}");
        temp.transform.position = position;

        AudioSource tempSource = temp.AddComponent<AudioSource>();
        tempSource.clip = clip;
        tempSource.volume = volume;
        tempSource.spatialBlend = 1f; // 3D
        tempSource.minDistance = 1f;
        tempSource.maxDistance = 25f;
        tempSource.outputAudioMixerGroup = sfxSource != null ? sfxSource.outputAudioMixerGroup : null;

        tempSource.Play();
        Destroy(temp, clip.length);
    }

    public void Stop(string channel)
    {
        if (channelMap.TryGetValue(channel, out var src))
            src.Stop();
    }

    public bool IsPlaying(string channel)
    {
        return channelMap.TryGetValue(channel, out var src) && src.isPlaying;
    }
    #endregion
    //───────────────────────────────────────────────────────────────────────────────

    #region ► FADES DE MÚSICA
    public void FadeMusic(AudioClip newClip, float fadeTime = 1.5f)
    {
        if (musicSource == null) return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeMusicRoutine(newClip, fadeTime));
    }

    private IEnumerator FadeMusicRoutine(AudioClip newClip, float fadeTime)
    {
        float startVolume;
        musicSource.outputAudioMixerGroup.audioMixer.GetFloat("MusicVol", out startVolume);
        startVolume = Mathf.Pow(10f, startVolume / 20f); // Convertir dB → volumen lineal

        // Fade out
        for (float t = 0; t < fadeTime; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVolume, 0, t / fadeTime);
            yield return null;
        }

        musicSource.Stop();
        musicSource.clip = newClip;
        musicSource.Play();

        // Fade in
        for (float t = 0; t < fadeTime; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(0, 1, t / fadeTime);
            yield return null;
        }

        musicSource.volume = 1f;
    }
    #endregion
    //───────────────────────────────────────────────────────────────────────────────

    #region ► CONTROL DE MIXER
    public void SetMixerVolume(string parameterName, float dB)
    {
        if (mainMixer != null)
            mainMixer.SetFloat(parameterName, dB);
    }

    public void SetVolumeNormalized(string parameterName, float normalizedValue)
    {
        // normalizedValue entre 0.0001 y 1 → convertir a dB
        float dB = Mathf.Log10(Mathf.Clamp(normalizedValue, 0.0001f, 1f)) * 20f;
        SetMixerVolume(parameterName, dB);
    }

    public float GetMixerVolume(string parameterName)
    {
        if (mainMixer != null && mainMixer.GetFloat(parameterName, out float value))
            return value;
        return 0f;
    }
    #endregion
    //───────────────────────────────────────────────────────────────────────────────
}
