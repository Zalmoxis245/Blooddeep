using System;

namespace Blooddeep.Combat
{
    public enum CombatPhase { Ready, Defending, Feedback, PlayerTurn, Victory, Defeat }

    public sealed class CombatSession
    {
        public CombatSettings Settings { get; }
        public CombatPhase Phase { get; private set; } = CombatPhase.Ready;
        public DefenceResult Result { get; private set; }
        public Defence? Attempt { get; private set; }
        public AttackPattern CurrentAttack => Settings.Attacks[attackIndex];
        public int Health { get; private set; }
        public int EnemyHealth { get; private set; }
        public int Potions { get; private set; }
        public double Marker { get; private set; }
        public double Charge { get; private set; }
        public double ChargeGained { get; private set; }
        public bool Finished => Phase == CombatPhase.Victory || Phase == CombatPhase.Defeat;
        public double SweepElapsedSeconds =>
            Phase == CombatPhase.Defending || Phase == CombatPhase.Feedback ? elapsed : 0;
        public event Action<AttackPattern> SweepStarted;

        private int attackIndex;
        private double elapsed;
        private readonly Random random = new Random();
        private readonly int[] bands = { 0, 1, 2 };
        private int remainingBands;
        private int lastBand = -1;

        public CombatSession(CombatSettings settings, int? startingHealth = null)
        {
            Settings = settings?.Snapshot() ?? throw new ArgumentNullException(nameof(settings));
            Health = startingHealth ?? settings.MaxHealth;
            if (Health < 1 || Health > settings.MaxHealth)
                throw new ArgumentOutOfRangeException(nameof(startingHealth));
            EnemyHealth = settings.EnemyHealth;
            Potions = settings.PotionCount;
            PrepareZone();
        }

        // Draw each third once per set. Only the encounter's copy is modified.
        private void PrepareZone()
        {
            var attack = CurrentAttack;
            if (!attack.VaryZone)
                return;

            if (remainingBands == 0)
                remainingBands = bands.Length;
            int pick = random.Next(remainingBands);
            if (bands[pick] == lastBand)
                pick = (pick + 1) % remainingBands;
            lastBand = bands[pick];
            remainingBands--;
            bands[pick] = bands[remainingBands];
            bands[remainingBands] = lastBand;

            float center = 0.22f + lastBand * 0.25f + (float)random.NextDouble() * 0.08f;
            float half = attack.ZoneWidth / 2;
            attack.ZoneCenter = Math.Max(half, Math.Min(1 - half, center));
        }

        public void Advance(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));

            // Split frames at phase boundaries. Player turns pause the battle.
            while (seconds > 0 && !Finished && Phase != CombatPhase.PlayerTurn)
            {
                double end;
                if (Phase == CombatPhase.Ready)
                    end = Settings.ReadySeconds;
                else if (Phase == CombatPhase.Defending)
                    end = CurrentAttack.TravelSeconds;
                else
                    end = (double)CurrentAttack.TravelSeconds + Settings.FeedbackSeconds;

                double step = Math.Min(seconds, Math.Max(0, end - elapsed));
                elapsed += step;
                seconds -= step;
                if (Phase == CombatPhase.Defending)
                    Marker = elapsed / CurrentAttack.TravelSeconds;

                if (elapsed + 1e-9 < end)
                    return;
                if (Phase == CombatPhase.Defending)
                {
                    Marker = 1;
                    Resolve(DefenceResult.Miss);
                    continue;
                }

                elapsed = 0;
                if (Phase == CombatPhase.Feedback)
                {
                    attackIndex = (attackIndex + 1) % Settings.Attacks.Length;
                    PrepareZone();
                }
                if (Charge >= 1)
                    Phase = CombatPhase.PlayerTurn;
                else if (Phase == CombatPhase.Ready)
                {
                    Marker = 0;
                    Attempt = null;
                    Result = DefenceResult.None;
                    Phase = CombatPhase.Defending;
                    SweepStarted?.Invoke(CurrentAttack);
                }
                else
                    Phase = CombatPhase.Ready;
            }
        }

        public void React(Defence input)
        {
            if (Phase != CombatPhase.Defending)
                return;
            Attempt = input;
            Resolve(CurrentAttack.Judge(input, Marker));
        }

        private void Resolve(DefenceResult result)
        {
            Result = result;
            ChargeGained = 0;
            if (result == DefenceResult.Miss)
                Health = Math.Max(0, Health - CurrentAttack.Damage);
            else
            {
                float gain = Settings.DefenceCharge;
                if (result == DefenceResult.Perfect)
                    gain += Settings.PerfectBonus;
                ChargeGained = Math.Min(1 - Charge, gain);
                Charge += ChargeGained;
            }
            Phase = Health == 0 ? CombatPhase.Defeat : CombatPhase.Feedback;
        }

        public bool Attack()
        {
            if (Phase != CombatPhase.PlayerTurn)
                return false;
            EnemyHealth = Math.Max(0, EnemyHealth - Settings.AttackDamage);
            EndTurn();
            return true;
        }

        public bool Heal()
        {
            if (Phase != CombatPhase.PlayerTurn || Potions == 0 || Health >= Settings.MaxHealth)
                return false;
            Potions--;
            Health += Math.Min(Settings.HealAmount, Settings.MaxHealth - Health);
            EndTurn();
            return true;
        }

        private void EndTurn()
        {
            Charge = 0;
            ChargeGained = 0;
            Phase = EnemyHealth == 0 ? CombatPhase.Victory : CombatPhase.Ready;
        }
    }
}
