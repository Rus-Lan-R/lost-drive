using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class EconomyTests
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Lost Drive economy: " + message);
        }

        public static void Run()
        {
            Digging();
            ContainersAndSalvage();
            Trading();
        }

        static void Digging()
        {
            // Sweep the distribution instead of relying on one lucky seeded game.
            int total = 0, rare = 0, copper = 0, magnetCopper = 0;
            for (int i = 0; i < 1000; i++)
            {
                float roll = (i + .5f) / 1000;
                var scoop = Economy.DigLoot(.9f, "shovel", 16, roll, .5f);
                int price = Array.Find(goods, good => good.id == scoop.kind).price;
                Check(scoop.count == 1 && price > 0, "normal shovel yield");
                total += price;
                if (scoop.kind == "rare") rare++;
                if (scoop.kind == "wire") copper++;
                if (Economy.DigLoot(.9f, "magnet", 16, roll, .5f).kind == "wire") magnetCopper++;

                var bucket = Economy.DigLoot(10, "excavator", 106, roll, .99f);
                Check(bucket.count > 0 && bucket.count <= 4, "oversized bucket payout");
                if (bucket.kind == "rare" || bucket.kind == "board")
                    Check(bucket.count == 1, "one find multiplied by bucket size");
                Check(Economy.DigLoot(10, "excavator", 1, roll, .99f).count == 1, "bag overflow");
            }
            Check(rare > 0 && rare <= 10 && total >= 1800 && total <= 2600, "early shovel pacing");
            Check(magnetCopper > copper && magnetCopper < 500, "magnet copper odds");
            Check(Economy.DigLoot(.01f, "shovel", 16, 0, .99f).count == 0, "dust yielded gold");
            Check(Economy.DigLoot(10, "excavator", 0, 0, .99f).count == 0, "full bag yielded gold");
        }

        static void ContainersAndSalvage()
        {
            foreach (string kind in new[] { "box", "bag" })
            {
                int total = 0, disks = 0;
                for (int i = 0; i < 1000; i++)
                    for (int slot = 0; slot < 4; slot++)
                    {
                        string item = Economy.Unpack(kind, slot, (i + .5f) / 1000);
                        Check(sizes[item].weight == 0, "container spawned non-collectable item");
                        total += sizes[item].price;
                        if (item == "disk") disks++;
                    }
                Check(disks > 0 && disks < 100 && total > sizes[kind].price * 1000 && total < 11000,
                    "container opening should beat wholesale without guaranteed windfall");
                Check(Economy.DiskChance(kind) == 0, "cutting packages farms disks");
            }
            foreach (var entry in sizes)
            {
                if (entry.Value.weight == 0) continue;
                int baseRate = Economy.ScrapValue(entry.Key, false);
                Check(baseRate > 0 && baseRate < entry.Value.price, "whole item should be worth more");
                Check(Economy.ScrapValue(entry.Key, true) == baseRate * (Heavy(entry.Key) ? 2 : 1),
                    "crusher bonus for " + entry.Key);
            }
            var game = new Game(15, new State { seed = 15, random = 15 });
            var tv = game.Add("tv", game.p.x, game.p.z);
            game.BreakPiece(tv);
            game.BreakPiece(tv);
            Check(game.money == Economy.ScrapValue("tv", false), "dismantled item paid twice");
        }

        static void Trading()
        {
            var state = new State { first = false };
            int first = Economy.DeliveryFee(state, 0);
            Check(first == 50 && first >= gear["bag"].price && first >= gear["gloves"].price &&
                first < gear["bag"].price + gear["gloves"].price, "opening load must fund a choice");
            state.batches = 1;
            Check(Economy.DeliveryFee(state, 0) < first / 2, "starter bonus repeated");
            state.upgrades.Add("fleet");
            for (int i = 0; i < cargo.Length; i++)
            {
                int fee = Economy.DeliveryFee(state, i);
                Check(fee <= 240 && Math.Abs(fee - cargo[i].fee * 1.25f) <= .5f, "fleet bonus or passive earnings");
            }
            state.upgrades.Add("sorter");
            var game = new Game(15, state);
            game.s.inventory[0] = 2;
            int combined = game.Sell();
            game.s.inventory[0] = 1;
            int single = game.Sell();
            Check(combined >= single * 2, "splitting a sorted sale generates extra cash");
        }
    }
}
