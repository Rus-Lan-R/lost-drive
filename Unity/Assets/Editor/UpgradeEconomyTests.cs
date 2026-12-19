using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class UpgradeEconomyTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Upgrade economy: " + message);
        }

        static State Gear(int rank, params string[] ids)
        {
            var state = new State { seed = 73, random = 73 };
            foreach (string id in ids)
            {
                state.upgrades.Add(id);
                if (rank > 0) state.improvements.Add(new Improvement { id = id, rank = rank });
            }
            return state;
        }

        public static void Run()
        {
            var plain = Gear(0);
            Check(Economy.Sorted(plain, 20) == 20 && Economy.FileValue(plain, 20) == 20,
                "unowned workshop, scanner or sorter paid a bonus");
            foreach (var item in sizes)
            {
                Check(Economy.Sale(plain, item.Key, false) == item.Value.price &&
                    Economy.Sale(plain, item.Key, true) == Economy.ScrapValue(item.Key, false),
                    "base sale changed for " + item.Key);
            }
            for (int rank = 0; rank <= 3; rank++)
            {
                Deliveries(rank);
                Salvage(rank);
                SortingAndFiles(rank);
            }
        }

        static void Deliveries(int rank)
        {
            var fleet = Gear(rank, "fleet");
            fleet.first = false;
            Check(Economy.DeliveryFee(fleet, 0) == Economy.FirstLoad, "fleet inflated first payout");
            fleet.batches = 1;
            int[] small = { 23, 25, 28, 31 };
            int[] industrial = { 225, 252, 279, 306 };
            Check(Economy.DeliveryFee(fleet, 0) == small[rank] && Economy.DeliveryFee(fleet, 4) == industrial[rank],
                "fleet fee or rounding at rank " + rank);
        }

        static void Salvage(int rank)
        {
            var cutter = Gear(rank, "cutter");
            var both = Gear(rank, "cutter", "crusher");
            int[] parts = { 93, 100, 106, 112 };
            int[] crushed = { 186, 225, 265, 308 };
            int[] whole = { 250, 281, 312, 343 };
            Check(Economy.Sale(cutter, "car", true) == parts[rank] && Economy.Sale(cutter, "car", false) == 125,
                "cutter bonus or whole price at rank " + rank);
            Check(Economy.Sale(both, "car", true) == crushed[rank] &&
                Economy.Sale(both, "car", false) == whole[rank], "crusher payout at rank " + rank);

            foreach (var item in sizes)
            {
                if (item.Value.weight == 0) continue;
                string kind = item.Key;
                int scrap = Economy.Sale(both, kind, true);
                int intact = Economy.Sale(both, kind, false);
                Check(scrap > 0 && scrap < intact, "dismantling premium for " + kind);
                if (!Heavy(kind))
                    Check(scrap == Economy.Sale(cutter, kind, true) && intact == item.Value.price,
                        "crusher applied to light item " + kind);
                if (rank == 0) Check(scrap == Economy.ScrapValue(kind, true), "base crusher changed");
            }

            var g = new Game(73, both);
            Check(g.PiecePrice(null) == 0 && g.PiecePrice(new Piece { kind = "car" }) == whole[rank],
                "belt and direct sale disagree");
        }

        static void SortingAndFiles(int rank)
        {
            var sorter = Gear(rank, "sorter");
            Check(Economy.Sorted(sorter, 20) == 30 + 3 * rank, "sorter bonus");
            for (int n = 1; n < 20; n++)
                Check(Economy.Sorted(sorter, n) + Economy.Sorted(sorter, 20 - n) <= Economy.Sorted(sorter, 20),
                    "splitting a shipment created money");
            var scanner = Gear(rank, "scanner");
            var workshop = Gear(rank, "workshop");
            var both = Gear(rank, "scanner", "workshop");
            Check(Economy.FileValue(scanner, 20) == 20 + 5 * rank &&
                Economy.FileValue(workshop, 20) == 40 + 10 * rank &&
                Economy.FileValue(both, 20) == 40 + 15 * rank, "recovered file bonuses must add");
            Check(Economy.FileValue(both, 0) == 0 && Economy.Sorted(sorter, 0) == 0, "free income");
        }
    }
}
