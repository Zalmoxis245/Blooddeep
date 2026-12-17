using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDeep.Afonso
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ExplorationHUD : MonoBehaviour
    {
        [Header("Castle audio")]
        [Range(0,1)] public float masterVolume=.25f;
        [Range(0,1)] public float wind=.36f;
        [Range(0,1)] public float ambience=.28f;
        [Range(0,1)] public float torches=.43f;
        [Range(0,1)] public float footsteps=.34f;
        [Range(0,1)] public float bell=.37f;
        [Range(0,1)] public float soundEffects=.51f;
        [Header("Spike hall")]
        [Range(.5f,4f)] public float dodgeSeconds=1.4f;
        [Range(1,50)] public int spikeDamage=15;
        SpikeHall traps;
        DepthRooms depths;
        DepthJourney journey;
        bool KeySlot => hasKey || (depths && depths.HasSeal);
        [Header("Player")]

        [Min(1)] public int maxHealth = 100;
        [Min(0)] public int health = 100;
        [Min(0)] public int potions = 2;
        [Min(1)] public int healing = 30;
        public bool hasLetter, hasKey;
        public string objectiveOverride;
        Texture2D portrait;
        GUIStyle label;
        float expires;
        string message, prompt;
        bool searched, inspected;
        int action;

        static readonly Color gold = new Color32(219,176,111,255);
        static readonly Color bronze = new Color32(125,89,58,255);
        static readonly Color ink = new Color32(14,11,20,238);
        static readonly Color ivory = new Color32(255,239,210,255);
        static readonly Color ruby = new Color32(181,13,40,255);

        internal bool unlocked;
        RouteDetails room;
        void Awake()
        {
            portrait=GetComponent<SpriteRenderer>().sprite.texture;
            journey=gameObject.AddComponent<DepthJourney>();
            room=gameObject.AddComponent<RouteDetails>();
            if(DepthJourney.Inside)depths=gameObject.AddComponent<DepthRooms>();
            if(!DepthJourney.Court)traps=gameObject.AddComponent<SpikeHall>();
        }
        // Menu scenes use a separate UI action asset with device-agnostic Submit bindings.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void KeyboardMenus(){
            UnityEngine.SceneManagement.SceneManager.sceneLoaded-=FilterMenus;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded+=FilterMenus;
        }
        static void FilterMenus(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode){
            foreach(var ui in FindObjectsByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                if(!ui.actionsAsset)continue;
                foreach(var map in ui.actionsAsset.actionMaps)
                    foreach(var action in map.actions)
                        for(int i=0;i<action.bindings.Count;i++){
                            var binding=action.bindings[i];
                            var path=binding.path;
                            if(path=="*/{Submit}")action.ApplyBindingOverride(i,"<Keyboard>/enter");
                            else if(path=="*/{Cancel}")action.ApplyBindingOverride(i,"<Keyboard>/escape");
                            else if(path.StartsWith("<Gamepad>")||path.StartsWith("<Joystick>")||path.StartsWith("<XRController>"))
                                action.ApplyBindingOverride(i,"");
                        }
            }
        }
        public bool HasSilver {get;private set;}
        // Actual crate centres in the stores. The key and blade never share a crate.
        readonly Vector2[] caches={
            new Vector2(76.5f,3.5f),new Vector2(79.5f,2.5f),new Vector2(83.5f,3.5f),
            new Vector2(85.5f,2.5f),new Vector2(77.5f,-4),new Vector2(78.5f,-5.5f),
            new Vector2(79.5f,-4.5f),new Vector2(82.5f,-3.5f),new Vector2(83.5f,-4),
            new Vector2(82.5f,-5.5f),new Vector2(86.5f,-4.5f),new Vector2(74.5f,2.5f)};
        int checkedBoxes,nearBox;
        int NearestCrate(Vector2 p){
            int best=-1;float limit=1.55f;
            for(int i=0;i<caches.Length;i++){
                if((checkedBoxes&(1<<i))!=0)continue;
                float d=Vector2.Distance(caches[i],p);
                if(d<limit){best=i;limit=d;}
            }
            return best;
        }
        void SearchCrate(){
            int i=NearestCrate(transform.position);
            if(i<0)return;
            checkedBoxes|=1<<i;
            if(i==10){
                HasSilver=true;room.Cue("Brass");
                Notify("Silver sword equipped. You can wound the Knight and Cazimir.");
            }else if(i==1){
                hasKey=true;room.Cue("Latch");Notify("Brass key found. It opens the cell chest.");
            }else{
                room.Cue("Boot");Notify("Empty crate.");
            }
        }
        void ReadLetter(){
            hasLetter=true;room.Cue("Page");
            Notify(HasSilver?"Hunter's warning    /    Only silver wounds the Blood Knight and Cazimir.":
                "Knight and Cazimir resist steel. Find silver in the stores.");
            expires+=2.5f;
        }
        public bool SilverRequired(string enemy)=>!HasSilver &&
            (enemy=="Blood Knight"||enemy=="Count Cazimir"||enemy=="Vampire Lord");



        void UseKey()
        {
            if(depths){depths.KeyHint();return;}
            if(unlocked){Notify("The cell chest is empty.");return;}
            if(!hasKey){Notify("Find the brass key in the stores.");return;}
            if(Vector2.Distance(transform.position,RouteDetails.Chest)>=3f){
                Notify("The brass key fits the chest in the cells.");return;
            }
            unlocked=true; hasKey=false; potions++;
            room.Cue("Latch"); Notify("Cell chest unlocked    +1 healing potion");
        }

        public void TakeDamage(int amount) => health = Mathf.Max(0,health-Mathf.Max(0,amount));
        public void Notify(string text)
        {
            message=text;
            expires=Time.unscaledTime+2.7f;
        }

        public void Drink()
        {
            if(potions<=0) { Notify("No potions left"); return; }
            if(health>=maxHealth) { Notify("Health is full"); return; }
            int gain=Mathf.Min(healing,maxHealth-health);
            health+=gain;
            potions--; room.Cue("Flask");
            Notify("Restored "+gain+" health");
        }

        string Objective()
        {
            if(!string.IsNullOrWhiteSpace(objectiveOverride)) return objectiveOverride;
            if(depths)return depths.Objective();
            float x=transform.position.x;
            if(x<19) return "Enter the castle";
            if(x<39) return "Follow Cazimir east";
            if(x<53) return "Cross the ravine";
            if(x>=54 && x<70 && traps && !traps.Cleared) return "Dodge the spike traps"; if(x<72) return "Reach the servants' stores";
            if(x<91) return HasSilver?"Continue east to the cells":"Search the stores";
            if(hasLetter&&!HasSilver)return "Find silver in the stores";
            if(x<112) return hasKey ? "Unlock the cell chest" : "Pass through the cells";
            if(x<131 && !inspected) return "Examine the fallen hunter";
            if(x<140) return "Reach the twin tombs";
            return "Enter the twin tombs";
        }

        void Update()
        {
            if(traps && traps.Busy)return; var k=Keyboard.current;
            Vector2 p=transform.position;
            action=0; prompt=null;
            if(!depths&&!hasLetter&&p.x>=107.5f)ReadLetter();
            nearBox=depths?-1:NearestCrate(p);
            if(depths){prompt=depths.Prompt();action=7;}
            else if(!searched && Vector2.Distance(p,new Vector2(6,1.7f))<3.35f){action=1;prompt="Search hay cart";}
            else if(!hasLetter && Vector2.Distance(p,RouteDetails.Letter)<3){action=2;prompt="Read hunter warning";}
            else if(nearBox>=0){action=3;prompt="Search crate";}
            else if(!unlocked && Vector2.Distance(p,RouteDetails.Chest)<3){action=6;prompt=hasKey?"Unlock cell chest":"Check locked chest";}
            else if(Vector2.Distance(p,new Vector2(120,-.5f))<2.7f){action=4;prompt="Examine the fallen hunter";}
            else if(Vector2.Distance(p,new Vector2(143,-.5f))<4){action=5;prompt="Descend to the depths";}
            if(k?.lKey.wasPressedThisFrame==true){if(hasLetter)ReadLetter();else Notify("No letter collected");return;}
            if(k?.kKey.wasPressedThisFrame==true){UseKey();return;}
            if(k?.qKey.wasPressedThisFrame==true) Drink();
            if(k?.eKey.wasPressedThisFrame==true) Interact();
        }

        public void Interact()
        {
            switch(action)
            {
                case 1: searched=true; potions++; room.Cue("Flask"); Notify("Found a healing potion"); break;
                case 2: ReadLetter(); break;
                case 6: UseKey(); break;
                case 3: SearchCrate(); break;
                case 4: inspected=true; Notify("Two sets of footprints lead to the tombs."); break;
                case 5: journey.Descend(); break;
                case 7: depths.Use(); break;
            }
        }

        static void Box(float x,float y,float w,float h,Color color)
        {
            if(w<=0 || h<=0)return;
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        static void Frame(float x,float y,float w,float h,Color edge)
        {
            Box(x+2,y+3,w,h,new Color(0,0,0,.48f));
            Box(x,y,w,h,edge);
            Box(x+1,y+1,w-2,h-2,ink);
            for(int i=0;i<4;i++)
            {
                float a=x+(i%2)*(w-3), b=y+(i/2)*(h-3);
                Box(a,b,3,3,gold);
            }
        }

        void Text(float x,float y,float w,float h,string s,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            label.fontSize=size;label.normal.textColor=color; label.alignment=align;
            GUI.Label(new Rect(x,y,w,h),s,label);
        }

        void Slot(float x,float y,int item,bool full)
        {
            Frame(x,y,50,50,full?bronze:new Color(.31f,.27f,.29f));
            if(!full){Box(x+23,y+23,4,4,bronze);return;}
            x+=25;y+=24;
            if(item==0)
            {
                Box(x-5,y-17,10,6,bronze);Box(x-7,y-12,14,4,gold);
                Box(x-5,y-8,10,8,ivory);Box(x-10,y-3,20,16,ivory);
                Box(x-7,y-6,14,22,ivory);Box(x-8,y,16,11,ruby);Box(x-5,y-2,10,16,ruby);
                Box(x-6,y+1,3,6,Color.white);Box(x-3,y+11,8,2,new Color(.44f,0,.08f));
            }
            if(item==3){
                Box(x-3,y-14,6,23,new Color32(147,186,215,255));Box(x-3,y-14,3,22,ivory);
                Box(x-1,y-17,2,4,ivory);Box(x-9,y+5,18,3,gold);Box(x-2,y+8,4,8,bronze);Box(x-3,y+15,6,3,gold);
            }
            if(item==1)
            {
                Box(x-11,y-14,22,28,gold);Box(x-10,y-13,20,24,ivory);
                for(int i=0;i<3;i++) Box(x-7,y-9+4*i,13-i,1,bronze);
                Box(x+2,y+3,8,8,ruby);
            }
            if(item==2)
            {
                Box(x-7,y-15,14,13,gold);Box(x-4,y-12,8,7,ink);
                Box(x-2,y-3,4,19,gold);Box(x,y+6,8,3,gold);Box(x,y+12,8,3,gold);
            }
        }

        void OnGUI()
        {
            if((!traps || !traps.Busy) && Event.current.type==EventType.MouseDown && Event.current.button==0){
                float z=Mathf.Min(Screen.width/960f,Screen.height/490f);
                if(z>0){
                    Vector2 m=Event.current.mousePosition/z;
                    float bottom=Screen.height/z;
                    if(new Rect(18,bottom-70,50,50).Contains(m) || new Rect(186,bottom-64,82,38).Contains(m)) Drink();
                    else if(hasLetter && !HasSilver && new Rect(74,bottom-70,50,50).Contains(m)) ReadLetter();
                    else if(KeySlot && new Rect(130,bottom-70,50,50).Contains(m)) UseKey();
                    else if(prompt!=null && expires<=Time.unscaledTime && new Rect(Mathf.Max(328,(Screen.width/z-300)/2),bottom-68,300,45).Contains(m)) Interact();
                }
            }
            if(Event.current.type!=EventType.Repaint)return;
            label ??= new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,wordWrap=false,padding=new RectOffset(),clipping=TextClipping.Clip};
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/960f,Screen.height/490f);
            if(scale<=0)return;
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            Frame(18,18,317,76,bronze);
            Frame(24,24,64,64,gold);
            Box(26,26,60,60,new Color(.3f,.08f,.12f));
            GUI.DrawTextureWithTexCoords(new Rect(26,26,60,60),portrait,new Rect(53/150f,94/150f,52/150f,52/150f));
            Text(101,26,115,24,"BRENUS",18,gold);
            Text(208,26,112,24,health+" / "+maxHealth,16,ivory,TextAnchor.MiddleRight);
            Box(101,56,219,20,bronze);Box(102,57,217,18,new Color(.19f,.034f,.079f));
            float fill=213*Mathf.Clamp01(health/(float)Mathf.Max(1,maxHealth));
            Box(104,59,fill,14,ruby);Box(104,59,fill,3,new Color(.94f,.18f,.23f));
            Box(104,69,fill,4,new Color(.51f,.015f,.076f));
            for(int i=1;i<5;i++) Box(104+i*42.6f,59,1,14,new Color(0,0,0,.45f));

            Frame(w-342,18,324,68,bronze);
            if(depths && depths.HasBloodAmulet){
                Frame(18,100,244,36,bronze);
                GUI.DrawTexture(new Rect(24,104,28,28),depths.AmuletIcon);
                Text(59,100,199,36,"Blood damage  -30%",16,gold);
            }
            Text(w-326,24,294,22,"CURRENT OBJECTIVE",14,gold);
            Text(w-326,45,294,32,Objective(),18,ivory);

            float y=h-70;
            Slot(18,y,0,true);Slot(74,y,HasSilver?3:1,hasLetter||HasSilver);Slot(130,y,2,KeySlot);
            Box(50,y+30,21,21,ink);
            Text(49,y+30,22,21,potions.ToString(),16,ivory,TextAnchor.MiddleCenter);
            Frame(186,y+6,82,38,bronze);Text(196,y,130,50,"Q  Heal",16,ivory);
            if(hasLetter&&!HasSilver)Text(77,y,14,18,"L",13,gold);
            if(KeySlot)Text(133,y,14,18,"K",13,gold);
            if(traps && traps.Waiting)
            {
                float left=w*.5f-198;
                if(traps.TollNotice!=null){
                    Frame(left,h-208,396,38,ruby);
                    Text(left,h-206,396,34,traps.TollNotice,18,ivory,TextAnchor.MiddleCenter);
                }
                Frame(left,h-166,396,78,gold);
                Text(left,h-163,396,26,traps.Heading,17,gold,TextAnchor.MiddleCenter);
                Text(left,h-138,396,28,traps.Button,16,ivory,TextAnchor.MiddleCenter);
                Box(left+15,h-106,366,8,bronze);
                Box(left+15,h-106,366*traps.Remaining,8,ruby);
                GUI.matrix=old;
                return;
            }

            bool notice=expires>Time.unscaledTime;
            if(notice || prompt!=null)
            {
                string s=notice?message:("E    ")+prompt;
                float width=notice?615:300;
                float left=Mathf.Max(328,(w-width)/2);
                Frame(left,h-68,width,45,bronze);
                Text(left+6,h-67,width-12,43,s,notice?16:17,notice?ivory:gold,TextAnchor.MiddleCenter);
            }
            GUI.matrix=old;
        }
    }
}
