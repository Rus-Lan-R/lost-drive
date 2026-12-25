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
            LiveMenus();
            Pile();
            SaveAndRelocate(roundTrip);
            FeedArm(roundTrip);
            LoadedArmChange(roundTrip);
            ProtectIntake();
            Belt();
            FullPile();
            Upgrades();
        }

        static void LiveMenus()
        {
            var g=Yard();
            var src=Source(g);
            g.ground.Dump(src.x,src.z,1.65f,1.5f);
            Check(g.Buy("conveyor"),"menu belt");
            var start=new Pos(g.p.x,g.p.z);
            var bot=g.s.digbot;
            int cash=g.money;
            g.s.loads.Add(new BeltLoad { section=0, amount=13, count=1, kind="box" });
            foreach(var menu in new[]{"unit","shop","upgrades","upgrade","map","worksite","monitor",
                "place","locate","reach","food","camp","truck","contract","progress","achievements",
                "journal","computer","result","coin","coins","victory"})
            {
                float before=g.s.time;
                for(int i=0;i<10;i++)LostDriveApp.StepMenu(g,menu,.1f);
                Check(Abs(g.s.time-before-1)<.001f,"wrong time in "+menu);
            }
            Check(bot.loads>0 && g.LevelOf("digbot")<100,"excavator stopped in settings");
            Check(g.money==cash+13 && g.s.loads.Count==0,"lost or repeated belt payout in menus");
            Check(Pos.Dist(start,g.p)<.001f && g.swing==0,"menu moved the player or used a tool");

            g.s.deliveryPaused=false;
            LostDriveApp.StepMenu(g,"shop",.1f);
            Check(g.s.hasTrip,"truck did not start in shop");
            float tripTime=g.s.trip.elapsed;
            float time=g.s.time, charge=g.LevelOf("digbot");
            var load=new BeltLoad { section=0, amount=7, count=1, kind="box" };
            g.s.loads.Add(load);
            foreach(var menu in new[]{"pause","reset","privacy",""})
                Check(!LostDriveApp.StepMenu(g,menu,5),"unexpected menu tick in "+menu);
            Check(g.s.time==time && g.LevelOf("digbot")==charge && load.progress==0,"pause leaked simulation time");
            Check(g.s.trip.elapsed==tripTime,"truck moved during pause");
            LostDriveApp.StepMenu(g,"shop",.1f);
            Check(Abs(g.s.time-time-.1f)<.001f && load.progress>0 && load.progress<.1f,"pause caught up on resume");
            LostDriveApp.StepMenu(g,"truck",TruckRoute.DropTime(g.s.trip.pad));
            Check(g.Tipped && g.s.batches==1,"truck failed to unload once in delivery menu");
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

        static void FeedArm(Func<State, State> roundTrip)
        {
            var g = Yard();
            var pivot = new Pos(20, -8);
            Check(g.Buy("conveyor") && g.Buy("arm") &&
                Conveyor.Move(g, new Pos(20, -15), 4, 1, Conveyor.Local), "arm line setup");
            var input = Conveyor.End(Conveyor.Position(g, 1), Conveyor.Turns(g, 1), false);
            // The old heading points away from the new intake. Mount the
            // second arm after positioning the machine, as in an existing yard.
            Check(g.DropUnit("digbot", pivot, 2) && g.BuyArm(1), "arm placement");
            var old = g.WorkSite("digbot");
            Check(Pos.Dist(old, input) > g.ArmReach, "expected backwards starting direction");
            var preview = g.DropPile(pivot);
            Check(preview != null && Pos.Dist(preview, input) < g.ArmReach &&
                Pos.Dist(preview, input) < Pos.Dist(pivot, input), "drop aimed away from working arm");
            Check(Pos.Dist(old, g.WorkSite("digbot")) < .001f, "preview changed the order");
            g.SwitchArm(1);
            Check(Pos.Dist(old, g.DropPile(pivot)) < .001f, "disabled arm attracted a load");
            g.SwitchArm(1);
            g.s.extraArms[0].charge = 0;
            Check(Pos.Dist(old, g.DropPile(pivot)) < .001f, "unpowered arm attracted a load");
            g.s.extraArms[0].charge = 100;
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            g.ground.Dump(20, -5, 1.6f, 1.5f);
            WaitForLoad(g);
            var pile = g.WorkSite("digbot");
            Check(Pos.Dist(pile, preview) < .001f && Pos.Dist(g.s.digbot, pivot) < .001f &&
                g.ground.Get(pile.x, pile.z) == 0, "old order did not retarget in place");
            int balance = g.money;
            g.Step(20, null);
            Check(g.s.digbot.loads > 0 && g.s.awards.armLoads > 0 && g.money > balance,
                "scrap outside arm reach never reached the conveyor");

            var manual = new Pos(24, -12);
            Check(g.SetWorkSite("digbot", manual), "manual pile placement");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            g.Step(8, null);
            Check(Pos.Dist(g.WorkSite("digbot"), manual) < .001f, "overwrote manual pile");
        }

        static void LoadedArmChange(Func<State, State> roundTrip)
        {
            var g = Yard();
            var pivot = new Pos(20, -8);
            Check(g.Buy("conveyor") && Conveyor.Move(g, new Pos(20, -15), 4, 1, Conveyor.Local) &&
                g.DropUnit("digbot", pivot, 2), "loaded arm placement");
            g.ground.Dump(23, -8, 1.2f, 1.2f);
            double mass = Mass(g);
            WaitForLoad(g);
            float load = g.s.digbot.volume;
            Check(g.BuyArm(1), "mount while carrying");
            var target = g.DropPile(pivot);
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            for (int i = 0; i < 100 && g.s.digbot.loads == 0; i++) g.Step(.1f, null);
            Check(g.s.digbot.loads == 1 && Abs(g.s.digbot.moved - load) < .001f &&
                g.ground.Get(target.x, target.z) > 0 && Math.Abs(Mass(g) - mass) < .001,
                "first loaded bucket missed a newly mounted arm or changed mass");
        }

        static void ProtectIntake()
        {
            var g = Yard();
            var pivot = new Pos(20, -9);
            var original = g.DropPile(pivot);
            Check(g.Buy("conveyor") && Conveyor.Move(g, new Pos(20, -15), 4) &&
                g.BuyArm(0) && !Conveyor.Connected(g, 0), "disconnected arm setup");
            Check(Pos.Dist(original, g.DropPile(pivot)) < .001f, "broken line attracted a load");
            Check(Conveyor.Move(g, Catalog.spots["conveyor"]) &&
                Conveyor.Move(g, new Pos(20, -15), 4, 1, Conveyor.Local) &&
                g.MountArm(1) && g.DropUnit("digbot", pivot, 2), "shared pile setup");
            // Both machines can reach this sample. The claw has already
            // committed to picking it up before the bucket chooses a cut.
            g.ground.Dump(23, -12, .1f, .5f);
            g.Step(.1f, null);
            Check(g.Arm != null && g.s.digbot.cycle == 0, "bucket competed for the claw's target");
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
