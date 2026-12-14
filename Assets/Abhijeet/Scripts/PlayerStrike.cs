using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blooddeep.Combat
{
    internal sealed class PlayerStrike : IDisposable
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

        public bool Playing { get; private set; }

        public PlayerStrike(CombatStage stage, Transform owner)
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

        public void Begin(SpriteRenderer attacker, SpriteRenderer target)
        {
            player = attacker;
            enemy = target;
            origin = player.transform.position;
            rotation = player.transform.rotation;
            restingPose = player.sprite;
            enemyColor = enemy.color;
            height = player.bounds.size.y;
            travel = Mathf.Max(0, enemy.transform.position.x - origin.x - height * 0.76f);
            slash.sortingOrder = Mathf.Max(player.sortingOrder, enemy.sortingOrder) + 1;
            slash.transform.localScale = Vector3.one * (height * 0.87f);
            elapsed = 0;
            Playing = true;
        }

        // Return true once, when the bright contact frame crosses the enemy.
        public bool Advance(float seconds)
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
            if (!Playing)
                return;
            Playing = false;
            slash.enabled = false;
            if (player)
            {
                player.transform.SetPositionAndRotation(origin, rotation);
                player.sprite = restingPose;
            }
            if (enemy)
                enemy.color = enemyColor;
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
