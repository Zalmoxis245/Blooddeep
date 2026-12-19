using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static UnityEngine.Rendering.VolumeComponent;

namespace Blooddeep.Combat
{
    public sealed class CombatManager : MonoBehaviour
    {
        [SerializeField] private CombatSettings settings = new CombatSettings();
        [SerializeField] private bool allowRematch = true;
        [SerializeField] private CombatStage stage = new CombatStage();
        public CombatStage Stage => stage;

        public CombatSession Battle { get; private set; }
        public float StrikeSpeed {get;set;} = 1f; public bool IsAttacking => motion != null && motion.Attacking;
        public int currentSceneIndex;
        public event Action<CombatSession> BattleEnded;
        public event Action<AttackPattern> SweepStarted;

        [SerializeField] private CombatHud hud = null;
        private InputAction defence;
        private InputAction resist;
        private int pendingTaps;
        private Defence? pendingKey;
        private double pressedAt;
        private double lastUpdate;
        private bool focused = true;
        private bool potionSelected;
        private string notice;
        private int? initialHealth;
        private PlayerCombatMotion motion;
        private CombatAudio sounds;
        private BloodDeep.Afonso.DepthJourney level;

        private void Awake()
        {
            sounds = GetComponent<CombatAudio>();
            defence = new InputAction("React", InputActionType.PassThrough);
            defence.AddBinding("<Keyboard>/e");
            defence.AddBinding("<Keyboard>/q");
            foreach (var key in "wasd")
                defence.AddBinding($"<Keyboard>/{key}");
            defence.performed += RecordPress;
            resist = new InputAction("Break grip", InputActionType.Button, "<Keyboard>/space");
            resist.performed += _ =>
            {
                if (focused && Time.timeScale > 0 && Battle?.Phase == CombatPhase.Defending &&
                    Battle.CurrentAttack.Grab) pendingTaps++;
            };
        }

        private void OnEnable()
        {
            if (!hud)
            {
                Debug.LogError("Assign the Canvas's CombatHud to CombatManager.", this);
                enabled = false;
                return;
            }
            lastUpdate = InputState.currentTime;
            defence.Enable();
            resist.Enable();
            hud.gameObject.SetActive(true);
            if (Battle != null)
                hud.Render(Battle, potionSelected, notice, allowRematch);
        }

        private void Start()
        {
            if (Battle != null)
                return;
            try
            {
                BeginBattle(settings);
            }
            catch (ArgumentException error)
            {
                Debug.LogError(error.Message, this);
                enabled = false;
            }
        }

        public void BeginBattle(CombatSettings encounter, int? startingHealth = null)
        {
            Battle = new CombatSession(encounter, startingHealth);
            level = stage.Player ? stage.Player.GetComponent<BloodDeep.Afonso.DepthJourney>() : null;
            if (level && (level.BossPractice || encounter.Pursuit)) level = null;
            motion?.Reset();
            settings = encounter;
            Battle.SweepStarted += attack => SweepStarted?.Invoke(attack);
            initialHealth = startingHealth;
            potionSelected = false;
            pendingKey = null;
            notice = null;
            pendingTaps = 0;
            lastUpdate = InputState.currentTime;
            hud?.Render(Battle, potionSelected, notice, allowRematch);
        }

        private void RecordPress(InputAction.CallbackContext context)
        {
            if (!focused || Time.timeScale <= 0 || Battle?.Phase != CombatPhase.Defending || Battle.Form == 3 ||
                Battle.CurrentAttack.Grab || Battle.CurrentAttack.WheelParry || pendingKey.HasValue || !context.ReadValueAsButton())
                return;

            var keyboard = (Keyboard)context.control.device;
            var input = context.control == keyboard.eKey ? Defence.Parry :
                context.control == keyboard.qKey ? Defence.Jump :
                context.control == keyboard.wKey ? Defence.Up :
                context.control == keyboard.aKey ? Defence.Left :
                context.control == keyboard.sKey ? Defence.Down : Defence.Right;
            if (Battle.CurrentAttack.UsesLanes)
            {
                if (input != Defence.Left && input != Defence.Down && input != Defence.Right) return;
            }
            else if ((input >= Defence.Left) != Battle.CurrentAttack.Directional)
                return;
            pendingKey = input;
            pressedAt = context.time;
        }

        private void Update()
        {
            double now = InputState.currentTime;
            double previous = lastUpdate;
            lastUpdate = now;
            if (level && Battle.Phase == CombatPhase.Defeat)
            {
                currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
                datamanaged.Instance.TransportValue = currentSceneIndex;
                SceneManager.LoadScene(5);
                return;
            }
            if (!focused || Time.timeScale <= 0 || Battle == null)
            {
                pendingKey = null;
                pendingTaps = 0;
                return;
            }

            var keys = Keyboard.current;
            if (motion != null && motion.AdvanceDefence(Time.deltaTime))
                sounds?.Land();
            if (IsAttacking)
            {
                if (motion.AdvanceStrike(Time.deltaTime * StrikeSpeed))
                    DealDamage();
            }
            else if (Battle.Finished)
            {
                if (allowRematch && !Battle.Settings.Pursuit && keys != null && keys.rKey.wasPressedThisFrame)
                    BeginBattle(settings, initialHealth);
                return;
            }
            else if (Battle.Phase == CombatPhase.Finisher)
            {
                if (PrepareMotion()) motion.Begin(stage);
                else DealDamage();
            }
            else if (Battle.Phase == CombatPhase.PlayerTurn)
            {
                if (keys != null)
                    ReadMenu(keys);
            }
            else
            {
                // Use event time instead of rounding a press up to the next rendered frame.
                // Cap long stalls so a single hitch can't consume an entire defence.
                double seconds = Math.Clamp(now - previous, 0, 0.1);
                // Count press edges only. Holding the menu confirm key cannot clear a grab.
                int taps = pendingTaps;
                pendingTaps = 0;
                while (taps-- > 0 && Battle.Phase == CombatPhase.Defending && Battle.CurrentAttack.Grab)
                {
                    Battle.Resist();
                    if (Battle.Phase == CombatPhase.Feedback)
                    {
                        sounds?.React(Defence.Parry, Battle.Result);
                        if (PrepareMotion()) motion.Begin(stage, Defence.Left, Battle.Result);
                    }
                    else sounds?.Land();
                }
                if (pendingKey.HasValue)
                {
                    double beforePress = Math.Clamp(pressedAt - previous, 0, seconds);
                    Battle.Advance(beforePress * Time.timeScale);
                    if (Battle.Phase == CombatPhase.Defending)
                    {
                        var input = pendingKey.Value;
                        Battle.React(input);
                        sounds?.React(input, Battle.Result);
                        if (!Battle.CurrentAttack.UsesLanes && PrepareMotion())
                            motion.Begin(stage, input, Battle.Result);
                    }
                    pendingKey = null;
                    seconds -= beforePress;
                }
                bool wheel = Battle.CurrentAttack.WheelParry &&
                    (Battle.Phase == CombatPhase.Ready || Battle.Phase == CombatPhase.Defending);
                if (wheel && Mouse.current != null)
                {
                    float steps = Mouse.current.scroll.y.ReadValue();
                    if (Math.Abs(steps) >= 120) steps /= 120;
                    Battle.Scroll(steps);
                }
                int previousHit = Battle.Note;
                Battle.Advance(seconds * Time.timeScale);
                if (Battle.Form == 3 && Battle.Phase == CombatPhase.Defending &&
                    Mouse.current is Mouse mouse && mouse.leftButton.wasPressedThisFrame &&
                    Battle.StrikeSeal(hud.InSeal(mouse.position.ReadValue(), Battle.Note)))
                    sounds?.React(Defence.Parry, DefenceResult.Perfect);
                if (wheel && (Battle.Note != previousHit || Battle.Phase == CombatPhase.Feedback || Battle.Phase == CombatPhase.Defeat))
                {
                    sounds?.React(Defence.Parry, Battle.Result);
                    if (PrepareMotion()) motion.Begin(stage, Defence.Parry, Battle.Result);
                }
                if (Battle.Phase != CombatPhase.Ready)
                    notice = null;
            }

            hud.Render(Battle, potionSelected, notice, allowRematch && !level, IsAttacking);
            if (Battle.Finished && !IsAttacking)
                BattleEnded?.Invoke(Battle);
        }

        private bool PrepareMotion()
        {
            if (!stage.Player || !stage.Player.sprite || !stage.Enemy || !stage.PlayerStride || !stage.PlayerSlash)
                return false;
            motion ??= new PlayerCombatMotion(stage, transform);
            return true;
        }

        private void ReadMenu(Keyboard keys)
        {
            if (keys.sKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame)
                potionSelected = true;
            if (keys.wKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)
                potionSelected = false;
            if (!keys.spaceKey.wasPressedThisFrame && !keys.enterKey.wasPressedThisFrame)
                return;

            if (potionSelected)
            {
                int hp = Battle.Health;
                if (!Battle.Heal())
                    return;
                notice = $"Potion restored {Battle.Health - hp} HP";
            }
            else if (PrepareMotion())
                motion.Begin(stage);
            else
                DealDamage();
            potionSelected = false;
        }

        private void DealDamage()
        {
            int hp = Battle.EnemyHealth;
            Battle.Attack();
            notice = $"You dealt {hp - Battle.EnemyHealth} damage";
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            pendingTaps = 0;
            focused = hasFocus;
            lastUpdate = InputState.currentTime;
            pendingKey = null;
        }

        private void OnDisable()
        {
            motion?.Reset();
            pendingKey = null;
            pendingTaps = 0;
            resist.Disable();
            defence.Disable();
            if (hud)
                hud.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            motion?.Dispose();
            resist.Dispose();
            defence.Dispose();
        }
    }
}
