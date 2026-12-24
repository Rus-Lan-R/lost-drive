using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // Level numbers are one-based. The shelf, roadmap and purchase checks
    // share this order. An item's own upgrade tier is independent.
    public static class Progression
    {
        public sealed class Stage
        {
            public readonly int xp;
            public readonly string title;
            public readonly string[] items;
            public Stage(int xp,string title,params string[] items)
            {
                this.xp=xp;
                this.title=title;
                this.items=items;
            }
        }

        static readonly Stage[] stages={
            new Stage(0,   "Новичок",        "shovel","bag","gloves","torch"),
            new Stage(12,  "Сборщик",        "magnet","cart","boots","log","beam"),
            new Stage(55,  "Искатель",       "cutter","detector","photo","flood","lot"),
            new Stage(145, "Механик",        "conveyor","loader","fuelStation","home","workshop","piler"),
            new Stage(310, "Оператор",       "arm","robot","charger","radar","sorter","witness"),
            new Stage(600, "Инженер",        "stacker","drone","solar","dispatcher","excavator","towers","sortbot"),
            new Stage(1050,"Промышленник",   "spider","digbot","crane","crusher","incinerator","portable"),
            new Stage(1750,"Хозяин свалки",  "scanner","fleet","house")
        };
        static readonly Dictionary<string,int> levels=new Dictionary<string,int>();
        static Progression()
        {
            for(int i=0;i<stages.Length;i++)
                foreach(var id in stages[i].items)levels.Add(id,i+1);
        }
        public static int MaxLevel=>stages.Length;
        public static int MaxXp=>stages[stages.Length-1].xp;
        public static Stage At(int level)=>stages[Clamp(level,1,MaxLevel)-1];
        public static int RequiredLevel(string id)=>id!=null&&levels.TryGetValue(id,out int level)?level:1;
        public static int LevelAt(int xp)
        {
            int n=MaxLevel;
            while(n>1&&xp<stages[n-1].xp)n--;
            return n;
        }
        // Lifetime counters also include recycling and excavation during rest.
        // The truck fee is deliberately excluded. Checking a disk transfers its
        // id from drives to checkedIds without losing the original find credit.
        public static int Experience(State s)
        {
            long xp=Max(0,s.bonusXp)+3L*s.sold+(s.sold>0?10:0)+FloorToInt(s.volume)+
                5L*s.dismantled+15L*s.drives.Count+40L*s.checkedIds.Count+30L*s.clues;
            return (int)Math.Min(int.MaxValue,Math.Max(0L,xp));
        }
    }

    public sealed partial class Game
    {
        public int Experience=>Progression.Experience(s);
        public int PlayerLevel=>Progression.LevelAt(Experience);
        public bool LevelLocked(string id)=>!Has(id)&&PlayerLevel<Progression.RequiredLevel(id);

        void PrepareProgress()
        {
            if(s.progressReady)return;
            // Existing purchases establish a floor once. New work immediately
            // earns progress above it, even for saves with missing counters.
            int minimum=0;
            foreach(string id in s.upgrades)
                minimum=Max(minimum,Progression.At(Progression.RequiredLevel(id)).xp);
            s.bonusXp=Max(0,s.bonusXp)+Max(0,minimum-Experience);
            s.progressReady=true;
        }
    }
}
