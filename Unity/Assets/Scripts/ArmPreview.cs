using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        Pos armInput;
        ArmJob newTarget;
        float armAspect;

        void PreviewArm()
        {
            movingPlan=false;
            // Show the actual installation. A tentative move is kept separately
            // so inspecting the upgrade can never move or buy a belt section.
            Show("reach");
            int last=editing;
            armInput=Conveyor.End(Conveyor.Position(g,last),Conveyor.Turns(g,last),false);
            newTarget=g.NextArmTarget(g.ArmAt(editing));
            FrameArmPreview();
        }

        void FrameArmPreview()
        {
            armAspect=view.cam.aspect;
            view.Inspect(armInput,Game.ArmRadiusAt(g.Level("arm")));
        }

        void ReturnToArm()
        {
            Show("place");
            FocusPlan();
        }

        void ArmPreview()
        {
            int level=g.Level("arm");
            var path=UpgradePath.ById["arm"];
            int price=path.prices[level];
            float reach=Game.ArmRadiusAt(level);
            float w=Min(W-22,520), x=(W-w)/2;
            bool small=w<460, can=g.money>=price;
            ArmRadius(armInput,g.ArmReach,Gold);
            ArmRadius(armInput,reach,Mint);
            bool visible=newTarget!=null&&g.Lit(newTarget);
            if(visible && Paint)
            {
                var pt=Project(newTarget.At(newTarget.y+.23f));
                float pulse=14+2*Sin(Time.unscaledTime*5);
                Box(new Rect(pt.x-pulse,pt.y-pulse,pulse*2,pulse*2),Mint,pulse);
                Box(new Rect(pt.x-pulse+2,pt.y-pulse+2,pulse*2-4,pulse*2-4),Ink,pulse);
                Icon("check",pt.x-9,pt.y-9,18);
            }

            Card(new Rect(x,12,w,103),Panel,16);
            ProductArt("arm",new Rect(x+8,18,small?55:76,54));
            float start=x+(small?70:90);
            Text(new Rect(start,18,w-157,29),"Все руки  ·  Ур. "+(level+1),small?16:20,Cream,true);
            Text(new Rect(x+w-101,18,87,29),Cash(g.money),small?15:18,Gold,true,TextAnchor.MiddleRight);
            string stats="Высота до "+Game.Metres(Game.ArmHeightAt(level))+"  ·  Скорость +"+(level*15)+"%";
            Text(new Rect(start,45,x+w-start-4,24),stats,small?14:16,Faint);
            float half=w/2;
            Box(new Rect(x+11,72,half-14,33),Ink,9);
            Box(new Rect(x+half+3,72,half-14,33),Green,9);
            Center(new Rect(x+11,72,half-14,33),"Сейчас  "+Game.Metres(g.ArmReach),small?14:16,Gold);
            Center(new Rect(x+half+3,72,half-14,33),"Станет  "+Game.Metres(reach),small?14:16,Mint);

            float y=H-134;
            Card(new Rect(x,y,w,121),Panel,16);
            string info=newTarget==null?"В новой зоне пока нет лома":
                !visible?"Новая зона в темноте":newTarget.target==0?"Рука дотянется до кучи":
                "Новая цель · "+sizes[newTarget.kind].name;
            Center(new Rect(x+5,y+5,w-10,28),info,small?16:18,visible?Mint:Cream);
            string hint=!can?"Не хватает "+Cash(price-g.money):!Conveyor.Connected(g,editing)?"Для работы соедини секции":
                g.ArmDisabled(g.ArmAt(editing))?"После покупки включи роборуку":
                newTarget==null?"Можно продлить ленту в сторону кучи":
                "Зелёный круг показывает новый радиус";
            Center(new Rect(x+5,y+33,w-10,23),hint,small?14:16,can?Faint:Rose,false);
            float back=(w-32)*.32f;
            if(Button(new Rect(x+11,y+63,back,46),"Назад")) { ReturnToArm(); return; }
            if(!Button(new Rect(x+21+back,y+63,w-back-32,46),"Улучшить  "+Cash(price),null,true,can,small?16:18))return;
            if(!g.Upgrade("arm"))return;
            Save();
            if(g.ArmDisabled(g.ArmAt(editing)) || !Conveyor.Connected(g,editing) || plannedTurns!=Conveyor.Turns(g,editing) ||
               Pos.Dist(planned,Conveyor.Position(g,editing))>.01f)ReturnToArm();
            else { Show(""); view.Frame(0); }
        }
    }
}
