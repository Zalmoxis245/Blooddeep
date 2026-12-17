using UnityEngine;

namespace Blooddeep.Combat
{
    // A reverse, blood-red version of the player's travelling Grace crescent.
    public sealed class KnightGrace : MonoBehaviour
    {
        const int Width = 256, Height = 152;
        const float Origin = 238, Target = Origin - 3.6f * 48;
        const float Flight = .39f;
        static readonly Color32 Rim = new(50, 1, 17, 255);
        static readonly Color32 Clot = new(109, 0, 24, 255);
        static readonly Color32 Blood = new(190, 0, 27, 255);
        static readonly Color32 Scarlet = new(249, 14, 40, 255);
        static readonly Color32 Glint = new(255, 112, 107, 255);
        readonly Color32[] pixels = new Color32[Width * Height];
        Texture2D canvas;
        SpriteRenderer layer;

        void Awake()
        {
            var knight = GetComponent<SpriteRenderer>();
            layer = new GameObject("Sundered Grace").AddComponent<SpriteRenderer>();
            layer.transform.position = transform.position;
            layer.transform.SetParent(transform, true);
            layer.sharedMaterial = knight.sharedMaterial;
            layer.sortingLayerID = knight.sortingLayerID;
            layer.sortingOrder = knight.sortingOrder + 3;
            canvas = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            layer.sprite = Sprite.Create(canvas, new Rect(0,0,Width,Height),
                new Vector2(Origin / Width, 68f / Height), 48, 0, SpriteMeshType.FullRect);
        }

        void OnDestroy()
        {
            if (layer) Destroy(layer.sprite);
            if (canvas) Destroy(canvas);
        }

        public void Hide() => layer.enabled = false;

        public void Show(CombatSession battle, SpriteRenderer knight, Sprite[] strike)
        {
            float t = -(float)battle.SecondsToImpact;
            if (t > .36f) { Hide(); return; }
            System.Array.Clear(pixels, 0, pixels.Length);
            if (t < -Flight)
            {
                knight.sprite = strike[1];
                Charge(Mathf.InverseLerp(-(float)battle.CurrentAttack.ImpactSeconds, -Flight, t));
            }
            else
            {
                float progress = Mathf.Clamp01(1 + t / Flight);
                knight.sprite = t < -.27f ? strike[2] : t < .08f ? strike[3] : strike[0];
                bool parried = battle.Phase == CombatPhase.Feedback && battle.Result != DefenceResult.Miss;
                if (t < 0) Crescent(progress);
                else Splash(t / .36f, parried);
            }
            canvas.SetPixels32(pixels);
            canvas.Apply(false, false);
            layer.enabled = true;
        }

        void Charge(float t)
        {
            // Blood runs up the raised blade and gathers at its tip.
            for (int i = 0; i <= 50*t; i++)
            {
                float u = i / 50f;
                Disc(233 - 57*u, 75 + 32*u, 2, Blood);
                Disc(233 - 57*u, 76 + 32*u, 1, Scarlet);
            }
            for (int i = 0; i < 14; i++)
            {
                float f = Mathf.Repeat(t + i*.37f, 1);
                Drop(176 + Mathf.Cos(i*2.4f)*(1-f)*36, 107 - (1-f)*70, 1 + 2*f);
            }
            Drop(176,107,2 + 7*t);
        }

        void Crescent(float t)
        {
            float x = Mathf.Lerp(152, Target, t);
            int height = Mathf.RoundToInt(Mathf.Lerp(20, 54, Mathf.Min(1, t*3)));
            // Uneven streams peel off the inner edge of the blade.
            for (int i = 0; i < 33; i++)
            {
                float age = Mathf.Repeat(i*.617f + t*1.3f, 1);
                float y = Mathf.Sin(i*2.41f)*height*.83f;
                float trail = age*(36 + i%5*9);
                Drop(x + 16 + trail, 70 + y - age*age*18, (1-age)*(2+i%4));
            }
            for (int y = -height; y <= height; y++)
            {
                float v = (float)y / height;
                float curve = Mathf.Sqrt(Mathf.Max(0, 1-v*v));
                float front = x + height*(.88f*(1-curve) + v*.18f);
                float thickness = (19 + 3*Mathf.Sin(y*.35f+t*9) + 2*Mathf.Sin(y*1.6f))*curve*curve;
                for (int j = -2; j <= thickness+2; j++)
                {
                    Color32 color = j < 0 || j > thickness ? Rim :
                        j < 2 ? Scarlet : j < thickness*.55f ? Blood : Clot;
                    if (j == 2 && Mathf.Sin(v*13) > -.2f) color = Glint;
                    Pixel(Mathf.RoundToInt(front)+j, 70+y, color);
                }
            }
        }

        void Splash(float t, bool parried)
        {
            for (int i = 0; i < 44; i++)
            {
                float a = i*2.4f;
                float speed = 34 + i*37%65;
                float x = Target + t*speed*(Mathf.Cos(a) + (parried ? 1.2f : -.42f));
                float y = 65 + t*(speed*Mathf.Sin(a) + 23) - 94*t*t;
                if (y >= 18) Drop(x, y, (1-t)*(2+i%5));
            }
        }

        void Drop(float x, float y, float r)
        {
            if (r < .7f) return;
            Disc(x,y,r+1,Rim);
            Disc(x,y,r,Blood);
            Disc(x-r*.23f,y+r*.2f,r*.62f,Scarlet);
            if (r > 2) Disc(x-r*.4f,y+r*.39f,r*.2f,Glint);
        }

        void Disc(float x, float y, float r, Color32 color)
        {
            for (int i = Mathf.CeilToInt(x-r); i <= x+r; i++)
            for (int j = Mathf.CeilToInt(y-r); j <= y+r; j++)
                if ((x-i)*(x-i)+(y-j)*(y-j) <= r*r) Pixel(i,j,color);
        }

        void Pixel(int x, int y, Color32 color)
        {
            if ((uint)x < Width && (uint)y < Height) pixels[y*Width+x] = color;
        }
    }
}
