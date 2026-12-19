using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Conveyor;

namespace LostDrive
{
    // Detached preview, indexed exactly like the installed network. A drag
    // never edits the positions referenced by the save or a running machine.
    public sealed class BeltShape
    {
        public readonly BeltSection[] parts;
        public int Count { get; }
        public int SpanCount { get; private set; }
        bool[] span;
        readonly int pivot, steer;
        readonly int[] order;
        readonly Link[] links;
        readonly bool snake;
        const float Half = HalfDepth + .03f;

        struct Link
        {
            public int parent, feeders, leader, side;
            public bool fixedJoint;
            public float initialAngle;
            public Vector2 initial, axis, centre;
        }

        public BeltShape(Game g, int selected, bool snake, BeltSection[] initial=null)
        {
            int n = Conveyor.Count(g);
            parts = new BeltSection[n];
            links = new Link[n];
            pivot = selected;
            if (initial?.Length!=n || initial[selected]==null) initial=null;
            int root = selected;
            while (Receiver(g,root)>=0) root = Receiver(g,root);
            for (int i=root;i<n;i++)
            {
                int parent = Receiver(g,i);
                if (i!=root && (parent<0 || parts[parent]==null)) continue;
                var draft = initial?[i];
                var at = draft ?? Position(g,i);
                var b = parts[i] = new BeltSection {
                    x=at.x, z=at.z, turns=draft?.turns ?? Turns(g,i), raised=draft?.raised ?? Raised(g,i),
                    receiver=parent==Local ? Local : parent+1
                };
                ref var l = ref links[i];
                l.parent=parent;
                l.leader=-1;
                l.initial=l.centre=new Vector2(b.x,b.z);
                l.initialAngle=Degrees(b.turns);
                l.axis=Along(l.initialAngle);
                if (parent>=0) links[parent].feeders++;
                Count++;
            }
            SpanCount=Count;

            // Walk from the handle towards the outlet first. The remaining
            // branches are already topologically sorted in the save.
            order = new int[Count];
            int k=0;
            for (int i=pivot;i>=0;i=links[i].parent)
            {
                order[k++]=i;
                if (links[i].parent>=0) links[links[i].parent].leader=i;
            }
            for (int i=root;i<n;i++)
                if (parts[i]!=null && i!=pivot && links[i].leader<0)
                {
                    links[i].leader=links[i].parent;
                    order[k++]=i;
                }
            this.snake=snake && Count>1;
            if (!this.snake) return;
            steer = pivot==root ? (links[pivot].feeders==1 ? -1 : 0) :
                links[pivot].feeders==0 ? 1 : 0;
            for (int j=1;j<Count;j++)
            {
                int i=order[j];
                ref var l=ref links[i];
                int leader=l.leader;
                l.side=l.parent==leader ? -1 : 1;
                int joint=l.side<0 ? leader : i;
                // Move a junction and its attached mouths as one rigid fork.
                // Preserve existing sideways hairpins instead of folding rails.
                l.fixedJoint=links[joint].feeders>1 || Vector2.Dot(l.axis,links[leader].axis)<-.001f;
                l.centre=links[leader].centre+(l.fixedJoint ? l.initial-links[leader].initial :
                    l.side*Half*(links[leader].axis+l.axis));
            }
        }

        bool Contains(int i) => i>=0 && i<parts.Length && parts[i]!=null;
        public bool InSpan(int i) => Contains(i) && (span==null || span[i]);

        public void ClearSpan()
        {
            span=null;
            SpanCount=Count;
        }

        public bool SelectSpan(int first,int last)
        {
            if (!Contains(first) || !Contains(last)) return false;
            // Receiver indices strictly decrease. Advancing the larger index
            // finds the shared junction without walking unrelated branches.
            var path=new bool[parts.Length];
            int length=1;
            while (first!=last)
            {
                int i=Max(first,last);
                path[i]=true;
                length++;
                if (first==i) first=links[i].parent;
                else last=links[i].parent;
            }
            path[first]=true;
            span=path;
            SpanCount=length;
            return true;
        }

        public bool AllRaised => AtHeight(true);
        public bool AllLowered => AtHeight(false);

        bool AtHeight(bool raised)
        {
            foreach (int i in order)
                if (InSpan(i) && parts[i].raised!=raised) return false;
            return true;
        }

        public void SetRaised(bool raised)
        {
            foreach (int i in order)
                if (InSpan(i)) parts[i].raised=raised;
        }

        static Vector2 Along(float degrees) => new Vector2(-Sin(degrees*Deg2Rad),Cos(degrees*Deg2Rad));
        static Vector2 Spin(Vector2 v, float degrees)
        {
            float c=Cos(degrees*Deg2Rad), s=Sin(degrees*Deg2Rad);
            return new Vector2(c*v.x-s*v.y,s*v.x+c*v.y);
        }
        static float Angle(Vector2 axis) => Atan2(-axis.x,axis.y)*Rad2Deg;
        static void Place(BeltSection b, Vector2 at, int turns)
        {
            b.x=at.x; b.z=at.y; b.turns=turns;
        }

        public void Rotate(int step) => RotateDegrees(45f*step);

        // Dock the current draft to a port without reshaping its bends.
        public void Translate(Pos target)
        {
            var end=new Vector2(target.x,target.z);
            if (!snake) { Rigid(end,parts[pivot].turns); return; }
            var delta=end-links[pivot].centre;
            foreach (int i in order)
            {
                var b=parts[i];
                links[i].centre+=delta;
                b.x+=delta.x;
                b.z+=delta.y;
            }
            links[pivot].centre=end;
            Place(parts[pivot],end,parts[pivot].turns);
        }

        public void RotateDegrees(float degrees)
        {
            var head=parts[pivot];
            int turns=Heading(Degrees(head.turns)+degrees);
            if (turns==head.turns) return;
            float change=DeltaAngle(Degrees(head.turns),Degrees(turns));
            Vector2 centre=links[pivot].centre;
            if (!snake) { Rigid(centre,turns); return; }
            foreach (int i in order)
            {
                ref var link=ref links[i];
                link.centre=centre+Spin(link.centre-centre,change);
                link.axis=Spin(link.axis,change);
                var b=parts[i];
                var offset=new Vector2(b.x,b.z)-centre;
                Place(b,centre+Spin(offset,change),Heading(Degrees(b.turns)+change));
            }
        }

        // Always transform the original snapshot to avoid accumulating roundoff.
        void Rigid(Vector2 target, int turns)
        {
            float change=DeltaAngle(links[pivot].initialAngle,Degrees(turns));
            links[pivot].centre=target;
            foreach (int i in order)
            {
                var link=links[i];
                var at=target+Spin(link.initial-links[pivot].initial,change);
                Place(parts[i],at,Heading(link.initialAngle+change));
            }
        }

        public void Move(Pos target, int turns, bool raised)
        {
            var head=parts[pivot];
            head.raised=raised;
            var end=new Vector2(target.x,target.z);
            var start=links[pivot].centre;
            if (end==start && turns==head.turns) return;
            if (!snake) { Rigid(end,turns); return; }
            if (turns!=head.turns) RotateDegrees(Degrees(turns)-Degrees(head.turns));
            if (end==start) return;

            // Large jumps (map taps / dropped frames) must pull the chain in
            // the same direction as a continuous drag through those points.
            int steps=CeilToInt((end-start).magnitude/.5f);
            for (int step=1;step<=steps;step++)
                Pull(step==steps ? end : Vector2.Lerp(start,end,(float)step/steps));
        }

        void Pull(Vector2 at)
        {
            ref var head=ref links[pivot];
            if (steer!=0)
                head.axis=(Half*head.axis+steer*(head.centre-at)).normalized;
            head.centre=at;
            Place(parts[pivot],at,Heading(Angle(head.axis)));
            for (int j=1;j<Count;j++)
            {
                int i=order[j];
                ref var l=ref links[i];
                ref var lead=ref links[l.leader];
                var b=parts[l.leader];
                Vector2 centre=new Vector2(b.x,b.z);
                if (l.fixedJoint)
                {
                    float turn=Degrees(b.turns)-lead.initialAngle;
                    Vector2 offset=Spin(l.initial-lead.initial,turn);
                    l.centre=lead.centre+offset;
                    l.axis=Along(l.initialAngle+turn);
                    Place(parts[i],centre+offset,Heading(l.initialAngle+turn));
                    continue;
                }

                // The free tip trails its previous position. Keep this guide
                // continuous, independent of rounding and the visual bend gap.
                var joint=lead.centre+l.side*Half*lead.axis;
                var pull=Half*l.axis+l.side*(l.centre-joint);
                float a=Angle(lead.axis);
                float diff=DeltaAngle(a,Angle(pull));
                l.axis=Along(a+Clamp(diff,-90,90));
                l.centre=joint+l.side*Half*l.axis;

                int turnHere=Heading(Angle(l.axis));
                float bend=Abs(DeltaAngle(Degrees(b.turns),Degrees(turnHere)));
                // Extend both halves to their common tangent so the inside
                // rails clear each other, even on a right-angle corner.
                float gap=Half+HalfWidth*Tan(.5f*bend*Deg2Rad);
                Vector2 delta=l.side*gap*(Along(Degrees(b.turns))+Along(Degrees(turnHere)));
                Place(parts[i],centre+delta,turnHere);
            }
        }
    }
}
