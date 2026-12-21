using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        static readonly Color PcFace=Rgb(0xd9d6cb), PcShadow=Rgb(0x88877f), PcDark=Rgb(0x353742),
            PcLight=Rgb(0xfffef4), PcInk=Rgb(0x141929), PcPaper=Rgb(0xfffef9), PcBlue=Rgb(0x0b3489),
            PcDim=Rgb(0x52586b), PcMark=Rgb(0xd5e4ff), PcGreen=Rgb(0x00643e), PcRed=Rgb(0xa03516);
        Texture2D pcTitle,pcFloppy,pcFolder,pcMonitor;

        // Hand-pixelled icons, shared by the desktop and its child windows.
        static Texture2D PcPixels(params string[] rows)
        {
            int w=rows[0].Length,h=rows.Length;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<rows[y].Length;x++)
                pixels[(h-1-y)*w+x]=rows[y][x] switch {
                    '#'=>Rgb(0x202439),'b'=>Rgb(0x2f5aa2),'B'=>Rgb(0x6e9ee5),
                    'w'=>Rgb(0xfffae5),'s'=>Rgb(0xb0a78d),'S'=>Rgb(0x817965),'c'=>Rgb(0xe4d9bd),
                    'o'=>Rgb(0xc17723),'y'=>Rgb(0xffcd53),'Y'=>Rgb(0xffef92),
                    'g'=>Rgb(0x123d3c),'G'=>Rgb(0x7aff9f),'t'=>Rgb(0x1b544c),
                    _=>new Color32(0,0,0,0)
                };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        void PcArt()
        {
            if(pcTitle)return;
            pcTitle=new Texture2D(2,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            pcTitle.SetPixels(new Color[]{Rgb(0x081771),Rgb(0x4388bd)});
            pcTitle.Apply(false,true);
            pcFloppy=PcPixels(
                ".##########.","#Bwwwwwwwbb#","#Bswwwwwwbb#","#Bsssssssbb#",
                "#Bwwwwwwwbb#","#Bbbbbbbbbb#","#Bb######bb#","#Bb#cccc#bb#",
                "#Bb#cc#c#bb#","#bb#cc#c#bb#","#bb#ssss#bb#","############");
            pcFolder=PcPixels(
                ".#####........","#YYYYY########","#yooooooooooo#","#yowwwwwwwwww#",
                "#Y############","#YYYYYYYYYYYY#","#Yyyyyyyyyyyo#","#Yyyyyyyyyyyo#",
                "#Yyyyyyyyyyyo#","#oooooooooooo#","##############");
            pcMonitor=PcPixels(
                "........#######################.............",
                ".......#wwwwwwwwwwwwwwwwwwwwwcs#............",
                ".......#wcccccccccccccccccccccs#............",
                ".......#wcSSSSSSSSSSSSSSSSSSwcs#............",
                ".......#wcS################swcs#............",
                ".......#wcS#ttgggggggggggg#swcs#............",
                ".......#wcS#tggggggggggggg#swcs#............",
                ".......#wcS#gggGGggggGGggg#swcs#............",
                ".......#wcS#gggGGggggGGggg#swcs#............",
                ".......#wcS#gggggggggggggg#swcs#............",
                ".......#wcS#ggGggggggggGgg#swcs#............",
                ".......#wcS#gggGggggggGggg#swcs#............",
                ".......#wcS#ggggGGGGGGgggg#swcs#............",
                ".......#wcS#gggggggggggggg#swcs#............",
                ".......#wcS################swcs#............",
                ".......#wcwwwwwwwwwwwwwwwwwwwcs#............",
                ".......#wcccccccccccccccccccccs#............",
                ".......#wcsSSSccccccccc#G#cSScs#............",
                ".......#cssssssssssssssssssssss#............",
                "........########SSSSSSSS#######.............",
                "..............#ssccccccss#..................",
                ".....#############################..........",
                "....#wwwwwwwwwwwwwwwwwwwwwwwwwwwcs#.........",
                "....#wc##c##c##cccccSSSSSSSSSScccs#..####...",
                "....#wc##c##c##ccccc##########cccs#.#sscc#..",
                "....#wcccccccccccccccccccccGyccccs#.#cwwc#..",
                "....#cssssssssssssssssssssssssssss#.#cscc#..",
                ".....#############################...####...",
                "...#wwwwwwwwwwwwwwwwwwwwwwwww#..............",
                "..#cScScScScScScScScScScScScSc#....####.....",
                ".#cScScScccccccccccccScScScScSc#..#cwwc#....",
                ".#sssssssssssssssssssssssssssss#..#ssss#....",
                "..#############################....####.....");
        }

        void DisposeComputer()
        {
            if(pcTitle)Destroy(pcTitle);
            if(pcFloppy)Destroy(pcFloppy);
            if(pcFolder)Destroy(pcFolder);
            if(pcMonitor)Destroy(pcMonitor);
        }

        void PcFrame(Rect r,Color fill,bool sunken=false)
        {
            if(!Paint)return;
            Box(r,sunken?PcLight:PcDark,0);
            Box(new Rect(r.x,r.y,r.width-1,r.height-1),sunken?PcShadow:PcLight,0);
            Box(Inset(r,1),sunken?PcFace:PcShadow,0);
            Box(new Rect(r.x+1,r.y+1,r.width-3,r.height-3),sunken?PcDark:PcFace,0);
            Box(Inset(r,2),fill,0);
        }

        bool PcButton(Rect r,string caption,string key=null,bool enabled=true,bool active=false)
        {
            bool over=enabled&&!mobile&&r.Contains(Event.current.mousePosition);
            PcFrame(r,active?PcMark:over?PcLight:PcFace,active||over&&Input.GetMouseButton(0));
            var ink=enabled?PcInk:PcDim;
            if(key!=null && r.height>=44 && r.width<148)
            {
                Center(new Rect(r.x,r.y+2,r.width,17),key,12,enabled?PcBlue:PcDim);
                Center(new Rect(r.x+3,r.y+19,r.width-6,r.height-21),caption,FitTitle(caption,r.width-6,14),ink,false);
            }
            else if(key!=null)
            {
                float kw=key.Length>3?48:key.Length>2?36:29;
                Text(new Rect(r.x+6,r.y,kw,r.height),key,13,enabled?PcBlue:PcDim,true);
                var text=new Rect(r.x+kw+4,r.y,r.width-kw-10,r.height);
                Center(text,caption,FitTitle(caption,text.width,15),ink,false);
            }
            else Center(Inset(r,3),caption,FitTitle(caption,r.width-8,17),ink,false);
            if(!Hit(r)||!enabled)return false;
            sounds.Play("click");
            return true;
        }

        bool PcWindow(Rect window,string title)
        {
            var bar=new Rect(window.x+4,window.y+4,window.width-8,32);
            if(Paint)
            {
                PcArt();
                Box(new Rect(window.x+6,window.y+7,window.width,window.height),Rgb(0x0c101d,130),0);
                PcFrame(window,PcFace);
                GUI.DrawTexture(bar,pcTitle);
                GUI.DrawTexture(new Rect(bar.x+6,bar.y+4,24,24),pcFloppy);
                var titleRect=new Rect(bar.x+38,bar.y,bar.width-80,bar.height);
                Text(titleRect,title,FitTitle(title,titleRect.width,17),Color.white,true);
            }
            return PcButton(new Rect(bar.xMax-33,bar.y+2,31,28),"×");
        }
    }
}
