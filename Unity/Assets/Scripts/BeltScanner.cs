using UnityEngine;

namespace LostDrive
{
    public static class BeltScanner
    {
        // The first half can bend. The second half always runs straight to the chute.
        public const float Gate = .60f, Radius = .14f;
        public static bool Sorted(BeltLoad load) => load.section == 0 && load.progress >= Gate;

        // Take a snapshot before the cart empties. For machine and found bags
        // there is no inventory. Pick a common material once, without consuming
        // the simulation's random sequence or implying a rare find.
        public static string Contents(int[] inventory, float time, int ordinal)
        {
            int best = -1;
            if (inventory != null)
                for (int i = 0; i < inventory.Length; i++)
                    if (inventory[i] > 0 && (best < 0 || inventory[i] >= inventory[best])) best = i;
            if (best >= 0) return Catalog.goods[best].id;
            return Catalog.goods[((int)(time * 7) + ordinal) & 3].id;
        }

        public readonly struct Result
        {
            public readonly string icon, label, bale;
            public readonly Color32 color;
            public readonly int lane;
            public Result(string icon, string label, int hex, int lane, string bale = null)
            {
                this.icon = icon; this.label = label; this.bale = bale; this.lane = lane;
                color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            }
        }

        public static Result Read(BeltLoad load)
        {
            // Older saves have no bag contents. Always choose a known mesh.
            string kind = load.kind;
            if (kind == "bag") kind = load.contents switch {
                "can" or "bottle" or "wire" or "board" or "rare" => load.contents,
                _ => "iron"
            };
            return kind switch {
                "can" => new Result("can", "Банки", 0xff9279, -1, "balecan"),
                "bottle" => new Result("bottle", "Бутылки", 0x4affeb, 1, "balebottle"),
                "wire" => new Result("wire", "Медь", 0xffb557, 0, "balewire"),
                "board" => new Result("board", "Платы", 0x9dff71, 1, "baleboard"),
                "rare" => new Result("rare", "Позолота", 0xffe854, 0, "balerare"),
                "tv" or "washer" or "fridge" => new Result("board", "Техника", 0x9dff71, 1),
                "box" => new Result("parcel", "Картон", 0xffc480, 0),
                "tire" => new Result("sorter", "Резина", 0xd8aaff, 1),
                "sofa" => new Result("sorter", "Мебель", 0xff9fcc, 0),
                _ => new Result("iron", "Металл", 0x81d6ff, -1, "baleiron")
            };
        }
    }
}
