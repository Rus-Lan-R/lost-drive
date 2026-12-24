using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class PlacementPan
    {
        // Scaled HUD coordinates. The useful vertical edges are the two cards,
        // including on a phone where they cover almost the whole width.
        public const float Top = 208, Bottom = 145;

        public static Vector2 Edge(Vector2 ui, float w, float h, float top=Top, float bottom=Bottom)
        {
            float Ramp(float distance, float band) => SmoothStep(1, 0, (distance-5)/band);
            float side = Min(190, w*.27f), vertical = Min(120, (h-top-bottom)*.25f);
            var input = new Vector2(Ramp(w-ui.x,side)-Ramp(ui.x,side),
                                    Ramp(ui.y-top,vertical)-Ramp(h-bottom-ui.y,vertical));
            return Vector2.ClampMagnitude(input,1);
        }

        // Limit the projected deck, not the raw pointer driving the scroll.
        // Reserve space for the intake arm and for a lengthwise section.
        public static Vector2 DeckPoint(Vector2 target, float w, float h, float unitsPerMetre, float rise)
        {
            float insetX = Min(w*.26f, 3.45f*unitsPerMetre);
            float insetY = Min((h-Top-Bottom)*.25f, 2.3f*unitsPerMetre);
            return new Vector2(Clamp(target.x,insetX,w-insetX),
                               Clamp(target.y,Top+insetY+rise,h-Bottom-insetY+rise));
        }

        public static Vector2 Constrain(Vector2 point, int north = Game.OriginalNorth) =>
            new Vector2(Clamp(point.x,-46,46),Clamp(point.y,north,24));
    }
}
