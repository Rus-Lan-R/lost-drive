using System;

namespace LostDrive
{
    public static class CoinTests
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Lost Drive coins: " + message);
        }

        public static void Run(Func<State, State> roundTrip)
        {
            for (int seed=1; seed<=5; seed++)
            {
                var sample = new Game(seed);
                Check(Array.IndexOf(sample.s.coins.diskIds,0)<0,"cache missing in a fresh yard");
            }
            var g = new Game(73);
            Check(g.s.coins.scattered && g.s.coins.diskIds.Length == 12 && g.s.coins.Types == 0,
                "missing caches or inherited coins");
            foreach (int id in g.s.coins.diskIds)
            {
                var disk = g.s.items.Find(item => item.id == id);
                Check(disk != null && disk.kind == "disk" && disk.buried && disk.y >= 0 &&
                    id != g.s.heroDisk && !g.s.broken.Contains(id), "invalid buried wallet " + id);
                Check(!g.ReadDisk(id).HasValue, "read an uncollected wallet");
                // Stage the full collection in the backpack, then save before opening it.
                g.s.items.Remove(disk);
                g.s.drives.Add(id);
            }
            g = new Game(1, roundTrip(g.s), g.ground.Save());
            var book = g.s.coins;
            foreach (int id in book.diskIds)
            {
                int before = g.money;
                long cents = book.TotalCents;
                var read = g.ReadDisk(id);
                Check(read.HasValue && read.Value.title != "wallet.dat" && !g.s.found &&
                    book.TotalCents > cents && g.money == before + read.Value.gain, "wallet payout " + id);
                Check(g.money == book.TotalCents / 100 && book.Change == book.TotalCents % 100,
                    "lost or rounded up cents");
                Check(!g.ReadDisk(id).HasValue, "duplicate wallet payout");
            }
            Check(book.Types == 6 && book.units[0] > 0 && book.units[0] < 100000000 && !g.pending,
                "missing currency or oversized BTC award");
            int serial = g.s.serial;
            g = new Game(1, roundTrip(g.s), g.ground.Save());
            Check(g.s.serial == serial && g.s.coins.Types == 6 && g.s.coins.TotalCents == book.TotalCents &&
                g.money == book.TotalCents / 100 && !g.ReadDisk(book.diskIds[0]).HasValue,
                "restoring the yard respawned or repaid wallets");
            for (int i = 0; i < 6; i++)
                Check(g.s.coins.units[i] == book.units[i] && g.s.coins.cents[i] == book.cents[i] &&
                    book.cents[i] > 0 && (i == 0 || book.units[i] > book.cents[i] * 1000),
                    "missing balance or expensive altcoin " + i);

            // Reconstruct a pre-update yard with the original quest and starter disk.
            var old = new Game(3373);
            LandTests.OpenCore(old);
            var legacy = roundTrip(old.s);
            legacy.ownedPlots = 0;
            legacy.items.RemoveAll(b => Array.IndexOf(old.s.coins.diskIds, b.id) >= 0);
            legacy.coins = null;
            g = new Game(1, legacy, old.ground.Save());
            Check(g.s.items.Count == old.s.items.Count && g.s.seed == 3373 && g.s.random == old.s.random &&
                g.target.id == old.target.id && Pos.Dist(g.target, old.target) == 0, "legacy yard migration");
            g.p.x = 4.1f;
            g.p.z = -1;
            var aim = new Pos(4.4f, -1);
            for (int i = 0; i < 100 && !g.s.drives.Contains(15); i++) g.Step(.05f, null, aim);
            Check(g.ReadDisk(15).HasValue && g.s.coins.Types == 1 && g.s.coins.units[2] == 37000000 &&
                g.s.coins.TotalCents == 37 && g.money == 0 &&
                !g.s.found, "starter shovel could not recover an altcoin wallet");
            Check(CoinBook.Quantity(0,800)=="0,000008" && CoinBook.Dollars(37)=="$0,37" &&
                CoinBook.Quantity(2,37000000)=="37 000 000", "wallet amount display");

            // Incoming disks use the same deterministic roll, without displacing all ordinary files.
            var source = new Game(73, new State{seed=73,random=73});
            int wallets=0;
            for(int i=0;i<160;i++)
            {
                var incoming = source.Add("disk",0,2);
                source.Step(.05f,null);
                if(source.s.broken.Contains(incoming.id))continue;
                Check(source.ReadDisk(incoming.id).HasValue,"delivered disk unreadable");
                if(source.CoinReceipt.HasValue)wallets++;
            }
            Check(wallets>10 && wallets<80, "electronic waste should mix wallets and ordinary files");
        }
    }
}
