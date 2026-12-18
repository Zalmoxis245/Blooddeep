using System;

namespace Blooddeep.Combat
{
    public enum CombatPhase { Ready, Defending, Feedback, PlayerTurn, Victory, Defeat, Rising, Finisher }

    public sealed partial class CombatSession
    {
        public CombatSettings Settings { get; }
        public CombatPhase Phase { get; private set; } = CombatPhase.Ready;
        public DefenceResult Result { get; private set; }
        public Defence? Attempt { get; private set; }
        public AttackPattern CurrentAttack => Settings.Attacks[attackIndex];
        public int Health { get; private set; }
        public int EnemyHealth { get; private set; }
        private const double RiseSeconds = 1.65;
        private readonly CombatSettings enraged;
        public bool Enraged { get; private set; }
        public float RiseProgress => Phase == CombatPhase.Rising ? (float)(elapsed / RiseSeconds) : 0;
        public int Potions { get; private set; }
        public double Marker { get; private set; }
        public double WheelPosition { get; private set; }
        public int Parries { get; private set; }
        public bool Feinted { get; private set; }

        public void Scroll(double steps)
        {
            if (CurrentAttack.WheelParry && (Phase == CombatPhase.Ready || Phase == CombatPhase.Defending))
                WheelPosition = Math.Clamp(WheelPosition + steps * .08, 0, 1);
        }
        public double Charge { get; private set; }
        public double ChargeGained { get; private set; }
        public bool Finished => Phase == CombatPhase.Victory || Phase == CombatPhase.Defeat;
        public double SweepElapsedSeconds =>
            Phase == CombatPhase.Defending || Phase == CombatPhase.Feedback ? elapsed : 0;
        public event Action<AttackPattern> SweepStarted;
        public double SecondsToImpact => CurrentAttack.ImpactSeconds +
            (Phase == CombatPhase.Ready ? Settings.ReadySeconds : 0) - elapsed;

        private int attackIndex;
        private bool usedScreech;
        private double elapsed;
        private readonly Random random = new Random();
        private readonly int[] bands = { 0, 1, 2 };
        private int remainingBands;
        private int lastBand = -1;
        private int lastDirection = -1;
        private Defence[] arrows = Array.Empty<Defence>();
        public int Taps { get; private set; }
        public int Note { get; private set; }
        public int Lane { get; private set; }
        public int SafeLane { get; private set; }
        private bool swift;
        public Defence ArrowAt(int index) => arrows[index];
        private bool allPerfect;

        public CombatSession(CombatSettings settings, int? startingHealth = null)
        {
            Settings = settings?.Snapshot() ?? throw new ArgumentNullException(nameof(settings));
            if (Settings.HybridStart > 0) Form = 1;
            // Apply once to this battle's copy, before phase two and Court wards take snapshots.
            if (Settings.HasBloodAmulet)
                foreach (var move in Settings.Attacks)
                    if (move.IsBlood || Settings.HasThronePhase)
                        move.Damage = BloodAmulet.Reduce(move.Damage);
            if (Settings.HasThronePhase)
            {
                // Preserve the original timings for phase two and a fresh copy for each retry.
                enraged = Settings.Snapshot();
                foreach (var move in enraged.Attacks)
                {
                    move.Name = move.RageName ?? move.Name;
                    if (move.Grab) move.Drain = 10;
                }
                Settings.ReadySeconds = .85f;
                foreach (var move in Settings.Attacks)
                {
                    move.TravelSeconds *= move.Grab ? 1.2f : 1.35f;
                    if (move.Directional) move.ArrowCount = 4;
                }
            }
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
            if (Form > 0) Note = 0;
            Taps = 0;
            var attack = CurrentAttack;
            Feinted = false;
            if (attack.TimedFeint)
            {
                // Move the decoy before the travelling E marker can reach it.
                attack.ZoneCenter = .42f;
                return;
            }
            if (attack.WheelParry)
            {
                Note = Parries = 0;
                WheelPosition = .5;
                // Start outside the guard zone, two to five wheel clicks away.
                float distance = random.Next(2, attack.Technique == GeneralMove.FalseExecution ? 4 : 6)
                    * .08f + (float)random.NextDouble() * .06f - .03f;
                attack.ZoneCenter = Math.Clamp(.5f + (random.Next(2) == 0 ? distance : -distance),
                    attack.ZoneWidth*.5f,1-attack.ZoneWidth*.5f);
                return;
            }
            if (attack.UsesLanes)
            {
                Lane = 1;
                SafeLane = random.Next(2)*2;
                Note = 0;
                swift = true;
                return;
            }
            if (attack.Directional)
            {
                Note = 0;
                allPerfect = true;
                attack.ArrowCount = Math.Max(1, attack.ArrowCount);
                arrows = new Defence[attack.ArrowCount];
                for (int i = 0; i < arrows.Length; i++)
                {
                    int direction = random.Next(lastDirection < 0 ? 4 : 3);
                    if (lastDirection >= 0 && direction >= lastDirection) direction++;
                    lastDirection = direction;
                    arrows[i] = Defence.Left + direction;
                }
                attack.Required = arrows[0];
            }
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
                if (Phase == CombatPhase.Finisher) return;
                if (Form == 3 && Phase == CombatPhase.Defending)
                {
                    AdvanceFinale(seconds);
                    return;
                }
                double end;
                if (Phase == CombatPhase.Rising)
                    end = RiseSeconds;
                else if (Phase == CombatPhase.Ready)
                    end = Settings.ReadySeconds;
                else if (Phase == CombatPhase.Defending)
                    end = CurrentAttack.Directional
                        ? CurrentAttack.ImpactSeconds + CurrentAttack.ZoneWidth * CurrentAttack.TravelSeconds * .5
                        : CurrentAttack.TravelSeconds;
                else
                    end = (double)CurrentAttack.TravelSeconds + Settings.FeedbackSeconds;

                double step = Math.Min(seconds, Math.Max(0, end - elapsed));
                elapsed += step;
                seconds -= step;
                if (Phase == CombatPhase.Defending)
                {
                    Marker = elapsed / CurrentAttack.TravelSeconds;
                    if (CurrentAttack.Technique == GeneralMove.FalseExecution && !Feinted &&
                        Marker >= (CurrentAttack.TimedFeint ? .23 : .45))
                    {
                        CurrentAttack.ZoneCenter = CurrentAttack.TimedFeint
                            ? AttackPattern.FeintImpact : 1 - CurrentAttack.ZoneCenter;
                        Feinted = true;
                    }
                }

                if (elapsed + 1e-9 < end)
                    return;
                if (Phase == CombatPhase.Defending)
                {
                    Marker = 1;
                    if (CurrentAttack.WheelParry)
                    {
                        Attempt = Defence.Parry;
                        var grade = CurrentAttack.Judge(Defence.Parry, WheelPosition);
                        if (grade != DefenceResult.Miss) Parries++;
                        Resolve(grade);
                        if (Health > 0 && Note + 1 < CurrentAttack.WheelHits)
                        {
                            // Keep the cursor where the player left it, even on a missed hit.
                            Note++;
                            float shift = random.Next(2, 5) * .08f;
                            bool right = WheelPosition < shift + .09 ||
                                (WheelPosition <= .91 - shift && random.Next(2) == 0);
                            CurrentAttack.ZoneCenter = (float)WheelPosition + (right ? shift : -shift);
                            elapsed = Marker = 0;
                            Phase = CombatPhase.Defending;
                            SweepStarted?.Invoke(CurrentAttack);
                        }
                        continue;
                    }
                    if (CurrentAttack.UsesLanes && Lane == SafeLane)
                    {
                        if (Note + 1 == CurrentAttack.Pulses)
                            Resolve(swift ? DefenceResult.Perfect : DefenceResult.Block);
                        else
                        {
                            Note++;
                            SafeLane = (Lane + 1 + random.Next(2)) % 3;
                            elapsed = Marker = 0;
                        }
                        continue;
                    }
                    Resolve(DefenceResult.Miss);
                    continue;
                }

                elapsed = 0;
                if (Phase == CombatPhase.Rising)
                {
                    if (Form > 0)
                    {
                        TransformCount();
                        continue;
                    }
                    Enraged = true;
                    EnemyHealth = Settings.EnemyHealth;
                    Settings.Attacks = enraged.Attacks;
                    Settings.ReadySeconds = enraged.ReadySeconds;
                    attackIndex = 0;
                    PrepareZone();
                    Phase = CombatPhase.Ready;
                    continue;
                }
                if (Phase == CombatPhase.Feedback)
                {
                    usedScreech |= CurrentAttack.Screech;
                    attackIndex = (attackIndex + 1) % Settings.Attacks.Length;
                    if (Form == 1 && attackIndex == Settings.HybridStart) attackIndex = 0;
                    if (Form == 2 && attackIndex == Settings.Attacks.Length-1) attackIndex = Settings.HybridStart;
                    if (usedScreech && CurrentAttack.Screech)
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

        public void Resist()
        {
            if (Phase != CombatPhase.Defending || !CurrentAttack.Grab) return;
            if (++Taps < CurrentAttack.RequiredTaps) return;
            Resolve(Marker <= .70 ? DefenceResult.Perfect : DefenceResult.Block);
            // Start recovery immediately instead of waiting out the unused grab time.
            elapsed = CurrentAttack.TravelSeconds;
        }

        public void React(Defence input)
        {
            if (Form == 3 || Phase != CombatPhase.Defending || CurrentAttack.Grab || CurrentAttack.WheelParry)
                return;
            if (CurrentAttack.UsesLanes)
            {
                int target = input == Defence.Left ? 0 : input == Defence.Down ? 1 :
                    input == Defence.Right ? 2 : Lane;
                if (target != Lane)
                {
                    Lane = target;
                    swift &= Marker <= .55 && Lane == SafeLane;
                }
                return;
            }
            Attempt = input;
            var attack = CurrentAttack;
            var grade = attack.Judge(input, Marker);
            if (attack.Directional && grade != DefenceResult.Miss)
            {
                allPerfect &= grade == DefenceResult.Perfect;
                if (Note + 1 < arrows.Length)
                {
                    // Keep the next beat on the original clock, even for early or late hits.
                    attack.Required = arrows[++Note];
                    elapsed -= attack.BeatSeconds;
                    Marker = elapsed / attack.TravelSeconds;
                    Attempt = null;
                    Result = grade;
                    return;
                }
                grade = allPerfect ? DefenceResult.Perfect : DefenceResult.Block;
            }
            Resolve(grade);
        }

        private void Resolve(DefenceResult result)
        {
            Result = result;
            ChargeGained = 0;
            if (result == DefenceResult.Miss)
            {
                EnemyHealth = Math.Min(FormMax, EnemyHealth + Math.Min(Health, CurrentAttack.Drain));
                Health = Math.Max(0, Health - CurrentAttack.Damage);
            }
            else
            {
                float gain = Settings.DefenceCharge;
                if (result == DefenceResult.Perfect)
                    gain += Settings.PerfectBonus;
                ChargeGained = Math.Min(1 - Charge, gain / CurrentAttack.WheelHits);
                Charge += ChargeGained;
                if (Charge > .999999) Charge = 1;
            }
            Phase = Health == 0 ? CombatPhase.Defeat : CombatPhase.Feedback;
        }

        public bool Attack()
        {
            if (Phase == CombatPhase.Finisher)
            {
                EnemyHealth = 0;
                Phase = CombatPhase.Victory;
                return true;
            }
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
            if (EnemyHealth == 0 && ((enraged != null && !Enraged) || Form == 1 || Form == 2))
            {
                elapsed = 0;
                Phase = CombatPhase.Rising;
                return;
            }
            Phase = EnemyHealth == 0 ? CombatPhase.Victory : CombatPhase.Ready;
        }
    }
}
