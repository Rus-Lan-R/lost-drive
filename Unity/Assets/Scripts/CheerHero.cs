using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        CheerStage cheerStage;

        // The victory screen pauses the yard, but this independent rig can move.
        public Texture CheerPortrait(float elapsed)
        {
            cheerStage ??= new CheerStage(root, hero, models);
            cheerStage.Pose(elapsed);
            return cheerStage.image;
        }

        public void EndCheer()
        {
            cheerStage?.Dispose();
            cheerStage = null;
        }

        sealed class CheerStage
        {
            const float Span = 2.96f;
            readonly Transform stage, actor, body, head, eyes, leftArm, rightArm, grip, leftBoot, rightBoot, disk;
            readonly Camera camera;
            readonly Material paint;
            public readonly RenderTexture image;

            public CheerStage(Transform parent, Transform player, Models models)
            {
                // Place this tiny studio beyond the yard camera's far plane.
                stage = new GameObject("Victory portrait").transform;
                stage.SetParent(parent, false);
                stage.localPosition = Vector3.up * 180;
                image = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
                    { name = "Lost Drive portrait", filterMode = FilterMode.Bilinear };
                camera = new GameObject("Portrait camera").AddComponent<Camera>();
                camera.transform.SetParent(stage, false);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.orthographic = true;
                camera.orthographicSize = Span * .5f;
                camera.aspect = 1;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 9;
                camera.allowHDR = camera.allowMSAA = camera.useOcclusionCulling = false;
                camera.transform.localRotation = Quaternion.Euler(5, 0, 0);
                camera.transform.localPosition = Vector3.up * (.42f * Span) - camera.transform.forward * 5;
                camera.targetTexture = image;
                camera.depth = -10;

                // Copy only the existing joints, sharing all meshes, including the
                // player's purchased boots. Creating a second player through the
                // model factory would redirect the live animation controller.
                actor = Object.Instantiate(player, stage, false);
                actor.gameObject.SetActive(true);
                body = actor.Find("body");
                head = body.Find("head");
                eyes = head.Find("eyes");
                leftArm = body.Find("leftArm");
                rightArm = body.Find("rightArm");
                leftBoot = body.Find("leftLeg");
                rightBoot = body.Find("rightLeg");
                grip = rightArm.Find("grip");
                grip.gameObject.SetActive(false);
                body.Find("pack").localRotation = Quaternion.identity;
                disk = models.Create("disk").transform;
                disk.SetParent(stage, false);
                disk.localScale = Vector3.one * 1.28f;

                paint = new Material(Resources.Load<Shader>("CheerHero"));
                var block = new MaterialPropertyBlock();
                foreach (var mesh in stage.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mesh.sharedMaterial = paint;
                    mesh.shadowCastingMode = ShadowCastingMode.Off;
                    mesh.receiveShadows = false;
                    block.SetFloat("_PortraitPart", mesh.transform == head ? 1 : mesh.transform == disk ? 2 : 0);
                    mesh.SetPropertyBlock(block);
                }
            }

            static float Ramp(float t, float a, float b) => SmoothStep(0, 1, (t-a)/(b-a));
            static float Jump(float t, float launch, float land)
            {
                float age = Clamp01((t-launch)/(land-launch));
                return 4 * age * (1-age);
            }

            public void Pose(float t)
            {
                float first = Jump(t, .18f, .78f), second = Jump(t, .93f, 1.39f);
                float lift = first + .68f * second;
                float crouch = Ramp(t, 0, .12f) - Ramp(t, .12f, .19f)
                    + .73f * (Ramp(t, .76f, .835f) - Ramp(t, .835f, .94f))
                    + .6f * (Ramp(t, 1.37f, 1.46f) - Ramp(t, 1.46f, 1.61f));
                float raise = Ramp(t, .12f, .43f);
                float pump = Ramp(t, 1.45f, 1.68f) - Ramp(t, 1.68f, 1.92f);
                float settle = Ramp(t, 1.98f, 2.62f);
                float breath = Sin(t * 3.4f);
                float yaw = -13 + 8 * first - 6 * second + 1.6f * breath;
                actor.localRotation = Quaternion.Euler(0, yaw, 0);
                actor.localPosition = Vector3.up * (Span * (.13f * first + .076f * second));
                body.localPosition = Vector3.up * (.645f - .121f * crouch + .008f * breath);
                body.localRotation = Quaternion.Euler(-13 * crouch + 5 * lift, 0,
                    2.4f * raise + 4 * first - 6 * second - 5 * pump);
                // A glance at the recovered disk, followed by eye contact.
                float glance = 1 - Ramp(t, .16f, .39f) + Ramp(t, 1.48f, 1.74f) - Ramp(t, 1.92f, 2.32f);
                head.localRotation = Quaternion.Euler(4 + 5 * lift + 2 * breath - 5 * crouch,
                    -yaw * .53f - 18 * glance, -4 * raise + 5 * pump + breath);
                float blink = 1 - .94f * (Ramp(t, .74f, .8f) - Ramp(t, .835f, .9f));
                if (t > 2.7f) blink = Lerp(.08f, 1, SmoothStep(0, 1, Abs(Repeat(t, 3.8f) - .25f) * 17));
                eyes.localScale = new Vector3(1, blink, 1);
                eyes.localPosition = Vector3.up * (.059f * (1 - blink));

                // Flex the fixed-length boots under the jacket on compression.
                leftBoot.localPosition = new Vector3(-.164f, .12f * crouch, 0);
                rightBoot.localPosition = new Vector3(.164f, .12f * crouch, 0);
                leftBoot.localRotation = Quaternion.Euler(31 * first - 23 * second, 9, -6 - 25 * lift);
                rightBoot.localRotation = Quaternion.Euler(-33 * first + 30 * second, -9, 7 + 21 * lift);
                leftArm.localRotation = Quaternion.AngleAxis(-14 - 110 * raise - 10 * lift +
                    37 * crouch * raise + 55 * pump + 23 * settle - breath * 3, Vector3.forward)
                    * Quaternion.Euler(-9, 0, 0);
                rightArm.localRotation = Quaternion.AngleAxis(46 + 69 * raise + 4 * lift -
                    12 * crouch - 4 * settle + 2 * breath, Vector3.forward) * Quaternion.Euler(-13, 0, 0);
                // Pin the short edge to the glove while the wrist counter-rotates
                // to present the platter face to the viewer.
                var wrist = Quaternion.AngleAxis(-10 - 8 * lift + 4 * breath, Vector3.forward)
                    * Quaternion.Euler(-83, -14 + 6 * breath, 0);
                disk.SetPositionAndRotation(grip.position + wrist * new Vector3(0, -.078f, .367f), wrist);
                paint.SetFloat("_CheerTime", t);
            }

            public void Dispose()
            {
                stage.gameObject.SetActive(false);
                camera.targetTexture = null;
                image.Release();
                Object.Destroy(image);
                Object.Destroy(paint);
                Object.Destroy(stage.gameObject);
            }
        }
    }
}
