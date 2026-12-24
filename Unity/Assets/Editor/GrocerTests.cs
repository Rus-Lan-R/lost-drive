using System;

namespace LostDrive
{
    public static class GrocerTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Lost Drive groceries: " + message);
        }

        static Game Yard(int cash = 100) => new Game(73, new State {
            seed = 73, random = 73, income = cash, needsReady = true, energy = 50, satiety = 50
        });

        static void MoveTo(Game g, Pos point)
        {
            g.p.x = point.x;
            g.p.z = point.z;
        }

        static readonly Basket Mixed = new Basket { apples = 2, sandwiches = 1, bowls = 1 };

        public static void Run(Func<State, State> roundTrip)
        {
            Checkout();
            Meals(roundTrip);
            WalkToShop(roundTrip);
            Route();
            ChaseRunner();
            MeetCourier(roundTrip);
            ExtendedRoute(roundTrip);
            LegacyOrder(roundTrip);
        }

        static void Checkout()
        {
            Check(Game.Food[0].price == 4 && Game.Food[1].price == 12 && Game.Food[2].price == 22 &&
                Mixed.Cost == 42 && Game.BikeFee == 6, "menu or delivery fee");
            var g = Yard(42);
            Check(!g.BuyFood(Mixed, false) && !g.BuyFood(Mixed, true) && g.CanOrder,
                "remote free pickup or delivery on credit");
            MoveTo(g, Game.Counter);
            Check(!g.BuyFood(default, false) && !g.BuyFood(new Basket { apples = -1, bowls = 2 }, false) &&
                !g.BuyFood(new Basket { apples = 5, sandwiches = 2 }, false) && g.money == 42 && g.FoodLeft == 0,
                "invalid basket changed cash or stock");
            Check(new Basket { apples = 6 }.Valid && g.BuyFood(Mixed, false) && g.money == 0 && g.CanOrder &&
                g.Stock(0) == 2 && g.Stock(1) == 1 && g.Stock(2) == 1, "in-store purchase");
            Check(!g.BuyFood(Mixed, false) && g.FoodLeft == 4 && g.money == 0, "in-store overdraft");
        }

        static void Meals(Func<State, State> roundTrip)
        {
            var g = Yard();
            MoveTo(g, Game.Counter);
            Check(g.BuyFood(Mixed, false), "meal setup");
            g.s.satiety = 100;
            Check(!g.Eat(2) && !g.Warm && g.Stock(2) == 1, "wasted hot meal when full");
            g.s.energy = g.s.satiety = 0;
            Check(g.Eat(0) && g.s.satiety == 20 && g.s.energy == 0, "apple");
            Check(g.Eat() && g.s.satiety == 75 && g.s.energy == 5 && !g.Eat(), "sandwich");
            g.s.time = 17;
            Check(g.Eat(2) && g.s.satiety == 100 && g.s.energy == 17 && g.Warm, "hot meal or cap");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.FoodLeft == 1 && g.Stock(0) == 1 && g.Warm, "saved stock or warmth");
            g.TickNeeds(10);
            float reduced = 17 - g.s.energy;
            g.s.time = 77;
            Check(!g.Warm, "warmth lasted more than a minute");
            float before = g.s.energy;
            g.TickNeeds(10);
            Check(Math.Abs(reduced - (before - g.s.energy) * .7f) < .001f, "hot meal fatigue reduction");
        }

        static void WalkToShop(Func<State, State> roundTrip)
        {
            var g = Yard();
            g.s.arrival = 100;
            var gate = YardObstacles.Entrance;
            Check(Pos.Dist(g.p, Game.Counter) > 45 && Game.Counter.x < gate.x - 25 && Game.Counter.z > gate.z,
                "shop must be well beyond the gate");
            Check(!YardObstacles.Blocked(g, 4.25f, -24.5f, .4f) &&
                YardObstacles.Blocked(g, Game.Grocer.x, Game.Grocer.z, .4f), "shop collider did not move");
            MoveTo(g, new Pos(4.25f, -21.6f));
            Check(!g.AtGrocer && !g.BuyFood(Mixed, false), "old shop still sells groceries");
            MoveTo(g, new Pos(0, 2));
            g.s.waypoint = Game.Counter;
            g.s.hasWaypoint = true;
            bool passedGate=false, turned=false;
            for (int i=0; i<300 && !g.AtGrocer; i++)
            {
                var destination=g.ShopDirection;
                g.Step(.05f, new Pos(destination.x-g.p.x, destination.z-g.p.z));
                passedGate |= Pos.Dist(g.p,gate)<1.5f;
                turned |= Pos.Dist(g.p,Game.ShopTurn)<2;
                Check(g.p.y < .15f, "road to shop runs into a heap");
            }
            Check(passedGate && turned, "waypoint should follow the road through the gate");
            Check(!g.s.hasWaypoint && g.AtGrocer && g.BuyFood(Mixed, false), "could not shop after walking");

            var old = new State { seed=73, hasWaypoint=true, waypoint=new Pos(4.25f, -21.6f) };
            var ground = new Ground(73);
            var item = new Piece { id=1, kind="disk", buried=true, depth=1, x=Game.Grocer.x, z=Game.Grocer.z };
            old.items.Add(item);
            g = new Game(73, roundTrip(old), ground.Save());
            Check(Pos.Dist(g.s.waypoint, Game.Counter) < .01f && g.ground.Get(Game.Counter.x,Game.Counter.z) == 0 &&
                g.s.items.Count == 1 && g.s.items[0].id == 1 && Pos.Dist(g.s.items[0],Game.Grocer) > 3,
                "shop migration lost the waypoint or buried salvage");
            g.ground.Dump(Game.Counter.x,Game.Counter.z,.6f,1);
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.ground.Get(Game.Counter.x,Game.Counter.z) > .9f, "regraded shop on every load");
        }

        static void Route()
        {
            var g = Yard();
            g.s.arrival = 100;
            g.s.upgrades.Add("conveyor");
            g.s.hasConveyorPosition = true;
            g.s.conveyor = new Pos(-3, 3);
            Check(g.BuyFood(Mixed, true), "could not order around conveyor");
            var trip = g.s.foodTrip;
            Check(Pos.Dist(trip.bike, Game.Counter)<.1f, "courier did not leave the shop");
            bool passedGate = false;
            for (int i=0; i<400 && trip.riding; i++)
            {
                g.TickCourier(.05f);
                var q = trip.bike;
                passedGate |= Pos.Dist(q, YardObstacles.Entrance)<2;
                Check(!YardObstacles.Blocked(g,q.x,q.z,.38f), "courier hit a building or conveyor");
                Check(g.ground.Get(q.x,q.z)<.55f, "left the road for a heap");
                if (!trip.arrived) Check(g.FoodLeft == 0, "received before handoff");
            }
            Check(passedGate && g.FoodLeft == 4 && g.CanOrder && Pos.Dist(trip.bike, Game.Counter)<.05f,
                "missed gate, handoff or return");
            g.s.conveyor = new Pos(Game.Counter.x,Game.Counter.z);
            Check(!g.BuyFood(Mixed,true) && g.money==52, "charged for a blocked departure");
        }

        static void ChaseRunner()
        {
            var g=Yard();
            g.s.upgrades.AddRange(new[]{"conveyor","cart","boots"});
            g.s.conveyorRaised=true;
            Check(g.BuyFood(Mixed,true), "runner setup");
            var t=g.s.foodTrip;
            var move=new Pos(1,-1);
            for(int i=0; i<180 && !t.arrived; i++)g.Step(.05f,move,null,true);
            Check(t.arrived && g.FoodLeft==4 && Pos.Dist(g.p,new Pos(0,2))>10 &&
                Pos.Dist(t.bike,g.p)<2.6f, "delivery failed to follow a running player");
        }

        static void MeetCourier(Func<State, State> roundTrip)
        {
            var g = Yard(48);
            Check(g.BuyFood(Mixed, true) && !g.BuyFood(Mixed, true) && g.money == 0 && g.FoodLeft == 0,
                "order charged or handed over incorrectly");
            g.Step(3, null);
            var t = g.s.foodTrip;
            Check(t.riding && t.distance > 0 && t.speed > 0 && !t.arrived, "bike did not depart");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(Pos.Dist(g.s.foodTrip.bike,t.bike) < .001f && g.s.foodTrip.riding &&
                g.s.foodTrip.contents.Count == 4 && g.money == 0, "order, position or payment changed on reload");
            t = g.s.foodTrip;
            MoveTo(g, new Pos(25,-22));
            g.TickCourier(CourierRoute.Outbound - t.elapsed - .1f);
            Check(!t.arrived && t.Seconds == 1 && g.FoodLeft == 0, "early delivery");
            g.TickCourier(.2f);
            Check(t.arrived && t.riding && !g.CanOrder && t.contents.Count == 0 && g.FoodLeft == 4 &&
                Pos.Dist(g.p, t.bike) < 2.6f, "courier did not deliver to moving hero on a heap");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            g.TickCourier(CourierRoute.End);
            Check(g.CanOrder && g.FoodLeft == 4 && g.money == 0, "return or duplicate automatic handoff");
        }

        static void ExtendedRoute(Func<State, State> roundTrip)
        {
            var g=Yard(48);
            g.s.found=true;
            MoveTo(g,new Pos(30,Game.OriginalNorth+1));
            Check(g.BuyFood(Mixed,true),"northern order");
            g.TickCourier(1);
            Check(g.s.foodTrip.bike.z>=Game.OriginalNorth,"used an unopened shortcut");
            for(int id=Game.FirstExpansion;id<Game.Plots;id++)
            {
                g.s.income+=g.PlotPrice(id);
                Check(g.BuyPlot(id),"extend yard during delivery");
            }
            MoveTo(g,new Pos(30,Game.NorthLimit+1));
            g.TickCourier(CourierRoute.Outbound-1);
            var t=g.s.foodTrip;
            Check(t.arrived && t.bike.z>=g.North && Pos.Dist(t.bike,g.p)<2.6f &&
                g.FoodLeft==4 && g.money==0,"courier missed the moving northern boundary");
            g=new Game(73,roundTrip(g.s),g.ground.Save());
            g.TickCourier(CourierRoute.End);
            Check(g.CanOrder && Pos.Dist(g.s.foodTrip.bike,Game.Counter)<.05f && g.FoodLeft==4,
                "courier stranded or order repeated after northern reload");
        }

        static void LegacyOrder(Func<State, State> roundTrip)
        {
            var paid = new State { seed=73, needsReady=true, income=100, cost=48,
                foodTrip=new FoodTrip { number=1, riding=true, elapsed=5, contents=Mixed } };
            var resumed = new Game(73, roundTrip(paid));
            resumed.TickCourier(CourierRoute.Outbound-5);
            Check(resumed.s.foodTrip.arrived && resumed.FoodLeft==4 && resumed.money==52 &&
                Pos.Dist(resumed.p,resumed.s.foodTrip.bike)<2.6f, "old paid delivery did not resume");

            var old = new State { seed=73, needsReady=true, income=100, cost=48, hasWaypoint=true,
                waypoint=new Pos(-1, -3), foodTrip=new FoodTrip { number=1, arrived=true,
                parcel=new Pos(-1,-3), contents=Mixed } };
            var g = new Game(73, roundTrip(old));
            Check(g.CanOrder && g.FoodLeft==4 && !g.s.hasWaypoint && g.money==52,
                "unclaimed roadside parcel lost or charged twice");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(g.FoodLeft==4 && g.BuyFood(Mixed,true) && g.money==4, "legacy order duplicated or blocked new order");
            g.TickCourier(CourierRoute.End+1);
            Check(g.CanOrder && g.Stock(0)==4 && g.Stock(1)==2 && g.Stock(2)==2 && g.s.foodTrip.number==2,
                "missed handoff after a long frame");
        }
    }
}
