using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace LostDrive
{
    // Authoring meshes are mirrored into Unity coordinates in scripts/export-models.mjs.
    // The player only needs Models.bytes. Every copy of a prop shares the same GPU mesh.
    public sealed class Models : System.IDisposable
    {
        sealed class Part
        {
            public string name;
            public int parent;
            public Vector3 position, scale;
            public Quaternion rotation;
            public Mesh mesh;
        }

        readonly Dictionary<string, Part[]> templates = new Dictionary<string, Part[]>();
        readonly Material material;
        readonly Dictionary<string, Transform> hero = new Dictionary<string, Transform>();
        readonly Dictionary<string, Transform> truck = new Dictionary<string, Transform>();
        static readonly string[] HandTools = { "shovel", "detector", "magnet", "cutter" };
        public const float Footfall = 1.35f;
        string previousTool;
        MeshFilter shovel, leftBoot, rightBoot;
        Mesh basicShovel, basicBoot;
        int currentShovel, currentBoots;
        Transform loaderFront, loaderRear;
        MeshFilter loaderBlade;
        Mesh basicBlade;
        int bladeRank;
        float loaderRoll;

        public Models(Material material)
        {
            this.material = material;
            var source = Resources.Load<TextAsset>("Models");
            if (source == null) throw new FileNotFoundException("Resources/Models.bytes");
            using (var reader = new BinaryReader(new MemoryStream(source.bytes, false)))
            {
                if (reader.ReadUInt32() != 0x314D444C) throw new InvalidDataException("Expected LDM1 models");
                int count = reader.ReadByte();
                for (int i = 0; i < count; i++)
                {
                    string kind = reader.ReadString();
                    var parts = new Part[reader.ReadByte()];
                    for (int j = 0; j < parts.Length; j++)
                    {
                        var part = new Part {
                            name = reader.ReadString(),
                            parent = reader.ReadByte(),
                            position = ReadVector(reader),
                            rotation = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                            scale = ReadVector(reader)
                        };
                        if (j == 0 ? part.parent != 255 : part.parent >= j)
                            throw new InvalidDataException("Invalid hierarchy: " + kind);
                        int faces = reader.ReadUInt16();
                        if (faces > 0) part.mesh = ReadMesh(reader, part.name, faces);
                        parts[j] = part;
                    }
                    templates.Add(kind, parts);
                }
                if (reader.BaseStream.Position != reader.BaseStream.Length)
                    throw new InvalidDataException("Unexpected data in Models.bytes");
            }
            Resources.UnloadAsset(source);
        }

        static Vector3 ReadVector(BinaryReader reader) =>
            new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        static Mesh ReadMesh(BinaryReader reader, string name, int faces)
        {
            int count = faces * 3;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var colors = new Color32[count];
            var indices = new int[count];
            for (int i = 0; i < count; i += 3)
            {
                var color = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);
                for (int j = i; j < i + 3; j++)
                {
                    vertices[j] = new Vector3(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) / 4096f;
                    colors[j] = color;
                    indices[j] = j;
                }
                // Scale the edges before normalizing to retain tiny bevels and facial details.
                var a = (vertices[i + 1] - vertices[i]) * 4096f;
                var b = (vertices[i + 2] - vertices[i]) * 4096f;
                normals[i] = normals[i + 1] = normals[i + 2] = Vector3.Cross(a, b).normalized;
            }
            var mesh = new Mesh {
                name = name, vertices = vertices, normals = normals, colors32 = colors, triangles = indices
            };
            mesh.UploadMeshData(true);
            return mesh;
        }

        public Mesh PropMesh(string name) => templates[name][0].mesh;

        public GameObject Create(string kind)
        {
            // A fleet upgrade displays a second parked truck without taking over the delivery rig.
            var parts = templates[kind == "fleet" ? "truck" : kind];
            var rig = kind == "hero" ? hero : kind == "truck" ? truck : null;
            rig?.Clear();
            var nodes = new Transform[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                var obj = new GameObject(i == 0 ? kind : part.name);
                var node = nodes[i] = obj.transform;
                if (i > 0) node.SetParent(nodes[part.parent], false);
                node.localPosition = part.position;
                node.localRotation = part.rotation;
                node.localScale = part.scale;
                rig?.Add(part.name, node);
                if (part.mesh == null) continue;
                obj.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                var renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            if (kind == "hero")
            {
                shovel = hero["shovel"].GetComponent<MeshFilter>();
                leftBoot = hero["leftLeg"].GetComponent<MeshFilter>();
                rightBoot = hero["rightLeg"].GetComponent<MeshFilter>();
                basicShovel = shovel.sharedMesh;
                basicBoot = leftBoot.sharedMesh;
                currentShovel = currentBoots = 1;
                previousTool = null;
                AnimateHero(0, 0, 0, "shovel", 0);
            }
            else if (kind == "loader")
            {
                loaderFront = nodes[0].Find("frontAxle");
                loaderRear = nodes[0].Find("rearAxle");
                loaderBlade = nodes[0].Find("blade").GetComponent<MeshFilter>();
                basicBlade = loaderBlade.sharedMesh;
                loaderRoll = 0;
                bladeRank = 0;
            }
            return nodes[0].gameObject;
        }

        // Signed metres moved this frame. The loader faces local -Z, so a
        // positive displacement rolls both axles in the negative X direction.
        public void AnimateLoader(float travel, int rank)
        {
            if (!loaderBlade) return;
            if (travel != 0)
            {
                loaderRoll = Mathf.Repeat(loaderRoll - travel * Mathf.Rad2Deg / .488f, 360f);
                loaderFront.localRotation = loaderRear.localRotation = Quaternion.Euler(loaderRoll, 0, 0);
            }
            rank = Mathf.Clamp(rank, 0, 3);
            if (rank == bladeRank) return;
            loaderBlade.sharedMesh = rank == 0 ? basicBlade : PropMesh("loaderBlade" + rank);
            bladeRank = rank;
        }

        // Use the existing rig and renderers, including the hidden shovel when
        // another tool is active. Both boots use the same hip-relative mesh.
        public void Equipment(int shovelLevel, int bootsLevel)
        {
            if (hero.Count == 0) return;
            int blade = Mathf.Clamp(shovelLevel, 1, 4);
            int boots = Mathf.Clamp(bootsLevel, 1, 4);
            if (blade != currentShovel)
            {
                shovel.sharedMesh = blade == 1 ? basicShovel : PropMesh("shovel" + blade);
                currentShovel = blade;
            }
            if (boots != currentBoots)
            {
                leftBoot.sharedMesh = rightBoot.sharedMesh = boots == 1 ? basicBoot : PropMesh("boots" + boots);
                currentBoots = boots;
            }
        }

        // Intrinsic XYZ angles in the simulation. Reflecting Z reverses X and Y rotations.
        static Quaternion Pose(float x, float y = 0, float z = 0) =>
            Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) *
            Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) *
            Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);

        public void AnimateHero(float time, float walk, float swing, string tool, float load,
            float distance = 0, float forward = 1, float side = 0, bool carrying = false, float grade = 0,
            float loose = 0, float pull = 0, bool hasTorch = false)
        {
            if (hero.Count == 0) return;
            var lamp = hero["headlamp"].gameObject;
            if (lamp.activeSelf != hasTorch) lamp.SetActive(hasTorch);
            float run = Mathf.Clamp01((walk - .8f) * 1.4f);
            walk = Mathf.Clamp01(walk * 1.45f);
            swing = carrying ? 0 : Mathf.Clamp01(swing);
            load = Mathf.Clamp01(load);
            // The right boot lands after half a step. Alternating contacts match sound and prints.
            float phase = distance * (Mathf.PI / Footfall);
            float step = Mathf.Sin(phase) * walk, pass = Mathf.Cos(phase);
            float reach = step * forward, rise = pass * pass * walk;
            float slope = Mathf.Clamp(grade, -1, 1);
            float dig = Mathf.Sin(swing * Mathf.PI);
            dig *= dig;
            float breath = Mathf.Sin(time * 2.7f);
            bool machine = tool == "excavator" || tool == "loader" || tool == "crane";
            if (carrying || machine) tool = "";
            if (tool != previousTool)
            {
                string visible = tool == "" || System.Array.IndexOf(HandTools, tool) >= 0 ? tool : "shovel";
                foreach (string id in HandTools) hero[id].gameObject.SetActive(id == visible);
                previousTool = tool;
            }
            float climb = loose * Mathf.Max(0, slope);
            float effort = pull * Mathf.Clamp01(walk*2);
            float lean = (.055f + .11f * slope + .17f * climb) * walk + .084f * run + .28f * effort;
            float twist = (carrying ? .034f : .09f) * reach;
            float bob = (.032f + .038f * run + .04f * loose) * rise - .035f * loose * Mathf.Abs(step) + .01f * breath - .06f * dig;
            hero["body"].localPosition = new Vector3(-.022f * pass * walk, .645f + bob, 0);
            hero["body"].localRotation = Pose(lean * forward + .22f * dig + .04f * load + (carrying ? .068f : 0),
                twist - .126f * dig, .04f * step - lean * side);
            hero["head"].localRotation = Pose(.035f * breath - .5f * lean * forward + .095f * dig,
                Mathf.Sin(time * 1.45f) * .088f * (1 - walk) - twist, .022f * step + .5f * lean * side);
            float blink = (time + .9f) % 3.47f < .098f ? .09f : 1;
            hero["eyes"].localScale = new Vector3(1, blink, 1);
            hero["eyes"].localPosition = Vector3.up * (.059f * (1 - blink));
            // The leg and boot are one mesh. Lift the passing boot and open the
            // stance sideways so a strafe never swings one boot through the other.
            float arc = reach * (.64f + .12f * run - .13f * loose - .1f * effort);
            float spread = .22f * (walk * Mathf.Abs(side) + step * side);
            float lift = rise * (.09f + .055f * run + .18f * loose + .05f * climb + .09f * effort);
            Leg(hero["leftLeg"], arc + .16f * dig, -spread, (pass < 0 ? lift : 0) + .16f * Mathf.Max(0, -step * slope));
            Leg(hero["rightLeg"], -arc - .13f * dig, spread, (pass > 0 ? lift : 0) + .16f * Mathf.Max(0, step * slope));
            hero["leftArm"].localRotation = carrying ? Pose(-.9f, .19f, .08f)
                : Pose(-reach * (.49f - .26f * effort) - .48f * dig + .42f * effort * forward, 0, -.055f - .2f * dig);
            hero["rightArm"].localRotation = carrying ? Pose(-.9f, -.19f, -.08f)
                : Pose(.2f * reach - .22f - 1.06f * dig, 0, .073f);
            hero["grip"].localRotation = Pose(-.49f - .62f * walk + .79f * dig + .031f * breath -
                Mathf.Sin(swing * 2 * Mathf.PI) * .53f);
            hero["pack"].localScale = new Vector3(1 + .13f * load, 1 + .18f * load, 1 + .29f * load);
            hero["pack"].localRotation = Pose(0, 0, -.094f * step * (1 + load));
        }

        static void Leg(Transform leg, float pitch, float roll, float lift)
        {
            var hip = leg.localPosition;
            hip.y = lift;
            leg.localPosition = hip;
            leg.localRotation = Pose(pitch, 0, roll);
        }

        public void Dispose()
        {
            foreach (var parts in templates.Values)
                foreach (var part in parts)
                    if (part.mesh != null) Object.Destroy(part.mesh);
            templates.Clear();
        }

        public void AnimateTruck(TruckRoute.Pose pose)
        {
            if (truck.Count == 0 || !pose.visible) return;
            float roll = -pose.travel * Mathf.Rad2Deg / .497f;
            Quaternion driven = Quaternion.Euler(roll, 0, 0);
            Quaternion steered = Quaternion.Euler(roll, -pose.steer * Mathf.Rad2Deg, 0);
            truck["middleAxle"].localRotation = truck["rearAxle"].localRotation = driven;
            truck["frontLeft"].localRotation = truck["frontRight"].localRotation = steered;
            Tip(pose.tip, pose.empty);
        }

        public void Tip(float amount,bool empty)
        {
            if (truck.Count == 0) return;
            float t = Mathf.Clamp01(amount);
            truck["lift"].localRotation = Pose(-.955f * t);
            truck["hinge"].localRotation = Pose(1.734f * t);
            var trash = truck["garbage"];
            if (trash.gameObject.activeSelf == empty) trash.gameObject.SetActive(!empty);
            trash.localScale = new Vector3(1, Mathf.Max(.02f, 1 - Mathf.Max(0, t - .41f) * 1.8f), 1);
            trash.localPosition = Vector3.forward * (Mathf.Max(0, t - .48f) * .65f);
        }
    }
}
