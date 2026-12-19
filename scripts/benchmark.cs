// Run with bash scripts/check-csharp.sh --benchmark. Compare timings and
// state hashes on the same Mono runtime. No Unity scene or player save is used.
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Xml.Serialization;
using LostDrive;

static class SimulationBenchmark
{
    static readonly XmlSerializer serializer = new XmlSerializer(typeof(State));
    const int Samples = 5;

    static string Checksum(Game game, int targets)
    {
        using var stream = new MemoryStream();
        serializer.Serialize(stream, game.s);
        using var writer = new BinaryWriter(stream);
        writer.Write(targets);
        foreach (float height in game.ground.Save()) writer.Write(height);
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "");
    }

    static Game Yard(string mode)
    {
        var game = new Game(73);
        if (mode == "first") return game;
        var s = game.s;
        s.income = 100000;
        s.bonusXp = Progression.MaxXp;
        if (mode == "pile")
        {
            for (int i = 0; i < 60; i++)
                game.Add(i%3 == 0 ? "tire" : i%3 == 1 ? "box" : "bag", i%10*.87f-3, 3+i/10*.91f);
            return game;
        }

        foreach (var id in new[] { "bag", "boots", "cart", "conveyor", "charger", "solar", "fuelStation",
                                  "arm", "spider", "drone", "robot", "radar", "digbot", "stacker" })
            if (!game.Buy(id)) throw new Exception("Unable to set up " + id);
        s.conveyor = new Pos(-1.2f, 1.45f);
        s.hasConveyorPosition = true;
        s.conveyorTurns = 2;
        for (int i = 1; i < 11; i++)
            s.extensions.Add(new BeltSection { turns = 2, x = -1.2f+i*4, z = 1.45f });
        s.armSection = 10;
        for (int i = 0; i < 11; i++)
            s.loads.Add(new BeltLoad { section = i, count = 1, kind = "bag", amount = 3 });
        if (mode == "rest") { game.p.x = Catalog.bed.x; game.p.z = Catalog.bed.z; }
        return game;
    }

    static void Run(string mode)
    {
        var times = new double[Samples];
        var allocations = new long[Samples];
        var timer = new Stopwatch();
        string expected = null;
        int sold = 0;
        // Warm up once, then time only simulation and target selection.
        for (int pass = -1; pass < Samples; pass++)
        {
            var game = Yard(mode);
            var move = new Pos();
            int targets = 0;
            long start = GC.GetAllocatedBytesForCurrentThread();
            timer.Restart();
            if (mode == "rest")
            {
                if (!game.Sleep(6)) throw new Exception("Unable to sleep");
            }
            else
            {
                for (int i = 0; i < 1200; i++)
                {
                    int stage = i / 120 % 4;
                    move.x = stage == 0 ? 1 : stage == 2 ? -1 : 0;
                    move.z = stage == 1 ? 1 : stage == 3 ? -1 : 0;
                    if (i%80 == 0 && game.s.items.Count != 0)
                        game.focus = game.s.items[i % game.s.items.Count];
                    game.Step(1f/60, move, null, i%100 < 25, i%240 < 80);
                    targets = unchecked(targets*31 + (game.NearPiece()?.id ?? -1));
                }
            }
            timer.Stop();
            if (pass < 0) continue;
            allocations[pass] = GC.GetAllocatedBytesForCurrentThread() - start;
            times[pass] = timer.Elapsed.TotalMilliseconds;
            sold = game.s.sold;
            string hash = Checksum(game, targets);
            expected ??= hash;
            if (hash != expected) throw new Exception("Non-repeatable result in " + mode);
        }
        Array.Sort(times);
        Array.Sort(allocations);
        Console.WriteLine($"{mode} {times[Samples/2]:F2}ms ({times[0]:F2}..{times[Samples-1]:F2}) " +
                          $"{allocations[Samples/2]}B sold={sold} {expected}");
    }

    static void Main()
    {
        foreach (string mode in new[] { "first", "pile", "works", "rest" }) Run(mode);
    }
}
