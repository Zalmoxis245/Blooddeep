using System.Collections;
using UnityEngine;
using Blooddeep.Combat;

namespace BloodDeep.Afonso
{
    [DefaultExecutionOrder(100)]
    public sealed class DepthRooms : MonoBehaviour
    {
        ExplorationHUD hud;
        BrenusMovement move;
        RouteDetails sound;
        CombatManager combat;
        Camera cam;
        SpriteRenderer gate,seal,relic,treasure,star;
        CastleMonster[] guards;
        readonly int[] sequence={1,0,2};
        int progress;
        ShatteredGrace grace;
        SpikeHall spikes;
        CrimsonCourt court;
        CastleMonster sentinel,archmage;
        DepthJourney journey;
        BloodAmulet amulet;
        static readonly Vector2 KeySpot = new(72,-13);
        static readonly Vector2 AmuletSpot = new(72,-17);
        const float PickupRadius = 1.85f;
        bool NearAmulet(Vector2 p) => brideDown && !HasBloodAmulet && Vector2.Distance(p,AmuletSpot)<PickupRadius;
        SpriteRenderer shortcut,treasury;
        bool eliteDown,opened,ashTaken;
        DepthSupplies items;
        SpriteRenderer cache,ashDrop;
        static readonly Vector2 CacheSpot=new(76,-15);
        bool NearAsh(Vector2 p)=>ashDrop&&!ashTaken&&Vector2.Distance(p,ashDrop.transform.position)<PickupRadius;
        bool NearCache(Vector2 p)=>brideDown&&!opened&&Vector2.Distance(p,CacheSpot)<PickupRadius;
        bool TrialDone => spikes && spikes.Cleared && spikes.enabled;
        bool CanLoot => TrialDone && eliteDown;
        bool brideDown,key,looted,hint,won,fighting;
        public bool HasSeal => key;
        public bool HasBloodAmulet => journey && journey.HasBloodAmulet;
        public Texture2D AmuletIcon => amulet.Icon;
        bool Solved => progress==3;
        bool MageAlive => archmage && archmage.gameObject.activeSelf;
        public bool Allows(Vector2 p) => court?court.Allows(p) && (!MageAlive || p.x<80):(TrialDone || p.y<6 || p.x<39) && (CanLoot || p.y<9 || p.x<60) && (Solved || p.y>-9 || p.x<60) && (key||won||Mathf.Abs(p.y)>5||p.x<60);
        void Awake(){
            hud=GetComponent<ExplorationHUD>();move=GetComponent<BrenusMovement>();
            sound=GetComponent<RouteDetails>();
            grace=gameObject.AddComponent<ShatteredGrace>();
        }
        void Start(){
            journey=GetComponent<DepthJourney>();
            amulet=gameObject.AddComponent<BloodAmulet>();
            combat=FindFirstObjectByType<CombatManager>();
            combat.Stage.Player=GetComponent<SpriteRenderer>();
            cam=Camera.main;items=gameObject.AddComponent<DepthSupplies>();items.Setup(combat,grace,sound,journey);
            if(DepthJourney.Court){
                if(GetComponent<DepthJourney>().CarrySword)grace.Collect();
                guards=FindObjectsByType<CastleMonster>(FindObjectsSortMode.None);
                court=gameObject.AddComponent<CrimsonCourt>();
                court.Setup(hud,sound,combat,grace,guards);

                sentinel=System.Array.Find(guards,g=>g.Settings.EnemyName=="Court Sentinel");
                archmage=BloodArchmage.Spawn(sentinel,combat.Stage.Player);
                System.Array.Resize(ref guards,guards.Length+1);
                guards[guards.Length-1]=archmage;
                if(CrimsonCourt.Preview)SwitchMonsters(false);
                return;
            }
            cache=sound.Mark("Garlic chest",7,CacheSpot);spikes=GetComponent<SpikeHall>();
            shortcut=sound.Mark("Bell seal",7,new Vector2(52,6.5f));
            treasury=sound.Mark("Knight seal",7,new Vector2(60.7f,13.5f));
            shortcut.color=treasury.color=new Color(1,.28f,.25f);
            shortcut.transform.localScale=new Vector3(1.5f,1,1);
            treasury.transform.localScale=new Vector3(.7f,2.5f,1);
            guards=DepthGuards.Populate(FindObjectsByType<CastleMonster>(FindObjectsSortMode.None));
            gate=sound.Mark("Matron gate",7,new Vector2(60.7f,-.5f));
            seal=sound.Mark("Rune lock",7,new Vector2(60.7f,-14.5f));
            gate.color=new Color(1,.32f,.28f);seal.color=new Color(.25f,1,.9f);
            gate.transform.localScale=seal.transform.localScale=new Vector3(.65f,2.2f,1);
            relic=sound.Mark("Matron key",9,KeySpot);
            treasure=sound.Mark("Reliquary",7,new Vector2(72,14));
            star=sound.Mark("Prisoner's inscription",6,new Vector2(32,-14));
        }
        public string Objective(){
            if(MageAlive && (!sentinel.gameObject.activeSelf || transform.position.x>60))
                return sentinel.gameObject.activeSelf?"Defeat the Court Sentinel":"Archmage in the central hall";
            if(court)return court.Goal();
            if(won)return "East to the Crimson Court";
            var p=transform.position;
            if(!TrialDone && p.y>3 && p.x>45)return "West hall, then north";
            if(p.y>=8 && !TrialDone)return "Silence the cursed bell";
            if(p.y>=8 && !eliteDown)return "Defeat Blood Knight Commander";
            if(p.y>=8 && !looted)return "Open the eastern chest";
            if(key)return "Defeat the Crimson Matron";
            if(Solved)return brideDown ? "Take the key to the east" : "Defeat the Veiled Bride";
            if(transform.position.y< -8)return hint?"Runes  II   /   I   /   III":"Read the prisoner's note";
            return "Head south to the cells";
        }
        public string Prompt(){
            if(court)return court.Prompt();
            if(won&&Vector2.Distance(transform.position,new Vector2(77,0))<2.4f)return "Enter Crimson Court";
            Vector2 p=transform.position;
            if(!TrialDone && p.y>3 && p.x>49 && p.x<55)return "Check sealed stairs";
            if(Vector2.Distance(p,new Vector2(32,-14))<2.4f)return "Read prisoner's note";
            if(!Solved && Mathf.Abs(p.y+14)<1.9f){
                for(int i=0;i<3;i++)if(Mathf.Abs(p.x-48-i*4)<1.7f)
                    return "Press rune "+new[]{"I","II","III"}[i]+"   ("+progress+"/3)";
            }
            if(NearAsh(p))return "Take Ward Ash";if(NearCache(p))return "Open supply chest";if(NearAmulet(p))return "Equip Blood Amulet";
            if(brideDown&&!key&&!won&&Vector2.Distance(p,KeySpot)<PickupRadius)return "Take the Matron key";
            if(CanLoot&&!looted&&Vector2.Distance(p,new Vector2(72,14))<2.5f)return "Open the reliquary";
            if(p.x>57&&p.x<61 && Mathf.Abs(p.y)<2&&!key&&!won)return "Check Matron gate";
            if(p.x>57&&p.x<61 && Mathf.Abs(p.y+14)<2&&!Solved)return "Check rune lock";
            return null;
        }
        public void Use(){
            if(Prompt()==null)return;
            if(court){court.Use();return;}
            if(won && transform.position.x>74){GetComponent<DepthJourney>().TravelTo(DepthJourney.CourtPath,grace.Owned);return;}
            Vector2 p=transform.position;
            if(NearAsh(p)){ashTaken=true;ashDrop.enabled=false;items.ash++;sound.Cue("Brass");hud.Notify("Ward Ash +1   /   C in combat to halve the next hit");return;}
            if(NearCache(p)){opened=true;cache.sprite=sound.Icon(8);items.garlic++;sound.Cue("Latch");hud.Notify("Garlic +1   /   C in combat for two stronger hits");return;}
            if(p.y>3 && !TrialDone){hud.Notify("Silence the cursed bell north of the western hall.");return;}
            if(p.x<40){
                hint=true; sound.Cue("Page");hud.Notify("The prisoner's note    /    II, then I, then III.");return;
            }
            if(p.x<58){
                int n=Mathf.RoundToInt((p.x-48)/4);
                if(n!=sequence[progress]){progress=0;sound.Cue("Impact");hud.Notify("Runes reset. Read the note in the cells.");return;}
                progress++;sound.Cue("Brass");
                if(Solved){seal.enabled=false;hud.Notify("The eastern rune lock opens.");}
                else hud.Notify("Rune lit    "+progress+" / 3");
                return;
            }
            if(p.x<62){KeyHint();return;}
            if(NearAmulet(p)){
                journey.EquipBloodAmulet();amulet.Collect();sound.Cue("Brass");
                hud.Notify("Blood Amulet equipped    /    30% less blood damage");
                return;
            }
            if(p.y>0){
                if(!CanLoot || looted)return;
                looted=true;treasure.sprite=sound.Icon(8);hud.potions++;
                grace.Collect();sound.Cue("Brass");
                hud.Notify("+1 potion and Shattered Grace   /   F to equip in battle");
            }
            else{
                key=true;gate.enabled=relic.enabled=false;
                sound.Cue("Brass");
                hud.Notify("Matron key acquired. The central east gate opens.");
            }
        }
        public void KeyHint(){
            hud.Notify(won?"The Matron has fallen.":key?"The Matron gate is open. Return to the middle passage.":
                Solved?"Take the Matron key in the southeast chamber.":"Read the note in the southern cells to open the rune lock.");
        }
        readonly System.Collections.Generic.List<CastleMonster> hiddenEnemies=new();
        void SwitchMonsters(bool enable){
            if(enable){
                foreach(var enemy in hiddenEnemies)if(enemy)enemy.gameObject.SetActive(true);
                hiddenEnemies.Clear();
            }else{
                foreach(var enemy in guards)if(enemy && enemy.gameObject.activeSelf){
                    hiddenEnemies.Add(enemy);enemy.gameObject.SetActive(false);
                }
            }
        }
        void LateUpdate(){
            if(!court){shortcut.enabled=!TrialDone;treasury.enabled=!CanLoot;}
            if(fighting||!move.enabled||!hud.enabled)return;
            Vector2 p=transform.position;
            foreach(var g in guards){
                if(!g || !g.gameObject.activeSelf)continue;
                if(g==archmage && sentinel.gameObject.activeSelf)continue;
                var pos=g.transform.position;
                if(!court && pos.x>65 && (pos.y < -8 ? !Solved : !key))continue;
                if(!court && pos.y>8 && !TrialDone)continue;
                if(Mathf.Abs(p.x-(pos.x-2))<7.9f && Mathf.Abs(p.y-(pos.y+.4f))<5.05f){
                    StartCoroutine(Battle(g));break;
                }
            }
        }
        IEnumerator Battle(CastleMonster g){
            fighting=true;move.enabled=false;hud.enabled=false;
            var origin=transform.position;var view=cam.transform.position;float zoom=cam.orthographicSize;
            var target=g.transform.position;
            target.x-=3.6f;target.y=Mathf.Round(target.y)-.5f;
            var focus=target+new Vector3(1.8f,0,-10);
            combat.Stage.Player.flipX=false;combat.Stage.Enemy=g.Art;
            bool throne=court && target.x>120;
            if(throne)focus.y=1.55f;
            yield return Pan(target,focus,Mathf.Max(throne?5.6f:2.7f,3.6f/cam.aspect));
            var s=g.Settings;s.MaxHealth=hud.maxHealth;s.PotionCount=hud.potions;s.HealAmount=hud.healing;
            s.HasBloodAmulet=HasBloodAmulet;
            grace.Begin();combat.BeginBattle(s,hud.health);combat.enabled=true;
            while(combat.Battle.Phase!=CombatPhase.Victory || combat.IsAttacking){
                g.ShowAttack(combat.Battle);yield return null;
            }
            combat.enabled=false;hud.health=combat.Battle.Health;hud.potions=combat.Battle.Potions;
            bool priest=!court && s.EnemyName=="Hollow Priest";
            var lootAt=g.transform.position;
            yield return g.Fall();
            if(priest){
                ashDrop=sound.Mark("Ward Ash",9,lootAt);
                ashDrop.color=new Color(.56f,.86f,1);
            }
            if(court) court.Victory(target);
            else if(target.y < -8 && target.x > 65){
                brideDown=true;
                amulet.Drop(AmuletSpot,g.Art);
            }
            else if(target.y>8)eliteDown=true;
            else if(target.x>65 && Mathf.Abs(target.y)<5){
                won=true;key=false;
                sound.Mark("Court passage",9,new Vector2(77,0));
            }
            yield return Pan(origin,view,zoom);
            hud.enabled=true;move.enabled=true;fighting=false;
            hud.Notify(priest?"Hollow Priest dropped Ward Ash. Press E at the blue glow.":won?"The Matron has fallen. Use the east passage.":
                !court && target.y < -8 && target.x > 65 ? "The Bride dropped a Blood Amulet south of the key." :
                s.EnemyName+" defeated.");
        }
        IEnumerator Pan(Vector3 goal,Vector3 cameraGoal,float size){
            var start=transform.position;var from=cam.transform.position;float z=cam.orthographicSize;
            for(float t=0;t<1;){
                t=Mathf.Min(1,t+Time.deltaTime*2.4f);float k=Mathf.SmoothStep(0,1,t);
                transform.position=Vector3.Lerp(start,goal,k);
                cam.transform.position=Vector3.Lerp(from,cameraGoal,k);
                cam.orthographicSize=Mathf.Lerp(z,size,k);yield return null;
            }
        }
    }
}
