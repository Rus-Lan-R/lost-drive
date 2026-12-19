using System;
using System.Collections.Generic;
using static LostDrive.Catalog;

namespace LostDrive
{
    // Bonus rank 0 is the original tool. UI levels run from 1 through 4.
    public sealed class UpgradePath
    {
        public readonly string id, title;
        public readonly string[] names;
        public readonly int[] prices;
        public readonly Func<int,string> effect;

        UpgradePath(string id, int a, int b, int c, string first, string second, string third, Func<int,string> effect)
        {
            this.id=id;
            title=id=="shovel"?"Лопата":gear[id].name;
            names=new[]{title,first,second,third};
            prices=new[]{0,a,b,c};
            this.effect=effect;
        }

        // Display the total benefit relative to a stock item, never the sum
        // of all three cards. Numbers are independent of the active tool.
        public static readonly UpgradePath[] All = {
            new("shovel",30,100,280,"Стальной штык","Широкий совок","Вибролопата",
                n=>$"Радиус +{12*n} см, глубина +{9*n} см"),
            new("cart",130,320,680,"Пневмоколёса","Две оси","Гусеницы",
                n=>$"Сопротивление качению −{15*n}%, увязание в куче −{20*n}%"),
            new("boots",90,230,500,"Протектор","Стальные шипы","Экзоподошвы",
                n=>$"На мусоре {46+6*n}% скорости. Подъём легче на {15*n}%"),
            new("bag",55,160,360,"Боковые карманы","Верхний клапан","Рамный рюкзак",
                n=>$"В рюкзаке {36+12*n} мест"),
            new("gloves",65,170,360,"Цепкая ладонь","Упор для кисти","Усилитель хвата",
                n=>$"Скорость взмахов +{15*n}%"),
            new("magnet",135,320,660,"Медная обмотка","Двойная катушка","Электромагнит",
                n=>$"Радиус притяжения {4+n},5 м"),
            new("cutter",155,370,780,"Твердосплавный диск","Алмазный диск","Плазменный резак",
                n=>$"Разборка даёт {75+5*n}% цены целого лома"),
            new("detector",240,540,990,"Фильтр помех","Антенна","Глубинный датчик",
                n=>$"Поиск до {18+6*n} м, отклик быстрее на {15*n}%"),
            new("loader",340,750,1480,"Расширители ковша","Боковые борта","Усиленный отвал",
                n=>$"Ширина ковша {220+30*n} см, глубина среза +{15*n} см"),
            new("excavator",650,1360,2550,"Стальные зубья","Скальный ковш","Карьерный ковш",
                n=>$"Радиус +{25*n} см, глубина +{20*n} см"),
            new("crane",810,1680,3200,"Удлинитель","Вторая секция","Телескопическая стрела",
                n=>$"Дальность захвата +{n} м"),
            new("conveyor",190,450,950,"Подшипники","Мотор-редуктор","Мощный привод",
                n=>$"Скорость всей линии +{25*n}%"),
            new("arm",370,820,1680,"Выдвижное звено","Длинное плечо","Телескопическая стрела",
                n=>$"Радиус {Game.Metres(Game.ArmRadiusAt(n))}, высота {Game.Metres(Game.ArmHeightAt(n))}, скорость +{15*n}%"),
            new("spider",240,560,1100,"Шарнирные лапы","Бур с напайками","Двойной шнек",
                n=>$"Радиус {6+2*n} м, скорость бурения +{20*n}%"),
            new("drone",260,590,1190,"Винты из карбона","Силовой захват","Турбомоторы",
                n=>$"Радиус {10+2*n} м, скорость +{20*n}%"+(n>=2?". Берёт мебель и технику":"")),
            new("digbot",420,870,1630,"Длинная стрела","Мощный привод","Телескоп",
                n=>$"Вылет стрелы {450+60*n} см, скорость +{20*n}%"),
            new("stacker",290,610,1290,"Новые колёса","Быстрые вилы","Грузовое шасси",
                n=>$"До ленты {12+2*n} м, скорость +{20*n}%"+(n==3?". Берёт тяжёлый лом":"")),
            new("radar",230,510,1040,"Усилитель","Двойной луч","Фазовая решётка",
                n=>$"Радиус {10+3*n} м, импульс каждые {8-2*n} с"),
            new("robot",285,640,1290,"Быстрые колёса","Лидар","Турбопривод",
                n=>$"Скорость езды и сбора +{20*n}%"),
            new("sorter",460,980,1950,"Сито","Сепаратор","Оптический датчик",
                n=>$"За лом из рюкзака и тележки +{50+15*n}%"),
            new("crusher",710,1510,2860,"Новые валы","Стальные зубцы","Гидравлический пресс",
                n=>$"За крупный лом +{100+25*n}%"),
            new("dispatcher",320,710,1470,"Рация","Новый график","Вторая смена",
                n=>$"Ожидание следующего рейса −{15*n}%"),
            new("lot",210,470,990,"Бортики","Подпорная стена","Высокий бункер",
                n=>$"Лимит кучи на дальнем складе +{n} м"),
            new("fleet",960,1950,3800,"Большой кузов","Новые маршруты","Спецтранспорт",
                n=>$"Оплата обычных рейсов +{25+15*n}%"),
            new("workshop",330,710,1390,"Пайка","Чистая комната","Стенд восстановления",
                n=>$"Доход от файлов +{100+50*n}%"),
            new("home",190,450,970,"Матрас","Утепление","Тихий кондиционер",
                n=>$"Сон восстанавливает ещё {2*n} сил в час"),
            new("house",1000,2300,4850,"Новая кровать","Звукоизоляция","Климат-контроль",
                n=>$"Сон восстанавливает ещё {3*n} сил в час"),
            new("log",65,150,320,"Номер рейса","Время выгрузки","Номер площадки",Clue),
            new("photo",155,355,700,"Чёткий снимок","Привязка к карте","Снимок с высоты",Clue),
            new("witness",300,650,1250,"Маршрут","Ориентиры","Схема разгрузки",Clue),
            new("scanner",480,1100,2300,"Поиск копий","Чтение разделов","Сборка архивов",
                n=>$"Дополнительный доход от файлов +{25*n}%"),
            new("torch",55,140,340,"Отражатель","Яркий диод","Фокусирующая линза",
                n=>$"Дальность фонаря +{n} м"),
            new("beam",120,275,580,"Рассеиватель","Боковые диоды","Панорамный свет",
                n=>$"Угол луча шире на {10*n}°"),
            new("flood",180,410,870,"Новая лампа","Двойной блок","Мощный отражатель",Light),
            new("towers",360,840,1650,"Высокие опоры","Парные лампы","Стадионный свет",Light),
            new("charger",150,350,740,"Доп. ячейки","Новый инвертор","Быстрая шина",
                n=>$"Запас {300+150*n} ед. Зарядка {4+2*n} ед/с"),
            new("solar",220,480,980,"Больше панелей","Трекер солнца","Два ряда",
                n=>$"Днём до {(12+6*n)/10},{(12+6*n)%10} ед/с"),
            new("fuelStation",210,420,870,"Большой бак","Свой бензовоз","Оптовый тариф",
                n=>$"Запас {300+100*n} л. 100 л за ${18-3*n}"),
            new("incinerator",410,850,1600,"Новый котёл","Турбина","Рекуператор",
                n=>$"Из порции отходов {15+5*n} ед. заряда за 5 с"),
            new("portable",530,1200,2470,"Аккумулятор","Световая панель","Световая башня",Light)
        };
        static string Light(int n)=>$"Радиус освещения +{2*n} м";
        static string Clue(int n)=>$"Радиус поиска на карте −{6*n}%";
        public static readonly Dictionary<string,UpgradePath> ById=new Dictionary<string,UpgradePath>();
        static UpgradePath(){foreach(var path in All)ById.Add(path.id,path);}
    }

    public sealed partial class Game
    {
        public int Bonus(string id)=>s.Bonus(id);
        public int Level(string id)=>id=="shovel"||Has(id)?1+Bonus(id):0;

        public bool Upgrade(string id)
        {
            if(string.IsNullOrEmpty(id)||!UpgradePath.ById.TryGetValue(id,out var path))return false;
            int next=Level(id);
            if(next==0||next>=path.prices.Length||money<path.prices[next])return false;
            var entry=s.improvements.Find(item=>item!=null&&item.id==id);
            if(entry==null)
            {
                entry=new Improvement{id=id};
                s.improvements.Add(entry);
            }
            s.cost+=path.prices[next];
            entry.rank=next;
            if(id=="arm")for(int i=0;i<ArmCount;i++)Retry(i)=0;
            if(id=="dispatcher")ShortenDeliveryWait();
            notify?.Invoke(path.names[next]+" · ур. "+(next+1),"buy",null);
            return true;
        }
    }
}
