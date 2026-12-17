using UnityEngine;
using UnityEngine.InputSystem;
using Blooddeep.Combat;
namespace BloodDeep.Afonso {
[DefaultExecutionOrder(66)]
public sealed class DepthSupplies : MonoBehaviour {
    CombatManager combat;
    ShatteredGrace sword;
    RouteDetails audioFx;
    public int garlic,ash;
    public void Setup(CombatManager c,ShatteredGrace g,RouteDetails fx,DepthJourney journey){
        combat=c;sword=g;audioFx=fx;garlic=journey.Garlic;ash=journey.Ash;
    }
    int entryGarlic,entryAsh,hits,prevHp,prevEnemy,baseDamage;
    int[] damage;
    CombatSession battle;
    bool shield,open,used;
    bool Turn=>combat.enabled&&!combat.IsAttacking&&battle!=null&&battle.Phase==CombatPhase.PlayerTurn;
    void Update(){
        if(!combat)return;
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
    void OnGUI(){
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
