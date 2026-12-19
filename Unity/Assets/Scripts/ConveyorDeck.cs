using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        Mesh deck, previewDeck;
        static readonly Color32 Rubber = new Color32(48,46,57,255), Tread = new Color32(80,86,100,255);
        static readonly Color32 Guard = new Color32(255,211,95,255), FramePaint = new Color32(23,148,147,255);
        static readonly Color32 Rim = new Color32(225,156,53,255);

        // Profile relative to the load's contact point, left to right. Duplicate
        // vertices on each face keep the hard edges of the painted metal rails.
        static readonly Vector2[] Profile = {
            new Vector2(-.70f,-.29f), new Vector2(-.70f,-.026f), new Vector2(-.70f,.026f),
            new Vector2(-.54f,.026f), new Vector2(-.54f,-.044f),
            new Vector2( .54f,-.044f), new Vector2( .54f,.026f), new Vector2(.70f,.026f),
            new Vector2( .70f,-.026f), new Vector2( .70f,-.29f)
        };
        static readonly Color32[] Finish = {
            FramePaint, Rim, Guard, Rim, Rubber, Rim, Guard, Rim, FramePaint
        };

        readonly struct CrossSection
        {
            readonly Vector3 origin, right;

            public CrossSection(BeltBend path,float t,bool junction,bool incoming)
            {
                var point=path.Point(t,out var tangent);
                float width=1;
                if(junction)
                {
                    float distance=(incoming?t-.5f:1-t)*path.Length;
                    // Narrow each feeder into its own apron so neighbouring
                    // yellow rails disappear under the turntable, not over it.
                    width=Lerp(.64f,1,SmoothStep(0,1,(distance-.68f)/.81f));
                    if(!incoming)point.y=DeckHeight(point.y,path.Point(1,out _).y,distance);
                }
                origin=point;
                right=Vector3.Cross(tangent,Vector3.up)*width;
            }

            public Vector3 At(Vector2 offset) => origin + offset.x*right + offset.y*Vector3.up;
        }

        void PanelFace(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color)
        {
            int n=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for(int i=0;i<4;i++)colors.Add(color);
            Triangle(n,n+1,n+2); Triangle(n,n+2,n+3);
        }

        void ArrowOnDeck(Vector3 position,Vector3 forward)
        {
            var side=Vector3.Cross(forward,Vector3.up)*.28f;
            var back=position-Vector3.up*.018f-forward*.13f;
            var point=back+forward*.17f;
            Bar(back-side,point,forward*.086f,Guard);
            Bar(point,back+side,forward*.086f,Guard);
        }

        // A shared circular transfer table replaces the inside half of every
        // converging bend. Its deck sits just above the ends of the rails.
        const float HubRadius=1.07f;
        static float HubLift(float distance) => .076f*SmoothStep(1,0,(distance-.75f)/.57f);
        static float DeckHeight(float y,float hub,float distance) =>
            Lerp(hub,y,SmoothStep(0,1,(distance-HubRadius)/.62f));

        void Turntable(SectionView belt)
        {
            Vector3 center=belt.input+Vector3.up*.041f;
            Vector3 across=Vector3.Cross(belt.forward,Vector3.up);
            int pole=vertices.Count;
            vertices.Add(center);
            colors.Add(Rubber);
            const int segments=24;
            Vector3 a=belt.forward;
            for(int j=1;j<=segments;j++)
            {
                float angle=2*PI*j/segments;
                var b=Cos(angle)*belt.forward+Sin(angle)*across;
                var x=center+a*HubRadius;
                var y=center+b*HubRadius;
                Bar(x,y,Vector3.down*.31f,FramePaint);
                var inside=center+a*.94f;
                var next=center+b*.94f;
                PanelFace(inside,next,y,x,j%3==0?Rim:Guard);
                var p=center+a*.87f;
                var q=center+b*.87f;
                PanelFace(p,q,next,inside,j%3==0?Rubber:belt.marker);
                int n=vertices.Count;
                vertices.Add(q);vertices.Add(p);
                colors.Add(Rubber);colors.Add(Rubber);
                Triangle(pole,n,n+1);
                a=b;
            }
            // The double chevron points to the one outlet shared by all feeds.
            for(int k=-1;k<=1;k+=2)
                ArrowOnDeck(center+Vector3.up*.044f+belt.forward*(k*.19f),belt.forward);
        }

        // Normal joints share the exact middle cross-section. At a junction,
        // each incoming leg ends just inside the lip of the shared table.
        void DrawHalf(BeltBend path,bool incoming,bool terminal,bool junction=false)
        {
            float start=incoming?.5f:0, end=start+.5f;
            if(junction)
            {
                if(incoming)start+=.66f/path.Length;
                else end=1-.66f/path.Length;
            }
            int count=2*Clamp(RoundToInt((end-start)*path.Length*4),2,16);
            var a=new CrossSection(path,start,junction,incoming);
            for(int i=1;i<=count;i++)
            {
                var b=new CrossSection(path,Lerp(start,end,i/(float)count),junction,incoming);
                for(int j=0;j<Finish.Length;j++)
                {
                    Vector2 lo=Profile[j],hi=Profile[j+1];
                    var color=j==4&&(i&1)==0?Tread:Finish[j];
                    PanelFace(a.At(lo),a.At(hi),b.At(hi),b.At(lo),color);
                }
                a=b;
            }

            if(terminal)
            {
                var tip=path.Point(.5f,out var forward);
                var right=Vector3.Cross(forward,Vector3.up)*(incoming?-1:1);
                var lip=tip-Vector3.up*.044f;
                Bar(lip-right*.54f,lip+right*.54f,Vector3.down*.246f,Rubber);
                var rim=lip+Vector3.up*.07f;
                Bar(rim-right*.70f,rim-right*.54f,Vector3.down*.316f,FramePaint);
                Bar(rim+right*.54f,rim+right*.70f,Vector3.down*.316f,FramePaint);
            }
            float arrow=terminal ? start+.25f : incoming ? 2f/3 : 1f/3;
            if(junction)arrow=Lerp(start,end,incoming?.62f:.41f);
            var mark=path.Point(arrow,out var direction);
            if(junction&&!incoming)mark.y=DeckHeight(mark.y,path.Point(1,out _).y,(1-arrow)*path.Length);
            else direction.y=path.Grade(arrow);
            ArrowOnDeck(mark,direction);
        }

        void DrawDeck(bool preview)
        {
            for(int i=0;i<line.Count;i++)
            {
                var section=line[i];
                if(section.moving!=preview)continue;
                Vector3 center=section.center,dir=section.forward;
                bool open=HasInlet(i);
                var incoming=open||section.Junction ? new BeltBend(center-dir*(2*Conveyor.Port),dir,center,dir)
                    : line[section.feeder].span;
                float end=section.local ? IntakeStart : Conveyor.Port;
                var outgoing=section.toBelt ? section.span : new BeltBend(center,dir,center+dir*(2*end),dir);
                if(section.Junction)Turntable(section);
                DrawHalf(incoming,true,open,section.Junction);
                DrawHalf(outgoing,false,!section.toBelt,section.toJunction);
                ArrowOnDeck(center,dir);
                if(section.local)LocalIntake(section);
                if(section.raised)BridgeSupports(section);
            }
            UploadLine(preview?previewDeck:deck);
        }
    }
}
