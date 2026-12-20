using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Blooddeep
{
    [RequireComponent(typeof(VideoPlayer))]
    public sealed class StoryCutscene : MonoBehaviour
    {
        public const string ScenePath = "Assets/Abhijeet/StoryCutscene.unity";
        public const string CastlePath = "Assets/Afonso/CastleRoute/CastleRoute.unity";

        [SerializeField] VideoClip prelude, investigation, tailor, blacksmith, castle;
        [SerializeField] RawImage screen;
        [SerializeField] Button visitTailor, visitBlacksmith;

        enum Step { Prelude, Investigation, Choice, Visit, Castle, Leaving }
        Step step;
        VideoPlayer player;
        RenderTexture picture;
        Coroutine preparing;
        int clipStartFrame;

        void Start()
        {
            player = GetComponent<VideoPlayer>();
            // Keep the dialogue on Unity's audio mixer and decode the opening frames.
            player.skipOnDrop = false;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            var dialogue = gameObject.AddComponent<AudioSource>();
            dialogue.playOnAwake = false;
            player.SetTargetAudioSource(0, dialogue);
            picture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            picture.Create();
            Graphics.Blit(Texture2D.blackTexture, picture);
            screen.texture = picture;
            player.targetTexture = picture;
            player.prepareCompleted += Prepared;
            player.loopPointReached += Finished;
            player.errorReceived += Failed;
            visitTailor.onClick.AddListener(() => Visit(tailor));
            visitBlacksmith.onClick.AddListener(() => Visit(blacksmith));
            PlayClip(Step.Prelude, prelude);
        }

        void LateUpdate()
        {
            // Let the choice buttons handle input first. Never skip a newly selected clip.
            if (step == Step.Choice || step == Step.Leaving || Time.frameCount == clipStartFrame) return;
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                Finished(player);
        }

        void PlayClip(Step next, VideoClip clip)
        {
            step = next;
            clipStartFrame = Time.frameCount;
            player.Stop();
            player.clip = clip;
            if (!clip) { Failed(player, "Missing video clip"); return; }
            preparing = StartCoroutine(PrepareTimeout());
            player.Prepare();
        }

        IEnumerator PrepareTimeout()
        {
            yield return new WaitForSecondsRealtime(20);
            if (!player.isPrepared) Failed(player, "Video preparation timed out");
        }

        void Prepared(VideoPlayer source)
        {
            if (step == Step.Choice || step == Step.Leaving) return;
            if (preparing != null) StopCoroutine(preparing);
            preparing = null;
            source.Play();
            source.time = 0;
        }

        void Failed(VideoPlayer source, string reason)
        {
            if (step == Step.Choice || step == Step.Leaving) return;
            Debug.LogWarning($"Cutscene {step} skipped. {reason}", this);
            Finished(source);
        }

        void Finished(VideoPlayer source)
        {
            if (preparing != null) StopCoroutine(preparing);
            preparing = null;
            switch (step)
            {
                case Step.Prelude:
                    PlayClip(Step.Investigation, investigation);
                    break;
                case Step.Investigation:
                    // Keep the decoded frame on screen until the player chooses.
                    step = Step.Choice;
                    source.Pause();
                    visitTailor.gameObject.SetActive(true);
                    visitBlacksmith.gameObject.SetActive(true);
                    EventSystem.current.SetSelectedGameObject(visitTailor.gameObject);
                    break;
                case Step.Visit:
                    PlayClip(Step.Castle, castle);
                    break;
                case Step.Castle:
                    step = Step.Leaving;
                    source.Stop();
                    SceneManager.LoadSceneAsync(CastlePath);
                    break;
            }
        }

        void Visit(VideoClip clip)
        {
            if (step != Step.Choice) return;
            visitTailor.gameObject.SetActive(false);
            visitBlacksmith.gameObject.SetActive(false);
            PlayClip(Step.Visit, clip);
        }

        void OnDestroy()
        {
            if (player)
            {
                player.prepareCompleted -= Prepared;
                player.loopPointReached -= Finished;
                player.errorReceived -= Failed;
                player.targetTexture = null;
            }
            if (picture) { picture.Release(); Destroy(picture); }
        }
    }
}
