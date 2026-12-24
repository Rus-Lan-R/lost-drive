using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        string armEarnings;
        float armPaidUntil;

        int EnabledArms()
        {
            int active=0;
            for(int i=0;i<g.ArmCount;i++)
                if(g.ArmSectionAt(i)>=0 && !g.ArmDisabled(i))active++;
            return active;
        }

        string ArmState(int active)
        {
            if(Sections==0)return "Лента в запасе";
            if(g.ArmCount>1)return s.time<armPaidUntil?"Переработано  "+armEarnings:
                "Руки вкл.  "+active+" / "+g.ArmCount;
            if(g.ArmSection<0)return "Рука в запасе";
            if(!g.PowerReady("arm"))return s.power.grid>0?"Заряжается":"Нужна зарядка";
            if(s.time<armPaidUntil)return "Переработано  "+armEarnings;
            if(!Conveyor.Connected(g,g.ArmSection))return "Восстанови стык";
            var job=g.Arm;
            if(s.armOff)return job==null?"Выключена":"Завершает цикл";
            if(job==null)return s.loads.Count>0?"Ждёт загрузки":
                g.Level("arm")<4?"Пусто · Улучшить":"Продли ленту";
            if(job.carrying)return job.elapsed>=ArmJob.Drop?"Вход занят":"Кладёт на ленту";
            if(job.elapsed>=ArmJob.Drop)return "Груз отправлен";
            return job.target==0?"Разгребает кучу":"Берёт лом";
        }

        void BeltButton(float m)
        {
            bool arm=g.Has("arm"), detail=arm&&!compact;
            var r=compact?new Rect(W-m-113,121,113,43):new Rect(m,142,216,detail?63:42);
            int broken=g.BrokenLink;
            string state=broken>=0?"Разрыв  №"+(broken+1):
                s.loads.Count>0?"В пути  "+s.loads.Count:"Конвейер  ×"+Sections;
            if(compact)state=broken>=0?"Разрыв":s.loads.Count>0?"Груз "+s.loads.Count:"×"+Sections;
            if(compact&&arm&&s.time<armPaidUntil)state=armEarnings;
            if(Sections==0)state="Поставить";
            if(!mobile&&!compact)state+="    C";
            if(!detail)
            {
                if(Button(r,state,arm?"arm":"conveyor",false,true,compact?13:15))StartPlacement();
                return;
            }
            Card(r,Tile,12);
            int active=EnabledArms();
            Icon("arm",r.x+10,r.y+12,37,active==0?.52f:1);
            Text(new Rect(r.x+54,r.y+4,r.width-58,27),state,15,Cream,true);
            Text(new Rect(r.x+54,r.y+29,r.width-58,25),ArmState(active),15,active==0?Faint:broken>=0?Rose:Mint);
            if(Hit(r))StartPlacement();
        }

        // The amber dotted circle is measured from the intake port. Cyan is
        // still the player's unloading distance along the whole belt.
        void ArmRadius(Pos input,float radius,Color color)
        {
            if(!Paint)return;
            int steps=Max(56,7*RoundToInt(radius*H/(28*view.cam.orthographicSize)));
            for(int i=0;i<steps;i++)
            {
                float angle=i*(2*PI/steps);
                float x=input.x+radius*Cos(angle),z=input.z+radius*Sin(angle);
                if(Abs(x)>46||z<g.North||z>24)continue;
                var pt=Project(new Vector3(x,g.ground.Get(x,z)+.09f,-z));
                float d=i%7==0?8:5;
                Box(new Rect(pt.x-d/2-1,pt.y-d/2-1,d+2,d+2),Shadow,6);
                Box(new Rect(pt.x-d/2,pt.y-d/2,d,d),color,5);
            }
        }

        int stockChoice=-1;

        void OpenArms()
        {
            int free=g.FreeArmSection();
            int installed=g.FindArm(false);
            StartPlacement(g.ArmStock>0 && free>=0 ? free : g.ArmSectionAt(installed));
            armTools=!Restoring;
        }

        void ArmControls(float x,float w,bool narrow)
        {
            int index=g.ArmAt(Adding?receiver:editing);
            Card(new Rect(x,146,w,59),Panel,14);
            float left=x+10,right=x+w-8;
            if(!narrow)
            {
                Icon("arm",left,157,35);
                left+=42;
            }
            void Caption(string title,string info,Color tint)
            {
                float width=right-left;
                Text(new Rect(left,149,width,27),title,FitTitle(title,width,narrow?15:17),Cream,true);
                Text(new Rect(left,174,width,24),info,FitTitle(info,width,narrow?13:15),tint);
            }
            bool Action(string text,float width,bool bright=false,bool enabled=true,string icon=null)
            {
                var rect=new Rect(right-width,153,width,44);
                right-=width+6;
                return Button(rect,text,icon,bright,enabled,FitTitle(text,width-6,narrow?13:15));
            }
            if(Adding)
            {
                Caption(index<0?"Новый вход":"Роборука №"+(index+1),
                    index<0?"Установи секцию, чтобы поставить руку":"Переедет вместе с концом ленты",Gold);
                return;
            }
            if(index>=0)
            {
                bool off=g.ArmDisabled(index);
                if(Action(off?"Включить":"Выключить",narrow?81:109,off))g.SwitchArm(index);
                else if(Action("В запас",narrow?61:90)) { g.SetArmMount(index,-1,true); stockChoice=index; }
                else if(g.Level("arm")<4 && Action(narrow?"":"Улучшить",narrow?46:100,true,icon:narrow?"upgrade":null))
                { PreviewArm(); return; }
                else
                {
                    int next=g.FindArm(false,index);
                    string charge=RoundToInt(g.ArmCharge(index))+"%";
                    string info=off?"Выкл.":!g.ArmPowered(index)?"Зарядка":Game.Metres(g.ArmReach);
                    Caption((narrow?"Рука":"Роборука")+" №"+(index+1)+(next!=index?"  ›":""),charge+" · "+info,off?Faint:Gold);
                    if(next!=index && Hit(new Rect(left,149,right-left,50)))
                    { SelectSection(g.ArmSectionAt(next));armTools=true; }
                    return;
                }
            }
            else if(Conveyor.HasFeeder(g,editing))
            {
                int free=g.FreeArmSection();
                if(free>=0 && Action("К входу",105,true)){SelectSection(free);armTools=true;return;}
                if(free<0 && Action("К рукам",105)){OpenArms();return;}
                Caption("Вход занят",free>=0?"Свободна секция №"+(free+1):"Поставь новую ветку",Faint);
                return;
            }
            else if(g.LevelLocked("arm"))
            {
                Caption("Роборука","Откроется на уровне "+Progression.RequiredLevel("arm"),Gold);
                return;
            }
            else if(g.ArmStock>0)
            {
                if(stockChoice<0 || stockChoice>=g.ArmCount || g.ArmSectionAt(stockChoice)>=0)
                    stockChoice=g.FindArm(true);
                if(!Action("Поставить",narrow?95:126,true))
                {
                    if(g.ArmStock>1 && Action("›",44))stockChoice=g.FindArm(true,stockChoice);
                    Caption("Роборука №"+(stockChoice+1),"Запас ×"+g.ArmStock+" · "+RoundToInt(g.ArmCharge(stockChoice))+"%",Mint);
                    return;
                }
                if(!g.MountArm(editing,stockChoice))return;
                stockChoice=-1;
            }
            else
            {
                int price=gear["arm"].price;
                if(!Action("Купить "+Cash(price),narrow?120:145,true,g.money>=price))
                {
                    Caption("Свободный вход","Роборука · "+Game.Metres(g.ArmReach),Gold);
                    return;
                }
                if(!g.BuyArm(editing))return;
                ExplainTool("arm");
            }
            RefreshPlan();
            Save();
        }
    }
}
