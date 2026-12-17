using System.Collections;
using BloodDeep.Afonso;
using UnityEngine;

namespace Blooddeep.Combat
{
    // The eastern road is linear. Each guard blocks the full width of its passage.
    [DefaultExecutionOrder(100)]
    public sealed class CastleEncounters : MonoBehaviour
    {
        [SerializeField] private BrenusMovement movement;
        [SerializeField] private Camera trackingCamera;
        [SerializeField] private SpriteRenderer road;
        [SerializeField] private CombatManager combat;
        [SerializeField] private CastleMonster[] guards;

        private const float EncounterDistance = 3.6f;
        private ExplorationHUD inventory;
        private int nextGuard;
        private bool inBattle;
        private void Awake()
        {
            inventory = movement.GetComponent<ExplorationHUD>();
            combat.Stage.Player = movement.GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (inBattle || nextGuard == guards.Length || !movement.isActiveAndEnabled)
                return;

            var guard = guards[nextGuard];
            float boundary = guard.transform.position.x - EncounterDistance;
            if (movement.transform.position.x >= boundary)
                StartCoroutine(Fight(guard, boundary));
        }

        private IEnumerator Fight(CastleMonster guard, float boundary)
        {
            inBattle = true;
            var player = movement.transform;
            var entrance = player.position;
            // Even a teleport beyond several gates must return to the first uncleared one.
            if (entrance.x > boundary + 0.25f)
                entrance.y = -0.5f;
            entrance.x = boundary;
            player.position = entrance;
            movement.enabled = false;
            inventory.enabled = false;
            combat.Stage.Player.flipX = false;
            combat.Stage.Enemy = guard.Art;

            var view = trackingCamera.transform.position;
            float size = trackingCamera.orthographicSize;
            Color tint = road.color;
            var stance = new Vector3(boundary, -0.5f, entrance.z);
            var focus = new Vector3(boundary + EncounterDistance / 2, -0.6f, view.z);
            float zoom = Mathf.Max(2.7f, 3.6f / trackingCamera.aspect);
            yield return FrameBattle(stance, focus, zoom, tint * new Color(0.52f, 0.54f, 0.68f));

            bool count = nextGuard == guards.Length - 1;
            var settings = count ? FirstDuel(guard.Settings) : guard.Settings;
            settings.MaxHealth = inventory.maxHealth;
            settings.PotionCount = inventory.potions;
            settings.HealAmount = inventory.healing;
            bool immune = inventory.SilverRequired(settings.EnemyName);
            combat.BeginBattle(settings, inventory.health);
            if (immune) combat.Battle.Settings.AttackDamage = 0;
            combat.enabled = true;

            // Only the first duel with Cazimir advances the story on defeat.
            while (combat.IsAttacking || !(count ? combat.Battle.Finished :
                combat.Battle.Phase == CombatPhase.Victory))
            {
                if (immune) combat.Battle.Settings.AttackDamage = 0;
                guard.ShowAttack(combat.Battle);
                yield return null;
            }

            bool won = combat.Battle.Phase == CombatPhase.Victory;
            if (count && won) yield return new WaitForSeconds(1.15f);
            combat.enabled = false;
            inventory.health = combat.Battle.Health;
            inventory.potions = combat.Battle.Potions;
            if (count)
            {
                // Leave enough health for the descent even after a knockout.
                inventory.health = Mathf.Max(inventory.health, Mathf.CeilToInt(inventory.maxHealth * 3f / 5f));
                if (won) inventory.potions++;
                if (won) yield return guard.Escape();
                else yield return HunterRescue.Play(movement, guard, trackingCamera);
            }
            else yield return guard.Fall();
            nextGuard++;
            yield return FrameBattle(entrance, view, size, tint);
            movement.enabled = true;
            inventory.enabled = true;
            inventory.Notify(!count ? $"{settings.EnemyName} defeated. The road is clear." :
                won ? "Cazimir flees wounded. +1 potion. Follow him into the tombs." :
                "A hunter saved you. Follow Cazimir into the tombs.");
            inBattle = false;
        }

        private static CombatSettings FirstDuel(CombatSettings source)
        {
            var duel = source.Snapshot();
            duel.Pursuit = true;
            duel.EnemyHealth = 140;
            duel.ReadySeconds = .42f;
            duel.FeedbackSeconds = .41f;
            for (int i = 0; i < duel.Attacks.Length; i++)
            {
                var attack = duel.Attacks[i];
                attack.Damage = 36 + 4 * i;
                attack.TravelSeconds = .74f - .06f * i;
                attack.ZoneWidth = .108f;
                attack.PerfectWidth = .035f;
            }
            return duel;
        }

        private IEnumerator FrameBattle(Vector3 playerTarget, Vector3 cameraTarget, float size, Color tint)
        {
            var player = movement.transform;
            var camera = trackingCamera.transform;
            Vector3 start = player.position;
            Vector3 view = camera.position;
            float initialSize = trackingCamera.orthographicSize;
            Color initialTint = road.color;
            const float duration = 0.45f;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0, 1, elapsed / duration);
                player.position = Vector3.Lerp(start, playerTarget, t);
                camera.position = Vector3.Lerp(view, cameraTarget, t);
                trackingCamera.orthographicSize = Mathf.Lerp(initialSize, size, t);
                road.color = Color.Lerp(initialTint, tint, t);
                yield return null;
            }
        }
    }
}
