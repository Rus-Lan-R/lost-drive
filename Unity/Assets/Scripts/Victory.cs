using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        Texture cheer;
        Texture2D rays,contactShadow,twinkle;
        float victoryTime;
        static readonly Color[] paper={Rgb(0xffc444),Rgb(0x66f5c4),Rgb(0xfff9e8),Rgb(0xff7859),Rgb(0x61cbff),Rgb(0xffaa30)};
        static readonly string[][] CheersByLanguage={
            new[]{"У","Р","А","А","А","!"},new[]{"H","O","O","R","A","Y","!"},
            new[]{"太","棒","了","！"},new[]{"वा","ह","!"}
        };

        // The computer has already read and credited the disk. A replay is
        // just another view of the same win, including for pre-animation saves.
        void Celebrate(bool replay)
        {
            Show("victory");
            if(replay)sounds.Play("win");
            victoryTime=0;
            noticeUntil=receiptUntil=0;
            cheer=view.CheerPortrait(0);
        }

        void VictoryFrame()
        {
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))
            {
                FinishCheer();
                return;
            }
            victoryTime+=Min(Time.unscaledDeltaTime,.08f);
            cheer=view.CheerPortrait(victoryTime);
        }

        void FinishCheer()
        {
            suppressWork=true;
            Show("");
            if(g.NextPlot>=0)Notify(g.OriginalComplete?Game.ExpandHint:Game.FinishMapHint,null,null);
        }

        // Tiny procedural sprites shared across replays. The star is also
        // used for discoveries, so it can be loaded without the victory view.
        static Texture2D SpriteMask(string name,int size,System.Func<float,float,Color> sample)
        {
            var pixels=new Color32[size*size];
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
                pixels[j*size+i]=sample((i+.5f)*2/size-1,(j+.5f)*2/size-1);
            var sprite=new Texture2D(size,size,TextureFormat.RGBA32,false){name=name,wrapMode=TextureWrapMode.Clamp};
            sprite.SetPixels32(pixels);
            sprite.Apply(false,true);
            return sprite;
        }

        Texture2D Sunburst()
        {
            if(!rays)rays=SpriteMask("Victory rays",256,(x,y)=>{
                float r=Sqrt(x*x+y*y);
                if(r>=1)return Color.clear;
                float beam=SmoothStep(0,1,InverseLerp(-.28f,.28f,Cos(Atan2(y,x)*16)));
                float falloff=1-SmoothStep(0,1,r);
                var c=Color.Lerp(Rgb(0x12b9a9),Rgb(0xffbf38),1-SmoothStep(0,1,InverseLerp(.14f,.52f,r)));
                c.a=falloff*(.32f+beam*.30f)+.37f*falloff*falloff;
                return c;
            });
            return rays;
        }

        static Rect Centred(float x,float y,float w,float h)=>new Rect(x-w*.5f,y-h*.5f,w,h);

        void Cheers(float cx,float cy,float size,float time)
        {
            // Individual letters follow a shallow arch and settle in one wave.
            var cheerLetters=CheersByLanguage[language];
            if(language==1)size*=.86f;
            float start=cx-size*((cheerLetters.Length-1)*.379f-.105f);
            for(int i=0;i<cheerLetters.Length;i++)
            {
                float k=Clamp01((time-.035f*i)/.34f),curve=(i-(cheerLetters.Length-1)*.45f)/2.5f;
                float bounce=Sin(k*PI);
                float x=start+size*(i*.758f-(i==cheerLetters.Length-1?.21f:0));
                float y=cy+size*(.17f*curve*curve+.28f*(1-k)-.13f*bounce);
                int font=RoundToInt(size*(.66f+.34f*k+.22f*bounce));
                var m=GUI.matrix;
                GUIUtility.RotateAroundPivot(curve*(9+6*bounce),new Vector2(x,y));
                var r=Centred(x,y+size*.095f,size*1.3f,size*1.55f);
                string letter=language==3?phrases.Shape(cheerLetters[i]):cheerLetters[i];
                Center(r,letter,font,Ink);
                r.y-=size*.046f;
                Center(r,letter,font,Rgb(0xdc7924));
                r.y-=size*.049f;
                Center(r,letter,font,Color.Lerp(Rgb(0xffdf68),Cream,bounce));
                GUI.matrix=m;
            }
        }

        void Confetti(float cx,float cy,float size,float time)
        {
            if(time<.17f||time>2.7f)return;
            // Two short sprays with fixed seeds. No particle objects or calls
            // to the world RNG, even when the same scene is replayed.
            for(int i=0;i<64;i++)
            {
                float u=Repeat(i*.618034f,1),v=Repeat(i*.414214f,1);
                float t=time-.17f-.27f*u-(i>=42?.72f:0);
                if(t<0)continue;
                float fade=Clamp01((1.62f-.22f*u-t)*3);
                if(fade<=0)continue;
                float side=(i&1)==0?-1:1;
                float x=cx+side*size*(.13f+(.3f+v*.96f)*(1-Exp(-1.65f*t))+.045f*Sin(8*t+i));
                float y=cy+size*(.26f+1.42f*t*t-(1.40f+u*1.21f)*t);
                float d=size*(.019f+.013f*v);
                var c=paper[i%paper.Length];c.a=fade;
                var m=GUI.matrix;
                GUIUtility.RotateAroundPivot(i*83+t*side*(215+278*v),new Vector2(x,y));
                Box(Centred(x,y,d,d*(.10f+.4f*Abs(Cos(i+t*8)))),c,1);
                GUI.matrix=m;
            }
        }

        void VictoryArt(float cx,float cy,float d,float t)
        {
            var m=GUI.matrix;
            float zoom=SmoothStep(.87f,1,Clamp01(t/.52f));
            GUIUtility.RotateAroundPivot(16*Min(t,2.6f)-3*Pow(Min(t,2.6f),2),new Vector2(cx,cy));
            GUI.DrawTexture(Centred(cx,cy,2.58f*d*zoom,2.58f*d*zoom),Sunburst());
            GUI.matrix=m;

            Confetti(cx,cy,d,t);
            for(int j=0;j<6;j++)
            {
                int i=j/2;
                float sign=j%2==0?-1:1;
                float p=Clamp01((t-.19f-j*.035f)/.64f);
                if(p==0)continue;
                float end=SmoothStep(0,1,p);
                float x=cx+sign*d*(.19f+end*(i==0?.30f:i==1?.273f:.32f));
                float y=cy+d*((i==0?.03f:i==1?-.30f:.274f)+.25f*(1-end)-.20f*Sin(p*PI)+.038f*sign);
                float coin=d*(i==0?.164f:i==1?.098f:.076f)*(.28f+.72f*end);
                GUIUtility.RotateAroundPivot(sign*(j*13+91*(1-end)),new Vector2(x,y));
                GUIUtility.ScaleAroundPivot(new Vector2(.09f+.91f*Abs(Cos(p*2*PI)),1),new Vector2(x,y));
                Icon("bitcoin",x-coin/2,y-coin/2,coin,end);
                GUI.matrix=m;
                float shine=Sin(PI*Clamp01((t-.68f-j*.155f)/.47f));
                Star(x-coin*.30f,y-coin*.35f,coin*(.14f+.17f*shine),Cream);
            }
            float foot=cy+d*.43f;
            if(!contactShadow)contactShadow=SpriteMask("Jump shadow",48,
                (x,y)=>new Color(.015f,.07f,.11f,.72f*(1-SmoothStep(0,1,x*x+y*y))));
            float airborne=Max(0,Max(1-Pow((t-.48f)/.3f,2),.6f*(1-Pow((t-1.16f)/.23f,2))));
            GUI.color=new Color(1,1,1,1-airborne*.48f);
            GUI.DrawTexture(Centred(cx,foot,d*(.55f+.09f*airborne),d*.08f),contactShadow);
            GUI.color=Color.white;
            if(cheer)GUI.DrawTexture(Centred(cx,cy,d,d),cheer);
            Star(cx-.31f*d,cy+.185f*d,.031f*d,Gold);
            Star(cx+.39f*d,cy+.23f*d,.026f*d,Mint);
            Star(cx-.54f*d,cy-.21f*d,.028f*d,Cream);
        }

        void Victory()
        {
            // A standing poster on desktop/portrait, a split view on short phones.
            bool wide=H<525;
            float t=victoryTime;
            float d=wide?Min(H*.92f,W*.439f):Min(414,(H-132)/1.36f,W*.80f);
            float x=wide?W*.71f:W/2;
            float start=wide?H/2-148:(H-1.36f*d-111)*.5f;
            float amountY=start+(wide?124:1.26f*d);
            float captionY=wide?start+178:amountY+.106f*d+9;
            float buttonY=wide?start+248:captionY+62;
            if(Paint)
            {
                Box(new Rect(0,0,W,H),Rgb(0x071820,215),0);
                VictoryArt(wide?W*.265f:x,wide?H*.48f:start+.70f*d,d,t);
                Cheers(x,start+(wide?39:.12f*d),wide?Min(70,W*.085f):d*.23f,t);
                float pulse=Sin(Clamp01((t-.31f)/.5f)*PI);
                int size=RoundToInt((wide?48:d*.142f)*(1+.09f*pulse));
                var amount=Centred(x,amountY+4,390,85);
                Center(amount,"8 000 BTC",size,Ink);
                amount.y-=4;
                Center(amount,"8 000 BTC",size,Gold);
                Center(Centred(x,captionY,400,36),"Тот самый диск! Кошелёк восстановлен.",W<500||wide?17:21,Cream,false);
            }
            var back=Centred(x,buttonY,wide?264:292,wide?51:56);
            bool hover=!mobile&&back.Contains(Event.current.mousePosition);
            Card(back,hover?Color.Lerp(Mint,Cream,.22f):Mint,16);
            Center(back,"Вернуться на свалку",wide?18:20,Ink);
            if(Hit(back)){sounds.Play("click");FinishCheer();}
        }
    }
}
