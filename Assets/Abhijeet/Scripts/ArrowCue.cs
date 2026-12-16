using UnityEngine;
using UnityEngine.UI;

namespace Blooddeep.Combat
{
    // Scroll the whole phrase on the same clock used for judging each key.
    public sealed class ArrowCue : MaskableGraphic
    {
        static readonly Color32 Ink = new(23, 13, 23, 255);
        static readonly Color32 Bronze = new(156, 101, 59, 255);
        static readonly Color32 Gold = new(255, 203, 99, 255);
        static readonly Color32 Ivory = new(255, 247, 207, 255);
        static readonly Color32 Blood = new(181, 41, 58, 255);
        const float Target = -224;
        const float Speed = 410;
        CombatSession session;

        public void Display(CombatSession battle)
        {
            session = battle;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (session == null || !session.CurrentAttack.Directional) return;
            var attack = session.CurrentAttack;
            float remaining = (float)(attack.ImpactSeconds - session.SweepElapsedSeconds);
            float halfWindow = attack.ZoneWidth * attack.TravelSeconds * .5f;
            bool open = Mathf.Abs(remaining) <= halfWindow;
            bool ended = session.Phase == CombatPhase.Feedback;
            bool missed = ended && session.Result == DefenceResult.Miss;
            Color32 rim = missed ? Blood : open || ended ? Ivory : Gold;

            Box(mesh, 0, 0, 600, 6, Bronze);
            Box(mesh, 0, 0, 600, 2, Ink);
            for (int x = -300; x <= 300; x += 40)
                Box(mesh, x, 0, 2, 10, Bronze);
            for (int side = -1; side <= 1; side += 2)
                Box(mesh, side * 300, 0, 10, 10, Gold, 45);

            float width = halfWindow * Speed * 2;
            Box(mesh, Target, 0, width, 46, rim);
            Box(mesh, Target, 0, width - 5, 40, open ? Bronze : Ink);
            Box(mesh, Target, 0, 4, 50, rim);
            for (int i = session.Note; i < attack.ArrowCount; i++)
            {
                bool current = i == session.Note;
                if (ended && !current) break;
                float x = ended ? Target : Target + Speed *
                    (remaining + (i - session.Note) * (float)attack.BeatSeconds);
                bool lit = current && (open || ended) && !missed;
                Box(mesh, x, 0, 32, 32, current ? rim : Bronze, 45);
                Box(mesh, x, 0, 28, 28, lit ? Gold : Blood, 45);
                Arrow(mesh, x, lit ? Ink : Ivory, session.ArrowAt(i));
            }
        }

        void Arrow(VertexHelper mesh, float x, Color32 tint, Defence direction)
        {
            float angle = direction switch { Defence.Left => 90, Defence.Right => -90,
                Defence.Down => 180, _ => 0 };
            var rotation = Quaternion.Euler(0, 0, angle);
            for (int side = -1; side <= 1; side += 2)
            {
                var offset = rotation * new Vector3(side * 5, 4);
                Box(mesh, x + offset.x, offset.y, 16, 5, tint, angle - side * 45);
            }
            var stem = rotation * new Vector3(0, -2);
            Box(mesh, x + stem.x, stem.y, 5, 18, tint, angle);
        }

        static void Box(VertexHelper mesh, float x, float y, float w, float h, Color32 tint, float angle = 0)
        {
            int index = mesh.currentVertCount;
            var center = new Vector3(x, y);
            var rotation = Quaternion.Euler(0, 0, angle);
            var right = rotation * Vector3.right * (w * .5f);
            var up = rotation * Vector3.up * (h * .5f);
            mesh.AddVert(center - right - up, tint, Vector2.zero);
            mesh.AddVert(center - right + up, tint, Vector2.zero);
            mesh.AddVert(center + right + up, tint, Vector2.zero);
            mesh.AddVert(center + right - up, tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
