using System;
using System.Globalization;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    [Serializable]
    public sealed class CoinBook
    {
        // Stable save indices. BTC is counted in satoshis, the others in whole tokens.
        public static readonly (string name,string ticker,string icon,int perCent,string note)[] Coins = {
            ("Биткоин","BTC","bitcoin",0,"Остаток выплат за майнинг. На наклейке чужой серийный номер."),
            ("Жестянка","TIN","coinTin",50000,"На форуме обещали обмен на алюминий. Пункт приёма закрылся в среду."),
            ("Крысик","RAT","coinRat",1000000,"В папке «На пенсию» лежал ещё и расчёт на 400 лет."),
            ("Пакеткоин","BAG","coinBag",250000,"Первый пакет с пакетами, который помещается на диске."),
            ("Голубит","COO","coinBird",100000,"Подтверждения шли голубиной почтой. Последнее прилетело сегодня."),
            ("Шлёпкоин","FLIP","coinFlip",62500,"Основатели ушли в отпуск в 2014 году. Сайт обещает, что скоро вернутся.")
        };
        public bool scattered;
        public int starter;
        public int[] diskIds;
        public long[] units = new long[Coins.Length], cents = new long[Coins.Length];

        public int Types
        {
            get { int count=0; foreach(long n in units)if(n>0)count++; return count; }
        }
        public long TotalCents
        {
            get { long sum=0; foreach(long n in cents)sum+=n; return sum; }
        }
        public int Change => (int)(TotalCents%100);

        public static string Group(long n) => n.ToString("N0",CultureInfo.InvariantCulture).Replace(',',' ');
        public static string Dollars(long n) => "$"+Group(n/100)+","+(n%100).ToString("00");
        public static string Quantity(int index,long n) => index==0 ?
            Group(n/100000000)+","+(n%100000000).ToString("00000000").TrimEnd('0').PadRight(1,'0') : Group(n);

        public void Init(int caches)
        {
            // JsonUtility may leave arrays empty for a missing inline object in old saves.
            Array.Resize(ref diskIds,caches);
            Array.Resize(ref units,Coins.Length);
            Array.Resize(ref cents,Coins.Length);
        }
    }

    public sealed partial class Game
    {
        // Keep this receipt out of saves. Crediting the find is atomic with reading the disk.
        public (int coin,long units,int cents,int paid,bool first)? CoinReceipt {get;private set;}

        static readonly Pos[] caches={
            new Pos(7,5), new Pos(-6,-13), new Pos(13,-9), new Pos(-23,4),
            new Pos(22,15), new Pos(-16,-22), new Pos(31,-18), new Pos(-35,-15),
            new Pos(36,5), new Pos(-27,-36), new Pos(10,-34), new Pos(29,-40)
        };

        // Separate from Next(): neither loading an old yard nor opening a disk
        // should change what comes out of the next box or truck.
        uint DiskRoll(int id)
        {
            unchecked
            {
                uint n=(uint)s.seed ^ (uint)id*0x9e3779b9u;
                n=(n^(n>>16))*0x7feb352du;
                n=(n^(n>>15))*0x846ca68bu;
                return n^(n>>16);
            }
        }

        void PrepareCoins()
        {
            var book=s.coins??=new CoinBook();
            book.Init(caches.Length);
            if(book.scattered)return;
            book.scattered=true;
            if((s.heroDisk<=0 && book.starter==0) || s.serial<s.heroDisk)return;

            // In v1 yards the starter disk was always the 15th prop. It can
            // already be in the backpack, or may have been checked long ago.
            if(book.starter==0 && (ById(15)?.kind=="disk" || s.drives.Contains(15)))book.starter=15;

            // Search outward from each heap, skipping cleared areas and structures.
            var spot=new Pos();
            for(int i=0;i<caches.Length;i++)
            {
                float angle=(DiskRoll(i)%360)*Deg2Rad;
                for(int j=0;j<200;j++,angle+=2.4f)
                {
                    // In a long-running save the original hill may be gone.
                    float radius=j<100?.6f*Sqrt(j+1):6+(j-100)*.22f;
                    spot.x=caches[i].x+radius*Cos(angle);
                    spot.z=caches[i].z+radius*Sin(angle);
                    float h=ground.Get(spot.x,spot.z);
                    if(h<.45f || YardObstacles.Blocked(this,spot.x,spot.z,.6f))continue;
                    bool free=true;
                    foreach(var other in s.items)
                        if(Pos.Dist(spot,other)<sizes[other.kind].radius+.45f){free=false;break;}
                    if(!free)continue;
                    float depth=Min(h-.12f,.25f+i*.16f);
                    var disk=Add("disk",spot.x,spot.z,depth,angle);
                    s.broken.Remove(disk.id);
                    book.diskIds[i]=disk.id;
                    break;
                }
            }
        }

        int CoinIndex(int id,uint roll)
        {
            if(id==s.coins.starter)return 2;
            int i=Array.IndexOf(s.coins.diskIds,id);
            // One full set in each half of the yard, with a different order per seed.
            if(i>=0)return (i+(int)(DiskRoll(0)%CoinBook.Coins.Length))%CoinBook.Coins.Length;
            // Ordinary working disks, including new electronic waste, sometimes have a wallet.
            if(roll%100>=32)return -1;
            return (int)(roll/100%CoinBook.Coins.Length);
        }

        (string title,string text,int gain) CashWallet(int id,int index)
        {
            var coin=CoinBook.Coins[index];
            var book=s.coins;
            uint roll=DiskRoll(~id);
            long amount;
            int cents;
            if(index==0)
            {
                amount=800+roll%20500;
                cents=(int)((amount*price+500000)/1000000);
            }
            else
            {
                cents=id==book.starter?37:7+(int)(roll%390);
                amount=(long)cents*coin.perCent;
            }
            int pay=(book.Change+cents)/100;
            CoinReceipt=(index,amount,cents,pay,book.units[index]==0);
            book.units[index]+=amount;
            book.cents[index]+=cents;
            s.income+=pay;
            notify?.Invoke("","find",null);
            return (coin.name,CoinBook.Quantity(index,amount)+" "+coin.ticker+" · "+CoinBook.Dollars(cents),pay);
        }
    }
}
