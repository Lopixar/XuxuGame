using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// All the sound of the game. Clips are loaded by name from Resources/Audio,
// so any of them can be replaced by another file with the same name.
public class GameAudio : MonoBehaviour
{
    private const string MasterKey = "Audio_Master";
    private const string MusicKey = "Audio_Music";
    private const string EffectsKey = "Audio_Effects";
    private const string MutedKey = "Audio_Muted";

    // The music stays in the background, below the effects.
    private const float MusicLevel = 0.6f;
    private const int Voices = 12;

    private static GameAudio instance;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    private AudioSource music;
    private AudioSource[] voices;
    private int nextVoice;

    public static float Master
    {
        get => PlayerPrefs.GetFloat(MasterKey, 1f);
        set => Store(MasterKey, value);
    }

    public static float Music
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.6f);
        set => Store(MusicKey, value);
    }

    public static float Effects
    {
        get => PlayerPrefs.GetFloat(EffectsKey, 0.8f);
        set => Store(EffectsKey, value);
    }

    public static bool Muted
    {
        get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
            Instance.ApplyMusicVolume();
        }
    }

    private static void Store(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
        Instance.ApplyMusicVolume();
    }

    private static GameAudio Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("GameAudio");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GameAudio>();
            }
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // In GameScene the level menu decides which music plays.
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
        {
            PlayMusic("music_menu");
        }
    }

    private void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;

        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }

        ApplyMusicVolume();
    }

    private void ApplyMusicVolume()
    {
        music.volume = Muted ? 0f : Master * Music * MusicLevel;
    }

    private AudioClip Clip(string clipName)
    {
        if (!clips.TryGetValue(clipName, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + clipName);
            if (clip == null)
            {
                Debug.LogWarning("GameAudio: missing clip Resources/Audio/" + clipName);
            }
            clips[clipName] = clip;
        }
        return clip;
    }

    // minGap stops many towers or enemies from stacking the same sound into noise.
    public static void Play(string clipName, float volume = 1f, float pitchVariation = 0f, float minGap = 0.05f)
    {
        GameAudio audio = Instance;
        if (Muted || (audio.lastPlayed.TryGetValue(clipName, out float last) && Time.unscaledTime - last < minGap))
        {
            return;
        }

        AudioClip clip = audio.Clip(clipName);
        if (clip == null)
        {
            return;
        }

        audio.lastPlayed[clipName] = Time.unscaledTime;
        AudioSource voice = audio.voices[audio.nextVoice];
        audio.nextVoice = (audio.nextVoice + 1) % Voices;
        voice.clip = clip;
        voice.volume = volume * Master * Effects;
        voice.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        voice.Play();
    }

    public static void PlayMusic(string clipName)
    {
        GameAudio audio = Instance;
        AudioClip clip = audio.Clip(clipName);
        if (clip == null || (audio.music.clip == clip && audio.music.isPlaying))
        {
            return;
        }

        audio.music.clip = clip;
        audio.music.Play();
    }

    public static void StopMusic()
    {
        Instance.music.Stop();
    }
}
