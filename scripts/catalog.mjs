import * as d from '../src/catalog.ts'
import {writeFileSync} from 'node:fs'
const cs=JSON.stringify
const pos=({x,z})=>'new Pos('+x+'f,'+z+'f)'
const arr=(data,make)=>data.map(x=>'    '+make(x)).join(',\n')
const tuple = a=>'('+a.map(v=>cs(v)).join(', ')+')'
writeFileSync('Unity/Assets/Scripts/Catalog.cs',`// Generated from the art and gameplay kit by scripts/catalog.mjs
using System.Collections.Generic;
using System.Globalization;
namespace LostDrive {
public static class Catalog {
  public static readonly Pos trailer=${pos(d.trailer)},bed=${pos(d.bed)};
  public static readonly Pos pc=${pos(d.pc)},bin=${pos(d.bin)},gate=${pos(d.gate)};
  public static readonly Pos[] pads={${d.pads.map(pos).join(',')}};
  public static readonly string[] padNames={${d.pads.map(p=>cs(p.name))}};
  public static readonly string[] tools={${d.tools.map(v=>cs(v))}};
  public static readonly string[] tabs={${d.tabs.map(v=>cs(v))}};
  public static readonly Dictionary<string,Pos> spots=new Dictionary<string,Pos>{
${arr(Object.entries(d.spots),([id,p])=>'{' +cs(id)+','+pos(p)+'}')}
  };
  public static readonly Dictionary<string,(string name,float radius,int weight,int price)> sizes=new Dictionary<string,(string,float,int,int)>{
${arr(Object.entries(d.sizes),([id,[name,r,w,p]])=>'{' +cs(id)+',('+cs(name)+','+r+'f,'+w+','+p+')}' )}
  };
  public static readonly (string id,int tab,string name,string desc,int price,string req)[] upgrades={
${arr(d.upgrades,a=>tuple(a.length===5?[...a,'']:a))}
  };
  public static readonly Dictionary<string,(string id,int tab,string name,string desc,int price,string req)> gear = new Dictionary<string,(string,int,string,string,int,string)>();
  static Catalog(){foreach (var u in upgrades)gear.Add(u.id,u);}
  public static readonly (string name,int fee,float size,string desc,string[] types,string req)[] cargo={
${arr(d.cargo,v=>'('+cs(v.name)+','+v.fee+','+v.size+'f,'+cs(v.desc)+',new string[]{'+v.types.map(a=>cs(a))+'},'+cs(v.req)+')')}
  };
  public static readonly (string title,string text,int gain)[] files={
${arr(d.files,tuple)}
  };
  public static readonly (string id,string name,int price)[] goods={
${arr(Object.entries(d.goods),([k,v])=>tuple([k,...v]))}
  };
  public static string Cash(int n)=>"$"+n.ToString("N0",CultureInfo.InvariantCulture).Replace(',', ' ');
  public static string ToolName(string id)=>id=="shovel"?"Лопата":gear[id].name;
  public static bool Vehicle(string id)=>id=="loader"||id=="crane"||id=="excavator";
  public static bool Heavy(string kind)=>sizes[kind].weight>=3;
}
}
`)
