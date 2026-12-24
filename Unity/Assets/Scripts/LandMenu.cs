using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        int selectedPlot;
        string plotYard;
        Pos plotMarker;
        string PlotTitle=>"Участки  "+g.PlotCount+"/"+g.VisiblePlots;

        void OpenLand()
        {
            // Suggest a starting point only once. Returning from the map or
            // the yard keeps the player's choice, including the exact marker.
            if(plotMarker!=null&&plotYard==s.yardId&&selectedPlot<g.VisiblePlots)
            {Show("land");return;}
            int next=g.NextPlot;
            OpenLand(next>=0?next:Game.PlotAt(p.x,p.z));
        }

        void OpenLand(int id,Pos at=null)
        {
            SelectPlot(id,at);
            Show("land");
        }

        void SelectPlot(int id,Pos at=null)
        {
            plotYard=s.yardId;
            selectedPlot=id;
            var center=Game.PlotBounds(id).center;
            plotMarker=at??new Pos(center.x,center.y);
        }

        void LandMenu(float h)
        {
            float w=h*yardMap.Aspect(true);
            var point=yardMap.Draw(Row(0,h,(width-w)/2,w),body,selectedPlot:selectedPlot);
            if(point!=null)
            {
                SelectPlot(Game.PlotAt(point.x,point.z),point);
                return;
            }

            int id=selectedPlot;
            bool owned=g.OwnsPlot(id);
            int price=g.PlotPrice(id);
            string instruction=g.PlotCount<g.VisiblePlots?"Выбери любой участок с ценой":
                s.found?"Выбери участок":"Сначала найди свой диск";
            Center(Row(h+2,27),instruction,15,Faint,false);
            float y=h+31;
            Box(Row(y,72),Tile);
            Text(Row(y+2,32,12,width-136),Game.PlotName(id),compact?16:19,Cream,true);
            if(owned)
            {
                Text(Row(y+31,37,12,width-24),"Копай и строй на этом участке",compact?15:17,
                    Faint,false,TextAnchor.MiddleLeft,true);
            }
            else
            {
                Text(Row(y+2,32,width-124,112),Cash(price),compact?14:16,Gold,true,TextAnchor.MiddleRight);
                int quota=g.PlotQuota(id),done=Min(g.PlotWork,quota);
                float fraction=quota>0?(float)done/quota:Clamp01((float)g.money/price);
                string progress=quota>0?"Сдано лома  "+done+"/"+quota:Cash(Min(g.money,price))+" / "+Cash(price);
                Text(Row(y+29,28,12,width-149),progress,compact?14:16,fraction>=1?Mint:Cream);
                if(g.money<price)Text(Row(y+29,28,width-137,125),"Не хватает "+Cash(price-g.money),
                    compact?14:16,Rose,false,TextAnchor.MiddleRight);
                Box(Row(y+58,5,12,width-24),Edge,3);
                if(fraction>0)Box(Row(y+58,5,12,(width-24)*fraction),Mint,3);
            }
            y=h+112;
            float side=(width-16)*.27f;
            if(Button(Row(y,44,0,side),"Карта")){Show("map");return;}
            if(Button(Row(y,44,side+8,side),"Метка",enabled:plotMarker.z>=g.North))
            {Mark(plotMarker);return;}
            var action=Row(y,44,side*2+16);
            if(owned)Button(action,"Твой участок","check",false,false,compact?14:16);
            else if(Button(action,"Купить "+Cash(price),null,true,g.CanBuyPlot(id),compact?14:16)
                &&g.BuyPlot(id))Save();
        }
    }
}
