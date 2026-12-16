using UnityEngine;

namespace Blooddeep.Combat
{
    public static class DepthGuards
    {
        public static CastleMonster[] Populate(CastleMonster[] guards)
        {
            // The Warden is the Count's dungeon instance. Keep the shared castle prefab intact.
            foreach (var guard in guards)
            {
                var settings = guard.Settings;
                if (settings.EnemyName != "Crypt Warden") continue;
                var attacks = settings.Attacks;
                settings.Attacks = new[] {
                    attacks[0],
                    new AttackPattern { Name = "Cazimir's grip", RequiredTaps = 10,
                        TravelSeconds = 2.1f, Damage = 28, VaryZone = false },
                    attacks[1], attacks[2]
                };
            }
            int n = guards.Length;
            System.Array.Resize(ref guards, n + 2);
            guards[n] = Spawn("Veiled Bride", new Vector3(34, -.4f), "xxg_6", 40,
                Arrow("Veil step", .32f, 3, 8),
                new AttackPattern { Name = "Thorn lash", TravelSeconds = 1.45f, ZoneWidth = .23f },
                Arrow("Silk feint", .30f, 3, 9));
            guards[n+1] = Spawn("Crimson Matron", new Vector3(72, -14.4f), "xxg_8", 60,
                Arrow("Scarlet rush", .25f, 4, 11), Arrow("Reversal", .24f, 4, 11),
                new AttackPattern { Name = "Hemlock tide", Required = Defence.Jump,
                    TravelSeconds = 1.25f, ZoneWidth = .21f, Damage = 12 },
                new AttackPattern { Name = "Fang strike", TravelSeconds = 1.2f, ZoneWidth = .2f, Damage = 13 });
            // Use the same unlit sprite material as the placed dungeon guards.
            for (int i = n; i < guards.Length; i++)
                guards[i].Art.sharedMaterial = guards[0].Art.sharedMaterial;
            return guards;
        }

        static AttackPattern Arrow(string name, float interval, int count, int damage) =>
            new AttackPattern { Name = name, Required = Defence.Left, Damage = damage,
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
