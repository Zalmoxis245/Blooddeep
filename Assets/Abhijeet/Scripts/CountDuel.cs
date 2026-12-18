using System;
using System.Collections.Generic;

namespace Blooddeep.Combat
{
    public sealed partial class CombatSession
    {
        public int Form { get; private set; }
        public int FormMax => Form == 3 ? 1 : Form == 2 ? 160 : Settings.EnemyHealth;
        public const int Beats = 16;
        public const int MissCost = 20;
        public const double HitWindow = .155;
        public static double BeatTime(int i) => 1.12 + i*.56 - Math.Max(0,i-7)*.095;
        public double RhythmTime => elapsed;
        public int SealsBroken { get; private set; }
        public int HybridMove => attackIndex - Settings.HybridStart;

        // Keep one stable attack array for the Court's ward and the amulet.
        internal static void ConfigureCount(CombatSettings s)
        {
            s.ReadySeconds = .67f;
            foreach (var a in s.Attacks) a.TravelSeconds *= .94f;
            s.HybridStart = s.Attacks.Length;
            var moves = new List<AttackPattern>(s.Attacks)
            {
                new() { Name="Ruby riposte", TravelSeconds=1.02f, ZoneWidth=.16f, Damage=17 },
                new() { Name="Arterial flood", Required=Defence.Jump, TravelSeconds=1.04f, ZoneWidth=.17f, Damage=20 },
                new() { Name="Wingbeat frenzy", Required=Defence.Left, ArrowCount=4, TravelSeconds=.86f,
                    ZoneCenter=.5f, ZoneWidth=.24f, VaryZone=false, Damage=19 },
                new() { Name="Blood spear pin", RequiredTaps=10, TravelSeconds=2.15f, Drain=12, Damage=18 },
                new() { Name="Gallows rain", Rite=Ritual.Meridian, Pulses=3, TravelSeconds=.84f, Damage=20 },
                new() { Name="Blood arrows", WheelParry=true, Technique=GeneralMove.FalseExecution,
                    TravelSeconds=1.48f, ZoneWidth=.16f, Damage=22 },
                new() { Name="Blood spear", WheelParry=true, Technique=GeneralMove.Bloodstorm,
                    TravelSeconds=.79f, ZoneWidth=.16f, Damage=9 },
                new() { Name="Cathedral scream", Screech=true, TravelSeconds=1.15f, ZoneWidth=.15f, Damage=28 },
                new() { Name="Widow's orbit", WheelParry=true, Technique=GeneralMove.Decree,
                    TravelSeconds=.83f, ZoneWidth=.17f, Damage=8 },
                new() { Name="Heart of the abyss", TravelSeconds=12, Damage=MissCost }
            };
            for (int i=s.HybridStart; i<moves.Count-1; i++)
            {
                moves[i].BloodMagic=true;
                moves[i].PerfectWidth=.05f;
            }
            s.Attacks=moves.ToArray();
        }

        void TransformCount()
        {
            Form++;
            EnemyHealth=FormMax;
            attackIndex=Form==2 ? Settings.HybridStart : Settings.Attacks.Length-1;
            Settings.ReadySeconds=Form==2 ? .68f : 1.45f;
            Settings.DefenceCharge=.26f;
            Settings.PerfectBonus=.08f;
            Result=DefenceResult.None;
            Marker=0;
            Feinted=false;
            PrepareZone();
            Phase=CombatPhase.Ready;
        }

        public bool StrikeSeal(bool inside)
        {
            if(Form!=3 || Phase!=CombatPhase.Defending || !inside ||
                Math.Abs(elapsed-BeatTime(Note))>HitWindow) return false;
            SealsBroken++;
            Result=DefenceResult.Perfect;
            if(++Note==Beats) Phase=CombatPhase.Finisher;
            return true;
        }

        void AdvanceFinale(double seconds)
        {
            elapsed+=seconds;
            while(Note<Beats && elapsed>BeatTime(Note)+HitWindow)
            {
                Result=DefenceResult.Miss;
                // A missed seal costs fixed HP, independent of the Court ward.
                Health=Math.Max(0,Health-MissCost);
                Note++;
                if(Health==0) { Phase=CombatPhase.Defeat; return; }
            }
            if(Note==Beats) Phase=CombatPhase.Finisher;
        }
    }
}
