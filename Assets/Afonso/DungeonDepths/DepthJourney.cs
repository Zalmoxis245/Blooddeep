using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Blooddeep.Combat;

namespace BloodDeep.Afonso
{
    public sealed class DepthJourney : MonoBehaviour
    {
        public const string Scene = "DungeonDepths";
        public const string Path = "Assets/Afonso/DungeonDepths/DungeonDepths.unity";
        public const string CourtPath="Assets/Afonso/CrimsonCourt/CrimsonCourt.unity";
        public static bool Court=>SceneManager.GetActiveScene().name=="CrimsonCourt";
        public static bool Inside => Court || SceneManager.GetActiveScene().name==Scene;
        class Carry {
            public int garlic,ash,hp,max,pots,heal,damage;
            public bool sword,amulet; public bool letter,key,used;
            public float master,wind,ambience,fire,steps,bell,effects,seconds;
        }
        static Carry pending;
        // Keep the unmodified arrival data. Direct scene starts use the scene defaults.
        Carry arrival;
        public bool BossPractice { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => pending=null;
        float opacity;
        bool loading;
        ExplorationHUD hud;
        BrenusMovement move;
        void Awake(){
            hud=GetComponent<ExplorationHUD>();
            move=GetComponent<BrenusMovement>();
            if(!Inside || pending==null)return;
            arrival=pending;
            var a=arrival; Garlic=a.garlic;Ash=a.ash;CarrySword=a.sword; HasBloodAmulet=a.amulet; pending=null;
            hud.health=a.hp;hud.maxHealth=a.max;hud.potions=a.pots;hud.healing=a.heal;
            hud.hasLetter=a.letter;hud.hasKey=a.key;hud.unlocked=a.used;
            hud.masterVolume=a.master;hud.wind=a.wind;hud.ambience=a.ambience;
            hud.torches=a.fire;hud.footsteps=a.steps;hud.bell=a.bell;hud.soundEffects=a.effects;
            hud.dodgeSeconds=a.seconds;hud.spikeDamage=a.damage;
            opacity=1;
        }
        public int Garlic,Ash; public bool CarrySword {get;private set;}
        public bool HasBloodAmulet {get;private set;}
        public void EquipBloodAmulet()=>HasBloodAmulet=true;
        void Start(){
            if(Inside){
                hud.Notify(Court?"Crimson Court   /   Break the two seals":"Dungeon Depths    /    Enter the great hall");
                StartCoroutine(Fade(0));
            }
        }
        void LateUpdate(){
            if(hud.enabled && hud.health<=0)RestartLevel();
        }
        internal void RestartLevel(){
            if(loading || BossPractice)return;
            loading=true;
            move.enabled=false;
            hud.enabled=false;
            StartCoroutine(ReturnToEntrance());
        }
        IEnumerator ReturnToEntrance(){
            yield return new WaitForSecondsRealtime(.85f);
            yield return Fade(1);
            pending=arrival;
            yield return SceneManager.LoadSceneAsync(gameObject.scene.path,LoadSceneMode.Single);
        }
        public void Descend(){
            if(loading || Inside || !hud.enabled || !move.enabled)return;
            foreach(var guard in FindObjectsByType<CastleMonster>(FindObjectsSortMode.None))
                if(guard.gameObject.activeInHierarchy){hud.Notify("Defeat the Count before descending.");return;}
            if(!Application.CanStreamedLevelBeLoaded(Path)){
                hud.Notify("Add DungeonDepths to the build scene list.");return;
            }
            TravelTo(Path,false);
        }
        public void TravelTo(string path,bool sword){
            if(loading)return;
            if(!Application.CanStreamedLevelBeLoaded(path)){hud.Notify("Scene missing from build list");return;}
            loading=true;
            var items=GetComponent<DepthSupplies>(); pending=new Carry{garlic=items?items.garlic:0,ash=items?items.ash:0,sword=sword,amulet=HasBloodAmulet,hp=hud.health,max=hud.maxHealth,pots=hud.potions,heal=hud.healing,
                letter=hud.hasLetter,key=hud.hasKey,used=hud.unlocked,master=hud.masterVolume,
                wind=hud.wind,ambience=hud.ambience,fire=hud.torches,steps=hud.footsteps,
                bell=hud.bell,effects=hud.soundEffects,seconds=hud.dodgeSeconds,damage=hud.spikeDamage};
            StartCoroutine(Travel(path));
        }
        IEnumerator Travel(string path){
            move.enabled=false; hud.enabled=false;
            GetComponent<RouteDetails>().Cue("Bell");
            yield return Fade(1);
            yield return SceneManager.LoadSceneAsync(path,LoadSceneMode.Single);
        }
        IEnumerator Fade(float goal){
            while(opacity!=goal){
                opacity=Mathf.MoveTowards(opacity,goal,Time.unscaledDeltaTime*1.65f);
                yield return null;
            }
        }
        void OnGUI(){
            if(opacity<=0 || Event.current.type!=EventType.Repaint)return;
            int depth=GUI.depth;var color=GUI.color;
            GUI.depth=-100; GUI.color=new Color(0,0,0,opacity);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=color;GUI.depth=depth;
        }
    }
}










