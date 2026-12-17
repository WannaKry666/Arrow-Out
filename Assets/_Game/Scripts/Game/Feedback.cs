using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Player choices, remembered across launches.</summary>
    static class Settings
    {
        public static bool Sound
        {
            get => PlayerPrefs.GetInt("sound", 1) == 1;
            set => PlayerPrefs.SetInt("sound", value ? 1 : 0);
        }

        public static bool Music
        {
            get => PlayerPrefs.GetInt("music", 1) == 1;
            set => PlayerPrefs.SetInt("music", value ? 1 : 0);
        }
    }

    /// <summary>Plays short sounds. Constant names are file names in Resources/Audio.</summary>
    static class Sfx
    {
        public const string Click = "click", Escape = "escape", Blocked = "blocked", Hint = "hint", Freeze = "freeze", Tick = "tick",
            Win = "win", Lose = "lose", Buy = "buy";

        // Several rotating sources so sounds can overlap and pitch changes do not affect a sound already playing.
        static readonly AudioSource[] Sources = new AudioSource[6];
        static int next;

        /// <summary>The last sound played, for tests to check.</summary>
        internal static string LastPlayed { get; set; }

        public static void Play(string name, float pitch = 1)
        {
            if (!Settings.Sound) return;
            if (!Sources[0])
            {
                var holder = new GameObject("Sfx");
                Object.DontDestroyOnLoad(holder);
                for (int i = 0; i < Sources.Length; i++)
                {
                    Sources[i] = holder.AddComponent<AudioSource>();
                    Sources[i].playOnAwake = false;
                }
            }
            AudioSource source = Sources[next];
            next = (next + 1) % Sources.Length;
            source.pitch = pitch;
            source.PlayOneShot(Resources.Load<AudioClip>("Audio/" + name));
            LastPlayed = name;
        }
    }

    /// <summary>Background music looping across every screen.</summary>
    static class Music
    {
        const float Volume = 0.35f; // quieter than effects so it does not drown them out

        static AudioSource source;

        public static bool IsPlaying => source && source.isPlaying;

        /// <summary>Plays or stops according to the setting; turning it back on resumes where it stopped.</summary>
        public static void Refresh()
        {
            if (!source)
            {
                var holder = new GameObject("Music");
                Object.DontDestroyOnLoad(holder);
                source = holder.AddComponent<AudioSource>();
                source.clip = Resources.Load<AudioClip>("Audio/music");
                source.loop = true;
                source.volume = Volume;
                source.playOnAwake = false;
            }
            if (!Settings.Music) source.Pause();
            else if (!source.isPlaying) source.Play();
        }
    }
}
