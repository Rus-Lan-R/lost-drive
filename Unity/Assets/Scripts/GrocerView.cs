using UnityEngine;

namespace LostDrive
{
    public sealed partial class YardView
    {
        readonly Pos bikePosition=new Pos();
        Transform parcel;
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
                var xy=CourierRoute.Pose(trip,out float yaw,out float travel,out float speed,out float greeting);
                bikePosition.x=xy.x;
                bikePosition.z=xy.y;
                float y=g.ground.Get(xy.x,xy.y);
                BikeFrame(true,bikePosition.At(y+.025f),yaw,travel,speed,(trip.number-1)%3,!trip.arrived,greeting);
            }
            else BikeFrame(false,Vector3.zero,0,0,0,0,false,0);
            if(trip.Waiting)
            {
                var where=trip.parcel;
                if(!parcel)parcel=Place("parcel",Vector3.zero,-13);
                if(!parcel.gameObject.activeSelf)parcel.gameObject.SetActive(true);
                parcel.position=where.At(g.ground.Get(where.x,where.z)+.02f);
            }
            else if(parcel&&parcel.gameObject.activeSelf)parcel.gameObject.SetActive(false);
        }
    }
}
