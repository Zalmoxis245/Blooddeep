using UnityEngine;

namespace Blooddeep.Combat
{
    // A reverse, blood-red version of the player's travelling Grace crescent.
    public sealed class KnightGrace : MonoBehaviour
    {
        const int Width = 368, Height = 176;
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
            layer.sortingOrder = knight.sortingOrder + 3;
            layer.transform.localPosition = Vector3.zero;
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

        // Keep effects in arena space while the General lunges beneath them.
        public void ShowGeneral(CombatSession battle, SpriteRenderer knight, Sprite[] strike)
        {
            var home = transform.position;
            float until = (float)battle.SecondsToImpact;
            if (until < -.32f) { Hide(); return; }
            System.Array.Clear(pixels, 0, pixels.Length);
            int hit = battle.Note;
            float since = (float)battle.SweepElapsedSeconds;
            bool decree = battle.CurrentAttack.Technique == GeneralMove.Decree;
            layer.sortingOrder = knight.sortingOrder + (decree ? -1 : 3);
            if (decree)
            {
                knight.sprite = until < .19f ? strike[2] : strike[1];
                // Fan of five conjured blades. The outer pair fires first.
                float age = battle.Settings.ReadySeconds + since - (battle.Phase == CombatPhase.Ready
                    ? until - battle.CurrentAttack.TravelSeconds : 0);
                for (int i = hit; i < 5; i++)
                {
                    float slot = i switch { 0 => -2, 1 => 2, 2 => -1, 3 => 1, _ => 0 };
                    float size = hit > 0 ? 1 : Mathf.SmoothStep(0,1,(age-i*.08f)*3);
                    if (size < .05f || (i == hit && until <= 0)) continue;
                    // Curve around the plume and cape, behind the General's right shoulder.
                    float angle = (slot + 2) * .37f;
                    var start = new Vector2(251 + 89*Mathf.Sin(angle),
                        51 + 94*Mathf.Cos(angle) + 3*Mathf.Sin(since*5+i));
                    float fly = i == hit ? Mathf.Clamp01(1-until/.38f) : 0;
                    var aim = new Vector2(Target, 65);
                    var dir = Vector2.Lerp(new Vector2(-Mathf.Sin(angle),-Mathf.Cos(angle)), (aim-start).normalized,
                        i == hit ? Mathf.Clamp01((.65f-until)*4) : 0).normalized;
                    var hilt = Vector2.Lerp(start, aim-dir*41, fly*fly);
                    if (fly > 0)
                        for (int j=1; j<=8; j++) Drop(hilt.x-dir.x*j*3, hilt.y-dir.y*j*3, (9-j)*.42f);
                    Sword(hilt, dir, size, i == hit);
                }
            }
            else
            {
                bool fake = battle.CurrentAttack.Technique == GeneralMove.FalseExecution;
                // A short aborted overhead cut, a recoil, then the real blow.
                float bluff = fake ? Mathf.Clamp01(1-Mathf.Abs(until-.78f)/.24f) : 0;
                float drive = Mathf.SmoothStep(0,1,1-until/.36f);
                float retreat = Mathf.SmoothStep(1,0,-until/.32f);
                float advance = hit == 0 ? 0 : 1.38f;
                float reach = (Mathf.Lerp(advance,2.36f,drive)+1.22f*bluff)*retreat;
                float lift = hit == 1 ? -.16f : hit == 2 ? .35f*Mathf.Sin(drive*Mathf.PI) : 0;
                transform.position = home + new Vector3(-reach,lift*retreat);
                knight.sprite = strike[bluff > .62f ? 2 : until > .16f ? (hit == 1 ? 4 : 1) :
                    until > .05f ? 2 : until > -.11f ? 3 : 4];
                if (bluff > .42f)
                    for (int i=0;i<36;i++) Drop(176-i, 120-i*1.4f, bluff*2);
                if (until < .18f && until > -.13f)
                {
                    float sweep = Mathf.Clamp01((.18f-until)/.18f);
                    // Paint the outline first so the overlapping segments form one blade trail.
                    for (int pass=0;pass<4;pass++)
                    for (int i=0;i<68;i++)
                    {
                        float f = sweep-i/88f;
                        if (f < 0) break;
                        float x = 66+69*(1-f)*(1-f)-14*Mathf.Sin(f*Mathf.PI);
                        float y = hit == 1 ? 22+53*f : hit == 2 ? 74-12*f : 134-92*f;
                        float width = (1-i/68f)*Mathf.Clamp01(1+until/.13f);
                        float radius = width*(fake ? 8 : 5);
                        if (pass == 0) Disc(x,y,radius+1,Rim);
                        if (pass == 1) Disc(x,y,radius,Clot);
                        if (pass == 2) Disc(x-radius*.36f,y,radius*.65f,Scarlet);
                        if (pass == 3)
                        {
                            Disc(x-radius*.73f,y,radius*.16f,Glint);
                            if (i%6==0) Drop(x+5+i%11,y-8-i%9,width*3);
                        }
                    }
                }
            }
            if (until <= 0 || (hit > 0 && since < .23f))
                Splash((until <= 0 ? -until : since)/.32f, battle.Result != DefenceResult.Miss);
            layer.transform.position = home;
            canvas.SetPixels32(pixels);
            canvas.Apply(false,false);
            layer.enabled = true;
        }

        void Sword(Vector2 hilt, Vector2 dir, float size, bool active)
        {
            var side = new Vector2(-dir.y,dir.x);
            for (int j=-10;j<=41;j++)
            {
                int half = j < -2 ? 2 : j <= 2 ? 10 : j < 32 ? 4 : (41-j)/2;
                for (int k=-half;k<=half;k++)
                {
                    var p = hilt + (dir*j+side*k)*size;
                    Color32 c = Mathf.Abs(k)==half ? Rim : j<=2 ? Clot :
                        k == -half+1 ? Glint : k < 0 ? Scarlet : Blood;
                    Pixel(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),c);
                }
            }
            Disc(hilt.x,hilt.y,3*size,active ? new Color32(255,208,93,255) : Scarlet);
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
