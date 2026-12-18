using BloodDeep.Afonso;
using Blooddeep.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blooddeep.Editor
{
    [InitializeOnLoad]
    internal static class FinalBossTest
    {
        const string Menu = "Tools/Blooddeep/Test Final Boss";
        const string Previous = "Blooddeep.BossTest.PreviousScene";

        static FinalBossTest() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem(Menu, true)]
        static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(Menu)]
        static void Launch()
        {
            var court = AssetDatabase.LoadAssetAtPath<SceneAsset>(DepthJourney.CourtPath);
            if (!court) { Debug.LogError("Crimson Court scene missing."); return; }
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = court;
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode && state != PlayModeStateChange.EnteredEditMode) return;
            string path = SessionState.GetString(Previous, "-");
            if (path == "-") return;
            SessionState.EraseString(Previous);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null :
                AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.update += StartFight;
        }

        static void StartFight()
        {
            // Court setup assigns the forms and inventory in Start, including in skip-fights mode.
            if (EditorApplication.isPlaying && Time.frameCount < 2) return;
            EditorApplication.update -= StartFight;
            if (!EditorApplication.isPlaying || !DepthJourney.Court) return;
            var rooms = Object.FindFirstObjectByType<DepthRooms>();
            var guards = Object.FindObjectsByType<CastleMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var boss = System.Array.Find(guards, g => g.Settings.HybridStart > 0);
            if (!rooms || !boss) { Debug.LogError("Could not locate the final encounter."); return; }
            foreach (var guard in guards) guard.gameObject.SetActive(guard == boss);
            rooms.GetComponent<DepthJourney>().BossPractice = true;
            rooms.GetComponent<DepthSupplies>().garlic = 5;
            rooms.transform.position = boss.transform.position + Vector3.left * 3.6f;
            // Let the normal proximity trigger start the encounter.
        }
    }
}
