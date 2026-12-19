using System;
using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        public const float LoadReach = 1.65f;
        const float Spacing = .28f;
        const float TravelTime = 1.15f, TransferTime = .36f;
        public float BeltSpeed => 1 + .25f * Bonus("conveyor");

        // Saved progress uses 0..1 for a section, 1..2 for the handoff.
        // Convert both halves and the handoff into one uninterrupted trip.
        public static float SpanProgress(float progress, bool receiving)
        {
            float time = receiving ? (.5f + progress) * TravelTime + TransferTime :
                progress <= 1 ? (progress - .5f) * TravelTime :
                .5f * TravelTime + (progress - 1) * TransferTime;
            return time / (TravelTime + TransferTime);
        }

        public int PiecePrice(Piece item) => item == null ? 0 : Economy.Sale(s, item.kind, false);

        // Receivers are always older. One forward pass finds every open
        // route, even when an earlier purchase broke a different branch.
        bool[] openRoutes = Array.Empty<bool>();
        bool[] OpenRoutes(int count)
        {
            if (count > openRoutes.Length) openRoutes = new bool[count * 2];
            for (int i = 0; i < count; i++)
            {
                int parent = Conveyor.Receiver(this, i);
                openRoutes[i] = (parent < 0 || openRoutes[parent]) &&
                    Conveyor.Linked(this, i, Conveyor.Position(this, i), Conveyor.Turns(this, i));
            }
            return openRoutes;
        }

        // The nearest usable section can be approached from a side or either end.
        public int NearestSection(Pos point, float reach, bool connectedOnly = false, bool groundOnly = false)
        {
            int best = -1;
            float distance = float.PositiveInfinity;
            int count = Conveyor.Count(this);
            var open = connectedOnly ? OpenRoutes(count) : null;
            for (int i = 0; i < count; ++i)
            {
                if ((connectedOnly && !open[i]) || (groundOnly && Conveyor.Raised(this,i))) continue;
                Pos at = Conveyor.Position(this, i);
                float dx = point.x - at.x, dz = point.z - at.z;
                float d = dx * dx + dz * dz;
                if (d >= distance || d > (reach + 2.2f) * (reach + 2.2f)) continue;
                if (!Conveyor.Overlaps(at, point, reach, Conveyor.Turns(this, i))) continue;
                distance = d;
                best = i;
            }
            return best;
        }

        public int LoadingSection => NearestSection(p, LoadReach, groundOnly:true);

        // First missing link, starting from the receiving bin.
        public int BrokenLink
        {
            get
            {
                int count = Conveyor.Count(this);
                for (int i = 0; i < count; ++i)
                    if (!Conveyor.Linked(this, i, Conveyor.Position(this, i), Conveyor.Turns(this, i))) return i;
                return -1;
            }
        }

        bool IntakeFree(int section)
        {
            foreach (var load in s.loads)
            {
                if (load.section == section && load.progress < Spacing) return false;
                // A parcel already crossing a gap has priority over a new deposit.
                if (load.progress > 1 && load.section > 0 && Conveyor.Receiver(this, load.section) == section &&
                    Conveyor.Linked(this, load.section, Conveyor.Position(this, load.section), Conveyor.Turns(this, load.section)))
                    return false;
            }
            return true;
        }

        void EnqueueLoad(BeltLoad load, int[] inventory = null)
        {
            if (load.kind == "bag")
                load.contents = BeltScanner.Contents(inventory, s.time, s.sold + s.loads.Count);
            s.loads.Add(load);
        }

        // A hand-carried item and the backpack travel as a single shipment.
        // The price is fixed when unloading, including any owned sorter/crusher.
        public bool LoadBelt(bool includeBag = true, int section = -1)
        {
            if (section < 0) section = LoadingSection;
            if (section < 0 || section >= Conveyor.Count(this) || Conveyor.Raised(this,section) ||
                !Conveyor.Overlaps(Conveyor.Position(this, section), p, LoadReach, Conveyor.Turns(this, section))) return false;
            Piece item = held;
            int units = includeBag ? weight : 0;
            if (item == null && units == 0) return false;
            if (!IntakeFree(section))
            {
                notify?.Invoke(Conveyor.Connected(this, section) ? "Вход занят. Подожди секунду" :
                    "Лента заполнена. Соедини секции", "click", null);
                return false;
            }
            int amount = (includeBag ? value : 0) + PiecePrice(item);
            if (amount <= 0) return false;
            EnqueueLoad(new BeltLoad { section = section, amount = amount,
                kind = item?.kind ?? "bag", count = units + (item == null ? 0 : 1) }, units > 0 ? s.inventory : null);
            if (item != null) Remove(item);
            if (includeBag) Array.Clear(s.inventory, 0, s.inventory.Length);
            notify?.Invoke(Conveyor.Connected(this, section) ? "На ленте  ·  " + Cash(amount) :
                "Груз на ленте. Соедини её с приёмкой", "swish", null);
            return true;
        }

        bool CatchOnBelt(Piece item, float radius)
        {
            if (!Has("conveyor")) return false;
            int section = NearestSection(item, Mathf.Min(.32f, radius * .6f), groundOnly:true);
            if (section < 0 || !IntakeFree(section)) return false;
            int amount = PiecePrice(item);
            if (amount <= 0) return false;
            EnqueueLoad(new BeltLoad { section = section, amount = amount, kind = item.kind, count = 1 });
            Remove(item);
            return true;
        }

        // Scratch queues use one-based indices into the save list. Each section
        // holds only a few loads at the enforced spacing. Grouping them locally
        // avoids testing every parcel against every other parcel in the yard.
        struct BeltLane
        {
            public int first;
            public bool blocked;
            public BeltLoad reserved;
        }
        BeltLane[] lanes = Array.Empty<BeltLane>();
        int[] following = Array.Empty<int>();

        void AdvanceBelts(float dt)
        {
            if (s.loads.Count == 0) return;
            int count = Conveyor.Count(this);
            if (count == 0) return;
            dt *= BeltSpeed;
            if (count > lanes.Length) lanes = new BeltLane[count * 2];
            if (s.loads.Count > following.Length) following = new int[s.loads.Count * 2];
            Array.Clear(lanes, 0, count);
            for (int i = 0; i < s.loads.Count; i++)
            {
                var load = s.loads[i];
                int section = load.section;
                if (section < 0 || section >= count) continue;
                // Keep each lane ordered from output to input without changing
                // the original arrival order used to break ties at a merge.
                ref int slot = ref lanes[section].first;
                while (slot != 0 && s.loads[slot - 1].progress >= load.progress)
                    slot = ref following[slot - 1];
                following[i] = slot;
                slot = i + 1;

                int receiver = Conveyor.Receiver(this, section);
                if (receiver < 0 || load.progress + dt / TravelTime < 1 ||
                    !Conveyor.Linked(this, section, Conveyor.Position(this, section), Conveyor.Turns(this, section)))
                    continue;
                // Oldest waiting load wins. A parcel already on the bridge
                // retains priority even after saving, reloading or moving belts.
                ref var reserved = ref lanes[receiver].reserved;
                if (reserved == null || (load.progress > 1 && reserved.progress <= 1)) reserved = load;
            }

            // Update downstream first, so a gap can be used as soon as it
            // opens. Newly transferred loads never move twice in one tick.
            bool soldAny = false;
            for (int section = 0; section < count; section++)
            {
                int index = lanes[section].first;
                if (index == 0) continue;
                int receiver = Conveyor.Receiver(this, section);
                float limit = float.PositiveInfinity;
                for (; index != 0; index = following[index - 1])
                {
                    var load = s.loads[index - 1];
                    float next = load.progress + dt / (load.progress < 1 ? TravelTime : TransferTime);
                    if (load.progress < 1 && next > 1)
                        next = 1 + (next - 1) * TravelTime / TransferTime;
                    next = Mathf.Clamp(next, 0, limit);
                    if (next > 1 && (receiver < 0
                        ? !Conveyor.Linked(this, section, Conveyor.Position(this, section), Conveyor.Turns(this, section))
                        : lanes[receiver].reserved != load || lanes[receiver].blocked))
                        next = 1;
                    load.progress = next;
                    if (next < 2)
                    {
                        limit = Mathf.Max(0, next - Spacing);
                        if (next < Spacing) lanes[section].blocked = true;
                        continue;
                    }
                    limit = 2 - Spacing;
                    if (receiver < 0) soldAny = true;
                    else
                    {
                        load.source = section;
                        load.section = receiver;
                        load.progress = (next - 2) * TransferTime / TravelTime;
                        lanes[receiver].blocked = true;
                    }
                }
            }
            // Other terminals can finish on the same tick. Keep lane indices
            // stable until every load has advanced, then compact in one pass.
            if (!soldAny) return;
            int keep = 0;
            for (int i = 0; i < s.loads.Count; i++)
            {
                var load = s.loads[i];
                if (load.progress < 2 || load.section < 0 || load.section >= count)
                    s.loads[keep++] = load;
                else PayShipment(load);
            }
            s.loads.RemoveRange(keep, s.loads.Count - keep);
        }

        void PayShipment(BeltLoad sold)
        {
            var outlet = Conveyor.Receiver(this,sold.section) == -1 ? bin : Conveyor.Position(this, sold.section);
            s.income += sold.amount;
            Recycle(sold.count);
            if (sold.fromArm) s.awards.armLoads++;
            if (sold.fromDrone || sold.fromStacker) FleetPayment(sold.amount, sold.fromDrone, outlet);
            else if (sold.fromArm) notify?.Invoke("+" + Cash(sold.amount), "armSale", outlet);
            else notify?.Invoke("Переработано  +" + Cash(sold.amount), "cash", outlet);
        }
    }
}
