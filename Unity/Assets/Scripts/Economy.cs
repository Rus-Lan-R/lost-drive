using System;
using static LostDrive.Catalog;

namespace LostDrive
{
    public static class Economy
    {
        public const int FirstLoad = 50;
        public const float RobotDelay = 3.2f;

        // Accept() clears s.first before the truck moves. Batches increments only at tipping.
        public static int DeliveryFee(State state, int type)
        {
            if (type == 0 && state.batches == 0) return FirstLoad;
            return RegularFee(state, type);
        }

        public static int RegularFee(State state, int type)
        {
            int fee = cargo[type].fee;
            if (!state.upgrades.Contains("fleet")) return fee;
            // Keep the original nearest-dollar rounding for delivery contracts.
            return (fee * (125 + 15 * state.Bonus("fleet")) + 50) / 100;
        }

        // Round down before crushing, so dismantling never pays as much as
        // a whole item, even on cheap pieces with a fully upgraded cutter.
        static int ItemValue(string kind, bool dismantle, bool crusher, int cutterRank, int crusherRank)
        {
            int value = sizes[kind].price;
            if (dismantle) value = value * (75 + 5 * cutterRank) / 100;
            if (crusher && Heavy(kind)) value = value * (200 + 25 * crusherRank) / 100;
            return value;
        }

        public static int ScrapValue(string kind, bool crusher) => ItemValue(kind, true, crusher, 0, 0);

        public static int Sale(State state, string kind, bool dismantle) =>
            ItemValue(kind, dismantle, state.upgrades.Contains("crusher"),
                dismantle ? state.Bonus("cutter") : 0, state.Bonus("crusher"));

        // Apply the bonus to the whole shipment. Splitting it cannot yield extra cash.
        public static int Sorted(State state, int raw) => state.upgrades.Contains("sorter") ?
            raw * (150 + 15 * state.Bonus("sorter")) / 100 : raw;

        public static int FileValue(State state, int raw)
        {
            int percent = state.upgrades.Contains("workshop") ? 200 + 50 * state.Bonus("workshop") : 100;
            return raw * (percent + 25 * state.Bonus("scanner")) / 100;
        }

        public static float DiskChance(string kind) => kind == "tv" ? .18f : kind == "car" ? .045f : 0;

        public static string Unpack(string kind, int slot, float roll)
        {
            bool box = kind == "box";
            if (slot == 0 && roll < (box ? .085f : .025f)) return "disk";
            if (box && slot == 1) return "wire";
            if (roll < (box ? .19f : .105f)) return "wire";
            return (slot & 1) == 0 ? "can" : "bottle";
        }

        // Draw both rolls from the saved game RNG. A tiny scrape no longer guarantees
        // a full item, and a large bucket cannot duplicate one rare find across the load.
        public static (string kind, int count) DigLoot(float volume, string tool, int free, float roll, float quantity)
        {
            if (volume < .08f || free < 1) return ("can", 0);
            int count = Math.Min(free, (int)(volume * 1.12f + quantity));
            if (count <= 0) return ("can", 0);
            if (roll < .006f) return ("rare", 1);
            if (roll < .056f) return ("board", 1);
            bool magnet = tool == "magnet";
            if (roll < (magnet ? .366f : .176f)) return ("wire", Math.Min(count, 2));
            if (roll < (magnet ? .82f : .526f)) return ("iron", Math.Min(count, 3));
            return ("can", Math.Min(count, 4));
        }
    }
}
