using UnityEngine;

namespace Blooddeep.Combat
{
    [RequireComponent(typeof(CombatManager))]
    public sealed class CombatAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip battleTheme;
        [SerializeField] private AudioClip parry;
        [SerializeField] private AudioClip perfectParry;
        [SerializeField] private AudioClip jump;
        [SerializeField] private AudioClip landing;
        [SerializeField, Range(0, 1)] private float musicVolume = 0.22f;
        [SerializeField, Range(0, 1)] private float effectsVolume = 0.85f;

        private CombatManager combat;
        private AudioSource music;
        private AudioSource effects;

        private void Awake()
        {
            combat = GetComponent<CombatManager>();
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.clip = battleTheme;
            music.loop = true;
            music.volume = 0;
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
        }

        // Keep fading while the manager hands the camera back to exploration.
        private void LateUpdate()
        {
            bool active = combat.isActiveAndEnabled && combat.Battle != null && !combat.Battle.Finished;
            float target = active ? musicVolume : 0;
            if (target > 0 && !music.isPlaying && music.clip)
                music.Play();
            music.volume = Mathf.MoveTowards(music.volume, target, Time.deltaTime * 0.5f);
            if (music.volume == 0 && music.isPlaying)
                music.Stop();
        }

        public void React(Defence input, DefenceResult result)
        {
            if (input != Defence.Parry || result == DefenceResult.Miss)
            {
                // Skip the quiet lead-in so the rush peaks during takeoff.
                effects.clip = jump;
                effects.time = 0.12f;
                effects.pitch = input != Defence.Parry ? 1.55f : 2f;
                effects.volume = effectsVolume * (input != Defence.Parry ? 0.85f : 0.45f);
                effects.Play();
                return;
            }

            bool perfect = result == DefenceResult.Perfect;
            effects.pitch = 1;
            effects.volume = effectsVolume;
            effects.PlayOneShot(perfect ? perfectParry : parry, perfect ? 0.52f : 1f);
        }

        public void Land()
        {
            effects.Stop();
            effects.pitch = 1;
            effects.volume = effectsVolume;
            effects.PlayOneShot(landing, 0.56f);
        }

        private void OnDisable()
        {
            music.Stop();
            music.volume = 0;
            effects.Stop();
        }
    }
}
