using UnityEngine;

namespace LostDrive
{
    public sealed partial class YardView
    {
        public void WatchCourier()
        {
            follow=false;
            watchBike=true;
            Frame(0);
        }
        void GrocerFrame()
        {
            var trip=g.s.foodTrip;
            if(!WatchingBike)watchBike=false;
            if(trip.riding)
            {
                var bike=trip.bike;
                float y=g.ground.Get(bike.x,bike.z);
                float pause=trip.elapsed-trip.Handoff;
                float greeting=pause>=0&&pause<2.15f?pause/2.15f:0;
                float turn=pause<=CourierRoute.Greeting?180*Mathf.SmoothStep(0,1,(pause-2.15f)/1.25f):0;
                BikeFrame(true,bike.At(y+.025f),trip.yaw+turn,trip.distance,trip.speed,
                    (trip.number-1)%3,!trip.arrived,greeting);
            }
            else BikeFrame(false,Vector3.zero,0,0,0,0,false,0);
        }
    }
}
