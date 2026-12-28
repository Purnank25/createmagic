using System.Collections.Generic;
using UnityEngine;

namespace Swordigo.Core
{
    public enum SfxType
    {
        Jump,
        DoubleJump,
        Slash,
        Hit,
        Deflect,
        MagicBolt,
        BombThrow,
        BombExplode,
        Grapple,
        RiftOn,
        RiftOff,
        ShardPickup,
        Heal,
        PlayerHurt,
        EnemyDie,
        ChestOpen,
        LevelUp,
        SwitchClick,
        PotBreak,
        Portal
    }

    public class AudioSynthesizer : MonoBehaviour
    {
        private static AudioSynthesizer instance;
        private AudioSource source;
        private readonly Dictionary<SfxType, AudioClip> cache = new Dictionary<SfxType, AudioClip>();

        public static void EnsureExists()
        {
            if (instance != null) return;
            var go = new GameObject("AudioSynthesizer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioSynthesizer>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0.5f;
        }

        public static void Play(SfxType type, float volumeScale = 1f)
        {
            EnsureExists();
            if (!instance.cache.TryGetValue(type, out var clip))
            {
                clip = LoadRealApkClip(type) ?? BuildClip(type);
                instance.cache[type] = clip;
            }
            if (clip != null) instance.source.PlayOneShot(clip, volumeScale);
        }

        private static AudioClip LoadRealApkClip(SfxType type)
        {
            string clipName = type switch
            {
                SfxType.ShardPickup => "coin_get",
                SfxType.Heal => "heart_get",
                SfxType.LevelUp => "level_get",
                SfxType.PlayerHurt => "hiro_hurt",
                SfxType.EnemyDie => "insect_die",
                SfxType.ChestOpen => "item_get",
                SfxType.PotBreak => "rustle",
                _ => null
            };
            if (string.IsNullOrEmpty(clipName)) return null;
            return Resources.Load<AudioClip>("SwordigoAudio/" + clipName);
        }

        private static AudioClip BuildClip(SfxType type)
        {
            int sr = 44100;
            float dur = 0.18f;
            switch (type)
            {
                case SfxType.Jump: dur = 0.12f; break;
                case SfxType.DoubleJump: dur = 0.15f; break;
                case SfxType.Slash: dur = 0.11f; break;
                case SfxType.Hit: dur = 0.10f; break;
                case SfxType.Deflect: dur = 0.22f; break;
                case SfxType.MagicBolt: dur = 0.18f; break;
                case SfxType.BombExplode: dur = 0.42f; break;
                case SfxType.LevelUp: dur = 0.55f; break;
                case SfxType.ChestOpen: dur = 0.45f; break;
                case SfxType.Heal: dur = 0.35f; break;
                case SfxType.Portal: dur = 0.40f; break;
                case SfxType.RiftOn: dur = 0.35f; break;
                case SfxType.RiftOff: dur = 0.28f; break;
                case SfxType.EnemyDie: dur = 0.25f; break;
                case SfxType.PlayerHurt: dur = 0.20f; break;
                case SfxType.PotBreak: dur = 0.14f; break;
            }

            int samples = Mathf.CeilToInt(sr * dur);
            float[] data = new float[samples];
            var rng = new System.Random((int)type * 997 + 17);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)samples;
                float env = (1f - u) * (1f - u);
                float sample = 0f;

                switch (type)
                {
                    case SfxType.Jump:
                        sample = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 520f, u) * t) * env * 0.4f;
                        break;
                    case SfxType.DoubleJump:
                        sample = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(320f, 780f, u) * t) * env * 0.4f;
                        break;
                    case SfxType.Slash:
                        sample = (((float)rng.NextDouble() * 2f - 1f) * 0.55f + Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(620f, 160f, u) * t) * 0.35f) * env * 0.45f;
                        break;
                    case SfxType.Hit:
                        sample = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 65f, u) * t) * 0.7f + ((float)rng.NextDouble() * 2f - 1f) * 0.4f) * env * 0.6f;
                        break;
                    case SfxType.Deflect:
                        sample = (Mathf.Sin(2f * Mathf.PI * 1120f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1680f * t) * 0.4f + Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.2f) * (1f - u) * 0.45f;
                        break;
                    case SfxType.MagicBolt:
                        sample = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(880f, 340f, u) * t) * env * 0.4f;
                        break;
                    case SfxType.BombThrow:
                        sample = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 440f, u) * t) * env * 0.3f;
                        break;
                    case SfxType.BombExplode:
                        sample = (((float)rng.NextDouble() * 2f - 1f) * 0.75f + Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 28f, u) * t) * 0.65f) * (1f - u) * 0.7f;
                        break;
                    case SfxType.Grapple:
                        sample = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(280f, 920f, u) * t) * env * 0.4f;
                        break;
                    case SfxType.RiftOn:
                        sample = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 95f, u) * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 238f * t)) * env * 0.45f;
                        break;
                    case SfxType.RiftOff:
                        sample = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 360f, u) * t) * env * 0.35f;
                        break;
                    case SfxType.ShardPickup:
                        sample = Mathf.Sin(2f * Mathf.PI * (u < 0.4f ? 880f : 1320f) * t) * env * 0.35f;
                        break;
                    case SfxType.Heal:
                        sample = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(440f, 880f, u) * t) * (1f - u) * 0.3f;
                        break;
                    case SfxType.PlayerHurt:
                        sample = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(240f, 90f, u) * t) * 0.6f + ((float)rng.NextDouble() * 2f - 1f) * 0.3f) * env * 0.55f;
                        break;
                    case SfxType.EnemyDie:
                        sample = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(360f, 70f, u) * t) * 0.5f + ((float)rng.NextDouble() * 2f - 1f) * 0.35f) * env * 0.5f;
                        break;
                    case SfxType.PotBreak:
                        sample = ((float)rng.NextDouble() * 2f - 1f) * env * 0.45f;
                        break;
                    case SfxType.SwitchClick:
                        sample = Mathf.Sin(2f * Mathf.PI * (u < 0.5f ? 520f : 780f) * t) * env * 0.4f;
                        break;
                    case SfxType.Portal:
                        sample = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(320f, 760f, u) * t) + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.4f) * (1f - u) * 0.35f;
                        break;
                    case SfxType.ChestOpen:
                    case SfxType.LevelUp:
                        float note = u < 0.25f ? 523.25f : (u < 0.5f ? 659.25f : (u < 0.75f ? 783.99f : 1046.5f));
                        sample = Mathf.Sin(2f * Mathf.PI * note * t) * (1f - u * 0.5f) * 0.38f;
                        break;
                }

                data[i] = Mathf.Clamp(sample, -1f, 1f);
            }

            var clip = AudioClip.Create(type.ToString(), samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
