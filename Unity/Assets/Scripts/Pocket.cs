using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        int pocketItem = -1;
        bool pocketOpen;
        float pocketOpenedAt;

        Rect PocketRect
        {
            get
            {
                float x = Slim ? 10 : 18;
                float y = compact ? 98 : Slim ? 56 : 140;
                float t = Clamp01((Time.unscaledTime - pocketOpenedAt) / .14f);
                float slide = pocketOpen ? Round(6 * (1 - t) * (1 - t)) : 0;
                return new Rect(x, y - slide, Min(390, W - 20), 134);
            }
        }

        void TogglePocket()
        {
            pocketOpen = !pocketOpen;
            pocketItem = -1;
            if (pocketOpen) pocketOpenedAt = Time.unscaledTime;
            sounds.Play("click");
        }

        bool TapOutsidePocket(Vector2 ui)
        {
            if (!pocketOpen || PocketRect.Contains(ui) || CargoButton.Contains(ui)) return false;
            pocketOpen = false;
            return true;
        }

        void Pocket()
        {
            var r = PocketRect;
            Card(r, Panel, 14);
            float left = r.x + 8, inner = r.width - 16;
            int value = SaleValue;
            if (Paint)
            {
                var held = g.held;
                int capacity = g.capacity, free = capacity - g.weight;
                string cargo = held != null ? "В руках · " + sizes[held.kind].name :
                    free <= 0 ? "Нет свободных мест" : "Свободно " + free + " из " + capacity;
                if (pocketItem >= 0)
                {
                    int count = s.inventory[pocketItem], price = goods[pocketItem].price;
                    cargo = count + " × " + Cash(price) + " = " + Cash(count * price);
                }
                Text(new Rect(left + 3, r.y + 3, inner * .54f, 22), cargo, 14,
                    pocketItem >= 0 ? Gold : held == null && free <= 0 ? Rose : Cream, true);
                Text(new Rect(left + inner * .54f, r.y + 3, inner * .46f - 3, 22), "К продаже  " + Cash(value),
                    14, value > 0 ? Mint : Faint, true, TextAnchor.MiddleRight);

            }
            float step = (inner + 4) / goods.Length;
            for (int i = 0; i < goods.Length; i++)
            {
                int count = s.inventory[i];
                var cell = new Rect(left + Round(i * step), r.y + 28, Round((i + 1) * step) - Round(i * step) - 4, 50);
                if (Hit(cell)) pocketItem = pocketItem == i ? -1 : i;
                if (!Paint) continue;
                bool selected = i == pocketItem;
                Box(cell, selected ? Green : count > 0 ? Tile : Rgb(0x1b3439), 8);
                Icon(goods[i].id, cell.x + 2, cell.y + 3, 26, count > 0 || selected ? 1 : .55f);
                Center(new Rect(cell.x + 28, cell.y + 2, cell.width - 29, 28), count.ToString(),
                    count >= 100 ? 12 : 16, selected ? Gold : count > 0 ? Mint : Faint);
                string name = goods[i].id == "iron" ? "Лом" : goods[i].name;
                Center(new Rect(cell.x, cell.y + 28, cell.width, 19), name, name.Length > 7 ? 12 : 13,
                    count > 0 || selected ? Cream : Faint, false);
            }

            float half = (inner - 8) * .5f;
            var pcButton = new Rect(left, r.y + 83, half, 44);
            var unloadButton = new Rect(pcButton.xMax + 8, pcButton.y, half, pcButton.height);
            bool belt = CanUnload, sell = !belt && AtBin;
            var target = belt || sell ? null : DropOff();
            string action = belt ? "На ленту" : sell ? "Продать" : target == bin ? "К приёмке" : "К ленте";
            bool computer = Button(pcButton, (AtComputer ? "Компьютер · " : "К компьютеру · ") + s.drives.Count,
                "disk", false, true, s.drives.Count >= 100 ? 13 : 14);
            bool unload = Button(unloadButton, action, sell || target == bin ? "sell" : "conveyor",
                true, !sell || value > 0, 15);
            // Let the two buttons claim their events before the panel catches unused space.
            Hit(r);
            if (computer)
            {
                pocketOpen = false;
                if (AtComputer) Show("computer");
                else Mark(pc);
            }
            else if (unload)
            {
                if (belt) pocketOpen = !g.LoadBelt();
                else
                {
                    pocketOpen = false;
                    if (sell) g.Sell();
                    else Mark(target);
                }
            }
        }
    }
}
