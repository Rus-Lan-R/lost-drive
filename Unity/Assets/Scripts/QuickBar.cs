using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        // The same geometry handles paint, mouse hit testing and secondary touches.
        bool Slim=>mobile||W<960;
        int ToolCount
        {
            get
            {
                int n=1;
                for(int i=1;i<tools.Length;i++)if(g.Has(tools[i]))n++;
                return n;
            }
        }
        float SlotSize=>Slim?(compact?Min(48,(W-20)/8):50):Min(56,(W-570)/ToolCount);
        Rect QuickBar
        {
            get
            {
                float d=SlotSize,w=d*(ToolCount+(Slim?1:0));
                return new Rect(Slim?Round((W-w)/2):18,H-d-(Slim?10:21),w,d);
            }
        }
        Vector2 StickCenter=>compact?new Vector2(59,H-122):new Vector2(62,H-69);
        Rect WorkArea=>compact?new Rect(W-98,H-161,78,78):new Rect(W-101,H-108,78,78);
        float toolNameUntil;
        bool suppressWork;

        // Map the visible slot to the stable key number, skipping unowned items.
        int ToolAt(Vector2 point)
        {
            Rect r=QuickBar;
            if(!r.Contains(point))return -1;
            int slot=FloorToInt((point.x-r.x)/SlotSize);
            for(int i=0;i<tools.Length;i++)
                if((i==0||g.Has(tools[i]))&&slot--==0)return i;
            return -1;
        }
        void QuickEquip(int index)
        {
            string id=tools[index];
            pocketOpen=false;
            toolNameUntil=Time.unscaledTime+1.2f;
            if(Vehicle(id)&&g.LevelOf(id)<=0&&s.power.fuel<=0){OpenPower(2);return;}
            if(s.tool==id){ExplainTool(id);return;}
            // Do not reset the moving thumb or drop the same held object twice.
            actionId=-1;
            working=false;
            blockPointer=true;
            suppressWork=Input.GetKey(KeyCode.Space);
            aim=null;
            view.hovered=g.focus=null;
            g.Equip(id);
            if(s.tool==id)ExplainTool(id);
            saveAt=Min(saveAt,s.time+.7f);
        }

        void DrawQuickBar()
        {
            var area=QuickBar;
            float d=SlotSize;
            int slot=0;
            string name=null;
            var rail=new Rect(area.x,area.y,ToolCount*d,d);
            Card(rail,Rgb(0x102529,238),14);
            if(Paint)controls.Add(area);
            for(int i=0;i<tools.Length;i++)
            {
                string id=tools[i];
                if(i>0&&!g.Has(id))continue;
                var r=new Rect(area.x+slot++*d,area.y,d,d);
                bool active=s.tool==id,hover=!mobile&&r.Contains(Event.current.mousePosition);
                var chip=new Rect(r.x+4,r.y+4,d-8,d-8);
                if(active)
                {
                    Box(chip,Gold,10);
                    Box(new Rect(chip.x+2,chip.y+2,chip.width-4,chip.height-4),Rgb(0x544326),8);
                }
                else Box(chip,hover?Edge:Tile,10);
                float size=Round(d*(Slim?.62f:.58f));
                Icon(id,r.center.x-size/2,r.center.y-size/2+(Slim?0:2),size);
                if(!Slim)
                {
                    Box(new Rect(r.x+2,r.y+1,16,16),active?Gold:Ink,6);
                    Center(new Rect(r.x+2,r.y+1,16,16),(i+1).ToString(),11,active?Ink:Cream);
                }
                if(hover)name=ToolName(id);
                if(Vehicle(id))
                {
                    float f=g.LevelOf(id)*.01f;
                    var bar=new Rect(chip.x+4,chip.yMax-5,chip.width-8,3);
                    Box(bar,Ink,1.5f);
                    bar.width*=f;
                    if(f>0)Box(bar,f<=.2f?Rose:Mint,1.5f);
                    if(hover)name+="  "+CeilToInt(f*100)+" л";
                }
                if(active&&!Vehicle(id)&&g.Level(id)>1)
                {
                    int n=g.Bonus(id);
                    for(int j=0;j<n;j++)Box(new Rect(r.center.x-3*n+1+j*6,r.yMax-9,4,3),Gold,1);
                }
            }
            if(Slim)
            {
                // Store stays separate from the selectable equipment.
                var store=new Rect(rail.xMax,area.y,d,d);
                var tile=new Rect(store.x+6,store.y+2,d-5,d-4);
                Card(tile,Panel,12);
                Icon("store",tile.center.x-15,tile.center.y-15,30);
                if(Hit(store)){category=0;Show("shop");return;}
            }
            if(Time.unscaledTime<toolNameUntil)name=ToolName(s.tool);
            if(name==null||!Paint||pocketOpen||compact&&Interaction()!="")return;
            float w=Clamp(32+name.Length*9,93,184);
            var tip=new Rect(Max(10,rail.center.x-w/2),rail.y-36,w,28);
            Box(tip,Panel,9);
            Center(tip,name,14,Cream);
        }

        void Sticks()
        {
            var center=stickId<0?StickCenter:start;
            float r=39;
            bool run=stickRun&&g.motion.running;
            Box(new Rect(center.x-r-2,center.y-r-2,2*r+4,2*r+4),run?Mint:Rgb(0xfff4da,68),r+2);
            Box(new Rect(center.x-r,center.y-r,2*r,2*r),Rgb(0x0d2023,163),r);
            center+=stick*(stickRun?30:25);
            Box(new Rect(center.x-17,center.y-17,34,34),Rgb(0xfff5d8,stickId<0?(byte)184:(byte)242),17);
            var at=WorkArea.center;
            Box(new Rect(at.x-33,at.y-30,66,66),Shadow,33);
            Box(new Rect(at.x-33,at.y-33,66,66),working?Mint:Rgb(0xfff4da,160),33);
            Box(new Rect(at.x-31,at.y-31,62,62),working?Green:Panel,31);
            Icon(s.tool,at.x-19,at.y-19,38);
        }
    }
}
