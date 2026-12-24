using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        int lastRank, lastXp, recentXp;
        float rankTime, xpTime, tipTime;
        string tipId;
        const float RankDuration=4.6f;

        void StartLevels()
        {
            lastRank=g.PlayerLevel;
            lastXp=g.Experience;
            rankTime=xpTime=tipTime=0;
            tipId=null;
            toolNameUntil=0;
        }

        void ExplainTool(string id)
        {
            tipId=id;
            tipTime=5.5f;
        }

        void TickLevels(float dt)
        {
            int xp=g.Experience, level=Progression.LevelAt(xp);
            if(xp>lastXp)
            {
                recentXp=(xpTime>0?recentXp:0)+(xp-lastXp);
                xpTime=1.55f;
                lastXp=xp;
            }
            if(level>lastRank)
            {
                lastRank=level;
                rankTime=RankDuration;
                saveAt=s.time;
                sounds.Play("award");
            }
            // Menus, watching deliveries and the sleep receipt pause coaching.
            if(panel!=""||pocketOpen||view.ShowingDelivery||Time.unscaledTime<receiptUntil)return;
            xpTime=Max(0,xpTime-dt);
            if(rankTime>0)rankTime=Max(0,rankTime-dt);
            else if(toastIndex<0&&Time.unscaledTime>=noticeUntil&&Time.unscaledTime>=toolNameUntil)
                tipTime=Max(0,tipTime-dt);
        }

        void ExperienceBar(Rect track)
        {
            int level=g.PlayerLevel;
            Box(track,Edge,2);
            if(level<Progression.MaxLevel)
                track.width*=InverseLerp(Progression.At(level).xp,Progression.At(level+1).xp,g.Experience);
            if(track.width>0)Box(track,xpTime>0?Gold:Mint,2);
        }

        bool LevelToast()
        {
            if(rankTime<=0||view.ShowingDelivery)return false;
            var stage=Progression.At(g.PlayerLevel);
            float w=Min(W-24,358);
            var r=AwardArea(true);
            r.x=(W-w)*.5f;
            r.width=w;
            r.y=(Slim?(compact?101:53):87)+6*(1-SmoothStep(0,1,(RankDuration-rankTime)/.2f));
            r.height=61;
            Card(r,Panel,14);
            var medal=new Rect(r.x+8,r.y+7,46,46);
            Box(medal,Gold,13);
            Center(medal,g.PlayerLevel.ToString(),23,Ink);
            Glints(medal.center,21,Clamp01((RankDuration-rankTime)/.7f),Gold);
            string title="Новый уровень  ·  "+stage.title;
            string products=UpgradePath.ById[stage.items[0]].title+" и ещё "+(stage.items.Length-1)+" в магазине";
            Text(new Rect(r.x+64,r.y+4,w-94,26),title,FitTitle(title,w-94,16),Gold,true);
            Text(new Rect(r.x+64,r.y+27,w-94,26),products,FitTitle(products,w-94,15),Cream);
            Icon("arrow",r.xMax-28,r.center.y-10,19);
            Box(new Rect(r.x+14,r.yMax-4,(w-28)*rankTime/RankDuration,3),Mint,2);
            if(Hit(r))OpenProgress();
            return true;
        }

        void PointToSalvage()
        {
            Piece best=null;
            float distance=float.PositiveInfinity;
            foreach(var item in s.items)
            {
                if(item.buried || !g.OwnsLand(item) || (item.kind!="wire" && item.kind!="can" && item.kind!="bottle"))continue;
                float d=Pos.Dist(item,p);
                if(d>=distance)continue;
                best=item;
                distance=d;
            }
            if(best!=null)Mark(best);
            else GoalClick("dig");
        }

        string FieldHint()
        {
            if(Time.unscaledTime<noticeUntil)return notice;
            if(g.Night&&!g.Lit(p))
                return g.Has("torch")?(mobile?"Включи фонарь в меню часов.":"Нажми L, чтобы включить фонарь.") :
                    "Поспи до утра у вагончика или купи фонарь в магазине.";
            if(!g.OwnsLand(p)&&!g.AtGrocer&&Pos.Dist(p,Game.Counter)>6)return "Сначала купи участок на карте";
            if(tipTime>0)return ToolGuide.Hint(tipId,mobile,s.heroDisk!=0);
            if(g.pending&&s.checkedIds.Count==0)
                return AtComputer?(mobile?"Нажми «Компьютер» и проверь найденный диск.":"Нажми E у компьютера и проверь диск."):
                    "Отнеси диск к компьютеру у вагончика. Проверка даст ещё 25 опыта.";
            if(s.tool=="loader"&&s.bucket>0)return "Выгрузи старый ковш на свободном месте";
            if(g.PlayerLevel<=2&&!s.found&&s.sold==0)
            {
                if(HasCargo)
                {
                    if(AtBin)return mobile?"Нажми «Сдать» у приёмки. Первая сдача даст ещё 10 опыта.":
                        "Нажми E у приёмки. Первая сдача даст ещё 10 опыта.";
                    if(!CanUnload)return "Неси лом к зелёной приёмке. Бонус за первую сдачу +10 опыта.";
                }
                if(nearby!=null&&(nearby.kind=="bag"||nearby.kind=="box"))
                    return mobile?"Нажми «Открыть» рядом с находкой, потом пройди по мелочи.":
                        "Нажми E у коробки или пакета, потом пройди по мелочи.";
                if(s.time<9)return mobile?"Веди джойстик вправо к банкам. Мелочь подбирается на ходу.":
                    "Иди к банкам справа на WASD. Мелочь подбирается на ходу.";
                return ToolGuide.Hint("shovel",mobile);
            }
            if(g.pending&&!Slim)return "Иди к компьютеру у вагончика";
            if(s.sold>0 && g.PlayerLevel<=2 && s.volume<.1f && s.time<90)
                return ToolGuide.Hint("shovel",mobile);
            if(Slim && !g.pending && !s.hasWaypoint && !HasCargo && (s.heroDisk==0 || s.found) && g.NextPlot>=0)
                return g.CanBuyPlot(g.NextPlot)?"Новый участок доступен на карте":
                    g.PlotCount==1?"Сдавай лом и покупай участки на карте.":"";
            return "";
        }
    }
}
