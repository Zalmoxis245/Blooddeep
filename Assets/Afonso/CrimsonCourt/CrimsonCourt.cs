using UnityEngine;
using UnityEngine.InputSystem;
using Blooddeep.Combat;
namespace BloodDeep.Afonso {
[DefaultExecutionOrder(65)]
public sealed class CrimsonCourt:MonoBehaviour {
    ExplorationHUD hud;
    RouteDetails audioFx;
    CombatManager combat;
    ShatteredGrace sword;
    SpriteRenderer seal;
    SpriteRenderer[] lamps=new SpriteRenderer[5],weights=new SpriteRenderer[4],chests=new SpriteRenderer[4];
    readonly Vector2[] sites={new Vector2(15,0),new Vector2(32,14),new Vector2(32,-14),new Vector2(92,0)};
    readonly int[] values={2,3,4,6};
    int lightMask,massMask;
    bool sun,moon,won;

    Vector2 P=>transform.position;
    Color gold=new Color(1,.8f,.3f),dark=new Color(.28f,.25f,.39f),mint=new Color(.34f,1,.85f);
    public bool Allows(Vector2 p)=>(!active || (p.y>9 && p.x>104)) && (sun&&moon||p.y<6||p.x<80);
    public void Setup(ExplorationHUD h,RouteDetails fx,CombatManager c,ShatteredGrace g,CastleMonster[] guards){
        hud=h;audioFx=fx;combat=c;sword=g;supplies=GetComponent<DepthSupplies>();Haunt();
        seal=fx.Mark("Twin seal",7,new Vector2(81,13.5f));
        seal.color=Color.red;seal.transform.localScale=new Vector3(.7f,2.7f,1);
        for(int i=0;i<5;i++)lamps[i]=fx.Mark("Sun lamp",9,new Vector2(46+3*i,14));
        for(int i=0;i<4;i++){
            weights[i]=fx.Mark("Moon weight",9,new Vector2(47.5f+3*i,-14));
            chests[i]=fx.Mark("Supply cache",7,sites[i]);
        }
        foreach(var guard in guards){
            var s=guard.Settings;
            s.EnemyName=guard.transform.position.x>120?"Lord of Ash":guard.transform.position.y>8?CastleMonster.GeneralTitle:"Court Sentinel";
            if(s.EnemyName==CastleMonster.GeneralTitle)guard.LoadGeneral();
            s.EnemyHealth=guard.transform.position.x>120?120:guard.transform.position.y>8?80:60;
            if(guard.transform.position.x>120)guard.LoadFinalCount(c.Stage.Player);
        }
        Refresh();
    }
    void Refresh(){
        for(int i=0;i<5;i++)lamps[i].color=(lightMask&(1<<i))!=0?gold:dark;
        for(int i=0;i<4;i++)weights[i].color=(massMask&(1<<i))!=0?mint:dark;
        seal.enabled=!(sun&&moon);
    }
    public void Victory(Vector3 p){if(p.x>120){won=true;audioFx.Cue("Bell");}}
    public string Goal(){
        if(active)return "Survive the blood hands";
        if(North&&!echoDone)return hunting?"Strike on red eyes  "+slain+"/3":"Inspect the crypt circle";
        if(South&&!runDone)return started?"Remember the sequence":"Stand in the centre";
        if(Preview&&P.x>120)return "Throne reached / Test mode";
        if(Preview&&P.x>104&&P.y<6)return "East to the throne";
        if(won)return "Crimson Court cleared";
        if(P.x>104)return P.y>6?"Descend to the throne":"Defeat the Lord of Ash";
        if(P.x>82&&P.y>7)return "East to the throne stairs";
        if(sun&&moon)return P.x>80?"Return west, then north":"Take the northeast pass";
        if(P.x>80&&P.y<6)return "Return west to the fork";if(P.y>7&&!sun)return "Light all five lamps";
        if(P.y< -7&&!moon)return "Balance the scales";
        return sun?"South • Balance the scales":moon?"North • Light the lamps":"Break both seals • N / S";
    }
    int Nearby(Vector2 p,float r=2)=>Vector2.Distance(P,p)<r?1:0;
    int Station(SpriteRenderer[] row,float radius=1.48f){
        for(int i=0;i<row.Length;i++)if(Nearby(row[i].transform.position,radius)>0)return i;
        return -1;
    }
    int Chest(){
        for(int i=0;i<4;i++)if(chests[i].sprite==audioFx.Icon(7)&&Nearby(sites[i],2.35f)>0)return i;
        return -1;
    }
    public string Prompt(){
        if(North&&!echoDone){
            if(!hunting&&Nearby(altar)>0)return "Begin the hunt";
            int g=Station(graves);
            if(hunting&&g>=0&&!stakes[g].enabled)return "Drive stake";
        }
        if(Chest()>=0)return "Open supply cache";
        if(!sun&&Station(lamps)>=0)return "Switch lamp";
        int j=Station(weights);
        if(!moon&&j>=0)return ((massMask&(1<<j))==0?"Add ":"Remove ")+values[j]+" units";
        if(seal.enabled&&P.x>77&&P.y>10)return "Check twin seal";
        return null;
    }
    int Sum(){
        int n=0;
        for(int i=0;i<4;i++)if((massMask&(1<<i))!=0)n+=values[i];
        return n;
    }
    public void Use(){
        if(North&&!echoDone){
            if(!hunting){
                if(Nearby(altar)>0){hunting=true;NextSleeper();hud.Notify("Strike when red eyes appear. Other lids lie.");}
                return;
            }
            int g=Station(graves);
            if(g<0||stakes[g].enabled)return;
            if(g!=prey){Hurt(8,"Empty coffin");NextSleeper();return;}
            if(!eyes[g].enabled){Hurt(4,"Missed the heartbeat");NextSleeper();return;}
            ShutLid();stakes[g].enabled=true;audioFx.Cue("Impact");
            if(++slain==3){
                echoDone=true;hunting=false;supplies.ash++;audioFx.Cue("Bell");
                hud.Notify("The crypt falls silent   /   +1 Ward Ash");
            }else NextSleeper();
            return;
        }
        int k=Chest();
        if(k>=0){
            chests[k].sprite=audioFx.Icon(8);audioFx.Cue("Latch");
            if(k!=2)supplies.garlic++;
            if(k!=1)supplies.ash++;
            if(k>=2)hud.potions++;
            hud.Notify(new[]{"Garlic + ward ash   /   C during your turn","Garlic collected","Ward ash and a potion","Potion, garlic and ward ash"}[k]);return;
        }
        int i=Station(lamps);
        if(i>=0&&!sun){
            lightMask^=((7<<i)>>1)&31;sun=lightMask==31;
            hud.Notify(sun?"Sun seal broken":"The lamps shift.");
        }else if(!moon&&(i=Station(weights))>=0){
            massMask^=1<<i;
            int count=0;for(int m=massMask;m>0;m>>=1)count+=m&1;
            moon=count==2&&Sum()==9;
            hud.Notify(moon?"Moon seal broken":"Scales    "+Sum()+" / 9     |     "+count+" / 2 weights");
        }else {hud.Notify("Break the sun and moon seals in the western wings.");return;}
        Refresh();audioFx.Cue(sun&&moon?"Bell":"Brass");
    }
    DepthSupplies supplies;
    // Two one-shot ambushes on the path after the Knight.
    SpriteRenderer pool,claw,tomb,lid,ghoul;
    BrenusMovement walker;
    readonly System.Collections.Generic.List<Sprite> hauntedArt=new System.Collections.Generic.List<Sprite>();
    SpriteRenderer Prop(string title,int order,System.Func<int,int,int> pixel){
        var tex=new Texture2D(48,48,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=0;y<48;y++)for(int x=0;x<48;x++){
            int c=pixel(x-24,y);
            tex.SetPixel(x,y,c==0?Color.clear:new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
        }
        tex.Apply(false,true);
        var sr=audioFx.Mark(title,9,Vector2.zero);
        sr.sprite=Sprite.Create(tex,new Rect(0,0,48,48),new Vector2(.5f,order==-4||order==-3||order==4?.5f:0),16,0,SpriteMeshType.FullRect);
        sr.sortingOrder=order;hauntedArt.Add(sr.sprite);
        return sr;
    }
    static int Coffin(int x,int y,bool cover){
        int d=Mathf.Abs(x);
        int edge=y<4?6+y:y<32?10+(y-4)/7:14-(y-32)/2;
        if(y>=44||d>edge)return 0;
        int rim=Mathf.Min(edge-d,Mathf.Min(y,43-y));
        if(rim<1)return 0x100c19;
        if(rim==1)return 0xc19351;
        if(rim==2)return 0x5c3a31;
        if(!cover)return rim<5?0x58152b:0x170c19;
        if((d<=1&&y>=12&&y<=35)||(d<=7&&y>=26&&y<=28))return d==0&&y==27?0xe5253a:0xffcf75;
        if(y==8||y==37)return 0xb47b45;
        return d%5==0?0x321523:(d+y/7)%3==0?0x673141:0x502235;
    }
    static int Hand(int x,int y){
        if(y<15&&Mathf.Abs(x+(y-8)/3)<6)return x<0?0x670d28:0xab1733;
        if(y>=13&&y<25&&Mathf.Abs(x)<9)return x< -5?0x6e0b23:0xc1243b;
        for(int i=-2;i<=2;i++){
            int h=41-i*i*3;
            int d=x-(i*4+i*(y-23)/9);
            if(y>=22&&y<=h&&Mathf.Abs(d)<2)return y>h-3?0xffc4a3:d==1?0x810c2d:0xe63344;
        }
        return 0;
    }
    void Haunt(){
        walker=GetComponent<BrenusMovement>();
        pool=Prop("Blood ripple",2,(x,y)=>{
            float d=Mathf.Sqrt(x*x+(y-13)*(y-13)*3);
            return d>23?0:d>21||Mathf.Abs(d-15)<1?0xff4354:d>12?0x93102c:0x550d23;
        });
        claw=Prop("Blood hand",24,Hand);
        pool.enabled=claw.enabled=false;
        tomb=Prop("Burial vault",3,(x,y)=>Coffin(x,y,false));
        lid=Prop("Gilded coffin lid",5,(x,y)=>Coffin(x,y,true));
        var source=transform.root.gameObject.scene.GetRootGameObjects();
        SpriteRenderer template=null;
        foreach(var root in source)
            foreach(var enemy in root.GetComponentsInChildren<CastleMonster>(true))
                if(enemy.name=="Grave Ghoul")template=enemy.GetComponent<SpriteRenderer>();
        ghoul=audioFx.Mark("Crypt ghoul",9,Vector2.zero);
        ghoul.sortingOrder=22;ghoul.sprite=null;
        if(template && template.sprite){
            var sheet=template.sprite.texture;
            for(int i=0;i<3;i++){
                bites[i]=Sprite.Create(sheet,new Rect(i*256,sheet.height-1792,256,256),
                    new Vector2(.49414f,.33008f),100,0,SpriteMeshType.FullRect);
            }
            ghoul.sprite=bites[0];ghoul.sharedMaterial=template.sharedMaterial;
        }
        ghoul.enabled=false;
        lid.transform.position=tomb.transform.position=new Vector3(119.1f,1.14f,0);BuildTrials();
    }
    void OnDestroy(){if(pulse)Destroy(pulse);if(thud)Destroy(thud);if(floorPatch)Destroy(floorPatch);foreach(var bite in bites)if(bite)Destroy(bite);foreach(var sprite in hauntedArt)if(sprite){Destroy(sprite.texture);Destroy(sprite);}}
    public static bool Preview {
        get {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool("Blooddeep.CrimsonCourt.SkipFights",false);
#else
            return false;
#endif
        }
    }
#if UNITY_EDITOR
    const string Menu="Tools/Blooddeep/Skip Level 3 fights";
    [UnityEditor.MenuItem(Menu)]
    public static void Toggle(){
        UnityEditor.EditorPrefs.SetBool("Blooddeep.CrimsonCourt.SkipFights",!Preview);
        UnityEditor.Menu.SetChecked(Menu,Preview);
    }
    [UnityEditor.MenuItem(Menu,true)]
    static bool Validate(){UnityEditor.Menu.SetChecked(Menu,Preview);return !Application.isPlaying;}
#endif
    readonly SpriteRenderer[] stones=new SpriteRenderer[6],graves=new SpriteRenderer[4],covers=new SpriteRenderer[4],eyes=new SpriteRenderer[4],stakes=new SpriteRenderer[4];
    AudioSource pulse;
    AudioClip thud;
    int prey=-1,slain,beat;
    float huntClock;
    bool hunting;
    Vector2 altar=>new Vector2(72,14);
    readonly int[] path=new int[5];
    readonly Sprite[] bites=new Sprite[3];
    Sprite floorPatch;
    int stone,waves,phase,count,presses,last=-1;
    float show=-1,timer;
    bool echoDone,runDone,active,spent,grabbing,started;
    readonly Vector2[] marks=new Vector2[7];
    readonly SpriteRenderer[] pools=new SpriteRenderer[7],hands=new SpriteRenderer[7];
    readonly int[] sizes={2,4,5,7},combo=new int[3];
    bool North=>P.y>8 && P.x>63 && P.x<80;
    bool South=>P.y< -8 && P.x>63 && P.x<80;
    void BuildTrials(){
        // Cover just the southern dais with neighbouring floor tiles from this map.
        var map=GameObject.Find("The blood cloister").GetComponent<SpriteRenderer>();
        floorPatch=Sprite.Create(map.sprite.texture,new Rect(1056,112,32,96),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
        for(int i=0;i<4;i++){
            var tile=audioFx.Mark("Plain crypt floor",9,new Vector2(69+i*2,-14));
            tile.sprite=floorPatch;tile.sortingOrder=-19;
        }
        for(int i=0;i<4;i++){
            Vector2 pos=new Vector2(i%2==0?66.7f:77.3f,i<2?16.45f:11.55f);
            graves[i]=Prop("Burial niche",-4,(x,y)=>Coffin(x,y,false));
            covers[i]=Prop("Oak lid",-3,(x,y)=>Coffin(x,y,true));
            eyes[i]=Prop("Sleeper eyes",-3,(x,y)=>y>=30&&y<=32&&Mathf.Abs(x-8)<=1?0xff4033:0);
            stakes[i]=Prop("Ash stake",-3,(x,y)=>{
                int v=y-24,u=x-v/2;
                if(v< -7||v>12||Mathf.Abs(u)>Mathf.Min(3,(v+8)/2))return 0;
                return v<0?0x921632:v>=10?0xffd496:Mathf.Abs(u)==3?0x200f1b:u<0?0xe8ae69:0x723e2b;
            });
            foreach(var sr in new[]{graves[i],covers[i],eyes[i],stakes[i]}){
                sr.transform.position=pos;sr.transform.localScale=Vector3.one*.88f;
            }
            eyes[i].sortingOrder=stakes[i].sortingOrder=-2;
            eyes[i].enabled=stakes[i].enabled=false;
        }
        pulse=gameObject.AddComponent<AudioSource>();pulse.playOnAwake=false;
        float[] samples=new float[11025];
        for(int k=0;k<samples.Length;k++){
            float z=k/22050f;
            float Knock(float s)=>s<0?0:Mathf.Sin(2*Mathf.PI*(94-65*s)*s)*Mathf.Exp(-18*s);
            samples[k]=Knock(z)+.65f*Knock(z-.19f);
        }
        thud=AudioClip.Create("Crypt heartbeat",samples.Length,1,22050,false);
        thud.SetData(samples,0);
        for(int i=0;i<6;i++){
            stones[i]=Prop("Memory stone",-4,(x,y)=>{
                int r=Mathf.Abs(x)+Mathf.Abs(y-24);
                return r>22?0:r>18||r<5||r==12?0xffefc9:0x493348;
            });
            stones[i].transform.localScale=Vector3.one*.68f;
            stones[i].transform.position=new Vector3(67+5*(i%3),i<3?-12:-16,0);
            stones[i].color=dark;
        }
        pools[0]=pool;hands[0]=claw;
        for(int i=1;i<7;i++){
            pools[i]=Instantiate(pool,pool.transform.parent);
            hands[i]=Instantiate(claw,claw.transform.parent);
        }
    }
    void ShutLid(){
        pulse.Stop();
        for(int i=0;i<4;i++){
            covers[i].transform.position=graves[i].transform.position;
            eyes[i].enabled=false;
        }
    }
    void NextSleeper(){
        ShutLid();
        int pick=Random.Range(0,4-slain);
        for(int i=0;i<4;i++)if(!stakes[i].enabled&&pick--==0){prey=i;break;}
        huntClock=0;beat=-1;
    }
    void Hunt(){
        if(!hunting)return;
        if(!North){ShutLid();hunting=false;return;}
        huntClock+=Time.deltaTime;
        float interval=1.12f-.14f*slain;
        int n=(int)(huntClock/interval);
        if(n>=5){Hurt(8,"A sleeper fed on you");NextSleeper();return;}
        if(n!=beat){
            beat=n;pulse.volume=.52f*hud.masterVolume*hud.soundEffects;
            pulse.panStereo=(prey%2==0?-.6f:.6f);pulse.PlayOneShot(thud);
        }
        float f=huntClock%interval;
        float lift=Mathf.Clamp01(Mathf.Min(f*12,(.58f-.08f*slain-f)*12));
        for(int i=0;i<4;i++){
            if(i==prey||stakes[i].enabled)continue;
            float fake=slain==0?0:Mathf.Clamp01(Mathf.Min(f*12,(.48f-f)*12));
            covers[i].transform.position=graves[i].transform.position+Vector3.left*(fake*(.45f+.04f*Mathf.Sin(f*42)));
        }
        covers[prey].transform.position=graves[prey].transform.position+Vector3.left*(lift*(.52f+.04f*Mathf.Sin(f*42)));
        eyes[prey].enabled=lift>.65f;
    }
    void Replay(){
        stone=0;show=0;last=-1;
        foreach(var pad in stones)pad.color=dark;
    }
    void Trials(){
        if(runDone)return;
        if(!South){started=false;return;}
        if(!started){
            if(Vector2.Distance(P,new Vector2(72,-14))>2)return;
            started=true;
            for(int i=0;i<5;i++){
                int n=Random.Range(0,i==0?6:5);
                path[i]=i>0 && n>=path[i-1]?n+1:n;
            }
            Replay();
        }
        int under=Station(stones,.94f);
        if(show>=0){
            show+=Time.deltaTime;
            int beat=Mathf.FloorToInt((show-.65f)/.82f);
            int lit=beat>=0 && beat<5 && show-.65f-beat*.82f<.56f?path[beat]:-1;
            if(lit>=0&&last!=lit)audioFx.Cue("Brass");
            last=lit;
            for(int i=0;i<6;i++)stones[i].color=i==lit?gold:dark;
            if(beat>=5){show=-1;last=under;}
            return;
        }
        if(under==last)return;
        last=under;
        if(under<0)return;
        if(under!=path[stone]){audioFx.Cue("Impact");Replay();return;}
        stones[under].color=mint;audioFx.Cue("Boot");
        if(++stone==5){
            foreach(var pad in stones)pad.color=mint;
            runDone=true;hud.potions++;supplies.garlic++;audioFx.Cue("Bell");
            hud.Notify("Memory restored   /   +1 potion and +1 Garlic");
        }
    }

    void Hurt(int n,string msg){
        int lost=Mathf.Min(n,Mathf.Max(0,hud.health-1));
        hud.health-=lost;audioFx.Cue("Impact");hud.Notify(msg+"   -"+lost+" HP");
    }
    void StartWave(){
        phase=1;timer=0;count=sizes[waves];
        float angle=Random.Range(0f,6.28f);
        for(int i=0;i<count;i++){
            float a=angle+(i-1)*6.283f/Mathf.Max(1,count-1);
            var m=i==0?P:P+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*3.15f;
            marks[i]=new Vector2(Mathf.Clamp(m.x,104.7f,119.3f),Mathf.Clamp(m.y,9.6f,18.3f));
            pools[i].transform.position=marks[i]-Vector2.up*1.43f;
            pools[i].enabled=true;hands[i].enabled=false;
            hands[i].transform.position=marks[i]-Vector2.up*.24f;
        }
        audioFx.Cue("Latch");
    }
    void Swarm(){
        timer+=Time.deltaTime;
        if(phase==0){if(timer>.55f)StartWave();return;}
        if(phase==1){
            float t=timer/(1.04f-.085f*waves);
            bool caught=false;
            for(int i=0;i<count;i++){
                pools[i].color=Color.Lerp(new Color(.62f,.15f,.26f),new Color(1,.94f,.75f),t);
                pools[i].transform.localScale=new Vector3(1,1.76f,1)*Mathf.Lerp(.7f,1,t);
                if(t<1)continue;
                hands[i].enabled=true;hands[i].transform.localScale=Vector3.one*.15f;
                caught|=Vector2.Distance(P,marks[i])<1.4f;
            }
            if(t<1)return;
            if(caught)Hurt(GetComponent<DepthJourney>().HasBloodAmulet?BloodAmulet.Reduce(12):12,"Blood hands");
            else audioFx.Cue("Rush");
            phase=2;timer=0;return;
        }
        for(int i=0;i<count;i++){
            hands[i].transform.localScale=new Vector3(1,Mathf.Clamp01(timer*9)*Mathf.Clamp01((.52f-timer)*6),1);
            hands[i].transform.rotation=Quaternion.Euler(0,0,12*Mathf.Sin(i+timer*9));
        }
        if(timer<.52f)return;
        for(int i=0;i<count;i++)hands[i].enabled=pools[i].enabled=false;
        if(++waves==sizes.Length){active=false;audioFx.Cue("Bell");hud.Notify("The blood hands release the stairs.");}
        else StartWave();
    }
    void Ambush(){
        if(!hud.enabled||combat.enabled||Time.deltaTime<=0||!Application.isFocused)return;
        Hunt();Trials();
        if(grabbing){
            timer+=Time.deltaTime;
            float t=Mathf.Clamp01(timer*4);
            lid.transform.position=tomb.transform.position+new Vector3(1.35f,.1f,0)*t;
            lid.transform.rotation=Quaternion.Euler(0,0,-26*t);
            ghoul.transform.position=Vector3.Lerp(tomb.transform.position,(Vector3)P,Mathf.Clamp01(timer/1.95f)*.88f);
            ghoul.transform.localScale=Vector3.one*(1.65f*t);
            ghoul.flipX=P.x<tomb.transform.position.x;
            ghoul.sprite=bites[Mathf.Min(2,(int)(timer*4)%3)];
            var k=Keyboard.current;
            int hit=k?.aKey.wasPressedThisFrame==true?0:k?.dKey.wasPressedThisFrame==true?1:k?.spaceKey.wasPressedThisFrame==true?2:-1;
            if(timer>.2f&&hit>=0&&timer<1.95f){
                if(hit==combo[presses]){presses++;audioFx.Cue("Boot");}
                else{presses=0;audioFx.Cue("Latch");}
            }
            if(presses<3&&timer<1.95f)return;
            grabbing=false;ghoul.enabled=false;walker.enabled=true;
            if(presses==3){audioFx.Cue("Rush");hud.Notify("You slipped past the sleeper.");}
            else Hurt(18,"The sleeper caught you.");
            return;
        }
        if(!walker.enabled)return;
        if(!spent&&P.x>=117.5f&&P.x<123 && Mathf.Abs(P.y)<5){
            spent=grabbing=true;timer=0;walker.enabled=false;
            combo[0]=Random.Range(0,2);combo[1]=1-combo[0];combo[2]=2;
            ghoul.enabled=true;ghoul.transform.position=tomb.transform.position;audioFx.Cue("Latch");return;
        }
        if(!active && waves<sizes.Length && P.x>105 && P.y>9.35f){active=true;timer=0;audioFx.Cue("Bell");}
        if(active)Swarm();
    }
    void OnGUI(){
        string msg=null;float fill=1;
        if(grabbing){
            string[] keys={"A","D","SPACE"};msg="BREAK FREE     ";
            for(int i=0;i<3;i++)msg+=(i<presses?"OK":keys[combo[i]])+"     ";
            fill=(1.95f-timer)/1.75f;
        }else if(active){
            msg="MOVE OFF THE POOLS     "+(waves+1)+" / 4";
            fill=phase==1?1-timer/(1.04f-.085f*waves):1;
        }else if(South&&started&&!runDone){
            msg=show>=0?"WATCH THE GOLD STONES":"REPEAT THE PATH    "+stone+" / 5";
            fill=show>=0?1-show/4.75f:stone/5f;
        }
        if(msg==null)return;
        var tint=GUI.color;var depth=GUI.depth;GUI.depth=-60;
        float w=Mathf.Min(390,Screen.width*.78f),x=(Screen.width-w)/2,y=Screen.height*.69f;
        GUI.color=new Color(.09f,.04f,.08f,.98f);GUI.DrawTexture(new Rect(x,y,w,43),Texture2D.whiteTexture);
        GUI.color=gold;GUI.DrawTexture(new Rect(x,y+39,w*Mathf.Clamp01(fill),4),Texture2D.whiteTexture);
        var label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold};
        GUI.Label(new Rect(x,y,w,39),msg,label);
        GUI.color=tint;GUI.depth=depth;
    }
    void Update(){
        if(!hud)return;
        Ambush();

    }
}
}

