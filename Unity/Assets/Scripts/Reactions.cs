using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        // Short, local cues only. Neither the world seed nor the input hit areas
        // depend on motion. Do not queue up every item pulled in by a magnet.
        string findIcon,highlightId;
        Vector3 findPosition;
        float findTime,cashTime,highlightTime,mealTime;
        int mealIndex;

        void ResetReactions()
        {
            findIcon=highlightId=null;
            findTime=cashTime=highlightTime=mealTime=-10;
        }

        void React(string cue,Pos at)
        {
            if(cue=="cash"&&at==p)cashTime=s.time;
            if(cue!="find"||at==null||Pos.Dist(p,at)>10)return;
            string icon=at is Piece item?item.kind switch {
                "disk"=>"disk","clue"=>"photo","box"=>"rare","bag"=>"rare",_=>null
            }:"rare";
            if(icon==null||s.time-findTime<(icon=="rare"?1.55f:.60f))return;
            findTime=s.time;
            findIcon=icon;
            findPosition=at.At(g.ground.Get(at.x,at.z)+1.65f);
        }

        void Star(float x,float y,float radius,Color c)
        {
            if(!Paint||radius<.7f)return;
            if(!twinkle)twinkle=SpriteMask("Glint",48,(u,v)=>{
                float edge=Sqrt(Abs(u))+Sqrt(Abs(v));
                return new Color(1,1,1,1-SmoothStep(0,1,InverseLerp(1.02f,1.17f,edge)));
            });
            GUI.DrawTexture(Centred(x,y,radius*1.7f,radius*2.2f),twinkle,ScaleMode.StretchToFill,true,0,c,0,0);
        }

        void Glints(Vector2 center,float radius,float age,Color tint)
        {
            if(!Paint||age<=0||age>=1)return;
            for(int i=0;i<5;i++)
            {
                float p=Clamp01((age-i*.053f)*1.3f);
                float a=PI*(.20f+.40f*i)+p*.21f;
                float r=radius*(.61f+.71f*(1-(1-p)*(1-p)));
                Star(center.x+Cos(a)*r,center.y+Sin(a)*r,Sin(p*PI)*(i%2==0?6:4),i%2==0?tint:Cream);
            }
        }

        void YardReaction()
        {
            if(pocketOpen)return;
            float age=s.time-findTime;
            if(findIcon!=null&&age>=0&&age<1.15f)
            {
                var spot=Project(findPosition);
                spot.y-=32+38*SmoothStep(0,1,age/1.15f);
                if(spot.x>10&&spot.x<W-10&&spot.y>65&&spot.y<H-68)
                {
                    float k=Clamp01((1.15f-age)*3.7f);
                    float d=(32+7*Sin(PI*Clamp01(age/.36f)))*SmoothStep(.48f,1,age/.16f);
                    Icon(findIcon,spot.x-d/2,spot.y-d/2,d,k);
                    Glints(spot,29,age,Gold);
                }
            }
            // Only a personal sale gets the little arc. Automated receipts
            // continue quietly even on a very busy line.
            float sale=s.time-cashTime;
            if(sale>=0&&sale<.9f)
            {
                var q=Project(bin.At(g.ground.Get(bin.x,bin.z)+1.45f));
                for(int j=-1;j<=1;j++)
                {
                    float t=Clamp01((sale-Abs(j)*.11f)/.76f);
                    float d=17*Sin(t*PI);
                    float x=q.x+48*j*t,y=q.y-19-4*t*(1-t)*(65-Abs(j)*18);
                    if(d>1)Icon("cash",x-d/2,y-d/2,d);
                }
            }
        }

        void Highlight(string id)
        {
            highlightId=id;
            highlightTime=Time.unscaledTime;
        }

        void RewardArt(string id,Rect stage,float zoom=1)
        {
            float age=id==highlightId?(Time.unscaledTime-highlightTime)/.64f:1;
            ProductArt(id,stage,zoom*(1+.08f*Sin(PI*Clamp01(age*1.65f))));
            Glints(stage.center,Min(stage.width,stage.height)*.42f,age,Mint);
        }

        void MealIcon(string id,int index,float x,float y,float size)
        {
            float age=mealIndex==index?(Time.unscaledTime-mealTime)/.68f:1;
            float hop=Sin(Clamp01(age*1.5f)*PI);
            Icon(id,x,y-hop*4,size);
            Glints(new Vector2(x+size/2,y+size/2),size*.62f,age,Mint);
        }

        bool EatMeal(int index)
        {
            if(!g.Eat(index))return false;
            mealTime=Time.unscaledTime;
            mealIndex=index;
            Save();
            return true;
        }

        void FileResult()
        {
            var file=files[fileIndex];
            float elapsed=Time.unscaledTime-fileOpened;
            bool narrow=width<466;
            var stage=Row(0,narrow?214:130);
            PcFrame(stage,PcPaper,true);
            float artW=narrow?116:142;
            var art=Row(narrow?3:11,106,narrow?(width-artW)/2:5,artW);
            if(Paint)FileGag(art,fileIndex,elapsed);
            float x=narrow?11:artW+12,w=width-x-11,y=narrow?109:9;
            var align=narrow?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            Text(Row(y,31,x,w),file.title,FitTitle(file.title,w,narrow?16:20),PcBlue,true,align);
            Text(Row(y+30,narrow?68:78,x,w),file.text,narrow?16:18,PcInk,false,align,true);
            float line=stage.height+8;
            Text(Row(line,43,5,width-127),"За восстановление",16,PcInk);
            float bump=Sin(Clamp01((elapsed-.24f)/.4f)*PI);
            Text(Row(line,43,width-120,112),"+"+Cash(fileGain),RoundToInt(22+3*bump),PcGreen,true,TextAnchor.MiddleRight);
            Glints(new Vector2(left+width-40,top+line+22),25,(elapsed-.21f)/.65f,Gold);
            if(PcButton(Row(line+52,46),g.pending?"Следующий диск":"Готово","Enter"))
                Show(g.pending?"computer":"");
        }
    }
}
