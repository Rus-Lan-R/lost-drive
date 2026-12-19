using System;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    [Serializable]
    public sealed class PowerStore
    {
        // Null/short means equipment from an older save. A zero is a genuinely
        // depleted cell and must survive a reload, including mid-haul.
        public float[] cells;
        public float grid, fuel, heat;
        public int waste, burned, recharging;
        public bool furnaceOff;
    }

    public sealed partial class Game
    {
        // Persistent slot order. Vehicles have separate tanks, measured in litres.
        public static readonly string[] PoweredUnits = {
            "robot", "arm", "spider", "drone", "digbot", "stacker", "radar",
            "loader", "excavator", "crane"
        };
        public const int BatteryCount = 7;
        const int FirstArmSlot = 1;
        public const int WasteCapacity = 60;
        public int GridLimit => 300 + 150 * Bonus("charger");
        public int FuelLimit => 300 + 100 * Bonus("fuelStation");
        public int BarrelCost => 18 - 3 * Bonus("fuelStation");
        public float SolarRate => Has("solar") ? Daylight * (1.2f + .6f * Bonus("solar")) : 0;
        public int YieldPerWaste => 15 + 5 * Bonus("incinerator");
        public bool Burning { get; private set; }
        public bool Charging { get; private set; }

        void PreparePower()
        {
            var store = s.power ??= new PowerStore();
            int old = store.cells?.Length ?? 0;
            Array.Resize(ref store.cells, PoweredUnits.Length);
            for (int i = 0; i < store.cells.Length; i++)
                store.cells[i] = i >= old ? 100 : Clamp(store.cells[i],0,100);
            if (s.extraArms != null)
                foreach (var arm in s.extraArms)
                    if (arm != null) arm.charge = Clamp(arm.charge,0,100);
        }

        // Append virtual slots after the fixed save slots (including fuel tanks).
        // Extra batteries travel with their arms even when a belt is moved or stored.
        public int PowerSlots => PoweredUnits.Length + Max(0,ArmCount-1);
        public static string SlotId(int i) => i < PoweredUnits.Length ? PoweredUnits[i] : "arm";
        public static bool FuelSlot(int i) => i >= BatteryCount && i < PoweredUnits.Length;
        public static int SlotArm(int i) => i == FirstArmSlot ? 0 :
            i >= PoweredUnits.Length ? i-PoweredUnits.Length+1 : -1;
        public static int ArmSlot(int index) => index < 0 ? -1 : index == 0 ? FirstArmSlot : PoweredUnits.Length+index-1;
        public bool PowerInstalled(int i)
        {
            int arm = SlotArm(i);
            return arm < 0 ? Has(PoweredUnits[i]) : ArmSectionAt(arm) >= 0;
        }

        ref float Cell(int i)
        {
            if (i < PoweredUnits.Length) return ref s.power.cells[i];
            return ref s.extraArms[i-PoweredUnits.Length].charge;
        }

        bool WaitingForCharge(int i) => i < PoweredUnits.Length ?
            (s.power.recharging & (1<<i)) != 0 : s.extraArms[i-PoweredUnits.Length].recharging;

        void SetRecharging(int i, bool value)
        {
            if (i >= PoweredUnits.Length) s.extraArms[i-PoweredUnits.Length].recharging = value;
            else if (value) s.power.recharging |= 1<<i;
            else s.power.recharging &= ~(1<<i);
        }

        public float LevelOf(string id) => LevelOf(Array.IndexOf(PoweredUnits,id));
        public float LevelOf(int i) => i < 0 ? 0 : Cell(i);
        public bool PowerReady(string id) => PowerReady(Array.IndexOf(PoweredUnits,id));
        bool PowerReady(int i) => i >= 0 && Cell(i) > 0 && !WaitingForCharge(i);
        public float ArmCharge(int armIndex) => armIndex >= 0 && armIndex < ArmCount ? Cell(ArmSlot(armIndex)) : 0;
        public bool ArmPowered(int armIndex) => armIndex >= 0 && armIndex < ArmCount && PowerReady(ArmSlot(armIndex));
        public bool DrawArmPower(int armIndex, float dt) =>
            ArmSectionAt(armIndex) >= 0 && DrawBattery(ArmSlot(armIndex),dt,.38f);

        public bool NeedsRecharge
        {
            get
            {
                for (int i = 0, end = PowerSlots; i < end; i++)
                    if (!FuelSlot(i) && PowerInstalled(i) && !PowerReady(i)) return true;
                return false;
            }
        }

        // Charge only for actual work. Keep jobs, grab targets and cargo intact
        // at zero. A little hysteresis prevents stuttering on a weak dawn supply.
        bool DrawBattery(int i, float dt, float rate)
        {
            if (!PowerReady(i)) return false;
            ref float level = ref Cell(i);
            level = Max(0, level - dt * rate);
            if (level == 0)
            {
                SetRecharging(i,true);
                if (s.power.grid <= 0)
                {
                    string unit = gear[SlotId(i)].name;
                    if (SlotArm(i) >= 0 && ArmCount > 1) unit += " №" + (SlotArm(i)+1);
                    Tip("Нет заряда · " + unit + ". Открой «Энергия».");
                }
            }
            return true;
        }

        bool CanCharge(int i) => !FuelSlot(i) && Cell(i) < 100 && PowerInstalled(i);

        void TickGrid(float dt)
        {
            Charging = Burning = false;
            if (!Has("charger")) return;
            var store = s.power;
            int capacity = GridLimit;
            store.grid = Min(capacity, store.grid + SolarRate * dt);
            // Burn only on demand. Unused heat from an open batch remains in
            // the boiler if the station fills up or the game is saved.
            if (Has("incinerator") && !store.furnaceOff && store.grid < capacity)
            {
                if (store.heat <= 0 && store.waste > 0)
                {
                    store.waste--;
                    store.burned++;
                    store.heat = YieldPerWaste;
                }
                float gain = Min(store.heat, Min(capacity-store.grid, dt * YieldPerWaste / 5));
                Burning = gain > 0;
                store.heat -= gain;
                store.grid += gain;
            }
            if (store.grid <= 0) return;
            int n = 0, end = PowerSlots;
            for (int i = 0; i < end; ++i)
                if (CanCharge(i)) n++;
            if (n == 0) return;
            // Split output between occupied slots so one busy unit cannot starve the rest.
            float share = Min(store.grid, dt*(4+2*Bonus("charger"))) / n;
            for (int i = 0; i < end; ++i)
            {
                if (!CanCharge(i)) continue;
                ref float level = ref Cell(i);
                if (level <= 0) SetRecharging(i,true);
                float added = Min(100-level, Min(share,store.grid));
                level += added;
                store.grid -= added;
                if (level >= 10) SetRecharging(i,false);
                Charging |= added > 0;
            }
        }

        // Recycling leaves a combustible fraction. Count it at the point of
        // sale, never on entry to a belt or when a parcel changes branches.
        void Recycle(int count)
        {
            s.sold += count;
            if (Has("incinerator")) s.power.waste = Min(WasteCapacity, s.power.waste + count);
        }

        public bool CanFeedPlant => Has("incinerator") && s.power.waste <= WasteCapacity-5 &&
            held is Piece item && (item.kind=="bag" || item.kind=="box" || item.kind=="tire");
        public bool FeedPlant()
        {
            if (!CanFeedPlant) return false;
            Remove(held);
            s.power.waste += 5;
            return true;
        }

        public int RefillPrice(string id) => RefillPrice(Array.IndexOf(PoweredUnits,id));
        public int RefillPrice(int slot) => CeilToInt((100-LevelOf(slot)) * (FuelSlot(slot) ? .32f : .20f));
        public bool Refill(string id) => Refill(Array.IndexOf(PoweredUnits,id));
        public bool Refill(int slot)
        {
            if (slot < 0 || slot >= PowerSlots || !Has(SlotId(slot))) return false;
            int cost = RefillPrice(slot);
            if (cost <= 0 || money < cost) return false;
            s.cost += cost;
            Cell(slot) = 100;
            SetRecharging(slot,false);
            return true;
        }

        public bool BuySupply(bool diesel)
        {
            int cost = diesel ? BarrelCost : 12;
            if (money < cost) return false;
            if (diesel)
            {
                if (!Has("fuelStation") || s.power.fuel > FuelLimit-100) return false;
                s.power.fuel += 100;
            }
            else
            {
                if (!Has("charger") || s.power.grid > GridLimit-100) return false;
                s.power.grid += 100;
            }
            s.cost += cost;
            return true;
        }

        // A purchased fuel station sends a refill when the active vehicle
        // reaches reserve. It never debits the owner's balance by itself.
        bool FuelAvailable(string id)
        {
            int slot = Array.IndexOf(PoweredUnits,id);
            var store = s.power;
            if (store.cells[slot] <= 10 && store.fuel > 0 && Has("fuelStation"))
            {
                float amount = Min(100-store.cells[slot], store.fuel);
                store.fuel -= amount;
                store.cells[slot] += amount;
            }
            if (store.cells[slot] > 0) return true;
            Tip("Бак пуст. Заправь технику в разделе «Энергия».");
            return false;
        }

        void BurnFuel(string id, float amount)
        {
            int slot = Array.IndexOf(PoweredUnits,id);
            s.power.cells[slot] = Max(0, s.power.cells[slot]-amount);
            if (!FuelAvailable(id) && s.tool == id) LeaveVehicle();
        }

        void LeaveVehicle()
        {
            s.tool = "shovel";
            motion.Stop();
            BladeLoad = 0;
            ground.ReleaseBlade();
        }
    }
}
