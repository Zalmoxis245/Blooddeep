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

        private void Awake()
        {
            Art = GetComponent<SpriteRenderer>();
            homePosition = transform.position;
        }

        private void Update()
        {
            Art.sprite = idle[(int)(Time.time * 6) % idle.Length];
        }

        public void ShowAttack(CombatSession battle)
        {
            // Follow the same clock as the marker, including the randomly placed target.
            transform.position = homePosition;
            if (battle.Phase != CombatPhase.Defending && battle.Phase != CombatPhase.Feedback)
                return;

            float impact = (float)battle.CurrentAttack.ImpactSeconds;
            float offset = (float)battle.SweepElapsedSeconds - impact;
            float windUp = Mathf.Min(0.3f, impact);
            float phase = offset / (offset < 0 ? windUp : 0.3f);
            if (Mathf.Abs(phase) >= 1)
                return;

            float reach = Mathf.SmoothStep(1, 0, Mathf.Abs(phase));
            transform.position = homePosition + Vector3.left * (2.25f * reach);
            int frame = (int)((phase + 1) * 0.5f * strike.Length);
            Art.sprite = strike[Mathf.Min(frame, strike.Length - 1)];
        }

        public IEnumerator Fall()
        {
            enabled = false;
            transform.position = homePosition;
            foreach (var frame in death)
            {
                Art.sprite = frame;
                yield return new WaitForSeconds(0.09f);
            }
            gameObject.SetActive(false);
        }
    }
}
