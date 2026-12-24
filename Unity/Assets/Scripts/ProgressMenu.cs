using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        int browseLevel;
        string guideItem;
        (string panel,int category,int page,string info,string target,string unit,int power) beforeProgress;

        void OpenProgress(string id=null)
        {
            beforeProgress=(panel,category,page,shopInfo,findItem,unit,powerPage);
            browseLevel=id==null?g.PlayerLevel:Progression.RequiredLevel(id);
            guideItem=id??Progression.At(browseLevel).items[0];
            rankTime=0;
            Show("progress");
        }

        void CloseProgress()
        {
            Show(beforeProgress.panel);
            category=beforeProgress.category;
            page=beforeProgress.page;
            shopInfo=beforeProgress.info;
            findItem=beforeProgress.target;
            unit=beforeProgress.unit;
            powerPage=beforeProgress.power;
        }

        void ViewStage(int level)
        {
            browseLevel=Clamp(level,1,Progression.MaxLevel);
            guideItem=Progression.At(browseLevel).items[0];
        }

        void ProgressPanel()
        {
            bool low=H<500, narrow=W<590;
            float w=Min(W-22,low?838:704),h=Min(H-16,low?420:672);
            var card=new Rect((W-w)/2,(H-h)/2,w,h);
            Box(new Rect(0,0,W,H),Rgb(0x06161b,179),0);
            Card(card,Rgb(0x406269),21);
            Box(Inset(card,2),Panel,19);
            float pad=narrow||low?12:20,x=card.x+pad,y=card.y+pad,span=w-2*pad;
            int current=g.PlayerLevel, max=Progression.MaxLevel;
            var rank=Progression.At(current);
            var next=Progression.At(current+1);
            bool full=current==max;
            int xp=g.Experience;
            float right=x+span;
            if(Button(new Rect(right-43,y,43,43),"","close")){CloseProgress();return;}
            var badge=new Rect(x,y,45,45);
            Box(badge,Gold,14);
            Center(badge,current.ToString(),25,Ink);
            var label=new Rect(x+55,y-2,span-105,27);
            string title="Уровень "+current+"  ·  "+rank.title;
            Text(label,title,FitTitle(title,label.width,narrow?17:22),Cream,true);
            label.y+=25;
            Text(label,full?xp+" опыта  ·  Максимальный уровень":xp+" / "+next.xp+" опыта  ·  Дальше "+next.title,
                narrow?13:15,Mint);
            var bar=new Rect(x,y+54,span,7);
            Box(bar,Edge,4);
            bar.width*=full?1:InverseLerp(rank.xp,next.xp,xp);
            if(bar.width>0)Box(bar,Mint,4);

            float gap=narrow?4:7,step=(span+gap)/max;
            y+=low?69:77;
            for(int i=1;i<=max;i++)
            {
                var tile=new Rect(x+(i-1)*step,y,step-gap,low?36:42);
                bool selected=i==browseLevel;
                Box(tile,selected?Gold:i<=current?Green:Tile,10);
                Center(tile,i.ToString(),17,selected?Ink:i<=current?Cream:Faint);
                if(!narrow && i>current&&!selected)Icon("lock",tile.xMax-19,tile.y+5,13,.7f);
                if(Hit(tile)){sounds.Play("click");ViewStage(i);}
            }
            y+=low?43:51;
            var stage=Progression.At(browseLevel);
            string heading=browseLevel==current?"Что доступно":browseLevel+"  ·  "+stage.title;
            string caption=browseLevel<=current?"Уровень открыт":"Ещё "+(stage.xp-xp)+" опыта";
            var row=new Rect(x,y,span*.55f,30);
            Text(row,heading,FitTitle(heading,row.width,narrow?16:19),Cream,true);
            Text(new Rect(row.xMax,y,span-row.width,30),caption,narrow?13:15,browseLevel<=current?Mint:Gold,true,TextAnchor.MiddleRight);
            y+=low?34:40;
            float bottom=card.yMax-pad, detail=narrow?157:135;
            float foot=low?0:narrow?72:57;
            float gridWidth=low?span*.53f:span;
            float gridHeight=low?bottom-y:bottom-y-foot-detail-10;
            var ids=stage.items;
            bool list=ids.Length==3&&narrow;
            int cols=list?1:ids.Length==4?2:ids.Length>6 && !narrow?4:3;
            int rows=(ids.Length+cols-1)/cols;
            float cellH=(gridHeight+gap)/rows;
            for(int i=0;i<ids.Length;i++)
            {
                int inRow=Min(cols,ids.Length-i/cols*cols);
                float cellW=(gridWidth+gap)/inRow;
                var r=new Rect(x+i%cols*cellW,y+i/cols*cellH,cellW-gap,cellH-gap);
                string id=ids[i];
                bool selected=guideItem==id,owned=g.Level(id)>0;
                Box(r,selected?Mint:Tile,13);
                Box(Inset(r,2),selected?Rgb(0x155054):ShopBody,11);
                float art=Min(r.height-26,160);
                var picture=list?new Rect(r.x+7,r.y+4,80,r.height-8):
                    new Rect(r.x+4,r.center.y-art/2-10,r.width-8,art);
                RewardArt(id,picture);
                if(owned)Icon("check",r.x+6,r.y+6,16);
                else if(g.LevelLocked(id))Icon("lock",r.x+6,r.y+6,15,.75f);
                string name=UpgradePath.ById[id].title;
                if(list)
                {
                    float labelW=r.width-102;
                    Text(new Rect(r.x+92,r.center.y-23,labelW,23),name,FitTitle(name,labelW,16),selected?Mint:Cream,true);
                    Text(new Rect(r.x+92,r.center.y,labelW,23),Benefit(id),FitTitle(Benefit(id),labelW,14),Faint);
                }
                else Center(new Rect(r.x+3,r.yMax-27,r.width-6,25),name,FitTitle(name,r.width-7,narrow||low?13:16),selected?Mint:Cream);
                if(Hit(r)){sounds.Play("click");guideItem=id;Highlight(id);}
            }
            var info=low ? new Rect(x+gridWidth+12,y,span-gridWidth-12,gridHeight-55) :
                new Rect(x,bottom-foot-detail,span,detail);
            GuideCard(info,narrow||low);
            var help=new Rect(info.x,info.yMax+5,info.width,bottom-info.yMax-5);
            Text(help,"+3 за единицу лома  ·  +1 за м³  ·  +5 за разбор  ·  +10 за первую сдачу\n+15 за диск  ·  +25 за проверку  ·  +30 за улику",
                 narrow||low?13:15,Faint,false,TextAnchor.MiddleCenter,true);
        }

        void GuideCard(Rect box,bool small)
        {
            Box(box,Ink,14);
            string id=guideItem;
            bool owned=g.Level(id)>0,locked=g.LevelLocked(id);
            string title=UpgradePath.ById[id].title;
            string price=owned?"В наличии":Cash(gear[id].price);
            var r=Inset(box,11);
            Text(new Rect(r.x,r.y-3,r.width-88,25),title,FitTitle(title,r.width-90,small?16:18),Cream,true);
            Text(new Rect(r.xMax-89,r.y-3,89,25),price,small?13:15,owned?Mint:Gold,true,TextAnchor.MiddleRight);
            GuideText(new Rect(r.x,r.y+21,r.width,r.height-65),ToolGuide.Hint(id,mobile,s.heroDisk!=0),small?15:16);
            var action=new Rect(r.x,r.yMax-40,r.width,40);
            if(locked)
            {
                string hint="В продаже с уровня "+browseLevel;
                Center(action,hint,15,Gold);
                return;
            }
            bool equip=owned&&System.Array.IndexOf(tools,id)>=0;
            string go=equip?"Выбрать инструмент":owned?"Улучшения":"В магазин";
            if(!owned&&NeedsProduct(id))
            {
                id=gear[id].req;
                go="Сначала купить «"+gear[id].name+"»";
            }
            if(!Button(action,go,null,true,true,FitTitle(go,r.width-15,15)))return;
            if(equip){Select(id);return;}
            if(owned){Inspect(UpgradePath.ById[id]);return;}
            FocusShop(id);
            if(category!=RobotsTab)shopInfo=id;
        }
    }
}
