using Raylib_cs;
using static Raylib_cs.Raylib;

sealed class GameAudio : IDisposable
{
    readonly Music[] tracks = new Music[Course.All.Length];
    int current = -1, outgoing = -1;
    float fade;
    public double Beat => Available && current >= 0 && IsMusicValid(tracks[current]) ? GetMusicTimePlayed(tracks[current]) * Course.All[current].Bpm / 60 : 0;
    readonly Sound pickup, hit, save, clear;
    public bool Muted { get; private set; }
    public bool Available { get; }

    static string Asset(string file) => Path.Combine(AppContext.BaseDirectory, "assets", file);

    public GameAudio()
    {
        InitAudioDevice();
        if (!IsAudioDeviceReady()) return;
        LoadTrack(0);
        LoadTrack(1);
        pickup = LoadSound(Asset("pickup.wav"));
        hit = LoadSound(Asset("hit.wav"));
        save = LoadSound(Asset("save.wav"));
        clear = LoadSound(Asset("clear.wav"));
        Available = IsSoundValid(pickup) && IsSoundValid(hit)
            && IsSoundValid(save) && IsSoundValid(clear);
    }

    void LoadTrack(int index)
    {
        if (!IsMusicValid(tracks[index]))
            tracks[index] = LoadMusicStream(Asset($"music/{index + 1:00}.ogg"));
    }

    void ReleaseTrack(int index)
    {
        if (index < 0 || !IsMusicValid(tracks[index])) return;
        UnloadMusicStream(tracks[index]);
        tracks[index] = default;
    }

    public void Update(int level, bool toggle, bool paused)
    {
        if (!Available) return;
        if (current != level)
        {
            ReleaseTrack(outgoing);
            int expected = (current + 1) % tracks.Length;
            if (level != expected) ReleaseTrack(expected);
            outgoing = current;
            current = level;
            LoadTrack(current);
            fade = outgoing < 0 ? 1 : 0;
            if (IsMusicValid(tracks[current]))
            {
                SetMusicVolume(tracks[current], 0);
                PlayMusicStream(tracks[current]);
            }
        }
        if (toggle)
        {
            Muted = !Muted;
            SetMasterVolume(Muted ? 0 : 1);
        }
        float volume = paused ? .09f : .38f;
        fade = Math.Min(1, fade + GetFrameTime() * 2.5f);
        if (IsMusicValid(tracks[current]))
        {
            SetMusicVolume(tracks[current], volume * fade);
            UpdateMusicStream(tracks[current]);
        }
        if (outgoing < 0) return;
        if (IsMusicValid(tracks[outgoing]))
        {
            SetMusicVolume(tracks[outgoing], volume * (1 - fade));
            UpdateMusicStream(tracks[outgoing]);
        }
        if (fade >= 1)
        {
            ReleaseTrack(outgoing);
            LoadTrack((current + 1) % tracks.Length);
            outgoing = -1;
        }
    }

    public void Play(Cue cue)
    {
        if (!Available || Muted || cue == Cue.None) return;
        PlaySound(cue switch
        {
            Cue.Hit => hit,
            Cue.Clear => clear,
            Cue.Save => save,
            _ => pickup
        });
    }

    public void Dispose()
    {
        if (!IsAudioDeviceReady()) return;
        foreach (var music in tracks)
            if (IsMusicValid(music)) UnloadMusicStream(music);
        foreach (var sound in new[] { pickup, hit, save, clear })
            if (IsSoundValid(sound)) UnloadSound(sound);
        CloseAudioDevice();
    }
}
