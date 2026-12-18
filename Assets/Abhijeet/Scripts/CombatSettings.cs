using System;

namespace Blooddeep.Combat
{
    public enum Defence { Parry, Jump, Left, Up, Down, Right }
    public enum DefenceResult { None, Miss, Block, Perfect }
    public enum BloodSpell { None, Lance, Tide, Rain }
    public enum Ritual { None, Meridian, Eclipse, Maelstrom }
    public enum GeneralMove { None, Bloodstorm, FalseExecution, Decree }

    [Serializable]
    public sealed class AttackPattern
    {
        public string Name = "Rising punch";
        [NonSerialized] public string RageName;
        [NonSerialized] public int Drain;
        public BloodSpell Spell;
        public Ritual Rite;
        public int Pulses;
        public bool UsesLanes => Rite != Ritual.None;
        public bool Screech;
        public bool GraceWave;
        [NonSerialized] public bool WheelParry;
        [NonSerialized] public GeneralMove Technique;
        public int WheelHits => Technique == GeneralMove.Bloodstorm ? 3 : Technique == GeneralMove.Decree ? 5 : 1;
        public bool BloodMagic;
        public bool IsBlood => BloodMagic || GraceWave || Spell != BloodSpell.None || UsesLanes;
        public Defence Required = Defence.Parry;
        public int ArrowCount = 1;
        public int RequiredTaps;
        public bool Grab => RequiredTaps > 0;
        public double BeatSeconds => TravelSeconds * .5;
        public bool Directional => Required >= Defence.Left;
        public string KeyLabel => "EQAWSD"[(int)Required].ToString();
        public int Damage = 10;
        public float TravelSeconds = 1.8f;
        public bool VaryZone = true;
        public float ZoneCenter = 0.64f;
        public float ZoneWidth = 0.30f;
        public float PerfectWidth = 0.09f;
        public bool TimedFeint => Technique == GeneralMove.FalseExecution && !WheelParry;
        public const float FeintImpact = .78f;
        public double ImpactSeconds => WheelParry ? TravelSeconds :
            (double)TravelSeconds * (TimedFeint ? FeintImpact : ZoneCenter);

        internal AttackPattern Copy()
        {
            if (string.IsNullOrWhiteSpace(Name) || Damage <= 0 ||
                !(TravelSeconds > 0 && TravelSeconds < float.PositiveInfinity) ||
                !(PerfectWidth >= 0 && PerfectWidth <= ZoneWidth && ZoneWidth > 0 &&
                  ZoneCenter >= ZoneWidth / 2 && ZoneCenter <= 1 - ZoneWidth / 2))
                throw new ArgumentException($"Invalid timing, name or damage for '{Name}'.");
            return (AttackPattern)MemberwiseClone();
        }

        public DefenceResult Judge(Defence input, double position)
        {
            double distance = Math.Abs(position - ZoneCenter);
            if (input != Required || distance > ZoneWidth / 2)
                return DefenceResult.Miss;
            return PerfectWidth > 0 && distance <= PerfectWidth / 2
                ? DefenceResult.Perfect : DefenceResult.Block;
        }
    }

    [Serializable]
    public sealed class CombatSettings
    {
        public string EnemyName = "Werewolf";
        [NonSerialized] public bool Pursuit;
        [NonSerialized] public bool HasThronePhase;
        [NonSerialized] public int HybridStart;
        [NonSerialized] public bool HasBloodAmulet;
        public int MaxHealth = 100;
        public int EnemyHealth = 60;
        public int AttackDamage = 20;
        public int PotionCount = 2;
        public int HealAmount = 30;
        public float DefenceCharge = 0.35f;
        public float PerfectBonus = 0.15f;
        public float ReadySeconds = 0.8f;
        public float FeedbackSeconds = 0.65f;
        public AttackPattern[] Attacks =
        {
            new AttackPattern(),
            new AttackPattern
            {
                Name = "Low sweep", Required = Defence.Jump, Damage = 14, VaryZone = false,
                TravelSeconds = 1.4f, ZoneCenter = 0.72f, ZoneWidth = 0.25f, PerfectWidth = 0.08f
            },
            new AttackPattern
            {
                Name = "Heavy punch", Damage = 22,
                TravelSeconds = 1.1f, ZoneCenter = 0.68f, ZoneWidth = 0.19f, PerfectWidth = 0.06f
            }
        };

        internal CombatSettings Snapshot()
        {
            if (string.IsNullOrWhiteSpace(EnemyName) || MaxHealth <= 0 || EnemyHealth <= 0 ||
                AttackDamage <= 0 || PotionCount < 0 || HealAmount <= 0 ||
                !(DefenceCharge > 0 && DefenceCharge <= 1 && ReadySeconds > 0 && FeedbackSeconds > 0 &&
                  ReadySeconds + FeedbackSeconds < float.PositiveInfinity &&
                  PerfectBonus >= 0 && PerfectBonus <= 1))
                throw new ArgumentException("Check combat stats, durations and perfect bonus.");
            if (Attacks == null || Attacks.Length == 0 || Array.Exists(Attacks, a => a == null))
                throw new ArgumentException("Provide at least one attack and fill every slot.");
            var copy = (CombatSettings)MemberwiseClone();
            copy.Attacks = Array.ConvertAll(Attacks, attack => attack.Copy());
            return copy;
        }
    }
}
