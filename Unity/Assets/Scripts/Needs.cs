using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        public const int MealPrice = 12;
        public int RestPerHour => (Has("house") ? 18 : Has("home") ? 15 : 12)
            + 2*Bonus("home") + 3*Bonus("house");

        public void InitNeeds()
        {
            // Zeroes are valid on an exhausted player's save. Migrate only once.
            if (s.needsReady) return;
            s.energy = s.satiety = 100;
            s.meals = 2;
            s.needsReady = true;
        }

        float Hunger => 1 - Mathf.Clamp01(s.satiety / 30);
        float Fatigue => 1 - Mathf.Clamp01(s.energy / 35);
        public float Vigor => 1 - (.26f * Fatigue + .14f * Hunger);
        public bool CanRun => s.energy > 15 && s.satiety > 10;

        public void TickNeeds(float dt)
        {
            if (dt <= 0) return;
            // A typical 08:15–20:00 shift is 235 seconds. Measure effort while
            // moving, not distance, so hauling slowly uphill is still hard work.
            float effort = 0;
            if (!Vehicle(s.tool))
            {
                if (motion.speed > .01f)
                {
                    int boots = Bonus("boots");
                    effort = 1 - .05f*boots + Mathf.Clamp01(motion.grade)*Locomotion.ClimbCost(boots) + motion.pull;
                    if (motion.running) effort += 1.2f;
                }
                if (swing > 0) effort += 1.2f;
            }
            float energy = s.energy, food = s.satiety;
            s.energy = Mathf.Max(0, energy - dt * (.19f + .10f * effort) * (1 + .45f * Hunger) * (Warm ? .7f : 1));
            s.satiety = Mathf.Max(0, food - dt * (.245f + .075f * effort));
            if (food > 30 && s.satiety <= 30) Tip("Пора поесть · нажми на яблоко");
            if (energy > 25 && s.energy <= 25) Tip("Сил мало. Поспи у вагончика.");
        }

        bool NeedsError(string text)
        {
            notify?.Invoke(text, null, null);
            return false;
        }

        public bool FreeMeal()
        {
            if (!AtBed) return NeedsError("Подойди к кровати за пайком.");
            if (s.lastRationDay >= day) return NeedsError("Следующий паёк будет завтра.");
            s.lastRationDay = day;
            s.meals++;
            notify?.Invoke("Паёк на сегодня получен.", "swish", null);
            return true;
        }

        public bool Sleep(float hours)
        {
            if (!AtBed) return NeedsError("Чтобы поспать, подойди к кровати.");
            if (!(hours > 0 && hours <= 24 && (hours == 2 || hours == 6 || hours == HoursToMorning)))
                return NeedsError("Выбери длительность сна.");

            int change = WorkDuringRest(hours);
            s.energy = Mathf.Min(100, s.energy + hours * RestPerHour);
            s.satiety = Mathf.Max(0, s.satiety - hours);
            motion.Stop();
            swing = cooldown = 0;
            ReportRest(change, true);
            return true;
        }
    }
}
