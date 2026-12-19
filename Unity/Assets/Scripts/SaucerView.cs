using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        Transform wreck, pilot;
        MeshRenderer saucerShell;
        Material canopy, hull;
        float pilotYaw,greeting=-30;
        bool visitor;

        void BuildSaucer()
        {
            // The struts are fixed to the bottom of the landfill. The soil mesh
            // hides the buried half and exposes it as the player digs.
            wreck=Place("saucer",g.Saucer.At(2.55f));
            wreck.localRotation=Quaternion.Euler(-4,-6,-8);
            hull=new Material(mat);
            hull.SetFloat("_LDVisibility",.29f);
            saucerShell=wreck.GetComponent<MeshRenderer>();
            saucerShell.sharedMaterial=hull;
            var shield=Place("canopy",Vector3.zero);
            shield.SetParent(wreck,false);
            var renderer=shield.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            canopy=new Material(Resources.Load<Shader>("Canopy"));
            renderer.sharedMaterial=canopy;
            pilot=Place("pilot",Vector3.zero);
            pilot.SetParent(wreck,false);
            pilot.localPosition=Vector3.up*1.06f;
            pilot.GetComponent<MeshRenderer>().sharedMaterial=silhouette;
        }

        void SaucerFrame(float dt)
        {
            float distance=Pos.Dist(g.p,g.Saucer);
            if(distance>32 && !saucerShell.isVisible)return;
            float t=g.s.time;
            canopy.SetFloat("_Clock",t);
            float face=0;
            if(distance<11)
            {
                var local=wreck.InverseTransformPoint(g.p.At(g.p.y+1.25f));
                face=Atan2(-local.x,-local.z)*Rad2Deg;
            }
            pilotYaw=dt>0?MoveTowardsAngle(pilotYaw,face,dt*112):face;
            if(distance>13)visitor=false;
            if(distance<7&&!visitor)
            {
                visitor=true;
                if(t-greeting>14)greeting=t;
            }
            // The pilot peeks up, cocks its head, then gives a quick nod.
            float age=t-greeting;
            float peek=Sin(PI*Clamp01(age/1.65f));
            float nod=Sin(PI*Clamp01((age-.91f)/.44f));
            pilot.localPosition=Vector3.up*(1.06f+.11f*peek-.05f*nod);
            pilot.localRotation=Quaternion.Euler(-12*nod,pilotYaw,14*peek-11*nod);
        }
    }
}
