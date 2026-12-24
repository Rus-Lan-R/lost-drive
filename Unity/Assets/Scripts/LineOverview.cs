using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class LineOverview
    {
        // Keep the full 180 m diagonal of an expanded yard within the 13–60 m picking range.
        public const float Pitch = 83;

        public static bool TryFit(Ground ground, BeltSection[] parts, float yaw, float w, float h,
                                  out Vector3 focus, out float size)
        {
            focus = Vector3.zero;
            size = 0;
            float free = h - PlacementPan.Top - PlacementPan.Bottom;
            if (parts == null || free <= 0 || w <= 0) return false;

            float s = Sin(yaw*Deg2Rad), c = Cos(yaw*Deg2Rad);
            var right = new Vector3(c,0,-s);
            var ahead = new Vector3(s,0,c);
            float flat = Sin(Pitch*Deg2Rad), rise = Cos(Pitch*Deg2Rad);
            float left = Infinity, bottom = Infinity, low = Infinity;
            float rightmost = -Infinity, top = -Infinity, high = -Infinity;
            foreach (var part in parts)
            {
                if (part == null) continue;
                // Project each oriented footprint before taking the union. A world
                // bounding box would zoom too far out for a diagonal line.
                float a = (Conveyor.Degrees(part.turns)-yaw)*Deg2Rad;
                float dx = Abs(Cos(a)), dz = Abs(Sin(a));
                float halfX = dx*Conveyor.HalfWidth + dz*Conveyor.HalfDepth;
                float halfZ = dz*Conveyor.HalfWidth + dx*Conveyor.HalfDepth;
                var p = part.At(ground.Get(part.x,part.z));
                float x = Vector3.Dot(p,right), z = Vector3.Dot(p,ahead);
                float rail = p.y + 1.2f + (part.raised ? Conveyor.Lift : 0);
                left = Min(left,x-halfX);
                rightmost = Max(rightmost,x+halfX);
                bottom = Min(bottom,(z-halfZ)*flat + p.y*rise);
                top = Max(top,(z+halfZ)*flat + rail*rise);
                low = Min(low,p.y);
                high = Max(high,rail);
            }
            if (left == Infinity) return false;

            float margin = Min(28,Min(w,free)*.1f);
            float width = (rightmost-left+1.2f)*h/(w-2*margin);
            float height = (top-bottom+1.2f)*h/(free-2*margin);
            size = Max(Max(5.5f,4*h/w),Max(width,height)*.5f);

            // The top card is taller. Move the camera up so the line appears
            // halfway between the cards, regardless of the current scale.
            float y = (low+high)*.5f;
            float up = (bottom+top)*.5f + size*(PlacementPan.Top-PlacementPan.Bottom)/h;
            focus = right*((left+rightmost)*.5f) + ahead*((up-y*rise)/flat) + Vector3.up*y;
            return true;
        }
    }

    public sealed partial class YardView
    {
        public void InspectLine(BeltSection[] parts, float w, float h)
        {
            if (!LineOverview.TryFit(g.ground,parts,angle,w,h,out var focus,out var size)) return;
            // Constrain the pan anchor only, so the first scroll cannot jump
            // when the framing offset puts the camera beyond the fence.
            var at = PlacementPan.Constrain(new Vector2(focus.x,-focus.z),g.North);
            center = new Vector3(at.x,focus.y,-at.y);
            var rot = Quaternion.Euler(LineOverview.Pitch,angle,0);
            cam.orthographicSize = size;
            cam.transform.SetPositionAndRotation(focus-rot*Vector3.forward*34,rot);
            Pieces();
        }
    }
}
