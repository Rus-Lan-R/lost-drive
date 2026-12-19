namespace LostDrive
{
    public static partial class Conveyor
    {
        // Legacy saves store only the current destination. Ordinary sections
        // never gain a free hopper by moving or disconnecting from a parent.
        public static bool HasOutlet(Game g, int index) =>
            index >= 0 && index < Count(g) &&
            (Receiver(g,index) == Local || index > 0 && g.s.extensions[index-1].hasOutlet);

        public static bool SamePose(Game g, int index, Pos at, int turns, bool raised)
        {
            if (index < 0 || index >= Count(g) || at == null) return false;
            var installed = Position(g,index);
            return installed.x == at.x && installed.z == at.z && Raised(g,index) == raised &&
                Degrees(Turns(g,index)) == Degrees(turns);
        }

        public static bool CanMerge(Game g, int index, int target)
        {
            int n = Count(g);
            if (target < 0 || target >= n || index != n && !HasOutlet(g,index)) return false;
            // Index n is a new, independent purchase. Existing links may
            // also join a younger section provided it isn't their own feeder.
            for (int i = target; i >= index; i = Receiver(g,i))
                if (i == index) return false;
            return true;
        }

        // Even slot zero can be a standalone line after removing the original
        // bin conveyor. A merge always uses section reach, never bin reach.
        public static bool OutletLinked(int index, Pos at, int turns, Pos target, int targetTurns) =>
            at != null && target != null && Linked(index == 0 ? 1 : index,
                Center(at) + Port*Forward(turns), Center(target) - Port*Forward(targetTurns));

        // The arm must stay on an unoccupied intake when the old one becomes
        // a junction. Follow the first feeder at each fork in this branch.
        public static int OutletTip(Game g, int index)
        {
            for (int i = index+1, n = Count(g); i < n; i++)
                if (Receiver(g,i) == index) index = i;
            return index;
        }

        // AdvanceBelts and OpenRoutes process receivers before feeders. Move
        // just the target and its necessary ancestors ahead of the new feed,
        // leaving relative order intact within both sets. Expand all implicit
        // links, including those whose indices lie outside the moved range.
        static int[] OrderOutlet(Game g, int index, int target)
        {
            var s = g.s;
            int n = Count(g);
            var map = new int[n];
            int first = index, rest = index;
            for (int i = target; i >= index; i = Receiver(g,i))
            {
                map[i] = -1;
                rest++;
            }
            for (int i = 0; i < n; i++)
                map[i] = i < index || i > target ? i : map[i] < 0 ? first++ : rest++;

            var links = new BeltSection[n];
            for (int i = index == 0 ? 0 : 1; i < n; i++)
            {
                int parent = Receiver(g,i);
                var section = i == 0 ? new BeltSection {
                    x = Position(g).x, z = Position(g).z, turns = Turns(g),
                    raised = s.conveyorRaised, hasOutlet = true
                } : s.extensions[i-1];
                section.receiver = parent == Local ? Local : map[parent]+1;
                links[map[i]] = section;
            }
            if (index == 0)
            {
                var head = links[0];
                s.conveyor = new Pos(head.x,head.z);
                s.conveyorTurns = head.turns;
                s.conveyorRaised = head.raised;
                s.hasConveyorPosition = true;
                s.baseLocal = true;
            }
            for (int i = 1; i < n; i++) s.extensions[i-1] = links[i];
            return map;
        }

        public static bool SetOutlet(Game g, int index, int target, Pos at, int turns, bool raised,
                                     BeltSection[] group = null)
        {
            int n = Count(g);
            bool buying = index == n;
            if (n == 0 || !buying && !HasOutlet(g,index)) return false;
            if (group != null)
            {
                if (buying || group.Length != n || group[index] == null) return false;
                at = group[index];
                turns = group[index].turns;
            }
            if (at == null) return false;
            if (target != Local)
            {
                if (!CanMerge(g,index,target)) return false;
                var draft = group?[target];
                if (!OutletLinked(index,at,turns,draft ?? Position(g,target),draft?.turns ?? Turns(g,target)))
                    return false;
            }

            // Use the standard placement validators and charge only for new
            // hardware, including the warehouse case. No route or shipment
            // changes until the whole placement succeeds.
            int previous = buying ? Local : Receiver(g,index);
            if (group != null)
            {
                if (!MoveGroup(g,group)) return false;
            }
            else if (SamePose(g,index,at,turns,raised))
            {
                // A cart or loose scrap beside an installed deck must not
                // prevent switching its destination or disturb a working arm.
                g.ResetBeltDock();
            }
            else if (!Move(g,at,turns,index,buying ? Local : -1,raised)) return false;
            if (target == previous) return true;

            var s = g.s;
            var mounts = CaptureArmMounts(g);
            var map = target > index ? OrderOutlet(g,index,target) : null;
            int Shift(int i) => map != null && i >= 0 && i < n ? map[i] : i;
            var source = s.extensions[Shift(index)-1];
            source.hasOutlet = true;
            source.receiver = target == Local ? Local : Shift(target)+1;
            foreach (var load in s.loads)
            {
                // A parcel on a changing chute waits at the lip and joins the
                // normal merge queue. Cargo already downstream stays there.
                if (load.section == index && load.progress > 1) load.progress = 1;
                load.section = Shift(load.section);
                load.source = load.source == 0 || load.source == index ? 0 : Shift(load.source);
            }
            s.drone.section = Shift(s.drone.section);
            RemapArmMounts(g,mounts,Shift);
            return true;
        }
    }
}
