using UnityEngine;
using UnityEngine.UI;

namespace Blooddeep.Combat
{
    [RequireComponent(typeof(Canvas))]
    public sealed class CombatHud : MonoBehaviour
    {
        [Header("Health and action")]
        [SerializeField] private Slider playerHealth = null;
        [SerializeField] private Slider enemyHealth = null;
        [SerializeField] private Slider action = null;
        [SerializeField] private Text playerHp = null;
        [SerializeField] private Text enemyHp = null;
        [SerializeField] private Text enemyName = null;

        [Header("Timing")]
        [SerializeField] private Slider parry = null;
        [SerializeField] private RectTransform successZone = null;
        [SerializeField] private RectTransform perfectZone = null;
        [SerializeField] private Color jumpColor = new Color32(95, 237, 255, 255);
        [SerializeField] private Color parryColor = new Color32(255, 180, 85, 255);

        [Header("Commands")]
        [SerializeField] private Text message = null;
        [SerializeField] private Text hint = null;
        [SerializeField] private GameObject choices = null;
        [SerializeField] private Text attack = null;
        [SerializeField] private Text potion = null;

        private CombatSession lastBattle;
        private AttackPattern lastAttack;
        private CombatPhase lastPhase;
        private bool lastSelection;
        private bool lastAttacking;

        private ArrowCue arrows;
        private GrabMeter grip;
        private LaneHud lanes;
        private int lastTaps;
        private int lastNote;
        private bool lastFeint;
        private BloodRitual ritual;
        public bool InSeal(Vector2 point, int index) => ritual && ritual.Contains(point, index);
        private RectTransform timingPanel;
        private int timingIndex;
        private Vector2 timingPosition, timingSize;

        private void SetWheelLayout(bool vertical)
        {
            var bar = (RectTransform)parry.transform;
            if (vertical == (timingPanel != null)) return;
            if (vertical)
            {
                timingPanel = (RectTransform)bar.parent;
                timingIndex = bar.GetSiblingIndex();
                timingPosition = bar.anchoredPosition;
                timingSize = bar.sizeDelta;
                bar.SetParent(transform, false);
                bar.anchorMin = bar.anchorMax = new Vector2(0, .5f);
                bar.anchoredPosition = new Vector2(70, 0);
                bar.sizeDelta = new Vector2(380, 30);
                // Rotate the entire track so the handle and both zones keep the same scale.
                bar.localRotation = Quaternion.Euler(0, 0, 90);
            }
            else
            {
                bar.SetParent(timingPanel, false);
                bar.SetSiblingIndex(timingIndex);
                bar.anchorMin = bar.anchorMax = new Vector2(.5f, 0);
                bar.anchoredPosition = timingPosition;
                bar.sizeDelta = timingSize;
                bar.localRotation = Quaternion.identity;
                timingPanel = null;
            }
        }

        public void Render(CombatSession battle, bool potionSelected, string notice, bool allowRematch,
            bool attacking = false)
        {
            action.SetValueWithoutNotify((float)battle.Charge);
            bool finale = battle.Form == 3;
            if (finale && !ritual) ritual = BloodRitual.Create(transform, message.font);
            if (ritual) ritual.Display(battle, finale && battle.Phase == CombatPhase.Defending);
            bool wheel = battle.CurrentAttack.WheelParry;
            SetWheelLayout(wheel);
            parry.SetValueWithoutNotify((float)(wheel ? battle.WheelPosition : battle.Marker));
            if (wheel && !attacking && (battle.Phase == CombatPhase.Ready || battle.Phase == CombatPhase.Defending))
            {
                bool safe = battle.CurrentAttack.Judge(Defence.Parry, battle.WheelPosition) != DefenceResult.Miss;
                message.color = safe ? new Color32(120, 250, 180, 255) : parryColor;
                message.text = $"{(safe ? "HOLD" : "WHEEL PARRY")}    {battle.SecondsToImpact:0.0}s";
            }

            bool directional = !attacking && battle.CurrentAttack.Directional &&
                (battle.Phase == CombatPhase.Ready || battle.Phase == CombatPhase.Defending ||
                 battle.Phase == CombatPhase.Feedback);
            if (directional && !arrows)
            {
                arrows = new GameObject("Directional ward", typeof(RectTransform), typeof(CanvasRenderer))
                    .AddComponent<ArrowCue>();
                arrows.raycastTarget = false;
                var rect = arrows.rectTransform;
                rect.SetParent(parry.transform.parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(0, 58);
                rect.sizeDelta = new Vector2(620, 52);
            }
            if (arrows) arrows.gameObject.SetActive(directional);
            if (directional) arrows.Display(battle);

            bool grabbed = !attacking && battle.CurrentAttack.Grab &&
                (battle.Phase == CombatPhase.Ready || battle.Phase == CombatPhase.Defending ||
                 battle.Phase == CombatPhase.Feedback);
            if (grabbed && !grip)
            {
                grip = new GameObject("Grip meter", typeof(RectTransform), typeof(CanvasRenderer))
                    .AddComponent<GrabMeter>();
                grip.raycastTarget = false;
                var rect = grip.rectTransform;
                rect.SetParent(parry.transform.parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(0, 58);
                rect.sizeDelta = new Vector2(580, 44);
            }
            if (grip) grip.gameObject.SetActive(grabbed);
            if (grabbed) grip.Display(battle);
            bool stepping = battle.CurrentAttack.UsesLanes && !attacking &&
                (battle.Phase == CombatPhase.Ready || battle.Phase == CombatPhase.Defending ||
                 battle.Phase == CombatPhase.Feedback);
            if (stepping) lanes ??= new LaneHud(parry.transform.parent, message.font);
            lanes?.Render(battle, stepping);

            if (lastAttack == battle.CurrentAttack && lastTaps == battle.Taps && battle == lastBattle && battle.Phase == lastPhase && potionSelected == lastSelection &&
                attacking == lastAttacking && lastNote == battle.Note && lastFeint == battle.Feinted)
                return;

            lastTaps = battle.Taps;
            lastNote = battle.Note;
            lastFeint = battle.Feinted;
            lastBattle = battle;
            lastAttack = battle.CurrentAttack;
            lastPhase = battle.Phase;
            lastSelection = potionSelected;
            lastAttacking = attacking;
            var s = battle.Settings;
            playerHealth.maxValue = s.MaxHealth;
            enemyHealth.maxValue = battle.FormMax;
            playerHealth.SetValueWithoutNotify(battle.Health);
            enemyHealth.SetValueWithoutNotify(battle.EnemyHealth);
            playerHp.text = $"{battle.Health} / {s.MaxHealth}";
            enemyHp.text = $"{battle.EnemyHealth} / {battle.FormMax}";
            enemyName.text = s.HasThronePhase
                ? (battle.Enraged ? "Crimson Matron  II" : "Crimson Matron  I") : s.EnemyName;
            if (battle.Form > 0) enemyName.text = battle.Form switch
            {
                1 => "Lord of Ash  I", 2 => "Bloodrage  II", _ => "Crimson Beast  III"
            };

            var a = battle.CurrentAttack;
            bool timing = lastPhase == CombatPhase.Defending || lastPhase == CombatPhase.Feedback;
            bool preview = lastPhase == CombatPhase.Ready && !attacking;
            parry.gameObject.SetActive(!finale && !stepping && !grabbed && !directional && (timing || preview));
            parry.handleRect.gameObject.SetActive(timing || (preview && wheel));
            choices.SetActive(lastPhase == CombatPhase.PlayerTurn && !attacking);
            if (timing || preview)
            {
                SetZone(successZone, a.ZoneCenter, a.ZoneWidth);
                SetZone(perfectZone, a.ZoneCenter, a.PerfectWidth);
            }

            bool jump = a.Required == Defence.Jump;
            string key = jump ? "[Q]  JUMP" : "[E]  PARRY";
            if (wheel && (preview || lastPhase == CombatPhase.Defending))
            {
                hint.text = $"{a.Name}    /    Scroll up or down into green";
                if (a.WheelHits > 1)
                    hint.text = $"{a.Name}    {battle.Note+1} / {a.WheelHits}    •    {battle.Parries} parried";
                if (battle.Feinted) hint.text = "FEINT!    /    Reverse the wheel";
                return;
            }
            message.color = Color.white;
            if (finale && !battle.Finished)
            {
                bool ending = lastPhase == CombatPhase.Finisher;
                message.text = ending ? "FINAL STRIKE" : preview ? "HEART OF THE ABYSS" :
                    $"Blood seals    {battle.SealsBroken} / {CombatSession.Beats}";
                hint.text = ending ? "The Count is exposed" :
                    $"Left click as rings meet    /    Miss costs {CombatSession.MissCost} HP";
                return;
            }
            if (attacking)
            {
                message.text = "Attack";
                hint.text = notice ?? "";
                return;
            }
            switch (lastPhase)
            {
                case CombatPhase.Rising:
                    message.color = new Color32(255, 99, 92, 255);
                    if (battle.Form > 0)
                    {
                        message.text = battle.Form == 1 ? "BLOODRAGE" : "THE CRIMSON BEAST";
                        hint.text = battle.Form == 1 ? "Phase II    /    The Count transforms" :
                            "Phase III    /    Click the numbered seals in time";
                        break;
                    }
                    message.text = "THE MATRON RISES";
                    hint.text = "Phase II    /    Enraged";
                    break;
                case CombatPhase.Ready:
                case CombatPhase.Defending:
                    if (stepping)
                    {
                        message.color = new Color32(255, 207, 115, 255);
                        message.text = $"{a.Name}    {battle.Note+1} / {a.Pulses}";
                        hint.text = preview ? "Get ready   /   A left     S centre     D right" :
                            "Move to gold before the bar empties";
                        break;
                    }
                    if (grabbed)
                    {
                        message.color = new Color32(255, 189, 93, 255);
                        if (battle.Form == 2)
                        {
                            message.text = preview ? "BLOOD SPEAR PIN" : $"TAP SPACE    {battle.Taps} / {a.RequiredTaps}";
                            hint.text = "Break free before he drains your blood";
                            break;
                        }
                        message.text = preview ? (battle.Enraged ? "BLOOD TITHE" : "THE MATRON REACHES FOR YOU") : "TAP  [SPACE]  RAPIDLY";
                        hint.text = preview ? (battle.Enraged ? "Break free or she heals up to 10 HP" : "Get ready to break her grip") :
                            $"Break free    {battle.Taps} / {a.RequiredTaps}    before the red bar empties";
                        break;
                    }
                    if (directional)
                    {
                        message.color = new Color32(255, 203, 99, 255);
                        message.text = $"[{a.KeyLabel}]  {a.Required.ToString().ToUpperInvariant()}     {battle.Note + 1} / {a.ArrowCount}";
                        hint.text = $"{a.Name}    /    WASD   •   Hit each arrow at the gold mark";
                        break;
                    }
                    // Keep the cue in one place from the warning through the entire sweep.
                    message.color = jump ? jumpColor : parryColor;
                    message.text = key;
                    if (a.GraceWave)
                    {
                        message.color = new Color32(255, 208, 102, 255);
                        hint.text = $"{a.Name}    /    Heavy strike    /    {a.Damage} damage";
                        break;
                    }
                    hint.text = lastPhase == CombatPhase.Ready && notice != null
                        ? $"{notice}    |    {a.Name}" : a.Name;
                    break;
                case CombatPhase.Feedback:
                    if (stepping)
                    {
                        bool hit = battle.Result == DefenceResult.Miss;
                        message.text = hit ? $"-{a.Damage} HP" :
                            battle.Result == DefenceResult.Perfect ? "Perfect footwork!" : "Evaded";
                        hint.text = hit ? $"Safe lane was {"ASD"[battle.SafeLane]}    /    Pulse {battle.Note+1}" :
                            $"+{battle.ChargeGained * 100:0}% action";
                        break;
                    }
                    if (grabbed)
                    {
                        bool caught = battle.Result == DefenceResult.Miss;
                        message.text = caught ? $"Crushed   -{a.Damage} HP" :
                            battle.Result == DefenceResult.Perfect ? "Perfect escape!" : "Broke free!";
                        hint.text = caught ? $"Only {battle.Taps} / {a.RequiredTaps} taps" :
                            $"+{battle.ChargeGained * 100:0}% action";
                        break;
                    }
                    ShowResult(battle);
                    break;
                case CombatPhase.PlayerTurn:
                    message.text = "Your turn";
                    attack.text = (potionSelected ? "" : "> ") + $"Attack  ({s.AttackDamage})";
                    string effect = battle.Potions == 0 ? "Empty" : battle.Health == s.MaxHealth
                        ? "Full health" : $"+{Mathf.Min(s.HealAmount, s.MaxHealth - battle.Health)} HP";
                    potion.text = (potionSelected ? "> " : "") + $"Potion x{battle.Potions}  ({effect})";
                    hint.text = "WASD to select    Space to confirm";
                    break;
                default:
                    if (s.Pursuit)
                    {
                        message.text = lastPhase == CombatPhase.Victory ? "Cazimir wounded" : "Overpowered";
                        hint.text = "The Count escapes into the depths";
                        break;
                    }
                    message.text = lastPhase == CombatPhase.Victory ? "Victory" : "Defeat";
                    hint.text = allowRematch ? "R to retry" : "";
                    break;
            }
        }

        private void ShowResult(CombatSession battle)
        {
            var a = battle.CurrentAttack;
            if (a.WheelHits > 1)
            {
                message.text = $"{battle.Parries} / {a.WheelHits} parried";
                hint.text = a.Name;
                return;
            }
            if (battle.Result == DefenceResult.Miss)
            {
                message.text = $"-{a.Damage} HP";
                if (battle.Settings.HasBloodAmulet && (a.IsBlood || battle.Settings.HasThronePhase))
                    message.text += "   /   Amulet";
                if (a.WheelParry)
                    hint.text = "Keep the marker in the safe zone until impact";
                else if (!battle.Attempt.HasValue)
                    hint.text = "Missed";
                else if (battle.Attempt != a.Required)
                    hint.text = a.Directional ? $"Wrong direction   /   Use {a.KeyLabel}" : a.Required == Defence.Jump ? "Jump with Q" : "Parry with E";
                else
                    hint.text = battle.Marker < a.ZoneCenter ? "Too early" : "Too late";
                return;
            }

            bool perfect = battle.Result == DefenceResult.Perfect;
            message.text = perfect ? "Perfect!" : a.Required == Defence.Parry ? "Parried" : "Dodged";
            hint.text = $"+{battle.ChargeGained * 100:0}% action";
        }

        // The zones share the slider handle's travel area, even after resizing in the editor.
        private static void SetZone(RectTransform zone, float center, float width)
        {
            zone.anchorMin = new Vector2(center - width / 2, 0);
            zone.anchorMax = new Vector2(center + width / 2, 1);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
        }
    }
}
