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
        private CombatPhase lastPhase;
        private bool lastSelection;
        private bool lastAttacking;

        public void Render(CombatSession battle, bool potionSelected, string notice, bool allowRematch,
            bool attacking = false)
        {
            action.SetValueWithoutNotify((float)battle.Charge);
            parry.SetValueWithoutNotify((float)battle.Marker);

            if (battle == lastBattle && battle.Phase == lastPhase && potionSelected == lastSelection &&
                attacking == lastAttacking)
                return;

            lastBattle = battle;
            lastPhase = battle.Phase;
            lastSelection = potionSelected;
            lastAttacking = attacking;
            var s = battle.Settings;
            playerHealth.maxValue = s.MaxHealth;
            enemyHealth.maxValue = s.EnemyHealth;
            playerHealth.SetValueWithoutNotify(battle.Health);
            enemyHealth.SetValueWithoutNotify(battle.EnemyHealth);
            playerHp.text = $"{battle.Health} / {s.MaxHealth}";
            enemyHp.text = $"{battle.EnemyHealth} / {s.EnemyHealth}";
            enemyName.text = s.EnemyName;

            var a = battle.CurrentAttack;
            bool timing = lastPhase == CombatPhase.Defending || lastPhase == CombatPhase.Feedback;
            bool preview = lastPhase == CombatPhase.Ready && !attacking;
            parry.gameObject.SetActive(timing || preview);
            parry.handleRect.gameObject.SetActive(timing);
            choices.SetActive(lastPhase == CombatPhase.PlayerTurn && !attacking);
            if (timing || preview)
            {
                SetZone(successZone, a.ZoneCenter, a.ZoneWidth);
                SetZone(perfectZone, a.ZoneCenter, a.PerfectWidth);
            }

            bool jump = a.Required == Defence.Jump;
            string key = jump ? "[Q]  JUMP" : "[E]  PARRY";
            message.color = Color.white;
            if (attacking)
            {
                message.text = "Attack";
                hint.text = notice ?? "";
                return;
            }
            switch (lastPhase)
            {
                case CombatPhase.Ready:
                case CombatPhase.Defending:
                    // Keep the cue in one place from the warning through the entire sweep.
                    message.color = jump ? jumpColor : parryColor;
                    message.text = key;
                    hint.text = lastPhase == CombatPhase.Ready && notice != null
                        ? $"{notice}    |    {a.Name}" : a.Name;
                    break;
                case CombatPhase.Feedback:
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
                    message.text = lastPhase == CombatPhase.Victory ? "Victory" : "Defeat";
                    hint.text = allowRematch ? "R to retry" : "";
                    break;
            }
        }

        private void ShowResult(CombatSession battle)
        {
            var a = battle.CurrentAttack;
            if (battle.Result == DefenceResult.Miss)
            {
                message.text = $"-{a.Damage} HP";
                if (!battle.Attempt.HasValue)
                    hint.text = "Missed";
                else if (battle.Attempt != a.Required)
                    hint.text = a.Required == Defence.Jump ? "Jump with Q" : "Parry with E";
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
