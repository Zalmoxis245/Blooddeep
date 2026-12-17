using UnityEngine;
using UnityEngine.InputSystem;
using Blooddeep.Combat;

namespace BloodDeep.Afonso
{
    // Observe the completed strike after CombatManager.Update and before DepthRooms.LateUpdate.
    [DefaultExecutionOrder(25)]
    public sealed class ShatteredGrace : MonoBehaviour
    {
        CombatManager combat;
        CombatSession session;
        RouteDetails sound;
        Texture2D art;
        bool owned,armed,entryOwned;
        int normal,hp;
        float brokenUntil;
        GUIStyle text;
        void Awake(){
            LoadPoses();sound=GetComponent<RouteDetails>();
            art=Resources.Load<Texture2D>("ShatteredGrace");
        }
        void Start(){combat=FindFirstObjectByType<CombatManager>();}
        public bool Owned=>owned;
        public bool Armed=>armed;
        public void Collect(){owned=true;}
        public void Begin(){entryOwned=owned;session=null;}
        void Update(){
            if(!combat || !combat.enabled || combat.Battle==null){FinishCast();return;}
            var b=combat.Battle;
            if(b!=session){
                FinishCast();impact=-1;session=b;normal=b.Settings.AttackDamage;hp=b.EnemyHealth;
                owned=entryOwned;armed=false;brokenUntil=0;
            }
            TrackStrike(b);
            if(armed && b.EnemyHealth<hp){
                b.Settings.AttackDamage=normal;
                owned=armed=false;brokenUntil=Time.time+1.6f;sound.Cue("Brass");
            }
            hp=b.EnemyHealth;
            if(!owned || armed || combat.IsAttacking || b.Phase!=CombatPhase.PlayerTurn || Time.timeScale<=0)return;
            if(Keyboard.current?.fKey.wasPressedThisFrame!=true)return;
            // Spend a normal action without inflicting damage. Only this battle's private settings change.
            b.Settings.AttackDamage=0;
            try{armed=b.Attack();}
            finally{b.Settings.AttackDamage=armed?normal*3:normal;}
            if(armed)sound.Cue("Brass");
        }
        readonly Sprite[] poses=new Sprite[16];
        SpriteRenderer slash;
        Vector3 anchor,target,baseScale;
        Quaternion facing;
        Camera view;
        bool casting,hidden;
        float clock,impact=-1;

        void LoadPoses(){
            MakeWave();var sheet=Resources.Load<Texture2D>("GraceAscension");
            if(!sheet)return;
            for(int i=0;i<16;i++)
                poses[i]=Sprite.Create(sheet,new Rect(i%8*256,(1-i/8)*320,256,320),
                    new Vector2(87f/256,81f/320),125,0,SpriteMeshType.FullRect);
        }
        void FinishCast(){
            if(!casting)return;
            if(slash)slash.forceRenderingOff=hidden;

            casting=false;if(combat)combat.StrikeSpeed=1f;
        }
        void OnDisable()=>FinishCast();
        void OnDestroy(){if(wave)Destroy(wave);foreach(var pose in poses)if(pose)Destroy(pose);}
        void TrackStrike(CombatSession b){
            var hero=combat.Stage.Player;
            var foe=combat.Stage.Enemy;
            if(!combat.IsAttacking || !hero || !foe){FinishCast();return;}
            if(!casting){
                if(!armed || !poses[0])return;
                view=Camera.main;
                anchor=hero.transform.position;facing=hero.transform.rotation;baseScale=hero.transform.localScale;
                // Combat creates this child lazily on the first attack.
                var child=combat.transform.Find("Brenus slash");
                slash=child?child.GetComponent<SpriteRenderer>():null;
                if(slash){hidden=slash.forceRenderingOff;slash.forceRenderingOff=true;}
                clock=0;impact=-1;casting=true;
            }else if(Application.isFocused)clock+=Mathf.Min(Time.deltaTime*combat.StrikeSpeed,.05f);
            combat.StrikeSpeed=clock<.085f?1f:clock<.39f?.32f:1f;target=foe.bounds.center;
            if(impact<0 && b.EnemyHealth<hp){
                impact=clock;
            }
            // Replace the standard lunge after motion updates, before rendering.
            hero.transform.SetPositionAndRotation(anchor,facing);
            hero.transform.localScale=baseScale;
            int frame=clock<.18f?Mathf.Min(10,(int)(clock*60)):11+Mathf.Min(4,(int)((clock-.18f)*22));
            hero.sprite=poses[frame];
        }
        static void Stroke(Vector2 a,Vector2 b,float width,Color color){
            if(width<=0 || color.a<=0)return;
            var delta=b-a;
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            GUI.color=color;
            GUI.DrawTexture(new Rect(a.x-width*.25f,a.y-width*.5f,delta.magnitude+width*.5f,width),Texture2D.whiteTexture);
            GUI.matrix=saved;
        }
        static Vector2 Ray(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        static void Star(Vector2 p,float r,float f){
            var c=new Color(1,1,.85f,f);
            Stroke(p-Vector2.up*r,p+Vector2.up*r,r*.16f,c);
            Stroke(p-Vector2.right*r*.7f,p+Vector2.right*r*.7f,r*.12f,c);
        }
        Texture2D wave;
        void MakeWave(){
            const int n=192;
            wave=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float v=(y-96)/90f,u=(x-96)/90f;
                if(Mathf.Abs(v)>=1)continue;
                float curve=Mathf.Sqrt(1-v*v);
                float d=.81f*curve-.43f-u-.17f*v;
                float thick=.215f*curve*curve;
                float mist=Mathf.Exp(-Mathf.Abs(d-thick*.45f)*10)*curve;
                float tail=Mathf.Exp(-Mathf.Max(0,d-thick)*6)*curve*(.32f+.25f*Mathf.Sin(y*31f));
                float alpha=d<0?mist:Mathf.Max(mist,tail);
                Color c=new Color(1,.65f,.09f,alpha);
                if(d>=0 && d<thick)c=Color.Lerp(new Color(1,.77f,.18f),new Color(1,1,.94f),Mathf.Clamp01((1-d/thick)*2.8f));
                pixels[y*n+x]=c;
            }
            wave.SetPixels32(pixels);wave.Apply(false,true);
        }
        void DrawStrike(float scale){
            if(!view || !casting || clock<.085f)return;
            float age=impact<0?0:clock-impact;
            if(age>.245f)return;
            Vector2 Project(Vector3 v){
                var p=view.WorldToScreenPoint(v);
                return new Vector2(p.x,Screen.height-p.y)/scale;
            }
            float r=Screen.height/(scale*view.orthographicSize*2);
            Vector2 start=Project(anchor+Vector3.right*.54f),end=Project(target);
            float t=impact<0?Mathf.Clamp01((clock-.085f)/.205f):1;
            float f=1-Mathf.Clamp01(age/.15f);
            Vector2 front=Vector2.Lerp(start,end,t)+Vector2.right*r*age*7;
            float size=r*Mathf.Lerp(1.1f,1.95f,Mathf.Clamp01(t*3))+age*r*3;
            for(int i=2;i>=0;i--){
                GUI.color=new Color(1,1,1,f*(i==0?1:.26f/i));
                GUI.DrawTexture(new Rect(front.x-size*(.68f+i*.105f),front.y-size*.5f,size,size),wave);
            }
            for(int i=0;i<9;i++){
                float k=Mathf.Repeat(i*.381f+t,1);
                Vector2 p=Vector2.Lerp(start,front,k)+Vector2.up*r*Mathf.Sin(i*12.1f)*.5f;
                Star(p,r*(.035f+.052f*k),f*k);
            }
            if(impact<0)return;
            float burst=age/.245f,fade=1-burst;
            Star(end,r*.79f*fade,fade);
            for(int i=0;i<18;i++){
                Vector2 dir=Ray(i*2.4f);
                var p=end+dir*r*Mathf.Sqrt(burst)*(.55f+i%4*.24f);
                Stroke(p,p+dir*r*.26f*fade,fade*3,new Color(1,.82f,.31f,fade));
                if(i%3==0)Star(p,r*.09f*fade,fade);
            }
        }


        void OnGUI(){
            if(Event.current.type!=EventType.Repaint || !art || !combat)return;
            bool battle=combat.enabled;
            if(!owned && (!battle || Time.time>=brokenUntil))return;
            float scale=Mathf.Min(Screen.width/960f,Screen.height/490f);
            if(scale<=0)return;
            var matrix=GUI.matrix;var tint=GUI.color;int depth=GUI.depth;
            GUI.depth=-8;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(battle)DrawStrike(scale);
            float x=battle?Screen.width/scale*.5f-154:18,y=battle?12:102;
            float width=battle?308:178;
            GUI.color=new Color32(203,158,83,255);GUI.DrawTexture(new Rect(x,y,width,50),Texture2D.whiteTexture);
            GUI.color=new Color32(23,14,27,246);GUI.DrawTexture(new Rect(x+1,y+1,width-2,48),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(x+3,y+1,48,48),art);
            text??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            text.normal.textColor=new Color32(255,216,135,255);text.fontSize=14;
            GUI.Label(new Rect(x+51,y+3,width-52,22),"Shattered Grace",text);
            text.fontSize=13;text.normal.textColor=Color.white;
            string line=!battle?"1 strike   /   x3":!owned?"Blade shattered":armed?"Armed  /  Next hit deals "+normal*3:
                session!=null && session.Phase==CombatPhase.PlayerTurn?"F   Equip / costs this turn":"Equip on your turn  /  x3 once";
            GUI.Label(new Rect(x+51,y+23,width-52,23),line,text);
            GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;
        }
    }
}
