using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static partial class Conveyor
    {
        // Take the snapshot before changing the section count or reordering
        // decks. A stored arm has no deck and remains in stock during edits.
        static int[] CaptureArmMounts(Game g)
        {
            var mounts = new int[g.ArmCount];
            for (int i=0;i<mounts.Length;i++) mounts[i]=g.ArmSectionAt(i);
            return mounts;
        }

        static void RemapArmMounts(Game g, int[] mounts, System.Func<int,int> shift, int removed=-1)
        {
            if (mounts.Length==0) return;
            var occupied = new bool[Count(g)];
            for (int i=1;i<occupied.Length;i++)
            {
                int receiver=Receiver(g,i);
                if (receiver>=0) occupied[receiver]=true;
            }
            // First reserve the arms that still have their physical intake.
            // A change of section number alone must not restart a grab.
            for (int i=0;i<mounts.Length;i++)
            {
                int old=mounts[i];
                if (old<0 || old==removed) continue;
                int next=shift(old);
                if (occupied[next]) continue;
                occupied[next]=true;
                if (old!=next) g.SetArmMount(i,next,false);
                mounts[i]=-1;
            }
            // A removed intake or a new junction may displace another arm.
            // Follow its branch, keeping the arm and cargo in stock on conflict.
            for (int i=0;i<mounts.Length;i++)
            {
                if (mounts[i]<0) continue;
                int tip=OutletTip(g,Max(0,shift(mounts[i])));
                g.SetArmMount(i,occupied[tip] ? -1 : tip,true);
                occupied[tip]=true;
            }
        }

        // Preview all new footprints together. A link can enter the space vacated
        // by its neighbour, but cannot overlap another proposed or stationary link.
        public static string GroupProblem(Game g, BeltSection[] parts, out int broken)
        {
            broken = -1;
            if (parts == null || parts.Length != Count(g)) return "Выбери линию заново";
            for (int i=0;i<parts.Length;i++)
            {
                var link = parts[i];
                if (link == null) continue;
                int parent = Receiver(g,i);
                if (parent >= 0 && parts[parent] == null) return "Выбери всю линию";
                if (parent != Local && broken < 0)
                {
                    Pos target = parent < 0 ? bin : End(parts[parent],parts[parent].turns,false);
                    if (!Linked(i,End(link,link.turns,true),target)) broken=i;
                }
                // Stationary decks may already be carrying loose scrap. Each
                // moved deck still checks its footprint against all neighbours.
                if (SamePose(g,i,link,link.turns,link.raised)) continue;
                var reason = Problem(g,link,link.turns,i,link.raised,parts);
                if (reason != null) return "№"+(i+1)+"  ·  "+reason;
            }
            return null;
        }

        public static bool MoveGroup(Game g, BeltSection[] parts)
        {
            if (GroupProblem(g,parts,out _) != null) return false;
            for (int i=0;i<parts.Length;i++)
            {
                var link=parts[i];
                if (link==null || SamePose(g,i,link,link.turns,link.raised)) continue;
                if (i==0)
                {
                    g.s.conveyor=new Pos(link.x,link.z);
                    g.s.hasConveyorPosition=true;
                    g.s.conveyorTurns=NormalizeTurns(link.turns);
                    g.s.conveyorRaised=link.raised;
                }
                else
                {
                    var installed=g.s.extensions[i-1];
                    installed.x=link.x;
                    installed.z=link.z;
                    installed.turns=NormalizeTurns(link.turns);
                    installed.raised=link.raised;
                }
                int arm=g.ArmAt(i);
                if (arm>=0) g.SetArmMount(arm,i,true);
            }
            g.ResetBeltDock();
            if (NeedsClearance(g,null,0,false,parts)) ClearDeck(g);
            return true;
        }

        // A socket is magnetic only at close range. Never silently replace a
        // built-in outlet, or route an earlier link back into a newer feeder.
        public static Pos SnapJoint(Game g, Pos cursor, int turns, int index, int preferred, bool raised, out int parent)
        {
            parent=preferred;
            if (preferred==Local) return cursor;
            Vector2 f=Forward(turns), center=Center(cursor);
            float best=1.12f;
            Pos result=cursor;
            for(int i=index==0?-1:0;i<index;i++)
            {
                var anchor=Target(g,i)-Port*f;
                if ((anchor-center).sqrMagnitude>16) continue;
                var snap=anchor+JointGap(g,index,i,f);
                float score=(snap-center).sqrMagnitude+(i==preferred?0:.15f);
                if (score>=best) continue;
                var candidate=new Pos(snap.x,snap.y);
                if(Problem(g,candidate,turns,index,raised)!=null)continue;
                parent=i;
                best=score;
                result=candidate;
            }
            return result;
        }

        public static bool Reconnect(Game g, Pos at, int turns, int index, int receiver, bool high)
        {
            if (index<=0 || index>=Count(g) || receiver<0 || receiver>=index ||
                Receiver(g,index)==Local || !Linked(index,Center(at)+Port*Forward(turns),Input(g,receiver))) return false;
            if (!Move(g,at,turns,index,-1,high)) return false;
            var mounts=CaptureArmMounts(g);
            g.s.extensions[index-1].receiver=receiver+1;
            RemapArmMounts(g,mounts,i=>i);
            return true;
        }
    }
}
