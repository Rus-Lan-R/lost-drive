using System.Collections.Generic;

namespace LostDrive
{
    public sealed partial class Game
    {
        // The stacker caches both the physical dock and its section number.
        internal void ResetBeltDock()
        {
            dockIndex = -1;
            dockRetry = 0;
        }
    }

    public static partial class Conveyor
    {
        public static bool CanTrim(Game g, int index) =>
            index > 0 && index < Count(g) && !HasOutlet(g,index) && !HasFeeder(g,index) &&
            Linked(g,index,Position(g,index),Turns(g,index));

        // Keep only the detached decks. Cargo and machines keep running while
        // the editor is open, so undo must never rewind a saved yard.
        public sealed class Trims
        {
            readonly Stack<(BeltSection part, int arm, int mount)> removed = new();
            int tip = -1, count;

            public bool Take(Game g, int index, out int next)
            {
                next = index;
                if (!CanTrim(g,index)) return false;
                var part = g.s.extensions[index-1];
                int parent = Receiver(g,index), arm = g.ArmAt(index);
                int n = Count(g);
                if (!Remove(g,index)) return false;
                if (tip != index || count != n) removed.Clear();
                removed.Push((part,arm,g.ArmSectionAt(arm)));
                count = n-1;
                // A receiver always precedes its feeder, even at a fork.
                next = tip = parent;
                return true;
            }

            public bool CanRestore(Game g, int index)
            {
                if (removed.Count == 0 || index != tip || count != Count(g) || g.s.spareBelts <= 0) return false;
                var part = removed.Peek().part;
                // Never insert into a neighbouring branch that needs a repair.
                return Linked(g,count,part,part.turns,index) && GapAfter(g,index,part,part.turns) < 0 &&
                    Problem(g,part,part.turns,count,part.raised) == null;
            }

            public bool Restore(Game g, int index, out int next)
            {
                next = index;
                if (!CanRestore(g,index)) return false;
                var (part,arm,mount) = removed.Peek();
                if (!Move(g,part,part.turns,count,index,part.raised)) return false;
                removed.Pop();
                next = tip = count++;
                // At a fork Remove parks the claw on another tip or in stock.
                // Bring back only this claw, provided it hasn't been reassigned.
                if (arm >= 0 && g.ArmSectionAt(arm) == mount && g.ArmAt(next) < 0)
                    g.MountArm(next,arm);
                return true;
            }
        }

        // Only a broken joint directly feeding this receiver is eligible. A
        // healthy branch, even one blocked farther downstream, keeps its route.
        public static int GapAfter(Game g, int receiver, Pos at, int turns)
        {
            int n = Count(g);
            if (receiver < 0 || receiver >= n || at == null) return -1;
            var offset = Port * Forward(turns);
            var target = Input(g,receiver);
            if (!Linked(n,Center(at)+offset,target)) return -1;
            var inlet = Center(at)-offset;
            int gap = -1;
            float nearest = float.PositiveInfinity;
            for (int i = receiver+1; i < n; ++i)
            {
                if (Receiver(g,i) != receiver) continue;
                var output = Center(Position(g,i)) + Port * Forward(Turns(g,i));
                if (Linked(i,output,target) || !Linked(i,output,inlet)) continue;
                float distance = (output-inlet).sqrMagnitude;
                if (distance >= nearest) continue;
                gap = i;
                nearest = distance;
            }
            return gap;
        }

        // Insert before the feeder so receivers remain topologically sorted.
        // Read every implicit destination at its old index before shifting it.
        static void FillGap(Game g, int gap, BeltSection section)
        {
            var s = g.s;
            int Shift(int i) => i >= gap ? i+1 : i;
            var mounts = CaptureArmMounts(g);
            int n = Count(g);
            for (int i = gap; i < n; ++i)
            {
                int next = i == gap ? gap : Shift(Receiver(g,i));
                s.extensions[i-1].receiver = next == Local ? Local : next+1;
            }
            s.extensions.Insert(gap-1,section);
            foreach (var load in s.loads)
            {
                if (load.section == gap && load.progress > 1) load.progress = 1;
                load.section = Shift(load.section);
                load.source = load.source == gap ? 0 : Shift(load.source);
            }
            s.drone.section = Shift(s.drone.section);
            RemapArmMounts(g,mounts,Shift);
        }

        public static string RemoveProblem(Game g, int index)
        {
            int n = Count(g);
            if (index < 0 || index >= n) return "Выбери секцию";
            int arm = n == 1 ? g.ArmAt(index) : -1;
            if (arm >= 0 && g.ArmJobAt(arm)?.carrying == true)
                return Connected(g,index) ? "Дождись разгрузки роборуки" : "Сначала состыкуй ленту для разгрузки";
            if (Receiver(g,index) < 0 && !HasFeeder(g,index))
                foreach (var load in g.s.loads)
                    if (load.section == index)
                        return Connected(g,index) ? "Дождись разгрузки ленты" : "Сначала состыкуй ленту для разгрузки";
            return null;
        }

        public static bool Remove(Game g, int index)
        {
            if (RemoveProblem(g,index) != null) return false;
            g.ground.ReleaseBelt(Position(g,index));
            var s = g.s;
            int n = Count(g), parent = Receiver(g,index);
            var mounts = CaptureArmMounts(g);
            g.ResetBeltDock();
            if (n == 1)
            {
                // The purchased base and upgrades survive even in an empty yard.
                s.baseStored = true;
                s.baseLocal = false;
                for (int i = 0; i < mounts.Length; i++)
                    if (mounts[i] >= 0) g.SetArmMount(i,-1,true);
                s.drone.section = -1;
                return true;
            }

            // Keep the outlet with its line. Promote the first direct feeder
            // into its slot so the other branches can still point downstream.
            int promoted = -1;
            if (parent < 0)
                for (int i = index+1; i < n; ++i)
                    if (Receiver(g,i) == index) { promoted = i; break; }
            // Promoting an ordinary feeder transfers the old receiver to it.
            // If it already has a hopper, one complete line goes into stock.
            if (parent < 0 ? promoted < 0 || HasOutlet(g,promoted) : HasOutlet(g,index)) s.spareLines++;
            else s.spareBelts++;

            var order = new List<int>(n-1);
            var map = new int[n];
            for (int i = 0; i < n; ++i)
            {
                if (i == promoted || (i == index && promoted < 0)) continue;
                int old = i == index ? promoted : i;
                map[old] = order.Count;
                order.Add(old);
            }
            int neighbour = parent >= 0 ? parent : promoted;
            map[index] = neighbour < 0 ? -1 : map[neighbour];

            // Keep all shipment metadata and payment deferred. Re-queue the
            // removed deck's cargo and stop any handoff across a changed joint.
            foreach (var load in s.loads)
            {
                if (load.section == index)
                {
                    load.progress = 0;
                    load.source = 0;
                }
                else
                {
                    if (load.progress > 1 && Receiver(g,load.section) == index) load.progress = 1;
                    load.source = load.source > 0 && load.source < n && load.source != index ? map[load.source] : 0;
                }
                if (load.section >= 0 && load.section < n) load.section = map[load.section];
            }
            int destination = s.drone.section;
            s.drone.section = destination >= 0 && destination < n ? map[destination] : -1;

            // Resolve legacy implicit links before compacting the array.
            var extensions = new List<BeltSection>(n-2);
            foreach (int old in order)
            {
                if (old == 0) continue;
                var section = s.extensions[old-1];
                int target = old == promoted ? parent : Receiver(g,old);
                if (map[old] == 0)
                {
                    s.conveyor = new Pos(section.x,section.z);
                    s.hasConveyorPosition = true;
                    s.conveyorRaised = section.raised;
                    s.conveyorTurns = section.turns;
                    s.baseLocal = target == Local;
                    continue;
                }
                section.receiver = target == Local ? Local : map[target]+1;
                extensions.Add(section);
            }
            s.extensions = extensions;
            RemapArmMounts(g,mounts,i=>map[i],index);
            return true;
        }
    }
}
