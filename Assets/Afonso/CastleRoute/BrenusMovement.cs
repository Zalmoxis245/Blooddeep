using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDeep.Afonso
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BrenusMovement : MonoBehaviour
    {
        [SerializeField] private Camera followCamera;
        [SerializeField] private TextAsset walkable;
        [SerializeField, Min(0.1f)] private float speed = 5.1f;
        private string[] rows;
        private SpriteRenderer art;
        private Vector2? destination;
        private const float Radius = 0.28f;

        private void Awake()
        {
            art = GetComponent<SpriteRenderer>();
            rows = walkable.text.TrimEnd().Replace("\r", "").Split('\n');
            Follow();
        }

        private bool Open(float x, float y)
        {
            int col = Mathf.FloorToInt(x);
            int row = Mathf.FloorToInt(rows.Length * 0.5f - y);
            return row >= 0 && row < rows.Length && col >= 0 &&
                   col < rows[row].Length && rows[row][col] == '.';
        }

        private bool Fits(Vector2 p)
        {
            return Open(p.x - Radius, p.y - Radius) && Open(p.x + Radius, p.y - Radius)
                && Open(p.x - Radius, p.y + Radius) && Open(p.x + Radius, p.y + Radius);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            Vector2 input = Gamepad.current?.leftStick.ReadValue() ?? Vector2.zero;
            if (kb != null)
            {
                input.x += (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                input.y += (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetGoal(mouse.position.ReadValue());

            Vector2 p = transform.position;
            float step = Mathf.Min(0.25f, speed * Time.deltaTime);
            Vector2 delta = Vector2.zero;
            if (input.sqrMagnitude > 0.01f)
            {
                destination = null;
                delta = Vector2.ClampMagnitude(input, 1) * step;
            }
            else if (destination.HasValue)
                delta = Vector2.ClampMagnitude(destination.Value - p, step);

            Vector2 next = p;
            if (Fits(next + Vector2.right * delta.x)) next.x += delta.x;
            if (Fits(next + Vector2.up * delta.y)) next.y += delta.y;
            if (next == p || (destination.HasValue && (destination.Value - next).sqrMagnitude < .0025f))
                destination = null;
            if (next.x != p.x) art.flipX = next.x < p.x;
            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }

        private void SetGoal(Vector2 screen)
        {
            Vector2 goal = followCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -followCamera.transform.position.z));
            if (Fits(goal)) destination = goal;
        }

        private void OnGUI()
        {
            // Also accept editor clicks delivered through the Game view.
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                Vector2 m = Event.current.mousePosition;
                SetGoal(new Vector2(m.x, Screen.height - m.y));
            }
        }

        private void LateUpdate() => Follow();
        private void Follow()
        {
            float width = rows[0].Length;
            var p = transform.position;
            float halfHeight = Mathf.Max(6.7f, 9f / followCamera.aspect);
            float halfWidth = Mathf.Min(width / 2, halfHeight * followCamera.aspect);
            followCamera.orthographicSize = halfHeight;
            followCamera.transform.position = new Vector3(
                Mathf.Clamp(p.x + 2.6f, halfWidth, width - halfWidth), p.y * .58f, -10);
        }
    }
}
