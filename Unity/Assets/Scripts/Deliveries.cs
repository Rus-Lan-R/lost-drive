using UnityEngine;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class Game
    {
        public bool waiting => !s.hasTrip && s.time >= s.arrival;
        public bool Tipped => s.hasTrip && s.trip.elapsed >= TruckRoute.DropTime(s.trip);
        public float DeliveryDelay => (Has("fleet") ? 29 : Has("dispatcher") ? 36 : 45)
            * (1 - .15f * Bonus("dispatcher"));
        public float PadLimit(int index) => index == 2 ? 4.8f + Bonus("lot") : 4.8f;
        public bool PadOpen(int index) => index >= 0 && index < pads.Length && (index != 2 || Has("lot"));
        public float PadFill(int index) => ground.Get(pads[index].x, pads[index].z) / PadLimit(index);

        // -1 distributes loads across the yard. Old yards retain their selected pad, even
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

        // Search the entire working area. Shift the sampling grid with each
        // delivery, independently of loot RNG and of how often the UI repaints.
        Pos FieldSite()
        {
            var at = new Pos();
            Pos best = null;
            float score = float.PositiveInfinity;
            uint phase = DiskRoll(s.batches);
            const float margin = 3.5f;
            int north = North;
            // Favour the northernmost strip on alternate field runs. The
            // fence can enclose unowned strips, so check each full footprint.
            int stripEnd = north < OriginalNorth && s.batches%3==2 ? north + ExpansionDepth : north;
            for (float z = north + 4 + phase % 6 * .5f; z <= 20.5f; z += 3)
            for (float x = -42 + phase / 6 % 6 * .5f; x <= 42.5f; x += 3)
            {
                float h = ground.Get(x,z);
                float value = h + .008f*(DiskRoll((int)(x*2+z*400)^s.batches)%100) - (z<stripEnd ? 1 : 0);
                if (h >= 4.8f || value >= score) continue;
                if (!OwnsLand(x,z,margin)) continue;
                // Leave the camp, loading bays (including the unbought one),
                // utility row, turning room and shop road clear.
                if ((x > -23 && x < (z>10 ? 12.5f : 8) && z > -17) ||
                    Ground.ShopEdge(x,z) < margin ||
                    Mathf.Abs(x-Ground.RoadCentre(z)) < (z>0 ? 10 : 6.5f) ||
                    YardObstacles.Blocked(this,x,z,margin,false)) continue;
                at.x=x; at.z=z;
                if (!TruckRoute.TurningRoom(at) || Pos.Dist(p,at)<5 || Pos.Dist(Saucer,at)<10 ||
                    Conveyor.OverlapsAny(this,at,margin)) continue;
                int count = 0;
                foreach (var b in s.items)
                {
                    if (b.id==s.held) continue;
                    float dx=b.x-x, dz=b.z-z, d2=dx*dx+dz*dz;
                    if (d2>=25) continue;
                    if (b.kind=="disk" || b.kind=="clue")
                    {
                        if (d2<16) { count=20; break; }
                    }
                    else if (!b.buried && ++count>=20) break;
                }
                if (count>=20) continue;
                value += .18f*count;
                if (value >= score) continue;
                score=value;
                best ??= new Pos();
                best.x=x; best.z=z;
            }
            return best;
        }

        Trip PlanDelivery()
        {
            int pad=DispatchPad();
            // Introduce the two familiar bays first. Thereafter send two of
            // every three automatic loads to the field, or any overflow.
            if (pad<0 || PreferredPad<0 && s.batches>=2 && s.batches%3!=1)
            {
                var site=FieldSite();
                if (site!=null) return new Trip { type=s.offer, pad=-1, site=site, routeVersion=2 };
            }
            return pad<0 ? null : new Trip { type=s.offer, pad=pad, routeVersion=1 };
        }

        // Do not scan the yard on every menu repaint. Dispatch always checks
        // again, in case a belt or a new pile appeared during the wait.
        Trip preview;
        float previewUntil;
        int previewPreference, previewOffer, previewPlots;
        public Trip DeliveryPreview()
        {
            if (s.hasTrip) return s.trip;
            if (s.time>=previewUntil || previewPreference!=PreferredPad || previewOffer!=s.offer ||
                previewPlots!=s.ownedPlots)
            {
                preview=PlanDelivery();
                previewUntil=s.time+1;
                previewPreference=PreferredPad;
                previewOffer=s.offer;
                previewPlots=s.ownedPlots;
            }
            return preview;
        }

        bool CargoAvailable(int index) => index >= 0 && index < cargo.Length &&
            (string.IsNullOrEmpty(cargo[index].req) || Has(cargo[index].req));

        public bool CanUnload(int index) => waiting && !s.deliveryPaused && CargoAvailable(s.offer) &&
            PadOpen(index) && PadFill(index) < 1 && !Cluttered(index);

        public bool Accept(int index)
        {
            if (!CanUnload(index)) return false;
            StartDelivery(new Trip { type = s.offer, pad = index, routeVersion = 1 });
            return true;
        }

        void StartDelivery(Trip trip)
        {
            s.trip = trip;
            s.hasTrip = true;
            s.first = false;
            previewUntil = 0;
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
                var plan = PlanDelivery();
                if (plan == null || !CargoAvailable(s.offer)) padRetry = .25f;
                else StartDelivery(plan);
                return;
            }
            Trip trip = s.trip;
            float before = trip.elapsed;
            trip.elapsed += dt;
            // Pay only once when the truck tips. This also handles saves made in transit.
            float drop = TruckRoute.DropTime(trip);
            if (before < drop && trip.elapsed >= drop)
            {
                Pos pad = trip.Destination;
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
                notify?.Invoke(trip.Name + "  ·  +" + Cash(fee), "cash", pad);
            }
            if (trip.elapsed >= TruckRoute.EndTime(trip))
            {
                s.hasTrip = false;
                s.trip = null;
                NextOffer(DeliveryDelay);
            }
        }
    }
}
