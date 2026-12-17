using BloodDeep.Afonso;
using UnityEngine;

namespace Blooddeep.Combat
{
    public sealed class BloodArchmage : MonoBehaviour
    {
        public const string Title = "Blood Archmage";
        public const float Scale = 1.95f;
        public const string Sheet = "BloodArchmage";
        // Cell edges and robe anchors measured in the original 1254px sheet, from top left.
        static readonly int[] Columns = { 0, 392, 812, 1254 };
        static readonly int[] Rows = { 0, 409, 833, 1254 };
        static readonly int[] AnchorX = { 211, 616, 1021, 218, 604, 1016, 213, 612, 1030 };
        static readonly int[] Feet = { 396, 392, 392, 813, 810, 812, 1214, 1212, 1212 };

        public static void Frame(Texture2D sheet, int index, out Rect rect, out Vector2 pivot, out float ppu)
        {
            float scale = sheet.width / 1254f;
            int col = index % 3, row = index / 3;
            rect = Rect.MinMaxRect(Mathf.Round(Columns[col]*scale), sheet.height-Mathf.Round(Rows[row+1]*scale),
                Mathf.Round(Columns[col+1]*scale), sheet.height-Mathf.Round(Rows[row]*scale));
            pivot = new Vector2((AnchorX[index]*scale-rect.x)/rect.width,
                (sheet.height-(Feet[index]-180)*scale-rect.y)/rect.height);
            ppu = 302*scale;
        }
        public static readonly Vector3 Position = new(74,-.4f,0);
        const int W = 336, H = 204, Mage = 262, Centre = 89, Step = 53;
        static readonly Color32 Dark = new(58,0,31,255), Wine = new(141,0,36,255),
            Red = new(240,12,48,255), Light = new(255,125,113,255), Gold = new(255,214,107,255);
        readonly Color32[] pixels = new Color32[W*H];
        SpriteRenderer hero, layer, halo;
        Sprite rest, stride;
        Texture2D surface;
        RouteDetails sound;
        Vector3 origin;
        bool moving;
        int lastPulse = -1;

        public static CastleMonster Spawn(CastleMonster sentinel, SpriteRenderer player)
        {
            var guard = Instantiate(sentinel,Position,Quaternion.identity,sentinel.transform.parent);
            guard.name = Title;
            guard.transform.localScale = Vector3.one * Scale;
            guard.LoadArchmage();
            var s = guard.Settings;
            s.EnemyName = Title;
            s.EnemyHealth = 100;
            s.ReadySeconds = .95f;
            s.Attacks = new[] {
                Cast("Red Meridian", Ritual.Meridian, 20, .89f, 2),
                Cast("Hollow Suns", Ritual.Eclipse, 23, .75f, 3),
                Cast("Scarlet Vortex", Ritual.Maelstrom, 26, .65f, 3)
            };
            guard.Archmage = guard.gameObject.AddComponent<BloodArchmage>();
            guard.Archmage.hero = player;
            guard.Archmage.sound = player.GetComponent<RouteDetails>();
            var sheet = Resources.Load<Texture2D>("BrenusStride");
            if (sheet) guard.Archmage.stride = Sprite.Create(sheet,new Rect(150,0,150,150),
                Vector2.one*.5f,player.sprite.pixelsPerUnit,0,SpriteMeshType.FullRect);
            return guard;
        }

        static AttackPattern Cast(string name, Ritual rite, int damage, float interval, int pulses) =>
            new AttackPattern { Name=name, Rite=rite, Damage=damage, TravelSeconds=interval,
                Pulses=pulses, VaryZone=false };

        void Awake()
        {
            var art = GetComponent<SpriteRenderer>();
            surface = new Texture2D(W,H,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            // Split the shared canvas between the rightmost lane and the halo.
            const int split = 184;
            layer = MakeLayer(art,"Archmage sigils",0,split,3);
            halo = MakeLayer(art,"Archmage halo",split,W-split,-1);
        }

        SpriteRenderer MakeLayer(SpriteRenderer art,string title,int x,int width,int order)
        {
            var part = new GameObject(title).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform,true);
            part.sharedMaterial = art.sharedMaterial;
            part.sortingLayerID = art.sortingLayerID;
            part.sortingOrder = art.sortingOrder + order;
            part.sprite = Sprite.Create(surface,new Rect(x,0,width,H),new Vector2(0,82f/H),
                48,0,SpriteMeshType.FullRect);
            part.enabled = false;
            return part;
        }

        void OnDestroy()
        {
            if(layer) Destroy(layer.sprite);
            if(halo) Destroy(halo.sprite);
            if(surface) Destroy(surface);
            if(stride) Destroy(stride);
        }

        void Restore()
        {
            if(moving && hero)
            {
                hero.transform.position = origin;
                hero.sprite = rest;
            }
            moving = false;
            lastPulse = -1;
            layer.enabled = halo.enabled = false;
        }

        void OnDisable() => Restore();

        public void Show(CombatSession battle, SpriteRenderer art, Sprite[] strike)
        {
            if(battle.Finished || battle.Phase==CombatPhase.PlayerTurn) { Restore(); return; }
            bool ready = battle.Phase==CombatPhase.Ready;
            bool feedback = battle.Phase==CombatPhase.Feedback;
            var cast = battle.CurrentAttack;
            float t = ready ? 0 : (float)battle.Marker;
            float age = (float)battle.SweepElapsedSeconds - cast.TravelSeconds;
            // Ready can start at sword contact while Brenus is still returning to his stance.
            if(ready) Restore();
            else if(!feedback && lastPulse!=battle.Note)
            {
                lastPulse=battle.Note;
                if(sound) sound.Cue("Gale");
            }
            if(feedback && age>.4f) { Restore(); return; }
            if(!ready)
            {
                if(!moving) { moving=true; origin=hero.transform.position; rest=hero.sprite; }
                int lane = feedback && age>.22f ? 1 : battle.Lane;
                var goal = origin + Vector3.right*((lane-1)*Step/48f);
                hero.transform.position=Vector3.MoveTowards(hero.transform.position,goal,Time.deltaTime*22);
                hero.sprite = stride && hero.transform.position!=goal ? stride : rest;
            }

            float clock = Time.time;
            float arc = Mathf.Sin(t*Mathf.PI);
            float lift = .20f + .08f*Mathf.Sin(clock*5) + (cast.Rite==Ritual.Eclipse ? .42f : .15f)*arc;
            float sway = cast.Rite==Ritual.Maelstrom ? .24f*Mathf.Sin(t*2*Mathf.PI) : 0;
            transform.position = Position + Vector3.up*lift + Vector3.right*sway;
            layer.transform.position = Position - Vector3.right*(Mage/48f);
            halo.transform.position = layer.transform.position + Vector3.right*(halo.sprite.rect.x/48f);
            if (!ready) art.sprite = strike[t<.2f ? 0 : t<.55f ? 1 : t<.75f ? 2 : 3];
            System.Array.Clear(pixels,0,pixels.Length);
            Halo(clock,115+lift*48,Mage+sway*48);
            if(!ready)
            {
                for(int i=0;i<3;i++)
                {
                    int x=Centre+(i-1)*Step;
                    bool safe=i==battle.SafeLane;
                    Seal(x,safe,t);
                    if(safe)continue;
                    float power=feedback ? Mathf.Clamp01(1-age*3) : t;
                    switch(cast.Rite)
                    {
                        case Ritual.Meridian: Meridian(x,power,clock); break;
                        case Ritual.Eclipse: Eclipse(x,power); break;
                        case Ritual.Maelstrom: Vortex(x,power,clock); break;
                    }
                }
            }
            surface.SetPixels32(pixels);
            surface.Apply(false,false);
            layer.enabled=halo.enabled=true;
        }

        void Halo(float time, float y, float centre)
        {
            Ring(centre,y,42,42,Dark);
            Ring(centre,y,40,40,Red);
            for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6+time*.85f;
                float x=centre+Mathf.Cos(angle)*41, h=y+Mathf.Sin(angle)*41;
                Dot(x,h,4,Dark);
                Dot(x,h,3,Red);
                Dot(x,h,1,Light);
            }
            for(int i=0;i<22;i++)
            {
                float k=Mathf.Repeat(time*.55f+i*.618f,1);
                Dot(Mage+Mathf.Sin(i*6.7f+k*4)*(40-17*k),26+62*k,1,Scar(k));
            }
        }

        static Color32 Scar(float k) => k<.45f ? Wine : Red;

        void Seal(int x,bool safe,float t)
        {
            var color=safe ? Gold : Red;
            Ring(x,32,24,7,Dark);
            Ring(x,32,23,6,color);
            Ring(x,32,20,4,color);
            if(safe)
            {
                for(int i=-6;i<=6;i++) Dot(x+i,22-Mathf.Abs(i),1,Gold);
                return;
            }
            Ring(x,32,22*(1-t),6*(1-t),Light);
        }

        // The paired threads tighten into a vertical beam.
        void Meridian(int x,float t,float clock)
        {
            float fire=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,1,t));
            for(int i=0;i<153;i++)
            {
                float y=34+i;
                float span=(1-t)*15*Mathf.Sin(i*.064f-clock*6);
                Dot(x+span,y,2+(int)(fire*9),Wine);
                Dot(x-span,y,1+(int)(fire*7),Red);
                if(fire>.1f) Dot(x,y,(int)(fire*3),Light);
            }
            Ring(x,177,19,5,Red);
        }

        // Two eclipsed discs descend and burst against the floor.
        void Eclipse(int x,float t)
        {
            float y=162-110*t*t;
            for(int i=0;i<14;i++)
            {
                float a=i*Mathf.PI/7+t*4;
                for(int j=18;j<26;j++) Dot(x+j*Mathf.Cos(a),y+j*Mathf.Sin(a),1,Red);
            }
            Dot(x,y,19,Wine);
            Dot(x,y,16,Red);
            Dot(x-3,y+3,14,Dark);
            Ring(x,y,19,19,Light);
            Ring(x,34,22,t*14,Red);
        }

        // A rising helix of blood, narrow at the feet and open at the top.
        void Vortex(int x,float t,float clock)
        {
            for(int i=0;i<150*t;i++)
            {
                float r=5+i*.12f;
                for(int j=0;j<3;j++)
                {
                    float a=i*.145f+clock*10+j*2.094f;
                    Dot(x+Mathf.Cos(a)*r,33+i+Mathf.Sin(a)*4,3,j==0?Wine:Red);
                    if(j==2) Dot(x+Mathf.Cos(a)*r,34+i+Mathf.Sin(a)*4,1,Light);
                }
            }
        }

        void Ring(float x,float y,float rx,float ry,Color32 color)
        {
            for(int i=0;i<240;i++)
            {
                float a=i*Mathf.PI/120;
                Dot(x+rx*Mathf.Cos(a),y+ry*Mathf.Sin(a),0,color);
            }
        }

        void Dot(float x,float y,int r,Color32 color)
        {
            int cx=Mathf.RoundToInt(x),cy=Mathf.RoundToInt(y);
            for(int j=-r;j<=r;j++)
            {
                int half=(int)Mathf.Sqrt(r*r-j*j);
                for(int i=-half;i<=half;i++)
                    if((uint)(cx+i)<W && (uint)(cy+j)<H) pixels[(cy+j)*W+cx+i]=color;
            }
        }
    }
}
