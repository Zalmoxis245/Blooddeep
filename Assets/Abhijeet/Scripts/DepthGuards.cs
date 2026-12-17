using UnityEngine;

namespace Blooddeep.Combat
{
    public static class DepthGuards
    {
        public static readonly Vector3 BridePosition = new(72, -14.4f);
        public static readonly Vector3 MatronPosition = new(74, -.4f);

        public static CastleMonster[] Populate(CastleMonster[] guards)
        {
            int n = guards.Length;
            System.Array.Resize(ref guards, n + 2);
            guards[n] = Spawn("Veiled Bride", BridePosition, "xxg_6", 80,
                Arrow("Veil step", .32f, 3, 8),
                new AttackPattern { Name = "Shattering screech", Screech = true, Damage = 30,
                    TravelSeconds = 1.4f, VaryZone = false, ZoneCenter = .72f, ZoneWidth = .17f, PerfectWidth = .05f },
                new AttackPattern { Name = "Thorn lash", TravelSeconds = 1.45f, ZoneWidth = .23f },
                Arrow("Silk feint", .30f, 3, 9));
            guards[n+1] = Spawn("Crimson Matron", MatronPosition, "xxg_8", 80,
                Arrow("Scarlet rush", .22f, 5, 17, "Garnet talons"),
                new AttackPattern { Name = "Hemlock tide", RageName = "Crown of thorns", Required = Defence.Jump,
                    TravelSeconds = 1.02f, ZoneWidth = .17f, PerfectWidth = .05f, Damage = 18 },
                new AttackPattern { Name = "Matron's grip", RageName = "Blood tithe", RequiredTaps = 10,
                    TravelSeconds = 2.1f, Damage = 28, VaryZone = false },
                Arrow("Reversal", .20f, 5, 19, "Razor waltz"),
                new AttackPattern { Name = "Fang strike", RageName = "Blood scissors", TravelSeconds = .96f,
                    ZoneWidth = .16f, PerfectWidth = .045f, Damage = 20 });
            guards[n+1].Settings.ReadySeconds = .62f;
            guards[n+1].Settings.HasThronePhase = true;
            // Use the same unlit sprite material as the placed dungeon guards.
            for (int i = n; i < guards.Length; i++)
                guards[i].Art.sharedMaterial = guards[0].Art.sharedMaterial;
            return guards;
        }

        static AttackPattern Arrow(string name, float interval, int count, int damage, string rageName = null) =>
            new AttackPattern { Name = name, RageName = rageName, Required = Defence.Left, Damage = damage,
                VaryZone = false, TravelSeconds = interval * 2, ZoneCenter = .75f,
                ArrowCount = count, ZoneWidth = .25f, PerfectWidth = .09f };

        static CastleMonster Spawn(string name, Vector3 position, string sheet, int hp,
            params AttackPattern[] moves)
        {
            var obj = new GameObject(name);
            obj.transform.position = position;
            obj.transform.localScale = new Vector3(1.7f, 1.7f, 1);
            var guard = obj.AddComponent<CastleMonster>();
            guard.Art.flipX = true;
            guard.Art.sortingOrder = 14;
            guard.Settings.EnemyName = name;
            guard.Settings.EnemyHealth = hp;
            guard.Settings.Attacks = moves;
            guard.LoadDepthSheet(Resources.Load<Texture2D>(sheet));
            return guard;
        }
    }
}
