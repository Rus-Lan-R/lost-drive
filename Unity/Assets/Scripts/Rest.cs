using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        // Run the same production line as during play. Player actions, food
        // couriers and the paid delivery schedule stay on the active clock.
        int WorkDuringRest(float hours)
        {
            int before = money;
            float start = s.restTime, duration = hours * 20;
            int count = Mathf.Max(1, Mathf.CeilToInt(duration * 10));
            float dt = duration / count;
            var announce = notify;
            var emit = dust;
            var falling = slide;
            float savedAlert = alertClock;
            try
            {
                // Skip individual sale sounds and particle bursts. Their actual
                // receipts are already in the balance and equipment counters.
                notify = null;
                dust = null;
                slide = null;
                ground.ReleaseBlade();
                for (int i = 0; i < count; i++)
                {
                    // Solar output follows daylight even across midnight.
                    s.restTime = start + (i + .5f) * dt;
                    int revision = ground.revision;
                    ground.Step(dt, this);
                    spiderDigging = digbotDigging = stackerDigging = false;
                    Automate(dt);
                    if (ground.revision != revision) SettleRestingScrap();
                }
                s.restTime = start + duration;
                p.y = ground.Get(p.x, p.z);
            }
            finally
            {
                notify = announce;
                dust = emit;
                slide = falling;
                alertClock = savedAlert;
            }
            RefreshAchievements();
            return money - before;
        }

        // Excavation can uncover objects far away from the bed. Skip player
        // pickup, collisions and magnetism while keeping buried finds intact.
        void SettleRestingScrap()
        {
            foreach (var item in s.items)
            {
                if (item.id == s.held || SettleLocked(item)) continue;
                float surface = ground.Get(item.x, item.z);
                if (item.buried && surface > item.y + .05f) continue;
                item.buried = false;
                if (item.vy == 0) item.y = surface;
            }
        }

        void ReportRest(int change, bool slept)
        {
            string result = slept ? "Проснулся" : "Рассвело";
            string status = "Силы " + Mathf.RoundToInt(s.energy) + "%";
            if (change != 0 || Has("robot") || Has("arm") || HasFleet || s.loads.Count > 0)
            {
                result = slept ? "За время сна  " : "До рассвета  ";
                result += (change > 0 ? "+" : change < 0 ? "−" : "") + Cash(Mathf.Abs(change));
                if (change == 0 && NeedsRecharge) status = "Нужна зарядка";
            }
            notify?.Invoke(result + "  ·  " + status, "swish", null);
        }
    }
}
