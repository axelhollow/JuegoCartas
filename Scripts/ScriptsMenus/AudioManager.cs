using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Audio Clips")]
    public AudioClip[] musicClips;
    public List<AudioClip> sfxClips;

    private readonly Dictionary<string, AudioClip> sfxDict = new();

    // MainMenu normally supplies the persistent instance. When entering the
    // board directly, use the configured, inactive copy in SampleScene.
    public static void EnsureForBoard()
    {
        if (Instance) return;
        var local = FindObjectOfType<AudioManager>(true);
        if (local && !local.gameObject.activeSelf)
            local.gameObject.SetActive(true);
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (sfxClips != null)
            foreach (var clip in sfxClips)
                if (clip && !sfxDict.ContainsKey(clip.name))
                    sfxDict.Add(clip.name, clip);

        SetMusicVolume(PlayerPrefs.GetFloat("MusicVolume", 0.5f));
        SetSFXVolume(PlayerPrefs.GetFloat("SFXVolume", 0.5f));
    }

    private void Start()
    {
        if (Instance == this) PlayMusic(0);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayMusic(int index)
    {
        if (!musicSource || musicClips == null || index < 0 || index >= musicClips.Length || !musicClips[index])
            return;
        musicSource.clip = musicClips[index];
        musicSource.Play();
    }

    // Audio feedback must never interrupt a purchase, drag or sale.
    public static void TryPlaySFX(string name)
    {
        if (Instance) Instance.PlaySFX(name);
    }

    public void PlaySFX(string name)
    {
        if (!sfxSource || !sfxSource.isActiveAndEnabled) return;
        if (sfxDict.TryGetValue(name, out var clip) && clip)
            sfxSource.PlayOneShot(clip);
        else
            Debug.LogWarning("SFX no encontrado: " + name);
    }

    public void SetMusicVolume(float volume) { if (musicSource) musicSource.volume = volume; }
    public void SetSFXVolume(float volume) { if (sfxSource) sfxSource.volume = volume; }
    public void StopMusic() { if (musicSource) musicSource.Stop(); }
}
