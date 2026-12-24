using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        DrillWalker walker;
        FreightCopter copter;
        HaulerRig sorterRig, pilerRig;

        void AnimateFleet(float dt)
        {
            bool hasSpider = g.Has("spider") && g.s.spider != null;
            bool hasDrone = g.Has("drone") && g.s.drone != null;
            if (hasSpider)
            {
                walker ??= new DrillWalker(root, mat);
                walker.Pose(g, dt);
            }
            if (hasDrone)
            {
                copter ??= new FreightCopter(root, mat);
                copter.Pose(g, models, dt);
            }
            walker?.Show(hasSpider);
            copter?.Show(hasDrone);
            AnimateHauler(ref sorterRig, "sortbot", g.s.sortbot, dt);
            AnimateHauler(ref pilerRig, "piler", g.s.piler, dt);
        }

        void AnimateHauler(ref HaulerRig rig, string id, HaulerUnit unit, float dt)
        {
            bool visible = unit != null && g.Has(id);
            if (visible)
            {
                rig ??= new HaulerRig(root, mat, id);
                rig.Pose(g, models, unit, dt);
            }
            rig?.Show(visible);
        }

        void DisposeFleet()
        {
            walker?.Dispose();
            copter?.Dispose();
            sorterRig?.Dispose();
            pilerRig?.Dispose();
            walker = null;
            copter = null;
            sorterRig = pilerRig = null;
        }

        // Reuse the courier's rigid joint batching. Only the LEDs need a
        // second submesh, so a six-legged machine still costs two draws.
        abstract class FleetMachine
        {
            protected const int Ink = 0x1b2033, Rubber = 0x373248, Steel = 0x64728b,
                Chrome = 0xc4d8dd, Cream = 0xfff6d6, Mint = 0x83ffed, Red = 0xff483b,
                Amber = 0xffb614, Orange = 0xe9600c, Aqua = 0x09d8be, Teal = 0x058b90;
            protected readonly Transform actor;
            public Transform Actor => actor;
            Transform eyes;
            Mesh mesh;

            protected FleetMachine(Transform parent, string label)
            {
                actor = new GameObject(label).transform;
                actor.SetParent(parent, false);
            }

            protected void Finish(BikeMesh b, Material material, float visorY, float visorZ)
            {
                eyes = b.Joint("Optics", 0, visorY, visorZ);
                eyes.localRotation = Quaternion.Euler(-23, 0, 0);
                b.lights = true;
                for (int s = -1; s <= 1; s += 2)
                    b.Box(s*.145f, 0, 0, .108f, .157f, .065f, Mint);
                mesh = b.Finish(material);
                mesh.name = actor.name;
                var renderer = actor.GetComponent<SkinnedMeshRenderer>();
                renderer.localBounds = new Bounds(Vector3.zero, new Vector3(3.6f, 7, 5.5f));
            }

            protected void Blink(float t, bool off)
            {
                eyes.localScale = new Vector3(1, off || t % 3.6f < .11f ? .16f : 1, 1);
            }

            public void Show(bool visible)
            {
                if (actor.gameObject.activeSelf != visible) actor.gameObject.SetActive(visible);
            }

            public void Dispose() => Object.Destroy(mesh);

            protected static void Link(Transform joint, Vector3 a, Vector3 b)
            {
                var delta = b - a;
                joint.localPosition = a;
                joint.localRotation = Quaternion.FromToRotation(Vector3.up, delta);
                joint.localScale = new Vector3(1, delta.magnitude, 1);
            }

            // Models point along local +Z. Yard coordinates mirror Z in Unity.
            protected static Quaternion Heading(float yaw) => Quaternion.Euler(0, 180 - yaw*Rad2Deg, 0);
        }

        sealed class DrillWalker : FleetMachine
        {
            readonly Transform[] thighs = new Transform[6], pistons = new Transform[6], boots = new Transform[6];
            readonly Transform auger, beacon;
            float step, stride, spin;
            Vector3 previous;
            bool placed;
            const float Offset = .84f;

            public DrillWalker(Transform parent, Material material) : base(parent, "Drill spider")
            {
                var b = new BikeMesh(actor);
                b.Dome(-.26f, -.11f, .39f, .45f, .64f, .67f, Rubber);
                b.Dome(-.11f, .12f, .64f, .67f, .65f, .67f, Orange);
                b.Dome(.12f, .34f, .65f, .67f, .59f, .6f, Amber);
                b.Dome(.34f, .48f, .59f, .6f, .4f, .44f, Amber);
                b.Dome(.48f, .49f, .4f, .44f, 0, 0, Amber);
                b.Box(0, .176f, .55f, .79f, .316f, .29f, Ink);
                b.Box(0, .354f, .545f, .91f, .076f, .41f, Orange);
                b.Box(0, .398f, .532f, .89f, .05f, .42f, Amber);
                b.Box(0, .497f, -.05f, .57f, .038f, .41f, Orange);
                for (int i = 0; i < 3; i++)
                    b.Box(0, .522f, -.17f + .12f*i, .42f, .028f, .062f, Ink);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s*.58f, .13f, -.01f, .175f, .22f, .46f, Ink);
                    b.Box(s*.671f, .14f, -.01f, .032f, .105f, .31f, Cream);
                    b.Bar(new Vector3(s*.39f, -.03f, .27f), new Vector3(s*.15f, -.08f, Offset+.04f), .134f, Steel);
                    b.Box(s*.29f, .02f, -.613f, .22f, .19f, .1f, Ink);
                    b.lights = true;
                    b.Box(s*.29f, .04f, -.68f, .136f, .094f, .04f, Red);
                    b.lights = false;
                }
                b.Box(0, -.06f, Offset, .4f, .22f, .39f, Ink);
                b.Box(0, -.119f, Offset, .41f, .062f, .4f, Amber);
                b.Box(-.31f, .47f, -.26f, .19f, .115f, .19f, Ink);
                beacon = b.Joint("Warning lamp", -.31f, .59f, -.26f);
                b.lights = true;
                b.Box(0, 0, 0, .143f, .157f, .143f, Red);
                b.Box(0, .023f, .077f, .097f, .106f, .022f, Cream);
                b.lights = false;
                auger = b.Joint("Auger");
                Screw(b);
                for (int i = 0; i < 6; i++)
                {
                    thighs[i] = b.Joint("Hip");
                    b.Box(0, .5f, 0, .162f, 1, .19f, Ink);
                    b.Box(0, .46f, 0, .219f, .59f, .237f, Orange);
                    b.Box(0, .57f, 0, .229f, .32f, .247f, Amber);
                    pistons[i] = b.Joint("Piston");
                    b.Box(0, 0, 0, .278f, .21f, .28f, Rubber);
                    b.Box(0, .48f, 0, .127f, 1, .128f, Chrome);
                    b.Box(0, .306f, 0, .195f, .52f, .203f, Ink);
                    b.Box(0, .51f, 0, .202f, .107f, .212f, Amber);
                    boots[i] = b.Joint("Foot");
                    b.Box(0, .127f, 0, .21f, .189f, .24f, Steel);
                    b.Box(0, .063f, 0, .283f, .112f, .322f, Ink);
                }
                Finish(b, material, .19f, .71f);
            }

            static void Screw(BikeMesh b)
            {
                b.Dome(0, .56f, .03f, .03f, .175f, .175f, Steel);
                b.Dome(.56f, 1, .118f, .118f, .118f, .118f, Chrome);
                // Two turns of a tapered cutting flight, with a bright leading edge.
                Vector3 Rim(int i)
                {
                    float t = i/24f, r = .055f + t*.299f;
                    return new Vector3(r*Cos(t*4*PI), t*.62f, r*Sin(t*4*PI));
                }
                for (int i = 0; i < 24; i++)
                {
                    Vector3 a = Rim(i), c = Rim(i+1), h = Vector3.up*.057f;
                    Vector3 u = new Vector3(a.x*.38f, a.y, a.z*.38f);
                    Vector3 v = new Vector3(c.x*.38f, c.y, c.z*.38f);
                    b.Quad(u, a, c, v, Ink);
                    b.Quad(a, a+h, c+h, c, Amber);
                    b.Quad(u+h, v+h, c+h, a+h, Chrome);
                }
            }

            public void Pose(Game g, float dt)
            {
                var s = g.s.spider;
                // Swing the chassis around the contact point, keeping the
                // bit centred over the exact terrain sample the game removes.
                var aim = Heading(s.yaw);
                var turn = placed ? Quaternion.RotateTowards(actor.rotation, aim, dt*340) : aim;
                var drive = s.At(g.ground.Get(s.x, s.z));
                var origin = drive - turn*Vector3.forward*Offset;
                float rise = g.ground.Get(origin.x, -origin.z) - drive.y;
                origin.y = 0;
                float travel = placed ? Vector3.Distance(origin, previous) : 0;
                previous = origin;
                step = Repeat(step + travel/1.05f, 1);
                stride = MoveTowards(stride, g.SpiderWalking || travel > .004f ? 1 : 0, dt*7);
                float bite = SmoothStep(0, 1, InverseLerp(.06f, .63f, s.cycle)) *
                    (1 - SmoothStep(0, 1, InverseLerp(.79f, 1, s.cycle)));
                float work = s.off || !g.PowerReady("spider") ? 0 : Clamp01(bite*4);
                spin = Repeat(spin + dt*740*work, 360);
                beacon.localRotation = Quaternion.Euler(0, spin, 0);
                float bounce = .044f*stride*Sin(step*4*PI) + .015f*work*Sin(g.s.time*54);
                float height = drive.y + 1.02f + Max(-.14f, rise*.82f) - .124f*bite + bounce;
                if (placed && travel < 2) height = Lerp(actor.position.y, height, 1-Exp(-dt*14));
                origin.y = height;
                actor.SetPositionAndRotation(origin, turn);
                placed = true;
                Blink(g.s.time, s.off || !g.PowerReady("spider"));
                float tip = Min(-.35f, drive.y-height+.265f-.59f*bite);
                auger.localPosition = new Vector3(0, tip, Offset);
                auger.localScale = new Vector3(1, -tip, 1);
                auger.localRotation = Quaternion.Euler(0, spin, 0);

                // Alternating tripods: stance moves backwards by the distance
                // driven, return stroke clears the actual heap under each toe.
                for (int i = 0; i < 6; i++)
                {
                    int side = i%2 == 0 ? -1 : 1, row = i/2-1;
                    float phase = Repeat(step + ((i+i/2)%2)*.5f, 1);
                    float sweep = phase < .5f ? .25f-phase : SmoothStep(-.25f,.25f,(phase-.5f)*2);
                    var hip = new Vector3(side*.46f, -.034f, row*.365f);
                    var foot = new Vector3(side*(row==0 ? 1.17f : .96f), 0,
                        row*.83f + 1.05f*stride*sweep);
                    var world = origin + turn*foot;
                    foot.y = g.ground.Get(world.x, -world.z)-height + Max(0,-Sin(2*PI*phase))*stride*.246f;
                    boots[i].localPosition = foot;
                    var ankle = foot + Vector3.up*.14f;
                    var knee = new Vector3(side*(row==0 ? 1.087f : .91f),
                        Max(.227f, ankle.y+.38f), Lerp(hip.z,foot.z,.48f));
                    Link(thighs[i], hip, knee);
                    Link(pistons[i], knee, ankle);
                }
            }
        }

        sealed class FreightCopter : FleetMachine
        {
            readonly Transform[] rotors = new Transform[4], jaws = new Transform[2];
            readonly Transform cable, hook;
            readonly MeshFilter freight;
            string kind;
            Bounds bounds;
            float scale, angle, aperture = .56f, rotorSpeed;
            Quaternion heading;
            bool placed;

            public FreightCopter(Transform parent, Material material) : base(parent, "Cargo quadcopter")
            {
                var b = new BikeMesh(actor);
                b.Dome(-.28f, -.14f, .263f, .28f, .505f, .534f, Ink);
                b.Dome(-.14f, -.074f, .505f, .534f, .522f, .545f, Teal);
                b.Dome(-.074f, .139f, .522f, .545f, .533f, .57f, Aqua);
                b.Dome(.139f, .255f, .533f, .57f, .40f, .462f, Aqua);
                b.Dome(.255f, .27f, .40f, .462f, .327f, .37f, Cream);
                b.Dome(.27f, .285f, .327f, .37f, 0, 0, Teal);
                // Parcel mark on the battery cover.
                b.Box(0, .288f, 0, .385f, .024f, .298f, Cream);
                b.Box(0, .306f, .063f, .39f, .017f, .042f, Teal);
                b.Box(0, .314f, 0, .055f, .015f, .296f, Teal);
                b.Box(0, .076f, .475f, .715f, .293f, .221f, Ink);
                b.Box(0, -.131f, -.512f, .454f, .138f, .106f, Ink);
                b.lights = true;
                b.Box(0, -.116f, -.583f, .347f, .071f, .043f, Red);
                b.lights = false;

                for (int i = 0; i < 4; i++)
                {
                    int x = i%2 == 0 ? -1 : 1, z = i < 2 ? -1 : 1;
                    var hub = new Vector3(.764f*x, .072f, .712f*z);
                    b.Bar(Vector3.down*.06f, hub, .154f, Rubber);
                    b.Bar(hub*.4f, hub, .121f, Teal);
                    b.Box(hub.x, hub.y, hub.z, .198f, .193f, .198f, Ink);
                    Guard(b, hub, z>0 ? Aqua : Teal);
                    b.lights = true;
                    b.Box(hub.x, hub.y+.027f, hub.z+.44f*z, .14f, .062f, .058f, z>0 ? Cream : Red);
                    b.lights = false;
                }
                for (int i = 0; i < 4; i++)
                {
                    rotors[i] = b.Joint("Propeller", i%2 == 0 ? -.764f : .764f, .178f,
                        i < 2 ? -.712f : .712f);
                    b.Box(0, 0, 0, .715f, .037f, .092f, Cream);
                    for (int s = -1; s <= 1; s += 2)
                        b.Box(s*.362f, 0, 0, .072f, .043f, .095f, Amber);
                    b.Box(0, .026f, 0, .155f, .109f, .151f, Ink);
                    b.Box(0, .092f, 0, .103f, .043f, .102f, Amber);
                }
                cable = b.Joint("Hoist");
                b.Box(0, .5f, 0, .058f, 1, .058f, Ink);
                b.Box(0, .72f, 0, .073f, .315f, .073f, Chrome);
                hook = b.Joint("Latch");
                b.Box(0, .056f, 0, 1, .114f, .15f, Ink);
                b.Box(0, .105f, 0, .42f, .163f, .242f, Orange);
                for (int i = 0; i < 2; i++)
                {
                    jaws[i] = b.Joint("Claw");
                    b.Box(0, -.075f, 0, .119f, .357f, .17f, Amber);
                    b.Box(0, -.224f, 0, .117f, .13f, .179f, Ink);
                }
                Finish(b, material, .088f, .605f);

                // The payload uses the same prop mesh as the conveyor, with
                // a single renderer reused across pickups and save restores.
                freight = new GameObject("Suspended cargo").AddComponent<MeshFilter>();
                freight.transform.SetParent(actor, false);
                freight.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                freight.gameObject.SetActive(false);
            }

            static void Guard(BikeMesh b, Vector3 hub, int paint)
            {
                var h = Vector3.up*.081f;
                for (int i = 0; i < 14; i++)
                {
                    float u = 2*PI*i/14, v = 2*PI*(i+1)/14;
                    var a = new Vector3(Cos(u), 0, Sin(u));
                    var c = new Vector3(Cos(v), 0, Sin(v));
                    var p = hub + a*.461f;
                    var q = hub + c*.461f;
                    var r = hub + c*.412f;
                    var s = hub + a*.412f;
                    b.Quad(p, p+h, q+h, q, Ink);
                    b.Quad(p+h, s+h, r+h, q+h, paint);
                    b.Quad(s, r, r+h, s+h, Steel);
                }
            }

            public void Pose(Game g, Models models, float dt)
            {
                var unit = g.s.drone;
                bool loaded = !string.IsNullOrEmpty(unit.cargo);
                float t = g.s.time;
                var next = Heading(unit.yaw);
                heading = placed ? Quaternion.RotateTowards(heading, next, dt*360) : next;
                // Switching off suspends collection. It still needs thrust to hover.
                float whirl = !g.PowerReady("drone") ? 0 : g.DroneFlying ? 1310 : unit.off ? 425 : 845;
                rotorSpeed = placed ? MoveTowards(rotorSpeed, whirl, dt*2600) : whirl;
                angle = Repeat(angle + rotorSpeed*dt, 360);
                for (int i = 0; i < 4; i++)
                {
                    int sense = i==0 || i==3 ? 1 : -1;
                    rotors[i].localRotation = Quaternion.Euler(0, i*55 + angle*sense, 0);
                }
                float bob = .065f*Sin(4*t)*Clamp01(rotorSpeed/845);
                actor.SetPositionAndRotation(unit.At(unit.y+bob), heading);
                Blink(t+.79f, !g.PowerReady("drone") || unit.off && !g.DroneFlying);

                if (kind != unit.cargo)
                {
                    kind = unit.cargo;
                    freight.gameObject.SetActive(loaded);
                    if (loaded)
                    {
                        freight.sharedMesh = models.PropMesh(kind);
                        bounds = freight.sharedMesh.bounds;
                        var size = bounds.size;
                        scale = Min(1.45f, Min(1.35f/Max(size.x, size.z), 1.225f/size.y));
                        freight.transform.localScale = Vector3.one*scale;
                    }
                }
                float gap = loaded ? bounds.size.x*scale*.5f+.049f : .513f;
                aperture = placed ? MoveTowards(aperture, gap, dt*3.25f) : gap;
                placed = true;
                float height = loaded ? bounds.size.y*scale : .69f;
                float clearance = unit.y - g.ground.Get(unit.x, unit.z);
                float lower = SmoothStep(0, 1, InverseLerp(3.94f, 2.31f, clearance));
                float sway = (1-lower)*.096f*Sin(3.74f*t);
                var latch = new Vector3(sway, height - 1.91f - .215f*lower - bob*lower, -.045f*Sin(t*3)*(1-lower));
                Link(cable, Vector3.down*.21f, latch + Vector3.up*.136f);
                hook.localPosition = latch;
                hook.localScale = new Vector3(aperture*2, 1, 1);
                for (int i = 0; i < 2; i++)
                {
                    int side = i==0 ? -1 : 1;
                    jaws[i].localPosition = latch + Vector3.right*(side*aperture);
                    jaws[i].localRotation = Quaternion.Euler(0, 0, loaded ? 0 : 26*side);
                }
                if (loaded)
                    freight.transform.localPosition = latch - new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)*scale;
            }
        }
    }
}
