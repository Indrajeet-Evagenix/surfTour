using UnityEngine;

namespace SurfTour.Core
{
    public enum Sfx { Coin, Jump, Land, Flip, Perfect, Crash, Button, Whoosh, Revive, Count }

    /// <summary>SFX and music from Resources/Audio; silent when clips are missing (design 11.6).</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        static readonly string[] SfxNames = { "coin", "jump", "land", "flip", "perfect", "crash", "button", "whoosh", "revive" };

        readonly AudioClip[] clips = new AudioClip[(int)Sfx.Count];
        AudioSource[] sources;
        AudioSource music;
        int next;
        bool soundOn = true, musicOn = true;
        int coinStreak;
        float lastCoinTime = -10f;

        public void Init(bool sound, bool musicEnabled)
        {
            int found = 0;
            for (int i = 0; i < SfxNames.Length; i++)
            {
                clips[i] = Resources.Load<AudioClip>("Audio/" + SfxNames[i]);
                if (clips[i] != null) found++;
            }
            sources = new AudioSource[8];
            for (int i = 0; i < sources.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f;
                sources[i] = s;
            }
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false; music.loop = true; music.spatialBlend = 0f; music.volume = 0.6f;
            var mclip = Resources.Load<AudioClip>("Audio/music_sand");
            if (mclip != null) { found++; music.clip = mclip; }
            if (found == 0) GameLog.Info("No audio clips in Resources/Audio; running silent");
            SetSound(sound);
            SetMusic(musicEnabled);
        }

        public void SetSound(bool on)
        {
            soundOn = on;
            if (sources == null) return;
            for (int i = 0; i < sources.Length; i++) { sources[i].mute = !on; if (!on) sources[i].Stop(); }
        }

        public void SetMusic(bool on)
        {
            musicOn = on;
            if (music == null) return;
            music.mute = !on;
            if (on && music.clip != null && !music.isPlaying) music.Play();
            if (!on) music.Stop();
        }

        public bool SoundOn => soundOn;
        public bool MusicOn => musicOn;

        public void Play(Sfx s, float pitch = 1f)
        {
            if (!soundOn || sources == null) return;
            var clip = clips[(int)s];
            if (clip == null) return;
            var src = sources[next];
            next = (next + 1) % sources.Length;
            src.pitch = pitch;
            src.clip = clip;
            src.Play();
        }

        public void PlayCoin()
        {
            float now = Time.unscaledTime;
            if (now - lastCoinTime > 1f) coinStreak = 0;
            lastCoinTime = now;
            Play(Sfx.Coin, 1f + 0.05f * (coinStreak % 6));
            coinStreak++;
        }
    }
}
