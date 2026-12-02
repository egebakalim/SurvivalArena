using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ArenaSound { Bolt, Blade, Pulse, Wound, Death, PlayerHurt, Pickup, Level, Choose, Victory, Defeat, Click }

public sealed class ArenaAudio : MonoBehaviour
{
    private const string Key = "SurvivalArena.Audio.";
    private const int VoiceLimit = 6;
    private static readonly float[] Cooldowns = { .09f,.12f,.2f,.14f,.12f,.25f,.095f,.18f,.12f,.4f,.4f,.08f };
    [SerializeField] private AudioClip ambience;
    [SerializeField] private AudioClip[] cues;
    [SerializeField] private Slider musicVolume, soundVolume;
    [SerializeField] private Toggle musicToggle, soundToggle;
    [SerializeField] private TMP_Text musicLabel, soundLabel;
    private readonly AudioSource[] voices = new AudioSource[VoiceLimit];
    private readonly int[] priorities = new int[VoiceLimit];
    private readonly double[] next = new double[Cooldowns.Length];
    private AudioSource music;
    private float musicGain, soundGain;
    private bool musicOn, soundOn;
    private GameState state;

    private void Awake()
    {
        music = Source();
        music.loop = true;
        music.clip = ambience;
        for (int i = 0; i < voices.Length; i++) voices[i] = Source();
        musicGain = Mathf.Clamp01(PlayerPrefs.GetFloat(Key+"Music", .65f));
        soundGain = Mathf.Clamp01(PlayerPrefs.GetFloat(Key+"Sound", .8f));
        musicOn = PlayerPrefs.GetInt(Key+"MusicOn", 1) != 0;
        soundOn = PlayerPrefs.GetInt(Key+"SoundOn", 1) != 0;
        musicToggle.SetIsOnWithoutNotify(musicOn);
        soundToggle.SetIsOnWithoutNotify(soundOn);
        musicVolume.SetValueWithoutNotify(musicGain);
        soundVolume.SetValueWithoutNotify(soundGain);
        Refresh();
    }

    private AudioSource Source()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.dopplerLevel = 0;
        return source;
    }

    private void OnEnable()
    {
        musicToggle.onValueChanged.AddListener(MuteMusic);
        soundToggle.onValueChanged.AddListener(MuteSound);
        musicVolume.onValueChanged.AddListener(SetMusic);
        soundVolume.onValueChanged.AddListener(SetSound);
    }

    private void OnDisable()
    {
        musicToggle.onValueChanged.RemoveListener(MuteMusic);
        soundToggle.onValueChanged.RemoveListener(MuteSound);
        musicVolume.onValueChanged.RemoveListener(SetMusic);
        soundVolume.onValueChanged.RemoveListener(SetSound);
        music.Stop();
        foreach (var voice in voices) voice.Stop();
        PlayerPrefs.Save();
    }

    private void SetMusic(float gain) { musicGain = gain; PlayerPrefs.SetFloat(Key+"Music", gain); Refresh(); }
    private void SetSound(float gain) { soundGain = gain; PlayerPrefs.SetFloat(Key+"Sound", gain); Refresh(); }
    private void MuteMusic(bool on) { musicOn = on; PlayerPrefs.SetInt(Key+"MusicOn", on ? 1 : 0); Refresh(); Play(ArenaSound.Click); }
    private void MuteSound(bool on) { soundOn = on; PlayerPrefs.SetInt(Key+"SoundOn", on ? 1 : 0); Refresh(); Play(ArenaSound.Click); }
    private void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }

    private void Refresh()
    {
        music.volume = musicOn ? musicGain * (state is GameState.LevelUp or GameState.Paused ? .12f : .25f) : 0f;
        foreach (var voice in voices) voice.volume = soundOn ? .15f * soundGain : 0f;
        musicLabel.text = musicOn ? $"Music   {Mathf.RoundToInt(musicGain * 100)}%" : "Music muted";
        soundLabel.text = soundOn ? $"Effects   {Mathf.RoundToInt(soundGain * 100)}%" : "Effects muted";
    }

    public void SetState(GameState value)
    {
        state = value;
        Refresh();
        if (state == GameState.GameOver || state == GameState.Victory) music.Stop();
        else if (!music.isPlaying && music.clip) music.Play();
    }

    public void Play(ArenaSound sound)
    {
        int i = (int)sound;
        double now = Time.unscaledTimeAsDouble;
        if (!isActiveAndEnabled || !soundOn || soundGain <= 0 || i >= cues.Length || !cues[i] || now < next[i]) return;
        int priority = sound is ArenaSound.Victory or ArenaSound.Defeat ? 3 :
            sound is ArenaSound.PlayerHurt or ArenaSound.Level or ArenaSound.Choose or ArenaSound.Click ? 2 : 1;
        int slot = -1;
        for (int j = 0; j < voices.Length; j++)
        {
            if (!voices[j].isPlaying) { slot = j; break; }
            if (priorities[j] < priority && (slot < 0 || priorities[j] < priorities[slot])) slot = j;
        }
        if (slot < 0) return;
        next[i] = now + Cooldowns[i];
        priorities[slot] = priority;
        voices[slot].clip = cues[i];
        voices[slot].Play();
    }
}
