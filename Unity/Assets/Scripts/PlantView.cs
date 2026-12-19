using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        PileExcavator excavating;
        BeltStacker stacking;
        SurveyDish surveying;

        void AnimatePlant(float dt)
        {
            bool dig = g.Has("digbot") && g.s.digbot != null && g.WorkSite("digbot") != null;
            bool stack = g.Has("stacker") && g.s.stacker != null;
            bool scan = g.Has("radar") && g.s.radar != null;
            if (dig)
            {
                excavating ??= new PileExcavator(root, mat);
                excavating.Pose(g);
            }
            if (stack)
            {
                stacking ??= new BeltStacker(root, mat);
                stacking.Pose(this, dt);
            }
            if (scan)
            {
                surveying ??= new SurveyDish(root, mat);
                surveying.Pose(g);
            }
            excavating?.Show(dig);
            stacking?.Show(stack);
            surveying?.Show(scan);
        }

        void DisposePlant()
        {
            excavating?.Dispose();
            stacking?.Dispose();
            surveying?.Dispose();
            excavating = null;
            stacking = null;
            surveying = null;
        }

        // A single skinned mesh per machine. The same wheel profile works
        // for the excavator's road wheels and the stacker's driven axles.
        abstract class RollingPlant : FleetMachine
        {
            protected RollingPlant(Transform parent, string label) : base(parent, label) { }

            protected static void Wheel(BikeMesh b, Vector3 center, float radius, float width, int trim)
            {
                var x = Vector3.right*(width*.5f);
                for (int i = 0; i < 12; i++)
                {
                    float a = PI*i/6, c = PI*(i+1)/6;
                    var u = new Vector3(0, Cos(a), Sin(a))*radius;
                    var v = new Vector3(0, Cos(c), Sin(c))*radius;
                    b.Quad(center+u-x, center+v-x, center+v+x, center+u+x, i%2==0 ? Rubber : Ink);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 p = center+x*s, f = s>0 ? u : v, t = s>0 ? v : u;
                        b.Quad(p+f*.57f, p+f, p+t, p+t*.57f, Ink);
                        b.Quad(p+f*.35f, p+f*.57f, p+t*.57f, p+t*.35f, trim);
                    }
                }
                b.Box(center.x, center.y, center.z, width+.014f, radius*.73f, radius*.73f, Steel);
                b.Box(center.x, center.y, center.z, width+.026f, radius*.32f, radius*.32f, Chrome);
            }

            protected static float Surface(Ground ground, Vector3 at) => ground.Get(at.x, -at.z);

            // Fit to the four contacts rather than letting the whole chassis
            // flip over a newly excavated step.
            protected static Quaternion AxlePose(Ground ground, Vector3 center, Quaternion yaw, out float y)
            {
                var f = yaw*Vector3.forward*.54f;
                var r = yaw*Vector3.right*.59f;
                float front = Surface(ground, center+f), back = Surface(ground, center-f);
                float left = Surface(ground, center-r), right = Surface(ground, center+r);
                y = Max(Surface(ground, center)-.07f, (front+back+left+right)*.25f);
                return yaw*Quaternion.Euler(Clamp(Atan2(back-front, 1.08f)*Rad2Deg, -27, 27),
                    0, Clamp(Atan2(right-left, 1.18f)*Rad2Deg, -19, 19));
            }
        }

        sealed class PileExcavator : RollingPlant
        {
            readonly Transform tracks, beacon, boom, stick, bucket, debris;

            public PileExcavator(Transform parent, Material material) : base(parent, "Pile excavator")
            {
                var b = new BikeMesh(actor);
                // The cab and its counterweight turn on the slewing ring.
                b.Dome(.51f, .73f, .62f, .62f, .64f, .64f, Steel);
                b.Box(0, .803f, -.12f, 1.458f, .32f, 1.451f, Orange);
                b.Box(0, .689f, -.14f, 1.479f, .108f, 1.48f, Ink);
                b.Box(0, 1.025f, -.546f, 1.48f, .37f, .651f, Orange);
                b.Box(0, 1.2f, -.558f, 1.425f, .079f, .6f, Amber);
                b.Box(0, 1.26f, .078f, .87f, .62f, .921f, Orange);
                b.Box(0, 1.319f, .12f, .89f, .396f, .949f, Ink);
                b.Box(0, 1.586f, .108f, 1.004f, .16f, 1.021f, Amber);
                b.Box(0, 1.682f, .108f, .87f, .07f, .86f, Orange);
                for (int i = 0; i < 4; i++)
                    b.Box(0, 1.72f, -.112f+.11f*i, .48f, .023f, .045f, Rubber);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s*.468f, 1.25f, .12f, .081f, .59f, .128f, Orange);
                    b.Box(s*.744f, 1.008f, -.555f, .038f, .083f, .511f, Cream);
                    b.Box(s*.67f, .88f, .338f, .143f, .194f, .419f, Amber);
                    b.lights = true;
                    b.Box(s*.55f, 1.02f, -.886f, .16f, .125f, .054f, Red);
                    b.Box(s*.516f, .857f, .614f, .157f, .115f, .043f, Cream);
                    b.lights = false;
                }
                b.Box(-.582f, 1.252f, -.036f, .122f, .59f, .121f, Steel);
                b.Box(-.582f, 1.567f, -.036f, .153f, .114f, .158f, Rubber);
                b.Box(-.299f, 1.73f, .313f, .207f, .099f, .207f, Ink);
                beacon = b.Joint("Beacon", -.299f, 1.837f, .313f);
                b.lights = true;
                b.Box(0, 0, 0, .156f, .154f, .156f, Red);
                b.Box(0, .022f, .081f, .1f, .085f, .026f, Cream);
                b.lights = false;

                tracks = b.Joint("Undercarriage");
                b.Box(0, .335f, 0, 1.31f, .245f, 1.548f, Rubber);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = .681f*s;
                    b.Box(x, .324f, 0, .376f, .598f, 1.466f, Rubber);
                    for (int i = -1; i <= 1; i++)
                        Wheel(b, new Vector3(x, .328f, i*.684f), .308f, .393f, Amber);
                    for (int i = -4; i <= 4; i++)
                    {
                        b.Box(x, .623f, i*.171f, .409f, .058f, .122f, Ink);
                        b.Box(x, .038f, i*.171f, .409f, .059f, .122f, Ink);
                    }
                }
                boom = BoomSection(b, "Boom", Orange, .285f);
                stick = BoomSection(b, "Dipper", Amber, .231f);
                bucket = b.Joint("Bucket");
                // Open top, reinforced back, steel teeth facing the machine.
                b.Box(0, .055f, 0, .988f, .11f, .833f, Rubber);
                b.Box(0, .303f, .361f, .994f, .497f, .128f, Steel);
                b.Box(0, .529f, .361f, 1.003f, .109f, .152f, Amber);
                b.Box(0, .104f, -.396f, .992f, .09f, .159f, Orange);
                for (int i = -2; i <= 2; i++)
                    b.Box(i*.217f, .056f, -.507f, .118f, .117f, .239f, Chrome);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s*.446f, .256f, .138f, .113f, .398f, .537f, Rubber);
                    b.Bar(new Vector3(s*.443f, .081f, -.369f), new Vector3(s*.443f, .443f, .119f), .121f, Amber);
                    b.Box(s*.445f, .171f, -.117f, .103f, .203f, .29f, Rubber);
                }
                debris = b.Joint("Scooped scrap");
                b.Box(0, .155f, 0, .779f, .252f, .643f, 0x735351);
                b.Bar(new Vector3(-.261f, .302f, -.11f), new Vector3(.16f, .429f, .11f), .27f, 0x615569);
                b.Bar(new Vector3(.187f, .256f, .22f), new Vector3(.284f, .444f, -.172f), .23f, 0x458ba1);
                b.Bar(new Vector3(-.31f, .322f, .261f), new Vector3(.02f, .48f, -.238f), .116f, 0xd28046);
                b.Box(-.19f, .347f, -.178f, .31f, .161f, .171f, 0xb79a76);
                Finish(b, material, 1.323f, .599f);
                actor.GetComponent<SkinnedMeshRenderer>().localBounds =
                    new Bounds(new Vector3(0, 1, 3), new Vector3(5, 24, 11));
            }

            static Transform BoomSection(BikeMesh b, string label, int paint, float width)
            {
                var joint = b.Joint(label);
                b.Box(0, .5f, 0, width, 1, width, paint);
                b.Box(0, .12f, 0, width+.016f, .065f, width+.014f, Ink);
                b.Box(0, .21f, 0, width+.016f, .062f, width+.014f, Cream);
                b.Box(0, 1, 0, width+.063f, .132f, width+.067f, Rubber);
                b.Box(0, 1, 0, width+.102f, .071f, width*.66f, Chrome);
                b.Box(0, .35f, width*.661f, .116f, .491f, .114f, Ink);
                b.Box(0, .775f, width*.661f, .074f, .371f, .069f, Chrome);
                return joint;
            }

            static float Bearing(Vector3 v) => Atan2(v.x, v.z)*Rad2Deg;

            public void Pose(Game g)
            {
                var a = g.s.digbot;
                var basePoint = a.At(0);
                var site = g.WorkSite("digbot").At(0)-basePoint;
                var source = new Vector3(a.sx-a.x, 0, a.z-a.sz);
                float siteYaw = Bearing(site);
                var trackRot = AxlePose(g.ground, basePoint, Quaternion.Euler(0, siteYaw+35, 0), out float y);
                basePoint.y = y;
                float t = a.cycle;
                float reach = ArmEase(t, 0, .211f);
                float swing = ArmEase(t, .386f, .698f);
                // A blocked destination can leave the scoop paused at the
                // release phase. Keep any remaining material in the bucket.
                float dump = a.volume > 0 && t >= .79f ? 0 : ArmEase(t, .69f, .79f);
                float reset = ArmEase(t, .81f, 1);
                float take = ArmEase(t, .195f, .32f);
                float lift = ArmEase(t, .32f, .47f);
                float aim = LerpAngle(siteYaw, Bearing(source), reach*(1-swing));
                actor.SetPositionAndRotation(basePoint, Quaternion.Euler(0, aim, 0));
                tracks.rotation = trackRot;
                Blink(g.s.time+.26f, a.off || !g.PowerReady("digbot"));
                beacon.localRotation = Quaternion.Euler(0, t*1980, 0);

                // Raise before slewing. The knuckle slides outward on longer
                // reaches and the scoop follows both changing heap surfaces.
                float start = g.ground.Get(a.sx, a.sz)-y;
                float end = g.ground.Get(g.WorkSite("digbot").x, g.WorkSite("digbot").z)-y;
                float radius = Lerp(1.64f, source.magnitude, reach);
                radius = Lerp(radius, site.magnitude, swing);
                radius = Lerp(radius, 1.64f, reset);
                float top = Max(1.64f, Max(start, end)+.83f);
                float floor = Lerp(.71f, top, reach);
                floor = Lerp(floor, start-.12f, take);
                floor = Lerp(floor, top+.26f, lift);
                floor = Lerp(floor, end+.44f, dump);
                floor = Lerp(floor, .71f, reset);
                var over = basePoint + actor.forward*radius;
                float clearance = Surface(g.ground, over)-y;
                floor = Max(floor, clearance+.16f-.31f*take*(1-lift));
                float curl = 8 + 24*ArmEase(t, .277f, .354f) - 78*dump;
                bucket.localRotation = Quaternion.Euler(Lerp(curl, 8, reset), 0, 0);
                bucket.localPosition = new Vector3(0, floor, radius);
                var pin = bucket.localPosition + bucket.localRotation*new Vector3(0, .48f, .344f);
                var shoulder = new Vector3(.56f, 1.026f, .233f);
                var knuckle = Vector3.Lerp(shoulder, pin, .51f);
                knuckle.y = Max(pin.y, shoulder.y) + Max(.98f, radius*.36f);
                Link(boom, shoulder, knuckle);
                Link(stick, knuckle, pin);
                float fill = a.volume > 0 ? Clamp01(.56f+a.volume*.45f) : 0;
                debris.localScale = Vector3.one*fill;
                debris.localRotation = bucket.localRotation;
                debris.localPosition = bucket.localPosition + bucket.localRotation*Vector3.up*.095f
                    - new Vector3(0, .33f, .437f)*dump*dump;
            }
        }

        sealed class BeltStacker : RollingPlant
        {
            const int Blue = 0x146cdc, Sky = 0x45bcff, White = 0xfffdf1;
            const float Nose = 1.12f;
            readonly Transform front, rear, fork;
            readonly MeshFilter cargo;
            Vector3 previous;
            Quaternion heading;
            string kind;
            float roll, height;
            bool placed;

            public BeltStacker(Transform parent, Material material) : base(parent, "Belt stacker")
            {
                var b = new BikeMesh(actor);
                b.Box(0, .439f, -.094f, 1.168f, .318f, 1.405f, Ink);
                b.Box(0, .66f, -.081f, 1.226f, .37f, 1.466f, Blue);
                b.Box(0, .875f, -.09f, 1.238f, .117f, 1.456f, White);
                b.Box(0, 1.051f, -.195f, 1.083f, .243f, 1.112f, White);
                b.Box(0, 1.338f, -.048f, .98f, .435f, .845f, Ink);
                b.Box(0, 1.591f, -.09f, 1.113f, .154f, 1.036f, Blue);
                b.Box(0, 1.684f, -.1f, .921f, .082f, .864f, Sky);
                b.Box(0, 1.72f, -.095f, .154f, .042f, .41f, White);
                b.Box(0, 1.723f, -.095f, .408f, .042f, .153f, White);
                b.Box(0, 1.163f, -.625f, .87f, .187f, .349f, Blue);
                for (int i = 0; i < 3; i++)
                    b.Box(0, .97f+i*.091f, -.778f, .503f, .045f, .072f, Ink);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s*.5f, 1.342f, -.238f, .088f, .44f, .304f, White);
                    b.Box(s*.598f, .685f, -.085f, .256f, .15f, 1.435f, Blue);
                    b.Box(s*.454f, 1.005f, .589f, .13f, 1.577f, .117f, Rubber);
                    b.Box(s*.454f, 1.01f, .66f, .074f, 1.38f, .035f, Chrome);
                    b.Box(s*.455f, 1.777f, .587f, .154f, .163f, .147f, Amber);
                    b.lights = true;
                    b.Box(s*.437f, .703f, -.835f, .205f, .119f, .074f, Red);
                    b.Box(s*.65f, .875f, .462f, .082f, .111f, .192f, Mint);
                    b.lights = false;
                }
                b.Box(0, 1.743f, .577f, .92f, .117f, .11f, Steel);
                b.Box(0, 1.756f, .64f, .53f, .09f, .038f, Amber);
                front = Axle(b, .399f);
                rear = Axle(b, -.55f);
                fork = b.Joint("Pallet lift");
                b.Box(0, .148f, .728f, 1.078f, .239f, .115f, Orange);
                b.Box(0, .191f, .799f, .83f, .104f, .054f, Amber);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s*.281f, .052f, Nose, .189f, .104f, .957f, Amber);
                    b.Box(s*.281f, .054f, Nose+.408f, .193f, .109f, .126f, Ink);
                    b.Box(s*.455f, .147f, .666f, .184f, .275f, .224f, Steel);
                }
                Finish(b, material, 1.336f, .392f);
                cargo = new GameObject("Lifted cargo").AddComponent<MeshFilter>();
                cargo.transform.SetParent(fork, false);
                cargo.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                cargo.gameObject.SetActive(false);
            }

            static Transform Axle(BikeMesh b, float z)
            {
                var axle = b.Joint("Drive axle", 0, .315f, z);
                for (int s = -1; s <= 1; s += 2)
                {
                    Wheel(b, new Vector3(.637f*s, 0, 0), .316f, .228f, Sky);
                    b.Box(s*.762f, .154f, 0, .04f, .062f, .078f, Cream);
                }
                return axle;
            }

            public void Pose(YardView yard, float dt)
            {
                var g = yard.g;
                var a = g.s.stacker;
                var goal = Heading(a.yaw);
                var turn = placed ? Quaternion.RotateTowards(heading, goal, dt*380) : goal;
                heading = turn;
                // The cart stops about a metre outside the belt. Reach over
                // the rollers and back out before lowering the empty forks.
                bool loaded = a.Loaded;
                var here = a.At(0);
                var forward = turn*Vector3.forward;
                float extend = 0;
                if (loaded || a.wait > 0)
                {
                    foreach (var belt in yard.line)
                    {
                        var delta = belt.input - here;
                        delta.y = 0;
                        if (!belt.linked || delta.sqrMagnitude > 5) continue;
                        float reach = SmoothStep(0, .89f, InverseLerp(2.23f, 1, delta.magnitude));
                        extend = Max(extend, Min(reach, Vector3.Dot(delta, forward)));
                    }
                    extend *= loaded ? InverseLerp(.62f, 0, a.wait) : Clamp01(a.wait/.46f);
                }
                var pallet = here + forward*extend;
                var position = pallet - forward*Nose;
                var pitch = AxlePose(g.ground, position, turn, out float floor);
                if (placed)
                    roll = Repeat(roll + Vector3.Dot(pallet-previous, forward)*Rad2Deg/.316f, 360);
                previous = pallet;
                front.localRotation = rear.localRotation = Quaternion.Euler(roll, 0, 0);
                position.y = floor + (g.StackerMoving ? .019f*Sin(roll*Deg2Rad*3) : 0);
                actor.SetPositionAndRotation(position, pitch);
                Blink(g.s.time+1.31f, !g.PowerReady("stacker") || a.off && !loaded);

                if (kind != a.cargo)
                {
                    kind = a.cargo;
                    cargo.gameObject.SetActive(loaded);
                    if (loaded)
                    {
                        cargo.sharedMesh = yard.models.PropMesh(kind);
                        var bounds = cargo.sharedMesh.bounds;
                        var size = bounds.size;
                        float fit = Min(1.4f, Min(1.16f/Max(size.x, size.z), 1.28f/size.y));
                        cargo.transform.localScale = Vector3.one*fit;
                        cargo.transform.localPosition = new Vector3(0, .11f, Nose+.112f) -
                            new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)*fit;
                    }
                }
                float target = loaded || extend > .37f ? .87f : g.StackerMoving ? .249f : .074f;
                height = placed ? MoveTowards(height, target, dt*1.91f) : target;
                placed = true;
                // Slide along the tilted mast, keeping the forks level and
                // pivoting at their heel rather than the truck's centre.
                var heel = Vector3.forward*.65f;
                float gap = Surface(g.ground, pallet) + .036f - actor.TransformPoint(heel).y;
                float clearance = gap / actor.up.y;
                fork.localRotation = Quaternion.Inverse(pitch)*turn;
                fork.localPosition = heel - fork.localRotation*heel + Vector3.up*Max(height, clearance);
            }
        }

        sealed class SurveyDish : FleetMachine
        {
            const int Violet = 0x7740dd, Lilac = 0xc48aff, Frost = 0xe4cdff;
            readonly Transform dish, pulse, beacon;
            readonly Transform[] legs = new Transform[3], pads = new Transform[3];
            readonly Vector3[] feet = new Vector3[3];
            int lastTerrain = -1;

            public SurveyDish(Transform parent, Material material) : base(parent, "Ground radar")
            {
                var b = new BikeMesh(actor);
                b.Dome(.765f, .904f, .201f, .211f, .515f, .514f, Ink);
                b.Dome(.904f, 1.098f, .515f, .514f, .521f, .522f, Violet);
                b.Dome(1.098f, 1.16f, .521f, .522f, .405f, .401f, Lilac);
                b.Dome(1.16f, 1.17f, .405f, .401f, 0, 0, Cream);
                b.Box(0, .984f, .453f, .612f, .25f, .158f, Ink);
                b.Box(0, 1.278f, 0, .263f, .301f, .259f, Steel);
                b.Box(0, 1.388f, 0, .433f, .192f, .412f, Rubber);
                b.Box(-.425f, 1.194f, .1f, .146f, .296f, .147f, Ink);
                beacon = b.Joint("Scan lamp", -.425f, 1.414f, .1f);
                b.lights = true;
                b.Box(0, 0, 0, .133f, .174f, .134f, Mint);
                b.lights = false;
                for (int i = 0; i < 3; i++)
                {
                    float a = PI*(2*i+.5f)/3;
                    feet[i] = new Vector3(Cos(a), 0, Sin(a))*.907f;
                    legs[i] = b.Joint("Outrigger");
                    b.Box(0, .5f, 0, .105f, 1, .106f, Chrome);
                    b.Box(0, .679f, 0, .171f, .584f, .171f, Violet);
                    b.Box(0, .391f, 0, .194f, .105f, .194f, Rubber);
                    b.Box(0, .846f, 0, .18f, .083f, .18f, Frost);
                    pads[i] = b.Joint("Leveling pad");
                    b.Box(0, .092f, 0, .307f, .174f, .308f, Ink);
                    b.Box(0, .189f, 0, .244f, .114f, .244f, Lilac);
                }
                dish = b.Joint("Parabolic antenna", 0, 1.63f, 0);
                // Outer back, bright rim and concave reflective face.
                b.Dome(-.228f, -.112f, .173f, .173f, .57f, .57f, Violet);
                b.Dome(-.112f, .12f, .57f, .57f, .853f, .853f, Lilac);
                b.Dome(.12f, .189f, .853f, .853f, .87f, .87f, Ink);
                b.Dome(.189f, .194f, .87f, .87f, .777f, .777f, Frost);
                b.Dome(.194f, -.037f, .777f, .777f, .451f, .451f, Lilac);
                b.Dome(-.037f, -.113f, .451f, .451f, 0, 0, Violet);
                for (int i = 0; i < 3; i++)
                {
                    float a = i*2*PI/3;
                    b.Bar(new Vector3(.739f*Cos(a), .157f, .739f*Sin(a)),
                        Vector3.up*.502f, .04f, Steel);
                }
                b.Box(0, .509f, 0, .171f, .21f, .169f, Ink);
                b.lights = true;
                b.Box(0, .629f, 0, .132f, .081f, .132f, Mint);
                pulse = b.Joint("Echo");
                // Narrow, interrupted waves above the horn, never a solid
                // cone over the working area or the player's pickup hints.
                for (int i = 0; i < 24; i++)
                {
                    if (i%6 == 0) continue;
                    float a = i*PI/12, c = (i+1)*PI/12;
                    var u = new Vector3(Cos(a), 0, Sin(a));
                    var v = new Vector3(Cos(c), 0, Sin(c));
                    b.Quad(u, u*.934f, v*.934f, v, Frost);
                    b.Quad(v, v*.934f, u*.934f, u, Frost);
                }
                Finish(b, material, .991f, .548f);
                actor.GetComponent<SkinnedMeshRenderer>().localBounds =
                    new Bounds(new Vector3(0, 1, 0), new Vector3(6, 6, 6));
            }

            void Level(Ground ground, Pos r)
            {
                var at = r.At(ground.Get(r.x, r.z));
                for (int i = 0; i < feet.Length; i++)
                {
                    feet[i].y = ground.Get(at.x+feet[i].x, r.z-feet[i].z);
                    at.y = Max(at.y, feet[i].y-.45f);
                }
                actor.position = at;
                for (int i = 0; i < feet.Length; i++)
                {
                    var foot = feet[i] - Vector3.up*at.y;
                    pads[i].localPosition = foot;
                    var top = new Vector3(.28f*foot.x, .928f, .28f*foot.z);
                    Link(legs[i], foot+Vector3.up*.15f, top);
                }
                lastTerrain = ground.revision;
            }

            public void Pose(Game g)
            {
                var r = g.s.radar;
                if (lastTerrain != g.ground.revision || r.x != actor.position.x || -r.z != actor.position.z)
                    Level(g.ground, r);
                float t = r.cycle;
                bool dormant=r.off||!g.PowerReady("radar");
                Blink(g.s.time+2.3f, dormant);
                dish.localRotation = Quaternion.Euler(0, t*360, 0)*Quaternion.Euler(47, 0, 0);
                float echo = Repeat(t*3, 1);
                float size = dormant ? 0 : (.13f+.49f*echo)*Clamp01((1-echo)*6);
                pulse.localScale = Vector3.one*size;
                pulse.localRotation = dish.localRotation;
                pulse.localPosition = dish.localPosition + pulse.localRotation*Vector3.up*(.71f+echo*.993f);
                beacon.localScale = Vector3.one*(dormant ? 0 : .72f+.51f*Pow(t, 5));
            }
        }
    }
}
