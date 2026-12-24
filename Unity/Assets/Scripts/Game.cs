using System;
using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    // World coordinates use the same x,z axes as the save file. Conversion to
    // Unity's camera space happens at the rendering boundary (Pos.At).
    public sealed partial class Game
    {
        public readonly State s;
        public readonly Ground ground;
        public Action<string, string, Pos> notify;
        public Action<Pos, float> dust;
        public Action<float, float, float, float, float> slide;
        int lastPhysicsRevision;
        public float swing, cooldown;
        public readonly Locomotion motion = new Locomotion();
        public float robotClock, alertClock, detectorClock;

        private static readonly string[] salvage = {
            "tire", "tv", "box", "bag", "barrel", "washer", "fridge", "sofa", "car", "can", "wire", "bottle"
        };
        private static readonly string[] scraps = { "can", "wire", "bottle" };
        private readonly List<(Piece item, float radius, int weight)> nearby =
            new List<(Piece, float, int)>(60);
        private readonly Pos digPoint = new Pos();
        private readonly Pos hintCenter = new Pos();

        public Game(int seed, State saved = null, float[] heights = null)
        {
            s = saved ?? new State { seed = seed, random = seed };
            s.improvements ??= new List<Improvement>();
            InitNeeds();
            s.lamp ??= new Pos();
            // Saves made before the conveyor line only contain the first section.
            s.extensions ??= new List<BeltSection>();
            s.loads ??= new List<BeltLoad>();
            ground = new Ground(s.seed, heights);
            PrepareLand(saved == null);
            if (saved == null) PlaceAll();
            PrepareGrocer();
            PrepareYard();
            PrepareSaucer();
            if (heights != null) ground.WakePlotEdges();
            PrepareCoins();
            PrepareArms();
            PreparePower();
            PrepareFleet();
            YardObstacles.Resolve(this,p);
            p.y=ground.Get(p.x,p.z);
            motion.FollowCart(this,Vector2.zero);
            // JsonUtility may materialize a default instance for an empty inline class.
            if (!s.hasTrip) s.trip = null;
            else if (s.trip.routeVersion == 0)
            {
                // The original route tipped at 4 seconds and finished at 8.5.
                // Remap each half separately so a paid trip never dumps twice.
                Trip trip = s.trip;
                float drop = TruckRoute.DropTime(trip.pad);
                trip.elapsed = trip.elapsed < 4 ? trip.elapsed * drop / 4 :
                    drop + (trip.elapsed - 4) * (TruckRoute.EndTime(trip.pad) - drop) / 4.5f;
                trip.routeVersion = 1;
            }
            if (!CargoAvailable(s.contract)) s.contract = -1;
            if (!s.hasTrip && !CargoAvailable(s.offer)) s.offer = 0;
            PreferPad(s.autoPad);
            InitAchievements();
            PrepareProgress();
        }

        public Player p => s.player;
        public int money => s.income - s.cost;
        public bool Has(string id) => s.upgrades.Contains(id);
        public int capacity => (Has("bag") ? 36 + 12 * Bonus("bag") : 16) + (Has("cart") ? 70 : 0);
        public int weight
        {
            get
            {
                int n = 0;
                foreach (int count in s.inventory) n += count;
                return n;
            }
        }
        // The backpack and the towed cart share a single inventory. Don't
        // round the last free slot up to 100% or a first pickup down to 0%.
        public float LoadFraction => Mathf.Clamp01((float)weight / capacity);
        public int LoadPercent
        {
            get
            {
                int used = weight, slots = capacity;
                return used <= 0 ? 0 : used >= slots ? 100 :
                    Mathf.Clamp((used * 100 + slots / 2) / slots, 1, 99);
            }
        }
        public int CartLayers
        {
            get
            {
                if (!Has("cart")) return 0;
                int n = LoadPercent;
                return n == 0 ? 0 : n == 100 ? 8 : 1 + n / 15;
            }
        }
        public int value
        {
            get
            {
                int raw = 0;
                for (int i = 0; i < goods.Length; ++i)
                    raw += goods[i].price * s.inventory[i];
                return Economy.Sorted(s, raw);
            }
        }
        public Piece held => s.held == 0 ? null : ById(s.held);
        public float seconds => s.time;
        public int day => 1 + Mathf.FloorToInt((seconds + s.restTime + 165f) / 480f);
        public float hour => ((seconds + s.restTime) / 20f + 8.25f) % 24f;
        public int price => Mathf.RoundToInt(66170 + 4200 * Mathf.Sin(seconds * .032f) + 1400 * Mathf.Cos(seconds * .18f));
        public Piece target => s.heroDisk == 0 ? null : ById(s.heroDisk);
        public bool pending => s.drives.Count > 0;
        public float reach => s.tool == "crane" ? 3.3f + Bonus("crane") : Vehicle(s.tool) ? 3.3f : 1.8f;
        public float SwingTime => Has("gloves") ? .28f / (1 + .15f * Bonus("gloves")) : .46f;
        public float DigRadius => s.tool switch {
            "excavator" => 2.25f + .25f * Bonus("excavator"),
            "loader" when s.bucket > 0 => 1.8f + .20f * Bonus("loader"),
            "magnet" => 1.48f,
            "shovel" => 1.12f + .12f * Bonus("shovel"),
            _ => .72f
        };
        public float RobotSpeed => 1 + .2f * Bonus("robot");
        public string zone => (s.origin.z < -15 ? "северо-" : "юго-") + (s.origin.x > 0 ? "восток" : "запад");

        public Piece detector
        {
            get
            {
                if (Has("scanner") && !s.found && s.heroDisk != 0) return target;
                Piece best = null;
                float range = 18 + 6 * Bonus("detector");
                foreach (Piece b in s.items)
                {
                    if (b.kind != "disk" || !OwnsLand(b)) continue;
                    float d = Pos.Dist(p, b);
                    if (d < range) { range = d; best = b; }
                }
                return best;
            }
        }

        public float radius
        {
            get
            {
                if (s.heroDisk == 0 || s.found || s.drives.Contains(s.heroDisk)) return 0;
                int baseRange = Has("witness") ? 7 : Has("photo") ? 12 : Has("log") ? 19 : 24;
                if (baseRange == 24 && s.clues == 0) return 0;
                float area = Mathf.Max(2, baseRange - Mathf.Min(3, s.clues) * 2);
                int leads = Bonus("log") + Bonus("photo") + Bonus("witness");
                return area * (1 - .06f * leads);
            }
        }

        public Pos circle
        {
            get
            {
                float r = radius;
                if (r <= 0) return null;
                float phase = s.seed % 361;
                hintCenter.x = s.origin.x + Mathf.Cos(phase) * r * .52f;
                hintCenter.z = s.origin.z + Mathf.Sin(phase) * r * .52f;
                return hintCenter;
            }
        }

        private Piece ById(int id)
        {
            foreach (Piece b in s.items)
                if (b.id == id) return b;
            return null;
        }

        // Save the generator with the landfill, independent of Unity's visual randomness.
        private float Next()
        {
            s.random = unchecked(s.random * 1664525 + 1013904223);
            return (unchecked((uint)s.random) >> 8) / 16777216f;
        }

        public Piece Add(string kind, float x, float z, float cover = 0, float? yaw = null)
        {
            float surface = ground.Get(x, z);
            // A buried object must be recoverable even on a nearly empty patch.
            cover = Mathf.Clamp(cover, 0, Mathf.Max(0, surface - .01f));
            var b = new Piece {
                id = ++s.serial, kind = kind, x = x, z = z, y = surface - cover,
                yaw = yaw ?? Next() * 6.28f, buried = cover > .01f, depth = cover
            };
            s.items.Add(b);
            if (kind == "disk" && b.id % 4 == 0) s.broken.Add(b.id);
            return b;
        }

        private void PlaceAll()
        {
            // Keep the tutorial wallet at its original ID. The wallet.dat disk
            // is created only on the fourth purchase, in the plot picked then.
            Add("wire", 12, 7, .35f);
            Add("car", 8.0f, -2.05f, .72f, -.78f);
            Add("fridge", 10.8f, -.8f, .4f, -.55f);
            Add("washer", 7.1f, 2, .23f, -.42f);
            Add("barrel", 6.2f, 2.8f, .22f);
            Add("tire", 6.1f, -1, .12f);
            Add("tire", 5.2f, .1f, .13f);
            Add("tv", 5.9f, -2.2f, .24f, -.61f);
            Add("box", 3.4f, 1.3f, 0, .24f);
            Add("bag", 4.1f, 2.3f);
            Add("bag", 3.85f, 3.1f);
            Add("wire", 2, 2.7f);
            Add("can", 1.43f, 2.45f);
            Add("bottle", 1.88f, 1.92f);
            s.coins.starter = Add("disk", 4.4f, -1, .47f).id;
            Add("clue", 6.8f, 1.18f, .95f);
            Add("clue", -9, -14, 1.2f);
            Add("clue", 24, 17, 1.5f);

            for (int i = 0; i < 520; i++)
            {
                float px = Next() * 88 - 44, pz = Next() * 71 - 49;
                float h = ground.Get(px, pz);
                if (h < .5f || px * px + pz * pz < 100) continue;
                string k = i % 9 == 0 ? "disk" : salvage[(int)(Next() * salvage.Length)];
                if (Occupied(px,pz,sizes[k].radius)) continue;
                float cover = k == "disk" ? Next() * h * .85f :
                    Heavy(k) ? .32f + Next() * .8f : Next() > .55f ? Next() * h * .7f : .14f;
                Add(k, px, pz, Mathf.Min(h - .05f, cover));
            }
            for (int i = 0; i < 85; i++)
            {
                float px = Next() * 80 - 40, pz = Next() * 65 - 44;
                if (px * px + pz * pz > 100) Add(scraps[i % 3], px, pz);
            }
        }

        bool Occupied(float x,float z,float radius)
        {
            foreach (Piece other in s.items)
            {
                float dx=other.x-x, dz=other.z-z, gap=sizes[other.kind].radius+radius;
                if (dx*dx+dz*dz < gap*gap) return true;
            }
            return false;
        }

        public bool Buy(string id)
        {
            if (id == "arm") return BuyArm();
            if (!gear.TryGetValue(id, out var g) || Has(id) || LevelLocked(id) || g.price > money) return false;
            if (!string.IsNullOrEmpty(g.req) && !Has(g.req)) return false;
            if (Conveyor.BlockingSection(this,id) >= 0) return false;
            s.cost += g.price;
            s.upgrades.Add(id);
            if (id == "charger") s.power.grid = 180;
            if (id == "fuelStation") s.power.fuel = 300;
            if (id == "dispatcher" || id == "fleet") ShortenDeliveryWait();
            if (g.tab == gear["spider"].tab) Deploy(id);
            if (id == "torch" || id == "beam") s.torchOff = false;
            if (id == "portable") PlaceLamp();
            notify?.Invoke(g.name + " · куплено", "buy", null);
            return true;
        }

        public void Equip(string id)
        {
            if (id != "shovel" && !Has(id)) return;
            if (Vehicle(id) && !FuelAvailable(id)) return;
            if (s.held != 0) Drop(false);
            if (s.held != 0) return;
            s.tool = id;
            if (id == "loader") notify?.Invoke(s.bucket > 0 ? "Сначала выгрузи старый ковш" :
                "Собирай кучу на ходу. Остановись, чтобы оставить её", "click", null);
            else notify?.Invoke(ToolName(id), "click", null);
        }

        private void Remove(Piece b)
        {
            s.items.Remove(b);
            if (s.held == b.id) s.held = 0;
        }

        private static int GoodIndex(string id)
        {
            for (int i = 0; i < goods.Length; i++)
                if (goods[i].id == id) return i;
            return -1;
        }

        public int Sell()
        {
            Piece cargoItem = held;
            int amount = value + PiecePrice(cargoItem);
            if (amount == 0) return 0;
            if (cargoItem != null) Remove(cargoItem);
            s.income += amount;
            Recycle(weight + (cargoItem == null ? 0 : 1));
            Array.Clear(s.inventory, 0, s.inventory.Length);
            notify?.Invoke("Продано  +" + Cash(amount), "cash", p);
            return amount;
        }

        private void Collect(Piece b)
        {
            if (b.kind == "disk")
            {
                s.drives.Add(b.id);
                notify?.Invoke("Найден диск! Проверь у компьютера.", "find", b);
            }
            else if (b.kind == "clue")
            {
                s.clues++;
                notify?.Invoke(s.heroDisk == 0 ? PendingLead :
                    "Вещь из дома! Область поиска отмечена на карте.", "find", b);
            }
            else
            {
                int i = GoodIndex(b.kind);
                if (i < 0 || weight >= capacity) return;
                s.inventory[i]++;
                if(Night)s.awards.nightScrap++;
                notify?.Invoke("+1 " + goods[i].name.ToLowerInvariant(), "pick", b);
            }
            Remove(b);
        }

        public int FileIndex(int id) => (int)(unchecked((uint)(id + s.seed)) % (uint)files.Length);

        public int RepairFee(int id) => s.broken.Contains(id) && !Has("workshop") ? 38 : 0;

        public (string title, string text, int gain)? ReadDisk(int id)
        {
            if (!s.drives.Contains(id)) return null;
            bool damaged = s.broken.Contains(id);
            if (damaged)
            {
                int fee = RepairFee(id);
                if (fee > money) return null;
                s.cost += fee;
                s.broken.Remove(id);
            }
            CoinReceipt = null;
            s.drives.Remove(id);
            s.checkedIds.Add(id);
            if (s.heroDisk != 0 && s.heroDisk == id)
            {
                s.found = true;
                notify?.Invoke("Диск найден!", "win", null);
                return ("wallet.dat", "Серийный номер совпал. Все 8 000 BTC на месте.", 0);
            }
            // Paid repairs still recover regular files with their workshop bonuses.
            int coin = damaged ? -1 : CoinIndex(id, DiskRoll(id));
            if (coin >= 0) return CashWallet(id, coin);
            var file = files[FileIndex(id)];
            int gain = Economy.FileValue(s, file.gain);
            s.income += gain;
            notify?.Invoke("Найдено " + Cash(gain), "cash", null);
            return (file.title, file.text, gain);
        }

        public Piece focus;
        static readonly float largestRadius = LargestRadius();
        static float LargestRadius()
        {
            float radius = 0;
            foreach (var size in sizes.Values) radius = Mathf.Max(radius, size.radius);
            return radius;
        }
        public bool InReach(Piece b)
        {
            float limit = reach + .55f;
            return b != null && PickupDistance(b, limit + largestRadius) < limit;
        }
        float PickupDistance(Piece b, float extent)
        {
            // Reject distant props before looking up their dimensions. The
            // final check still uses distance to the item's edge.
            if (b.buried || b.id == s.held || Mathf.Abs(b.x-p.x) > extent || Mathf.Abs(b.z-p.z) > extent || !OwnsLand(b))
                return float.PositiveInfinity;
            var info = sizes[b.kind];
            return info.weight > 0 ? Pos.Dist(b,p) - info.radius : float.PositiveInfinity;
        }
        public Piece NearPiece()
        {
            if (s.tool == "loader") return null;
            Piece best = null;
            float limit = reach + .55f, extent = limit + largestRadius, range = limit;
            foreach (Piece b in s.items)
            {
                float d = PickupDistance(b, extent);
                if (d >= limit || !Lit(b)) continue;
                if (b == focus) return b;
                if (d < range) { range = d; best = b; }
            }
            return best;
        }

        public bool CanCarry(Piece b)
        {
            if (!OwnsLand(b)) return false;
            int mass = sizes[b.kind].weight;
            return mass > 0 && mass <= (s.tool == "crane" ? 4 : Has("gloves") ? 2 : 1);
        }

        public void Hold(Piece b)
        {
            if (!CanCarry(b) || s.held != 0 || b.buried || !s.items.Contains(b)) return;
            b.pile = 0;
            s.held = b.id;
            b.vx = b.vz = b.vy = 0;
        }

        public void Drop(bool ontoBelt = true)
        {
            Piece b = held;
            if (b == null) return;
            if (ontoBelt && LoadingSection >= 0)
            {
                LoadBelt(false);
                return;
            }
            if (!OwnsLand(b))
            {
                if (!OwnsLand(p)) { Tip("Сначала купи участок на карте"); return; }
                b.x=p.x;
                b.z=p.z;
            }
            s.held = 0;
            b.vx = Mathf.Sin(p.yaw) * 4;
            b.vz = Mathf.Cos(p.yaw) * 4;
            b.vy = 3.2f;
            notify?.Invoke("Бросок", "swish", null);
        }

        public void OpenPiece(Piece b)
        {
            if (!OwnsLand(b) || b.buried || (b.kind != "box" && b.kind != "bag") || !s.items.Contains(b)) return;
            Remove(b);
            for (int i = 0; i < 4; i++)
            {
                var small = Add(Economy.Unpack(b.kind, i, Next()), b.x, b.z);
                small.vx = Next() * 3 - 1.5f;
                small.vz = Next() * 3 - 1.5f;
                small.vy = 3 + Next() * 1.5f;
            }
            notify?.Invoke("Находка!", "find", b);
        }

        public void BreakPiece(Piece b)
        {
            if (!OwnsLand(b) || b.buried || sizes[b.kind].weight == 0 || !s.items.Contains(b)) return;
            if (!Has("cutter") && b.kind != "tv") return;
            int amount = Economy.Sale(s, b.kind, true);
            Remove(b);
            s.dismantled++;
            s.income += amount;
            if (Next() < Economy.DiskChance(b.kind)) Add("disk", b.x, b.z);
            dust?.Invoke(b, 2);
            notify?.Invoke("Разбор  +" + Cash(amount), "metal", b);
        }

        public void Tip(string text)
        {
            if (alertClock > 0) return;
            alertClock = 2;
            notify?.Invoke(text, null, null);
        }

        public void Dig(Pos aim)
        {
            if (cooldown > 0 || aim == null) return;
            string tool = s.tool;
            // Only a bucket still full in a pre-blade save needs the old dump action.
            if (tool == "loader" && s.bucket <= 0) return;
            if (tool == "loader" ? !OwnsLand(aim.x, aim.z, DigRadius) :
                tool != "detector" && tool != "cutter" && tool != "crane" && !OwnsLand(aim))
            {
                Tip("Сначала купи участок на карте");
                return;
            }
            if (Vehicle(tool))
            {
                if (!FuelAvailable(tool)) { LeaveVehicle(); return; }
                BurnFuel(tool, .24f);
            }
            swing = SwingTime;
            cooldown = Vehicle(tool) ? swing : swing / Vigor;
            if (tool == "detector")
            {
                cooldown = .55f / ((1 + .15f * Bonus("detector")) * Vigor);
                Piece signal = detector;
                if (signal == null) Tip("Тихо. Осмотри соседний холм.");
                else notify?.Invoke("Сигнал · " + Mathf.CeilToInt(Pos.Dist(signal, p)) + " м", "ping", null);
                return;
            }
            if (tool == "cutter" || tool == "crane")
            {
                Piece obj = NearPiece();
                if (tool == "cutter")
                {
                    cooldown = .6f / Vigor;
                    if (obj != null) BreakPiece(obj);
                    else Tip("Подойди к технике или машине");
                }
                else
                {
                    cooldown = .8f;
                    if (s.held != 0) { if (LoadingSection >= 0) LoadBelt(); else Sell(); }
                    else if (obj != null)
                    {
                        Hold(obj);
                        notify?.Invoke("Груз поднят. Нажми ещё раз для продажи.", "metal", obj);
                    }
                    else Tip("Подведи кран к крупному предмету");
                }
                return;
            }
            if (s.held != 0)
            {
                Tip("Отнеси груз на ленту или на приёмку");
                return;
            }
            if (tool == "loader" && s.bucket > 0)
            {
                float bucketRadius = DigRadius;
                if (Pos.Dist(aim, pc) < 3 || Pos.Dist(aim, bin) < 3 || Pos.Dist(aim, gate) < 3 ||
                    Pos.Dist(aim, Bed) < 3 || Conveyor.OverlapsAny(this, aim, bucketRadius))
                {
                    Tip("Выбери место подальше от построек");
                    return;
                }
                ground.Dump(aim.x, aim.z, bucketRadius, s.bucket * 2 / (Mathf.PI * bucketRadius * bucketRadius));
                s.bucket = 0;
                dust?.Invoke(aim, 2);
                notify?.Invoke("Ковш разгружен", "dig", aim);
                cooldown = .85f;
                return;
            }
            int free = capacity - weight;
            if (free <= 0)
            {
                string full = Has("cart") ? "Тележка полна. " : "Рюкзак полон. ";
                Tip(full + (Conveyor.Count(this)>0 ? "Выгрузи лом на ленту." : "Отнеси лом на приёмку."));
                return;
            }
            float r = DigRadius;
            float power = tool switch {
                "excavator" => 1.25f + .20f * Bonus("excavator"),
                "magnet" => .25f,
                _ => .46f + .09f * Bonus("shovel")
            };
            float v = ground.Dig(aim.x, aim.z, r, power);
            if (v < .005f)
            {
                Piece obj = NearPiece();
                if (obj != null && Pos.Dist(obj, aim) < 1.6f && (obj.kind == "bag" || obj.kind == "box"))
                    OpenPiece(obj);
                else if (tool != "magnet") Tip("Здесь уже земля. Копай у подножия кучи.");
                return;
            }
            dust?.Invoke(aim, r);
            s.volume += v;
            var (kind, count) = Economy.DigLoot(v, tool, free, Next(), Next());
            if (count == 0) { notify?.Invoke("", "dig", aim); return; }
            int i = GoodIndex(kind);
            s.inventory[i] += count;
            if(Night)s.awards.nightScrap+=count;
            notify?.Invoke("+" + count + " " + goods[i].name.ToLowerInvariant(),
                kind == "rare" ? "find" : kind == "iron" ? "metal" : "dig", aim);
        }

        readonly List<ArmJob> scoops = new List<ArmJob>();

        bool NearScoop(Piece b)
        {
            foreach (var scoop in scoops)
                if (Mathf.Abs(b.x-scoop.x)<=3.2f && Mathf.Abs(b.z-scoop.z)<=3.2f) return true;
            return false;
        }

        // A locked find stays with its parcel as its support rises or falls.
        // Keep buried quest items hidden until the player has permission to dig.
        bool SettleLocked(Piece b)
        {
            if (OwnsLand(b)) return false;
            float surface = ground.Get(b.x,b.z);
            b.y = b.buried ? Mathf.Min(b.y,surface) : surface;
            return true;
        }

        private void PhysicsStep(float dt)
        {
            nearby.Clear();
            scoops.Clear();
            for (int i=0,n=ArmCount;i<n;i++)
                if (ArmJobAt(i) is ArmJob job && job.target==0 && ArmSectionAt(i)>=0) scoops.Add(job);
            bool loader = s.tool == "loader";
            float magnetRange = s.tool == "magnet" ? 4.5f + Bonus("magnet") : 1.35f;
            for (int i = s.items.Count - 1; i >= 0; i--)
            {
                Piece b = s.items[i];
                if (b.id == s.held)
                {
                    float gap = s.tool == "crane" ? 2 : 1.05f;
                    b.x = Mathf.Clamp(p.x + Mathf.Sin(p.yaw) * gap, -46, 46);
                    b.z = Mathf.Clamp(p.z + Mathf.Cos(p.yaw) * gap, North, 24);
                    b.y = p.y - motion.sink + (s.tool == "crane" ? 2.9f : .79f);
                    continue;
                }

                float dx = p.x - b.x, dz = p.z - b.z;
                float distance2 = dx * dx + dz * dz;
                // Sleep settled props outside the local simulation. Thrown items and
                // deliveries finish moving even if the camera is on the other side.
                if (distance2 > 169 && b.vx == 0 && b.vz == 0 && b.vy == 0)
                {
                    // Distant machines still expose the items in the patch they dig.
                    if (!ground.ChangedSince(b.x,b.z,lastPhysicsRevision) &&
                        (scoops.Count == 0 || !NearScoop(b)) &&
                        (!digbotDigging || Mathf.Abs(b.x-s.digbot.sx)>3.2f || Mathf.Abs(b.z-s.digbot.sz)>3.2f) &&
                        (!stackerDigging || Mathf.Abs(b.x-s.stacker.x)>3.2f || Mathf.Abs(b.z-s.stacker.z)>3.2f) &&
                        (!spiderDigging || Mathf.Abs(b.x-s.spider.x)>3.2f || Mathf.Abs(b.z-s.spider.z)>3.2f)) continue;
                }
                // Unpurchased salvage cannot roll, be pushed, or be pulled by
                // a magnet across the boundary. The player can survey the land.
                if (SettleLocked(b)) continue;
                float y = ground.Get(b.x, b.z);
                var size = sizes[b.kind];
                bool pushable = !loader && size.weight < 3;
                if (distance2 < 6.25f && size.weight >= 3 && (!loader || b.buried))
                    YardObstacles.Scrap(this,b,y);
                if (b.buried)
                {
                    if (y > b.y + .05f) continue;
                    b.buried = false;
                    // Settling the initial terrain can uncover a loose object.
                    // Don't announce it as a discovery over the movement tutorial.
                    if(s.time>.5f || s.volume>0)notify?.Invoke(sizes[b.kind].name + "!", "find", b);
                }
                bool tire = b.kind == "tire";
                bool protectedItem = b.kind == "disk" || b.kind == "clue";
                // Catch a thrown or pushed object before the magnet can pull it back.
                if (!protectedItem && b.vy <= 0 && b.y <= y + 1.15f && CatchOnBelt(b, size.radius)) continue;
                float d = Mathf.Sqrt(distance2);
                if (size.weight == 0 && (!loader || protectedItem) && d < magnetRange && b.y <= p.y + 2.1f && (protectedItem || weight < capacity) && OwnsLand(p))
                {
                    if (d < .52f)
                    {
                        Collect(b);
                        continue;
                    }
                    float attraction = Mathf.Min(1, dt * 8);
                    if (!OwnsLand(b.x+dx*attraction,b.z+dz*attraction)) continue;
                    b.x += dx * attraction;
                    b.z += dz * attraction;
                    b.y += (p.y + .65f - b.y) * Mathf.Min(1, dt * 10.8f);
                    b.vx = b.vz = b.vy = 0;
                    continue;
                }

                if (b.y <= y + .025f && b.vy <= 0)
                {
                    b.y = y;
                    if (b.vy < -3.3f)
                    {
                        b.vy *= -.23f;
                        dust?.Invoke(b, .45f);
                    }
                    else b.vy = 0;
                    if (!protectedItem && !b.fromSpider && b.pile == 0)
                    {
                        float sx = (ground.Get(b.x - .28f, b.z) - ground.Get(b.x + .28f, b.z)) / .56f;
                        float sz = (ground.Get(b.x, b.z - .28f) - ground.Get(b.x, b.z + .28f)) / .56f;
                        float threshold = tire ? .23f : size.weight >= 3 ? .97f : .8f;
                        if (sx * sx + sz * sz > threshold * threshold)
                        {
                            b.vx += sx * dt * 6;
                            b.vz += sz * dt * 6;
                        }
                    }
                    float drag = Mathf.Exp(-(tire ? 1.15f : 3.3f) * dt);
                    b.vx *= drag;
                    b.vz *= drag;
                }
                else b.vy -= dt * 13;

                float oldX = b.x, oldZ = b.z;
                if (pushable && size.weight > 0 && d < size.radius + .4f && Mathf.Abs(b.y - p.y) < 1.9f)
                {
                    if (d < .001f) { dx = 1; dz = 0; d = 1; }
                    float correction = (size.radius + .41f - Mathf.Sqrt(distance2)) / d;
                    dx *= correction;
                    dz *= correction;
                    b.x -= dx * .73f;
                    b.z -= dz * .73f;
                    b.vx -= dx * 6;
                    b.vz -= dz * 6;
                }

                if (Mathf.Abs(b.vx) < .01f) b.vx = 0;
                if (Mathf.Abs(b.vz) < .01f) b.vz = 0;
                b.x = Mathf.Clamp(b.x + b.vx * dt, -45.9f, 45.9f);
                b.z = Mathf.Clamp(b.z + b.vz * dt, North + .1f, 23.9f);
                if (!OwnsLand(b))
                {
                    b.x = oldX; b.z = oldZ;
                    b.vx = b.vz = 0;
                }
                b.y = Mathf.Max(b.y + b.vy * dt, ground.Get(b.x, b.z));
                // A thrown item or a rolling tyre must not disappear inside the hull.
                if (Mathf.Abs(b.x - Saucer.x) < 5 && Mathf.Abs(b.z - Saucer.z) < 5)
                {
                    var xy = new Vector2(b.x,b.z);
                    if (YardObstacles.PushSaucer(this,ref xy,size.radius) && OwnsLand(xy.x,xy.y))
                    {
                        b.x = xy.x; b.z = xy.y;
                        b.y = Mathf.Max(b.y, ground.Get(b.x,b.z));
                    }
                }
                if (tire) b.roll += (b.vz * Mathf.Cos(b.yaw) + b.vx * Mathf.Sin(b.yaw)) * dt / .44f;
                if (size.weight > 0 && d < 10) nearby.Add((b, size.radius, size.weight));
            }
            lastPhysicsRevision = ground.revision;
            // Reuse per-item dimensions across all collision pairs. Positions
            // must stay live because each contact can move both objects.
            for (int i = 0; i < nearby.Count; i++)
            {
                var current = nearby[i];
                for (int j = 0; j < i; j++)
                    Separate(current, nearby[j]);
            }
        }

        private void Separate((Piece item, float radius, int weight) sa,
                                     (Piece item, float radius, int weight) sb)
        {
            Piece a = sa.item, b = sb.item;
            float reach = sa.radius + sb.radius;
            float dx = a.x - b.x, dz = a.z - b.z, d2 = dx * dx + dz * dz;
            if (d2 >= reach * reach || Mathf.Abs(a.y - b.y) > reach) return;
            float d = Mathf.Sqrt(d2);
            if (d < .001f) { dx = 1; dz = 0; }
            float k = (reach - d) / (d < .001f ? 1 : d);
            dx *= k;
            dz *= k;
            float w = (float)sb.weight / (sa.weight + sb.weight);
            if (OwnsLand(a.x+dx*w,a.z+dz*w))
            {
                a.x += dx * w;
                a.z += dz * w;
            }
            if (OwnsLand(b.x-dx*(1-w),b.z-dz*(1-w)))
            {
                b.x -= dx * (1 - w);
                b.z -= dz * (1 - w);
            }
            a.vx += dx * w * 2;
            a.vz += dz * w * 2;
            b.vx -= dx * (1 - w) * 2;
            b.vz -= dz * (1 - w) * 2;
        }

        private void Automate(float dt)
        {
            TickGrid(dt);
            AdvanceBelts(dt);
            RunArm(dt);
            RunFleet(dt);
            if (!Has("robot")||s.robotOff) return;
            robotClock -= dt;
            if (robotClock > 0) return;
            Pos r = s.robot;
            var area=WorkSite("robot");
            float range=area==null?0:WorkRadius("robot");
            Piece best = null;
            float nearest = float.PositiveInfinity;
            foreach (Piece b in s.items)
            {
                if (b.buried || b.id == s.held || !OwnsLand(b)) continue;
                if (b.kind != "can" && b.kind != "wire" && b.kind != "bottle" &&
                    b.kind != "bag" && b.kind != "box") continue;
                if (area!=null && Pos.Dist(area,b)>range) continue;
                if (b.id==s.drone.target || b.id==s.stacker.target || HaulerTargets(b.id)) continue;
                float dx = b.x - r.x, dz = b.z - r.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < nearest) { best = b; nearest = d2; }
            }
            if (best == null || !DrawBattery(0,dt,.32f)) return;
            if (nearest < .36f)
            {
                Remove(best);
                s.income += sizes[best.kind].price;
                Recycle(1);
                robotClock = Economy.RobotDelay / RobotSpeed;
            }
            else
            {
                float t = Mathf.Min(1, dt * 2.9f * RobotSpeed / Mathf.Sqrt(nearest));
                r.x += (best.x - r.x) * t;
                r.z += (best.z - r.z) * t;
            }
        }

        public void Step(float dt, Pos move, Pos aim = null, bool sprint = false, bool workAhead = false)
        {
            if (dt <= 0 || float.IsInfinity(dt) || float.IsNaN(dt)) return;
            // Bound displacement on a slow frame without extending the day or
            // pausing automation. Step intervals are normally below 1/20 s.
            int count = Mathf.Max(1, Mathf.CeilToInt(dt * 20));
            float slice = dt / count;
            for (int i = 0; i < count; i++) Tick(slice, move, aim, sprint, workAhead);
            RefreshAchievements();
        }

        private void Tick(float dt, Pos move, Pos aim, bool sprint, bool workAhead)
        {
            s.time += dt;
            cooldown = Mathf.Max(0, cooldown - dt);
            alertClock -= dt;
            swing = Mathf.Max(0, swing - dt);
            if (Vehicle(s.tool) && !FuelAvailable(s.tool))
            {
                LeaveVehicle();
                aim = null;
                workAhead = false;
                move = null;
            }
            bool plowing = s.tool == "loader" && s.bucket <= 0;
            if (plowing) DriveLoader(dt, move, aim, workAhead);
            else
            {
                BladeLoad = 0;
                motion.Move(this,dt,move,aim,sprint,workAhead);
            }
            if (!plowing && (aim != null || workAhead))
            {
                float d = aim == null ? reach : Pos.Dist(aim,p);
                float angle = aim != null && d > .1f ? Mathf.Atan2(aim.x-p.x,aim.z-p.z) :
                    move != null && workAhead && move.x*move.x+move.z*move.z>.001f ? Mathf.Atan2(move.x,move.z) : p.yaw;
                float r = Mathf.Clamp(d, .25f, reach);
                digPoint.x = p.x + Mathf.Sin(angle)*r;
                digPoint.z = p.z + Mathf.Cos(angle)*r;
                Dig(digPoint);
            }
            if (Vehicle(s.tool) && motion.speed > .01f)
                BurnFuel(s.tool,dt*(.34f + (BladeLoad>0 ? .18f : 0)));
            Deliveries(dt);
            if (!plowing || motion.loaderTravel <= .00001f) ground.ReleaseBlade();
            ground.Step(dt, this);
            PhysicsStep(dt);
            spiderDigging = digbotDigging = stackerDigging = false;
            YardObstacles.Resolve(this,p);
            p.y = ground.Get(p.x, p.z);
            motion.Finish(this);
            TickNeeds(dt);
            TickCourier(dt);
            Automate(dt);
            if (s.hasWaypoint && s.waypoint != null)
            {
                var dest = s.waypoint;
                float radius = Pos.Dist(dest,Saucer)<.01f ? SaucerRadius+1.45f :
                    Pos.Dist(dest,bin)<.01f ? 3.15f : Pos.Dist(dest,pc)<.01f ? 2.6f :
                    Pos.Dist(dest,gate)<.01f ? 3.7f : Pos.Dist(dest,Bed)<.01f ? BedReach :
                    Pos.Dist(dest,Counter)<.01f ? 2.7f : 1;
                int belt = NearestSection(dest, .01f);
                if (Pos.Dist(dest,p) < radius || (belt >= 0 &&
                    Conveyor.Overlaps(Conveyor.Position(this,belt), p, LoadReach, Conveyor.Turns(this,belt))))
                    s.hasWaypoint = false;
            }
        }
    }
}
