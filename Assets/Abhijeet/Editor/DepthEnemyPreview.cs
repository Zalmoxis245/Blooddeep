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
        static bool Court => SceneManager.GetActiveScene().path == DepthJourney.CourtPath;

        static DepthEnemyPreview() => SceneView.duringSceneGui += Draw;

        [MenuItem(Menu, true)]
        static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            PrefabStageUtility.GetCurrentPrefabStage() == null &&
            (SceneManager.GetActiveScene().path == DepthJourney.Path || Court);

        [MenuItem(Menu)]
        static void Frame()
        {
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.in2DMode = true;
            var bounds = Court
                ? new Bounds(new Vector3(94, 8, 0), new Vector3(22, 26, 1))
                : new Bounds(new Vector3(54, 0, 0), new Vector3(50, 36, 1));
            foreach (var guard in Object.FindObjectsByType<CastleMonster>(FindObjectsSortMode.None))
                if (guard.gameObject.scene == SceneManager.GetActiveScene())
                    bounds.Encapsulate(new Bounds(guard.transform.position, new Vector3(18, 10, 1)));
            view.Frame(bounds, false);
            view.Focus();
        }

        static void Draw(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || !Available()) return;

            Handles.BeginGUI();
            try
            {
                if (Court)
                {
                    Preview(BloodArchmage.Title, BloodArchmage.Position, BloodArchmage.Sheet);
                    // CrimsonCourt.Ambush spawns the hand at the player's position inside this region.
                    Ambush("Blood hands", 105, 9.35f, 120, 19);
                    Ambush("Sleeper", 117.5f, -5, 123, 5);
                }
                else
                {
                    Preview("Veiled Bride", DepthGuards.BridePosition, "xxg_6");
                    Preview("Crimson Matron", DepthGuards.MatronPosition, "xxg_8");
                }
                foreach (var guard in Object.FindObjectsByType<CastleMonster>(FindObjectsSortMode.None))
                    if (guard.gameObject.scene == SceneManager.GetActiveScene())
                        Label(PreviewName(guard), guard.transform.position);
            }
            finally { Handles.EndGUI(); }
        }

        static string PreviewName(CastleMonster guard)
        {
            if (!Court) return guard.Settings.EnemyName;
            // Match the names assigned at runtime by CrimsonCourt.Setup.
            var p = guard.transform.position;
            return p.x > 120 ? "Lord of Ash" : p.y > 8 ? CastleMonster.GeneralTitle : "Court Sentinel";
        }

        static void Ambush(string name, float left, float bottom, float right, float top)
        {
            var a = HandleUtility.WorldToGUIPoint(new Vector3(left, top));
            var b = HandleUtility.WorldToGUIPoint(new Vector3(right, bottom));
            var rect = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            EditorGUI.DrawRect(rect, new Color32(208, 48, 65, 40));
            var border = new Color32(255, 114, 107, 210);
            EditorGUI.DrawRect(new Rect(a.x, a.y, rect.width, 2), border);
            EditorGUI.DrawRect(new Rect(a.x, b.y-2, rect.width, 2), border);
            EditorGUI.DrawRect(new Rect(a.x, a.y, 2, rect.height), border);
            EditorGUI.DrawRect(new Rect(b.x-2, a.y, 2, rect.height), border);
            Label(name, new Vector3((left+right)*.5f, top-2.25f));
        }

        static void Preview(string name, Vector3 position, string sheet)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"Assets/Abhijeet/Enemies/Resources/{sheet}.png");
            if (!texture) return;
            if (sheet == BloodArchmage.Sheet)
            {
                BloodArchmage.Frame(texture,0,out var cell,out var pivot,out float ppu);
                var sizeInWorld = cell.size * (BloodArchmage.Scale / ppu);
                var a = HandleUtility.WorldToGUIPoint(position + new Vector3(-pivot.x*sizeInWorld.x,(1-pivot.y)*sizeInWorld.y));
                var b = HandleUtility.WorldToGUIPoint(position + new Vector3((1-pivot.x)*sizeInWorld.x,-pivot.y*sizeInWorld.y));
                GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(a.x,a.y,b.x,b.y),texture,
                    new Rect(cell.position / texture.width,cell.size / texture.width));
                Label(name,position);
                return;
            }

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
