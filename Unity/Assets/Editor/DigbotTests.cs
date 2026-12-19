using System;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class DigbotTests
    {
        static readonly float[] flat = new float[((int)(Ground.Width / Ground.Cell) + 1) *
            ((int)(Ground.Depth / Ground.Cell) + 1)];

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Automatic excavator: " + message);
        }

        static Game Yard()
        {
            var g = new Game(73, new State { seed = 73, random = 73, bonusXp = Progression.MaxXp, deliveryPaused = true, income = 100000 }, flat);
            Check(g.Buy("digbot") && g.SetWorkSite(new Pos(18, -17)), "purchase or relocation failed");
            return g;
        }

        // Extend away from the landing so neither the tracks nor the destination
        // are part of the source. Use the actual base selected by the game.
        static Pos Source(Game g, float distance = 3)
        {
            var d = g.s.digbot;
            var site = g.s.site;
            float scale = distance / Pos.Dist(d, site);
            return new Pos(Round((d.x + (d.x - site.x) * scale) * 2) / 2,
                Round((d.z + (d.z - site.z) * scale) * 2) / 2);
        }

        static void WaitForLoad(Game g)
        {
            for (int i = 0; i < 150 && g.s.digbot.volume <= 0; i++) g.Step(.1f, null);
            Check(g.s.digbot.volume > 0, "failed to collect available scrap");
        }

        static double Mass(Game g)
        {
            double sum = 0;
            foreach (float height in g.ground.Save()) sum += height;
            return sum * Ground.Cell * Ground.Cell + g.s.digbot.volume;
        }

        public static void Run(Func<State, State> roundTrip)
        {
            Pile();
            SaveAndRelocate(roundTrip);
            Belt();
            FullPile();
            Upgrades();
        }

        static void Pile()
        {
            var g = Yard();
            var site = g.s.site;
            var d = g.s.digbot;
            int balance = g.money;
            g.Step(15, null);
            Check(d.loads == 0 && Mass(g) == 0, "manufactured material");
            var src = Source(g);
            g.ground.Dump(src.x, src.z, 1.65f, 1.5f);
            double before = Mass(g);
            d.off = true;
            g.Step(12, null);
            Check(d.loads == 0 && d.volume == 0, "ignored stop switch");
            d.off = false;
            WaitForLoad(g);
            Check(d.loads == 0 && Math.Abs(Mass(g) - before) < .001, "scooping changed total mass");
            g.Step(110, null);
            Check(d.loads > 1 && d.moved > 1 && g.ground.Get(site.x, site.z) > 1 &&
                g.ground.Get(src.x, src.z) < 1, "did not build a concentrated pile away from source");
            Check(g.money == balance && g.s.volume == 0 && g.s.sold == 0 && g.s.items.Count == 0,
                "moving terrain created income, excavation credit or items");
            int loads = d.loads;
            g.Step(24, null);
            Check(d.loads == loads && Math.Abs(Mass(g) - before) < .001,
                "recirculated the finished pile or lost material");
        }

        static void SaveAndRelocate(Func<State, State> roundTrip)
        {
            var g = Yard();
            var src = Source(g);
            g.ground.Dump(src.x, src.z, 1.3f, 1);
            g.s.heroDisk = g.Add("disk", src.x, src.z, .15f).id;
            double before = Mass(g);
            WaitForLoad(g);
            g.Step(.15f, null);
            Check(g.target != null && !g.target.buried, "off-screen digging did not reveal the disk");
            float cargo = g.s.digbot.volume;
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(Abs(g.s.digbot.volume - cargo) < .001f && g.SetWorkSite(new Pos(32, -32)),
                "could not restore and relocate loaded equipment");
            g.Step(20, null);
            var d = g.s.digbot;
            Check(d.loads == 1 && d.volume == 0 && Abs(d.moved - cargo) < .001f &&
                g.ground.Get(32, -32) > 0 && Math.Abs(Mass(g) - before) < .001,
                "lost or duplicated cargo during relocation");
        }

        static void Belt()
        {
            var g = Yard();
            var src = Source(g);
            var site = g.s.site;
            g.ground.Dump(src.x, src.z, 1.6f, 1.5f);
            double before = Mass(g);
            WaitForLoad(g);
            float cargo = g.s.digbot.volume;
            Check(g.Buy("conveyor"), "belt setup failed");
            g.s.hasConveyorPosition = true;
            g.s.conveyor = new Pos(site.x, site.z);
            g.Step(8, null);
            Check(g.s.digbot.volume == cargo && g.ground.Get(site.x, site.z) == 0,
                "unloaded into a newly blocked destination");
            float side = g.s.digbot.x >= site.x ? -1 : 1;
            g.s.conveyor.x += 1.5f * side;
            g.Step(35, null);
            Check(g.s.digbot.loads > 0 && g.ground.Get(site.x, site.z) > 0 &&
                g.ground.Get(site.x + side, site.z) == 0 && Math.Abs(Mass(g) - before) < .001,
                "belt interrupted conservation or was buried by the pile");
        }

        static void FullPile()
        {
            var g = Yard();
            var site = g.s.site;
            var src = Source(g);
            g.ground.Dump(site.x, site.z, 3, 3);
            g.ground.Dump(src.x, src.z, 1.2f, 1);
            g.Step(15, null);
            Check(g.s.digbot.loads == 0 && g.s.digbot.volume == 0, "overfilled a full landing");
            g.ground.Dig(site.x, site.z, 3.4f, 5);
            WaitForLoad(g);
        }

        static void Upgrades()
        {
            var g = Yard();
            var src = Source(g, 5.5f);
            g.ground.Dump(src.x, src.z, .1f, .5f);
            g.Step(12, null);
            Check(g.s.digbot.loads == 0, "reached beyond the stock arm");
            for (int i = 0; i < 3; i++) Check(g.Upgrade("digbot"), "upgrade failed");
            g.Step(15, null);
            Check(g.s.digbot.loads == 1 && Abs(g.s.digbot.moved - .125f) < .001f,
                "upgraded reach did not move the single distant sample");
        }
    }
}
