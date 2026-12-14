using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDeep.Afonso
{
    // Resolve after walking, before CastleEncounters checks the next boundary.
    [DefaultExecutionOrder(50)]
    public sealed class SpikeHall : MonoBehaviour
    {
        static readonly float[] centers = { 59.5f, 64.5f };
        readonly SpriteRenderer[,] plates = new SpriteRenderer[2,3];
        readonly Sprite[] frames = new Sprite[5];
        ExplorationHUD hud;
        RouteDetails room;
        BrenusMovement movement;
        SpriteRenderer actor;
        Transform floor;
        Vector3 start;
        Color original;
        int index;
        float elapsed;
        bool resolving, dodged;
        public bool Busy { get; private set; }
        public bool Waiting => Busy && !resolving;
        public bool Cleared => index >= centers.Length;
        public float Remaining => Mathf.Clamp01(1f-elapsed/Mathf.Max(.1f,hud.dodgeSeconds));

        void Start()
        {
            hud=GetComponent<ExplorationHUD>();
            room=GetComponent<RouteDetails>();
            movement=GetComponent<BrenusMovement>();
            actor=GetComponent<SpriteRenderer>();
            var sheet=Resources.Load<Texture2D>("BDHallSpikes");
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
                plate.transform.position=new Vector3(centers[i],-4+j*3,0);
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
            if(Cleared || !hud.enabled || Time.deltaTime<=0) return;
            if(!Busy){
                if(!movement.enabled || transform.position.x<centers[index]-1.25f) return;
                start=transform.position;
                original=actor.color;
                movement.enabled=false;
                Busy=true;
                elapsed=0;
                room.Cue("Latch");
                Pose(1,Color.red);
                return;
            }
            elapsed+=Time.deltaTime;
            if(Waiting){
                Pose(1,Color.Lerp(new Color(1,.2f,.1f),Color.white,Mathf.PingPong(elapsed*4,1)));
                bool pressed=Keyboard.current?.spaceKey.wasPressedThisFrame==true ||
                    Gamepad.current?.buttonEast.wasPressedThisFrame==true ||
                    Mouse.current?.leftButton.wasPressedThisFrame==true;
                if(Remaining>0 && !pressed)return;
                dodged=pressed && Remaining>0;
                resolving=true;
                elapsed=0;
                room.Cue(dodged?"Rush":"Impact");
                if(dodged)hud.Notify("Dodged the spikes!");
                else{
                    int damage=Mathf.Clamp(hud.spikeDamage,0,Mathf.Max(0,hud.health-1));
                    hud.TakeDamage(damage);
                    hud.Notify(damage>0 ? "Caught by spikes    -"+damage+" HP" : "Caught by spikes    Barely survived");
                }
            }
            float t=Mathf.Clamp01(elapsed/.62f);
            Pose(Mathf.Clamp((int)(Mathf.Sin(t*Mathf.PI)*6),0,4),Color.white);
            if(dodged){
                var end=new Vector3(centers[index]+1.15f,start.y,start.z);
                transform.position=Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t))+
                    Vector3.up*(Mathf.Sin(t*Mathf.PI)*.88f);
            }else{
                actor.color=Color.Lerp(Color.red,original,t);
                transform.position=start+Vector3.left*(.22f*Mathf.Sin(t*Mathf.PI));
            }
            if(t<1)return;
            if(!dodged)transform.position=start;
            actor.color=original;
            Pose(0,new Color(.48f,.48f,.53f));
            index++;
            Busy=resolving=false;
            movement.enabled=true;
        }
        void OnDestroy()
        {
            if(floor)Destroy(floor.gameObject);
            foreach(var sprite in frames)if(sprite)Destroy(sprite);
        }
    }
}

