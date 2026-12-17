using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDeep.Afonso
{
    // Resolve after walking, before CastleEncounters checks the next boundary.
    [DefaultExecutionOrder(50)]
    public sealed class SpikeHall : MonoBehaviour
    {
        float[] centers = { 59.5f, 64.5f };
        readonly SpriteRenderer[,] plates = new SpriteRenderer[2,3];
        readonly Sprite[] frames = new Sprite[5];
        ExplorationHUD hud;
        RouteDetails room;
        BrenusMovement movement;
        SpriteRenderer actor;
        Transform floor;
        Vector3 start;
        Color original;
        int step;

        readonly int[] pattern=new int[4];
        int Count => 3+index;
        public string Heading => bell?"BLOOD RITE   /   "+(step+1)+" of 5": "SPIKES  "+(index+1)+"/2    /    STEP  "+(step+1)+"/"+Count;
        public string Button => bell?(Aligned?"SPACE   /   NOW":"SPACE when the rings align"): pattern[step]==0?"Q    /    LEFT CLICK":"E    /    RIGHT CLICK";
        float Limit => Mathf.Max(.55f,hud.dodgeSeconds*(index==0?.95f:.78f));
        void Pattern(){
            step=0;
            pattern[0]=Random.Range(0,2);
            pattern[1]=1-pattern[0];
            pattern[2]=Random.Range(0,2);
            pattern[3]=1-pattern[2];
        }
        bool ReadTrial(){
            bool left=Keyboard.current?.qKey.wasPressedThisFrame==true || Mouse.current?.leftButton.wasPressedThisFrame==true;
            bool right=Keyboard.current?.eKey.wasPressedThisFrame==true || Mouse.current?.rightButton.wasPressedThisFrame==true;
            if(Remaining>0 && !left && !right)return false;
            dodged=Remaining>0 && left!=right && (left?0:1)==pattern[step];
            if(!dodged || ++step==Count)return true;
            elapsed=0;room.Cue("Boot");return false;
        }

        int index;
        float elapsed;
        bool resolving, dodged;
        public bool Busy { get; private set; }
        public bool Waiting => Busy && !resolving;
        public bool Cleared => index >= centers.Length;
        public float Remaining => bell?Mathf.Clamp01(1-elapsed/Beat): Mathf.Clamp01(1f-elapsed/Mathf.Max(.1f,Limit));

        bool bell;
        SpriteRenderer ward, pulse;
        Texture2D circle;
        Sprite ring;
        SpriteRenderer blood;
        Camera lens;
        Vector3 oldView, wide;
        float oldZoom, wideZoom, panStart;
        readonly float[] beats={1.48f,1.24f,1.43f,1.14f,1.22f};
        readonly float[] targets={5.5f,4.2f,5.9f,4.7f,3.85f};
        float Beat => beats[Mathf.Min(step,4)];
        float Target => targets[Mathf.Min(step,4)];
        float Radius => Mathf.Lerp(9.7f,1.3f,elapsed/Beat);
        bool Aligned => Mathf.Abs(Radius-Target)<(.68f-.054f*step);
        bool OnBlood(){
            var p=transform.position-floor.position;
            if(Mathf.Abs(p.x)>8 || Mathf.Abs(p.y)>5)return false;
            if(p.sqrMagnitude<=20.25f)return true;
            if(!blood.sprite)return false;
            // Check a small footprint on the painted side seals as well.
            var tex=blood.sprite.texture;
            int x=Mathf.RoundToInt(384+p.x*48),y=Mathf.RoundToInt(240+p.y*48);
            for(int dx=-8;dx<=8;dx+=2)for(int dy=-8;dy<=8;dy+=2)
                if(x+dx>=0 && y+dy>=0 && x+dx<768 && y+dy<480 && tex.GetPixel(x+dx,y+dy).a>.52f)return true;
            return false;
        }
        void FrameRite(float f){
            if(!lens)return;
            lens.transform.position=Vector3.Lerp(oldView,wide,f);
            lens.orthographicSize=Mathf.Lerp(oldZoom,wideZoom,f);
        }
        void BuildBell(){
            bell=true;
            floor=new GameObject("Bell of the damned").transform;
            floor.SetParent(transform.parent,true);
            floor.position=new Vector3(32,14,0);
            blood=new GameObject("Blood inscription").AddComponent<SpriteRenderer>();
            blood.transform.SetParent(floor,false);
            blood.sprite=Resources.Load<Sprite>("BloodRite");
            blood.sortingOrder=-13;
            circle=new Texture2D(128,128,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                float u=x-63.5f,v=y-63.5f;
                float r=Mathf.Sqrt(u*u+v*v);
                float spoke=Mathf.Abs(Mathf.Sin(6*Mathf.Atan2(v,u)));
                float alpha=Mathf.Abs(r-58)<1.4f || (r>49 && r<63 && spoke<.15f)?1:
                    Mathf.Abs(r-54)<.8f?.57f:Mathf.Clamp01(1-Mathf.Abs(r-58)/6)*.36f;
                circle.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            circle.Apply(false,true);
            ring=Sprite.Create(circle,new Rect(0,0,128,128),Vector2.one*.5f,128,0,SpriteMeshType.FullRect);
            SpriteRenderer Ring(string title,int order){
                var sr=new GameObject(title).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(floor,false);sr.sprite=ring;sr.sortingOrder=order;return sr;
            }
            ward=Ring("Golden ward",-4);pulse=Ring("Blood echo",-3);
            ward.enabled=pulse.enabled=false;
            ward.color=new Color(1,.79f,.32f);
        }
        public string TollNotice {get;private set;} int misses;
        string BloodToll(){
            if(++misses!=2)return null;
            var bag=GetComponent<DepthSupplies>();
            bool garlic=bag && bag.garlic>0, ash=bag && bag.ash>0;
            int choices=(garlic?1:0)+(ash?1:0)+(hud.potions>0?1:0);
            if(choices==0)return "No consumables to lose";
            int pick=Random.Range(0,choices);
            if(garlic && pick--==0){bag.garlic--;return "Lost 1 Garlic";}
            if(ash && pick--==0){bag.ash--;return "Lost 1 Ward Ash";}
            hud.potions--;return "Lost 1 Healing Potion";
        }
        void Toll(){
            if(!Busy){
                blood.color=new Color(.88f,.78f,.8f,.9f+.08f*Mathf.Sin(Time.time*2));
                if(!movement.enabled || !OnBlood())return;
                panStart=Time.time;lens=Camera.main;oldView=lens.transform.position;oldZoom=lens.orthographicSize;
                wide=new Vector3(32,13.3f,oldView.z);
                wideZoom=Mathf.Max(7.5f,8.6f/lens.aspect);
                movement.enabled=false;Busy=true;step=0;elapsed=-.68f;
                transform.position=new Vector3(floor.position.x,floor.position.y,transform.position.z);
                oldView=new Vector3(floor.position.x,floor.position.y,oldView.z);
                FrameRite(0);
                room.Cue("Bell");return;
            }
            if(!Application.isFocused)return;
            elapsed+=Time.deltaTime;
            if(resolving){
                float t=Mathf.Clamp01(elapsed/.75f);
                FrameRite(1-Mathf.SmoothStep(0,1,t));
                pulse.transform.localScale=Vector3.one*(Target+7*t);
                pulse.color=new Color(1,.83f,.45f,1-t);
                blood.color=Color.Lerp(Color.white,new Color(.42f,.26f,.28f,.54f),t);
                if(t>=1){
                    index=centers.Length;Busy=resolving=false;pulse.enabled=false;
                    movement.enabled=true;hud.Notify("Bell silenced. Defeat the Blood Knight Commander.");
                }
                return;
            }
            FrameRite(Mathf.SmoothStep(0,1,(Time.time-panStart)/.52f));
            blood.color=Color.Lerp(new Color(.74f,.37f,.43f),Color.white,1-Mathf.Clamp01(Mathf.Abs(Radius-Target)/4));
            ward.enabled=true;pulse.enabled=elapsed>=0;
            ward.transform.localScale=Vector3.one*Target;
            pulse.transform.localScale=Vector3.one*Radius;
            pulse.color=Aligned?Color.white:new Color(1,.19f,.22f);
            if(elapsed<0)return;
            bool press=Keyboard.current?.spaceKey.wasPressedThisFrame==true;
            if(!press && elapsed<Beat)return;
            if(press && Aligned){
                step++;resolving=step==5;room.Cue(resolving?"Brass":"Bell");
                ward.enabled=false;elapsed=resolving?0:-.19f;
            }else{
                int harm=Mathf.Clamp(hud.spikeDamage,0,Mathf.Max(0,hud.health-1));
                hud.TakeDamage(harm);room.Cue("Impact");
                string toll=BloodToll();if(toll!=null)TollNotice=toll; hud.Notify(toll ?? ((Radius>Target?"Too early":"Too late")+"   -"+harm+" HP   /   Retry this beat"));
                elapsed=toll==null?-.31f:-1.15f;
            }
        }
        void Start()
        {
            hud=GetComponent<ExplorationHUD>();
            if(DepthJourney.Inside)centers=new[]{34f,36.35f};
            room=GetComponent<RouteDetails>();
            movement=GetComponent<BrenusMovement>();
            actor=GetComponent<SpriteRenderer>();
            if(DepthJourney.Inside){BuildBell();return;} var sheet=Resources.Load<Texture2D>("BDHallSpikes");
            if(!sheet || sheet.width!=144 || sheet.height!=400){
                Debug.LogError("Spike hall needs the 144 x 400 trap sheet.",this);
                index=centers.Length; enabled=false; return;
            }
            floor=new GameObject("Bridge hall spike plates").transform;
            floor.SetParent(transform.parent,true);
            for(int f=0;f<5;f++)
                frames[f]=Sprite.Create(sheet,new Rect(56,320-f*80,32,80),
                    new Vector2(.5f,.3f),16,0,SpriteMeshType.FullRect);
            for(int i=0;i<centers.Length;i++)
            for(int j=0;j<3;j++){
                var plate=new GameObject("Pressure plate").AddComponent<SpriteRenderer>();
                plate.transform.SetParent(floor,false);
                plate.transform.position=new Vector3(centers[i],(DepthJourney.Inside?10:-4)+j*3,0);
                plate.sortingOrder=-5-j;
                plate.sprite=frames[0];
                plates[i,j]=plate;
            }
        }

        void Pose(int frame,Color tint)
        {
            for(int j=0;j<3;j++){
                plates[index,j].sprite=frames[frame];
                plates[index,j].color=tint;
            }
        }

        void LateUpdate()
        {
            if(Cleared || !hud.enabled || Time.deltaTime<=0) return; if(bell){Toll();return;}
            if(!Busy){
                
                if(DepthJourney.Inside && (transform.position.y<9 || transform.position.y>19 || transform.position.x>centers[index]+1.25f))return;
                if(!movement.enabled || transform.position.x<centers[index]-1.25f) return;
                start=transform.position;
                original=actor.color;
                movement.enabled=false;
                Busy=true;
                Pattern();
                elapsed=0;
                room.Cue("Latch");
                Pose(1,Color.red);
                return;
            }
            elapsed+=Time.deltaTime;
            if(Waiting){
                Pose(1,Color.Lerp(new Color(1,.2f,.1f),Color.white,Mathf.PingPong(elapsed*4,1)));
                if(!ReadTrial())return;
                resolving=true;
                elapsed=0;
                room.Cue(dodged?"Rush":"Impact");
                if(dodged)hud.Notify(index==0?"First row cleared. Four steps next.":DepthJourney.Inside?"Spikes cleared. Defeat the Blood Knight.":"Spikes cleared. The stores lie east.");
                else{
                    int damage=Mathf.Clamp(hud.spikeDamage,0,Mathf.Max(0,hud.health-1));
                    hud.TakeDamage(damage);
                    hud.Notify(damage>0 ? "Caught by spikes    -"+damage+" HP"+"   /   Try again" : "Caught by spikes    Barely survived");
                }
            }
            float t=Mathf.Clamp01(elapsed/.62f);
            Pose(Mathf.Clamp((int)(Mathf.Sin(t*Mathf.PI)*6),0,4),Color.white);
            if(dodged){
                float x=centers[index]+1.15f;
                
                var end=new Vector3(x,start.y,start.z);
                transform.position=Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t))+
                    Vector3.up*(Mathf.Sin(t*Mathf.PI)*.88f);
            }else{
                actor.color=Color.Lerp(Color.red,original,t);
                transform.position=start+Vector3.left*(.22f*Mathf.Sin(t*Mathf.PI));
            }
            if(t<1)return;
            if(!dodged)transform.position=start;
            if(!dodged){
                transform.position=new Vector3(centers[index]-1.7f,start.y,start.z);
                Pose(0,Color.white);
                actor.color=original;
                Busy=resolving=false;
                movement.enabled=true;
                return;
            }
            actor.color=original;
            Pose(0,new Color(.48f,.48f,.53f));
            index++;
            Busy=resolving=false;
            movement.enabled=true;
        }
        void OnDestroy()
        {
            if(circle)Destroy(circle);if(ring)Destroy(ring);if(floor)Destroy(floor.gameObject);
            foreach(var sprite in frames)if(sprite)Destroy(sprite);
        }
    }
}
