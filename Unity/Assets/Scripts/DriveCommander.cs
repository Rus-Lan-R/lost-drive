using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;
using static LostDrive.CoinBook;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        int diskCursor, coinCursor;
        bool walletSide;
        bool StackedDrives => W < 670;
        int DiskRows => StackedDrives || H<480 ? 4 : 6;
        int SelectedDisk => g.pending ? s.drives[Clamp(diskCursor,0,s.drives.Count-1)] : -1;
        static string DiskName(int id) => "HDD_"+id.ToString("D4");
        string DiskAction(int fee) => fee>0 ? "Ремонт "+Cash(fee) : "Проверить";

        void EnterComputer()
        {
            diskCursor=Clamp(diskCursor,0,Max(0,s.drives.Count-1));
            walletSide=!g.pending;
        }

        void CheckDisk(int id)
        {
            if(id<0 || !AtComputer)return;
            var file=g.ReadDisk(id);
            if(!file.HasValue)return;
            if(g.CoinReceipt.HasValue)
            {
                coinCursor=g.CoinReceipt.Value.coin;
                walletOpened=Time.unscaledTime;
                Show("coin");
                return;
            }
            if(id==s.heroDisk){Celebrate(false);return;}
            fileIndex=g.FileIndex(id);
            fileGain=file.Value.gain;
            fileOpened=Time.unscaledTime;
            Show("result");
        }

        void ComputerKeys()
        {
            bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
            if(Input.GetKeyDown(KeyCode.Escape)){Show(panel=="computer"?"":"computer");return;}
            if(panel!="computer")
            {
                if(enter)Show(panel=="coins"||g.pending?"computer":"");
                return;
            }
            if(Input.GetKeyDown(KeyCode.Tab))walletSide=!walletSide;
            if(Input.GetKeyDown(KeyCode.LeftArrow))walletSide=false;
            if(Input.GetKeyDown(KeyCode.RightArrow))walletSide=true;
            int step=Input.GetKeyDown(KeyCode.UpArrow)?-1:Input.GetKeyDown(KeyCode.DownArrow)?1:0;
            if(Input.GetKeyDown(KeyCode.PageUp))step=-DiskRows;
            if(Input.GetKeyDown(KeyCode.PageDown))step=DiskRows;
            if(walletSide)coinCursor=Clamp(coinCursor+step,0,Coins.Length-1);
            else diskCursor=Clamp(diskCursor+step,0,Max(0,s.drives.Count-1));
            if(Input.GetKeyDown(KeyCode.F3)||enter&&!walletSide)CheckDisk(SelectedDisk);
            else if(Input.GetKeyDown(KeyCode.F4)||enter)Show("coins");
            else if(Input.GetKeyDown(KeyCode.F9))ComputerStory();
        }

        void ComputerStory()
        {
            if(s.found)Celebrate(true);
            else Show("journal");
        }

        void ComputerDialog()
        {
            bool file=panel=="result",album=panel=="coins";
            float w=Min(W-18,file?630:480);
            float h=file?(w-26<466?327:243):album?500:423;
            string title=file?"Файл восстановлен":album?"Коллекция монет":"Кошелёк найден";
            var win=Centred(W/2,H/2,w,h+62);
            if(PcWindow(win,title)){Show("computer");return;}
            left=win.x+13;
            top=win.y+48;
            width=w-26;
            if(file)FileResult();
            else if(album)CoinAlbum();
            else CoinResult();
        }

        void Computer()
        {
            if(!AtComputer){Mark(pc);return;}
            bool stack=StackedDrives;
            float w=Min(W-14,910),h=Min(H-14,stack?606:512);
            var win=Centred(Round(W/2),Round(H/2),w,h);
            if(PcWindow(win,"Lost Drive Commander  2.03")){Show("");return;}
            float x=win.x+8,y=win.y+40;
            w-=16;
            float tab=stack?Floor((w-115)/2):Min(172,w*.204f);
            if(PcButton(new Rect(x,y,tab,35),"Диски  "+s.drives.Count,"A:",true,!walletSide))walletSide=false;
            if(PcButton(new Rect(x+tab+3,y,tab,35),"Монеты  "+s.coins.Types+"/"+Coins.Length,"C:",true,walletSide))walletSide=true;
            if(!stack && PcButton(new Rect(x+2*tab+12,y,144,35),"Открыть карту")){Show("map");return;}
            var cash=new Rect(x+w-(stack?109:182),y+1,stack?109:182,33);
            PcFrame(cash,Rgb(0x183838),true);
            Box(new Rect(cash.x+8,cash.y+14,6,6),Rgb(0x87ff91),0);
            if(!stack)Text(new Rect(cash.x+20,cash.y,62,cash.height),"Баланс",15,PcLight);
            var sum=new Rect(cash.x+(stack?17:77),cash.y,cash.width-(stack?24:85),cash.height);
            Text(sum,Cash(g.money),FitTitle(Cash(g.money),sum.width,17),Rgb(0xa1ffb1),true,TextAnchor.MiddleRight);

            float keyH=stack?46:41,keys=win.yMax-keyH-8,cmd=keys-35;
            float panesY=y+40,panesH=cmd-5-panesY;
            float split=stack?Floor((panesH-6)*.46f):Floor((w-8)*.48f);
            var a=stack?new Rect(x,panesY,w,split):new Rect(x,panesY,split,panesH);
            var c=stack?new Rect(x,a.yMax+6,w,panesH-split-6):new Rect(a.xMax+8,panesY,w-split-8,panesH);
            DiskPane(a);
            if(panel!="computer")return;
            WalletPane(c);
            if(panel!="computer")return;

            int id=SelectedDisk,fee=g.RepairFee(id);
            var prompt=new Rect(x,cmd,w,31);
            PcFrame(prompt,Rgb(0x142221),true);
            string command=walletSide ? @"C:\WALLET> TYPE "+Coins[coinCursor].ticker+".DAT" :
                !g.pending ? @"A:\INBOX> DIR *.*" : @"A:\INBOX> CHKDSK "+DiskName(id)+(fee>0?" /F":"");
            Text(new Rect(x+9,cmd,w-15,31),command+((int)(Time.unscaledTime*2)%2==0?"_":""),15,Rgb(0xa3efbd));
            if(!stack)Text(new Rect(x+w-168,cmd,158,31),"TAB    /    ENTER",13,Rgb(0x8fc7ad),true,TextAnchor.MiddleRight);
            float step=(w+3)/4;
            Rect KeyRect(int n)=>new Rect(x+n*step,keys,step-3,keyH);
            if(PcButton(KeyRect(0),DiskAction(fee),"F3",g.pending&&g.money>=fee)){CheckDisk(id);return;}
            if(PcButton(KeyRect(1),"Коллекция","F4")){Show("coins");return;}
            string story=s.found?(stack?"Повтор":"Повторить победу"):(stack?"Журнал":"Дело о диске");
            if(PcButton(KeyRect(2),story,"F9")){ComputerStory();return;}
            if(PcButton(KeyRect(3),"Закрыть","Esc"))Show("");
        }

        Rect FileList(Rect r,bool wallet,out Rect status)
        {
            bool focus=wallet==walletSide;
            float pathH=StackedDrives?25:29;
            PcFrame(r,PcPaper,true);
            var path=new Rect(r.x+2,r.y+2,r.width-4,pathH);
            Box(path,focus?PcBlue:Rgb(0x596278),0);
            if(Paint)GUI.DrawTexture(new Rect(path.x+7,path.center.y-8,21,16),pcFolder);
            Text(new Rect(path.x+35,path.y,path.width-40,pathH),wallet?@"C:\WALLET\*.*":@"A:\INBOX\*.*",15,Color.white,true);
            status=new Rect(path.x,r.yMax-(wallet?30:36),path.width,wallet?28:34);
            Box(status,PcFace,0);
            var list=new Rect(path.x,path.yMax,path.width,status.y-path.yMax);
            if(!StackedDrives && H>=480)
            {
                float first=wallet?list.width*.35f:list.width*.51f;
                float second=wallet?list.width*.4f:list.width-first;
                void Column(float start,float size,string caption)
                {
                    var header=new Rect(list.x+start,list.y,size,25);
                    PcFrame(header,PcFace);
                    Center(header,caption,14,PcInk,false);
                }
                Column(0,first,wallet?"Файл":"Диск");
                Column(first,second,wallet?"Собрано":"Действие");
                if(wallet)Column(first+second,list.width-first-second,"Всего");
                list.yMin+=25;
            }
            return list;
        }

        Color FileRow(Rect r,bool selected,bool focus)
        {
            if(selected)Box(r,focus?PcBlue:PcMark,0);
            else if(!mobile && r.Contains(Event.current.mousePosition))Box(r,Rgb(0xe9f1fd),0);
            return selected&&focus?Color.white:PcInk;
        }

        void DiskPane(Rect r)
        {
            var list=FileList(r,false,out var status);
            int rows=DiskRows,first=diskCursor/rows*rows;
            float line=list.height/rows;
            if(!g.pending)
            {
                float zoom=Floor(Min(4,(list.height-58)/33));
                if(Paint&&zoom>=1)GUI.DrawTexture(Centred(list.center.x,list.center.y-30,44*zoom,33*zoom),pcMonitor);
                Text(new Rect(list.x+11,list.center.y+16.5f*zoom-24,list.width-22,53),
                    "Принеси диск из кучи или с рейса электроники. На нём могут остаться биткоины или миллионы дешёвых монет.",
                    list.width<370?14:15,PcInk,false,TextAnchor.MiddleCenter,true);
            }
            for(int n=0;n<rows&&first+n<s.drives.Count;n++)
            {
                int index=first+n,id=s.drives[index],fee=g.RepairFee(id);
                var row=new Rect(list.x,list.y+line*n,list.width,line);
                bool selected=index==diskCursor&&!walletSide;
                var ink=FileRow(row,index==diskCursor,!walletSide);
                float size=Min(28,line-3);
                Icon("disk",row.x+6,row.center.y-size/2,size);
                Text(new Rect(row.x+size+12,row.y,row.width*.51f-size-14,line),DiskName(id),15,ink);
                string action=DiskAction(fee);
                var labelRect=new Rect(row.x+row.width*.51f,row.y,row.width*.49f-5,line);
                Center(labelRect,action,FitTitle(action,labelRect.width,15),selected?Color.white:fee>0?PcRed:PcGreen,false);
                if(!Hit(row))continue;
                diskCursor=index;
                walletSide=false;
                sounds.Play("click");
                CheckDisk(id);
                return;
            }
            int shortfall=g.RepairFee(SelectedDisk)-g.money;
            bool blocked=shortfall>0&&!walletSide;
            Text(new Rect(status.x+7,status.y,status.width-154,status.height),
                blocked?"Не хватает "+Cash(shortfall):"Проверено  "+s.checkedIds.Count,14,blocked?PcRed:PcInk);
            if(s.drives.Count<=rows)return;
            float end=status.xMax;
            Center(new Rect(end-112,status.y,73,status.height),(first/rows+1)+" / "+((s.drives.Count+rows-1)/rows),14,PcInk,false);
            if(PcButton(new Rect(end-150,status.y+1,38,32),"<",null,first>0)){diskCursor=first-rows;walletSide=false;}
            if(PcButton(new Rect(end-39,status.y+1,38,32),">",null,first+rows<s.drives.Count)){diskCursor=first+rows;walletSide=false;}
        }

        void WalletPane(Rect r)
        {
            var list=FileList(r,true,out var status);
            var book=s.coins;
            float line=list.height/Coins.Length;
            for(int i=0;i<Coins.Length;i++)
            {
                var coin=Coins[i];
                var row=new Rect(list.x,list.y+line*i,list.width,line);
                bool has=book.units[i]>0,selected=walletSide&&i==coinCursor;
                var ink=FileRow(row,i==coinCursor,walletSide);
                float size=Min(30,line-3);
                Icon(coin.icon,row.x+5,row.center.y-size/2,size,has?1:.32f);
                Text(new Rect(row.x+size+10,row.y,row.width*.35f-size-10,line),coin.ticker+".dat",15,has||selected?ink:PcDim);
                Text(new Rect(row.x+row.width*.35f,row.y,row.width*.4f-10,line),
                    has?Quantity(i,book.units[i]):"—",15,ink,false,TextAnchor.MiddleRight);
                Text(new Rect(row.x+row.width*.75f,row.y,row.width*.25f-9,line),
                    has?Dollars(book.cents[i]):"—",15,selected?ink:PcGreen,false,TextAnchor.MiddleRight);
                if(!Hit(row))continue;
                walletSide=true;
                coinCursor=i;
                sounds.Play("click");
                Show("coins");
                return;
            }
            Text(new Rect(status.x+7,status.y,status.width-122,status.height),"За все находки",14,PcInk);
            Text(new Rect(status.xMax-116,status.y,106,status.height),Dollars(book.TotalCents),15,PcGreen,true,TextAnchor.MiddleRight);
        }
    }
}
