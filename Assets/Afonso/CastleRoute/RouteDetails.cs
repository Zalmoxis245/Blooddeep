using UnityEngine;
using System.Collections.Generic;
using Blooddeep.Combat;

namespace BloodDeep.Afonso
{
    // Remains active while CastleEncounters suspends the exploration HUD.
    public sealed class RouteDetails : MonoBehaviour
    {
        readonly List<SpriteRenderer> fires = new List<SpriteRenderer>();
        readonly Dictionary<string,AudioClip> sounds = new Dictionary<string,AudioClip>();
        readonly Sprite[] sprites = new Sprite[10];
        Transform root;
        SpriteRenderer letter, chest, glint, lockLight;
        ExplorationHUD hud;
        AudioSource gale, vault, fire, steps, effects, bell;
        Vector2 previous;
        float distance;
        CombatManager combat;
        CombatSession session;
        int hp, enemy, bottles;
        bool attacking, victory;
        public static readonly Vector2 Letter = new Vector2(106.5f,-.5f);
        public static readonly Vector2 Chest = new Vector2(101,.35f);

        AudioSource Source(string loop = null)
        {
            var a=gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;
            if(loop!=null){
                a.clip=sounds[loop]; a.volume=0; a.loop=true;
                if(a.clip) a.Play();
            }
            return a;
        }
        public void Cue(string name)
        {
            if(effects && sounds.TryGetValue(name,out var clip) && clip)
                (name=="Bell" ? bell : effects).PlayOneShot(clip);
        }
        SpriteRenderer Place(string title,int index,Vector2 at,int order)
        {
            var art=new GameObject(title).AddComponent<SpriteRenderer>();
            if(order == -12) art.gameObject.AddComponent<CheckIfBehindPlayer>();
            art.transform.SetParent(root,false);
            art.transform.position=at;
            art.sortingOrder=order;
            art.sprite=sprites[index];
            return art;
        }
        void Torch(int x,int y) => fires.Add(Place("Sconce",0,new Vector2(x+.5f,11.5f-y),-12));
        void Room(int left,int top,int width,int height)
        {
            for(int x=left+3;x<left+width-1;x+=4) Torch(x,top-1);
            for(int x=left+2;x<left+width-2;x+=5) Torch(x,top+height-2);
        }
        public Sprite Icon(int index) => sprites[index];
        public SpriteRenderer Mark(string title,int index,Vector2 p) => Place(title,index,p,1);
        Sprite rug, ripples, body;
        Texture2D cutout;
        Texture2D surface;
        SpriteRenderer current;
        readonly Color32[] pixels = new Color32[224*384];
        int lastFrame = -1;

        void DressCastle()
        {
            var hunter = Resources.Load<Sprite>("FallenHunter");
            var castle = GameObject.Find("The eastern road");
            if(hunter && castle && castle.TryGetComponent<SpriteRenderer>(out var backdrop)){
                // Copy the same diamond pattern two repeats east of the painted body.
                rug=Sprite.Create(backdrop.sprite.texture,new Rect(1960,166,44,36),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
                Place("Carpet",0,new Vector2(119.875f,-.5f),-19).sprite=rug;
                var fallen=Place("Fallen hunter",0,new Vector2(120,-.5f),-17);
                // Keep the original artwork intact and key out its off-white backdrop.
                cutout=new Texture2D(hunter.texture.width,hunter.texture.height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                var colors=hunter.texture.GetPixels32();
                for(int i=0;i<colors.Length;i++){
                    var pixel=colors[i];
                    if(pixel.r>208 && pixel.g>208 && pixel.b>208) colors[i].a=0;
                }
                cutout.SetPixels32(colors);
                cutout.Apply(false,true);
                body=Sprite.Create(cutout,new Rect(0,0,cutout.width,cutout.height),Vector2.one*.5f,50,0,SpriteMeshType.FullRect);
                fallen.sprite=body;

            }
            surface=new Texture2D(224,384,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            ripples=Sprite.Create(surface,new Rect(0,0,224,384),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
            current=Place("Moat reflections",0,new Vector2(46,0),-18);
            current.sprite=ripples;
            DrawWater(0);
        }
        void DrawWater(int frame)
        {
            if(frame==lastFrame)return;
            lastFrame=frame;
            System.Array.Clear(pixels,0,pixels.Length);
            float t=frame/12f;
            for(int i=0;i<900;i++){
                float phase=i*2.407f;
                int y=(int)Mathf.Repeat(i*137.19f-t*(3+i%5),384);
                // Keep bridge planks and torch posts dry.
                if(y>=148 && y<222)continue;
                int x=(int)Mathf.Repeat(i*83.71f+5*Mathf.Sin(t*1.7f+phase)+t*2,224);
                float crest=.5f+.5f*Mathf.Sin(t*(2+i%3)+phase);
                float edge=Mathf.Clamp01((Mathf.Abs(y-184)-37)/12f)*Mathf.Clamp01((190-Mathf.Abs(y-192))/65f);
                float glow=Mathf.Max(0,1-Mathf.Abs(x%48-8)/13f)*Mathf.Clamp01((96-Mathf.Abs(y-184))/50f);
                int width=2+(int)(crest*(3+i%7));
                Color tint=i%4==0 ? new Color(.02f,.09f,.16f) : Color.Lerp(new Color(.45f,.8f,.94f),new Color(1,.69f,.27f),glow);
                for(int j=0;j<width;j++){
                    tint.a=edge*crest*(.28f+.35f*glow)*Mathf.Sin(Mathf.PI*(j+1)/(width+1));
                    pixels[y*224+(x+j)%224]=tint;
                }
            }
            surface.SetPixels32(pixels);
            surface.Apply(false,false);
        }

        void Awake()
        {
            hud=GetComponent<ExplorationHUD>();
            combat=FindFirstObjectByType<CombatManager>(FindObjectsInactive.Include);
            previous=transform.position;
            foreach(var key in "Vault Gale Cinders Boot Plank Page Brass Flask Latch Impact Rush Bell".Split(' '))
                sounds[key]=Resources.Load<AudioClip>("BD"+key);
            gale=Source("Gale"); vault=Source("Vault"); fire=Source("Cinders");
            steps=Source(); effects=Source(); bell=Source(); ApplyLevels();
            root=new GameObject("Castle lighting and loot").transform;
            root.SetParent(transform.parent,true);
            var sheet=Resources.Load<Texture2D>("RouteLights");
            if(!sheet || sheet.width!=640 || sheet.height!=64){
                Debug.LogError("RouteLights must be a 640 by 64 texture.",this); return;
            }
            for(int i=0;i<10;i++)sprites[i]=Sprite.Create(sheet,new Rect(i*64,0,64,64),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            if(DepthJourney.Inside){
                for(int i=0;i<(DepthJourney.Court?7:4);i++)for(int row=-1;row<=1;row++){
                    if(DepthJourney.Court && (row==1&&i>5||row==-1&&i>3))continue;
                    if(i==0 && row!=0)continue;
                    foreach(float dx in new[]{-6.5f,6.5f})foreach(float dy in new[]{-3.25f,4f})
                        fires.Add(Place("Brazier",0,new Vector2(12+i*20+dx,14*row+dy),-12));
                }
                return;
            }
            DressCastle();
            Room(20,6,18,13); Room(54,8,16,9); Room(73,5,16,15);
            Room(92,6,18,13); Room(113,7,16,11); Room(132,5,22,15);
            for(int x=39;x<53;x+=3){Torch(x,10);Torch(x,13);}
            foreach(int x in new[]{138,147}){Torch(x,9);Torch(x,15);}
            foreach(int x in new[]{3,18,71,90,111,130})Torch(x,10);
            Torch(18,14);
            letter=Place("Hunter warning",6,Letter,1);
            chest=Place("Cell chest",7,Chest,1);
            glint=Place("Wax seal",9,Letter+Vector2.up,16);
            lockLight=Place("Lock",9,Chest+Vector2.up,16);
        }
        float outdoors,indoors,heat;
        void ApplyLevels()
        {
            float master=hud.masterVolume;
            steps.volume=master*hud.footsteps;
            effects.volume=master*hud.soundEffects;
            bell.volume=master*hud.bell;
            gale.volume=master*hud.wind*outdoors;
            vault.volume=master*hud.ambience*indoors;
            fire.volume=master*hud.torches*heat;
        }
        void LateUpdate()
        {
            Vector2 p=transform.position;
            float t=Time.time;
            if(current && current.isVisible)DrawWater((int)(12*t));
            bool exploring=hud.enabled;
            float nearest=100;
            for(int i=0;i<fires.Count;i++){
                var f=fires[i];
                float d=(p-(Vector2)f.transform.position).sqrMagnitude;
                nearest=Mathf.Min(nearest,d);
                if(!f.isVisible)continue;
                int index=((int)(t*(8f+i%4*.47f))+i*5)%6;
                if(f.sprite!=sprites[index])f.sprite=sprites[index];
                f.color=exploring?Color.white:new Color(.58f,.54f,.65f);
            }
            if(letter){
                letter.enabled=glint.enabled=exploring&&!hud.hasLetter;
                chest.enabled=exploring;
                chest.sprite=sprites[hud.unlocked?8:7];
                lockLight.enabled=exploring&&!hud.unlocked;
                float pulse=.77f+.22f*Mathf.Sin(t*4);
                glint.transform.localScale=lockLight.transform.localScale=Vector3.one*pulse;
                glint.transform.position=Letter+Vector2.up*(1+.1f*Mathf.Sin(t*3));
            }
            bool bridge=!DepthJourney.Inside && p.x>=39 && p.x<53;
            float outside=!DepthJourney.Inside && (p.x<19||bridge)?1f:0f;
            float level=exploring?1f:.48f;
            float fade=Time.deltaTime*1.9f;
            outdoors=Mathf.Lerp(outdoors,outside*level,fade);
            indoors=Mathf.Lerp(indoors,(1-outside)*level,fade);
            heat=Mathf.Lerp(heat,Mathf.Clamp01(1-Mathf.Sqrt(nearest)/7)*level,fade);
            ApplyLevels();
            float delta=Vector2.Distance(previous,p);
            previous=p;
            if(exploring && delta>.001f && delta<.5f){
                distance+=delta;
                if(distance>=1.175f){
                    distance%=1.175f;
                    steps.pitch=.92f+.15f*Mathf.PerlinNoise(t*12,1);
                    steps.PlayOneShot(sounds[bridge?"Plank":"Boot"]);
                }
            } else distance=0;
            if(!exploring && combat && combat.enabled && combat.Battle!=null){
                var b=combat.Battle;
                if(session!=b){
                    session=b; hp=b.Health; enemy=b.EnemyHealth; bottles=b.Potions;
                    attacking=victory=false; Cue("Bell");
                }
                if(combat.IsAttacking&&!attacking)Cue("Rush");
                if(hp>b.Health || enemy>b.EnemyHealth)Cue("Impact");
                if(bottles>b.Potions)Cue("Flask");
                if(!victory && b.Phase==CombatPhase.Victory){Cue("Bell");victory=true;}
                attacking=combat.IsAttacking; hp=b.Health; enemy=b.EnemyHealth; bottles=b.Potions;
            }
        }
        void OnDestroy()
        {
            if(body)Destroy(body);
            if(cutout)Destroy(cutout);
            if(rug)Destroy(rug);
            if(ripples)Destroy(ripples);
            if(surface)Destroy(surface);
            if(root)Destroy(root.gameObject);
            foreach(var s in sprites)if(s)Destroy(s);
        }
    }
}
