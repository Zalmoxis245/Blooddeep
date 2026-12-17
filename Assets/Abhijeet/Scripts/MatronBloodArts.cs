using UnityEngine;

namespace Blooddeep.Combat
{
    // Phase II. All shapes are drawn on one pixel grid anchored to the throne.
    public sealed class MatronBloodArts : MonoBehaviour
    {
        const int W = 288, H = 160;
        const float Queen = 237, Hero = Queen - 3.6f * 48;
        static readonly Color32 Dark = new(48, 2, 29, 255);
        static readonly Color32 Wine = new(139, 0, 42, 255);
        static readonly Color32 Scarlet = new(249, 21, 59, 255);
        static readonly Color32 Edge = new(255, 162, 128, 255);
        static readonly Color32 Gold = new(255, 231, 165, 255);
        readonly Color32[] pixels = new Color32[W*H];
        Texture2D canvas;
        SpriteRenderer layer;

        void Awake()
        {
            var art = GetComponent<SpriteRenderer>();
            layer = new GameObject("Matron blood arts").AddComponent<SpriteRenderer>();
            layer.transform.position = transform.position;
            layer.transform.SetParent(transform, true);
            layer.sharedMaterial = art.sharedMaterial;
            layer.sortingLayerID = art.sortingLayerID;
            layer.sortingOrder = art.sortingOrder + 3;
            canvas = new Texture2D(W,H,TextureFormat.RGBA32,false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            layer.sprite = Sprite.Create(canvas, new Rect(0,0,W,H),
                new Vector2(Queen/W,64f/H),48,0,SpriteMeshType.FullRect);
        }

        void OnDestroy()
        {
            if (layer) Destroy(layer.sprite);
            if (canvas) Destroy(canvas);
        }

        public void Hide() => layer.enabled = false;

        public void Show(CombatSession battle, SpriteRenderer queen, Sprite[] strike)
        {
            if (battle.Finished || battle.Phase == CombatPhase.PlayerTurn) { Hide(); return; }
            var move = battle.CurrentAttack;
            float time = -(float)battle.SecondsToImpact;
            bool broken = battle.Phase == CombatPhase.Feedback && battle.Result != DefenceResult.Miss;
            if (!move.Grab && (time > .32f || time < -.66f)) { Hide(); return; }
            System.Array.Clear(pixels, 0, pixels.Length);
            if (move.Grab)
            {
                if (battle.Phase == CombatPhase.Ready) { Hide(); return; }
                float elapsed = (float)battle.SweepElapsedSeconds;
                if (elapsed > move.TravelSeconds + .38f) { Hide(); return; }
                queen.sprite = strike[2];
                Tithe(elapsed, battle.Taps, move.RequiredTaps, move.TravelSeconds);
            }
            else
            {
                if (time > -.28f)
                    queen.sprite = strike[Mathf.Clamp((int)((time + .28f) * 9), 0, strike.Length - 1)];
                float close = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.26f,0,time));
                float fade = Mathf.InverseLerp(.32f,0,time);
                if (move.Directional) Talons(move.Required, close, fade, move.BeatSeconds < .21);
                else if (move.Required == Defence.Jump) Crown(close, fade);
                else Scissors(close, fade);
                if (time >= 0) Sparks(1-fade, broken);
            }
            canvas.SetPixels32(pixels);
            canvas.Apply(false, false);
            layer.enabled = true;
        }

        // A crown forms on the floor, then its teeth erupt underneath the player.
        void Crown(float close, float fade)
        {
            for (int i = 0; i < 160; i++)
            {
                float a = i * Mathf.PI / 80;
                Dot(Hero + 52*Mathf.Cos(a), 20 + 6*Mathf.Sin(a), 1, Scarlet);
            }
            for (int i = -3; i <= 3; i++)
            {
                float x = Hero + i*14;
                float height = (7 + close * (i%2==0 ? 46 : 30)) * fade;
                Blade(new Vector2(x,20), new Vector2(x + i*height*.09f, 20+height), i*3, 7);
                Gem(x + i*height*.09f, 23+height, 2);
            }
        }

        // The two hooked blades pivot in from opposite sides on the parry beat.
        void Scissors(float close, float fade)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = Hero + side*(59 - 44*close*fade);
                Blade(new Vector2(x+side*9,24),new Vector2(x-side*37,110),side*36,9);
                Gem(x+side*9,24,5);
            }
        }

        void Talons(Defence direction, float close, float fade, bool paired)
        {
            Vector2 axis = direction switch {
                Defence.Up => Vector2.up, Defence.Down => Vector2.down,
                Defence.Left => Vector2.left, _ => Vector2.right };
            var across = new Vector2(-axis.y, axis.x);
            var center = new Vector2(Hero,66);
            for (int side = 1; side >= (paired ? -1 : 1); side -= 2)
            for (int i = -1; i <= 1; i++)
            {
                var root = center - axis * (side*56) + across * (i*15);
                var tip = center + axis * (side*(58*close*fade-38-Mathf.Abs(i)*6)) + across * (i*10);
                Blade(root,tip,side*12,5);
            }
        }

        // Each press breaks one link. On failure the remaining links fly back to the Matron.
        void Tithe(float time, int taps, int total, float duration)
        {
            float pull = Mathf.InverseLerp(duration, duration+.38f, time);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 140; i++)
            {
                float t = i/139f;
                float x = Mathf.Lerp(Hero,Queen-30,t);
                float y = 64 + side * Mathf.Sin(t*8-time*5)*10;
                if (t < (float)taps/total || t < pull) continue;
                Dot(x,y,2,Wine);
                Dot(x,y+1,1,Scarlet);
            }
            for (int i = taps; i < total; i++)
            {
                float a = 2*Mathf.PI*i/total + time;
                float x = Mathf.Lerp(Hero + 32*Mathf.Cos(a), Queen-25, pull);
                float y = Mathf.Lerp(65 + 48*Mathf.Sin(a), 77, pull);
                Gem(x,y,4);
            }
        }

        void Sparks(float t, bool blocked)
        {
            for (int i = 0; i < 26; i++)
            {
                float angle = i*2.4f;
                float r = 8 + t*(27 + i*17%33);
                Dot(Hero + r*Mathf.Cos(angle), 57 + r*Mathf.Sin(angle)-15*t*t, 1, blocked ? Gold : Scarlet);
            }
        }

        void Blade(Vector2 start, Vector2 tip, float bend, int width)
        {
            Vector2 along = (tip-start).normalized;
            var normal = new Vector2(-along.y,along.x);
            for (int i = 0; i <= 100; i++)
            {
                float t = i*.01f;
                Vector2 p = Vector2.Lerp(start,tip,t) + normal*(4*bend*t*(1-t));
                int radius = Mathf.RoundToInt(width*(1-t));
                for (int j = -radius-1; j <= radius+1; j++)
                {
                    Vector2 q = p + normal*j;
                    Color32 c = Mathf.Abs(j)>radius ? Dark : j==radius ? Edge : j>=0 ? Scarlet : Wine;
                    Dot(q.x,q.y,0,c);
                }
            }
        }

        void Gem(float x, float y, int size)
        {
            Dot(x,y,size+1,Dark);
            Dot(x,y,size,Gold);
            Dot(x,y,size-1,Scarlet);
            Dot(x,y+1,0,Edge);
        }

        void Dot(float x, float y, int r, Color32 color)
        {
            int cx = Mathf.RoundToInt(x), cy = Mathf.RoundToInt(y);
            for (int j = -r; j <= r; j++)
            for (int i = Mathf.Abs(j)-r; i <= r-Mathf.Abs(j); i++)
                if ((uint)(cx+i)<W && (uint)(cy+j)<H) pixels[(cy+j)*W+cx+i] = color;
        }
    }
}
