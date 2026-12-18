// 원본: villesepp/UnityGameJamTemplate Assets/_TopDownStarter/Scripts/Audio/AudioManager.cs (MIT, Copyright (c) 2026 villesepp)
using UnityEngine;

// 음악, 효과음, UI 소리를 내는 곳 하나. 소리 크기는 PlayerPrefs에 남는다.
// 원본과 다른 점: 소리 크기 기본값을 CoreSettings 값 에셋에서 읽는다(Core 프리팹이 Instantiate될 때 Awake가 돌므로 프리팹의 칸에 넣어 둔다).
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string MasterVolumeKey = "MasterVolume";
    private const string MusicVolumeKey = "MusicVolume";
    private const string SFXVolumeKey = "SFXVolume";
    private const string UIVolumeKey = "UIVolume";

    [Header("값 에셋")]
    [Tooltip("소리 크기 기본값을 담은 값 에셋.")]
    [SerializeField] private CoreSettings settings;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource uiSource;

    private float masterVolume;
    private float musicVolume;
    private float sfxVolume;
    private float uiVolume;

    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float SFXVolume => sfxVolume;
    public float UIVolume => uiVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetDefaultVolumes();
        LoadVolumeSettings();
        ApplyVolumes();
    }

    public void PlayMusic(AudioClip musicClip, bool loop = true)
    {
        if (musicSource == null || musicClip == null)
            return;

        if (musicSource.clip == musicClip && musicSource.isPlaying)
            return;

        musicSource.clip = musicClip;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource == null)
            return;

        musicSource.Stop();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.PlayOneShot(clip);
    }

    public void PlayUI(AudioClip clip)
    {
        if (uiSource == null || clip == null)
            return;

        uiSource.PlayOneShot(clip);
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    public void SetSFXVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    public void SetUIVolume(float value)
    {
        uiVolume = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (musicSource != null)
        {
            musicSource.volume = masterVolume * musicVolume;
        }

        if (sfxSource != null)
        {
            sfxSource.volume = masterVolume * sfxVolume;
        }

        if (uiSource != null)
        {
            uiSource.volume = masterVolume * uiVolume;
        }
    }

    public void SaveVolumeSettings()
    {
        PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        PlayerPrefs.SetFloat(SFXVolumeKey, sfxVolume);
        PlayerPrefs.SetFloat(UIVolumeKey, uiVolume);
        PlayerPrefs.Save();

        Debug.Log("Audio settings saved.");
    }

    private void LoadVolumeSettings()
    {
        masterVolume = PlayerPrefs.GetFloat(MasterVolumeKey, masterVolume);
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SFXVolumeKey, sfxVolume);
        uiVolume = PlayerPrefs.GetFloat(UIVolumeKey, uiVolume);

        Debug.Log("Audio settings loaded.");
    }

    public void ResetVolumeSettings()
    {
        SetDefaultVolumes();

        SaveVolumeSettings();
        ApplyVolumes();
    }

    // 원본 AudioManager.cs:19-28의 필드 기본값과 :152-155의 되돌림 값(1, 0.7, 1, 1)을 CoreSettings에서 읽는다.
    private void SetDefaultVolumes()
    {
        masterVolume = settings.MasterVolume;
        musicVolume = settings.MusicVolume;
        sfxVolume = settings.SFXVolume;
        uiVolume = settings.UIVolume;
    }
}
