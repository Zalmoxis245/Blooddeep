using UnityEngine;

namespace Blooddeep.Combat
{
    // One point-filtered surface for the whole spell, with no per-droplet objects.
    public sealed class PriestBloodCast : MonoBehaviour
    {
        const int Width = 272, Height = 160;
        const float PriestX = 224, HeroX = PriestX - 3.6f * 48;
        static readonly Color32 Outline = new(54, 4, 25, 255);
        static readonly Color32 Wine = new(123, 5, 35, 255);
        static readonly Color32 Red = new(226, 11, 46, 255);
        static readonly Color32 Shine = new(255, 117, 113, 255);
        static readonly Color32 Spark = new(255, 233, 170, 255);
        readonly Color32[] pixels = new Color32[Width * Height];
        SpriteRenderer layer;
        Texture2D texture;

        void Awake()
        {
            var art = GetComponent<SpriteRenderer>();
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            layer = new GameObject("Blood magic").AddComponent<SpriteRenderer>();
            layer.transform.position = transform.position;
            layer.transform.SetParent(transform, true);
            layer.sharedMaterial = art.sharedMaterial;
            layer.sortingLayerID = art.sortingLayerID;
            layer.sortingOrder = art.sortingOrder + 3;
            layer.sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height),
                new Vector2(PriestX / Width, 64f / Height), 48, 0, SpriteMeshType.FullRect);
        }

        public void Hide() => layer.enabled = false;

        void OnDestroy()
        {
            if (layer) Destroy(layer.sprite);
            if (texture) Destroy(texture);
        }

        public void ShowThrone(CombatSession battle)
        {
            // While seated the Matron attacks at range, including a binding spell for the grab.
            if (battle.Phase == CombatPhase.PlayerTurn || battle.Finished) { Hide(); return; }
            System.Array.Clear(pixels, 0, pixels.Length);
            float time = -(float)battle.SecondsToImpact;
            if (battle.Phase == CombatPhase.Rising)
            {
                float t = battle.RiseProgress;
                for (int i = 0; i < 50; i++)
                {
                    float age = t * 1.7f - (i % 10) * .07f;
                    if (age < 0 || age > 1) continue;
                    float x = PriestX + Mathf.Cos(i * 2.4f) * (25 + age * 31);
                    float y = 22 + age * (85 + i * 17 % 60);
                    Drop(x, y, 4 * (1-age));
                    Disc(x, y+1, 1.1f, Spark);
                }
            }
            else if (battle.CurrentAttack.Grab)
            {
                if (battle.Phase != CombatPhase.Defending) { Hide(); return; }
                float phase = (float)battle.SweepElapsedSeconds * 6;
                for (int i = 0; i < 150; i++)
                {
                    float x = HeroX + 23 * Mathf.Cos(i * .12f + phase);
                    Disc(x, 32 + i * .45f, 1.7f, Red);
                }
            }
            else if (time < 0)
            {
                float t = Mathf.InverseLerp(-.44f, 0, time);
                if (time < -.4f) Gather(Mathf.InverseLerp(-1, -.44f, time), time);
                if (battle.CurrentAttack.Required == Defence.Jump) Tide(t);
                else Bolt(t, false);
            }
            else if (time < .36f)
                Burst(time, true, battle.Result != DefenceResult.Miss);
            else { Hide(); return; }
            Present();
        }

        public void Show(CombatSession battle, SpriteRenderer priest, Sprite[] poses)
        {
            float time = -(float)battle.SecondsToImpact;
            if (time < -1 || time > .36f) { Hide(); return; }
            var spell = battle.CurrentAttack.Spell;
            float charge = Mathf.InverseLerp(-1, -.44f, time);
            float flight = Mathf.InverseLerp(-.44f, 0, time);
            int pose = time < -.44f ? 0 : time < -.32f ? 1 : time < .06f ? 2 : 3;
            if (time < .25f) priest.sprite = poses[Mathf.Min(pose, poses.Length - 1)];

            System.Array.Clear(pixels, 0, pixels.Length);
            if (time < -.32f) Gather(charge, time);
            if (pose == 2) Drop(139, 90, 14);
            if (time >= -.44f && time < 0)
            {
                if (spell == BloodSpell.Tide) Tide(flight);
                else Bolt(flight, spell == BloodSpell.Rain);
            }
            if (time >= 0)
            {
                bool dodged = battle.Phase == CombatPhase.Feedback && battle.Result != DefenceResult.Miss;
                if (spell == BloodSpell.Tide && time < .16f) Tide(1 + time * 2);
                Burst(time, spell == BloodSpell.Tide, dodged);
            }
            Present();
        }

        private void Present()
        {
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            layer.enabled = true;
        }

        void Gather(float amount, float time)
        {
            // Two streams coil up from the floor and pool in the caster's hand.
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 56; i++)
            {
                float t = i / 55f;
                if (t > amount + .15f || t < (time + .44f) * 8) continue;
                float x = 143 + side * (1-t) * (28 + 17 * Mathf.Sin(t * 9 - time * 12));
                Drop(x, 21 + t * 69, 1 + 2 * Mathf.Sin(t * Mathf.PI));
            }
            if (time < -.44f) Drop(143, 90, amount * 15);
        }

        void Bolt(float flight, bool rain)
        {
            // The rain fans out above the target. The lance flies towards the feet.
            int spread = rain ? 1 : 0;
            for (int lane = -spread; lane <= spread; lane++)
            for (int i = 46; i >= 0; i--)
            {
                float t = Mathf.Max(0, flight - i * .008f);
                float arc = Mathf.Sin(t * Mathf.PI);
                float x = Mathf.Lerp(143, HeroX + 8, t) - (rain ? 19 * arc : 0) + lane * arc * 19;
                float y = 90 - t * 60 + arc * (rain ? 50 + lane * 11 : 6);
                float radius = (rain ? 5 : 9) * (1 - i / 48f);
                if (i % 6 == 0) Drop(x + 5, y + Mathf.Sin(i * 7) * 13, radius * .32f);
                if (i == 0) Drop(x, y, radius);
                else
                {
                    float height = y + Mathf.Sin(i * .24f) * 2;
                    Disc(x, height, radius + 1, Wine);
                    Disc(x, height + radius * .6f, radius * .36f, Red);
                }
            }
        }

        void Tide(float flight)
        {
            float front = Mathf.LerpUnclamped(184, HeroX, flight);
            for (int i = 74; i >= 0; i--)
            {
                float x = front + i;
                if (x > 190) continue;
                float crest = Mathf.Pow(Mathf.Max(0, Mathf.Cos(i * .23f)), 3);
                float h = (1 - i / 75f) * (7 + crest * 17);
                for (int j = 0; j < h; j++)
                    Disc(x - j * .44f, 20 + j, 2, Wine);
                if (i % 13 == 0) Drop(x - 8, 26 + h, 2);
            }
            for (int i = 74; i >= 0; i--)
            {
                float x = front + i;
                if (x > 190) continue;
                float h = (1 - i / 75f) * (7 + 17 * Mathf.Pow(Mathf.Max(0, Mathf.Cos(i * .23f)), 3));
                Disc(x - h * .44f, 20 + h, 1.8f, Red);
                if (h > 9) Disc(x - h * .44f, 21 + h, .95f, Shine);
            }
        }

        void Burst(float time, bool low, bool dodged)
        {
            float t = time / .36f;
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 2.4f;
                float speed = 18 + i * 13 % 32;
                float x = HeroX + 8 + t * speed * (Mathf.Cos(angle) + (dodged ? -.9f : -.42f));
                float y = (low ? 26 : 30) + t * (18 + Mathf.Sin(angle) * speed) - 42 * t * t;
                if (dodged && !low && i % 2 == 0) Disc(x, y, 3 * (1-t), Spark);
                else Drop(x, y, (2 + i % 4) * (1-t));
            }
        }

        void Drop(float x, float y, float r)
        {
            if (r < .55f) return;
            Disc(x, y, r + 1, Outline);
            Disc(x, y, r, Wine);
            Disc(x - r * .2f, y + r * .16f, r * .76f, Red);
            if (r > 2) Disc(x - r * .35f, y + r * .48f, r * .24f, Shine);
        }

        void Disc(float x, float y, float r, Color32 color)
        {
            for (int row = Mathf.Max(0, Mathf.CeilToInt(y-r)); row <= y+r && row < Height; row++)
            for (int col = Mathf.Max(0, Mathf.CeilToInt(x-r)); col <= x+r && col < Width; col++)
                if ((col-x)*(col-x) + (row-y)*(row-y) <= r*r)
                    pixels[row * Width + col] = color;
        }
    }
}
