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
    public bool Allows(Vector2 p)=>sun&&moon||p.y<6||p.x<80;
    public void Setup(ExplorationHUD h,RouteDetails fx,CombatManager c,ShatteredGrace g,CastleMonster[] guards){
        hud=h;audioFx=fx;combat=c;sword=g;Haunt();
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
        if(won)return "Crimson Court cleared";
        if(P.x>104)return P.y>6?"Descend to the throne":"Defeat the Lord of Ash";
        if(P.x>82&&P.y>7)return "East to the throne stairs";
        if(sun&&moon)return P.x>80?"Return west, then north":"Take the northeast pass";
        if(P.x>80&&P.y<6)return "Return west to the fork";if(P.y>7&&!sun)return "Light all five lamps";
        if(P.y< -7&&!moon)return "Balance the scales";
        return sun?"South • Balance the scales":moon?"North • Light the lamps":"Break both seals • N / S";
    }
    int Nearby(Vector2 p,float r=2)=>Vector2.Distance(P,p)<r?1:0;
    int Station(SpriteRenderer[] row){
        for(int i=0;i<row.Length;i++)if(Nearby(row[i].transform.position,1.48f)>0)return i;
        return -1;
    }
    int Chest(){
        for(int i=0;i<4;i++)if(chests[i].sprite==audioFx.Icon(7)&&Nearby(sites[i],2.35f)>0)return i;
        return -1;
    }
    public string Prompt(){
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
        int k=Chest();
        if(k>=0){
            chests[k].sprite=audioFx.Icon(8);audioFx.Cue("Latch");
            if(k!=2)garlic++;
            if(k!=1)ash++;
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
    int garlic,ash,entryGarlic,entryAsh,hits,prevHp,prevEnemy,baseDamage;
    int[] damage;
    CombatSession battle;
    bool shield,open,used;
    bool Turn=>combat.enabled&&!combat.IsAttacking&&battle!=null&&battle.Phase==CombatPhase.PlayerTurn;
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
        sr.sprite=Sprite.Create(tex,new Rect(0,0,48,48),new Vector2(.5f,0),16,0,SpriteMeshType.FullRect);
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
        ghoul=Prop("Sleeper",22,(x,y)=>{
            int d=Mathf.Abs(x);
            if(y<20&&d<10)return d<2?0xa51c32:0x322036;
            if(y>=18&&y<33&&d<7){
                if(y==27&&d>=2&&d<=4)return 0xff172f;
                if(y<23&&d==2)return 0xfff4ce;
                return y>30||d>5?0x201425:y<23?0x4c2530:0xc6b5b4;
            }
            if(d>=8&&d<12&&y>12&&y<27)return 0xb2a0ad;
            if(d>=8&&d<14&&y>=27&&y<33&&d%2==0)return 0xf6ddbf;
            return 0;
        });
        ghoul.enabled=false;
        lid.transform.position=tomb.transform.position=new Vector3(113.7f,1,0);
    }
    void OnDestroy(){foreach(var sprite in hauntedArt)if(sprite){Destroy(sprite.texture);Destroy(sprite);}}
    int waves;
    float nextWave,grabTime;
    Vector2 mark;
    bool rising,spent,grabbing;
    float remaining;
    void Hurt(int amount,string message){
        hud.health=Mathf.Max(1,hud.health-amount);audioFx.Cue("Impact");hud.Notify(message);
    }
    void Ambush(){
        if(!hud.enabled||combat.enabled||Time.deltaTime<=0||!Application.isFocused)return;
        if(grabbing){
            remaining-=Time.deltaTime;
            float t=Mathf.Clamp01((1.15f-remaining)*3.8f);
            lid.transform.position=tomb.transform.position+new Vector3(1.45f,-.28f,0)*t;
            lid.transform.rotation=Quaternion.Euler(0,0,-26*t);
            ghoul.transform.position=Vector3.Lerp(tomb.transform.position,(Vector3)P,Mathf.Clamp01(1-remaining/1.15f)*.8f);
            ghoul.transform.localScale=Vector3.one*t;
            bool dodge=Keyboard.current?.spaceKey.wasPressedThisFrame==true;
            if(!dodge&&remaining>0)return;
            grabbing=false;ghoul.enabled=false;walker.enabled=true;
            lid.transform.position=tomb.transform.position+new Vector3(1.55f,-.25f,0);
            lid.transform.rotation=Quaternion.Euler(0,0,-26);
            if(dodge){
                transform.position=new Vector3(110,2,transform.position.z);
                audioFx.Cue("Rush");hud.Notify("You slipped past the sleeper.");
            }else Hurt(15,"The sleeper caught you.");
            return;
        }
        if(!walker.enabled)return;
        if(!spent&&P.x>109&&P.x<116&&P.y<4&&P.y>0){
            spent=grabbing=true;remaining=1.15f;walker.enabled=false;
            ghoul.enabled=true;audioFx.Cue("Latch");return;
        }
        if(rising){
            float t=(Time.time-grabTime)/.95f;
            pool.transform.localScale=Vector3.one*(.76f+.24f*Mathf.Clamp01(t));
            pool.color=Color.Lerp(new Color(1,.6f,.7f),Color.white,Mathf.PingPong(t*5,1));
            claw.transform.localScale=new Vector3(1,Mathf.SmoothStep(0,1,(t-.78f)*4),1);
            if(t>=1){
                rising=false;waves++;nextWave=Time.time+.64f;
                if(Vector2.Distance(P,mark)<1.42f){
                    bool protectedByAmulet=GetComponent<DepthJourney>().HasBloodAmulet;
                    Hurt(protectedByAmulet?BloodAmulet.Reduce(12):12,"Blood hand caught you.");
                }
                else audioFx.Cue("Rush");
            }
        }else{
            if(Time.time>nextWave-.32f)pool.enabled=claw.enabled=false;
            if(waves>=2||Time.time<nextWave||P.x<104||P.x>120||P.y<8)return;
            mark=P;grabTime=Time.time;rising=true;audioFx.Cue("Gale");
            pool.enabled=claw.enabled=true;
            pool.transform.position=mark-Vector2.up*.81f;
            claw.transform.position=mark-Vector2.up*.2f;
            claw.transform.localScale=Vector3.zero;
            hud.Notify("Blood hands   /   Move off the red pool!");
        }
    }
    void GrabPrompt(){
        if(!grabbing)return;
        var tint=GUI.color;var depth=GUI.depth;GUI.depth=-60;
        float w=Mathf.Min(370,Screen.width*.78f),x=(Screen.width-w)/2,y=Screen.height*.64f;
        GUI.color=new Color(.09f,.04f,.08f,.98f);GUI.DrawTexture(new Rect(x,y,w,54),Texture2D.whiteTexture);
        GUI.color=gold;GUI.DrawTexture(new Rect(x,y+49,w*Mathf.Clamp01(remaining/1.15f),4),Texture2D.whiteTexture);
        var label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold};
        GUI.Label(new Rect(x,y,w,48),"DODGE    •    SPACE",label);
        GUI.color=tint;GUI.depth=depth;
    }

    void Update(){
        if(!hud)return;Ambush();
        if(!combat.enabled){battle=null;open=false;return;}
        var b=combat.Battle;if(b==null)return;
        if(battle!=b){
            if(battle==null){entryGarlic=garlic;entryAsh=ash;}
            else{garlic=entryGarlic;ash=entryAsh;}
            battle=b;hits=0;shield=used=open=false;
            baseDamage=b.Settings.AttackDamage;prevHp=b.Health;prevEnemy=b.EnemyHealth;
            damage=System.Array.ConvertAll(b.Settings.Attacks,a=>a.Damage);
        }
        if(prevEnemy>b.EnemyHealth&&hits>0)hits--;
        if(prevHp>b.Health&&shield)Ward(false);
        prevHp=b.Health;prevEnemy=b.EnemyHealth;
        b.Settings.AttackDamage=baseDamage*(sword.Armed?3:1)*(hits>0?3:2)/2;
        if(!Turn){open=false;used=false;return;}
        var k=Keyboard.current;
        if(!used&&k?.cKey.wasPressedThisFrame==true)open=!open;
        if(k?.escapeKey.wasPressedThisFrame==true)open=false;
        if(open){
            if(k?.digit1Key.wasPressedThisFrame==true)Spend(0);
            if(k?.digit2Key.wasPressedThisFrame==true)Spend(1);
            if(k?.digit3Key.wasPressedThisFrame==true)Spend(2);
        }
    }
    void Ward(bool value){
        shield=value;
        for(int i=0;i<damage.Length;i++)battle.Settings.Attacks[i].Damage=value?Mathf.Max(1,damage[i]/2):damage[i];
    }
    void Spend(int i){
        if(!Turn||used)return;
        if(i==0&&garlic>0&&hits==0){garlic--;hits=2;battle.Settings.AttackDamage=baseDamage*(sword.Armed?3:1)*3/2;}
        else if(i==1&&ash>0&&!shield){ash--;Ward(true);}
        else if(i==2&&battle.Heal()){}
        else return;
        used=true;open=false;audioFx.Cue("Flask");
    }
    void OnGUI(){GrabPrompt();
        if(!combat||!combat.enabled||battle==null||battle.Finished)return;
        var old=GUI.matrix;var color=GUI.color;int depth=GUI.depth;GUI.depth=-15;
        float s=Mathf.Min(Screen.width/960f,Screen.height/490f);
        if(s<=0){GUI.depth=depth;return;}
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float y=Screen.height/s*.5f-75;
        var style=new GUIStyle(GUI.skin.button){fontSize=15,fontStyle=FontStyle.Bold};
        style.normal.textColor=new Color(1,.85f,.56f);
        if(Turn){
            if(GUI.Button(new Rect(15,y,178,36),used?"Item used":"C   /   Consumables",style)&&!used)open=!open;
            if(open&&!used){
                GUI.color=new Color(.07f,.04f,.1f,.98f);GUI.DrawTexture(new Rect(12,y+36,281,126),Texture2D.whiteTexture);GUI.color=color;
                if(GUI.Button(new Rect(16,y+39,272,39),"1   Garlic x"+garlic+"    +50% / 2 hits",style))Spend(0);
                if(GUI.Button(new Rect(16,y+80,272,39),"2   Ward ash x"+ash+"    Half next hit",style))Spend(1);
                if(GUI.Button(new Rect(16,y+121,272,39),"3   Potion x"+battle.Potions+"    Heal / ends turn",style))Spend(2);
            }
        }
        if(!open&&(hits>0||shield))GUI.Box(new Rect(15,y+40,210,28),(hits>0?"Garlic x"+hits+"  ATK "+battle.Settings.AttackDamage+"  ":"")+(shield?"Ward active":""));
        GUI.matrix=old;GUI.color=color;GUI.depth=depth;
    }
}
}
