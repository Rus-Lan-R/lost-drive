using System;
using System.IO;
using System.Text.RegularExpressions;

namespace LostDrive
{
    public static class LocaleTests
    {
        public static void Run()
        {
            string root=Directory.Exists("Assets/Resources")?"Assets/":"Unity/Assets/";
            string table=File.ReadAllText(root+"Resources/Locale.txt");
            string hindi=File.ReadAllText(root+"Resources/HindiWords.txt");
            var sourceText=new Regex("[А-Яа-яЁё]");
            var russian=new PhraseBook(0,table,hindi);
            if(russian.Get("Груз 42/106")!="Груз 42/106")throw new Exception("Russian fallback changed");
            for(int lang=1;lang<=3;lang++)
            {
                var book=new PhraseBook(lang,table,hindi);
                void Check(string text)
                {
                    string label=book.Get(text);
                    if(string.IsNullOrEmpty(label)||sourceText.IsMatch(label))throw new Exception("Untranslated: "+text+" => "+label);
                }
                foreach(string line in table.Split('\n'))if(line.Length>0)Check(line.Split('\t')[0]);
                foreach(var item in Catalog.goods)
                {
                    // Pickup and dig notifications use lowercase names after the count.
                    Check("+1 "+item.name.ToLowerInvariant());
                    Check("+3 "+item.name.ToLowerInvariant());
                }
                foreach(var item in UpgradePath.All)
                    for(int level=1;level<=3;level++)Check(item.effect(level));
                foreach(var zone in new[]{"северо-восток","северо-запад","юго-восток","юго-запад"})
                    Check("Журнал приёмки указывает на "+zone+".");
                Check("Груз 17/106  ·  $26");
                Check("В пути  ·  15 с");
                Check("Радиус 4,3 м");
                Check("Секция 12 / 14");
                Check("Мешает постройка · Свой дом");
                Check("Перенести секцию №3");
                Check("Мешает секция №3");
                Check("День 1\nОтдых и еда");
                Check("Диски  12");
                Check("Монеты  3/6");
                Check("К тебе за 9 с · до 6 порций");
                Check("Ремонт $38");
                Check("Проверено  14");
                Check("Не хватает $9");
                Check("Участки  1/9");
                Check("Продаётся");
                Check("Сдано лома  7/15");
                for(int i=0;i<Game.Plots;i++)
                {
                    Check("Сначала купи «"+Game.PlotName(i)+"»");
                    Check(Game.PlotName(i)+" · куплено");
                    Check("В пути  ·  "+Game.PlotName(i));
                }
                Check(Game.PendingLead);
                Check(Game.ExpandHint);
                Check(Game.FinishMapHint);
                Check("Участки от $140");
                Check("Вся свалка  ·  Выбери место для трёх куч");
                Check("Рейсов 3  ·  Груз  Бочка");
                Check("Зона в 25 м от тебя  ·  Вся свалка");
                foreach(string id in new[]{"sortbot","piler"})
                {
                    Check(Catalog.gear[id].name);
                    Check(Catalog.gear[id].desc);
                    Check(ToolGuide.Hint(id,false));
                }
                if(!book.Get("Уровень 2").Contains("2")||book.Get("WASD  ·  $17")!="WASD  ·  $17")
                    throw new Exception("Counter or hotkey changed");
                if(lang==3)book.Shape("हिन्दी वाह");
            }
        }
    }
}
