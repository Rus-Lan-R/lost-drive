using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        // A rig follows the same arm through belt insertion, merges and removal.
        readonly List<ArmRig> armRigs = new();

        void ArmFrame(int relocating = -1, int destination = -1)
        {
            int count = g.ArmCount;
            while (armRigs.Count < count) armRigs.Add(null);
            int rank = g.Bonus("arm");
            for (int i = 0; i < armRigs.Count; ++i)
            {
                int section = i >= count ? -1 : i == relocating ? destination : g.ArmSectionAt(i);
                var rig = armRigs[i];
                if (section < 0 || section >= line.Count)
                {
                    if (rig != null && rig.section >= 0)
                    {
                        rig.section = -1;
                        rig.mount.gameObject.SetActive(false);
                    }
                    continue;
                }

                if (rig == null) rig = armRigs[i] = new ArmRig(this);
                if (rig.section < 0) rig.mount.gameObject.SetActive(true);
                rig.section = section;
                var belt = line[section];
                rig.Frame(this, i, rank, belt, !belt.staysPut || i == relocating);
            }
        }

        Transform ArmPart(string kind, Transform parent, Vector3 local)
        {
            var part=models.Create(kind).transform;
            part.SetParent(parent,false);
            part.localPosition=local;
            return part;
        }

        // All pivots and collars are rigid. Four nested sleeves and a final
        // piston share the travel between the 1.50 m housing and 36 cm clevis.
        sealed class TelescopicLink
        {
            readonly Transform body, pin;
            readonly Transform[] sleeves = new Transform[4];
            readonly bool fore;
            float lastLength;

            public TelescopicLink(YardView yard, Transform mount, bool fore)
            {
                this.fore = fore;
                body = yard.ArmPart(fore ? "armFore" : "armUpper", mount, Vector3.zero);
                pin = yard.ArmPart(fore ? "armWrist" : "armElbow", body, Vector3.zero);
                for (int i = 0; i < sleeves.Length; ++i)
                {
                    var tube = sleeves[i] = yard.ArmPart("armSleeve", body, Vector3.zero);
                    float scale = (fore ? .93f : 1) * Pow(.86f, i);
                    tube.localScale = new Vector3(scale, 1, scale);
                }
            }

            public void Paint(Models models, int rank)
            {
                if (rank >= (fore ? 1 : 2))
                    body.GetComponent<MeshFilter>().sharedMesh = models.PropMesh(fore ? "armForePro" : "armUpperPro");
                if (rank == 3)
                    foreach (var tube in sleeves)
                        tube.GetComponent<MeshFilter>().sharedMesh = models.PropMesh("armSleevePro");
            }

            public Vector3 Pose(Vector3 from, Quaternion rotation, float length)
            {
                body.SetPositionAndRotation(from, rotation);
                if (lastLength != length)
                {
                    lastLength = length;
                    float stroke = (length - 1.50f - .36f) / (sleeves.Length + 1);
                    for (int i = 0; i < sleeves.Length; ++i)
                        sleeves[i].localPosition = Vector3.up * (1.50f + stroke * (i+1));
                    pin.localPosition = Vector3.up * length;
                }
                return pin.position;
            }
        }

        static float ArmEase(float t,float start,float end) => SmoothStep(0,1,InverseLerp(start,end,t));

        sealed class ArmRig
        {
            public readonly Transform mount;
            public readonly MeshRenderer[] meshes;
            public int section = -1;
            public bool preview;

            readonly Transform turret, palm, fingerA, fingerB;
            readonly TelescopicLink upper, fore;
            int armRank = -1;
            Transform heldModel;
            readonly Dictionary<string,(Transform model,Vector3 size,float scale)> armCargo = new();

            public ArmRig(YardView yard)
            {
                mount=yard.ArmPart("armBase",yard.root,Vector3.zero);
                turret=yard.ArmPart("armJoint",mount,Vector3.up*.24f);
                upper=new TelescopicLink(yard,mount,false);
                fore=new TelescopicLink(yard,mount,true);
                palm=yard.ArmPart("armPalm",mount,Vector3.zero);
                fingerA=yard.ArmPart("armFinger",palm,new Vector3(0,-.19f,.16f));
                fingerB=yard.ArmPart("armFinger",palm,new Vector3(0,-.19f,-.16f));
                meshes=mount.GetComponentsInChildren<MeshRenderer>();
            }

            // Solve in the turret's vertical plane. Equal links meet above the
            // midpoint. Extend them together only when the elbow would straighten.
            void PoseArm(Vector3 wrist, float yaw, float opening, float span)
            {
                var shoulder=mount.position+Vector3.up*.54f;
                Vector3 delta=wrist-shoulder;
                Vector3 horizontal=new Vector3(delta.x,0,delta.z);
                float radius=horizontal.magnitude;
                Vector3 forward=radius>.001f?horizontal/radius:-mount.right;
                var swivel=Quaternion.LookRotation(forward);
                turret.rotation=swivel;
                float distance=Max(.001f,delta.magnitude);
                float half=distance*.5f;
                float length=Max(2.25f,Sqrt(half*half+.55f*.55f));
                float bend=Acos(half/length)*Rad2Deg;
                float tilt=Atan2(radius,delta.y)*Rad2Deg;
                var elbow=upper.Pose(shoulder,swivel*Quaternion.Euler(tilt-bend,0,0),length);
                fore.Pose(elbow,swivel*Quaternion.Euler(tilt+bend,0,0),length);
                palm.SetPositionAndRotation(wrist,Quaternion.Euler(0,yaw,0));
                palm.localScale=new Vector3(1,1,span);
                fingerA.localRotation=Quaternion.Euler(-opening,0,0);
                fingerB.localRotation=Quaternion.Euler(-opening,180,0);
            }


            // Sweep around the pedestal, never through it. At full reach the
            // gripper descends vertically so it stays over the actual pick point.
            Vector3 Sweep(Vector3 from,Vector3 to,float t,float y)
            {
                from-=mount.position;
                to-=mount.position;
                from.y=to.y=0;
                float a=Atan2(from.x,from.z)*Rad2Deg, b=Atan2(to.x,to.z)*Rad2Deg;
                float angle=LerpAngle(a,b,t)*Deg2Rad;
                float radius=Lerp(from.magnitude,to.magnitude,t)+.38f*Sin(PI*t);
                return new Vector3(mount.position.x+Sin(angle)*radius,y,mount.position.z+Cos(angle)*radius);
            }

            public void Frame(YardView yard, int index, int rank, SectionView belt, bool planned)
            {
                if(armRank!=rank)
                {
                    armRank=rank;
                    upper.Paint(yard.models,rank);
                    fore.Paint(yard.models,rank);
                }
                Vector3 inlet=belt.input;
                mount.SetPositionAndRotation(inlet+belt.actor.right*.68f,belt.actor.rotation);
                if(preview!=planned)
                {
                    preview=planned;
                    foreach(var r in meshes)r.sharedMaterial=preview?yard.ghost:yard.mat;
                }
                // A tentative mount can be far away from the actual job.
                var g=yard.g;
                var job=preview?null:g.ArmJobAt(index);
                float scan=g.ArmDisabled(index)||!g.ArmPowered(index)?0:Sin(g.s.time*1.3f*g.ArmSpeed+index*2.4f);
                float beltYaw=belt.actor.eulerAngles.y;
                Vector3 idle=inlet+belt.actor.forward*.78f+Vector3.up*(1.12f+.07f*scan);
                float idleYaw=beltYaw+scan*9, idleOpening=24+scan*3;
                if(heldModel&&(job==null||!job.carrying))
                {
                    heldModel.gameObject.SetActive(false);
                    heldModel=null;
                }
                if(job==null)
                {
                    PoseArm(idle,idleYaw,idleOpening,1);
                    return;
                }

                // Keep one shared-mesh instance per cargo type. Only the grab-to-
                // release interval belongs to us. The world and belt own the rest.
                if(!armCargo.TryGetValue(job.kind,out var parcel))
                {
                    var item=yard.ArmPart(job.kind,mount,Vector3.zero);
                    var bounds=item.GetComponent<MeshRenderer>().localBounds.size;
                    float fit=Min(1.35f,Min(1.02f/Max(bounds.x,bounds.z),1.35f/bounds.y));
                    armCargo[job.kind]=parcel=(item,bounds,fit);
                    item.gameObject.SetActive(false);
                }
                var size=parcel.size;
                bool scoop=job.target==0;
                Vector3 source=job.At(job.y-(scoop?.25f:0));
                float sourceYaw=-job.yaw*Rad2Deg;
                float time=job.elapsed; // Already scaled by the arm drive.
                float reach=Clamp01(time/ArmJob.Grab);
                float carry=InverseLerp(ArmJob.Grab,ArmJob.Drop,time);
                float park=InverseLerp(ArmJob.Drop,ArmJob.End,time);
                float scale=Lerp(scoop?.27f:1,parcel.scale,ArmEase(carry,.04f,.58f));

                // Close on the narrower side. Match the fingertip radius
                // (hinge offset .16, tip vector -.46Y -.16Z) to the cargo width.
                float radius=Min(size.x,size.z)*scale*.5f;
                float span=Max(1,radius/.32f);
                float closed=Rad2Deg*(Asin((radius/span-.16f)/.487f)+Atan2(.16f,.46f));
                float open=closed+23;
                float gripHeight=Max(.69f,size.y*scale+.28f);
                float gripYaw=size.x<size.z?90:0;
                float clearance=Max(inlet.y,source.y)+.94f;
                Vector3 wrist;
                float yaw,opening;
                if(time<ArmJob.Grab)
                {
                    float extend=ArmEase(reach,.05f,.70f);
                    float top=Max(idle.y,source.y+gripHeight)+.64f;
                    float y=Lerp(idle.y,top,ArmEase(reach,0,.51f));
                    y=Lerp(y,source.y+gripHeight,ArmEase(reach,.58f,.91f));
                    wrist=Sweep(idle,source,extend,y);
                    yaw=LerpAngle(idleYaw,sourceYaw+gripYaw,extend);
                    opening=Lerp(idleOpening,open,extend);
                    opening=Lerp(opening,closed,ArmEase(reach,.86f,1));
                    span=Lerp(1,span,extend);
                }
                else if(job.carrying)
                {
                    float turn=ArmEase(carry,.22f,.78f);
                    float y=Lerp(source.y,clearance,ArmEase(carry,0,.32f));
                    y=Lerp(y,inlet.y,ArmEase(carry,.70f,1));
                    var bottom=Sweep(source,inlet,turn,y);
                    if(turn>0&&turn<1)
                        bottom.y=Max(bottom.y,g.ground.Get(bottom.x,-bottom.z)+.25f);
                    // A manual delivery can fill the inlet during the swing.
                    // Keep the suspended parcel clear until the slot opens.
                    if(carry>.65f&&belt.firstLoad<.28f)
                        bottom.y=Max(bottom.y,inlet.y+1.4f*(1-ArmEase(belt.firstLoad,.15f,.28f)));
                    wrist=bottom+Vector3.up*gripHeight;
                    float rotation=LerpAngle(sourceYaw,beltYaw,turn);
                    yaw=rotation+gripYaw;
                    opening=closed;
                    var model=parcel.model;
                    if(heldModel!=model)
                    {
                        if(heldModel)heldModel.gameObject.SetActive(false);
                        heldModel=model;
                        model.gameObject.SetActive(true);
                    }
                    float roll=0;
                    if(job.kind=="tire")
                    {
                        bottom.y+=.45f*scale;
                        roll=DeltaAngle(0,-job.roll*Rad2Deg)*(1-turn);
                    }
                    model.localScale=Vector3.one*scale;
                    model.SetPositionAndRotation(bottom,Quaternion.Euler(roll,rotation,0));
                }
                else
                {
                    float retract=ArmEase(park,.22f,1);
                    float y=inlet.y+gripHeight+.53f*ArmEase(park,.04f,.36f);
                    wrist=Sweep(inlet,idle,retract,Lerp(y,idle.y,retract));
                    yaw=LerpAngle(beltYaw+gripYaw,idleYaw,retract);
                    opening=Lerp(closed,open,ArmEase(park,0,.16f));
                    opening=Lerp(opening,idleOpening,retract);
                    span=Lerp(span,1,retract);
                }
                PoseArm(wrist,yaw,opening,span);
            }
        }
    }
}
