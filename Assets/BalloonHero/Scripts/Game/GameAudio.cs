using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>효과음과 배경음. 볼륨 설정은 PlayerPrefs에 저장된다.</summary>
    public sealed class GameAudio : MonoBehaviour
    {
        const string MusicKey = "BalloonHero.Music", SfxKey = "BalloonHero.Sfx";
        const int Voices = 14;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> voices = new List<AudioSource>();
        AudioSource music;
        int next;

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public bool Ducked { get; set; }

        public void Init()
        {
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) clips[c.name] = c;
            MusicVolume = PlayerPrefs.GetFloat(MusicKey, 0.6f);
            SfxVolume = PlayerPrefs.GetFloat(SfxKey, 0.9f);
            for (int i = 0; i < Voices; i++) voices.Add(NewSource());
            music = NewSource();
            music.loop = true;
            music.volume = 0f;
            if (clips.TryGetValue("music", out var m)) { music.clip = m; music.Play(); }
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        public void Play(string name, float volume = 1f, float pitch = 1f, float spread = 0.06f, float pan = 0f)
        {
            if (!clips.TryGetValue(name, out var clip)) { Debug.LogWarning("효과음이 없습니다: " + name); return; }
            var s = voices[next];
            next = (next + 1) % voices.Count;
            s.clip = clip;
            s.volume = volume * SfxVolume;
            s.pitch = pitch * Random.Range(1f - spread, 1f + spread);
            s.panStereo = pan;
            s.Play();
        }

        public void SetMusic(float v) { MusicVolume = v; PlayerPrefs.SetFloat(MusicKey, v); }
        public void SetSfx(float v) { SfxVolume = v; PlayerPrefs.SetFloat(SfxKey, v); }

        void Update()
        {
            if (music == null) return;
            float dt = Time.unscaledDeltaTime;
            music.volume = Mathf.MoveTowards(music.volume, MusicVolume * (Ducked ? 0.25f : 0.5f), dt);
            // 승패가 갈리는 느린 장면에서는 음악도 함께 느려진다
            float pitch = Time.timeScale > 0.01f && Time.timeScale < 0.6f ? 0.6f : 1f;
            music.pitch = Mathf.MoveTowards(music.pitch, pitch, dt * 2f);
        }
    }
}
