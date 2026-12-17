using BloodDeep.Afonso;
using Blooddeep.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blooddeep.Editor
{
    [InitializeOnLoad]
    internal static class DepthEnemyPreview
    {
        const string Menu = "Tools/Blooddeep/Frame Dungeon Enemies";

        static DepthEnemyPreview() => SceneView.duringSceneGui += Draw;

        [MenuItem(Menu, true)]
        static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            PrefabStageUtility.GetCurrentPrefabStage() == null &&
            SceneManager.GetActiveScene().path == DepthJourney.Path;

        [MenuItem(Menu)]
        static void Frame()
        {
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.in2DMode = true;
            view.Frame(new Bounds(new Vector3(54, 0, 0), new Vector3(50, 36, 1)), false);
            view.Focus();
        }

        static void Draw(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || !Available()) return;

            Handles.BeginGUI();
            try
            {
                // These two guards only exist after DepthGuards.Populate runs in Play mode.
                Preview("Veiled Bride", DepthGuards.BridePosition, "xxg_6");
                Preview("Crimson Matron", DepthGuards.MatronPosition, "xxg_8");
                foreach (var guard in Object.FindObjectsByType<CastleMonster>(FindObjectsSortMode.None))
                    if (guard.gameObject.scene.path == DepthJourney.Path)
                        Label(guard.Settings.EnemyName, guard.transform.position);
            }
            finally { Handles.EndGUI(); }
        }

        static void Preview(string name, Vector3 position, string sheet)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"Assets/Abhijeet/Enemies/Resources/{sheet}.png");
            if (!texture) return;

            // First idle cell, mirrored around the same pivot as CastleMonster.Clip.
            const float size = 256 * 1.7f / 100;
            var top = HandleUtility.WorldToGUIPoint(position + new Vector3(-.50586f, .66992f) * size);
            var bottom = HandleUtility.WorldToGUIPoint(position + new Vector3(.49414f, -.33008f) * size);
            var uv = new Rect(.25f, 1 - 256f / texture.height, -.25f, 256f / texture.height);
            GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(top.x, top.y, bottom.x, bottom.y), texture, uv);
            Label(name, position);
        }

        static void Label(string name, Vector3 position)
        {
            var p = HandleUtility.WorldToGUIPoint(position + Vector3.up * 2.25f);
            float width = Mathf.Max(132, EditorStyles.boldLabel.CalcSize(new GUIContent(name)).x + 12);
            var rect = new Rect(p.x - width / 2, p.y - 21, width, 19);
            EditorGUI.DrawRect(rect, new Color32(23, 13, 23, 225));
            var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = new Color32(255, 211, 136, 255);
            GUI.Label(rect, name, style);
        }
    }
}
