using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        public static readonly Pos Bed = Catalog.bed;
        const float BedReach = 2.25f;
        public bool AtBed => Pos.Dist(p, Bed) < BedReach ||
            (Has("house") && Pos.Dist(p, spots["house"]) < 3.25f);
        public float HoursToMorning => hour < 7 ? 7 - hour : 31 - hour;

        public float Daylight
        {
            get
            {
                float h = hour;
                float t = Mathf.Clamp01(Mathf.Min(h - 5, 20 - h) * .5f);
                return t * t * (3 - 2 * t);
            }
        }
        public bool Night => Daylight < .15f;
        public bool LampOn => Has("torch") && !s.torchOff;
        public float BeamRange => (Has("beam") ? 12 : 7) + Bonus("torch");
        // Precompute the half-angle cosine for the shader and per-item visibility.
        static float WiderEdge(int rank) => Mathf.Cos(Mathf.Acos(.61f) + rank * 5 * Mathf.Deg2Rad);
        static readonly float[] wideEdges = { .61f, WiderEdge(1), WiderEdge(2), WiderEdge(3) };
        public float BeamEdge => Has("beam") ? wideEdges[Bonus("beam")] : .84f;
        public float BeamNear => Has("beam") ? 2.35f : 1.5f;
        public const float PorchRange = 4;
        public float FloodRange => 11 + 2 * Bonus("flood");
        public float TowerRange => 10 + 2 * Bonus("towers");
        public float PortableRange => 10 + 2 * Bonus("portable");

        public bool PlaceLamp()
        {
            if (!Has("portable")) return false;
            s.lamp = new Pos(p.x, p.z);
            s.lampPlaced = true;
            return true;
        }

        // A player stranded against an unseen obstacle can wait out the night.
        // Only using a bed restores strength. Equipment works during both.
        public bool WaitForDawn()
        {
            if (!Night || AtBed || Lit(p)) return false;
            float hours = HoursToMorning;
            int change = WorkDuringRest(hours);
            s.satiety = Mathf.Max(0, s.satiety - hours * 2);
            ReportRest(change, false);
            return true;
        }

        // World labels and outlines should only reveal objects the player can see.
        public bool Lit(Pos at)
        {
            if (!Night || Pos.Dist(at,Grocer)<5.5f) return true;
            if (LampOn)
            {
                float d = Pos.Dist(p, at);
                if (d < BeamNear || (d < BeamRange &&
                    (at.x-p.x)*Mathf.Sin(p.yaw)+(at.z-p.z)*Mathf.Cos(p.yaw) > d*BeamEdge)) return true;
            }
            if (Has("flood") && Pos.Dist(at, bin) < FloodRange) return true;
            if (Has("towers"))
            {
                float range = TowerRange;
                foreach (var pad in pads) if (Pos.Dist(at, pad) < range) return true;
            }
            if (s.lampPlaced && Has("portable") && Pos.Dist(at, s.lamp) < PortableRange) return true;
            return (Has("home") && Pos.Dist(at, spots["home"]) < PorchRange) ||
                (Has("house") && Pos.Dist(at, spots["house"]) < PorchRange);
        }
    }
}
