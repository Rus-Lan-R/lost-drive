using System;
using System.Collections.Generic;
using UnityEngine;
namespace LostDrive {
[Serializable] public class Pos {
 public float x,z;
 public Pos(){}
 public Pos(float x,float z){this.x=x;this.z=z;}
 public static float Dist(Pos a, Pos b){return Mathf.Sqrt((a.x-b.x)*(a.x-b.x)+(a.z-b.z)*(a.z-b.z));}
 public Vector3 At(float y){return new Vector3(x,y,-z);}
}
[Serializable] public class Player:Pos {public float y,yaw=.48f; public Player(){z=2;}}
[Serializable] public class Piece:Pos {
 public int id,pile; public string kind; public float y,yaw,roll,vx,vy,vz,depth,rollSpeed; public bool buried,fromSpider;
}
[Serializable] public class Trip {
 public int type,pad,routeVersion;
 public float elapsed;
 // Negative pad means a field delivery. Ignore site for pre-existing pad trips.
 public Pos site;
 [NonSerialized] internal TruckRoute.Route route;
 public Pos Destination=>pad<0?site:Catalog.pads[pad];
 public string Name=>pad<0?Game.PlotName(Game.PlotAt(site.x,site.z)):Catalog.padNames[pad];
}
[Serializable] public class BeltSection:Pos {
 public int turns;
 public bool raised;
 // One-based destination. Zero denotes a legacy continuation, Conveyor.Local a built-in receiver.
 public int receiver;
 // Preserve the paid hopper while the output is routed onto another belt.
 public bool hasOutlet;
}
[Serializable] public class BeltLoad {
 public int section,amount,count;
 // A feeder is always above index zero. Keep it through the incoming bend.
 public int source;
 public bool fromArm,fromDrone,fromStacker;
 public float progress;
 public string kind;
 // Cosmetic contents of a sealed bag, independent of the shipment price.
 public string contents;
}
[Serializable] public class Improvement {
 public string id;
 public int rank;
}
[Serializable] public class State {
 public int ownedPlots,soldAtPurchase;
 public bool progressReady;
 public int bonusXp,dismantled;
 // Ownership stays in upgrades so pre-level saves retain the same equipment.
 public List<Improvement> improvements=new List<Improvement>();
 public int Bonus(string id){
  if(improvements!=null && (id=="shovel" || upgrades.Contains(id)))
   foreach(var entry in improvements)
    if(entry!=null && entry.id==id) return Mathf.Clamp(entry.rank,0,3);
  return 0;
 }
 public int seed,random,cost,income,sold,batches,serial,held,heroDisk,clues,offer,autoPad=-1,contract=-1;
 public float time,volume,arrival,bucket;
 public string yardId;
 public bool found,first=true,deliveryPaused,sound=true;
 public bool needsReady,torchOff,lampPlaced;
 public float energy,satiety,restTime;
 public int meals,lastRationDay,apples,bowls;
 public PowerStore power=new PowerStore();
 public CoinBook coins=new CoinBook();
 public AwardBook awards=new AwardBook();
 public bool roadsideGrocer,expandedYard;
 public float warmUntil;
 public FoodTrip foodTrip=new FoodTrip();
 public Pos lamp=new Pos();
 public Pos saucer;
 public List<int> checkedIds=new List<int>(),drives=new List<int>(),broken=new List<int>();
 public List<Piece> items=new List<Piece>();
 public Player player=new Player();
 public List<string> upgrades=new List<string>();
 public int[] inventory=new int[6];
 public string tool="shovel";
 public Pos origin=new Pos(),robot=new Pos(-4,2);
 public Trip trip;
 public bool hasTrip,hasWaypoint;
 public Pos waypoint=new Pos();
 public List<WorkZone> zones=new List<WorkZone>();
 public bool robotOff;
 public bool hasSite;
 public Pos site;
 public StackerUnit stacker;
 public DigbotUnit digbot;
 public RadarUnit radar;
 public SpiderUnit spider;
 public HaulerUnit sortbot,piler;
 public DroneUnit drone;
 public bool armOff;
 public ArmJob arm;
 public List<ArmUnit> extraArms=new List<ArmUnit>();
 public Pos conveyor;
 public int conveyorTurns;
 public bool conveyorRaised;
 // One-based, defaulting to the last installed belt for legacy lines.
 public int armSection;
 public bool hasConveyorPosition;
 // Stored hardware keeps its purchase value. A promoted local terminal may occupy slot zero.
 public int spareBelts,spareLines;
 public bool baseStored,baseLocal;
 public List<BeltSection> extensions=new List<BeltSection>();
 public List<BeltLoad> loads=new List<BeltLoad>();
}
}
