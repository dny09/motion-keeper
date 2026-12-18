using UnityEngine;

namespace MotionKeeper3D
{
    // Drawing and hit testing use the same safe-area coordinates, with Y down.
    internal readonly struct TouchLayout
    {
        public readonly float scale, width, height;
        public readonly Vector2 origin;
        public TouchLayout(Rect safe)
        {
            scale = Mathf.Max(.001f, Mathf.Min(safe.width / 1000f, safe.height / 600f));
            width = safe.width / scale;
            height = safe.height / scale;
            origin = new Vector2(safe.x, Screen.height - safe.yMax);
        }
        public Vector2 Position(Touch finger) =>
            (new Vector2(finger.position.x, Screen.height - finger.position.y) - origin) / scale;

        public Rect Practice => new Rect(16, 12, 128, 56);
        public Rect Duel => new Rect(150, 12, 128, 56);
        public Rect Camera => new Rect(width - 364, 12, 154, 56);
        public Rect Minus => new Rect(width - 200, 12, 58, 56);
        public Rect Plus => new Rect(width - 74, 12, 58, 56);
        public Rect Aim(int i) => new Rect(18 + i % 3 * 60, 112 + i / 3 * 56, 60, 56);
        public Rect Style(int i) => new Rect(width - 202, 86 + i * 60, 186, 55);
        public Vector2 Stick => new Vector2(144, height - 138);
        public Vector2 Shot => new Vector2(width - 121, height - 119);
        public const float ShotRadius = 87;

        public static void Round(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, radius);
        }
        public static void Disc(Vector2 center, float radius, Color color)
        {
            Round(new Rect(center.x-radius,center.y-radius,2*radius,2*radius),color,radius);
        }
    }

    internal sealed class TouchJoystick
    {
        const float Travel = 76;
        const float DeadZone = 9;
        int fingerId = -1;
        Vector2 axis;
        public Vector3 Movement => new Vector3(axis.x, 0, -axis.y);

        public void Read(TouchLayout layout)
        {
            axis = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch finger = Input.GetTouch(i);
                if (finger.phase == TouchPhase.Ended || finger.phase == TouchPhase.Canceled) continue;
                Vector2 delta = layout.Position(finger) - layout.Stick;
                if (fingerId == -1 && finger.phase == TouchPhase.Began && delta.magnitude <= 126)
                    fingerId = finger.fingerId;
                if (finger.fingerId != fingerId) continue;
                // Keep tracking outside the ring, even when another finger shoots.
                axis = delta.normalized * Mathf.InverseLerp(DeadZone, Travel, delta.magnitude);
                return;
            }
            fingerId = -1;
        }

        public void Draw(Vector2 center, Color lime)
        {
            Color glass = new Color(.02f,.09f,.12f,.55f);
            Color edge = new Color(1,1,1,.46f);
            TouchLayout.Disc(center,109,edge);
            TouchLayout.Disc(center,106,new Color(.02f,.09f,.12f,.86f));
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = i % 2 == 0 ? Vector2.right : Vector2.up;
                TouchLayout.Disc(center + dir * (i < 2 ? 87 : -87),5,edge);
            }
            Vector2 thumb = center + axis * Travel;
            TouchLayout.Disc(thumb + Vector2.up * 5,44,glass);
            TouchLayout.Disc(thumb,42,fingerId == -1 ? Color.white : lime);
            TouchLayout.Disc(thumb,34,glass);
        }
    }
}
