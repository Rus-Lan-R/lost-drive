using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    // Save stable names, never display order. Totals already kept by the yard
    // (sales, clues, etc.) stay the single source of truth for older games.
    [Serializable] public sealed class AwardBook
    {
        public List<string> unlocked=new List<string>(), unseen=new List<string>();
        public string pinned="";
        public int armLoads, nightScrap, cartFill, longestLine;
        public float peak, pushed;
    }

    public sealed class Achievement
    {
        public readonly string id,icon,title,task;
        public readonly int target;
        readonly Func<Game,int> measure;

        Achievement(string id,string icon,string title,string task,int target,Func<Game,int> measure)
        {
            this.id=id;this.icon=icon;this.title=title;this.task=task;
            this.target=target;this.measure=measure;
        }
        public int Progress(Game g)=>Clamp(measure(g),0,target);

        static int BestLevel(Game g)
        {
            int level=1;
            foreach(var item in g.s.improvements)
                if(item!=null&&item.rank>0&&item.id!=null)level=Max(level,g.Level(item.id));
            return level;
        }
        static int Orders(Game g)
        {
            var t=g.s.foodTrip;
            return t.number-(t.arrived&&!t.Waiting?0:1);
        }

        public const int PerGroup=4;
        public static readonly string[] Groups={"Дело","Жизнь","Техника","Поиск"};
        public static readonly string[] Tiers={"Без кубка","Бронза","Серебро","Золото","Платина"};
        public static readonly int[] Thresholds={0,1,6,12,16};
        public static readonly Achievement[] All={
            new Achievement("truck","truck","Добро пожаловать","Получить первую поставку",1,g=>g.s.batches),
            new Achievement("sale","cash","Первые деньги","Сдать лом на переработку",1,g=>g.s.sold),
            new Achievement("dig","shovel","Копай глубже","Раскопать 25 м³ мусора",25,g=>FloorToInt(g.s.volume)),
            new Achievement("hundred","medal","Лом на вес золота","Сдать 100 единиц лома",100,g=>g.s.sold),

            new Achievement("courier","bike","Дзынь-дзынь!","Получить заказ от курьера",1,Orders),
            new Achievement("night","moon","Ночная смена","Собрать 10 ед. лома ночью",10,g=>g.s.awards.nightScrap),
            new Achievement("peak","mountain","Покоритель куч","Подняться пешком на 5 м",5,g=>FloorToInt(g.s.awards.peak)),
            new Achievement("cart","cart","Под завязку","Заполнить тележку на 100%",100,g=>g.s.awards.cartFill),

            new Achievement("upgrade","upgrade","Полный тюнинг","Довести вещь до уровня 4",4,BestLevel),
            new Achievement("blade","loader","Дорогу расчистил","Сдвинуть ковшом 10 м³",10,g=>FloorToInt(g.s.awards.pushed)),
            new Achievement("line","conveyor","По цепочке","Соединить 3 секции с приёмкой",3,g=>g.s.awards.longestLine),
            new Achievement("arm","arm","Без рук","Сдать 10 грузов роборукой",10,g=>g.s.awards.armLoads),

            new Achievement("disk","disk","Есть контакт","Найти первый жёсткий диск",1,g=>g.s.drives.Count+g.s.checkedIds.Count),
            new Achievement("files","pc","Системный админ","Проверить 5 дисков",5,g=>g.s.checkedIds.Count),
            new Achievement("clues","diamond","По горячим следам","Собрать 3 личные вещи",3,g=>g.s.clues),
            new Achievement("wallet","bitcoin","Восемь тысяч","Восстановить свой кошелёк",1,g=>g.s.found?1:0)
        };

        public static int Index(string id)
        {
            if(!string.IsNullOrEmpty(id))
                for(int i=0;i<All.Length;i++)if(All[i].id==id)return i;
            return -1;
        }
    }

    public sealed partial class Game
    {
        public Action<string> earned;
        public bool Earned(string id)=>s.awards.unlocked.Contains(id);
        public int AwardCount=>s.awards.unlocked.Count;
        public int CupTier
        {
            get
            {
                int i=Achievement.Thresholds.Length-1;
                while(i>0&&AwardCount<Achievement.Thresholds[i])i--;
                return i;
            }
        }

        void InitAchievements()
        {
            s.awards??=new AwardBook();
            var book=s.awards;
            book.unlocked??=new List<string>();
            book.unseen??=new List<string>();
            for(int i=book.unlocked.Count-1;i>=0;i--)
                if(Achievement.Index(book.unlocked[i])<0||book.unlocked.IndexOf(book.unlocked[i])!=i)
                    book.unlocked.RemoveAt(i);
            book.unseen.RemoveAll(id=>!Earned(id));
            if(Achievement.Index(book.pinned)<0||Earned(book.pinned))book.pinned="";
            RefreshAchievements();
        }
        public void PinAward(string id)
        {
            if(Achievement.Index(id)<0||Earned(id))return;
            s.awards.pinned=s.awards.pinned==id?"":id;
        }
        // Scratch counts per outlet. Separate lines do not combine for the
        // chain achievement, but two branches feeding one bin still count.
        int[] lineSizes = System.Array.Empty<int>();
        public void RefreshAchievements()
        {
            if(AwardCount==Achievement.All.Length)return;
            var book=s.awards;
            if(!Vehicle(s.tool))book.peak=Max(book.peak,p.y);
            if(Has("cart")&&book.cartFill<100)book.cartFill=Max(book.cartFill,LoadPercent);
            if(book.longestLine<3&&Has("conveyor"))
            {
                int count=Conveyor.Count(this), n=0;
                var open=OpenRoutes(count);
                if(lineSizes.Length<count)lineSizes=new int[count*2];
                System.Array.Clear(lineSizes,0,count);
                for(int i=count-1;i>=0&&n<3;i--)
                {
                    if(!open[i])continue;
                    int parent=Conveyor.Receiver(this,i);
                    int size=++lineSizes[i];
                    if(parent>=0)lineSizes[parent]+=size;
                    else n=Max(n,size);
                }
                book.longestLine=Max(book.longestLine,n);
            }
            foreach(var a in Achievement.All)
            {
                if(Earned(a.id)||a.Progress(this)<a.target)continue;
                book.unlocked.Add(a.id);
                book.unseen.Add(a.id);
                if(book.pinned==a.id)book.pinned="";
                earned?.Invoke(a.id);
            }
        }
    }
}
