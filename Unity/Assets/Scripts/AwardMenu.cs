using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        readonly Queue<string> awardQueue=new Queue<string>();
        int awardGroup,toastIndex=-1;
        float toastLeft;
        const float ToastDuration=3.6f;
        bool WideAwards=>mobile&&Screen.width>Screen.height;
        string TrophyIcon=>g.CupTier switch {1=>"bronze",2=>"silver",4=>"platinum",_=>"trophy"};
        bool UnseenAwards=>s.awards.unseen.Count!=0;

        void StartAwards()
        {
            awardQueue.Clear();
            toastIndex=-1;
            toastLeft=0;
            awardGroup=0;
            // The constructor has already credited the old save without playing
            // a burst of sounds or notifications. Only live unlocks get a toast.
            g.earned=id=>{
                // The wallet already has a full celebration. Keep the medal
                // unread in the album without a second chime after closing it.
                if(id!="wallet"||panel!="victory")awardQueue.Enqueue(id);
                saveAt=s.time;
            };
        }

        void OpenAwards(int index=-1)
        {
            g.RefreshAchievements();
            if(index<0&&UnseenAwards)index=Achievement.Index(s.awards.unseen[0]);
            if(index<0)index=Achievement.Index(s.awards.pinned);
            if(index>=0)awardGroup=index/Achievement.PerGroup;
            ReadAwards();
            Show("achievements"); // Saves the read state together with any new awards.
        }
        bool GroupHasNews(int group)
        {
            for(int i=group*Achievement.PerGroup;i<(group+1)*Achievement.PerGroup;i++)
                if(s.awards.unseen.Contains(Achievement.All[i].id))return true;
            return false;
        }
        bool ReadAwards()
        {
            bool changed=false;
            for(int i=awardGroup*Achievement.PerGroup;i<(awardGroup+1)*Achievement.PerGroup;i++)
                changed|=s.awards.unseen.Remove(Achievement.All[i].id);
            if(toastIndex>=0&&toastIndex/Achievement.PerGroup==awardGroup)toastIndex=-1;
            return changed;
        }

        void TickAwards(float dt)
        {
            if(panel!=""||pocketOpen||view.ShowingDelivery)return;
            if(toastIndex>=0)
            {
                toastLeft-=dt;
                if(toastLeft>0)return;
                toastIndex=-1;
            }
            while(awardQueue.Count>0)
            {
                var id=awardQueue.Dequeue();
                if(!s.awards.unseen.Contains(id))continue;
                toastIndex=Achievement.Index(id);
                toastLeft=ToastDuration;
                sounds.Play("award");
                break;
            }
        }

        Rect AwardArea(bool toast)
        {
            float w=toast?294:274, h=toast?55:41;
            float y=Slim?(compact?101:53):87;
            if(toast)y+=8*(1-SmoothStep(0,1,(ToastDuration-toastLeft)/.2f));
            return new Rect(Round((W-w)*.5f),y,w,h);
        }
        bool AwardCovers(Rect marker)
        {
            if(pocketOpen||view.ShowingDelivery)return false;
            if(rankTime>0)return marker.Overlaps(new Rect(W/2-180,AwardArea(true).y,360,65));
            if(toastIndex>=0)return marker.Overlaps(AwardArea(true));
            return !string.IsNullOrEmpty(s.awards.pinned)&&Time.unscaledTime>=noticeUntil
                &&Time.unscaledTime>=toolNameUntil&&marker.Overlaps(AwardArea(false));
        }

        // Occupy the usual hint slot only. Nothing blocks movement or work.
        bool AwardChip(bool toast)
        {
            if(view.ShowingDelivery||pocketOpen)return false;
            int index=toast?toastIndex:Achievement.Index(s.awards.pinned);
            if(index<0||!toast&&(Time.unscaledTime<noticeUntil||Time.unscaledTime<toolNameUntil||tipTime>0))return false;
            var a=Achievement.All[index];
            var r=AwardArea(toast);
            float w=r.width,h=r.height;
            var chip=new Rect(r.x,r.y+2,w,h-4);
            Card(chip,Panel,13);
            if(toast)
            {
                float d=35+Sin(Clamp01((ToastDuration-toastLeft)/.42f)*PI)*7;
                Icon("medal",r.x+28-d/2,r.center.y-d/2,d);
                Glints(new Vector2(r.x+28,r.center.y),21,(ToastDuration-toastLeft)/.81f,Gold);
                Text(new Rect(r.x+53,r.y+4,w-64,20),"Достижение открыто",14,Gold);
                Text(new Rect(r.x+53,r.y+21,w-89,25),a.title,16,Cream,true);
                Icon("arrow",r.xMax-31,r.center.y-10,20);
                Box(new Rect(r.x+14,chip.yMax-3,(w-28)*Clamp01(toastLeft/ToastDuration),3),Gold,1.5f);
            }
            else
            {
                Icon(a.icon,r.x+9,r.center.y-12,24);
                int n=a.Progress(g);
                Text(new Rect(r.x+40,r.y,w-111,h),a.title,14,Cream,true);
                Text(new Rect(r.xMax-70,r.y,59,h),n+"/"+a.target,13,Mint,true,TextAnchor.MiddleRight);
                Box(new Rect(r.x+12,chip.yMax-4,w-24,3),Edge,2);
                if(n>0)Box(new Rect(r.x+12,chip.yMax-4,(w-24)*n/a.target,3),Mint,2);
            }
            if(Hit(r))OpenAwards(index);
            return true;
        }

        void TrophyProgress(Rect r)
        {
            int tier=g.CupTier,count=g.AwardCount;
            int total=Achievement.All.Length;
            bool top=tier==Achievement.Tiers.Length-1;
            int next=top?total:Achievement.Thresholds[tier+1];
            bool small=r.width<265;
            float d=small?37:48;
            Box(r,Rgb(0x203b40),12);
            Icon(TrophyIcon,r.x+9,r.center.y-d/2-3,d,tier==0?.6f:1);
            string title=tier==0?"Первый кубок":Achievement.Tiers[tier];
            string caption=top?"Все цели закрыты":Achievement.Tiers[tier+1]+" · "+count+"/"+next;
            float x=r.x+d+18,w=r.xMax-x-5;
            Color medal=tier switch { 1=>Rgb(0xffb07d),2=>Rgb(0xd8e7ff),4=>Mint,_=>Gold };
            Text(new Rect(x,r.y+3,w,26),title,small?14:18,medal,true);
            Text(new Rect(x,r.y+26,w,22),caption,small?13:15,Cream);
            Box(new Rect(r.x+12,r.yMax-11,r.width-24,5),Edge,3);
            if(count>0)Box(new Rect(r.x+12,r.yMax-11,(r.width-24)*count/next,5),Gold,3);
            if(!small&&tier>0)
            {
                string line=compact?"На крыше вагончика":"Кубок на крыше вагончика";
                Text(new Rect(r.xMax-228,r.y+8,213,35),line,compact?13:15,Faint,false,TextAnchor.MiddleRight);
            }
        }

        void AwardRow(Rect r,Achievement a)
        {
            bool done=g.Earned(a.id),pinned=s.awards.pinned==a.id;
            int progress=done?a.target:a.Progress(g);
            bool tiny=r.width<410;
            if(pinned)Box(r,Gold,12);
            Box(pinned?Inset(r,2):r,done?Rgb(0x154b48):pinned?Rgb(0x434131):Rgb(0x20393e),11);
            float d=tiny?40:45;
            var badge=new Rect(r.x+9,r.center.y-d/2,d,d);
            Box(badge,done?Rgb(0x0b3434):Ink,10);
            Icon(a.icon,badge.x+4,badge.y+4,d-8,done||pinned?1:.71f);
            float x=badge.xMax+10;
            float space=r.xMax-x-10;
            Text(new Rect(x,r.y+4,space-65,25),a.title,tiny?15:17,done?Mint:Cream,true);
            Text(new Rect(x,r.y+27,space-12,23),a.task,tiny?14:15,done?Cream:Faint);
            if(done)
            {
                Box(new Rect(r.xMax-35,r.y+9,24,24),Green,12);
                Icon("check",r.xMax-32,r.y+12,18);
            }
            else
            {
                string amount=progress+"/"+a.target;
                Text(new Rect(r.xMax-80,r.y+5,67,24),amount,13,pinned?Gold:Cream,true,TextAnchor.MiddleRight);
                if(Hit(r))
                {
                    g.PinAward(a.id);
                    sounds.Play("click");
                    Save();
                }
            }
            float track=space-4;
            Box(new Rect(x,r.yMax-12,track,5),Edge,3);
            if(progress>0)Box(new Rect(x,r.yMax-12,track*progress/a.target,5),done?Mint:Gold,3);
        }

        void AwardPanel()
        {
            bool wide=WideAwards;
            float w=Min(W-22,wide?750:582),h=wide?376:596;
            var card=new Rect((W-w)/2,(H-h)/2,w,h);
            Box(new Rect(0,0,W,H),Rgb(0x071619,163),0);
            Card(card,Panel,20);
            float x=card.x+15, y=card.y,inner=w-30;
            Icon(g.AwardCount==Achievement.All.Length?"laurel":"medal",x,y+13,32);
            Text(new Rect(x+41,y+6,inner-125,45),"Достижения",compact?22:25,Cream,true);
            Text(new Rect(card.xMax-138,y+8,75,42),g.AwardCount+" / "+Achievement.All.Length,16,Gold,true,TextAnchor.MiddleRight);
            if(Button(new Rect(card.xMax-54,y+8,44,44),"","close")){Show("");return;}
            float rail=wide?210:inner;
            TrophyProgress(new Rect(x,y+60,rail,wide?64:71));
            float tabW=(inner-15)/4;
            for(int i=0;i<Achievement.Groups.Length;i++)
            {
                Rect tab=wide?new Rect(x,y+132+i*51,rail,45):new Rect(x+i*(tabW+5),y+141,tabW,44);
                string label=Achievement.Groups[i];
                if(wide)
                {
                    int n=0;
                    for(int j=0;j<Achievement.PerGroup;j++)if(g.Earned(Achievement.All[i*Achievement.PerGroup+j].id))n++;
                    label+="     "+n+"/"+Achievement.PerGroup;
                }
                if(Button(tab,label,null,i==awardGroup,true,compact?13:16))
                {
                    awardGroup=i;
                    if(ReadAwards())Save();
                }
                if(GroupHasNews(i))Box(new Rect(tab.xMax-10,tab.y+2,8,8),Gold,4);
            }
            for(int i=0;i<Achievement.PerGroup;i++)
            {
                int index=awardGroup*Achievement.PerGroup+i;
                var row=wide?new Rect(x+rail+11,y+60+i*70,inner-rail-11,65):new Rect(x,y+195+i*86,inner,79);
                AwardRow(row,Achievement.All[index]);
            }
            int pin=Achievement.Index(s.awards.pinned);
            var footer=new Rect(x,card.yMax-(wide?39:58),inner,wide?37:49);
            if(pin>=0)
            {
                Box(Inset(footer,2),Tile,9);
                Text(new Rect(x+12,footer.y,inner-105,footer.height),"Цель · "+Achievement.All[pin].title,14,Gold,true);
                Text(new Rect(footer.xMax-83,footer.y,68,footer.height),"Снять",14,Cream,true,TextAnchor.MiddleRight);
                if(Hit(footer)){g.PinAward(s.awards.pinned);sounds.Play("click");Save();}
            }
            else Center(footer,g.AwardCount==Achievement.All.Length?"Платиновый кубок на крыше вагончика":
                "Нажми на цель, чтобы закрепить её в игре",compact?14:16,Faint,false);
        }
    }
}
