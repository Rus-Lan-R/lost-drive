using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;
using static LostDrive.CoinBook;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        float walletOpened;
        static readonly Color[] coinTints={
            Rgb(0xffc444),Rgb(0x63ebd9),Rgb(0xd2acff),Rgb(0xbaef70),Rgb(0x75ceff),Rgb(0xff927c)
        };

        void CoinResult()
        {
            var receipt=g.CoinReceipt.Value;
            int i=receipt.coin;
            var coin=Coins[i];
            var tint=coinTints[i];
            var book=s.coins;
            float elapsed=Time.unscaledTime-walletOpened;

            // Reveal the token count first, then the decidedly smaller cash equivalent.
            // Skipping the animation never changes the reward already in the save.
            var face=Row(0,179);
            PcFrame(face,Rgb(0x132f60),true);
            float cx=face.center.x, cy=face.y+55;
            float pop=Clamp01(elapsed/.34f);
            float d=80*SmoothStep(.55f,1,pop)+12*Sin(pop*PI);
            for(int j=0;j<12;j++)
            {
                float a=j*PI/6, r=50+12*Sin(pop*PI);
                float size=j%2==0?4:2;
                Box(new Rect(cx+r*Cos(a)-size/2,cy+r*Sin(a)-size/2,size,size),tint,2);
            }
            var m=GUI.matrix;
            float flip=Clamp01(elapsed/.51f);
            if(Paint)
            {
                // A single flip for the flip-flop token. The others wobble,
                // then give a little kick when the cash equivalent appears.
                float kick=Sin(PI*Clamp01((elapsed-.59f)/.27f));
                float angle=(i==5?360:16*Sin(3*PI*flip))*(1-flip)+kick*6;
                GUIUtility.RotateAroundPivot(angle,new Vector2(cx,cy));
                Icon(coin.icon,cx-d/2,cy-d/2+kick*4,d);
                GUI.matrix=m;
                Glints(new Vector2(cx,cy),51,(elapsed-.12f)/.85f,tint);
            }
            if(receipt.first)
            {
                PcFrame(Row(12,24,width-80,68),tint);
                Center(Row(12,24,width-80,68),"Впервые",12,Ink);
            }
            Center(Row(106,26),coin.name,18,tint);
            Center(Row(129,42),Quantity(i,receipt.units)+" "+coin.ticker,compact?26:31,Cream);

            if(elapsed<.6f)
                Center(Row(195,58),"Проверяю курс…",18,PcInk);
            else
            {
                var value=Row(189,61);
                PcFrame(value,Rgb(0x173936),true);
                Text(Row(190,27,13,width-129),"За весь кошелёк",compact?15:17,Cream,true);
                string rate=i==0?"1 BTC = "+Cash(g.price):"1 млн = "+Dollars(1000000/coin.perCent);
                Text(Row(215,26,13,width-129),rate,15,Faint);
                Text(Row(189,61,width-116,103),Dollars(receipt.cents),27,Mint,true,TextAnchor.MiddleRight);
                Text(Row(254,58,8,width-16),coin.note,compact?16:17,PcInk,false,TextAnchor.MiddleCenter,true);
                string cash=receipt.paid>0?"На баланс  +"+Cash(receipt.paid):"До доллара ещё "+Dollars(100-book.Change);
                Text(Row(319,25,0,width*.56f),cash,compact?14:16,PcGreen,true);
                Text(Row(319,25,width*.56f),"В копилке  "+Dollars(book.Change),compact?14:16,PcInk,true,TextAnchor.MiddleRight);
                PcFrame(Row(348,13),PcPaper,true);
                if(book.Change>0)Box(Row(350,9,2,(width-4)*book.Change/100f),PcBlue,0);
            }
            string collection=receipt.first&&book.Types==Coins.Length?"Набор собран!":
                "Коллекция "+book.Types+"/"+Coins.Length;
            float half=(width-6)/2;
            if(PcButton(Row(379,44,0,half),collection)){Show("coins");return;}
            if(PcButton(Row(379,44,half+6),g.pending?"Следующий диск":"Готово"))Show(g.pending?"computer":"");
        }

        void CoinAlbum()
        {
            var book=s.coins;
            bool all=book.Types==Coins.Length;
            var summary=Row(0,65);
            PcFrame(summary,PcBlue,true);
            Text(Row(4,25,13,width-24),all?"Вся коллекция собрана!":"Собрано  "+book.Types+" из "+Coins.Length,
                compact?16:18,all?Gold:Mint,true);
            if(all)Icon("trophy",summary.xMax-41,summary.y+4,28);
            Text(Row(29,29,13,width-24),"За все находки  "+Dollars(book.TotalCents),16,Cream);
            for(int i=0;i<Coins.Length;i++)
            {
                float y=74+i*54;
                long n=book.units[i];
                var coin=Coins[i];
                var r=Row(y,49);
                PcFrame(r,i==coinCursor?PcMark:PcPaper,true);
                Icon(coin.icon,r.x+8,r.y+5,39,n>0?1:.32f);
                Text(Row(y+2,23,55,width-151),coin.name,16,n>0?PcBlue:PcDim,true);
                Text(Row(y+23,22,55,width-151),n>0?Quantity(i,n)+" "+coin.ticker:coin.ticker,15,PcInk);
                Text(Row(y,49,width-96,85),n>0?Dollars(book.cents[i]):"—",16,n>0?PcGreen:PcDim,true,TextAnchor.MiddleRight);
            }
            Text(Row(399,47),"В копилке "+Dollars(book.Change)+". Каждый целый доллар переходит на баланс.",16,
                PcInk,false,TextAnchor.MiddleCenter,true);
            if(PcButton(Row(454,46),"К компьютеру","Enter"))Show("computer");
        }
    }
}
