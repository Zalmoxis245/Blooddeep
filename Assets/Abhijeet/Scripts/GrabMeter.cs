using UnityEngine;
using UnityEngine.UI;

namespace Blooddeep.Combat
{
    public sealed class GrabMeter : MaskableGraphic
    {
        private int taps, count;
        private float remaining;

        public void Display(CombatSession battle)
        {
            taps = battle.Taps;
            count = battle.CurrentAttack.RequiredTaps;
            remaining = battle.Phase == CombatPhase.Ready ? 1 : 1 - (float)battle.Marker;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var gold = new Color32(255, 201, 104, 255);
            var bronze = new Color32(152, 97, 62, 255);
            var ink = new Color32(26, 12, 23, 255);
            float step = 560f / count;
            for (int i = 0; i < count; i++)
            {
                float x = (i + .5f) * step - 280;
                Bar(mesh, x, 6, step - 6, 24, i < taps ? gold : bronze);
                Bar(mesh, x, 6, step - 10, 20, i < taps ? new Color32(235, 140, 52, 255) : ink);
            }
            Bar(mesh, 0, -15, 560, 10, ink);
            Bar(mesh, -280 + remaining * 280, -15, remaining * 560, 7, new Color32(224, 51, 71, 255));
        }

        private static void Bar(VertexHelper mesh, float x, float y, float w, float h, Color32 tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x-w/2, y-h/2), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x-w/2, y+h/2), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x+w/2, y+h/2), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x+w/2, y-h/2), tint, Vector2.zero);
            mesh.AddTriangle(i, i+1, i+2);
            mesh.AddTriangle(i, i+2, i+3);
        }
    }
}
