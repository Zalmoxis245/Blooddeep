using System.Collections.Generic;
using UnityEngine;

namespace Blooddeep.Combat
{
    public sealed class BrideScreech : MonoBehaviour
    {
        const float Lead = .52f;
        const int Width = 256, Height = 160;
        readonly Color32[] pixels = new Color32[Width * Height];
        readonly Dictionary<Sprite, Sprite> broken = new();
        Texture2D shatteredSheet;
        SpriteRenderer art, waves;
        Texture2D surface;
        AudioSource sound;
        CombatSession session;
        bool shattered;

        void Awake()
        {
            art = GetComponent<SpriteRenderer>();
            waves = new GameObject("Shattering screech").AddComponent<SpriteRenderer>();
            waves.transform.position = transform.position;
            waves.transform.SetParent(transform, true);
            waves.sharedMaterial = art.sharedMaterial;
            waves.sortingLayerID = art.sortingLayerID;
            waves.sortingOrder = art.sortingOrder + 3;
            surface = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            waves.sprite = Sprite.Create(surface, new Rect(0, 0, Width, Height),
                new Vector2(219f / Width, 64f / Height), 48, 0, SpriteMeshType.FullRect);
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.volume = .38f;
            sound.clip = Scream();
            shatteredSheet = BrokenSheet(art.sprite.texture);
        }

        public bool Show(CombatSession battle, SpriteRenderer actor, Sprite openMouth)
        {
            if (session != battle)
            {
                session = battle;
                shattered = false;
                sound.Stop();
            }
            waves.enabled = false;
            if (!battle.CurrentAttack.Screech ||
                (battle.Phase != CombatPhase.Defending && battle.Phase != CombatPhase.Feedback))
                return false;

            float t = Lead - (float)battle.SecondsToImpact;
            if (t < -.12f || t > 1.05f) return true;
            if (t < .75f) actor.sprite = openMouth;
            if (t < 0) return true;
            if (!shattered)
            {
                shattered = true;
                sound.Play();
            }
            Draw(t, battle.Result == DefenceResult.Block || battle.Result == DefenceResult.Perfect);
            return true;
        }

        // Clip only the goblet bowl from each pose, leaving the hand and stem intact.
        // Coordinates are measured from the top left of each 256px cell of xxg_6.
        static readonly Vector2Int[] Bowls = {
            new(160,137), default, default, default,
            new(159,137), new(175,144), new(175,144), new(175,144),
            new(169,138), new(168,139), new(169,141), new(168,140),
            new(168,140), new(163,64), new(163,64), new(165,112),
            new(167,146), new(167,149), default, default,
            new(162,142), new(161,141), new(153,138), new(138,136),
            new(107,144), new(88,160), new(79,176)
        };

        static Texture2D BrokenSheet(Texture2D source)
        {
            // Build a private copy once. The imported sheet remains intact for retries.
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, name = "Broken goblet" };
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
            var clear = new Color32[16 * 13];
            for (int i = 0; i < Bowls.Length; i++)
            {
                var c = Bowls[i];
                if (c == Vector2Int.zero) continue;
                copy.SetPixels32(i%4*256 + c.x - 8, source.height - i/4*256 - c.y - 6, 16, 13, clear);
            }
            copy.Apply(false, true);
            return copy;
        }

        void LateUpdate()
        {
            if (!shattered || !art.sprite) return;
            var original = art.sprite;
            if (original.texture == shatteredSheet) return;
            if (!broken.TryGetValue(original, out var pose))
            {
                pose = Sprite.Create(shatteredSheet, original.rect, original.pivot / 256f,
                    original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                broken.Add(original, pose);
            }
            art.sprite = pose;
        }

        void Draw(float time, bool parried)
        {
            System.Array.Clear(pixels, 0, pixels.Length);
            // The leading edge travels the 3.6-unit encounter gap in Lead seconds.
            for (int ring = 0; ring < 3; ring++)
            {
                float t = (time - ring * .07f) / Lead;
                if (t < 0 || t > 1.24f || (parried && time > Lead)) continue;
                float span = 10 + 40 * t;
                for (int y = -(int)span; y <= span; y++)
                {
                    float curve = y * y / (span * 2);
                    int x = Mathf.RoundToInt(211 - t * 165 + curve);
                    int row = Mathf.RoundToInt(100 - t * 29) + y;
                    int weight = Mathf.Abs(y) > span * .75f ? 1 : 3;
                    for (int j = -2; j <= weight; j++)
                        Dot(x+j, row, j == 0 ? new Color32(255,246,233,255) :
                            new Color32(222,66,131, (byte)(j < 0 ? 115 : 205)));
                }
            }
            for (int i = 0; i < 32; i++)
            {
                float angle = i * 2.4f;
                float speed = 42 + i * 19 % 85;
                int x = Mathf.RoundToInt(190 + (Mathf.Cos(angle)*speed - 26) * time);
                int y = Mathf.RoundToInt(88 + (Mathf.Sin(angle)*speed + 55) * time - 230*time*time);
                if (y < 19) continue;
                var tint = i%3 == 0 ? new Color32(202,23,52,255) : new Color32(168,218,255,255);
                float spin = angle + time * (9 + i%7);
                for (int j = 0; j < 3+i%4; j++)
                {
                    int u = x + Mathf.RoundToInt(Mathf.Cos(spin)*j);
                    int v = y + Mathf.RoundToInt(Mathf.Sin(spin)*j);
                    Dot(u,v,tint);
                    if (j < 3) Dot(u+1,v,Color.white);
                }
            }
            surface.SetPixels32(pixels);
            surface.Apply(false, false);
            waves.enabled = true;
        }

        void Dot(int x, int y, Color32 color)
        {
            if ((uint)x < Width && (uint)y < Height) pixels[y*Width+x] = color;
        }

        static AudioClip Scream()
        {
            const int rate = 44100;
            var samples = new float[rate];
            var random = new System.Random(61);
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float pitch = 570 + 420*Mathf.Sin(4*t) + 32*Mathf.Sin(120*t);
                phase += 2*Mathf.PI*pitch/rate;
                float voice = Mathf.Sin(phase) + .38f*Mathf.Sin(phase*2.04f) + .2f*Mathf.Sin(phase*3);
                float glass = Mathf.Sin(19310*t) + Mathf.Sin(27630*t) + (float)random.NextDouble()*2-1;
                samples[i] = Mathf.Min(1,t*250) * (.32f*voice*Mathf.Clamp01(1-t*1.2f)
                    + .15f*glass*Mathf.Exp(-10*t));
            }
            var clip = AudioClip.Create("Bride's scream and breaking glass", rate, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void OnDestroy()
        {
            foreach (var pose in broken.Values) Destroy(pose);
            if (shatteredSheet) Destroy(shatteredSheet);
            if (waves) Destroy(waves.sprite);
            if (surface) Destroy(surface);
            if (sound) Destroy(sound.clip);
        }
    }
}
