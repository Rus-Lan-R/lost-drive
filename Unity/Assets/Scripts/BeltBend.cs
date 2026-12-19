using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // One span from the middle of a section to the middle of the next.
    // Two tangent circular arcs handle both angled joints and sideways offsets.
    // All callers sample by horizontal distance, including on the return bend.
    public readonly struct BeltBend
    {
        readonly struct Arc
        {
            readonly Vector3 origin, tangent, side;
            readonly float radius;
            public readonly float length;

            public Arc(Vector3 start, Vector3 direction, Vector3 finish)
            {
                origin = start;
                tangent = direction;
                side = Vector3.Cross(direction, Vector3.up);
                Vector3 chord = finish - start;
                float lateral = Vector3.Dot(chord, side);
                if (Abs(lateral) < .0001f)
                {
                    radius = 0;
                    length = chord.magnitude;
                    return;
                }
                radius = chord.sqrMagnitude / (2 * lateral);
                length = 2 * radius * Atan2(lateral, Vector3.Dot(chord, direction));
            }

            public bool Tight => radius != 0 && Abs(radius) < Conveyor.HalfWidth;

            public Vector3 At(float distance, out Vector3 forward)
            {
                if (radius == 0 || distance <= 0)
                {
                    forward = tangent;
                    return origin + tangent * distance;
                }
                float angle = distance / radius;
                float s = Sin(angle), c = Cos(angle);
                forward = tangent * c + side * s;
                float half = Sin(angle * .5f);
                return origin + radius * (tangent * s + side * (2 * half * half));
            }
        }

        // Try an even split first. Off-centre manual placements may need
        // a shorter arc on one side to keep both radii wider than the rails.
        static readonly float[] Splits = { 1, 1, .5f, 2, .25f, 4, .125f, 8 };
        readonly Arc first, last;
        readonly float lead, tail, startY, endY;
        public float Length => lead + tail + first.length + last.length;

        public BeltBend(Vector3 start, Vector3 startDirection, Vector3 end, Vector3 endDirection)
        {
            startY = start.y;
            endY = end.y;
            start.y = end.y = 0;
            float angle = Clamp(Vector3.Dot(startDirection, endDirection), -1, 1);
            // Keep the deck straight over the supports. On offset parallel
            // returns, start both sides of the semicircle at the same depth.
            lead = tail = .74f;
            if (angle < -.9999f)
            {
                float offset = Vector3.Dot(end - start, startDirection);
                lead += Max(0, offset);
                tail += Max(0, -offset);
            }
            for (int attempt = 0; attempt < Splits.Length; attempt++)
            {
                if (attempt == 1) lead = tail = 0;
                float ratio = Splits[attempt];
                var a = start + startDirection * lead;
                var b = end - endDirection * tail;
                var span = b - a;
                float projection = Vector3.Dot(span, ratio * startDirection + endDirection);
                // Solve for the two tangent distances (ratio*d, d) whose
                // contact points share one tangent where the arcs meet.
                float denominator = projection + Sqrt(projection * projection +
                    2 * ratio * (1 - angle) * span.sqrMagnitude);
                if (denominator <= .0001f) continue;
                float d = span.sqrMagnitude / denominator;
                var join = a + (span + (startDirection - endDirection) * d) * (ratio / (1 + ratio));
                first = new Arc(a, startDirection, join);
                last = new Arc(b, -endDirection, join);
                if ((!first.Tight && !last.Tight) || attempt == Splits.Length - 1) return;
            }
            // Degenerate preview with coincident centres.
            first = new Arc(start, startDirection, start);
            last = new Arc(end, -endDirection, end);
        }

        // Leave a flatter crest over the walking lane. Deck, markings,
        // cargo and supports all use this same height profile.
        float HeightFraction(float t)
        {
            if (Abs(endY-startY) < 1) return t;
            return Clamp01((t - (startY>endY ? .18f : 0)) / .82f);
        }

        public float Grade(float t)
        {
            float u=HeightFraction(t);
            float run=Length*(Abs(endY-startY)<1 ? 1 : .82f);
            return 6*u*(1-u)*(endY-startY)/Max(.001f,run);
        }

        public Vector3 Point(float t, out Vector3 forward)
        {
            t = Clamp01(t);
            float distance = Length * t;
            Vector3 point;
            if (distance <= lead + first.length)
                point = first.At(distance - lead, out forward);
            else
            {
                point = last.At(Length - distance - tail, out forward);
                forward = -forward;
            }
            point.y = SmoothStep(startY, endY, HeightFraction(t));
            return point;
        }
    }
}
