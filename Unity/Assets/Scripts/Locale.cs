using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    // The simulation, identifiers and saves stay language independent. Resolve the
    // display string at paint time, including notices that predate a language switch.
    public sealed class PhraseBook
    {
        readonly Dictionary<string,string> entries = new Dictionary<string,string>(StringComparer.Ordinal);
        readonly Dictionary<char,List<string>> byInitial = new Dictionary<char,List<string>>();
        readonly Dictionary<string,string> cache = new Dictionary<string,string>(StringComparer.Ordinal);
        readonly Dictionary<string,char> words = new Dictionary<string,char>(StringComparer.Ordinal);
        readonly StringBuilder buffer = new StringBuilder();
        readonly int column;
        public PhraseBook(int language,string table,string hindi)
        {
            column=language;
            if(column==3)
            {
                int code=0xe000;
                foreach(var word in hindi.Split('\n'))
                    if(word.Length>0) words.Add(word.TrimEnd('\r'),(char)code++);
            }
            if(column==0)return;
            foreach(var line in table.Split('\n'))
            {
                if(line.Length==0)continue;
                var cells=line.TrimEnd('\r').Split('\t');
                if(cells.Length!=4||cells[column].Length==0)throw new FormatException("Locale row: "+cells[0]);
                var key=cells[0];
                entries.Add(key,Shape(cells[column]));
                // The fixed map scale must not consume a numeric upgrade value.
                if(key=="10 м" || key==",5 м")continue;
                if(!byInitial.TryGetValue(key[0],out var list))byInitial[key[0]]=list=new List<string>();
                list.Add(key);
            }
            foreach(var list in byInitial.Values)list.Sort((a,b)=>b.Length.CompareTo(a.Length));
        }

        static bool Hindi(char c)=>(c>='\u0900'&&c<='\u0963')||(c>='\u0970'&&c<='\u097f');
        public string Shape(string value)
        {
            if(column!=3)return value;
            buffer.Clear();
            for(int i=0;i<value.Length;)
            {
                if(!Hindi(value[i])){buffer.Append(value[i++]);continue;}
                int start=i++;
                while(i<value.Length&&Hindi(value[i]))i++;
                buffer.Append(words[value.Substring(start,i-start)]);
            }
            return buffer.ToString();
        }

        static bool Cyrillic(char c)=>c>='\u0400'&&c<='\u04ff';
        public string Get(string value)
        {
            if(column==0||string.IsNullOrEmpty(value))return value;
            if(entries.TryGetValue(value,out var result)||cache.TryGetValue(value,out result))return result;
            // Composed HUD strings mix fixed phrases, counters, units, prices and keys.
            // Keep punctuation and numbers in place. Never replace a prefix of a word.
            buffer.Clear();
            for(int i=0;i<value.Length;)
            {
                char ch=value[i];
                int start=i;
                if(byInitial.TryGetValue(ch,out var options))
                {
                    foreach(var key in options)
                    {
                        int end=i+key.Length;
                        if(end>value.Length || (end<value.Length && Cyrillic(value[end]) && Cyrillic(key[key.Length-1])))continue;
                        if(string.CompareOrdinal(value,i,key,0,key.Length)!=0)continue;
                        buffer.Append(entries[key]);
                        i=end;
                        break;
                    }
                }
                if(start!=i)continue;
                if(ch==',' && i>0 && i+1<value.Length && char.IsDigit(value[i-1]) && char.IsDigit(value[i+1]))ch='.';
                if(ch=='»')ch='”';
                buffer.Append(ch);
                i++;
            }
            result=buffer.ToString();
            if(cache.Count>=512)cache.Clear();
            cache[value]=result;
            return result;
        }
    }

    public sealed partial class LostDriveApp
    {
        const string LanguageKey="lost-drive.lang";
        int language;
        PhraseBook phrases;
        Font originalBold,originalBody,han,hindiFont;
        readonly GUIContent measure=new GUIContent();
        string table,hindiWords;
        string[] languageNames;
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int LostDriveLocale(int existing);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void LostDriveSetLocale(int locale);
#endif
        void InitLanguage()
        {
            originalBold=bold; originalBody=body;
            han=Resources.Load<Font>("Fonts/YardHan");
            hindiFont=Resources.Load<Font>("Fonts/YardHindi");
            table=Resources.Load<TextAsset>("Locale").text;
            hindiWords=Resources.Load<TextAsset>("HindiWords").text;
            languageNames=new[]{"Русский","English","中文",new PhraseBook(3,"",hindiWords).Shape("हिन्दी")};
            int preferred=PlayerPrefs.GetInt(LanguageKey,-1);
#if !UNITY_ANDROID || UNITY_EDITOR
            // Legacy yards predate localization. Android starts with the device
            // language until the player picks one, even after the first autosave.
            if(preferred<0&&PlayerPrefs.HasKey(SaveKey))preferred=0;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            preferred=LostDriveLocale(preferred);
#else
            if(preferred<0)preferred=Application.systemLanguage switch {
                SystemLanguage.Russian=>0,SystemLanguage.Chinese=>2,SystemLanguage.ChineseSimplified=>2,
                SystemLanguage.ChineseTraditional=>2,SystemLanguage.Hindi=>3,_=>1
            };
#endif
            SetLanguage(Clamp(preferred,0,3),false);
        }
        void SetLanguage(int id,bool chosen)
        {
            language=id;
            phrases=new PhraseBook(id,table,hindiWords);
            bold=id==2?han:id==3?hindiFont:originalBold;
            body=id<2?originalBody:bold;
            yardMap?.SetPhrases(phrases);
            if(!chosen)return;
#if UNITY_WEBGL && !UNITY_EDITOR
            LostDriveSetLocale(id);
#endif
            PlayerPrefs.SetInt(LanguageKey,id);
            PlayerPrefs.Save();
        }
        void LanguageRow()
        {
            float gap=5,slot=(width-3*gap)/4;
            for(int i=0;i<4;i++)
            {
                var r=Row(0,39,i*(slot+gap),slot);
                bool on=i==language;
                Card(r,on?Gold:Tile,10);
                if(Paint)
                {
                    label.font=i==2?han:i==3?hindiFont:originalBold;
                    label.fontSize=compact?14:16;
                    label.normal.textColor=on?Ink:Cream;
                    label.wordWrap=false;
                    label.alignment=TextAnchor.MiddleCenter;
                    GUI.Label(r,languageNames[i],label);
                }
                if(Hit(r)&&!on){sounds.Play("click");SetLanguage(i,true);}
            }
        }
        void FitTranslation(Rect r,string text,int size,bool wrap)
        {
            if(language==0||r.width<1||r.height<1)return;
            measure.text=text;
            if(!wrap)
            {
                float w=label.CalcSize(measure).x;
                if(w>r.width)size=Min(size,Max(9,FloorToInt(size*r.width/w)));
                label.fontSize=size;
            }
            if(wrap||language>=2)
            {
                while(size>10 && label.CalcHeight(measure,r.width)>r.height+1)label.fontSize=--size;
            }
        }
    }
}
