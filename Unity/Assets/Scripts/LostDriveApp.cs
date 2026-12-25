using System;
using System.Collections.Generic;
using UnityEngine;
using static LostDrive.Catalog;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class LostDriveApp : MonoBehaviour
    {
        const string SaveKey="lost-drive.yard.v1";
        [Serializable] public class SaveFile
        {
            public State state;
            public float[] heights;
            public string checkpoint,parent;
        }
        string confirmedCheckpoint;
        static SaveFile ReadYard(string json)
        {
            var f=JsonUtility.FromJson<SaveFile>(json);
            if(f?.state?.player==null||!Ground.ValidSize(f.state,f.heights?.Length??0)||
                !Array.TrueForAll(f.heights,v=>v>=0 && v<1e10f)||f.state.inventory?.Length!=6)
                throw new Exception("Invalid yard data");
            return f;
        }
        Game g;
        State s=>g.s;
        Player p=>g.p;
        YardView view;
        YardMap yardMap;
        YardSound sounds;
        float saveAt;
        int lastStep;
        readonly Pos movement=new Pos();
        bool canWrite=true;
        string panel="",notice="";
        float noticeUntil;
        struct Floater {public Vector3 at; public string text; public float until;}
        readonly List<Floater> notes=new List<Floater>();
        readonly List<Rect> controls=new List<Rect>();
        bool mobile,dragging,working,blockPointer,stickRun;
        Vector2 start,stick,previous;
        int stickId=-1,actionId=-1,dragId=-1;
        Pos aim;
        int category,page;
        int fileIndex,fileGain;
        float fileOpened;
        Piece nearby;
        bool AtBin=>Pos.Dist(p,bin)<3.15f;
        bool AtComputer=>Pos.Dist(p,pc)<2.6f;
        bool AtTruck=>g.waiting&&Pos.Dist(p,gate)<3.7f;
        bool HasCargo=>g.weight>0||s.held!=0;
        int Fee(int i)=>Economy.DeliveryFee(s,i);
        int SaleValue=>g.value+g.PiecePrice(g.held);
        bool CanUnload=>HasCargo&&g.LoadingSection>=0;
        bool ShowItem=>!g.AtGrocer&&nearby!=null&&!g.AtBed&&!CanUnload&&!AtComputer&&!(AtBin&&HasCargo)&&!AtTruck&&g.held==null;
        bool HasBelt=>g.Has("conveyor");
#if UNITY_WEBGL && !UNITY_EDITOR
        const string BrowserWorld="browser-storage";
        bool browserStorage;
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int LostDriveStoreWorld(string key,string json);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern string LostDriveReadWorld(string key);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int LostDriveTouch();
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void LostDriveRecord(string yard,int sold,int level,int disks,int awards,int found,string json,int flush);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int LostDriveBoard(int open);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int LostDriveOfferAccount(int returning);
        bool boardOpen;
        void RecordYard(string json=null)
        {
            if(canWrite)LostDriveRecord(s.yardId,s.sold,g.PlayerLevel,s.checkedIds.Count,g.AwardCount,s.found?1:0,
                json??LocalYard(),panel=="pause"?1:0);
        }
        // Invoked by the WebGL shell after the server accepts this page's write.
        [UnityEngine.Scripting.Preserve]
        public void CloudSaved(string checkpoint)
        {
            confirmedCheckpoint=checkpoint;
        }
        [UnityEngine.Scripting.Preserve]
        public void LoadCloudYard(string json)
        {
            if(!boardOpen || !canWrite)return;
            string previous=LocalYard();
            string previousBase=confirmedCheckpoint;
            try
            {
                var incoming=ReadYard(json);
                if(string.IsNullOrEmpty(incoming.checkpoint)||string.IsNullOrEmpty(incoming.state.yardId))return;
                Show("");
                Begin(incoming,true);
                confirmedCheckpoint=incoming.checkpoint;
                StoreYard(json);
            }
            catch(Exception)
            {
                confirmedCheckpoint=previousBase;
                Begin(ReadYard(previous),true);
                Debug.LogWarning("Could not restore the cloud yard. Kept the local save.");
                return;
            }
            RecordYard(json);
        }
#endif
        string LocalYard()
        {
            string saved=PlayerPrefs.GetString(SaveKey);
#if UNITY_WEBGL && !UNITY_EDITOR
            browserStorage=saved==BrowserWorld;
            if(browserStorage)return LostDriveReadWorld(SaveKey)??throw new Exception("Missing browser save");
#endif
            return saved;
        }

        void StoreYard(string json)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // A full yard exceeds WebGL's PlayerPrefs budget. Keep the old key as
            // the pointer and switch only after the browser accepts the full JSON.
            if(browserStorage||json.Length>=850000)
            {
                if(LostDriveStoreWorld(SaveKey,json)==0)throw new Exception("Browser storage unavailable");
                if(browserStorage)return;
                json=BrowserWorld;
            }
#endif
            PlayerPrefs.SetString(SaveKey,json);
            PlayerPrefs.Save();
#if UNITY_WEBGL && !UNITY_EDITOR
            browserStorage=json==BrowserWorld;
#endif
        }

        void Awake()
        {
            // HUD and menus use explicit Rects throughout.
            useGUILayout=false;
            Application.targetFrameRate=60;
            Application.runInBackground=false;
            QualitySettings.vSyncCount=0;
#if UNITY_WEBGL && !UNITY_EDITOR
            mobile=LostDriveTouch()!=0;
#else
            mobile=Application.isMobilePlatform;
#endif
            sounds=new YardSound(gameObject);
            InitUI();
            SaveFile saved=null;
            if(PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    saved=ReadYard(LocalYard());
                    confirmedCheckpoint=saved.parent;
                }
                catch(Exception e)
                {
                    canWrite=false;
                    Debug.LogWarning(e.Message);
                    Notify("Не удалось открыть сохранение. Запись отключена.",null,null);
                }
            }
            Begin(saved);
#if UNITY_WEBGL && !UNITY_EDITOR
            // Only a successful restore qualifies. Begin has already given legacy
            // saves an ID and published the counters to the local player shell.
            if(canWrite && LostDriveOfferAccount(saved!=null?1:0)!=0)
            {
                boardOpen=true;
                WebGLInput.captureAllKeyboardInput=false;
            }
#endif
        }
        void Begin(SaveFile save,bool restoring=false)
        {
            view?.Dispose();
            yardMap?.Dispose();
            g=new Game(UnityEngine.Random.Range(1,1000000000),save?.state,save?.heights);
            view=new YardView(g,transform);
            yardMap=new YardMap(g);
            yardMap.SetPhrases(phrases);
            g.notify=Notify;
            sounds.muted=!s.sound;
            lastStep=0;
            armPaidUntil=0;
            notes.Clear();
            ResetReactions();
            nearby=g.NearPiece();
            category=page=0;
            saveAt=s.time+9;
            StartAwards();
            StartLevels();
            if(restoring)return;
            bool newId=string.IsNullOrEmpty(s.yardId);
            if(newId)s.yardId=Guid.NewGuid().ToString("N");
            if(save==null||newId||string.IsNullOrEmpty(save.checkpoint))Save();
#if UNITY_WEBGL && !UNITY_EDITOR
            else RecordYard();
#endif
        }
        void Save()
        {
            if(!canWrite||g==null) return;
            try
            {
                g.RefreshAchievements();
                string json=JsonUtility.ToJson(new SaveFile{state=s,heights=g.ground.HeightsForSerialization,
                    checkpoint=Guid.NewGuid().ToString("N"),parent=confirmedCheckpoint});
                StoreYard(json);
                saveAt=s.time+12;
#if UNITY_WEBGL && !UNITY_EDITOR
                RecordYard(json);
#endif
            }
            catch(Exception e)
            {
                saveAt=s.time+60;
                Debug.LogWarning(e.Message);
#if UNITY_ANDROID && !UNITY_EDITOR
                Notify("Не удалось сохранить игру. Проверь свободное место.",null,null);
#else
                Notify("Браузер не сохранил мир. Проверь свободное место.",null,null);
#endif
            }
        }
        void OnDestroy()
        {
            view?.Dispose();
            yardMap?.Dispose();
            sounds?.Dispose();
            DisposeComputer();
            if(rays)Destroy(rays);
            if(contactShadow)Destroy(contactShadow);
            if(twinkle)Destroy(twinkle);
        }
        void OnApplicationQuit()=>Save();
        void OnApplicationFocus(bool focus)
        {
            if(focus||g==null)return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if(boardOpen)return;
#endif
            if(grab!=GrabPhase.None)CloseUnit();
            EndBeltGesture(false);
            movingPlan=unitDragging=false;
            if(panel==""||panel=="monitor") Show("pause");else Save();
        }
        void OnApplicationPause(bool paused){if(paused) OnApplicationFocus(false);}
        void Notify(string text,string cue,Pos point)
        {
            if(cue=="fleetSale")
            {
                saveAt=Min(saveAt,s.time+.55f);
                Pos outlet=point??bin;
                if(Pos.Dist(p,outlet)<12)
                    notes.Add(new Floater{at=outlet.At(g.ground.Get(outlet.x,outlet.z)+2),text=text,until=s.time+1.15f});
                return;
            }
            if(cue=="armSale")
            {
                armEarnings=text;
                armPaidUntil=s.time+1.55f;
                saveAt=Min(saveAt,s.time+.55f);
                return;
            }
            if(cue!=null)sounds.Play(cue);
            if(cue=="win")return; // Victory has its own announcement.
            React(cue,point);
            if(string.IsNullOrEmpty(text))return;
            if(point!=null&&cue=="pick")
            {
                for(int i=0;i<notes.Count;i++)
                    if(notes[i].until>s.time+.93f)return;
            }
            if(point!=null&&text.Length<24&&cue!="find"&&cue!="cash")
                notes.Add(new Floater{at=point.At(g.ground.Get(point.x,point.z)+1.2f),text=text,until=s.time+1.15f});
            if((point==null||cue=="find"||cue=="cash")&&cue!="click")
            {
                notice=text;
                noticeUntil=Time.unscaledTime+2.6f;
            }
            if(cue=="bell")saveAt=s.time;
            if(cue is "cash" or "buy" or "find" or "swish" or "load") saveAt=Min(saveAt,s.time+.55f);
        }
        void Show(string menu)
        {
            if((panel=="place"||panel=="locate")&&menu!="place"&&menu!="locate")
                view.Plan(null,false);
            if(panel=="victory"&&menu!="victory")
            {
                view.EndCheer();
                cheer=null;
            }
            if(menu!="monitor")view.fleetCamera=null;
            pocketOpen=false;
            toolNameUntil=0;
            if(menu=="food")basket=default;
            if(menu!="pause")view.watchBike=false;
            shopInfo=findItem=null;
            panel=menu;
            if(menu=="computer")EnterComputer();
            page=0;
            ResetInput();
            if(menu!="") Save();
        }
        void Mark(Pos destination)
        {
            s.waypoint=new Pos(destination.x,destination.z);
            s.hasWaypoint=true;
            Show("");
            Notify("Метка поставлена","click",null);
        }
        void Select(string id)
        {
            if(id=="shovel"||g.Has(id))
            {
                if(s.tool!=id)g.Equip(id);
                Show("");
                if(s.tool==id)ExplainTool(id);
                Save();
            }
            else FocusShop(id);
        }
        string Interaction()
        {
            if(g.AtGrocer)return "Купить еду";
            if(CanUnload) return "На ленту";
            if(AtBin&&HasCargo) return "Сдать за "+Cash(SaleValue);
            if(g.AtBed) return "Отдохнуть";
            if(AtComputer) return "Компьютер";
            if(AtTruck) return "Поставки";
            if(s.held!=0) return "Бросить";
            if(!g.OwnsLand(p))return "Участки";
            if(nearby==null) return "";
            if(nearby.kind=="box"||nearby.kind=="bag") return "Открыть";
            if(nearby.kind=="tv"||s.tool=="cutter") return "Разобрать";
            if(g.CanCarry(nearby)) return "Взять";
            if(g.Has("cutter"))return "Взять резак";
            if(sizes[nearby.kind].weight>=3&&g.LevelLocked("cutter"))
                return "Резак с ур. "+Progression.RequiredLevel("cutter");
            return sizes[nearby.kind].weight>=3?"Купить резак":"Купить перчатки";
        }
        void Interact()
        {
            if(view.WatchingBike){view.watchBike=false;return;}
            if(g.AtGrocer){Show("food");return;}
            if(CanUnload){g.LoadBelt();return;}
            if(AtBin&&HasCargo){g.Sell();return;}
            if(g.AtBed){Show("camp");return;}
            if(AtComputer){Show("computer");return;}
            if(AtTruck){Show("truck");return;}
            if(s.held!=0){g.Drop();return;}
            if(!g.OwnsLand(p)){OpenLand(Game.PlotAt(p.x,p.z));return;}
            if(nearby==null)
            {
                g.Tip(s.tool=="loader"?"Толкай лом ковшом по направлению к ленте.":"Подойди к коробке, технике или вагончику.");
                return;
            }
            if(nearby.kind=="box"||nearby.kind=="bag")g.OpenPiece(nearby);
            else if(nearby.kind=="tv"||s.tool=="cutter")g.BreakPiece(nearby);
            else if(g.CanCarry(nearby)){g.Hold(nearby);sounds.Play("pick");}
            else Select(g.Has("cutter")||sizes[nearby.kind].weight>=3?"cutter":"gloves");
            nearby=g.NearPiece();
        }
        // Pick the actual belt surface, including when the camera is rotated.
        int SectionUnderPointer(Vector2 pixel, bool preview=false)
        {
            var ray=view.cam.ScreenPointToRay(pixel);
            if(Abs(ray.direction.y)<.01f)return -1;
            var hit=new Pos();
            bool OverDeck(Pos at, int turns, float height)
            {
                float y=g.ground.Get(at.x,at.z)+height;
                var point=ray.GetPoint((y-ray.origin.y)/ray.direction.y);
                hit.x=point.x; hit.z=-point.z;
                return Conveyor.Overlaps(at,hit,.12f,turns);
            }
            if(preview && OverDeck(planned,plannedTurns,PlanHeight))return editing;
            for(int i=0,n=Sections;i<n;i++)
            {
                if (preview && i==editing) continue;
                var part=preview ? shape?.parts[i] : null;
                if (part!=null ? OverDeck(part,part.turns,1f+(part.raised?Conveyor.Lift:0)) :
                    OverDeck(Conveyor.Position(g,i),Conveyor.Turns(g,i),.94f+Conveyor.Elevation(g,i))) return i;
            }
            return -1;
        }
        bool TapBelt(Vector2 pixel)
        {
            if(view.WatchingBike||!HasBelt||!HasCargo)return false;
            int i=SectionUnderPointer(pixel);
            if(i<0)return false;
            if(Conveyor.Raised(g,i))
            {
                if(CanUnload)g.LoadBelt();
                else g.Tip("Грузи лом на нижние секции");
                return true;
            }
            var at=Conveyor.Position(g,i);
            if(Conveyor.Overlaps(at,p,Game.LoadReach,Conveyor.Turns(g,i)))g.LoadBelt(true,i);
            else {Mark(at);g.Tip("Подойди к ленте для разгрузки");}
            return true;
        }
        void ResetInput()
        {
            ResetGrab();
            EndBeltGesture(false);
            trimButton=extendButton=default;
            movingPlan=unitDragging=false;
            hoverUnit=pressedUnit=null;
            g.focus=view.hovered=view.selected=null;
            pressedOutlet=-1;
            dragId=stickId=actionId=-1;
            g.motion.Stop();
            stickRun=false;
            stick=Vector2.zero;
            blockPointer=true;
            working=dragging=false;
            aim=null;
        }
        bool OverUI(Vector2 cursor)
        {
            foreach(Rect r in controls) if(r.Contains(cursor))return true;
            return false;
        }
        bool FreeFinger(Vector2 pixel)
        {
            var u=UiPoint(pixel);
            return !WorkArea.Contains(u)&&!OverUI(u)&&!QuickBar.Contains(u)&&(u-StickCenter).sqrMagnitude>46*46;
        }
        void Touches()
        {
            working=false;
            if(Input.touchCount!=1){pressedUnit=null;pressedOutlet=-1;}
            bool pinch=Input.touchCount==2&&stickId<0&&actionId<0&&
                FreeFinger(Input.GetTouch(0).position)&&FreeFinger(Input.GetTouch(1).position);
            if(pinch)
            {
                var a=Input.GetTouch(0);var b=Input.GetTouch(1);
                var d=a.position-b.position;
                view.zoom=Clamp(view.zoom*Max(.6f,d.magnitude/Max(1,(d-a.deltaPosition+b.deltaPosition).magnitude)),.66f,1.72f);
                dragId=-1;
            }
            for(int i=0;i<Input.touchCount;i++)
            {
                Touch t=Input.GetTouch(i);
                int id=t.fingerId;
                var u=UiPoint(t.position);
                if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)
                {
                    if(id==stickId){stickId=-1;stick=Vector2.zero;stickRun=false;}
                    if(id==dragId)dragId=-1;
                    if(id==actionId)actionId=-1;
                    if((pressedUnit!=null||pressedOutlet>=0)&&id==unitFinger)
                    {
                        string tapped=pressedUnit;
                        int section=pressedOutlet;
                        pressedUnit=null;
                        pressedOutlet=-1;
                        if(t.phase==TouchPhase.Ended)
                        {
                            if((u-unitPress).sqrMagnitude<=100)
                            {
                                if(tapped!=null)OpenUnit(tapped);
                                else StartPlacement(section);
                                return;
                            }
                            if(tapped!=null&&tapped!="arm")
                            {
                                PressUnit(tapped,unitPress,id);
                                MoveGrab(u,true);
                                return;
                            }
                        }
                    }
                    continue;
                }
                if(t.phase==TouchPhase.Began&&!pinch)
                {
                    bool closed=TapOutsidePocket(u);
                    int toolIndex=ToolAt(u);
                    if(toolIndex>=0){QuickEquip(toolIndex);continue;}
                    if(QuickBar.Contains(u)||OverUI(u))continue;
                    if(WorkArea.Contains(u))actionId=id;
                    else if(stickId<0&&(u-StickCenter).sqrMagnitude<=46*46)
                    {
                        stickId=id;
                        start=StickCenter;
                    }
                    else if(!closed)
                    {
                        if(Input.touchCount==1)
                        {
                            pressedUnit=PickMachine(t.position,true);
                            if(pressedUnit==null)pressedOutlet=OutletAt(t.position);
                        }
                        if(pressedUnit!=null||pressedOutlet>=0){unitPress=u;unitFinger=id;}
                        else if(TapBelt(t.position))continue;
                        if(u.x<W*.46f&&u.y>H*.4f&&u.y<H-66&&stickId<0)
                        {
                            stickId=id;
                            start=u;
                        }
                        else dragId=id;
                    }
                }
                if((pressedUnit!=null||pressedOutlet>=0)&&id==unitFinger)
                {
                    if((u-unitPress).sqrMagnitude<=100)continue;
                    if(pressedUnit!=null&&pressedUnit!="arm")
                    {
                        PressUnit(pressedUnit,unitPress,id);
                        MoveGrab(u,false);
                        return;
                    }
                    pressedUnit=null;
                    pressedOutlet=-1;
                }
                if(stickId==id)
                {
                    Vector2 delta=u-start;
                    stick=Locomotion.Stick(delta);
                    stickRun=delta.magnitude>=(stickRun?42:50);
                }
                if(dragId==id)view.angle+=t.deltaPosition.x/scale*.42f;
            }
            working=actionId>=0;
        }
        static int Key(KeyCode k,KeyCode arrow)=>Input.GetKey(k)||Input.GetKey(arrow)?1:0;
        void Update()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // The native dialog owns keyboard and touch input until dismissed.
            if(boardOpen)
            {
                if(LostDriveBoard(0)==0)
                {
                    boardOpen=false;
                    WebGLInput.captureAllKeyboardInput=true;
                    ResetInput();
                }
                return;
            }
#endif
            if(Input.touchCount>0)mobile=true;
            Layout();
            if(uiArea!=previousArea)
            {
                previousArea=uiArea;
                controls.Clear();
                ResetInput();
            }
            // Menu handlers have their own early returns. Advance the yard
            // once before dispatch, without forwarding any gameplay controls.
            float dt=Min(.11f,Time.deltaTime);
            if(panel!="")AdvancePlay(dt,null,false);
            if(panel is "computer" or "result" or "coin" or "coins"){ComputerKeys();return;}
            if(panel=="victory"){VictoryFrame();return;}
            if(panel=="progress")
            {
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.I))CloseProgress();
                else if(Input.GetKeyDown(KeyCode.LeftArrow))ViewStage(browseLevel-1);
                else if(Input.GetKeyDown(KeyCode.RightArrow))ViewStage(browseLevel+1);
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape))
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if(panel is "privacy" or "reset"){Show("pause");return;}
#endif
                if(panel=="place"&&gesture!=BeltGesture.None)EndBeltGesture(false);
                else if(panel=="place"&&pickBelt)SetInletPicker(false);
                else if(panel=="place"&&pickingSpan)ResetSpan();
                else if(panel=="place" && confirmRemoval)confirmRemoval=false;
                else if(panel=="reach")ReturnToArm();
                else if(panel=="land")Show("map");
                else if(panel=="shop"&&shopInfo!=null)shopInfo=null;
                else if(pocketOpen)TogglePocket();
                else if(panel=="worksite")CloseZones();
                else if(panel=="unit")CloseUnit();
                else Show(panel==""?"pause":"");
                return;
            }
            if(panel=="unit"){UpdateUnitControls();return;}
            if(panel=="reach")
            {
                if(armAspect!=view.cam.aspect)FrameArmPreview();
                return;
            }
            if(panel=="place"||panel=="locate"){UpdatePlacement();return;}
            if(Input.GetKeyDown(KeyCode.I)&&(panel==""||panel=="shop"||panel=="pause"))
            {OpenProgress();return;}
            if(Input.GetKeyDown(KeyCode.B))
            {
                if(panel=="shop"&&category==RobotsTab)Show("");else OpenFleet();
                return;
            }
            if(panel=="monitor")return;
            if(Input.GetKeyDown(KeyCode.C)&&HasBelt&&panel==""){StartPlacement();return;}
            if(Input.GetKeyDown(KeyCode.P))
            {
                if(panel=="shop"&&category==PowerTab)Show("");
                else OpenPower(Vehicle(s.tool)?2:0);
                return;
            }
            if(Input.GetKeyDown(KeyCode.J)){if(panel=="achievements")Show("");else OpenAwards();return;}
            if(Input.GetKeyDown(KeyCode.U)){Show(panel=="upgrades"||panel=="upgrade"?"":"upgrades");return;}
            if(Input.GetKeyDown(KeyCode.G)){Show(panel=="food"?"":"food");return;}
            if(Input.GetKeyDown(KeyCode.H)){Show(panel=="camp"?"":"camp");return;}
            if(Input.GetKeyDown(KeyCode.Tab)){if(panel!="")Show("");TogglePocket();return;}
            if(Input.GetKeyDown(KeyCode.M)){Show(panel=="map"?"":"map");return;}
            if(panel!="")return;
            if(Input.GetKeyDown(KeyCode.L)){ToggleTorch();return;}
            Vector2 pixel=Input.mousePosition;
            var u=UiPoint(pixel);
            bool overYard=!mobile&&!dragging&&!pocketOpen&&!OverUI(u)&&!QuickBar.Contains(u);
            hoverUnit=overYard?PickMachine(pixel,false):null;
            view.hovered=overYard&&hoverUnit==null?view.UnderPointer(pixel):null;
            g.focus=view.hovered;
            // AdvancePlay refreshes the HUD after movement. Only keyboard
            // actions need a second query with the new aim before movement.
            bool interact=Input.GetKeyDown(KeyCode.E), carry=Input.GetKeyDown(KeyCode.F);
            if(interact||carry)nearby=g.NearPiece();
            if(interact)Interact();
            if(carry)
            {
                if(s.held!=0)g.Drop();
                else if(g.CanCarry(nearby))g.Hold(nearby);
            }
            for(int i=0;i<tools.Length;i++)
                if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))
                {
                    if(i==0||g.Has(tools[i]))QuickEquip(i);
                    else Select(tools[i]);
                    break;
                }
            if(panel!="")return;
            if(Input.touchCount>0)
            {
                Touches();
                if(panel!="")return;
                aim=null;
            }
            else
            {
                stick=Vector2.zero;
                stickRun=false;
                stickId=dragId=actionId=-1;
                if(Input.GetMouseButtonDown(1)){dragging=true;previous=u;}
                if(!Input.GetMouseButton(1))dragging=false;
                if(dragging){view.angle+=(u.x-previous.x)*.4f;previous=u;}
                view.zoom=Clamp(view.zoom*Exp(Input.mouseScrollDelta.y*.07f),.66f,1.72f);
                if(Input.GetMouseButtonDown(0))
                {
                    bool closed=TapOutsidePocket(u);
                    int toolIndex=ToolAt(u);
                    blockPointer=closed||QuickBar.Contains(u)||OverUI(u);
                    if(!blockPointer)
                    {
                        // A touch-capable laptop can still supply a real mouse click.
                        var hit=mobile&&!dragging&&!WorkArea.Contains(u)?PickMachine(pixel,false):hoverUnit;
                        if(hit!=null){PressUnit(hit,u,-1);return;}
                        int outlet=dragging||mobile&&WorkArea.Contains(u)?-1:OutletAt(pixel);
                        if(outlet>=0){StartPlacement(outlet);return;}
                        blockPointer=TapBelt(pixel);
                    }
                    if(toolIndex>=0)QuickEquip(toolIndex);
                }
                working=Input.GetMouseButton(0)&&!blockPointer&&!dragging&&(!mobile||WorkArea.Contains(u));
                aim=mobile||dragging||OverUI(u)?null:view.Point(pixel);
            }
            float x=stick.x+Key(KeyCode.D,KeyCode.RightArrow)-Key(KeyCode.A,KeyCode.LeftArrow);
            float y=-stick.y+Key(KeyCode.W,KeyCode.UpArrow)-Key(KeyCode.S,KeyCode.DownArrow);
            var motion=Quaternion.Euler(0,view.angle,0)*new Vector3(x,0,y);
            Pos work=working?aim:null;
            if(!Input.GetKey(KeyCode.Space))suppressWork=false;
            else if(!suppressWork)working=true;
            if(view.WatchingBike&&working)
            {
                working=false;
                work=null;
                blockPointer=true;
                actionId=-1;
                view.watchBike=false;
            }
            if(working||motion.sqrMagnitude>.01f)view.follow=view.watchBike=false;
            movement.x=motion.x;
            movement.z=-motion.z;
            bool sprint=stickRun||Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            AdvancePlay(dt,work,sprint);
        }
        public static bool StepMenu(Game game,string menu,float dt)
        {
            // Subpages of the pause screen must also freeze the simulation.
            if(menu is "" or "pause" or "reset" or "privacy")return false;
            game.Step(dt,null);
            return true;
        }

        // Robots and deliveries can change an idle preview's surroundings.
        // Check routes and clearance less often than the animation frame rate.
        float nextPreviewCheck;
        void RefreshLivePreview()
        {
            if(Time.unscaledTime<nextPreviewCheck)return;
            nextPreviewCheck=Time.unscaledTime+.4f;
            if(panel is "place" or "locate")
            {
                if (stroke==null) RefreshPlan(recheck:true);
            }
            else if(panel=="reach")newTarget=g.NextArmTarget(g.ArmAt(editing));
            else if(panel=="worksite" || (panel=="unit" && unitPlacing && grab==GrabPhase.None))
                RefreshZoneRoute();
        }

        void AdvancePlay(float dt,Pos work,bool sprint)
        {
            bool driving=s.hasTrip, atGate=g.waiting;
            if(panel=="")g.Step(dt,movement,work,sprint,working&&work==null);
            else
            {
                if(!StepMenu(g,panel,dt))return;
                RefreshLivePreview();
            }
            if(!driving&&s.hasTrip&&Pos.Dist(p,gate)<19) sounds.Play("horn");
            if(!atGate&&g.waiting&&!s.deliveryPaused)
                Notify("Грузовик ждёт. Освободи площадку",null,null);
            nearby=g.NearPiece();
            view.selected=panel==""&&ShowItem?nearby:null;
            view.Frame(dt,keepCamera:panel is "unit" or "place" or "locate" or "reach");
            TickLevels(dt);
            if(rankTime<=0)TickAwards(dt);
            int step=FloorToInt(g.motion.strideDistance/Models.Footfall+.5f);
            if(step>lastStep)
            {
                view.Footprint((step&1)==1);
                sounds.Play(g.motion.loose>.4f?"scrunch":"step");
                lastStep=step;
            }
            for(int j=notes.Count-1;j>=0;j--)if(notes[j].until<=s.time)notes.RemoveAt(j);
            if(s.time>=saveAt)Save();
        }
    }
}
