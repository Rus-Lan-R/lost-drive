using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        const int UpgradeRows=5;
        UpgradePath inspected;
        string returnMenu;
        int returnPage;

        int OwnedCount
        {
            get
            {
                int count=0;
                foreach(var item in UpgradePath.All)if(g.Level(item.id)>0)count++;
                return count;
            }
        }
        float UpgradeHeight=>188+80*Min(OwnedCount,UpgradeRows);

        void Inspect(UpgradePath path)
        {
            inspected=path;
            returnMenu=panel;
            returnPage=page;
            Show("upgrade");
        }

        void LevelBar(float x,float y,float span,int level)
        {
            float w=(span-9)/4;
            for(int i=0;i<4;i++)Box(new Rect(x+i*(w+3),y,w,5),i<level?Mint:Edge,3);
        }

        void UpgradeFooter(int total,int per,float y)
        {
            int pages=Max(1,CeilToInt(total/(float)per));
            page=Clamp(page,0,pages-1);
            float gap=compact?8:15,arrow=compact?43:76;
            float side=pages==1?0:arrow+gap;
            if(Button(Row(y,44,side,width-2*side),"В магазин","shop",false,true,compact?15:17))
            {
                Show("shop");
                return;
            }
            if(pages==1)return;
            float right=width-arrow;
            if(Button(Row(y,44,0,arrow),compact?"":"Назад",compact?"turnLeft":null,false,page>0,14))page--;
            if(Button(Row(y,44,right,arrow),compact?"":"Дальше",compact?"arrow":null,false,page+1<pages,14))page++;
            float step=13;
            for(int i=0;i<pages;i++)Box(Row(y+53,4,(width-step*pages)/2+step*i,9),page==i?Mint:Edge,2);
        }

        void UpgradeList()
        {
            int count=OwnedCount;
            page=Clamp(page,0,(count-1)/UpgradeRows);
            Text(Row(-4,32),count==1?"Покупай снаряжение, чтобы улучшать его":"Выбери предмет, чтобы увидеть все уровни",compact?15:17,Faint);
            int index=0;
            foreach(var path in UpgradePath.All)
            {
                int level=g.Level(path.id);
                if(level==0)continue;
                int slot=index++ - page*UpgradeRows;
                if(slot<0||slot>=UpgradeRows)continue;
                float y=38+80*slot;
                var r=Row(y,72);
                bool over=!mobile&&r.Contains(Event.current.mousePosition);
                bool max=level==4;
                Box(r,over?Tile:Rgb(0x20383d),13);
                float d=compact?41:49;
                Box(Row(y+36-d/2,d,10,d),Ink,11);
                ProductArt(path.id,Row(y+36-d/2,d,10,d));
                float x=d+20,side=compact?77:118;
                Text(Row(y+4,32,x,width-x-side),path.title,compact?14:18,Cream,true);
                LevelBar(left+x,r.y+50,compact?44:65,level);
                string next=max?"Максимум":path.names[level];
                float offset=x+(compact?52:76);
                Text(Row(y+34,34,offset,width-offset-side+5),next,compact?(next.Length>19?12:13):16,max?Mint:Faint);
                if(max)Icon("check",r.xMax-48,r.center.y-14,28);
                else
                {
                    bool can=g.money>=path.prices[level];
                    float b=side-9;
                    Box(Row(y+15,42,width-side,b),can?Green:Tile,10);
                    Center(Row(y+15,42,width-side,b),Cash(path.prices[level]),compact?14:17,can?Cream:Faint);
                }
                if(Hit(r)){sounds.Play("click");Inspect(path);return;}
            }
            UpgradeFooter(count,UpgradeRows,44+80*Min(count,UpgradeRows));
        }

        void UpgradeDetails()
        {
            var path=inspected;
            int level=g.Level(path.id);
            bool max=level==4;
            bool art=path.id=="cart"||path.id=="boots"||path.id=="shovel";
            float d=compact?47:61;
            RewardArt(path.id,Row(35-d/2,d,1,d+7));
            float x=d+14;
            Text(Row(0,37,x,width-x-60),path.title,FitTitle(path.title,width-x-60,compact?17:23),Cream,true);
            Text(Row(0,37,width-61),level+" / 4",compact?15:18,Mint,true,TextAnchor.MiddleRight);
            LevelBar(left+x,top+45,width-x,level);
            GuideText(Row(54,44),ToolGuide.Hint(path.id,mobile,s.heroDisk!=0),compact?14:16);
            for(int rank=1;rank<=3;rank++)
            {
                bool done=rank<level,next=rank==level;
                float y=101+103*(rank-1);
                var row=Row(y,94);
                if(next)Box(row,Gold,14);
                Box(Row(y+2,90,2,width-4),next?Rgb(0x344239):done?Rgb(0x164a44):Rgb(0x20383d),12);
                float px=compact?65:104, price=compact?67:108;
                if(art)
                {
                    float size=compact?56:87;
                    Icon(path.id+(rank+1),left+(px-size)/2,row.center.y-size/2,size);
                }
                else
                {
                    Box(Row(y+26,42,px/2-21,42),Ink,22);
                    Center(Row(y+26,42,px/2-21,42),(rank+1).ToString(),22,done?Mint:next?Gold:Faint);
                }
                Text(Row(y+7,33,px,width-px-price),path.names[rank],compact?(path.names[rank].Length>20?13:14):19,done?Mint:next?Gold:Cream,true);
                Text(Row(y+36,49,px,width-px-11),path.effect(rank),compact?14:17,next?Cream:Faint,false,TextAnchor.MiddleLeft,true);
                if(done)Icon("check",row.xMax-41,row.y+11,25);
                else Text(Row(y+7,33,width-price,price-11),Cash(path.prices[rank]),compact?14:18,next?Gold:Faint,true,TextAnchor.MiddleRight);
            }
            int cost=max?0:path.prices[level];
            bool can=!max&&g.money>=cost;
            string message=max?"Все улучшения установлены":can?"После покупки останется "+Cash(g.money-cost):
                "Не хватает "+Cash(cost-g.money);
            Center(Row(403,22),"Бонусы по сравнению с базовой версией",compact?14:15,Faint,false);
            Center(Row(425,25),message,compact?15:17,max?Mint:can?Faint:Rose,false);
            float back=compact?88:145;
            if(Button(Row(455,50,0,back),"Назад"))
            {
                Show(returnMenu);
                page=returnPage;
                return;
            }
            string action=max?"Вернуться в игру":"Улучшить  ·  "+Cash(cost);
            if(!Button(Row(455,50,back+9),action,null,true,max||can,compact?15:18))return;
            if(max){Show("");return;}
            if(g.Upgrade(path.id))
            {
                Highlight(path.id);
                view.Frame(0);
                Save();
            }
        }
    }
}
