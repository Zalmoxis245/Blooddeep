using System.Collections;
using UnityEngine;

namespace Blooddeep.Combat
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CastleMonster : MonoBehaviour
    {
        [SerializeField] private CombatSettings settings = new CombatSettings();
        [SerializeField] private Sprite[] idle;
        [SerializeField] private Sprite[] strike;
        [SerializeField] private Sprite[] death;

        public CombatSettings Settings => settings;
        public SpriteRenderer Art { get; private set; }
        private Vector3 homePosition;
        private PriestBloodCast blood;
        private MatronBloodArts rage;
        private BrideScreech voice;
        private KnightGrace grace;
        internal BloodArchmage Archmage;
        CountForms count;

        internal void LoadFinalCount(SpriteRenderer hero)
        {
            CombatSession.ConfigureCount(settings);
            count = gameObject.AddComponent<CountForms>();
            count.Setup(hero, Art);
        }
        private Sprite[] rise;
        private bool standing;

        private void Awake()
        {
            Art = GetComponent<SpriteRenderer>();
            homePosition = transform.position;
        }

        private Sprite[] run, leap;
        private readonly System.Collections.Generic.List<Sprite> generated = new();

        // The team pack uses four columns, numbered from the top left.
        private Sprite[] Clip(Texture2D sheet, int first, int last)
        {
            var frames = new Sprite[last - first + 1];
            for (int i = first; i <= last; i++)
            {
                var cell = new Rect(i % 4 * 256, sheet.height - (1 + i / 4) * 256, 256, 256);
                var sprite = Sprite.Create(sheet, cell, new Vector2(.49414f, .33008f),
                    100, 0, SpriteMeshType.FullRect);
                generated.Add(sprite);
                frames[i - first] = sprite;
            }
            return frames;
        }

        public const string GeneralTitle = "Red Knight General";

        // The blade extends past the regular grid during the downswing.
        // Anchor each pose at the hips and floor in the source sheet.
        internal void LoadGeneral()
        {
            var moves = new System.Collections.Generic.List<AttackPattern>(settings.Attacks);
            moves.InsertRange(1, new[]
            {
                new AttackPattern { Name = "Bloodstorm", Technique = GeneralMove.Bloodstorm,
                    Damage = 9, TravelSeconds = .72f, ZoneWidth = .17f, PerfectWidth = .05f },
                new AttackPattern { Name = "False Execution", Technique = GeneralMove.FalseExecution,
                    Damage = 22, TravelSeconds = 1.42f, ZoneWidth = .16f, PerfectWidth = .05f, VaryZone = false },
                new AttackPattern { Name = "General's Decree", Technique = GeneralMove.Decree,
                    Damage = 8, TravelSeconds = .82f, ZoneWidth = .16f, PerfectWidth = .05f }
            });
            settings.Attacks = moves.ToArray();
            foreach (var move in settings.Attacks)
            {
                move.WheelParry = move.WheelHits > 1;
                move.Required = Defence.Parry;
                move.BloodMagic = true;
            }
            var sheet = Resources.Load<Texture2D>("RedKnightGeneral");
            float scale = sheet.width / 1254f;
            int[] edges = { 0,315,634,942,1254, 0,322,633,940,1254,
                            0,289,610,931,1254, 0,305,610,928,1254 };
            int[] rows = { 0,308,611,943,1254 };
            int[] hips = { 151,464,778,1092, 142,452,762,1071,
                           151,473,782,1086, 158,470,780,1090 };
            int[] floor = { 284,284,284,284, 590,590,590,590,
                            906,906,903,900, 1205,1205,1205,1205 };
            var frames = new Sprite[16];
            for (int i = 0; i < frames.Length; i++)
            {
                int row = i / 4, left = i + row;
                var rect = Rect.MinMaxRect(Mathf.Ceil(edges[left]*scale), sheet.height-Mathf.Floor(rows[row+1]*scale),
                    Mathf.Floor(edges[left+1]*scale), sheet.height-Mathf.Ceil(rows[row]*scale));
                var pivot = new Vector2((hips[i]*scale-rect.x)/rect.width,
                    (sheet.height-(floor[i]-110)*scale-rect.y)/rect.height);
                frames[i] = Sprite.Create(sheet, rect, pivot, 180*scale, 0, SpriteMeshType.FullRect);
                generated.Add(frames[i]);
            }
            idle = new[] { frames[0], frames[1], frames[2], frames[3], frames[2], frames[1] };
            run = frames[4..8];
            strike = new[] { frames[0], frames[8], frames[9], frames[10], frames[11] };
            death = frames[12..];
            Art.flipX = false;
            Art.sprite = idle[0];
        }

        internal void LoadArchmage()
        {
            var sheet = Resources.Load<Texture2D>(BloodArchmage.Sheet);
            var frames = new Sprite[9];
            for (int i = 0; i < frames.Length; i++)
            {
                BloodArchmage.Frame(sheet, i, out var rect, out var pivot, out float ppu);
                frames[i] = Sprite.Create(sheet, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
                generated.Add(frames[i]);
            }
            idle = new[] { frames[0], frames[1], frames[2], frames[1] };
            strike = new[] { frames[0], frames[3], frames[4], frames[5] };
            death = new[] { frames[6], frames[7], frames[8] };
            Art.flipX = false;
            Art.color = Color.white;
            Art.sprite = idle[0];
        }

        internal void LoadDepthSheet(Texture2D sheet)
        {
            bool bride = sheet.name == "xxg_6";
            idle = Clip(sheet, 0, bride ? 0 : 5);
            if (!bride) rise = Clip(sheet, 8, 13);
            strike = bride ? Clip(sheet, 4, 7) : Clip(sheet, 16, 20);
            death = bride ? Clip(sheet, 20, 26) : Clip(sheet, 44, 54);
            Art.sprite = idle[0];
        }

        private void LoadMovement()
        {
            var sheet = idle[0].texture;
            var (start, end, jump, land) = sheet.name switch
            {
                "xxg_2" => (8, 12, 16, 23),
                "xxg_3" => (12, 15, 16, 21),
                "xxg_5" => (16, 20, 24, 30),
                "xxg_6" => (8, 11, 12, 17),
                "xxg_8" => (24, 28, 32, 40),
                _ => (12, 16, 20, 26) // Werewolf and knight
            };
            run = Clip(sheet, start, end);
            leap = Clip(sheet, jump, land);
        }

        private void OnDestroy()
        {
            foreach (var frame in generated) Destroy(frame);
        }

        private void Update()
        {
            Art.sprite = standing ? rise[4 + (int)(Time.time * 2) % 2]
                : idle[(int)(Time.time * 6) % idle.Length];
        }

        public void ShowAttack(CombatSession battle)
        {
            // Follow the same clock as the marker, including the randomly placed target.
            transform.position = homePosition;
            if (count && count.Show(battle,homePosition)) return;
            if (Archmage)
            {
                Archmage.Show(battle, Art, strike);
                return;
            }
            if (battle.CurrentAttack.Technique != GeneralMove.None &&
                (battle.Phase == CombatPhase.Ready || battle.Phase == CombatPhase.Defending ||
                 battle.Phase == CombatPhase.Feedback))
            {
                if (!grace) grace = gameObject.AddComponent<KnightGrace>();
                grace.ShowGeneral(battle, Art, strike);
                return;
            }
            if (battle.CurrentAttack.GraceWave &&
                (battle.Phase == CombatPhase.Defending || battle.Phase == CombatPhase.Feedback))
            {
                if (!grace) grace = gameObject.AddComponent<KnightGrace>();
                grace.Show(battle, Art, strike);
                return;
            }
            if (grace) grace.Hide();
            if (battle.Settings.HasThronePhase)
            {
                standing = battle.Enraged;
                if (!standing)
                {
                    if (rage) rage.Hide();
                    if (!blood) blood = gameObject.AddComponent<PriestBloodCast>();
                    if (battle.Phase == CombatPhase.Rising)
                    {
                        float t = battle.RiseProgress;
                        Art.sprite = rise[Mathf.Min(5, (int)(t * 7))];
                        Art.color = Color.Lerp(Color.white, new Color(1, .32f, .36f),
                            Mathf.SmoothStep(0, 1, t * 2));
                    }
                    else if (battle.Phase != CombatPhase.PlayerTurn)
                        Art.color = Color.white;
                    blood.ShowThrone(battle);
                    return;
                }
                if (battle.Phase != CombatPhase.PlayerTurn)
                {
                    float pulse = .56f + .12f * Mathf.Sin(Time.time * 8);
                    Art.color = new Color(1, pulse, pulse);
                }
                if (blood) blood.Hide();
                if (!rage) rage = gameObject.AddComponent<MatronBloodArts>();
                rage.Show(battle, Art, strike);
                return;
            }
            if (battle.CurrentAttack.Screech && !voice)
                voice = gameObject.AddComponent<BrideScreech>();
            if (voice && voice.Show(battle, Art, death[0])) return;
            if (battle.CurrentAttack.Spell != BloodSpell.None &&
                (battle.Phase == CombatPhase.Ready || battle.Phase == CombatPhase.Defending ||
                 battle.Phase == CombatPhase.Feedback))
            {
                if (!blood) blood = gameObject.AddComponent<PriestBloodCast>();
                blood.Show(battle, Art, strike);
                return;
            }
            if (blood) blood.Hide();
            if (battle.Phase != CombatPhase.Defending && battle.Phase != CombatPhase.Feedback)
                return;

            if (battle.CurrentAttack.Grab)
            {
                ShowGrab(battle);
                return;
            }
            float impact = (float)battle.CurrentAttack.ImpactSeconds;
            float offset = (float)battle.SweepElapsedSeconds - impact;
            var move = battle.CurrentAttack;
            bool dive = move.Directional && (move.Required == Defence.Up || move.Required == Defence.Down);
            bool low = move.Required == Defence.Jump || (move.WheelParry && move.Name == "Low cleave");
            if (move.Directional && battle.Note > 0 && offset < 0)
            {
                // Stay close between strikes instead of snapping back to the start of a lunge.
                float t = Mathf.Clamp01(1 + offset / (float)move.BeatSeconds);
                float recoil = Mathf.Sin(t * Mathf.PI);
                transform.position = homePosition + new Vector3(-2.65f + .65f * recoil, dive ? .38f * recoil : 0);
                Art.sprite = strike[Mathf.RoundToInt((strike.Length - 1) * (.55f - .5f * recoil))];
                return;
            }
            float windUp = Mathf.Min(dive ? .6f : .42f, impact);
            float phase = offset / (offset < 0 ? windUp : 0.3f);
            if (Mathf.Abs(phase) >= 1)
                return;

            float reach = Mathf.SmoothStep(1, 0, Mathf.Abs(phase));
            if (run == null) LoadMovement();
            float lift = dive ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase + 1)) * 1.05f :
                low ? -.24f * reach : 0;
            float distance = move.Directional ? 2.65f : low ? 2.48f : 2.25f;
            transform.position = homePosition + new Vector3(-distance * reach, lift);

            // Finish the approach before contact so the strike lands on the input beat.
            if ((low || move.Directional) && phase < -.18f)
            {
                var approach = dive ? leap : run;
                Art.sprite = approach[(int)((phase + 1) / .82f * approach.Length) % approach.Length];
            }
            else
            {
                float start = low || move.Directional ? -.18f : -1;
                float t = phase < 0 ? Mathf.InverseLerp(start, 0, phase) * .55f : .55f + phase * .45f;
                Art.sprite = strike[Mathf.Min((int)(t * strike.Length), strike.Length - 1)];
            }
        }

        private void ShowGrab(CombatSession battle)
        {
            float time = (float)battle.SweepElapsedSeconds;
            bool holding = battle.Phase == CombatPhase.Defending;
            float reach = holding ? Mathf.SmoothStep(0, 1, time / .18f) :
                Mathf.SmoothStep(1, 0, (time - battle.CurrentAttack.TravelSeconds) / .26f);
            if (reach <= 0) return;
            float struggle = holding ? .045f * Mathf.Sin(time * 38) : 0;
            float resistance = (float)battle.Taps / battle.CurrentAttack.RequiredTaps;
            transform.position = homePosition + Vector3.left * reach * (3.05f - .32f * resistance + struggle);
            int grip = strike.Length / 2 + battle.Taps % 2;
            Art.sprite = strike[Mathf.Min((int)(reach * grip), strike.Length - 1)];
        }

        public IEnumerator Escape()
        {
            enabled = false;
            if (run == null) LoadMovement();
            Art.flipX = false;
            var origin = transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime / .85f)
            {
                Art.sprite = run[(int)(t * 14) % run.Length];
                transform.position = origin + Vector3.right * (t * 5);
                Art.color = new Color(1, 1, 1, 1 - t * t);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        public IEnumerator Fall()
        {
            if (Archmage) Archmage.enabled = false;
            enabled = false;
            transform.position = homePosition;
            if (count)
            {
                yield return count.Collapse();
                gameObject.SetActive(false);
                yield break;
            }
            foreach (var frame in death)
            {
                Art.sprite = frame;
                yield return new WaitForSeconds(Archmage || settings.EnemyName == GeneralTitle ? .22f : .09f);
            }
            gameObject.SetActive(false);
        }
    }
}
