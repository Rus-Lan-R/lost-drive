using System;
using System.Collections.Generic;

namespace LostDrive
{
    public static class AchievementTests
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Lost Drive achievements: " + message);
        }

        static Game Yard() => new Game(73, new State { seed = 73, random = 73 });
        static Game Reload(Game g, Func<State, State> roundTrip) =>
            new Game(73, roundTrip(g.s), g.ground.Save());

        public static void Run(Func<State, State> roundTrip)
        {
            LegacyAndTiers(roundTrip);
            NightPickup(roundTrip);
            PaidArmLoad(roundTrip);
            Courier(roundTrip);
        }

        static void LegacyAndTiers(Func<State, State> roundTrip)
        {
            var old = new State { seed = 73, random = 73, awards = null, sold = 99, volume = 24.99f };
            var g = new Game(73, old);
            Check(g.AwardCount == 1 && g.CupTier == 1 && g.Earned("sale"), "legacy sales or bronze");
            g.PinAward("sale");
            Check(string.IsNullOrEmpty(g.s.awards.pinned), "pinned completed award");
            g.PinAward("hundred");
            g.PinAward("hundred");
            Check(string.IsNullOrEmpty(g.s.awards.pinned), "could not unpin");
            g.PinAward("hundred");
            g.s.checkedIds.AddRange(new[] { 1, 2, 3, 4 });
            g = Reload(g, roundTrip);
            Check(g.s.awards.pinned == "hundred" && g.Earned("disk") && g.AwardCount == 2,
                "lost pin or failed to count already checked disk");

            var events = new List<string>();
            g.earned = events.Add;
            g.s.volume = 25;
            g.s.sold = 100;
            g.s.batches = 1;
            g.Step(.05f, null);
            Check(g.CupTier == 1 && events.Count == 3 && events.Contains("dig") && events.Contains("truck") &&
                events.Contains("hundred") && string.IsNullOrEmpty(g.s.awards.pinned), "thresholds or auto-unpin");
            g.s.checkedIds.Add(5);
            g.RefreshAchievements();
            Check(g.Earned("files") && g.AwardCount == 6 && g.CupTier == 2, "silver");
            // Reading the journal clears unseen entries. Reload must not announce them again.
            g.s.awards.unseen.Clear();
            g = Reload(g, roundTrip);
            events.Clear();
            g.earned = events.Add;
            g.RefreshAchievements();
            Check(events.Count == 0 && g.AwardCount == 6 && g.s.awards.unseen.Count == 0, "replayed awards");

            g.s.inventory[0] = g.capacity;
            g.s.tool = "loader";
            g.p.y = 5;
            g.s.awards.pushed = 9.99f;
            g.s.improvements.Add(new Improvement { id = "shovel", rank = 2 });
            g.RefreshAchievements();
            Check(g.AwardCount == 6, "backpack, vehicle, partial volume or level three counted");
            g.s.upgrades.Add("cart");
            g.s.inventory[0] = g.capacity - 1;
            g.s.tool = "shovel";
            g.s.improvements[0].rank = 3;
            g.s.awards.pushed = 10;
            g.s.clues = 3;
            g.s.found = true;
            g.RefreshAchievements();
            Check(g.AwardCount == 11 && g.CupTier == 2 && !g.Earned("cart") && g.Earned("peak") &&
                g.Earned("blade") && g.Earned("upgrade") && g.Earned("clues") && g.Earned("wallet"),
                "equipment, summit or investigation milestones");
            g.s.inventory[0]++;
            g.RefreshAchievements();
            Check(g.Earned("cart") && g.CupTier == 3, "full cart or gold");

            g.p.y = 0;
            g.s.inventory[0] = 0;
            g.s.income = 500;
            g.s.upgrades.Add("conveyor");
            Check(Conveyor.Move(g, Conveyor.Extend(g, 1), 1, 1), "bend setup");
            var last = Conveyor.Extend(g, 0);
            g.s.extensions.Add(new BeltSection { x = last.x + 12, z = last.z });
            g.RefreshAchievements();
            Check(g.BrokenLink == 2 && !g.Earned("line"), "disconnected section counted");
            Check(Conveyor.Move(g, last, 0, 2), "could not connect third section");
            g.s.awards.nightScrap = 10;
            g.s.awards.armLoads = 10;
            g.RefreshAchievements();
            Check(g.Earned("line") && g.AwardCount == 15 && g.CupTier == 3, "connected chain or early platinum");
            g.s.extensions[1].x += 12;
            Check(g.BuyFood(new Basket { apples = 1 }, true), "order setup");
            g.p.x = g.s.foodTrip.parcel.x;
            g.p.z = g.s.foodTrip.parcel.z;
            g.TickCourier(CourierRoute.Outbound);
            g.RefreshAchievements();
            g = Reload(g, roundTrip);
            Check(g.AwardCount == 16 && g.CupTier == 4 && g.Earned("courier") && g.Earned("line") &&
                g.s.awards.cartFill == 100 && g.s.awards.peak >= 5, "lost best results or platinum");
            var fresh = Yard();
            Check(fresh.AwardCount == 0 && fresh.CupTier == 0, "new game inherited trophies");
        }

        static void NightPickup(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.Add("can", g.p.x, g.p.z);
            g.Step(.05f, null);
            g.s.time = 260;
            g.Add("disk", g.p.x, g.p.z);
            for (int i = 0; i < 9; i++) g.Add("wire", g.p.x, g.p.z);
            g.Step(.05f, null);
            Check(g.Night && g.weight == 10 && g.Earned("disk") && g.s.awards.nightScrap == 9 &&
                !g.Earned("night"), "daytime loot or quest item counted as night scrap");
            g = Reload(g, roundTrip);
            g.Add("bottle", g.p.x, g.p.z);
            g.Step(.05f, null);
            Check(g.s.awards.nightScrap == 10 && g.Earned("night"), "night collection after reload");
        }

        static void PaidArmLoad(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.s.upgrades.Add("conveyor");
            g.s.upgrades.Add("arm");
            g.s.armOff = true;
            g.s.awards.armLoads = 9;
            g.s.loads.Add(new BeltLoad { section = 0, amount = 4, count = 1, kind = "wire" });
            g.Step(2, null);
            Check(g.money == 4 && g.s.awards.armLoads == 9, "manual shipment credited to arm");
            g.s.loads.Add(new BeltLoad { section = 0, amount = 8, count = 2, kind = "wire", fromArm = true });
            g.Step(.5f, null);
            g = Reload(g, roundTrip);
            Check(g.money == 4 && !g.Earned("arm"), "arm rewarded before payment");
            int events = 0;
            g.earned = id => {
                if (id != "arm") return;
                Check(g.money == 12 && g.s.loads.Count == 0, "notification before shipment arrived");
                events++;
            };
            g.Step(2, null);
            g.RefreshAchievements();
            Check(g.s.awards.armLoads == 10 && g.Earned("arm") && events == 1, "count shipments once, not items");
        }

        static void Courier(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.s.income = 30;
            g.p.x = Game.Counter.x;
            g.p.z = Game.Counter.z;
            Check(g.BuyFood(new Basket { apples = 1 }, true), "delivery setup");
            g.Step(2, null);
            g = Reload(g, roundTrip);
            Check(!g.Earned("courier") && g.s.foodTrip.riding, "ordered but not received");
            g.TickCourier(CourierRoute.End);
            g.RefreshAchievements();
            Check(!g.Earned("courier") && g.s.foodTrip.Waiting, "unclaimed parcel counted");
            g.p.x = g.s.foodTrip.parcel.x;
            g.p.z = g.s.foodTrip.parcel.z;
            Check(g.TakeParcel(), "could not pick up parcel");
            g.RefreshAchievements();
            Check(g.Earned("courier"), "pickup not counted");
        }
    }
}
