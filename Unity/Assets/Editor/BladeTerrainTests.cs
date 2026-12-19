using System;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public static class BladeTerrainTests
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Blade terrain: " + message);
        }

        static Game Yard(float height = 0, int rank = 0)
        {
            const int columns = (int)(Ground.Width / Ground.Cell) + 1;
            const int rows = (int)(Ground.Depth / Ground.Cell) + 1;
            var field = new float[columns * rows];
            if (height > 0)
                for (int i = 0; i < field.Length; i++) field[i] = height;
            var g = new Game(73, new State { seed = 73, random = 73, deliveryPaused = true }, field);
            g.s.upgrades.Add("loader");
            if (rank > 0) g.s.improvements.Add(new Improvement { id = "loader", rank = rank });
            return g;
        }

        static double Volume(Game g)
        {
            double sum = 0;
            foreach (float h in g.ground.Save())
            {
                Check(h >= 0 && !float.IsInfinity(h), "invalid terrain height");
                sum += h;
            }
            return sum * Ground.Cell * Ground.Cell;
        }

        // Place the actual blade edge, independently of steering and acceleration.
        static float Pass(Game g, float x, float z, float yaw, float length, int steps, bool settle = false)
        {
            float distance = length / steps, moved = 0;
            g.p.yaw = yaw;
            for (int i = 1; i <= steps; i++)
            {
                g.p.x = x + (distance * i - Game.BladeFront) * Sin(yaw);
                g.p.z = z + (distance * i - Game.BladeFront) * Cos(yaw);
                moved += g.ground.PushBlade(g, distance);
                if (settle) g.ground.Step(.05f, g);
            }
            return moved;
        }

        public static void Run()
        {
            var empty = Yard();
            Check(Pass(empty, 20, -25, 0, 2, 10) == 0 && empty.ground.revision == 0,
                "moved or invalidated empty ground");
            empty.s.tool = "loader";
            empty.Step(1, new Pos(0, 1));
            Check(empty.LoaderDistance > 0 && empty.s.awards.pushed == 0 && empty.BladeLoad == 0,
                "credited a drive over empty ground");
            Check(Pass(Yard(10), 20, -25, 0, 1, 5) == 0, "unbounded pile growth");
            for (int rank = 0; rank <= 3; rank++) Straight(rank);
            Diagonal();
            Heap();
            ShallowStrip();
            DriveAndDig();
            Obstructions();
        }

        static void Straight(int rank)
        {
            var g = Yard(2, rank);
            double before = Volume(g);
            Check(g.ground.PushBlade(g, 0) == 0 && g.ground.PushBlade(g, -.1f) == 0, "stationary cut");
            float moved = Pass(g, 20, -26.5f, 0, 1, 10);
            float width = 2 * (1.1f + .15f * rank), depth = .9f + .15f * rank;
            Check(Abs(moved - width * depth) < .001f, "wrong cut volume at rank " + rank);
            Check(Abs(g.ground.Get(20, -26) - (2 - depth)) < .001f &&
                g.ground.Get(20, -24.5f) > 2.3f, "missing cut or forward wave");
            Check(Math.Abs(Volume(g) - before) < .001 && g.ground.revision > 0 &&
                g.s.volume == 0 && g.money == 0 && g.weight == 0, "lost, created or sold material");
        }

        static void Diagonal()
        {
            var slow = Yard(2);
            var fast = Yard(2);
            float a = Pass(slow, 20, -26.5f, .67f, 4, 20);
            float b = Pass(fast, 20, -26.5f, .67f, 4, 120);
            Check(Abs(a - 7.92f) < .1f && Abs(a - b) < .001f, "angle or tick rate changed swept volume");
            var low = slow.ground.Save();
            var high = fast.ground.Save();
            for (int i = 0; i < low.Length; i++)
                Check(Abs(low[i] - high[i]) < .001f, "frame rate changed trench or wave");
        }

        static void Heap()
        {
            var g = new Game(73, new State { seed = 73, random = 73 });
            double before = Volume(g);
            float crest = g.ground.Get(11.5f, -3);
            float moved = Pass(g, 11, -3, PI / 2, 3, 30, true);
            Check(moved > 2 && g.ground.Get(11.5f, -3) < crest - .1f, "could not clear a real heap");
            Check(Math.Abs(Volume(g) - before) < .001, "material lost after settling");
        }

        static void ShallowStrip()
        {
            var g = Yard();
            // Seven metres of loose scrap followed by clear soil. A peak here
            // must come from material pushed forward, not an existing hill.
            for (float z = -26; z < -19; z += Ground.Cell)
                for (float x = 19; x <= 21; x += Ground.Cell)
                    g.ground.Dump(x, z, .1f, .25f);
            double before = Volume(g);
            float moved = Pass(g, 20, -26.5f, 0, 8, 80, true);
            float front = g.p.z + Game.BladeFront;
            float Peak()
            {
                float peak = 0;
                for (float z = front + Ground.Cell; z <= front + 2.5f; z += Ground.Cell)
                    for (float x = 19; x <= 21; x += Ground.Cell)
                        peak = Max(peak, g.ground.Get(x, z));
                return peak;
            }
            Check(Math.Abs(moved - before) < .001 && g.ground.Get(20, -23) < .1f && Peak() > 1,
                "shallow layer was spread out instead of forming a pile ahead of the blade");
            Check(Math.Abs(Volume(g) - before) < .001, "material missing while pushing the pile");
            g.ground.ReleaseBlade();
            for (int i = 0; i < 60; i++) g.ground.Step(.05f, g);
            Check(Peak() > 1, "pile flattened after the loader stopped");
            Check(Math.Abs(Volume(g) - before) < .001, "material lost after releasing the pile");

            float[] saved = g.ground.Save();
            var restored = new Game(g.s.seed, g.s, saved).ground.Save();
            for (int i = 0; i < saved.Length; i++)
                Check(saved[i] == restored[i], "pile changed on reload");
        }

        static void DriveAndDig()
        {
            var g = Yard();
            g.p.x = 20;
            g.p.z = -30;
            g.p.yaw = 0;
            g.Equip("loader");
            for (float z = -27; z < -22; z += Ground.Cell)
                for (float x = 19; x <= 21; x += Ground.Cell)
                    g.ground.Dump(x, z, .1f, .25f);
            double before = Volume(g);
            var forward = new Pos(0, 1);
            g.Step(2.3f, forward);
            Check(g.ground.BladeVolume > 2 && Math.Abs(g.s.awards.pushed - before) < .001,
                "dropped the load on bare soil or counted the same load twice");
            g.Step(2, null);
            Check(g.ground.BladeVolume == 0 && Math.Abs(Volume(g) - before) < .001,
                "stopping did not release the pile intact");
            g.Step(1.3f, forward);
            Check(g.ground.BladeVolume > 1, "could not push a settled mound again");
            float dug = g.ground.Dig(g.p.x, g.p.z + Game.BladeFront + 1, .8f, .4f);
            g.Step(.5f, forward);
            Check(dug > 0 && Math.Abs(Volume(g) + dug - before) < .001,
                "digging from the moving mound duplicated or lost material");
            g.Equip("shovel");
            g.Step(.1f, null);
            Check(g.ground.BladeVolume == 0, "kept a mound after changing tools");
        }

        static void Obstructions()
        {
            // One loaded sample at the blade, with the entire landing area blocked.
            void Blocked(float x, float z, float yaw, bool conveyor)
            {
                var g = Yard();
                if (conveyor) g.s.upgrades.Add("conveyor");
                g.ground.Dump(x, z, .1f, 1);
                int revision = g.ground.revision;
                Check(!YardObstacles.Blocked(g, x, z, .25f), "source already inside obstacle");
                Check(Pass(g, x, z, yaw, .2f, 1) == 0 && g.ground.Get(x, z) == 1 &&
                    g.ground.revision == revision, "cut into a blocked destination");
            }
            Blocked(Round(Catalog.trailer.x*2)/2, Round((Catalog.trailer.z-2.5f)*2)/2, 0, false); // Trailer
            Blocked(-.5f, -1, -PI / 2, true);
            Blocked(20, 24, 0, false); // Yard boundary
            var edge = Yard();
            edge.ground.Dump(20, 23, .1f, 1);
            float moved = Pass(edge, 20, 23, 0, .2f, 1);
            Check(moved > 0 && moved < .09f && edge.ground.Get(20, 24.5f) == 0 &&
                Math.Abs(Volume(edge) - .25) < .0001, "partial deposit spilled outside the yard");

            // The free side must settle, but the belt must stay clear even after release.
            var belt = Yard();
            belt.s.upgrades.Add("conveyor");
            belt.s.hasConveyorPosition = true;
            belt.s.conveyor = new Pos(20, -20);
            belt.ground.Dump(19, -20, .1f, 3);
            for (int i = 0; i < 40; i++) belt.ground.Step(.05f, belt);
            Check(belt.ground.Get(18.5f, -20) > 0 && belt.ground.Get(19.5f, -20) == 0 &&
                Math.Abs(Volume(belt) - .75) < .001, "settling pile spilled under a conveyor or lost volume");
        }
    }
}
