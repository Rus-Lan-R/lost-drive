using System;
using UnityEngine;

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
            Route();
            MeetCourier(roundTrip);
            LeaveParcel(roundTrip);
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

        static void Route()
        {
            var g = Yard();
            float length = CourierRoute.Length;
            Check(length > 20 && CourierRoute.StopAt(g) == length, "normal route cut short");
            for (int i = 0; i <= 200; i++)
            {
                var q = CourierRoute.At(length * i / 200);
                Check(!YardObstacles.Blocked(g, q.x, q.y, .6f) && g.ground.Get(q.x, q.y) <= .52f,
                    "courier route intersects terrain or an obstacle at " + q);
            }
            var middle = CourierRoute.At(length * .5f);
            g.s.upgrades.Add("conveyor");
            g.s.hasConveyorPosition = true;
            g.s.conveyor = new Pos(middle.x, middle.y);
            Check(g.BuyFood(Mixed, true) && g.s.foodTrip.stop < length * .5f, "rode through conveyor");
            var drop = g.s.foodTrip.parcel;
            Check(!YardObstacles.Blocked(g, drop.x, drop.z, .47f), "parcel inside obstacle");
            var start = CourierRoute.At(0);
            g.s.conveyor = new Pos(start.x, start.y);
            Check(CourierRoute.StopAt(g) == 0, "blocked exit ignored");
        }

        static void MeetCourier(Func<State, State> roundTrip)
        {
            var g = Yard(48);
            Check(g.BuyFood(Mixed, true) && !g.BuyFood(Mixed, true) && g.money == 0 &&
                g.FoodLeft == 0 && !g.TakeParcel(), "order charged or handed over incorrectly");
            g.Step(3, null);
            var t = g.s.foodTrip;
            var q = CourierRoute.Pose(t, out _, out float metres, out float speed, out _);
            Check(t.riding && metres > 0 && speed > 0 && !t.arrived, "bike did not depart");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            t = g.s.foodTrip;
            var resumed = CourierRoute.Pose(t, out _, out _, out _, out _);
            Check(Vector2.Distance(q, resumed) < .001f && t.riding && t.contents.Count == 4 && g.money == 0,
                "order, position or payment changed on reload");
            MoveTo(g, t.parcel);
            g.TickCourier(CourierRoute.Outbound - t.elapsed - .1f);
            Check(!t.arrived && t.Seconds == 1 && g.FoodLeft == 0, "early delivery");
            g.TickCourier(.2f);
            Check(t.arrived && t.riding && !t.Waiting && !g.CanOrder && !g.TakeParcel() && g.FoodLeft == 4,
                "handoff or duplicate pickup");
            g.TickCourier(CourierRoute.End);
            Check(g.CanOrder && !t.riding && g.FoodLeft == 4, "return or duplicate automatic handoff");
        }

        static void LeaveParcel(Func<State, State> roundTrip)
        {
            var g = Yard();
            MoveTo(g, Game.Counter);
            Check(g.BuyFood(Mixed, true), "delivery setup");
            g.TickCourier(CourierRoute.End + 1);
            Check(!g.s.foodTrip.riding && g.s.foodTrip.Waiting && g.FoodLeft == 0 && !g.TakeParcel(),
                "missed drop after a long frame or remote pickup");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(!g.BuyFood(Mixed, true) && g.money == 52, "overwrote unclaimed order");
            MoveTo(g, g.s.foodTrip.parcel);
            Check(g.TakeParcel() && !g.TakeParcel() && g.CanOrder && g.FoodLeft == 4, "manual pickup count");
            g = new Game(73, roundTrip(g.s), g.ground.Save());
            Check(!g.TakeParcel() && g.Stock(0) == 2 && g.Stock(1) == 1 && g.Stock(2) == 1 &&
                g.BuyFood(Mixed, true) && g.money == 4 && g.s.foodTrip.number == 2 && !g.s.foodTrip.arrived,
                "claimed twice or could not order again after reload");
        }
    }
}
