using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        public bool waiting => !s.hasTrip && s.time >= s.arrival;
        public bool Tipped => s.hasTrip && s.trip.elapsed >= TruckRoute.DropTime(s.trip.pad);
        public float DeliveryDelay => (Has("fleet") ? 29 : Has("dispatcher") ? 36 : 45)
            * (1 - .15f * Bonus("dispatcher"));
        public float PadLimit(int index) => index == 2 ? 4.8f + Bonus("lot") : 4.8f;
        public bool PadOpen(int index) => index >= 0 && index < pads.Length && (index != 2 || Has("lot"));
        public float PadFill(int index) => ground.Get(pads[index].x, pads[index].z) / PadLimit(index);

        // -1 balances fresh piles. Old yards retain their selected pad, even
        // when the old dispatcher switch was off. A detour never changes it.
        public int PreferredPad => s.autoPad;
        public void PreferPad(int index) => s.autoPad = PadOpen(index) ? index : -1;

        // A robot can dig out the centre faster than loose objects are removed.
        // Pause this bay instead of piling up hundreds of overlapping props.
        public bool Cluttered(int index)
        {
            var pad = pads[index];
            int count = 0;
            foreach (var b in s.items)
            {
                if (b.buried || b.id == s.held || b.kind == "disk" || b.kind == "clue") continue;
                float dx = b.x - pad.x, dz = b.z - pad.z;
                if (dx * dx + dz * dz < 25 && ++count >= 40) return true;
            }
            return false;
        }

        public int DispatchPad()
        {
            int best = -1;
            float lowest = 1;
            for (int i = 0; i < pads.Length; ++i)
            {
                if (!PadOpen(i)) continue;
                float fill = PadFill(i);
                if (fill >= 1 || (fill >= lowest && i != PreferredPad) || Cluttered(i)) continue;
                if (i == PreferredPad) return i;
                best = i;
                lowest = fill;
            }
            return best;
        }

        bool CargoAvailable(int index) => index >= 0 && index < cargo.Length &&
            (string.IsNullOrEmpty(cargo[index].req) || Has(cargo[index].req));

        public bool CanUnload(int index) => waiting && !s.deliveryPaused && CargoAvailable(s.offer) &&
            PadOpen(index) && PadFill(index) < 1 && !Cluttered(index);

        public bool Accept(int index)
        {
            if (!CanUnload(index)) return false;
            s.trip = new Trip { type = s.offer, pad = index, routeVersion = 1 };
            s.hasTrip = true;
            s.first = false;
            return true;
        }

        void ShortenDeliveryWait()
        {
            if (!s.hasTrip) s.arrival = Mathf.Min(s.arrival, s.time + DeliveryDelay);
        }

        void NextOffer(float delay)
        {
            s.arrival = s.time + delay;
            if (CargoAvailable(s.contract))
            {
                s.offer = s.contract;
                return;
            }
            for (int i = 1; i <= cargo.Length; ++i)
            {
                int index = (s.offer + i) % cargo.Length;
                if (!CargoAvailable(index)) continue;
                s.offer = index;
                return;
            }
        }

        public void Reject()
        {
            if (!waiting) return;
            s.first = false;
            NextOffer(16);
            notify?.Invoke("Следующий рейс через 16 с", "click", null);
        }

        float padRetry;
        void Deliveries(float dt)
        {
            if (!s.hasTrip)
            {
                // Don't park a moving truck across the road when pausing.
                // An approaching driver finishes the approach and waits at the gate.
                if (s.deliveryPaused)
                {
                    if (s.arrival - s.time > TruckRoute.ApproachTime) s.arrival += dt;
                    return;
                }
                if (!waiting) return;
                padRetry -= dt;
                if (padRetry > 0) return;
                int destination = DispatchPad();
                if (destination < 0 || !Accept(destination)) padRetry = .25f;
                return;
            }
            Trip trip = s.trip;
            float before = trip.elapsed;
            trip.elapsed += dt;
            // Pay only once when the truck tips. This also handles saves made in transit.
            float drop = TruckRoute.DropTime(trip.pad);
            if (before < drop && trip.elapsed >= drop)
            {
                Pos pad = pads[trip.pad];
                var load = cargo[trip.type];
                ground.Dump(pad.x, pad.z, load.size, 2.1f);
                for (int i = 0; i < load.types.Length; ++i)
                {
                    float a = i * 6.28f / load.types.Length, dx = Mathf.Cos(a), dz = Mathf.Sin(a);
                    var part = Add(load.types[i], pad.x + dx * 1.2f, pad.z + dz * 1.2f);
                    part.y += 1.4f;
                    part.vx = dx * 1.25f;
                    part.vz = dz * 1.25f;
                }
                dust?.Invoke(pad, 3);
                int fee = Economy.DeliveryFee(s, trip.type);
                s.income += fee;
                s.batches++;
                notify?.Invoke(padNames[trip.pad] + "  ·  +" + Cash(fee), "cash", pad);
            }
            if (trip.elapsed >= TruckRoute.EndTime(trip.pad))
            {
                s.hasTrip = false;
                s.trip = null;
                NextOffer(DeliveryDelay);
            }
        }
    }
}
