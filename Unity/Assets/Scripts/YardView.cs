using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView : System.IDisposable
    {
        readonly Game g;
        readonly Transform root, hero, truck;
        readonly Vector3 binAxis;
        readonly Material mat, outline, silhouette;
        readonly MaterialPropertyBlock glow=new MaterialPropertyBlock();
        readonly Material[] plain, highlighted;
        readonly Dictionary<int, MeshRenderer> selectable=new Dictionary<int, MeshRenderer>();
        readonly Dictionary<int, int> lit=new Dictionary<int, int>();
        public Piece selected,hovered;
        public bool WatchingBike=>watchBike&&g.s.foodTrip.riding&&g.s.foodTrip.elapsed<CourierRoute.Outbound+2.55f;
        public bool ShowingDelivery => WatchingBike || follow && g.s.hasTrip &&
            g.s.trip.elapsed<TruckRoute.DropTime(g.s.trip)+2.2f;
        readonly GroundView terrain;
        readonly Models models;
        public readonly Camera cam;
        readonly Light sun;
        readonly Dictionary<string, Transform> buildings = new Dictionary<string, Transform>();
        readonly Dictionary<int, Transform> objects = new Dictionary<int, Transform>();
        readonly HashSet<int> seen = new HashSet<int>();
        readonly List<int> expired = new List<int>();
        public float angle, zoom = 1;
        public bool follow,watchBike;
        public Pos fleetCamera;
        Vector3 center;
        float pitch=43, gait;
        struct Fleck { public Transform t; public Vector3 v; public float age, life, size; }
        readonly Fleck[] flecks = new Fleck[76];
        int dustIndex, trackIndex;
        readonly Transform[] tracks = new Transform[24];
        readonly Mesh pebble;
        readonly Material tread, sand;
        public void Inspect(Pos point,float radius=0,float elevation=0)
        {
            // Look down on the extended work area so the far slope stays in view.
            var rot=Quaternion.Euler(radius>0?63:pitch,angle,0);
            center=point.At(g.ground.Get(point.x,point.z)+radius*.23f+elevation);
            cam.orthographicSize=radius>0 ? Max(radius*1.67f,(radius+.7f)/cam.aspect) :
                Max(7.7f,5.7f/cam.aspect);
            cam.transform.SetPositionAndRotation(center-rot*Vector3.forward*34,rot);
            Pieces();
        }

        // The placement editor owns the camera while the yard keeps moving.
        public void PanPlacement(Vector2 input, float dt)
        {
            if (input.sqrMagnitude < .0001f) return;
            var delta = Quaternion.Euler(0,angle,0) * new Vector3(input.x,0,input.y);
            var next = center + delta * (12f * Min(dt,.08f));
            var at = PlacementPan.Constrain(new Vector2(next.x,-next.z),g.North);
            next = new Vector3(at.x,center.y,-at.y);
            if (next == center) return;
            cam.transform.position += next-center;
            center = next;
            Pieces();
        }

        Transform Place(string name, Vector3 point, float yaw=0)
        {
            Transform t = models.Create(name).transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            if(name=="hero"||name=="cart"||Vehicle(name))
                foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial=silhouette;
            return t;
        }
        public YardView(Game game, Transform parent)
        {
            g=game;
            root=new GameObject("Lost Drive").transform;
            root.SetParent(parent,false);
            mat=new Material(Resources.Load<Shader>("LostDrive"));
            silhouette=new Material(mat);
            silhouette.SetFloat("_LDVisibility",.46f);
            outline=new Material(Resources.Load<Shader>("Outline"));
            plain=new[]{mat};
            highlighted=new[]{mat,outline};
            terrain=new GroundView(g.ground,root,mat);
            models=new Models(mat);
            hero=Place("hero",Vector3.zero);
            truck=Place("truck",gate.At(0),-65);
            Place("grocer",Game.Grocer.At(0));
            BuildSaucer();
            Place("trailer",trailer.At(0),-7);
            binAxis=Place("recycler",bin.At(0),-26).right;
            Place("gate",YardObstacles.Entrance.At(0),58);
            var rig=new GameObject("Yard camera");
            rig.transform.SetParent(root,false);
            cam=rig.AddComponent<Camera>();
            rig.AddComponent<AudioListener>();
            cam.orthographic=true;
            cam.nearClipPlane=.3f;
            cam.farClipPlane=95;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.allowHDR=false;
            var lightObj=new GameObject("Late sunlight");
            lightObj.transform.SetParent(root,false);
            sun=lightObj.AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.88f;
            sun.shadowBias=.035f;
            sun.shadowNormalBias=.24f;
            sun.transform.rotation=Quaternion.Euler(48,122,0);
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowDistance=62;
            QualitySettings.shadowCascades=0;
            QualitySettings.shadowResolution=ShadowResolution.High;
            QualitySettings.antiAliasing=2;
            RenderSettings.sun=sun;
            pebble=new Mesh {name="Dust"};
            pebble.vertices=new[]{Vector3.up,Vector3.right,Vector3.forward,Vector3.left,Vector3.back,Vector3.down};
            pebble.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};
            pebble.colors=new[]{Color.white,Color.white,Color.white,Color.white,Color.white,Color.white};
            pebble.RecalculateNormals();
            sand=new Material(mat); sand.SetColor("_Tint",new Color32(236,166,99,255));
            tread=new Material(mat); tread.SetColor("_Tint",new Color32(152,94,64,255));
            center=g.p.At(g.p.y)+Vector3.forward*1.6f;
            // Reuse the deck's scratch buffers after its upload. Reserve space
            // for six hard-edged faces per fragment even in a yard without belts.
            vertices.Capacity=colors.Capacity=shards.Length*24;
            triangles.Capacity=shards.Length*36;
            sliding=LineMesh("Sliding scrap",mat);
            g.dust=Dust;
            g.slide=Slide;
            Frame(0);
        }
        Transform Chip(Material m)
        {
            Transform t=new GameObject("Grit").transform;
            t.SetParent(root,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=pebble;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=m;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }
        public void Footprint(bool rightFoot)
        {
            if (Vehicle(g.s.tool)) return;
            var t=tracks[trackIndex] ?? (tracks[trackIndex]=Chip(tread));
            t.localScale=new Vector3(.095f,.024f,.165f);
            t.rotation=hero.rotation;
            var at=hero.position+t.right*(rightFoot?.16f:-.16f);
            at.y=g.ground.Get(at.x,-at.z)+.01f;
            t.position=at;
            trackIndex=(trackIndex+1)%tracks.Length;
            if(g.motion.loose<.4f)return;
            var kick=hero.forward*g.motion.forward-hero.right*g.motion.side;
            for(int i=0;i<4;i++)
            {
                ref Fleck f=ref flecks[dustIndex];
                if(f.t==null) f.t=Chip(sand);
                f.life=Random.Range(.23f,.43f);
                f.age=0;
                f.size=Random.Range(.075f,.155f);
                f.v=kick*Random.Range(.45f,1.35f)+hero.right*Random.Range(-1.4f,1.4f)+Vector3.up*Random.Range(1.6f,2.35f);
                f.t.position=at+Vector3.up*.12f;
                f.t.gameObject.SetActive(true);
                dustIndex=(dustIndex+1)%flecks.Length;
            }
        }
        void Dust(Pos p,float radius)
        {
            for(int i=0;i<Min(30,9*radius);i++)
            {
                ref Fleck f=ref flecks[dustIndex];
                if(f.t==null) f.t=Chip(sand);
                f.life=Random.Range(.27f,.61f);
                f.age=0;
                f.size=Random.Range(.06f,.18f);
                f.v=Random.insideUnitSphere*2.1f+Vector3.up*2;
                f.t.position=p.At(g.ground.Get(p.x,p.z)+.27f)+Random.insideUnitSphere*radius*.5f;
                f.t.gameObject.SetActive(true);
                dustIndex=(dustIndex+1)%flecks.Length;
            }
        }

        // One bounded batch of visual chips. Ground.Transfer has already moved
        // their volume, so they never become collectible pieces or change a save.
        struct Shard
        {
            public Vector3 position,velocity,extent;
            public Vector2 landing;
            public Quaternion rotation;
            public float spin,settling,glide;
            public Color32 tint;
            public bool bounced;
        }
        readonly Mesh sliding;
        readonly Shard[] shards=new Shard[48];
        const float ShardGravity=13f, SettleTime=.19f;
        int shardCount;
        // Painted metal, timber and rubble from the heap palette.
        static readonly int[] shardColors={
            0x3f7394,0x609e96,0xc5c8c8,0xfce6b0,0xe7a335,0xca5c42,
            0x484358,0x908e9d,0xdca15e,0xb57d52,0xcd8662,0x777483
        };
        bool ShardVisible(Vector3 at)
        {
            var v=cam.WorldToViewportPoint(at);
            return v.z>0 && v.z<cam.farClipPlane && v.x>-.025f && v.x<1.025f && v.y>-.025f && v.y<1.025f;
        }
        void Slide(float x,float z,float y,float dx,float dz)
        {
            if(shardCount==shards.Length)return;
            var source=new Vector3(x,y+.16f,-z);
            if(!ShardVisible(source))return;
            var offset=new Vector3(dx,0,-dz);
            float distance=offset.magnitude;
            if(distance<.001f)return;
            var downhill=offset/distance;
            var axle=Vector3.Cross(Vector3.up,downhill);
            ref var f=ref shards[shardCount++];
            f.position=source+axle*Random.Range(-.11f,.11f);
            f.glide=0;
            if(distance>Ground.Cell)
            {
                // Spill over a roller: brake horizontally as the chip falls
                // towards the actual receiving cell. Even with a deep pit on
                // the far side, leave at most 10 cm of travel by the time
                // the chip has dropped 30 cm below its starting height.
                float drop=Max(0,y-g.ground.Get(x+dx,z+dz));
                float lift=Random.Range(2.2f,2.8f)+distance*.2f;
                float FallTime(float h)=>(lift+Sqrt(lift*lift+2*ShardGravity*h))/ShardGravity;
                f.glide=Min(FallTime(drop),FallTime(.3f)/(1-Sqrt(.1f/distance)));
                f.landing=new Vector2(x+dx,-z-dz);
                f.velocity=Vector3.up*lift;
            }
            else
                f.velocity=downhill*Random.Range(1.1f,2.1f)+axle*Random.Range(-.29f,.29f)+
                    Vector3.up*Random.Range(.33f,1.16f);
            f.extent=new Vector3(Random.Range(.09f,.225f),Random.Range(.028f,.082f),Random.Range(.074f,.152f));
            f.rotation=Quaternion.LookRotation(downhill)*Quaternion.Euler(Random.Range(0,180),0,Random.Range(-42,42));
            f.spin=Random.Range(420f,780f);
            int rgb=shardColors[Random.Range(0,shardColors.Length)];
            f.tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            f.settling=0;
            f.bounced=false;
        }
        void SlideFrame(float dt)
        {
            if(shardCount==0)return;
            for(int i=shardCount-1;i>=0;i--)
            {
                ref var f=ref shards[i];
                if(!ShardVisible(f.position) || f.settling>0 && f.settling<=dt)
                {
                    shards[i]=shards[--shardCount];
                    continue;
                }
                if(f.settling>0)f.settling-=dt;
                else
                {
                    if(f.glide>0)
                    {
                        float t=Min(1,dt/f.glide);
                        f.position.x=Lerp(f.position.x,f.landing.x,t*(2-t));
                        f.position.z=Lerp(f.position.z,f.landing.y,t*(2-t));
                        f.glide-=dt;
                    }
                    f.position+=f.velocity*dt-Vector3.up*(.5f*ShardGravity*dt*dt);
                    f.velocity.y-=ShardGravity*dt;
                    f.rotation*=Quaternion.Euler(f.spin*dt,0,0);
                }
                // Test the lowest corner of the rotating chip against the
                // live slope. The upper face is narrower than the base.
                var x=f.rotation*Vector3.right*f.extent.x;
                var y=f.rotation*Vector3.up*f.extent.y;
                var z=f.rotation*Vector3.forward*f.extent.z;
                float support=Max(y.y+Abs(x.y)+Abs(z.y),-y.y+Max(.7f*x.y,-x.y)+Max(z.y,-.6f*z.y));
                float floor=g.ground.Get(f.position.x,-f.position.z);
                if(f.settling==0 && f.position.y<=floor+support)
                {
                    f.position.y=floor+support;
                    if(!f.bounced && f.velocity.y< -1.7f)
                    {
                        f.bounced=true;
                        f.velocity*=.64f;
                        f.velocity.y=Min(1.35f,-.46f*f.velocity.y);
                        f.spin*=.62f;
                    }
                    else if(f.velocity.y<=0)f.settling=SettleTime;
                }
                float scale=f.settling>0?f.settling/SettleTime:1;
                if(f.settling>0)f.position.y=floor+support*scale;
                ShardFaces(f.position,x*scale,y*scale,z*scale,f.tint);
            }
            UploadLine(sliding);
        }
        void ShardFaces(Vector3 p,Vector3 x,Vector3 y,Vector3 z,Color32 tint)
        {
            var a=p-x-y-z; var b=p+x-y-z; var c=p+x-y+z; var d=p-x-y+z;
            var e=p-.7f*x+y-z; var f=p+x+y-z; var h=p+x+y+.6f*z; var k=p-.7f*x+y+.6f*z;
            PanelFace(a,b,c,d,tint); PanelFace(e,k,h,f,tint);
            PanelFace(a,e,f,b,tint); PanelFace(b,f,h,c,tint);
            PanelFace(c,h,k,d,tint); PanelFace(d,k,e,a,tint);
        }
        public Pos Point(Vector2 pixel)
        {
            var ray=cam.ScreenPointToRay(pixel);
            float a=10,b=60;
            // March towards the camera-facing slope first, then refine the contact.
            for(float d=13;d<60;d+=.5f)
            {
                var q=ray.GetPoint(d);
                if(q.y>g.ground.Get(q.x,-q.z)) continue;
                a=d-.5f; b=d; break;
            }
            for(int j=0;j<8;j++)
            {
                float d=(a+b)*.5f;
                var q=ray.GetPoint(d);
                if(q.y>g.ground.Get(q.x,-q.z)) a=d; else b=d;
            }
            Vector3 v=ray.GetPoint(b);
            return new Pos(v.x,-v.z);
        }
        static float Ease(float f)=>SmoothStep(0,1,Clamp01(f));
        void Truck()
        {
            var s=g.s;
            var pose=TruckRoute.Sample(g);
            if(!s.hasTrip)follow=false;
            truck.gameObject.SetActive(pose.visible);
            if(!pose.visible)return;
            models.AnimateTruck(pose);
            float y=g.ground.Get(pose.x,pose.z), slope=0;
            if(s.hasTrip && s.trip.pad<0)
            {
                float dx=1.6f*Sin(pose.yaw), dz=1.6f*Cos(pose.yaw);
                float front=g.ground.Get(pose.x+dx,pose.z+dz), rear=g.ground.Get(pose.x-dx,pose.z-dz);
                y=Max(y,(front+rear)*.5f);
                slope=Atan2(front-rear,3.2f)*Rad2Deg;
            }
            truck.SetPositionAndRotation(new Vector3(pose.x,y,-pose.z),Quaternion.Euler(slope,-pose.yaw*Rad2Deg,0));
        }
        // Cumulative cargo meshes live in cart-local space, including its
        // pitch on slopes. No physical scrap or extra save records are created.
        static readonly string[] contents = {
            "cartLoadA", "cartLoadB", "cartLoadC", "cartLoadD",
            "cartLoadE", "cartLoadF", "cartLoadG", "cartLoadH"
        };
        readonly Transform[] cargoLayers = new Transform[contents.Length];
        readonly float[] cargoTop = new float[contents.Length];
        int visibleLayers = -1, cartLevel = 1;
        float settle;
        public Vector3 CartTop { get; private set; }

        void FillCart(Transform actor, float dt)
        {
            int count = g.CartLayers;
            if (count != visibleLayers)
            {
                float height = .93f;
                for (int i = 0; i < cargoLayers.Length; ++i)
                {
                    if (i < count && !cargoLayers[i])
                    {
                        var layer = models.Create(contents[i]).transform;
                        layer.SetParent(actor, false);
                        cargoLayers[i] = layer;
                        var renderer = layer.GetComponent<MeshRenderer>();
                        renderer.sharedMaterial = silhouette;
                        cargoTop[i] = renderer.localBounds.max.y;
                    }
                    if (!cargoLayers[i]) continue;
                    cargoLayers[i].gameObject.SetActive(i < count);
                    cargoLayers[i].localPosition = Vector3.zero;
                    if (i < count) height = Max(height, cargoTop[i]);
                }
                pileHeight = height;
                settle = visibleLayers >= 0 && count > visibleLayers ? .17f : 0;
                visibleLayers = count;
            }
            if (settle > 0)
            {
                settle = Max(0, settle-dt);
                float t = settle/.17f;
                cargoLayers[count-1].localPosition = Vector3.up*(.22f*t*(2-t));
            }
            CartTop = actor.TransformPoint(new Vector3(0, pileHeight, .189f));
        }
        float pileHeight;

        float previousLoaderDistance;
        void LoaderPose(Transform actor)
        {
            var p=g.p;
            float x=Sin(p.yaw),z=Cos(p.yaw);
            // Fit both axles to the actual track, ignoring the wave of debris
            // just ahead of the cutting edge so the cab never rides that wave.
            float Wheel(float along,float across) => g.ground.Get(
                p.x+x*along+z*across,p.z+z*along-x*across);
            float fl=Wheel(.643f,-.948f),fr=Wheel(.643f,.948f);
            float bl=Wheel(-.921f,-.948f),br=Wheel(-.921f,.948f);
            float pitch=Clamp(Atan2(fl+fr-bl-br,3.128f)*Rad2Deg,-28,28);
            float bank=Clamp(Atan2(fr+br-fl-bl,3.792f)*Rad2Deg,-17,17);
            float y=Max(p.y-.12f,Lerp((bl+br)*.5f,(fl+fr)*.5f,.589f));
            actor.SetPositionAndRotation(p.At(y),hero.rotation*Quaternion.Euler(pitch,0,bank));
            models.AnimateLoader(g.LoaderDistance-previousLoaderDistance,g.Bonus("loader"));
            previousLoaderDistance=g.LoaderDistance;
        }

        void Movers(float dt)
        {
            var s=g.s;
            var p=g.p;
            hero.gameObject.SetActive(!Vehicle(s.tool));
            hero.SetPositionAndRotation(p.At(p.y+.045f-g.motion.sink),Quaternion.Euler(0,-p.yaw*Rad2Deg,0));
            var motion=g.motion;
            gait=MoveTowards(gait,motion.speed*motion.StrideScale/Locomotion.Pace,dt*16);
            models.Equipment(g.Level("shovel"),g.Level("boots"));
            models.AnimateHero(s.time,gait,g.swing>0?1-g.swing/g.SwingTime:0,
                s.tool,g.LoadFraction,motion.strideDistance,motion.forward,motion.side,s.held!=0,motion.grade,motion.loose,motion.pull,g.Has("torch"));
            foreach(string id in s.upgrades)
            {
                if(id=="conveyor")continue;
                if(!buildings.TryGetValue(id,out var actor))
                {
                    if(!spots.TryGetValue(id,out Pos loc))
                    {
                        if(!Vehicle(id)&&id!="cart"&&id!="robot") continue;
                        loc=p;
                    }
                    buildings[id]=actor=Place(id,loc.At(g.ground.Get(loc.x,loc.z)));
                }
                if(Vehicle(id))
                {
                    actor.gameObject.SetActive(s.tool==id);
                    if(id=="loader")
                    {
                        if(s.tool==id)LoaderPose(actor);
                    }
                    else actor.SetPositionAndRotation(p.At(p.y),hero.rotation*Quaternion.Euler(Sin(PI*g.swing/.46f)*4,0,0));
                }
                else if(id=="cart")
                {
                    actor.gameObject.SetActive(motion.towing);
                    if(!motion.towing)continue;
                    int stage=g.Level("cart");
                    if(stage!=cartLevel)
                    {
                        // Swap the chassis in place so a full cart keeps its load and pose.
                        actor.GetComponent<MeshFilter>().sharedMesh=models.PropMesh(stage==1?"cart":"cart"+stage);
                        cartLevel=stage;
                    }
                    var cart=motion.cart;
                    float x=Sin(motion.cartYaw),z=Cos(motion.cartYaw);
                    float front=g.ground.Get(cart.x+.52f*x,cart.z+.52f*z);
                    float back=g.ground.Get(cart.x-.1f*x,cart.z-.1f*z);
                    float tilt=Clamp(Atan2(front-back,.62f)*Rad2Deg,-35,35);
                    float y=Max(g.ground.Get(cart.x,cart.z),Lerp(back,front,.16f));
                    actor.SetPositionAndRotation(cart.At(y),Quaternion.Euler(tilt,-motion.cartYaw*Rad2Deg,0));
                    FillCart(actor,dt);
                }
                else if(id=="robot")
                {
                    var v=s.robot.At(g.ground.Get(s.robot.x,s.robot.z)+.09f+(g.PowerReady("robot")?Sin(s.time*5)*.04f:0));
                    var delta=actor.position-v;
                    delta.y=0;
                    if(delta.sqrMagnitude>.00001f) actor.rotation=Quaternion.LookRotation(delta);
                    actor.position=v;
                }
            }
        }
        // Use the projected mesh centre for selection, not the patch of ground
        // behind a high object. The very same target is used for E, F and tools.
        public Piece UnderPointer(Vector2 pixel)
        {
            Piece hit=null;
            float best=1f;
            float pxPerM=cam.pixelHeight/(2*cam.orthographicSize);
            foreach(var item in g.s.items)
            {
                if(item.buried||item.id==g.s.held||!selectable.TryGetValue(item.id,out var mesh))continue;
                var bounds=mesh.bounds;
                Vector2 c=cam.WorldToScreenPoint(bounds.center);
                float width=Max(16,pxPerM*Max(bounds.extents.x,bounds.extents.z));
                float height=Max(16,pxPerM*bounds.extents.y*.8f+width*.52f);
                var d=pixel-c;
                float cost=d.x*d.x/(width*width)+d.y*d.y/(height*height);
                if(cost<best&&g.OwnsLand(item)&&g.Lit(item)){best=cost;hit=item;}
            }
            return hit;
        }

        void Outline(Piece item)
        {
            if(!selectable.TryGetValue(item.id,out var mesh))return;
            bool rare=item.kind=="disk"||item.kind=="clue";
            float distance=Pos.Dist(item,g.p);
            int level=ShowingDelivery || item.buried || item.id==g.s.held ? 0 :
                item==selected?4 : rare&&distance<12?3 : item==hovered?2 : distance<6f?1:0;
            if(level>0&&(!g.OwnsLand(item)||!g.Lit(item)))level=0;
            if(lit.TryGetValue(item.id,out int last) && last==level)return;
            if(last==0&&level==0)return;
            lit[item.id]=level;
            if(level==0)
            {
                mesh.sharedMaterials=plain;
                mesh.SetPropertyBlock(null);
                return;
            }
            if(last==0)mesh.sharedMaterials=highlighted;
            Color color=level==4?new Color32(98,255,213,255):level==3?new Color32(255,223,68,255):
                level==2?new Color32(255,253,231,255):new Color32(255,224,117,255);
            glow.Clear();
            glow.SetFloat("_LDInLight",1);
            glow.SetFloat("_CenterY",mesh.localBounds.center.y);
            glow.SetFloat("_Pixels",(level==4?4.6f:level==1?2.6f:3.3f)*Clamp(cam.pixelHeight/810f,.9f,1.6f));
            glow.SetColor("_Glow",color);
            mesh.SetPropertyBlock(glow);
        }
        void Pieces()
        {
            seen.Clear();
            float view=cam.orthographicSize*Max(1,cam.aspect)+9;
            foreach(var b in g.s.items)
            {
                if(Abs(b.x-center.x)>view||Abs(b.z+center.z)>view+4) continue;
                if(b.buried&&(b.kind=="disk"||b.kind=="clue"||g.ground.Get(b.x,b.z)-b.y>sizes[b.kind].radius*1.6f)) continue;
                seen.Add(b.id);
                if(!objects.TryGetValue(b.id,out var t))
                {
                    objects[b.id]=t=Place(b.kind,Vector3.zero);
                    if(sizes[b.kind].weight>0||b.kind=="disk"||b.kind=="clue")
                        selectable[b.id]=t.GetComponent<MeshRenderer>();
                }
                Outline(b);
                bool tire=b.kind=="tire";
                t.SetPositionAndRotation(b.At(b.y+(tire?.45f:0)),Quaternion.Euler(tire?-b.roll*Rad2Deg:0,-b.yaw*Rad2Deg,0));
            }
            expired.Clear();
            foreach(var pair in objects) if(!seen.Contains(pair.Key)) expired.Add(pair.Key);
            foreach(int id in expired){Object.Destroy(objects[id].gameObject);objects.Remove(id);selectable.Remove(id);lit.Remove(id);}
        }
        // Positions are reflected across Z. Send only purchased lights, once for
        // the whole scene so the ground, moving cargo and buildings agree.
        static readonly int darkId=Shader.PropertyToID("_LDDarkness");
        static readonly int lampsId=Shader.PropertyToID("_LDLamps");
        static readonly int countId=Shader.PropertyToID("_LDLampCount");
        static readonly int torchId=Shader.PropertyToID("_LDTorch");
        static readonly int coneId=Shader.PropertyToID("_LDCone");
        readonly Vector4[] lamps=new Vector4[9]; // home, house, bin, pads, portable, shop, bike
        int lampCount;

        void AddLamp(Pos at,float radius,float intensity)
        {
            lamps[lampCount++]=new Vector4(at.x,-at.z,1/(radius*radius),intensity);
        }

        void Lighting()
        {
            float day=g.Daylight;
            cam.backgroundColor=Color.Lerp(new Color32(2,4,10,255),new Color32(255,207,148,255),day);
            sun.color=Color.Lerp(new Color(1,.41f,.23f),new Color(1,.86f,.64f),day);
            var shadows=day>0?LightShadows.Soft:LightShadows.None;
            if(sun.shadows!=shadows)sun.shadows=shadows;
            Shader.SetGlobalFloat(darkId,1-day);
            if(day>=1)return;
            lampCount=0;
            AddLamp(Game.Grocer,5.5f,1.32f);
            if(g.s.foodTrip.riding)AddLamp(g.s.foodTrip.bike,2.65f,1.07f);
            if(g.Has("home")) AddLamp(spots["home"],Game.PorchRange,.86f);
            if(g.Has("house")) AddLamp(spots["house"],Game.PorchRange,.92f);
            if(g.Has("flood")) AddLamp(bin,g.FloodRange,1.21f);
            if(g.Has("towers")) foreach(var pad in pads) AddLamp(pad,g.TowerRange,1.21f);
            if(g.s.lampPlaced&&g.Has("portable")) AddLamp(g.s.lamp,g.PortableRange,1.21f);
            Shader.SetGlobalFloat(countId,lampCount);
            if(lampCount>0)Shader.SetGlobalVectorArray(lampsId,lamps);
            if(!g.LampOn)
            {
                Shader.SetGlobalVector(torchId,Vector4.zero);
                return;
            }
            float range=g.BeamRange, feet=g.BeamNear, edge=g.BeamEdge;
            Shader.SetGlobalVector(torchId,new Vector4(g.p.x,-g.p.z,1/(range*range),1/(feet*feet)));
            Shader.SetGlobalVector(coneId,new Vector4(Sin(g.p.yaw),-Cos(g.p.yaw),edge,edge+.06f));
        }

        int displayedTier;
        Transform trophy;
        void TrophyFrame()
        {
            int tier=g.CupTier;
            if(tier==displayedTier)return;
            if(trophy)Object.Destroy(trophy.gameObject);
            displayedTier=tier;
            if(tier>0)trophy=Place("trophy"+tier,trailer.At(2.992f)+new Vector3(1.35f,0,.166f),-7);
        }

        public void Frame(float dt,bool keepCamera=false)
        {
            terrain.Refresh();
            Truck();
            GrocerFrame();
            SaucerFrame(dt);
            TrophyFrame();
            // Motion and suspension use the previous real pose, not the cursor.
            if(liftedActor)liftedActor.position=livePosition;
            Movers(dt);
            PowerFrame();
            ConveyorFrame();
            AnimateFleet(dt);
            AnimatePlant(dt);
            FurnishYard();
            Lighting();
            if(!keepCamera)FollowCamera(dt);
            Pieces();
            SlideFrame(dt);
            for(int i=0;i<flecks.Length;i++)
            {
                ref Fleck f=ref flecks[i];
                if(f.t==null||f.age>=f.life) continue;
                f.v.y-=7*dt;
                f.t.position+=f.v*dt;
                f.age+=dt;
                f.t.localScale=Vector3.one*Max(0,f.size*(1-f.age/f.life));
                if(f.age>=f.life) f.t.gameObject.SetActive(false);
            }
        }

        void FollowCamera(float dt)
        {
            var s=g.s;
            Vector3 flat=Quaternion.Euler(0,angle,0)*Vector3.forward;
            // Look down more steeply when a near slope would hide the player.
            float targetPitch=43;
            if(fleetCamera!=null)targetPitch=51;
            else if(!follow&&!WatchingBike) for(float distance=.8f;distance<=8;distance+=.4f)
            {
                var near=g.p.At(g.p.y)-flat*distance;
                float height=g.ground.Get(near.x,-near.z)-g.p.y;
                targetPitch=Max(targetPitch,Atan2(height-.14f,distance)*Rad2Deg+4);
            }
            pitch=Lerp(pitch,Min(66,targetPitch),1-Exp(-dt*8));
            var rot=Quaternion.Euler(pitch,angle,0);
            var dest=g.p.At(g.p.y)+flat*2.05f/zoom;
            float intro=WatchingBike?1-Ease(s.foodTrip.elapsed/2.65f):0;
            if(fleetCamera!=null)
            {
                float y=fleetCamera==s.drone?s.drone.y-.65f:fleetCamera is HaulerUnit bot?bot.y-.65f:g.ground.Get(fleetCamera.x,fleetCamera.z)+1.2f;
                dest=fleetCamera.At(y);
            }
            else if(WatchingBike)
            {
                float w=1-Ease((s.foodTrip.elapsed-CourierRoute.Outbound-1.5f)/1.05f);
                var bike=s.foodTrip.bike;
                dest=Vector3.Lerp(dest,bike.At(g.ground.Get(bike.x,bike.z)+.83f)+flat*(.35f+intro*1.32f),w);
            }
            else if(follow&&s.hasTrip)
                dest=Vector3.Lerp(dest,truck.position+truck.forward*1.5f,1-Ease((s.trip.elapsed-TruckRoute.DropTime(s.trip)-1.1f)/1.5f));
            // Keep lateral input responsive while filtering the short vertical
            // oscillations that come from individual triangles on the heaps.
            float cameraY=dt==0?dest.y:Lerp(center.y,dest.y,1-Exp(-dt*(follow?4:8)));
            center=Vector3.Lerp(center,dest,dt==0?1:1-Exp(-dt*(WatchingBike?7:follow?4:17)));
            center.y=cameraY;
            float size=Max(7.7f,Min(12.5f,11.5f/cam.aspect))/zoom;
            if(fleetCamera!=null)size=Max(5.75f,3.9f/cam.aspect);
            else if(WatchingBike)size=Lerp(Max(5.2f+intro*1.45f,4.25f/cam.aspect),size,Ease((s.foodTrip.elapsed-CourierRoute.Outbound-1.5f)/1.05f));
            cam.orthographicSize=size;
            cam.transform.SetPositionAndRotation(center-rot*Vector3.forward*34,rot);
        }
        public void Dispose()
        {
            g.slide-=Slide;
            Object.Destroy(sliding);
            EndCheer();
            DisposeFleet();
            DisposePlant();
            DisposeBike();
            DisposeConveyors();
            terrain.Dispose();
            models.Dispose();
            foreach(var item in new Object[]{root.gameObject,mat,silhouette,hull,canopy,outline,pebble,sand,tread}) Object.Destroy(item);
        }
    }
}
