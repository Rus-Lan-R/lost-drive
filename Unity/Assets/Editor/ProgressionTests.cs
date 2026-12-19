using System;
using System.Collections.Generic;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class ProgressionTests
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception("Player progression: " + reason);
        }

        static Game Yard() => new Game(73, new State { seed = 73, random = 73, deliveryPaused = true });

        public static void Run(Func<State, State> roundTrip)
        {
            Unlocks();
            Career(roundTrip);
            Migration(roundTrip);
        }

        static void Unlocks()
        {
            var g = Yard();
            var ids = new HashSet<string>();
            Check(Progression.At(1).xp == 0 && g.Level("shovel") == 1, "missing starter tool");
            for (int level = 1; level <= Progression.MaxLevel; level++)
            {
                var stage = Progression.At(level);
                Check(stage.items.Length > 0 && !string.IsNullOrWhiteSpace(stage.title) &&
                    Progression.LevelAt(stage.xp) == level, "empty or unreachable level " + level);
                if (level > 1)
                {
                    // Give the exact price and all prerequisites, but stay one XP short.
                    g.s.bonusXp = stage.xp - 1;
                    Check(g.PlayerLevel == level - 1, "threshold before level " + level);
                    foreach (var id in stage.items)
                    {
                        var item = gear[id];
                        g.s.income = g.s.cost + item.price;
                        Check(string.IsNullOrEmpty(item.req) || g.Has(item.req), "later prerequisite for " + id);
                        if (id == "arm")
                            Check(g.FreeArmSection() == 0 && !g.BuyArm(0) && g.ArmCount == 0,
                                "direct placement bypassed arm lock");
                        Check(g.LevelLocked(id) && !g.Buy(id) && !g.Has(id) && g.money == item.price,
                            "purchased or charged before unlock: " + id);
                    }
                }

                g.s.bonusXp = stage.xp;
                foreach (var id in stage.items)
                {
                    Check(ids.Add(id) && Progression.RequiredLevel(id) == level && !g.LevelLocked(id) &&
                        UpgradePath.ById.ContainsKey(id), "invalid unlock: " + id);
                    Check(!string.IsNullOrWhiteSpace(ToolGuide.Hint(id, false)) &&
                        !string.IsNullOrWhiteSpace(ToolGuide.Hint(id, true)), "missing controls: " + id);
                    if (id == "shovel") continue;
                    int price = gear[id].price;
                    g.s.income = g.s.cost + price - 1;
                    Check(price > 0 && !g.Buy(id) && !g.Has(id) && g.money == price - 1, "credit: " + id);
                    g.s.income++;
                    Check(g.Buy(id) && g.Has(id) && g.Level(id) == 1 && g.money == 0 &&
                        g.PlayerLevel == level && g.Experience == stage.xp, "exact-price purchase: " + id);
                }
            }
            Check(ids.Contains("shovel") && ids.Count == gear.Count + 1 && ids.SetEquals(UpgradePath.ById.Keys),
                "shop, roadmap and upgrade paths disagree");
            Check(g.Experience == Progression.MaxXp && g.PlayerLevel == Progression.MaxLevel,
                "maximum level unreachable");
            g.s.sold = int.MaxValue;
            Check(g.PlayerLevel == Progression.MaxLevel, "experience overflow after reaching maximum level");
        }

        static void Career(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.s.deliveryPaused = false;
            Check(g.PlayerLevel == 1 && g.Experience == 0 && g.Accept(0), "starting yard");
            g.Step(TruckRoute.DropTime(0) + .1f, null);
            Check(g.money == Economy.FirstLoad && g.s.batches == 1 && g.Experience == 0, "idle delivery XP");

            g.Add("can", g.p.x, g.p.z);
            g.Step(.05f, null);
            Check(g.weight == 1 && g.Sell() > 0 && g.PlayerLevel == 2, "first sale did not unlock level two");
            int xp = g.Experience;
            Check(g.Sell() == 0 && g.Experience == xp, "empty sale XP");
            var disk = g.Add("disk", g.p.x, g.p.z);
            g.s.broken.Remove(disk.id);
            g.Step(.05f, null);
            Check(g.s.drives.Contains(disk.id) && g.Experience == xp + 15, "finding a disk");
            Check(g.ReadDisk(disk.id).HasValue && g.Experience == xp + 15 + 25, "checking a disk");
            xp = g.Experience;
            Check(!g.ReadDisk(disk.id).HasValue && g.Experience == xp, "repeated disk XP");

            var tv = g.Add("tv", g.p.x, g.p.z);
            g.BreakPiece(tv);
            Check(g.s.dismantled == 1 && g.Experience > xp, "dismantling XP");
            xp = g.Experience;
            g.BreakPiece(tv);
            var restored = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(restored.Experience == xp && restored.s.dismantled == 1 && restored.s.bonusXp == 0 &&
                restored.s.checkedIds.Contains(disk.id), "duplicate or missing XP after reload");
        }

        static void Migration(Func<State, State> roundTrip)
        {
            var old = new State { seed = 73, random = 73, sold = 1, volume = 2.5f };
            old.upgrades.AddRange(new[] { "conveyor", "arm", "bag" });
            int level = Progression.RequiredLevel("arm");
            int threshold = Progression.At(level).xp;
            int missing = threshold - Progression.Experience(old);
            var g = new Game(73, roundTrip(old));
            Check(missing > 0 && g.s.progressReady && g.s.bonusXp == missing &&
                g.PlayerLevel == level && g.Experience == threshold && !g.LevelLocked("arm") &&
                g.ArmCount == 1 && g.Has("bag"), "legacy ownership floor");
            g.s.inventory[0] = 1;
            Check(g.Sell() > 0 && g.Experience > threshold, "work lost to migration floor");
            int xp = g.Experience;
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.s.bonusXp == missing && g.Experience == xp && g.ArmCount == 1, "repeated migration");

            var veteran = new State { seed = 73, random = 73, sold = Progression.MaxXp };
            veteran.upgrades.Add("bag");
            var active = new Game(73, veteran);
            Check(active.s.bonusXp == 0 && active.PlayerLevel == Progression.MaxLevel,
                "legacy work replaced by equipment level");
        }
    }
}
