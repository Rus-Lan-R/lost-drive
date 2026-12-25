using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // Read the same tentative layout for both the yard and the map. Never
    // write tentative positions to the save, even when dragging a whole tree.
    internal readonly struct BeltPose
    {
        public readonly Pos at;
        public readonly int turns, receiver;
        public readonly bool moving, raised;

        public BeltPose(Game g,int i,int index,Pos preview,int turn,bool? high,int parent,
                        BeltSection[] group,int reconnect,int outletIndex=-1)
        {
            bool focus=preview!=null && i==index;
            var part=group!=null && i<group.Length ? group[i] : null;
            moving=focus || part!=null;
            at=part ?? (focus ? preview : Conveyor.Position(g,i));
            turns=part?.turns ?? (focus ? turn : Conveyor.Turns(g,i));
            raised=part?.raised ?? (focus && high.HasValue ? high.Value : Conveyor.Raised(g,i));
            bool outlet=preview!=null && i==(outletIndex>=0?outletIndex:index);
            bool redirect=outlet && (reconnect==Conveyor.Local ||
                (reconnect>=0 && (reconnect<i || Conveyor.CanMerge(g,i,reconnect))));
            receiver=redirect ? reconnect :
                part!=null && i>=Conveyor.Count(g) ? part.receiver-1 : Conveyor.Receiver(g,i,parent);
        }

        // Slot zero may hold a local hopper. Its draft handoff to a
        // different line must use the shorter inter-section reach.
        public static bool Linked(int i,int receiver,Pos output,Pos target) =>
            receiver==Conveyor.Local || Conveyor.Linked(receiver<0?0:Max(1,i),output,target);
    }

    public sealed partial class YardView
    {
        sealed class SectionView
        {
            public Transform actor;
            public MeshRenderer renderer;
            public Vector3 input,output,target,center,forward;
            public float firstLoad;
            public Pos intake,outlet;
            public int receiver, feeder, feederCount;
            public bool linked, toBelt, connected, toJunction;
            public bool local => receiver == Conveyor.Local;
            public bool Junction => feederCount>1;
            public BeltBend span;
            public Color32 marker;
            public bool raised, moving, redirected, staysPut;
            public SectionView incoming;

            public float SupportHeight(float along)
            {
                if(along<0)
                {
                    if(incoming==null)return center.y;
                    var approach=incoming.span;
                    return approach.Point(1+along/Max(.001f,approach.Length),out _).y;
                }
                if(!toBelt)return center.y;
                float y=span.Point(along/Max(.001f,span.Length),out _).y;
                return toJunction?DeckHeight(y,target.y,span.Length-along):y;
            }

            // Only the final chute throws the load into the recycling bin.
            public Vector3 Drop(float t) =>
                Vector3.Lerp(output,target,t)+Vector3.up*(4*t*(1-t)*1.3f);
        }

        readonly List<SectionView> line = new List<SectionView>();
        int lineRevision = -1;
        bool hasPlan;
        int plannedArm=-1, plannedTip=-1;
        Material ghost,flow;
        Mesh guides;

        public void Plan(Pos point,bool valid,int turns=0,int index=0,int parent=-1,bool? raised=null,
                         BeltSection[] group=null,int reconnect=-1,int outletIndex=-1)
        {
            lineRevision=-1;
            hasPlan=point!=null;
            plannedArm=plannedTip=-1;
            if(point==null)
            {
                mat.SetVector("_Placement",Vector4.zero);
                Frame(0);
                return;
            }
            DrawLine(point,valid,turns,index,parent,raised,group,reconnect,outletIndex);
            MoveLoads();
            // Only the arm at the receiving intake can change sections in a
            // draft. A merge into a branch with its own arm stores this one.
            int outlet=outletIndex>=0 ? outletIndex : index;
            var belt=line[outlet];
            int installed=Conveyor.Count(g);
            if (index>=installed)
            {
                plannedArm=index==0 ? 0 : g.ArmAt(line[installed].receiver);
                plannedTip=index;
            }
            else if (belt.toBelt && belt.receiver!=Conveyor.Receiver(g,outlet))
            {
                plannedArm=g.ArmAt(belt.receiver);
                plannedTip=Conveyor.OutletTip(g,outlet);
                if (g.ArmAt(plannedTip)>=0) plannedTip=-1;
            }
            ArmFrame(plannedArm,plannedTip);
        }

        void ConveyorFrame()
        {
            // Keep the draft mesh and temporary arm mounts. Cargo still
            // belongs to the installed network until the player confirms.
            if(hasPlan)
            {
                MoveLoads();
                ArmFrame(plannedArm,plannedTip);
                return;
            }
            int count=Conveyor.Count(g);
            if(count==0&&line.Count==0)return;
            if(line.Count!=count||lineRevision!=g.ground.revision)
            {
                // Digging elsewhere changes the yard revision, but doesn't
                // require rebuilding thousands of faces along an unchanged belt.
                bool rebuild=lineRevision<0||line.Count!=count;
                for(int i=0;i<count&&!rebuild;i++)
                {
                    var at=line[i].center;
                    rebuild=Abs(at.y-(g.ground.Get(at.x,-at.z)+Conveyor.DeckOffset+Conveyor.Elevation(g,i)))>.001f;
                }
                if(rebuild)DrawLine();
                lineRevision=g.ground.revision;
            }
            MoveLoads();
            ArmFrame();
        }

        void DrawLine(Pos preview=null,bool valid=true,int turns=0,int index=-1,int parent=-1,bool? raised=null,
                      BeltSection[] group=null,int reconnect=-1,int outletIndex=-1)
        {
            if(!guides)
            {
                ghost=new Material(mat);
                ghost.SetFloat("_LDVisibility",.66f);
                flow=new Material(mat);
                flow.SetFloat("_Flow",1);
                flow.SetColor("_Tint",new Color(1.32f,1.4f,1.4f));
                guides=LineMesh("Transfer guides",flow);
                deck=LineMesh("Conveyor deck",mat);
                previewDeck=LineMesh("Planned conveyor",ghost);
            }
            int count=Max(Conveyor.Count(g),index+1);
            while(line.Count<count)
            {
                var t=Place("conveyor",Vector3.zero);
                line.Add(new SectionView {actor=t,renderer=t.GetComponent<MeshRenderer>()});
            }
            while(line.Count>count)
            {
                Object.Destroy(line[line.Count-1].actor.gameObject);
                line.RemoveAt(line.Count-1);
            }

            // Populate every socket before looking up a preview destination.
            for(int i=0;i<count;i++)
            {
                var pose=new BeltPose(g,i,index,preview,turns,raised,parent,group,reconnect,outletIndex);
                bool editing=pose.moving;
                Pos at=pose.at;
                int turn=pose.turns;
                var rotation=Quaternion.Euler(0,Conveyor.Degrees(turn),0);
                var belt=line[i];
                belt.moving=editing;
                belt.staysPut=!editing || Conveyor.SamePose(g,i,at,turn,pose.raised);
                belt.raised=pose.raised;
                // The stock actor contains only the four short legs.
                belt.renderer.enabled=!belt.raised;
                float y=g.ground.Get(at.x,at.z)+(editing?.06f:0)+(belt.raised?Conveyor.Lift:0);
                belt.actor.SetPositionAndRotation(at.At(y),rotation);
                belt.renderer.sharedMaterial=editing?ghost:mat;
                var input=Conveyor.End(at,turn,false);
                var output=Conveyor.End(at,turn,true);
                belt.feeder=-1;
                belt.feederCount=0;
                belt.receiver=pose.receiver;
                belt.redirected=editing && belt.receiver!=Conveyor.Receiver(g,i,parent) && Conveyor.HasOutlet(g,i);
                belt.intake=input;
                belt.outlet=output;
                belt.input=input.At(y+Conveyor.DeckOffset);
                belt.output=output.At(y+Conveyor.DeckOffset);
                belt.center=at.At(y+Conveyor.DeckOffset);
                belt.forward=(belt.output-belt.center).normalized;
            }
            bool ready=valid;
            for(int i=0;i<count;i++)
            {
                var belt=line[i];
                bool editing=belt.moving;
                var receiver=belt.receiver<0?null:line[belt.receiver];
                belt.target=belt.local?belt.output:receiver==null?bin.At(1.2f):receiver.input;
                belt.linked=BeltPose.Linked(i,belt.receiver,belt.outlet,receiver?.intake??bin);
                // Only the redirected outlet can point forward in the
                // array. Its target line is stationary until the commit.
                belt.connected=belt.linked&&(!editing||valid)&&(receiver==null||
                    (belt.receiver>i?Conveyor.Connected(g,belt.receiver):receiver.connected));
                if((editing&&!belt.connected) || (receiver!=null&&receiver.moving&&!belt.linked))ready=false;
                // Keep bends within the moving group visible even when the
                // proposed location is blocked by terrain or another line.
                belt.toBelt=receiver!=null&&belt.linked&&
                    (valid||editing==receiver.moving||belt.staysPut&&receiver.staysPut);
                if(belt.toBelt)
                {
                    receiver.feeder=i;
                    receiver.feederCount++;
                }
                belt.marker=editing&&!valid?new Color32(255,64,33,255):
                    belt.connected?new Color32(40,237,181,255):new Color32(255,145,12,255);
            }
            if(index>=0)
            {
                var focus=line[index];
                ghost.SetColor("_Tint",!valid?new Color(2.4f,.43f,.36f):
                    ready?new Color(.6f,1.8f,1.45f):new Color(1.9f,1.14f,.34f));
                var axis=focus.actor.right;
                mat.SetVector("_BeltAxis",new Vector4(axis.x,axis.z,Conveyor.HalfWidth,Conveyor.HalfDepth));
                mat.SetVector("_Placement",new Vector4(focus.center.x,focus.center.z,Game.LoadReach,!valid?-1:ready?1:2));
                if(group!=null)Grip(focus);
            }
            // The final pass knows whether the receiving port needs a transfer
            // table. On ordinary joints retain the full centre-to-centre arcs.
            for(int i=0;i<count;i++)
            {
                var belt=line[i];
                belt.incoming=belt.feederCount==1?line[belt.feeder]:null;
                belt.toJunction=belt.toBelt&&line[belt.receiver].Junction;
                if(belt.toBelt)
                {
                    var receiver=line[belt.receiver];
                    if(belt.toJunction)
                    {
                        var aim=receiver.input-belt.center-belt.forward*.74f;
                        aim.y=0;
                        belt.span=new BeltBend(belt.center,belt.forward,receiver.input,aim.normalized);
                    }
                    else belt.span=new BeltBend(belt.center,belt.forward,receiver.center,receiver.forward);
                }
                Guide(i,belt.moving||(belt.receiver>=0&&line[belt.receiver].moving));
            }
            UploadLine(guides);
            DrawDeck(false);
            DrawDeck(true);
            PositionScanner();
        }

        Mesh LineMesh(string name,Material material,Transform parent=null)
        {
            var mesh=new Mesh {name=name};
            mesh.MarkDynamic();
            var obj=new GameObject(name);
            obj.transform.SetParent(parent?parent:root,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            if(material==flow||material==scanMaterial)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return mesh;
        }

        void UploadLine(Mesh mesh)
        {
            mesh.Clear();
            if(vertices.Count==0)return;
            // A long network can outgrow the default 16-bit mesh index buffer.
            if(vertices.Count>=65535 && mesh.indexFormat!=UnityEngine.Rendering.IndexFormat.UInt32)
                mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            vertices.Clear(); colors.Clear(); triangles.Clear();
        }

        // Batch all port markings and transfer paths into a single mesh. Vertex
        // alpha is a pulse phase so the flow remains visible while editing.
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> triangles=new List<int>();

        void Triangle(int a,int b,int c)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
        }

        void Bar(Vector3 from,Vector3 to,Vector3 depth,Color32 color) =>
            PanelFace(from,to,to+depth,from+depth,color);

        void Dot(Vector3 point,float size,Color32 color)
        {
            int n=vertices.Count;
            vertices.Add(point+Vector3.right*size); vertices.Add(point+Vector3.forward*size);
            vertices.Add(point-Vector3.right*size); vertices.Add(point-Vector3.forward*size);
            vertices.Add(point+Vector3.up*size); vertices.Add(point-Vector3.up*size);
            for(int i=0;i<6;i++)colors.Add(color);
            for(int i=0;i<4;i++)
            {
                int next=n+(i+1)%4;
                Triangle(n+4,next,n+i); Triangle(n+5,n+i,next);
            }
        }

        bool HasInlet(int i) => line[i].feederCount==0;

        // Two small white brackets mark the pivot within the coloured group.
        void Grip(SectionView belt)
        {
            var white=new Color32(249,247,214,255);
            for(int s=-1;s<=1;s+=2)
            {
                var side=belt.actor.right*s;
                var along=belt.forward*s;
                var center=belt.center+side*.89f+Vector3.up*.095f;
                Bar(center+along*.44f,center-along*.44f,side*.095f,white);
                Bar(center-along*.44f,center-along*.34f,-side*.17f,white);
                Bar(center+along*.34f,center+along*.44f,-side*.17f,white);
            }
        }

        void Guide(int index,bool editing)
        {
            var belt=line[index];
            var color=belt.marker;
            Vector3 side=belt.actor.right,forward=belt.forward;
            Vector3 top=Vector3.up*.055f;
            // Port markings belong only at open ends, never across a running belt.
            if(HasInlet(index))
            {
                Vector3 a=belt.input+top+forward*.09f, b=a+forward*.22f;
                Bar(a-side*.51f,b,forward*.11f,color);
                Bar(b,a+side*.51f,forward*.11f,color);
            }
            if(belt.toBelt||belt.local)return;
            var lip=belt.output+top-forward*.12f;
            color.a=64;
            Bar(lip-side*.54f,lip+side*.54f,forward*.12f,color);
            if(!belt.linked)
            {
                // Leave a clear gap instead of suggesting cargo can cross it.
                if(!editing)return;
                var delta=(belt.target-belt.output).normalized;
                for(int i=1;i<=3;i++)
                {
                    color.a=(byte)(70+i*28);
                    Dot(belt.output+delta*(.33f*i)+Vector3.up*(.15f*i),.102f,color);
                    Dot(belt.target-delta*(.33f*i)+Vector3.up*(.15f*i),.102f,color);
                }
                return;
            }
            if(belt.receiver!=-1)return;
            int steps=Max(2,CeilToInt((Vector3.Distance(belt.output,belt.target)+1.3f)/.37f));
            for(int i=1;i<steps;i++)
            {
                float t=(float)i/steps;
                color.a=(byte)(64+190*t);
                Dot(belt.Drop(t),editing?.135f:.095f,color);
            }
        }

        struct ParcelView
        {
            public Transform actor;
            public float scale;
            public bool sorted;
        }
        // Swap the two lookups each frame to retire sold cargo without
        // allocating an ID list. Only a sealed bag changes mesh at the gate.
        Dictionary<BeltLoad,ParcelView> moving = new Dictionary<BeltLoad,ParcelView>();
        Dictionary<BeltLoad,ParcelView> current = new Dictionary<BeltLoad,ParcelView>();

        void ShowParcel(Transform actor, BeltLoad load, bool sorted)
        {
            var reading=BeltScanner.Read(load);
            if(load.kind=="bag")
                actor.GetComponent<MeshFilter>().sharedMesh=models.PropMesh(sorted?reading.bale:"bag");
            var mesh=actor.GetComponent<MeshRenderer>();
            var bounds=mesh.localBounds;
            var size=bounds.size;
            float scale=Min(1.02f/Max(size.x,size.z),1.35f/size.y);
            actor.localScale=Vector3.one*Min(scale,sorted&&load.kind=="bag"?1.12f:1.35f);
            mesh.sharedMaterials=highlighted;
            glow.Clear();
            glow.SetFloat("_CenterY",bounds.center.y);
            glow.SetFloat("_Pixels",sorted?3.2f:2.1f);
            glow.SetColor("_Glow",sorted?reading.color:new Color32(255,227,122,255));
            mesh.SetPropertyBlock(glow);
        }

        void MoveLoads()
        {
            BeltLoad passing=null, outgoing=null;
            // Each arm can check clearance at its intake without searching
            // all the loads on the rest of the network.
            foreach(var section in line) section.firstLoad=1;
            foreach(var load in g.s.loads)
            {
                if(load.section<0||load.section>=line.Count)continue;
                var belt=line[load.section];
                belt.firstLoad=Min(belt.firstLoad,load.progress);
                bool sorted=belt.receiver==-1 && BeltScanner.Sorted(load);
                if(belt.receiver==-1 && load.section==0 && Abs(load.progress-BeltScanner.Gate)<BeltScanner.Radius)
                    passing=load;
                if(sorted && (outgoing==null || load.progress<outgoing.progress))outgoing=load;
                bool first=!moving.TryGetValue(load,out var parcel);
                if(first)parcel.actor=Place(load.kind,Vector3.zero);
                else moving.Remove(load);
                var t=parcel.actor;
                if(first || sorted!=parcel.sorted)
                {
                    ShowParcel(t,load,sorted);
                    parcel.scale=t.localScale.x;
                }
                parcel.sorted=sorted;
                current.Add(load,parcel);
                var rotation=belt.actor.rotation;
                // SetOutlet re-queues an unfinished handoff at the lip.
                float travel=belt.redirected ? Min(1,load.progress) : load.progress;
                var pos=Vector3.Lerp(belt.input,belt.output,travel);
                bool receiving=travel<.5f;
                if(!receiving&&belt.toJunction)
                {
                    // The approach ends on the turntable at exactly the transfer
                    // boundary. The next half begins at this same point.
                    float progress=Game.SpanProgress(travel,false)/Game.SpanProgress(2,false);
                    pos=belt.span.Point(progress,out var direction);
                    float remaining=(1-progress)*belt.span.Length;
                    var receiver=line[belt.receiver];
                    pos.y=DeckHeight(pos.y,receiver.input.y,remaining)+HubLift(remaining);
                    rotation=Quaternion.Slerp(Quaternion.LookRotation(-direction),
                        receiver.actor.rotation,SmoothStep(0,1,1-remaining/HubRadius));
                }
                else if(receiving&&belt.Junction)
                {
                    pos.y+=HubLift(Vector3.Distance(belt.input,pos));
                }
                else if(receiving ? !HasInlet(load.section) : belt.toBelt)
                {
                    // A saved transfer names its actual feeder. Zero denotes
                    // manual loading or a legacy save with just one incoming arc.
                    int source=load.source;
                    if(source<=0||source>=line.Count||!line[source].toBelt||
                        line[source].receiver!=load.section)source=belt.feeder;
                    var path=receiving?line[source].span:belt.span;
                    float progress=Game.SpanProgress(travel,receiving);
                    pos=path.Point(progress,out var direction);
                    direction.y=path.Grade(progress);
                    rotation=Quaternion.LookRotation(-direction);
                }
                else if(belt.receiver==-1&&load.section==0&&travel>1&&belt.linked)
                {
                    float f=travel-1;
                    // Three landing zones within the skip, regardless of the
                    // direction from which the conveyor approaches it.
                    pos=belt.Drop(f)+binAxis*(.59f*f*BeltScanner.Read(load).lane);
                    rotation*=Quaternion.Euler(110*f,0,0);
                }
                float scale=parcel.scale;
                if(belt.local && !receiving)
                {
                    // Last metre is a hopper. Keep the approach continuous
                    // through the bend, then draw the load down between its teeth.
                    float f=Clamp01(travel-1);
                    float distance=Min(1,2*travel-1)*1.29f+.13f*f;
                    pos=belt.center+belt.forward*distance-Vector3.up*(.45f*f*f);
                    rotation*=Quaternion.Euler(70*f,0,0);
                    scale*=Max(.01f,1-f*f);
                }
                // Leaving the selling chute in a preview restores the full parcel.
                if(t.localScale.y!=scale)t.localScale=Vector3.one*scale;
                if(load.kind=="tire")pos.y+=.45f*scale;
                t.SetPositionAndRotation(pos,rotation);
            }
            ScannerFrame(passing,outgoing);
            foreach(var item in moving.Values)Object.Destroy(item.actor.gameObject);
            moving.Clear();
            (moving,current)=(current,moving);
        }

        void DisposeConveyors()
        {
            if(scanMaterial)Object.Destroy(scanMaterial);
            if(scanLight)Object.Destroy(scanLight);
            if(ghost)Object.Destroy(ghost);
            if(flow)Object.Destroy(flow);
            if(guides)Object.Destroy(guides);
            if(deck)Object.Destroy(deck);
            if(previewDeck)Object.Destroy(previewDeck);
        }
    }
}
