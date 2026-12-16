using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blooddeep.Combat
{
    internal sealed class PlayerCombatMotion : IDisposable
    {
        private const float WindUp = 0.12f;
        private const float Impact = 0.29f;
        private const float Recovery = 0.44f;
        private const float Duration = 0.69f;
        private readonly Sprite[] steps = new Sprite[7];
        private readonly Sprite[] arc = new Sprite[9];
        private readonly SpriteRenderer slash;
        private SpriteRenderer player;
        private SpriteRenderer enemy;
        private Sprite restingPose;
        private Vector3 origin;
        private Quaternion rotation;
        private Color enemyColor;
        private float height;
        private float travel;
        private float elapsed;
        private Vector3 scale;
        private Defence? reaction;
        private DefenceResult result;
        private const float Landing = 0.42f;

        public bool Attacking => player && !reaction.HasValue;

        public PlayerCombatMotion(CombatStage stage, Transform owner)
        {
            // BrenusStride has ten columns. Frames 8–14 take one full forward step.
            for (int i = 0; i < steps.Length; i++)
            {
                int frame = 8 + i;
                var rect = new Rect(frame % 10 * 150, (1 - frame / 10) * 150, 150, 150);
                steps[i] = Sprite.Create(stage.PlayerStride, rect, new Vector2(0.5f, 0.5f),
                    stage.Player.sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }

            for (int i = 0; i < arc.Length; i++)
            {
                var rect = new Rect(i % 3 * 64, (2 - i / 3) * 47, 64, 47);
                arc[i] = Sprite.Create(stage.PlayerSlash, rect, new Vector2(0, 0.5f),
                    50, 0, SpriteMeshType.FullRect);
            }
            slash = new GameObject("Brenus slash").AddComponent<SpriteRenderer>();
            slash.transform.SetParent(owner, false);
            slash.sharedMaterial = stage.Player.sharedMaterial;
            slash.sortingLayerID = stage.Player.sortingLayerID;
            slash.enabled = false;
        }

        public void Begin(CombatStage stage, Defence? input = null, DefenceResult outcome = DefenceResult.None)
        {
            Reset();
            player = stage.Player;
            enemy = stage.Enemy;
            reaction = input;
            result = outcome;
            origin = player.transform.position;
            rotation = player.transform.rotation;
            scale = player.transform.localScale;
            restingPose = player.sprite;
            enemyColor = enemy.color;
            height = player.bounds.size.y;
            travel = Mathf.Max(0, enemy.transform.position.x - origin.x - height * 0.76f);
            slash.sortingOrder = Mathf.Max(player.sortingOrder, enemy.sortingOrder) + 1;
            slash.transform.localScale = Vector3.one * (height * 0.87f);
            slash.color = Color.white;
            elapsed = 0;
        }

        // Defence plays alongside the sweep so the timing bar keeps its original clock.
        public bool AdvanceDefence(float seconds)
        {
            if (!player || !reaction.HasValue)
                return false;

            float previous = elapsed;
            elapsed += seconds;
            if (reaction == Defence.Parry)
            {
                Parry();
                return false;
            }

            if (reaction.Value >= Defence.Left)
            {
                if (elapsed >= .36f) Reset();
                else
                {
                    float t = elapsed / .36f;
                    float step = Mathf.Sin(Mathf.PI * t);
                    Vector3 delta = reaction == Defence.Left ? Vector3.left :
                        reaction == Defence.Right ? Vector3.right :
                        reaction == Defence.Up ? Vector3.up : Vector3.down * .35f;
                    player.sprite = steps[Mathf.RoundToInt(t * (steps.Length - 1))];
                    player.transform.position = origin + delta * (height * step * .44f);
                    player.transform.localScale = new Vector3(scale.x,
                        scale.y * (1 + Mathf.Min(0, delta.y) * step), scale.z);
                }
                return false;
            }

            Jump();
            return previous < Landing && elapsed >= Landing;
        }

        private void Jump()
        {
            const float liftOff = 0.045f;
            const float settle = 0.1f;
            if (elapsed >= Landing + settle)
            {
                Reset();
                return;
            }

            float t = Mathf.InverseLerp(liftOff, Landing, elapsed);
            float arcHeight = 4 * t * (1 - t);
            float crouch = Mathf.Clamp01(1 - Mathf.Abs(elapsed - liftOff) / liftOff)
                + Mathf.Clamp01(1 - Mathf.Abs(elapsed - Landing) / settle);
            float lift = result == DefenceResult.Miss ? 0.24f : 0.58f;
            player.sprite = steps[Mathf.RoundToInt(t * (steps.Length - 1))];
            player.transform.localScale = new Vector3(scale.x, scale.y * (1 - 0.12f * crouch), scale.z);
            player.transform.position = origin + height * new Vector3(-0.11f * arcHeight,
                lift * arcHeight - 0.06f * crouch);
            player.transform.rotation = Quaternion.Euler(0, 0, (1 - 2 * t) * arcHeight * 18) * rotation;
        }

        private void Parry()
        {
            const float duration = 0.35f;
            if (elapsed >= duration)
            {
                Reset();
                return;
            }

            bool blocked = result != DefenceResult.Miss;
            float brace = Mathf.SmoothStep(0, 1, elapsed / 0.055f);
            float recoil = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.055f, 0.16f, elapsed));
            float hold = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.16f, duration, elapsed));
            float step = (0.16f * brace - (blocked ? 0.21f : 0.33f) * recoil) * hold;
            player.sprite = steps[0];
            player.transform.position = origin + height * new Vector3(step, -0.035f * hold);
            player.transform.rotation = Quaternion.Euler(0, 0, (recoil * 12 - brace * 8) * hold) * rotation;
            player.transform.localScale = new Vector3(scale.x, scale.y * (1 - 0.07f * hold), scale.z);

            int frame = (int)(elapsed / 0.026f);
            slash.enabled = blocked && frame < arc.Length;
            if (slash.enabled)
            {
                slash.sprite = arc[frame];
                slash.transform.position = player.transform.position + Vector3.right * (0.12f * height);
                slash.transform.localScale = new Vector3(0.28f * height, 1.1f * height, 1);
                slash.color = result == DefenceResult.Perfect
                    ? new Color32(255, 214, 92, 255) : new Color32(153, 225, 255, 255);
            }
        }

        // Return true once, when the bright contact frame crosses the enemy.
        public bool AdvanceStrike(float seconds)
        {
            float previous = elapsed;
            elapsed += Mathf.Min(seconds, 0.05f);
            if (elapsed >= Duration)
            {
                Reset();
                return false;
            }

            float anticipation = Mathf.SmoothStep(0, 1, elapsed / WindUp);
            float drive = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(WindUp, Impact, elapsed));
            float retreat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Recovery, Duration, elapsed));
            float reach = drive * (1 - retreat);
            float pullBack = anticipation * (1 - drive);
            float lean = 6 * pullBack - 10 * reach;
            var tilt = Quaternion.Euler(0, 0, lean);
            var hip = Vector3.up * (height * 0.46f);
            // Rotate about the planted foot, keeping the stance on the floor.
            player.transform.position = origin + tilt * hip - hip
                + Vector3.right * (reach * travel - pullBack * height * 0.09f);
            player.transform.rotation = tilt * rotation;
            player.sprite = steps[Mathf.RoundToInt(reach * (steps.Length - 1))];

            float sinceHit = elapsed - Impact;
            int frame = Mathf.FloorToInt(sinceHit / 0.032f) + 3;
            slash.enabled = frame >= 0 && frame < arc.Length;
            if (slash.enabled)
            {
                slash.sprite = arc[frame];
                slash.transform.position = player.transform.position + new Vector3(0.13f, -0.04f) * height;
            }
            if (sinceHit >= 0)
                enemy.color = Color.Lerp(new Color(1, 0.25f, 0.25f), enemyColor, sinceHit / 0.16f);
            return previous < Impact && elapsed >= Impact;
        }

        public void Reset()
        {
            slash.enabled = false;
            if (player)
            {
                player.transform.SetPositionAndRotation(origin, rotation);
                player.transform.localScale = scale;
                player.sprite = restingPose;
            }
            if (enemy)
                enemy.color = enemyColor;
            player = null;
            enemy = null;
        }

        public void Dispose()
        {
            foreach (var sprite in steps)
                Object.Destroy(sprite);
            foreach (var sprite in arc)
                Object.Destroy(sprite);
            if (slash)
                Object.Destroy(slash.gameObject);
        }
    }
}
