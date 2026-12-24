using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        // Both flyers carry an actual yard prop on a stabilised, telescopic lift.
        // The chassis, impellers, instruments and jaws share one rigid skin.
        sealed class HaulerRig : FleetMachine
        {
            const int Yellow = 0xffd42c, Vermilion = 0xf44719, Sea = 0x14bdb4;
            readonly string id;
            readonly bool sorting;
            readonly Transform[] fans, jaws = new Transform[2];
            readonly Transform instrument, piston, cradle, rail;
            readonly MeshFilter cargo;
            public readonly MeshRenderer Payload;
            string kind;
            float halfWidth, height, extension, aperture, spread, release;
            float facing, speed, bank, spin, thrust, sweep;
            Vector3 previous;
            bool placed;

            public HaulerRig(Transform parent, Material material, string id)
                : base(parent, id == "sortbot" ? "Sorting platform" : "Clamshell platform")
            {
                this.id = id;
                sorting = id == "sortbot";
                var b = new BikeMesh(actor);
                fans = new Transform[sorting ? 2 : 4];
                instrument = sorting ? Scanner(b) : Shovel(b);

                piston = b.Joint("Lift ram");
                b.Box(0, .5f, 0, .112f, 1, .112f, Chrome);
                b.Box(0, .72f, 0, .206f, .56f, .206f, Rubber);
                b.Box(0, .46f, 0, .22f, .12f, .22f, Amber);
                cradle = b.Joint("Gimbal");
                b.Box(0, .111f, 0, .35f, .202f, .286f, sorting ? Teal : Vermilion);
                b.Box(0, .12f, .154f, .164f, .108f, .048f, Yellow);
                rail = b.Joint("Cross slide");
                rail.SetParent(cradle, false);
                b.Box(0, .069f, 0, 1, .137f, .168f, Steel);
                b.Box(0, .071f, .091f, 1, .058f, .02f, Chrome);
                for (int i = 0; i < 2; i++)
                {
                    jaws[i] = b.Joint(sorting ? "Pincer" : "Bucket shell");
                    jaws[i].SetParent(cradle, false);
                    Jaw(b, i == 0 ? -1 : 1);
                }
                Finish(b, material, sorting ? .066f : .086f, sorting ? .615f : .638f);

                cargo = new GameObject("Suspended scrap").AddComponent<MeshFilter>();
                cargo.transform.SetParent(cradle, false);
                Payload = cargo.gameObject.AddComponent<MeshRenderer>();
                Payload.sharedMaterial = material;
                cargo.gameObject.SetActive(false);
            }

            // A rounded twin-duct craft with a sweeping optical reader.
            Transform Scanner(BikeMesh b)
            {
                b.Dome(-.31f, -.155f, .28f, .32f, .57f, .56f, Ink);
                b.Dome(-.155f, -.075f, .57f, .56f, .625f, .61f, Yellow);
                b.Dome(-.075f, .225f, .625f, .61f, .615f, .61f, Sea);
                b.Dome(.225f, .348f, .615f, .61f, .429f, .433f, Aqua);
                b.Dome(.348f, .35f, .429f, .433f, 0, 0, Teal);
                b.Box(0, .05f, .515f, .707f, .303f, .174f, Ink);
                b.Box(0, .229f, .489f, .827f, .083f, .307f, Yellow);
                b.Box(0, .025f, -.605f, .463f, .16f, .111f, Ink);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(.236f*s, .092f, -.652f, .106f, .107f, .096f, Red);
                    b.Box(.662f*s, 0, 0, .46f, .217f, .344f, Rubber);
                    b.Bar(new Vector3(.235f*s, .26f, -.29f),
                        new Vector3(.513f*s, .40f, -.68f), .107f, Yellow);
                }
                for (int i = 0; i < fans.Length; i++)
                    fans[i] = Fan(b, i == 0 ? -1.018f : 1.018f, 0, .49f, Aqua);
                var reader = b.Joint("Spectrum reader", 0, .347f, -.061f);
                b.Dome(0, .09f, .322f, .322f, .289f, .289f, Ink);
                b.Box(0, .189f, 0, .641f, .238f, .314f, Yellow);
                b.Box(0, .201f, .165f, .56f, .179f, .08f, Ink);
                b.Box(0, .323f, 0, .488f, .05f, .22f, Teal);
                b.lights = true;
                b.Box(0, .201f, .208f, .447f, .061f, .021f, Mint);
                for (int i = -1; i <= 1; i++) b.Box(.139f*i, .353f, 0, .076f, .023f, .146f, Cream);
                b.lights = false;
                return reader;
            }

            // Wide orange engine pods and a striped counterweight give the
            // grab bucket a distinct silhouette even when viewed from above.
            Transform Shovel(BikeMesh b)
            {
                b.Box(0, -.125f, 0, 1.37f, .328f, 1.055f, Ink);
                b.Box(0, .082f, -.05f, 1.212f, .394f, 1.165f, Amber);
                b.Box(0, .249f, -.122f, 1.083f, .196f, .894f, Yellow);
                b.Box(0, .084f, .526f, .806f, .301f, .196f, Ink);
                b.Box(0, .265f, .49f, 1.02f, .08f, .411f, Vermilion);
                b.Box(0, .311f, .49f, .966f, .054f, .388f, Yellow);
                for (int i = -2; i <= 2; i++)
                    b.Bar(new Vector3(.18f*i-.08f, .343f, .354f),
                        new Vector3(.18f*i+.08f, .343f, .627f), .079f, Ink);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s*.839f, -.039f, 0, .518f, .281f, 1.471f, Vermilion);
                    b.Box(s*.829f, .151f, 0, .61f, .146f, .318f, Yellow);
                    b.Box(s*.371f, .36f, -.121f, .184f, .054f, .728f, Ink);
                    for (int j = -2; j <= 2; j++)
                        b.Box(s*.371f, .395f, -.122f+j*.122f, .17f, .046f, .048f, Steel);
                    b.Box(s*.293f, .029f, -.656f, .325f, .192f, .121f, Rubber);
                    b.lights = true;
                    b.Box(s*.293f, .03f, -.729f, .238f, .087f, .046f, Red);
                    b.lights = false;
                }
                for (int i = 0; i < fans.Length; i++)
                    fans[i] = Fan(b, i%2 == 0 ? -.88f : .88f, i < 2 ? -.539f : .539f, .366f, Amber);
                var lamp = b.Joint("Rotating beacon", 0, .35f, -.134f);
                b.Dome(0, .092f, .218f, .218f, .186f, .186f, Rubber);
                b.lights = true;
                b.Dome(.091f, .258f, .143f, .143f, .128f, .128f, Vermilion);
                b.Dome(.258f, .293f, .128f, .128f, 0, 0, Red);
                b.Box(0, .189f, .13f, .14f, .105f, .047f, Cream);
                b.lights = false;
                return lamp;
            }

            static Transform Fan(BikeMesh b, float x, float z, float r, int paint)
            {
                b.Joint("Lift duct", x, .136f, z);
                b.Dome(-.342f, -.174f, r*.63f, r*.63f, r, r, Ink);
                b.Dome(-.174f, .041f, r, r, r, r, paint);
                b.Dome(.041f, .097f, r, r, .83f*r, .83f*r, Cream);
                b.Dome(.097f, -.015f, .83f*r, .83f*r, .80f*r, .80f*r, Steel);
                b.Dome(-.015f, -.015f, .80f*r, .80f*r, 0, 0, Ink);
                var rotor = b.Joint("Impeller", x, .186f, z);
                b.Box(0, 0, 0, r*1.49f, .034f, r*.239f, Chrome);
                b.Box(0, 0, 0, r*.239f, .034f, r*1.49f, Chrome);
                b.Box(0, .027f, 0, r*.424f, .096f, r*.424f, Rubber);
                b.Box(0, .086f, 0, r*.258f, .048f, r*.258f, Yellow);
                return rotor;
            }

            void Jaw(BikeMesh b, int side)
            {
                b.Box(0, .052f, 0, .208f, .258f, .24f, Ink);
                b.Box(0, .05f, .124f, .106f, .12f, .04f, Chrome);
                if (sorting)
                {
                    b.Bar(Vector3.zero, new Vector3(.087f*side, -.47f, 0), .127f, Yellow);
                    b.Bar(new Vector3(.087f*side, -.47f, 0), new Vector3(0, -.80f, 0), .128f, Amber);
                    b.Box(0, -.76f, 0, .146f, .25f, .302f, Ink);
                    b.Box(-.078f*side, -.76f, 0, .045f, .218f, .272f, Sea);
                    return;
                }
                b.Box(0, -.129f, 0, .161f, .167f, .808f, Vermilion);
                b.Box(.046f*side, -.447f, 0, .134f, .526f, .796f, Amber);
                for (int i = -1; i <= 1; i++)
                {
                    b.Box(.128f*side, -.425f, i*.325f, .073f, .547f, .093f, Yellow);
                    b.Bar(new Vector3(.072f*side, -.684f, i*.315f),
                        new Vector3(-.12f*side, -.914f, i*.315f), .118f, Steel);
                }
                b.Box(.045f*side, -.697f, 0, .171f, .127f, .838f, Ink);
            }

            void Carry(Models models, string next)
            {
                if (next == kind) return;
                kind = next;
                cargo.gameObject.SetActive(kind != null);
                if (kind == null) return;
                cargo.sharedMesh = models.PropMesh(kind);
                var bounds = cargo.sharedMesh.bounds;
                // Lay tall appliances on their backs and carry the longest
                // side between the jaws, preserving the original proportions.
                var size = bounds.size;
                bool flat = size.y > 1.5f && size.y > Max(size.x, size.z);
                if (flat) (size.z, size.y) = (size.y, size.z);
                bool along = size.x > size.z;
                if (along) (size.x, size.z) = (size.z, size.x);
                float fit = Min(1.65f, Min(.94f/size.y, Min(1.51f/size.x, 2.27f/size.z)));
                height = size.y*fit;
                halfWidth = size.x*fit*.5f;
                var rotation = Quaternion.Euler(flat ? -90 : 0, along ? 90 : 0, 0);
                cargo.transform.localRotation = rotation;
                cargo.transform.localScale = Vector3.one*fit;
                cargo.transform.localPosition = Vector3.down*(height*.5f) - rotation*bounds.center*fit;
            }

            public void Pose(Game g, Models models, HaulerUnit unit, float dt)
            {
                bool loaded = unit.Loaded;
                bool power = g.PowerReady(id);
                bool active = power && (!unit.off || loaded);
                release = !loaded && kind != null ? .38f : Max(0, release-dt);
                Carry(models, loaded ? unit.cargo.kind : null);
                var position = unit.At(unit.y);
                var travel = position - previous;
                previous = position;
                bool snap = !placed || travel.sqrMagnitude > 9;
                travel.y = 0;
                float t = g.s.time + (sorting ? 1.79f : 3.27f);
                float yaw = 180 - unit.yaw*Rad2Deg;
                float response = snap ? 1 : 1-Exp(-dt*8);
                float motion = snap || dt <= 0 ? 0 : Clamp01(travel.magnitude/(dt*5));
                speed = Lerp(speed, motion, response);
                bank = Lerp(bank, snap ? 0 : Clamp(DeltaAngle(facing, yaw), -9, 9)*speed, response);
                facing = snap ? yaw : MoveTowardsAngle(facing, yaw, dt*360);
                thrust = Lerp(thrust, !power ? 0 : active ? 1 : .32f, response);
                spin = Repeat(spin + dt*thrust*(690 + speed*330 + g.Bonus(id)*42), 720);
                for (int i = 0; i < fans.Length; i++)
                    fans[i].localRotation = Quaternion.Euler(0, i*31 + (i == 0 || i == 3 ? spin : -spin), 0);
                if (sorting)
                    sweep = Lerp(sweep, !active ? 0 : unit.target != 0 || loaded ? 8 : 65, response);
                instrument.localRotation = Quaternion.Euler(0, sorting ? sweep*Sin(t*2.8f) : spin*.5f, 0);
                Blink(t, !active);
                position.y += .048f*Sin(t*4.5f)*thrust;
                var tilt = Quaternion.Euler(speed*7, 0, -bank);
                actor.SetPositionAndRotation(position, Quaternion.Euler(0, facing, 0)*tilt);

                float clearance = position.y - g.ground.Get(unit.x, unit.z);
                float low = SmoothStep(0, 1, InverseLerp(3.1f, 1.65f, clearance));
                float reach = active && unit.target != 0 ? low : 0;
                float open = Max(reach, Clamp01(release*6));
                float gap = loaded ? halfWidth+.084f : .345f+.49f*open;
                float angle = loaded ? 0 : 12+open*23;
                float depth = loaded ? height : .54f;
                float drop = loaded ? Lerp(Max(.76f, 1.4f-height), 1.58f-height, low) : .54f+.47f*reach;
                extension = snap ? drop : MoveTowards(extension, drop, dt*3.6f);
                aperture = snap ? gap : MoveTowards(aperture, gap, dt*3.8f);
                spread = snap ? angle : MoveTowards(spread, angle, dt*205);
                if (loaded) aperture = Max(aperture, gap);

                // Keep the load vertical while banking. The tips stop short
                // of the ground on descent, even during the idle oscillation.
                float down = Max(.46f, Min(extension, clearance-depth-.034f));
                cradle.localRotation = Quaternion.Inverse(tilt);
                cradle.localPosition = cradle.localRotation*new Vector3(0, -down, -.065f*speed);
                Link(piston, cradle.localPosition+Vector3.up*.174f, Vector3.down*.194f);
                rail.localScale = new Vector3(2*aperture, 1, 1);
                for (int i = 0; i < jaws.Length; i++)
                {
                    int side = i == 0 ? -1 : 1;
                    jaws[i].localPosition = Vector3.right*(side*aperture);
                    jaws[i].localRotation = Quaternion.Euler(0, 0, side*spread);
                    jaws[i].localScale = new Vector3(1, Max(.23f, depth), 1);
                }
                placed = true;
            }
        }
    }
}
