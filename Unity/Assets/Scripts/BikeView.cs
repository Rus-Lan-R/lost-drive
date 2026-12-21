using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        CourierBike bike;

        void BikeFrame(bool visible, Vector3 position, float yaw, float distance, float speed,
            int variant, bool carrying, float greeting)
        {
            if (!visible)
            {
                if (bike != null && bike.root.gameObject.activeSelf) bike.root.gameObject.SetActive(false);
                return;
            }
            if (bike == null || bike.variant != variant)
            {
                DisposeBike();
                bike = new CourierBike(root, silhouette, variant);
            }
            if (!bike.root.gameObject.activeSelf) bike.root.gameObject.SetActive(true);
            bike.Pose(g.ground, position, yaw, distance, speed, carrying, greeting);
        }

        void DisposeBike()
        {
            if (bike == null) return;
            Object.Destroy(bike.root.gameObject);
            Object.Destroy(bike.mesh);
            bike = null;
        }

        // Rigid weights batch the articulated rider, both wheels and the bike into
        // one draw. A small second submesh holds only the night lights.
        sealed class CourierBike
        {
            public readonly Transform root;
            public readonly int variant;
            public readonly Mesh mesh;
            readonly Transform front, rear, crank, body, pack, head;
            readonly Transform[] thighs = new Transform[2], shins = new Transform[2],
                shoes = new Transform[2], sleeves = new Transform[2], arms = new Transform[2];
            const float Wheel = .43f, Axle = .73f, Throw = .17f;
            const int Ink = 0x222435, Tyre = 0x322e40, White = 0xfff5d7, Gold = 0xffbe1a,
                Lime = 0xb6ed45, Chrome = 0xb7c9d6, Pants = 0x314067;
            readonly int suit, bag, skin, hair;

            public CourierBike(Transform parent, Material material, int variant)
            {
                this.variant = variant;
                suit = variant == 0 ? 0x04bcc0 : variant == 1 ? 0xff4777 : 0x8362eb;
                bag = variant == 0 ? 0xf33944 : variant == 1 ? 0x18b5bb : 0xff9815;
                skin = variant == 0 ? 0xffac68 : variant == 1 ? 0xbd673f : 0xffc386;
                hair = variant == 0 ? 0x52233a : variant == 1 ? 0x352238 : 0xc3471c;
                root = new GameObject("Bicycle courier").transform;
                root.SetParent(parent, false);

                var b = new BikeMesh(root);
                Frame(b);
                rear = b.Joint("Rear wheel", 0, Wheel, -Axle);
                Rim(b);
                front = b.Joint("Front wheel", 0, Wheel, Axle);
                Rim(b);
                crank = b.Joint("Pedals", 0, .445f, -.025f);
                b.Box(0, 0, 0, .41f, .075f, .075f, Ink);
                for (int i = 0; i < 2; i++)
                {
                    int side = i * 2 - 1;
                    b.Box(side*.18f, side*Throw/2, 0, .045f, Throw, .056f, Chrome);
                    thighs[i] = b.Joint("Thigh");
                    b.Box(0,.48f,0,.193f,1.12f,.205f,Pants);
                    shins[i] = b.Joint("Shin");
                    b.Box(0,.5f,0,.163f,1.12f,.164f,Ink);
                    b.Box(0,.76f,0,.17f,.18f,.17f,White);
                    shoes[i] = b.Joint("Trainer");
                    b.Box(0,.077f,-.02f,.187f,.13f,.315f,bag);
                    b.Box(0,.025f,-.02f,.20f,.055f,.33f,White);
                    b.Box(0,-.018f,0,.235f,.046f,.19f,Ink);
                    sleeves[i] = b.Joint("Sleeve");
                    b.Box(0,.44f,0,.2f,1.24f,.213f,suit);
                    b.Box(0,.85f,0,.209f,.19f,.22f,White);
                    arms[i] = b.Joint("Forearm");
                    b.Box(0,.48f,0,.15f,1.15f,.157f,skin);
                    b.Box(0,.97f,0,.189f,.53f,.185f,Ink);
                    b.Box(0,1.184f,0,.177f,.16f,.17f,Gold);
                    b.Box(0,.82f,0,.197f,.14f,.196f,Gold);
                }
                body = b.Joint("Jacket");
                b.Box(0,.066f,0,.52f,.19f,.37f,Pants);
                b.Box(0,.33f,0,.608f,.46f,.40f,suit);
                b.Box(0,.51f,0,.63f,.124f,.43f,bag);
                b.Box(0,.242f,.202f,.036f,.375f,.027f,White);
                foreach (int sign in new[]{-1,1})
                {
                    b.Box(sign*.212f,.337f,.208f,.082f,.46f,.048f,Ink);
                    b.Box(sign*.212f,.29f,.232f,.104f,.071f,.034f,Gold);
                    b.Box(sign*.212f,.54f,-.102f,.082f,.068f,.601f,Ink);
                    b.Box(sign*.212f,.39f,-.322f,.082f,.28f,.261f,Ink);
                }
                head = b.Joint("Helmet");
                Helmet(b);
                pack = b.Joint("Insulated bag");
                Backpack(b);

                mesh = b.Finish(material);
            }

            void Frame(BikeMesh b)
            {
                var bb = new Vector3(0,.445f,-.025f);
                var fork = new Vector3(0,.928f,.526f);
                var tube = new Vector3(0,.917f,-.206f);
                b.Bar(bb,tube,.105f,bag);
                b.Bar(bb,fork,.103f,suit);
                b.Bar(tube,fork,.083f,suit);
                b.Bar(tube,new Vector3(0,1.044f,-.237f),.066f,Chrome);
                b.Box(0,1.01f,-.212f,.283f,.09f,.392f,Ink);
                b.Bar(fork,new Vector3(0,1.222f,.48f),.076f,Chrome);
                b.Box(0,1.215f,.485f,.945f,.067f,.078f,Ink);
                for (int side=-1;side<=1;side+=2)
                {
                    var axle = new Vector3(side*.096f,Wheel,-Axle);
                    b.Bar(axle,bb,.049f,suit);
                    b.Bar(axle,tube,.052f,bag);
                    b.Bar(new Vector3(side*.096f,Wheel,Axle),
                        new Vector3(side*.082f,fork.y,fork.z),.066f,suit);
                    b.Box(side*.383f,1.215f,.485f,.213f,.09f,.092f,Gold);
                }
                b.Box(0,1.114f,.604f,.2f,.19f,.22f,Ink);
                b.Box(0,.908f,-.715f,.19f,.13f,.105f,Ink);
                b.Bar(new Vector3(0,.92f,-.72f),tube,.043f,Chrome);
                b.lights = true;
                b.Box(0,1.114f,.724f,.162f,.145f,.052f,0xfff5aa);
                b.Box(0,.908f,-.78f,.154f,.096f,.054f,0xff3630);
                b.lights = false;
            }

            void Rim(BikeMesh b)
            {
                // Open centre, white sidewalls and one amber reflector per wheel.
                const int n = 18;
                for (int i=0;i<n;i++)
                {
                    float a=i*2*PI/n, c=(i+1)*2*PI/n;
                    Vector3 u = new Vector3(0,Cos(a),Sin(a)), v = new Vector3(0,Cos(c),Sin(c));
                    var x = Vector3.right*.061f;
                    b.Quad(u*Wheel-x,v*Wheel-x,v*Wheel+x,u*Wheel+x,Tyre);
                    b.Quad(u*.324f+x,v*.324f+x,v*.324f-x,u*.324f-x,Ink);
                    for (int side=-1;side<=1;side+=2)
                    {
                        var d = x*side;
                        Vector3 r = side>0?u:v, t = side>0?v:u;
                        b.Quad(r*.36f+d,r*Wheel+d,t*Wheel+d,t*.36f+d,Tyre);
                        b.Quad(r*.324f+d,r*.36f+d,t*.36f+d,t*.324f+d,White);
                    }
                    if (i%3==0) b.Bar(Vector3.zero,u*.33f,.025f,Chrome);
                }
                b.Box(0,.244f,0,.068f,.108f,.094f,Gold);
                b.Box(0,0,0,.262f,.116f,.116f,Ink);
            }

            void Helmet(BikeMesh b)
            {
                b.Box(0,0,-.045f,.711f,.531f,.57f,hair);
                b.Box(0,0,.059f,.658f,.477f,.533f,skin);
                b.Box(0,-.055f,.342f,.092f,.064f,.062f,0xe67745);
                b.Box(0,-.136f,.332f,.193f,.079f,.031f,Ink);
                b.Box(0,-.15f,.35f,.113f,.031f,.018f,0xff5b48);
                b.Box(0,-.106f,.352f,.154f,.026f,.018f,White);
                for(int s=-1;s<=1;s+=2)
                {
                    b.Box(s*.344f,-.053f,.065f,.089f,.139f,.139f,skin);
                    b.Box(s*.327f,-.021f,.188f,.05f,.408f,.08f,Ink);
                    b.Box(s*.101f,-.108f,.332f,.036f,.049f,.031f,Ink);
                    b.Box(s*.151f,.02f,.338f,.077f,.131f,.034f,Ink);
                    b.Box(s*.151f-.009f,.051f,.362f,.028f,.035f,.013f,White);
                    b.Box(s*.231f,-.063f,.331f,.084f,.046f,.022f,0xe96756);
                }
                b.Box(0,.167f,.301f,.745f,.048f,.314f,Gold);
                b.Dome(.102f,.20f,.439f,.447f,.449f,.455f,Ink);
                b.Dome(.173f,.285f,.457f,.465f,.433f,.446f,suit);
                b.Dome(.285f,.404f,.433f,.446f,.344f,.373f,suit);
                b.Dome(.404f,.472f,.344f,.373f,.171f,.186f,suit);
                b.Dome(.472f,.476f,.171f,.186f,0,0,White);
                for(int s=-1;s<=1;s+=2)
                {
                    b.Box(s*.193f,.432f,0,.068f,.043f,.28f,Ink);
                    b.Box(s*.466f,.218f,0,.038f,.067f,.21f,White);
                    if(variant==1) b.Bar(new Vector3(s*.236f,.389f,0),
                        new Vector3(s*.298f,.593f,-.162f),.14f,bag);
                }
                if(variant==0) b.Box(0,.489f,0,.089f,.055f,.337f,bag);
                if(variant==2) b.Box(0,.506f,-.056f,.201f,.155f,.195f,Gold);
            }

            void Backpack(BikeMesh b)
            {
                b.Box(0,0,0,.823f,.818f,.62f,bag);
                b.Box(0,.251f,0,.838f,.069f,.641f,Ink);
                b.Box(0,.352f,0,.87f,.157f,.686f,bag);
                b.Box(0,-.355f,0,.842f,.115f,.647f,Ink);
                b.Box(0,-.245f,0,.831f,.052f,.632f,White);
                // A chunky apple on the lid and both flanks reads from overhead.
                for(int s=-1;s<=1;s+=2)
                {
                    b.Box(s*.421f,.016f,0,.022f,.217f,.29f,White);
                    b.Box(s*.421f,-.09f,0,.022f,.075f,.183f,White);
                    b.Box(s*.421f,.156f,.056f,.028f,.1f,.108f,Lime);
                    b.Box(s*.098f,.438f,-.033f,.154f,.025f,.21f,White);
                    b.Box(s*.098f,.017f,-.319f,.159f,.206f,.021f,White);
                    b.Box(s*.34f,-.034f,-.321f,.056f,.398f,.03f,Ink);
                }
                b.Box(0,.437f,-.082f,.246f,.025f,.22f,White);
                b.Box(0,-.035f,-.318f,.248f,.216f,.021f,White);
                b.Box(.081f,.441f,.152f,.145f,.034f,.091f,Lime);
                b.Box(.079f,.187f,-.323f,.123f,.079f,.025f,Lime);
            }
            // All joints are in bicycle coordinates. Opposing pedals are driven by
            // travelled metres, so slowing to park also slows feet and wheels.
            public void Pose(Ground ground,Vector3 point,float yaw,float distance,float speed,bool loaded,float greeting)
            {
                // The last stretch to the player can be on a steep pile.
                float x=Axle*Sin(yaw*Deg2Rad), z=-Axle*Cos(yaw*Deg2Rad);
                float frontY=ground.Get(point.x+x,-point.z+z), rearY=ground.Get(point.x-x,-point.z-z);
                float tilt=Clamp(Atan2(rearY-frontY,2*Axle)*Rad2Deg,-38,38);
                point.y=Max(point.y,(frontY+rearY)*.5f+.025f);
                float spin = distance / Wheel;
                float phase = spin * .49f;
                float ride = Clamp01(Abs(speed) / 1.5f);
                float wave = Sin(PI * Clamp01(greeting));
                float sway = Sin(phase) * ride;
                root.SetPositionAndRotation(point, Quaternion.Euler(tilt,yaw,1.8f*sway));
                front.localRotation = rear.localRotation = Quaternion.AngleAxis(spin*Rad2Deg,Vector3.right);
                crank.localRotation = Quaternion.AngleAxis(phase*Rad2Deg,Vector3.right);
                Vector3 hip = new Vector3(.021f*sway,1.037f+.016f*ride*Cos(phase*2),-.218f);
                body.localPosition = hip;
                body.localRotation = Quaternion.Euler(17+6*ride-10*wave,0,-3*sway);
                head.localPosition = hip + body.localRotation * new Vector3(0,.789f,.14f);
                head.localRotation = Quaternion.Euler(-14+5*ride+wave*(-10+Sin(4*PI*greeting)*6),
                    24*wave,5*wave-3*sway);
                pack.localPosition = hip + body.localRotation * new Vector3(0,.29f,-.625f);
                pack.localRotation = Quaternion.Euler(5+4*ride-14*wave,0,-3*sway);
                pack.localScale = loaded ? Vector3.one : new Vector3(1,.75f,.82f);

                for (int i=0;i<2;i++)
                {
                    int s = i*2-1;
                    Vector3 pedal = crank.localPosition + crank.localRotation * new Vector3(.208f*s,Throw*s,0);
                    shoes[i].localPosition = pedal;
                    Vector3 ankle = pedal + new Vector3(0,.09f,-.075f);
                    Vector3 leg = hip + Vector3.right*(.187f*s);
                    Vector3 knee = Bend(leg,ankle,new Vector3(.14f*s,0,1),.36f);
                    Link(thighs[i],leg,knee);
                    Link(shins[i],knee,ankle);

                    Vector3 shoulder = hip + body.localRotation * new Vector3(.343f*s,.459f,0);
                    Vector3 grip = new Vector3(.393f*s,1.215f,.485f);
                    float lift = i==1 ? SmoothStep(0,1,Min(1,1.6f*wave)) : 0;
                    Vector3 hand = Vector3.Lerp(grip,new Vector3(.727f+.108f*Sin(greeting*6*PI),
                        2.043f,.196f),lift);
                    Vector3 elbow = Bend(shoulder,hand,new Vector3(s,-1,-.4f),.32f);
                    Link(sleeves[i],shoulder,elbow);
                    Link(arms[i],elbow,hand);
                }
            }

            static Vector3 Bend(Vector3 a,Vector3 b,Vector3 pole,float length)
            {
                Vector3 delta = b - a;
                float height = Sqrt(Max(0,length*length-delta.sqrMagnitude*.25f));
                return (a+b)*.5f + Vector3.ProjectOnPlane(pole,delta).normalized*height;
            }

            static void Link(Transform bone,Vector3 a,Vector3 b)
            {
                bone.localPosition = a;
                bone.localScale = new Vector3(1,(b-a).magnitude,1);
                bone.localRotation = Quaternion.FromToRotation(Vector3.up,b-a);
            }
        }

        // Construction only, no generated geometry or managed arrays per frame.
        sealed class BikeMesh
        {
            readonly List<Transform> joints = new List<Transform>();
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> triangles = new List<int>(), bulbs = new List<int>();
            readonly List<BoneWeight> weights = new List<BoneWeight>();
            public bool lights;

            public BikeMesh(Transform root) { joints.Add(root); }

            public Transform Joint(string name,float x=0,float y=0,float z=0)
            {
                var t = new GameObject(name).transform;
                t.SetParent(joints[0],false);
                t.localPosition = new Vector3(x,y,z);
                joints.Add(t);
                return t;
            }

            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)
            {
                int start=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                var tint=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
                var weight=new BoneWeight{boneIndex0=joints.Count-1,weight0=1};
                for(int i=0;i<4;i++) { colors.Add(tint); weights.Add(weight); }
                var faces=lights?bulbs:triangles;
                faces.Add(start); faces.Add(start+1); faces.Add(start+2);
                faces.Add(start); faces.Add(start+2); faces.Add(start+3);
            }

            void Face(Vector3 p,Vector3 u,Vector3 v,int color)
            {
                Quad(p-u-v,p+u-v,p+u+v,p-u+v,color);
            }

            void Cuboid(Vector3 p,Vector3 x,Vector3 y,Vector3 z,int color)
            {
                Face(p+x,y,z,color); Face(p-x,z,y,color);
                Face(p+y,z,x,color); Face(p-y,x,z,color);
                Face(p+z,x,y,color); Face(p-z,y,x,color);
            }

            public void Box(float x,float y,float z,float w,float h,float d,int color)
            {
                Cuboid(new Vector3(x,y,z),Vector3.right*(w*.5f),
                    Vector3.up*(h*.5f),Vector3.forward*(d*.5f),color);
            }

            public void Bar(Vector3 a,Vector3 b,float width,int color)
            {
                var rot=Quaternion.FromToRotation(Vector3.up,b-a);
                Cuboid((a+b)*.5f, rot*Vector3.right*(width*.5f),
                    (b-a)*.5f, rot*Vector3.forward*(width*.5f),color);
            }

            public void Dome(float y,float top,float x,float z,float tx,float tz,int color)
            {
                for(int i=0;i<14;i++)
                {
                    float a=2*PI*i/14, b=2*PI*(i+1)/14;
                    Quad(new Vector3(x*Cos(a),y,z*Sin(a)),new Vector3(tx*Cos(a),top,tz*Sin(a)),
                        new Vector3(tx*Cos(b),top,tz*Sin(b)),new Vector3(x*Cos(b),y,z*Sin(b)),color);
                }
            }

            public Mesh Finish(Material material)
            {
                var mesh=new Mesh {name="Courier"};
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.subMeshCount=2;
                mesh.SetTriangles(triangles,0);
                mesh.SetTriangles(bulbs,1);
                mesh.RecalculateNormals();
                // Each vertex was authored in its own joint's local coordinates.
                var bind=new Matrix4x4[joints.Count];
                for(int i=0;i<bind.Length;i++) bind[i]=Matrix4x4.identity;
                mesh.bindposes=bind;
                mesh.boneWeights=weights.ToArray();
                var renderer=joints[0].gameObject.AddComponent<SkinnedMeshRenderer>();
                renderer.bones=joints.ToArray();
                renderer.rootBone=joints[0];
                renderer.sharedMesh=mesh;
                renderer.quality=SkinQuality.Bone1;
                renderer.sharedMaterials=new[]{material,material};
                renderer.localBounds=new Bounds(new Vector3(0,1.25f,0),new Vector3(2.5f,3,3));
                var lit=new MaterialPropertyBlock();
                lit.SetFloat("_LDVisibility",1.32f);
                renderer.SetPropertyBlock(lit,1);
                return mesh;
            }
        }
    }
}
