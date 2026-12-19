using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        Texture2D fileGags;

        // Each pair shares an origin. Only the overlay moves independently,
        // so a static frame after the punchline is the complete illustration.
        void FileGag(Rect stage, int fileIndex, float elapsed)
        {
            if (!Paint || fileIndex < 0 || fileIndex >= 10) return;
            if (!fileGags) fileGags = Resources.Load<Texture2D>("FileGags");
            if (!fileGags) return;

            float size = Min(stage.width, stage.height);
            float scale = size / 120;
            float t = Clamp01(elapsed);
            float enter = 1 - SmoothStep(0, 1, t / .36f);
            float bump = Sin(PI * Clamp01((t - .25f) / .28f));
            float drift = Sin(PI * Clamp01((t - .14f) / .83f));
            float lift = 0, offset = 0, angle = 0, alpha = 1;
            float x = 0, y = 0;
            switch (fileIndex)
            {
                case 0: // The final page lands on the stack.
                    lift = 12 * enter + 3 * bump;
                    angle = -5 * enter;
                    y = 2 * bump;
                    break;
                case 1: // Fan the prints apart.
                    angle = 17 * enter - 4 * bump;
                    offset = -5 * enter;
                    break;
                case 2: // Heart on the padlock.
                case 5: // Heart on the family photo.
                    alpha = 1 - enter;
                    lift = 5 * bump - 9 * enter;
                    angle = (fileIndex == 2 ? 1 : -1) * 5 * drift;
                    break;
                case 3: // Rising steam.
                    offset = 3 * Sin(2 * PI * t);
                    lift = -10 * enter + 3 * drift;
                    alpha = 1 - enter;
                    break;
                case 4: // A hard drive joins the groceries.
                    lift = 22 * enter + 5 * bump;
                    angle = -14 * enter;
                    y = 2 * bump;
                    break;
                case 6: // Shades slide down over the cat's eyes.
                    lift = 19 * enter + 3 * bump;
                    angle = -8 * enter;
                    break;
                case 7: // A tiny pit stop.
                    x = -10 * enter + 5 * bump;
                    y = 3 * Sin(4 * PI * t) * enter;
                    lift = -2 * bump;
                    break;
                case 8: // Preview the model above its wireframe base.
                    lift = 6 * drift;
                    angle = Sin(2 * PI * t) * 9;
                    break;
                case 9: // The clock shakes, the truck is still late.
                    angle = 13 * Sin(6 * PI * t) * (1 - t);
                    lift = 3 * bump;
                    break;
            }

            var at = stage.center + new Vector2(x, y) * scale;
            var dest = new Rect(at.x - size/2, at.y - size/2, size, size);
            DrawGagLayer(dest, fileIndex * 2);
            dest.position += new Vector2(offset, -lift) * scale;
            var matrix = GUI.matrix;
            var color = GUI.color;
            if (angle != 0) GUIUtility.RotateAroundPivot(angle, dest.center);
            if (alpha < 1) GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);
            DrawGagLayer(dest, fileIndex * 2 + 1);
            GUI.color = color;
            GUI.matrix = matrix;
        }

        void DrawGagLayer(Rect dest, int slot)
        {
            float x = (slot % 8) * 128 + 4;
            float y = (slot / 8) * 128 + 4;
            GUI.DrawTextureWithTexCoords(dest, fileGags,
                new Rect(x / 1024, 1 - (y + 120) / 512, 120f / 1024, 120f / 512));
        }
    }
}
