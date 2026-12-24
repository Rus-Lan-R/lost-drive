using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        // BikeMesh authors consecutive quads in one rigid joint's coordinates.
        // Keep these once and move the ray, so hover never bakes a skinned mesh.
        sealed class UnitSkin
        {
            public readonly SkinnedMeshRenderer renderer;
            readonly Vector3[] points;
            readonly List<(Transform joint, Bounds bounds, int first, int end)> parts = new();

            public UnitSkin(SkinnedMeshRenderer renderer)
            {
                this.renderer = renderer;
                var mesh = renderer.sharedMesh;
                points = mesh.vertices;
                var weights = mesh.boneWeights;
                var bones = renderer.bones;
                for (int i = 0; i < points.Length;)
                {
                    int first = i, index = weights[i].boneIndex0;
                    var bounds = new Bounds(points[i], Vector3.zero);
                    while (i < points.Length && weights[i].boneIndex0 == index)
                        bounds.Encapsulate(points[i++]);
                    if (bones[index].name != "Echo") // decorative radar waves
                        parts.Add((bones[index], bounds, first, i));
                }
            }

            public float Hit(Ray ray, float best)
            {
                foreach (var part in parts)
                {
                    var matrix = part.joint.worldToLocalMatrix;
                    var origin = matrix.MultiplyPoint3x4(ray.origin);
                    var dir = matrix.MultiplyVector(ray.direction);
                    if (dir.sqrMagnitude < 1e-12f ||
                        !part.bounds.IntersectRay(new Ray(origin, dir), out float distance) ||
                        distance > best*dir.magnitude) continue;
                    // Keep dir unnormalised for the triangles. The resulting
                    // distance is in world metres even on telescopic links.
                    for (int i = part.first; i < part.end; i += 4)
                    {
                        var a = points[i];
                        var c = points[i+2];
                        best = Triangle(origin, dir, a, points[i+1], c, best);
                        best = Triangle(origin, dir, a, c, points[i+3], best);
                    }
                }
                return best;
            }

            static float Triangle(Vector3 origin, Vector3 dir, Vector3 a, Vector3 b, Vector3 c, float best)
            {
                var ab = b-a;
                var ac = c-a;
                var p = Vector3.Cross(dir, ac);
                float det = Vector3.Dot(ab, p);
                if (Abs(det) < 1e-8f) return best;
                var delta = origin-a;
                float u = Vector3.Dot(delta, p)/det;
                if (u < 0 || u > 1) return best;
                var q = Vector3.Cross(delta, ab);
                float v = Vector3.Dot(dir, q)/det;
                if (v < 0 || u+v > 1) return best;
                float t = Vector3.Dot(ac, q)/det;
                return t > 0 && t < best ? t : best;
            }
        }

        readonly Dictionary<string, UnitSkin> unitSkins = new();
        readonly Pos unitLightPoint = new();
        ArmRig pickedArm;
        public int PickedArmSection => pickedArm == null || pickedArm.preview ? -1 : pickedArm.section;

        Transform UnitActor(string id)
        {
            if (!g.Has(id)) return null;
            if (id == "arm") return PickedArmSection < 0 ? null : pickedArm.mount;
            if (g.UnitPosition(id) == null) return null;
            return id switch {
                "digbot" => excavating?.Actor, "stacker" => stacking?.Actor,
                "spider" => walker?.Actor, "drone" => copter?.Actor,
                "sortbot" => sorterRig?.Actor, "piler" => pilerRig?.Actor,
                "radar" => surveying?.Actor,
                "robot" when buildings.TryGetValue(id, out var robot) => robot,
                _ => null
            };
        }

        public Vector3 UnitAnchor(string id)
        {
            var actor = UnitActor(id);
            if (!actor || !actor.gameObject.activeInHierarchy) return Vector3.zero;
            float height = id switch {
                "arm" => 2.85f, "drone" => .52f, "spider" => .83f,
                "sortbot" => .88f, "piler" => .78f,
                "radar" => 2.61f, "robot" => 1.71f, _ => 2.12f
            };
            return actor.position + Vector3.up*height;
        }

        // Imported models are GPU-only. Use each rigid part's oriented bounds
        // separately so the open space between the arm links remains clickable.
        static float RigidHit(MeshRenderer mesh, Ray ray, float best)
        {
            if (!mesh || !mesh.enabled || !mesh.gameObject.activeInHierarchy ||
                !mesh.bounds.IntersectRay(ray)) return best;
            var matrix = mesh.worldToLocalMatrix;
            var origin = matrix.MultiplyPoint3x4(ray.origin);
            var dir = matrix.MultiplyVector(ray.direction);
            if (dir.sqrMagnitude < 1e-12f ||
                !mesh.localBounds.IntersectRay(new Ray(origin, dir), out float distance)) return best;
            return Min(best, distance/dir.magnitude);
        }

        bool UnitVisible(Vector3 point, Ray ray)
        {
            unitLightPoint.x = point.x;
            unitLightPoint.z = -point.z;
            if (!g.Lit(unitLightPoint)) return false;
            // Same front slope test as Point, only after a potential hit.
            float depth = Vector3.Dot(point-ray.origin, ray.direction);
            for (float d = 13; d < depth-.05f; d += .5f)
            {
                var q = ray.GetPoint(d);
                if (q.y < g.ground.Get(q.x, -q.z)) return false;
            }
            return true;
        }

        public string PickUnit(Vector2 pixel, float paddingPixels = 0)
        {
            pickedArm = null;
            if (!cam || !cam.pixelRect.Contains(pixel)) return null;
            var ray = cam.ScreenPointToRay(pixel);
            string hit = null, nearby = null;
            float best = cam.farClipPlane, radius = paddingPixels + .4f*cam.pixelHeight/(2*cam.orthographicSize);
            float closest = radius*radius;
            int units = Game.ZoneUnits.Length;
            for (int i = 0; i < units + armRigs.Count; i++)
            {
                var rig = i < units ? null : armRigs[i - units];
                if (i >= units && (rig == null || rig.section < 0 || rig.preview)) continue;
                string id = rig == null ? Game.ZoneUnits[i] : "arm";
                var actor = rig == null ? UnitActor(id) : rig.mount;
                if (!actor || !actor.gameObject.activeInHierarchy) continue;
                float t = best;
                Vector3 center;
                if (rig != null)
                {
                    if (!rig.meshes[0].enabled) continue;
                    foreach (var part in rig.meshes) t = RigidHit(part, ray, t);
                    center = actor.position + Vector3.up*.52f;
                }
                else if (id == "robot")
                {
                    var mesh = actor.GetComponent<MeshRenderer>();
                    if (!mesh || !mesh.enabled) continue;
                    t = RigidHit(mesh, ray, t);
                    center = mesh.bounds.center;
                }
                else
                {
                    if (!unitSkins.TryGetValue(id, out var skin) || !skin.renderer || skin.renderer.transform != actor)
                    {
                        var renderer = actor.GetComponent<SkinnedMeshRenderer>();
                        if (!renderer || !renderer.sharedMesh) continue;
                        unitSkins[id] = skin = new UnitSkin(renderer);
                    }
                    if (!skin.renderer.enabled) continue;
                    if (skin.renderer.bounds.IntersectRay(ray)) t = skin.Hit(ray, t);
                    if (id == "sortbot") t = RigidHit(sorterRig.Payload, ray, t);
                    if (id == "piler") t = RigidHit(pilerRig.Payload, ray, t);
                    float y = id switch {
                        "drone" or "sortbot" or "piler" => 0, "spider" => .12f, "radar" => 1.45f, _ => 1f
                    };
                    center = actor.position + Vector3.up*y;
                }

                if (t < best && UnitVisible(ray.GetPoint(t), ray))
                {
                    best = t;
                    hit = id;
                    pickedArm = rig;
                }
                // Padding never wins over a direct hit, even on a crowded belt.
                if (hit != null || paddingPixels <= 0) continue;
                var screen = cam.WorldToScreenPoint(center);
                float cost = (pixel-(Vector2)screen).sqrMagnitude;
                if (screen.z > 0 && cost < closest && UnitVisible(center, cam.ScreenPointToRay(screen)))
                {
                    closest = cost;
                    nearby = id;
                    pickedArm = rig;
                }
            }
            return hit ?? nearby;
        }
    }
}
