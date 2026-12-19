using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        // Slot numbers follow scripts/shop-art.mjs. Each illustration has its
        // own transparent gutter, so the atlas also works at phone scale.
        Texture2D shopAtlas;
        readonly Dictionary<string,int> artSlots=new Dictionary<string,int>();
        readonly List<string>[] shelves=new List<string>[tabs.Length];
        static readonly string[] smallTabs={"Вещи","Авто","База","Поиск","Свет","Роботы","Энергия"};
        static readonly Color ShopInk=Rgb(0x0c2026), ShopBody=Rgb(0x142d33);
        string shopInfo, findItem;
        bool WideShop=>panel=="shop"&&mobile&&Screen.width>Screen.height;
        bool ShortShop=>H<510;
        bool SlimShop=>W<620;

        void ShopAssets()
        {
            if(shopAtlas)return;
            shopAtlas=Resources.Load<Texture2D>("Shop");
            for(int i=0;i<shelves.Length;i++)shelves[i]=new List<string>();
            for(int i=0;i<upgrades.Length;i++)
            {
                var item=upgrades[i];
                shelves[item.tab].Add(item.id);
                if(item.tab!=PowerTab)artSlots[item.id]=artSlots.Count;
            }
            shelves[0].Add("shovel");
            artSlots["shovel"]=artSlots.Count;
        }

        void Stamp(Rect r,int index,Color tint,float w=240,float h=200)
        {
            if(!Paint)return;
            float x=(index%8)*256+8,y=(index/8)*256+8;
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(r,shopAtlas,new Rect(x/2048,1-(y+h)/2048,w/2048,h/2048));
            GUI.color=Color.white;
        }

        void ProductArt(string id,Rect area,float zoom=1)
        {
            if(!Paint)return;
            ShopAssets();
            float h=Min(area.height,area.width/1.2f)*zoom;
            if(!artSlots.TryGetValue(id,out var slot))
            {
                Icon(id,area.center.x-h/2,area.center.y-h/2,h);
                return;
            }
            Stamp(new Rect(area.center.x-.6f*h,area.center.y-h*.5f,1.2f*h,h),slot,Color.white);
        }

        void ShopHeader(Rect frame,float header)
        {
            float x=left, y=frame.y, mid=y+header*.5f;
            float portrait=ShortShop?54:SlimShop?68:86;
            float textX=x+portrait*1.15f;
            float close=ShortShop?38:43;
            var end=new Rect(left+width-close,mid-close/2,close,close);
            float cashWidth=SlimShop?102:142;
            var wallet=new Rect(end.x-cashWidth-(SlimShop?8:15),mid-20,cashWidth,40);
            // Keep the player's level distinct from the four upgrade steps
            // on individual items. On a phone the title and chip share a tap target.
            var rank=SlimShop?new Rect(textX,mid+3,Min(118,wallet.x-textX-6),25)
                :new Rect(wallet.x-159,mid-20,146,40);
            float stripe=textX+(ShortShop?170:220);
            if(!SlimShop&&rank.x-stripe>120)
            {
                float stripeW=rank.x-stripe-25;
                Stamp(new Rect(stripe,mid-8,stripeW,16),56,Color.white,Min(1008,stripeW*2.5f),52);
            }
            Stamp(new Rect(x-6,y+header-portrait-2,portrait*1.2f,portrait),39,Color.white);
            var title=SlimShop?new Rect(textX,mid-29,wallet.x-textX-4,29)
                :new Rect(textX,mid-23,rank.x-textX-6,46);
            int size=FitTitle("Магазин",title.width,SlimShop?21:ShortShop?27:34);
            Text(new Rect(title.x,title.y+3,title.width,title.height),"Магазин",size,ShopInk,true);
            Text(title,"Магазин",size,Cream,true);
            Box(rank,!mobile&&rank.Contains(Event.current.mousePosition)?Green:Tile,10);
            float arrow=SlimShop?14:19;
            string caption="Уровень "+g.PlayerLevel;
            Center(new Rect(rank.x+2,rank.y,rank.width-arrow-9,rank.height),caption,
                FitTitle(caption,rank.width-arrow-12,SlimShop?13:16),Mint);
            Icon("arrow",rank.xMax-arrow-7,rank.center.y-arrow*.5f,arrow);
            if(Hit(SlimShop?new Rect(title.x,title.y,rank.width,rank.yMax-title.y):rank))
            {sounds.Play("click");OpenProgress();return;}
            Box(wallet,ShopInk,18);
            Icon("cash",wallet.x+7,mid-14,28);
            Text(new Rect(wallet.x+35,wallet.y,wallet.width-45,40),Cash(g.money),SlimShop?(g.money>9999?12:16):21,Gold,true,TextAnchor.MiddleRight);
            if(Button(end,"","close"))Show("");
        }

        bool ShopTabs(Rect r)
        {
            Box(r,ShopInk,14);
            float span=(r.width-6)/tabs.Length;
            for(int i=0;i<tabs.Length;i++)
            {
                var tab=new Rect(r.x+3+i*span,r.y+3,span,r.height-6);
                bool active=i==category;
                if(active)Card(tab,Gold,11);
                else if(!mobile&&tab.Contains(Event.current.mousePosition))Box(tab,Tile,10);
                Color color=active?Ink:Faint;
                string name=span<126?smallTabs[i]:tabs[i];
                if(SlimShop)
                {
                    if(i==PowerTab)Icon("energy",tab.center.x-11,tab.y+4,22);
                    else Stamp(new Rect(tab.center.x-11,tab.y+4,22,22),40+i,color,128,128);
                    Center(new Rect(tab.x,tab.y+25,tab.width,21),name,FitTitle(name,span-1,span<64?11:13),color);
                }
                else
                {
                    int size=span<145?14:16;
                    float d=span<145?21:25;
                    float inset=Max(4,(span-(name.Length*size*.59f+d+8))*.5f);
                    size=FitTitle(name,span-inset-d-12,size);
                    if(i==PowerTab)Icon("energy",tab.x+inset,tab.center.y-d/2,d);
                    else Stamp(new Rect(tab.x+inset,tab.center.y-d/2,d,d),40+i,color,128,128);
                    Text(new Rect(tab.x+inset+d+7,tab.y,span-inset-d-7,tab.height),name,size,color,true);
                }
                if(Hit(tab))
                {
                    category=i;
                    if(i==PowerTab)powerPage=0;
                    page=0;
                    shopInfo=null;
                    sounds.Play("click");
                    return true;
                }
            }
            return false;
        }

        void Shop()
        {
            ShopAssets();
            Box(new Rect(0,0,W,H),Rgb(0x06161b,183),0);
            bool low=ShortShop, slim=SlimShop;
            float pad=low?10:slim?11:18, gap=low?9:slim?10:14;
            float cardW=Min(W-(low?20:slim?18:36),1016);
            float cardH=Min(H-(low?12:slim?26:36),slim?690:758);
            var frame=new Rect((W-cardW)/2,(H-cardH)/2,cardW,cardH);
            Card(frame,Rgb(0x426169),22);
            Box(Inset(frame,2),Rgb(0x10242b),21);
            float header=low?53:slim?66:78, nav=slim?54:low?42:51;
            left=frame.x+pad;top=frame.y+header;width=cardW-2*pad;
            ShopHeader(frame,header);
            if(panel!="shop"||ShopTabs(Row(0,nav)))return;
            top+=nav+gap;
            float bottom=frame.yMax-pad-3;
            float bodyH=bottom-top;
            if(category==PowerTab)
            {
                if(shopInfo!=null)ShopDetails(bodyH);
                else PowerMenu(bodyH);
                return;
            }
            if(category==RobotsTab){FleetShop(bodyH);return;}

            var ids=shelves[category];
            int columns=slim?2:W<825&&!low?3:4;
            if((ids.Count==3&&!slim)||(columns==4&&!low&&(ids.Count==5||ids.Count==11)))columns=3;
            int rows=low?1:2, per=columns*rows;
            if(findItem!=null)
            {
                page=Max(0,ids.IndexOf(findItem))/per;
                findItem=null;
            }
            int pages=(ids.Count+per-1)/per;
            page=Clamp(page,0,pages-1);
            if(shopInfo!=null){ShopDetails(bodyH);return;}
            float footer=low?39:44;
            float space=bodyH-footer-gap;
            if(ShopFooter(bottom-footer,footer,pages))return;
            int count=Min(per,ids.Count-page*per);
            if(count<=columns)rows=1;
            if(count==1&&slim)columns=1;
            float w=(width-gap*(columns-1))/columns;
            float h=(space-gap*(rows-1))/rows;
            for(int i=0;i<count;i++)
            {
                int n=i/columns;
                int ncols=Min(count-n*columns,columns);
                float offset=(columns-ncols)*(w+gap)*.5f;
                Rect tile=Row(n*(h+gap),h,offset+(i%columns)*(w+gap),w);
                if(ShopTile(tile,ids[page*per+i]))return;
            }
        }

        bool ShopFooter(float y,float h,int pages)
        {
            var next=new Rect(left+width-h,y,h,h);
            float slot=SlimShop?137:166;
            var prev=new Rect(next.xMax-slot,y,h,h);
            var action=new Rect(left,y,Min(width-(pages>1?slot+8:0),SlimShop?185:216),h);
            if(pages==1)action.x=left+(width-action.width)*.5f;
            if(Button(action,mobile?"Улучшения":"Улучшения   U","upgrade",false,true,SlimShop?14:16))
            {Show("upgrades");return true;}
            if(pages<2)return false;
            Center(new Rect(prev.xMax,y,next.x-prev.xMax,h),(page+1)+" / "+pages,SlimShop?13:17,Cream);
            if(TurnPage(prev,true,page>0)){page--;return true;}
            if(TurnPage(next,false,page+1<pages)){page++;return true;}
            return false;
        }

        bool TurnPage(Rect r,bool back,bool enabled)
        {
            Card(r,enabled?Tile:ShopBody,11);
            var glyph=new Rect(r.center.x-12,r.center.y-12,24,24);
            if(back)Stamp(glyph,47,enabled?Cream:Edge,96,96);
            else if(Paint)
            {
                var m=GUI.matrix;
                GUIUtility.RotateAroundPivot(180,glyph.center);
                Stamp(glyph,47,enabled?Cream:Edge,96,96);
                GUI.matrix=m;
            }
            if(!Hit(r)||!enabled)return false;
            sounds.Play("click");return true;
        }
    }
}
