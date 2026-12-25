using UnityEngine;
using static UnityEngine.Mathf;
using static LostDrive.Catalog;

namespace LostDrive
{
    public sealed partial class LostDriveApp
    {
        Pos planned;
        int plannedTurns, editing, receiver, installFrame = -1;
        string invalid;
        bool movingPlan, anchored, joined, breaksLine, placingFirst, plannedRaised;
        enum EditMode { Section, Line, Snake }
        EditMode editMode;
        BeltShape shape;
        bool planDragged, dragInside, spinning, confirmRemoval, armTools, magnet=true;
        int splitAt, reconnect=-1, gapAfter=-1;
        BeltSection removedLink;
        bool Repairable => !Adding && receiver>=0 && s.spareBelts>0 &&
            !Conveyor.Linked(g,editing,Conveyor.Position(g,editing),Conveyor.Turns(g,editing));
        float spinStart;
        bool SnapEnabled => magnet && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift);
        bool Restoring => Sections==0;
        int Destination => reconnect!=-1 ? reconnect : OutletTools ? OldOutlet : receiver;
        bool SectionInlets => editing>0 && shape==null && !OutletTools && !confirmRemoval;
        bool ShowInlets => pickBelt || SectionInlets &&
            (Adding || !joined || breaksLine || invalid!=null || movingPlan && planDragged && !spinning);
        int planFinger;
        Vector2 planPress, grabOffset;
        float PlanHeight => 1f + (plannedRaised ? Conveyor.Lift : 0);
        int Sections => Conveyor.Count(g);
        bool Adding => editing == Sections;
        bool LocalOutlet => receiver == Conveyor.Local;
        bool BuyingLine => Adding && LocalOutlet;
        int PlanPrice => BuyingLine ? Conveyor.LinePrice(g) : Conveyor.NextPrice(g);
        bool CanInstall => !pickBelt && !pickingSpan && invalid == null && (reconnect==-1 || joined) &&
            (!Adding || (joined && g.money >= PlanPrice));
        bool RouteReady => joined && !breaksLine &&
            (Destination<0 || (shape!=null && !OutletTools) || Conveyor.Connected(g,Destination));
        bool CanDropPlan => dragInside && !Adding && !ChangeOutlet && CanInstall && RouteReady &&
            !Conveyor.SamePose(g,editing,planned,plannedTurns,plannedRaised);

        bool GroupAtRest()
        {
            if (shape==null || pickBelt || confirmRemoval || armTools || reconnect!=-1) return false;
            for (int i=0;i<shape.parts.Length;i++)
            {
                var part=shape.parts[i];
                if (part!=null && !Conveyor.SamePose(g,i,part,part.turns,part.raised)) return false;
            }
            return true;
        }

        string siteToClear;
        void StartPlacement(int index = -1, bool firstPurchase = false, string clearSite = null)
        {
            if (!HasBelt) return;
            ResetEditor();
            siteToClear=clearSite;
            placingFirst = firstPurchase;
            view.follow = view.watchBike = false;
            Show("place");
            if (Restoring)
            {
                editing=0;
                receiver=-1;
                plannedTurns=2;
                plannedRaised=false;
                DockPlan(true);
                return;
            }
            if (index < 0) index = g.BrokenLink;
            SelectSection(index < 0 ? Sections - 1 : index);
        }

        void ResetEditor()
        {
            trims=null;
            strokeError=null;
            siteToClear=null;
            ResetOutlet();
            ResetSpan();
            lineOverview=false;
            shape=null;
            editMode=EditMode.Section;
            reconnect=-1;
            armTools=confirmRemoval=spinning=movingPlan=false;
        }

        void SelectSection(int index, bool focus=true, bool keepDraft=false)
        {
            if (Restoring) return;
            var draft=keepDraft ? shape?.parts : null;
            ResetEditorGesture();
            editing=Clamp(index,0,Sections-1);
            receiver=Conveyor.Receiver(g,editing);
            var part=draft?[editing];
            planned=(Pos)part ?? Conveyor.Position(g,editing);
            plannedTurns=part?.turns ?? Conveyor.Turns(g,editing);
            plannedRaised=part?.raised ?? Conveyor.Raised(g,editing);
            shape=editMode==EditMode.Section ? null :
                new BeltShape(g,editing,editMode==EditMode.Snake,part==null ? null : draft);
            if (part==null || (spanEnd>=0 && !shape.SelectSpan(spanStart,spanEnd))) ResetSpan();
            FindOutlet();
            if (focus) FocusPlan(); else RefreshPlan();
        }

        void ResetEditorGesture()
        {
            strokeError=null;
            anchored=movingPlan=planDragged=spinning=confirmRemoval=armTools=false;
            reconnect=-1;
        }

        void SetMode(EditMode mode)
        {
            if (Adding) return;
            if (mode==editMode)
            {
                if (LineMode) { lineOverview=true; FocusPlan(); }
                return;
            }
            var draft=shape?.parts;
            ResetEditorGesture();
            ResetSpan();
            editMode=mode;
            lineOverview=mode==EditMode.Line;
            shape=mode==EditMode.Section ? null : new BeltShape(g,editing,mode==EditMode.Snake,draft);
            FindOutlet();
            FocusPlan();
        }

        void RemoveSelected()
        {
            if (Adding || !confirmRemoval) return;
            var at=Conveyor.Position(g,editing);
            var removed=new BeltSection { x=at.x,z=at.z,turns=Conveyor.Turns(g,editing),raised=Conveyor.Raised(g,editing) };
            int child=-1;
            if (receiver>=0)
                for (int i=editing+1;i<Sections;i++)
                    if (Conveyor.Receiver(g,i)==editing) { child=i-1; break; }
            if (!Conveyor.Remove(g,editing)) return;
            removedLink=child>=0 ? removed : null;
            Save();
            sounds.Play("detach");
            ResetEditor();
            placingFirst=false;
            if(Restoring)
            {
                Show("");
                Notify(mobile ? "Лента в запасе" : "Лента в запасе  ·  C — поставить",null,null);
            }
            else SelectSection(child>=0 ? child : receiver>=0 ? receiver : Min(editing,Sections-1));
        }

        // Independent purchase always uses a new preview. It never moves
        // the selected section or charges for opening the placement screen.
        void NewLine()
        {
            if (!HasBelt) return;
            if (Restoring) { StartPlacement(); return; }
            ResetEditor();
            placingFirst = false;
            view.follow = view.watchBike = false;
            Show("place");
            editing = Sections;
            plannedRaised = false;
            receiver = Conveyor.Local;
            plannedTurns = 2;
            FindOutlet();
            NearPlayerPlan();
        }

        void NearPlayerPlan()
        {
            anchored = movingPlan = false;
            planned = Conveyor.Suggest(g, p, plannedTurns, editing, plannedRaised) ?? new Pos(p.x,p.z);
            FocusPlan();
        }

        void NewSection()
        {
            if (Adding || !HasBelt) return;
            bool repair=Repairable;
            int gap=editing;
            ResetEditor();
            if (!repair) receiver=editing;
            editing=Sections;
            if (repair && removedLink!=null && Conveyor.GapAfter(g,receiver,removedLink,removedLink.turns)==gap)
            {
                planned=new Pos(removedLink.x,removedLink.z);
                plannedRaised=removedLink.raised;
                plannedTurns=removedLink.turns;
                anchored=false;
                FocusPlan();
                return;
            }
            plannedRaised=false;
            plannedTurns=Conveyor.Turns(g,receiver);
            if(!repair && Conveyor.HasFeeder(g,receiver))
            {
                var straight=Conveyor.Extend(g,plannedTurns,editing,receiver);
                if(Conveyor.GapAfter(g,receiver,straight,plannedTurns)<0)
                    plannedTurns=Conveyor.TurnBy(plannedTurns,2);
            }
            DockPlan(true);
        }

        void DockPlan(bool findAngle)
        {
            if (shape!=null)
            {
                // Align the entire current draft by its outlet. Preserve the bends.
                int root=editing;
                while (Conveyor.Receiver(g,root)>=0) root=Conveyor.Receiver(g,root);
                var head=shape.parts[root];
                if (Conveyor.Receiver(g,root)==Conveyor.Local)
                    planned=new Pos(p.x+3,p.z);
                else
                {
                    var tip=Conveyor.End(head,head.turns,true);
                    var delta=new Vector2(tip.x-head.x,tip.z-head.z).normalized;
                    planned=new Pos(planned.x+bin.x-tip.x-2.5f*delta.x,planned.z+bin.z-tip.z-2.5f*delta.y);
                }
                movingPlan=false;
                shape.Translate(planned);
                FocusPlan();
                return;
            }
            if (LocalOutlet) { NearPlayerPlan(); return; }
            Conveyor.TryDock(g,editing,Destination,plannedTurns,plannedRaised,findAngle,out var at,out int heading);
            if (at==null) return;
            planned=at;
            plannedTurns=heading;
            anchored=true;
            movingPlan=false;
            FocusPlan();
        }

        void FocusPlan()
        {
            RefreshPlan();
            if (LineMode && lineOverview) view.InspectLine(shape.parts,W,H);
            else view.Inspect(planned,elevation:plannedRaised?Conveyor.Lift:0);
        }

        void ToggleBridge()
        {
            if (LineMode) { SetLineHeight(!shape.AllRaised); return; }
            movingPlan=false;
            plannedRaised=!plannedRaised;
            FocusPlan();
        }

        int planRevision;
        void RefreshPlan(bool recheck=false)
        {
            bool wasValid=invalid==null;
            splitAt=-1;
            gapAfter=Adding ? Conveyor.GapAfter(g,receiver,planned,plannedTurns) : -1;
            if (!recheck && shape!=null)
            {
                shape.Move(planned,plannedTurns,plannedRaised);
                var selected=shape.parts[editing];
                planned=new Pos(selected.x,selected.z);
                plannedTurns=selected.turns;
            }
            // Changes in the yard must not redirect an outlet or move a draft.
            if(!recheck)PreviewOutlet();
            if (shape!=null)
            {
                invalid=Conveyor.GroupProblem(g,shape.parts,out splitAt);
                joined=splitAt<0 && (!ChangeOutlet || Destination<0 || Conveyor.OutletLinked(outletIndex,
                    OutletPoint,OutletTurns,Conveyor.Position(g,Destination),Conveyor.Turns(g,Destination)));
                breaksLine=false;
            }
            else
            {
                invalid=ChangeOutlet && Conveyor.SamePose(g,editing,planned,plannedTurns,plannedRaised)
                    ? null : Conveyor.Problem(g,planned,plannedTurns,editing,plannedRaised);
                if (OutletTools) joined=Destination<0 || Conveyor.OutletLinked(editing,planned,plannedTurns,
                    Conveyor.Position(g,Destination),Conveyor.Turns(g,Destination));
                else if (reconnect>=0)
                    joined=Conveyor.Linked(editing,Conveyor.End(planned,plannedTurns,true),
                        Conveyor.End(Conveyor.Position(g,reconnect),Conveyor.Turns(g,reconnect),false));
                else joined=Conveyor.Linked(g,editing,planned,plannedTurns,receiver);
                breaksLine=Conveyor.BreaksFeeders(g,editing,planned,plannedTurns);
            }
            stepAside=invalid==null && Conveyor.NeedsClearance(g,planned,plannedTurns,plannedRaised,shape?.parts);
            if(recheck && wasValid==(invalid==null) && planRevision==g.ground.revision)return;
            planRevision=g.ground.revision;
            view.Plan(planned,invalid==null,plannedTurns,editing,receiver,plannedRaised,shape?.parts,reconnect,outletIndex);
        }

        void RotatePlan(int step)
        {
            bool fine=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            int next=Conveyor.Heading(Conveyor.Degrees(plannedTurns)+step*(fine?1:45));
            if (shape==null && !OutletTools && !fine && (anchored ||
                (SnapEnabled && joined && Destination>=0 && !Conveyor.HasFeeder(g,editing))))
            {
                plannedTurns=next;
                DockPlan(false);
                return;
            }
            TurnAtCentre(next);
            if (LineMode && lineOverview) view.InspectLine(shape.parts,W,H);
        }

        void TurnAtCentre(int next)
        {
            if (plannedTurns==next) return;
            anchored=false;
            if (shape!=null)
                shape.RotateDegrees(DeltaAngle(Conveyor.Degrees(plannedTurns),Conveyor.Degrees(next)));
            plannedTurns=next;
            RefreshPlan();
        }

        void Install(bool keepEditing=false)
        {
            if (confirmRemoval || !CanInstall || installFrame == Time.frameCount) return;
            // Move commits one section and increments Count. The next ghost is free
            // to rotate or discard and is never part of a save.
            bool extending = gapAfter<0 && (Adding || (placingFirst && joined));
            bool changedHeight = plannedRaised != Conveyor.Raised(g,editing);
            bool merge=ChangeOutlet&&Destination>=0, detach=ChangeOutlet&&Destination==Conveyor.Local;
            bool ok=ChangeOutlet ? Conveyor.SetOutlet(g,outletIndex,Destination,OutletPoint,OutletTurns,OutletRaised,shape?.parts) :
                shape!=null ? Conveyor.MoveGroup(g,shape.parts) :
                reconnect>=0 ? Conveyor.Reconnect(g,planned,plannedTurns,editing,reconnect,plannedRaised) :
                Conveyor.Move(g,planned,plannedTurns,editing,receiver,plannedRaised);
            if (!ok) return;
            trims=null;
            removedLink=null;
            placingFirst = false;
            installFrame = Time.frameCount;
            sounds.Play("attach");
            Save();
            if (keepEditing)
            {
                SelectSection(editing,false);
                return;
            }
            if (extending && Conveyor.CanExtend(g))
            {
                NewSection();
                return;
            }
            Show("");
            Notify(merge ? "Ленты соединены. Груз поедет дальше" :
                detach ? "Встроенная приёмка включена" :
                gapAfter>=0 ? "Разрыв устранён" :
                shape!=null && joined ? "Линия обновлена  ·  Секций "+shape.Count :
                changedHeight && !breaksLine && joined ? (plannedRaised?"Проход под лентой открыт":"Секция опущена") :
                LocalOutlet && !breaksLine ? "Лента со своей приёмкой готова" :
                g.BrokenLink >= 0 ? "Есть разрыв. Открой ленту и нажми «Стыковка»" :
                extending && Sections > 1 ? "Секций "+Sections+"  ·  Следующая "+Cash(Conveyor.NextPrice(g)) :
                g.ArmAt(editing)>=0 ? "Роборука на секции №"+(editing+1) :
                mobile ? "Подойди с ломом и нажми «На ленту»" : "Подойди с ломом и нажми E для разгрузки", null, null);
        }

        void UpdatePlacement()
        {
            if (gesture!=BeltGesture.None) { TrackBeltGesture(); return; }
            if (pickingSpan) { PickSpanEnd(); return; }
            if (!confirmRemoval && Input.GetKeyDown(KeyCode.M)) { movingPlan = false; Show(panel == "place" ? "locate" : "place"); return; }
            if (panel != "place") return;
            if(pickBelt && Input.GetKeyDown(KeyCode.Delete)){SetInletPicker(false);return;}
            if (!Adding && !pickBelt && (Input.GetKeyDown(KeyCode.Delete)||Input.GetKeyDown(KeyCode.Backspace)))
            {
                if(confirmRemoval)RemoveSelected();
                else if (AtRest && Conveyor.CanTrim(g,editing))
                {
                    StartTrim(Input.GetKeyDown(KeyCode.Delete)?KeyCode.Delete:KeyCode.Backspace);
                    if (Input.GetKeyUp(trimKey)) EndBeltGesture(true);
                }
                else {confirmRemoval=true; movingPlan=false;}
                return;
            }
            if(confirmRemoval)
            {
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)) RemoveSelected();
                return;
            }
            if (!Adding && Input.GetKeyDown(KeyCode.Alpha1)) SetMode(EditMode.Section);
            if (!Adding && Input.GetKeyDown(KeyCode.Alpha2)) SetMode(EditMode.Line);
            if (!Adding && Input.GetKeyDown(KeyCode.Alpha3)) SetMode(EditMode.Snake);
            if (!Adding && Input.GetKeyDown(KeyCode.Z))
            {
                if (CanUndoTrim) UndoTrim(); else SelectSection(editing);
                return;
            }
            if (Input.GetKeyDown(KeyCode.F)) ToggleSnap();
            if (!BuyingLine && Input.GetKeyDown(KeyCode.N)) { NewLine(); return; }
            if (!Adding && (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)))
            {
                NewSection();
                return;
            }
            if (Input.GetKeyDown(KeyCode.H)) { ToggleBridge(); return; }
            if (Input.GetKeyDown(KeyCode.Q)) RotatePlan(-1);
            if (Input.GetKeyDown(KeyCode.R)||Input.GetMouseButtonDown(1)) RotatePlan(1);
            if (Abs(Input.mouseScrollDelta.y)>.01f && Input.touchCount==0)
                RotatePlan(Input.mouseScrollDelta.y>0?1:-1);
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { Install(); return; }
            var keys = new Vector2(Key(KeyCode.D,KeyCode.RightArrow)-Key(KeyCode.A,KeyCode.LeftArrow),
                                   Key(KeyCode.W,KeyCode.UpArrow)-Key(KeyCode.S,KeyCode.DownArrow));
            Vector2 pointer = Input.mousePosition;
            bool pressed = Input.GetMouseButtonDown(0), held = Input.GetMouseButton(0);
            bool released=Input.GetMouseButtonUp(0);
            int finger = -1;
            if (Input.touchCount > 1) { spinning=movingPlan=false; return; }
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                finger = t.fingerId;
                pointer = t.position;
                pressed = t.phase == TouchPhase.Began;
                released = t.phase == TouchPhase.Ended;
                held = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
            }
            Vector2 ui = UiPoint(pointer);
            if (pressed)
            {
                // Only a press in the yard starts a gesture. Once captured it
                // continues through the edge bands, even over a HUD button.
                spinning=movingPlan=false;
                strokeError=null;
                if (BeginBeltGesture(ui,finger))
                {
                    // WebGL can deliver both edges of a quick click in one frame.
                    if (released) EndBeltGesture(true);
                    return;
                }
                if (!InYard(ui)) return;
                if(pickBelt){ChooseInlet(InletAt(pointer));return;}
                spinning=SpinHandle().Contains(ui);
                if (spinning)
                {
                    planPress=ui;
                    spinStart=PointerAngle(pointer)-Conveyor.Degrees(plannedTurns);
                    movingPlan=true;
                    planFinger=finger;
                    planDragged=false;
                    return;
                }
                if (ShowInlets)
                {
                    int inlet=InletAt(pointer);
                    if (inlet>=0) { ChooseInlet(inlet); return; }
                }
                int hit = LineMode ? LineHit(pointer) : SectionUnderPointer(pointer,true);
                if (LineMode && hit<0) return;
                if (!BuyingLine && hit>=0 && hit!=editing) SelectSection(hit,false,true);
                planPress = ui;
                planFinger = finger;
                movingPlan = true;
                planDragged = false;
                grabOffset = Vector2.zero;
                if (hit==editing)
                {
                    // Preserve the exact grip point, even on a raised preview.
                    grabOffset = Project(planned.At(g.ground.Get(planned.x,planned.z)))-ui;
                    return;
                }
                MovePreview(pointer);
                return;
            }
            if ((!held && !released) || finger!=planFinger)
            {
                movingPlan = spinning = false;
            }
            if (movingPlan)
            {
                dragInside=InYard(ui);
                if ((ui-planPress).sqrMagnitude>=(planFinger<0?25:100)) planDragged=true;
            }
            if (released && movingPlan)
            {
                bool frameLine=spinning && LineMode && lineOverview;
                if (planDragged && dragInside)
                {
                    if (spinning) TurnAtCentre(Conveyor.Heading(PointerAngle(pointer)-spinStart));
                    else DragPreview(ui);
                    RefreshPlan(recheck:true);
                    // A real drag may commit a safe move. Purchases, changing
                    // outlets and opening a gap still require the explicit action.
                    if (CanDropPlan) Install(keepEditing:true);
                }
                if (frameLine) view.InspectLine(shape.parts,W,H);
                movingPlan=spinning=false;
                return;
            }
            if (spinning && movingPlan)
            {
                TurnAtCentre(Conveyor.Heading(PointerAngle(pointer)-spinStart));
                return;
            }
            bool drag = movingPlan && planDragged;
            var edge = drag ? PlacementPan.Edge(ui,W,H) : Vector2.zero;
            view.PanPlacement(Vector2.ClampMagnitude(keys+edge,1),Time.unscaledDeltaTime);
            if (drag) DragPreview(ui);
        }

        void DragPreview(Vector2 ui)
        {
            // Recast after translating, including when the pointer is stationary.
            // Keep the deck visible when the finger goes behind the controls.
            float units = H/(2*view.cam.orthographicSize);
            float rise = view.cam.transform.up.y*PlanHeight*units;
            var target = PlacementPan.DeckPoint(ui+grabOffset,W,H,units,rise);
            MovePreview(ScreenPoint(target));
        }

        void MovePreview(Vector2 pointer)
        {
            var at = view.Point(pointer);
            var point = PlacementPan.Constrain(new Vector2(at.x,at.z),g.North);
            float grid=SnapEnabled ? 4 : 20;
            var target=new Pos(Round(point.x*grid)/grid,Round(point.y*grid)/grid);
            PlacePreview(target);
        }

        void ToggleSnap()
        {
            magnet=!magnet;
            anchored=false;
            if (SnapEnabled && SectionInlets) PlacePreview(planned);
            else RefreshPlan();
        }

        void PlacePreview(Pos target)
        {
            if(OutletTools)
            {
                requestedBelt=-1;
                if(SnapEnabled && !sellHere && shape==null)
                    target=Conveyor.SnapOutlet(g,editing,target,plannedTurns,plannedRaised);
                if(planned.x==target.x && planned.z==target.z)return;
                planned=target;
                anchored=false;
                RefreshPlan();
                return;
            }
            var cursor=target;
            int parent=Destination;
            if (SnapEnabled && shape==null)
                target=Conveyor.SnapJoint(g,cursor,plannedTurns,editing,parent,plannedRaised,out parent);
            // Fine adjustments can leave the magnet's radius while the new
            // inlet is still in reach. Keep the route until the ends separate.
            if (target==cursor && reconnect>=0 && !Conveyor.OutletLinked(editing,target,plannedTurns,
                Conveyor.Position(g,reconnect),Conveyor.Turns(g,reconnect))) parent=receiver;
            if (Adding) receiver=parent;
            int socket=parent==receiver?-1:parent;
            anchored=target!=cursor;
            if (planned.x==target.x && planned.z==target.z && socket==reconnect) return;
            reconnect=socket;
            planned=target;
            RefreshPlan();
        }

        bool BuildChoice(Rect rect, string name, int price, int stock, bool quick=false)
        {
            bool enough=g.money>=price;
            bool hover=!mobile&&rect.Contains(Event.current.mousePosition);
            Card(rect,quick && stroke!=null?Green:hover?Edge:Tile,10);
            float h=rect.height*.5f;
            var label=new Rect(rect.x,rect.y+1,rect.width,h);
            Center(label,name,FitTitle(name,rect.width-6,rect.width<105?13:15),Cream);
            string cost=SpareLabel(price,stock);
            label.y+=h-2;
            Center(label,cost,FitTitle(cost,rect.width-4,14),enough?Gold:Rose);
            if(quick || !Hit(rect))return false;
            sounds.Play("click");
            return true;
        }

        void Placement()
        {
            float w = Min(W-22, 560), x = (W-w)/2;
            bool narrow = w < 490;
            if (gesture==BeltGesture.Draw) { StrokeSummary(x,w,narrow); return; }
            int price=PlanPrice;
            int blocking=siteToClear==null ? -1 :
                Conveyor.BlockingSection(g,siteToClear,editing,planned,plannedTurns,shape?.parts);
            if(siteToClear!=null && Paint)MarkBuildingSite(siteToClear,blocking<0?Mint:Rose);
            bool fork=!Adding && Conveyor.HasFeeder(g,editing);
            int arm=g.ArmAt(Adding?receiver:editing);
            if(!Restoring && (arm>=0 || (armTools && !fork)))
            {
                var last=stroke!=null && stroke.Count>0 ? stroke.Parts[Sections+stroke.Count-1] : null;
                ArmRadius(Conveyor.End((Pos)last??planned,last?.turns??plannedTurns,false),g.ArmReach,Gold);
            }
            if(ShowInlets)MarkInlets();
            if(!pickBelt)
            {
                if(!pickingSpan && stroke==null) { DrawGrip(); DrawPlus(); }
                if(LineMode)MarkLine();
            }
            if(pickingSpan){SpanPrompt(x,w,narrow);return;}
            if(BuyingLine)
            {
                Card(new Rect(x,146,w,59),Panel,14);
                bool through=Destination>=0;
                Icon(through?"conveyor":"cash",x+11,159,32);
                Text(new Rect(x+53,148,w-61,28),through?"Передача на ленту":"Встроенная приёмка",narrow?15:17,through?Mint:Gold,true);
                Text(new Rect(x+53,174,w-61,23),through?"Груз поедет дальше до приёмки":"Подведи выход к ленте для стыковки",narrow?14:16,Cream);
            }
            else if (Restoring)
            {
                Card(new Rect(x,146,w,59),Panel,14);
                Center(new Rect(x,149,w,28),"Лента в запасе",17,Mint);
                Center(new Rect(x,174,w,23),"Поставь у приёмки бесплатно",15,Cream,false);
            }
            else if(pickBelt)
            {
                Card(new Rect(x,146,w,59),Panel,14);
                Center(new Rect(x,147,w,27),"Куда направить груз?",16,Mint);
                Center(new Rect(x,173,w,24),"Входы лент отмечены номерами",15,Cream,false);
            }
            else if (Adding) ArmControls(x,w,narrow);
            else EditorTools(x,w,narrow);
            if (panel!="place") return;
            Card(new Rect(x, 12, w, 126), Panel, 16);
            Icon("conveyor", x+12, 29, 34);
            string title=Restoring?"Из запаса":BuyingLine?"Новая линия":Adding?"Новая №"+(Sections+1):narrow?"№"+(editing+1)+" из "+Sections:
                "Секция "+(editing+1)+" / "+Sections;
            Text(new Rect(x+54, 16, w-(narrow?230:303), 30),title,narrow?15:19,Cream,true);
            string path=Destination==Conveyor.Local?"Продажа здесь":Destination<0?"В приёмку":"К секции №"+(Destination+1);
            var route=new Rect(x+54,44,w-(narrow?230:303),29);
            bool ready = RouteReady;
            Color routeColor=ready && invalid==null ? Mint : Gold;
            if (SectionInlets)
            {
                route.width=Min(route.width,168);
                Box(route,pickBelt?Green:Tile,8);
                Center(new Rect(route.xMax-24,route.y,24,route.height),">",16,routeColor);
                if (Hit(new Rect(route.x,route.y-6,route.width,41)))
                { SetInletPicker(!pickBelt); sounds.Play("click"); return; }
                route.xMin+=8;
                route.xMax-=24;
            }
            Text(route,path,FitTitle(path,route.width,narrow?14:16),routeColor);
            bool keys = !mobile && !narrow;
            float bw = keys ? 70 : 48, mid = narrow ? 70 : 82;
            var right = new Rect(x+w-10-bw, 23, bw, 46);
            var leftTurn = new Rect(right.x-mid-bw, 23, bw, 46);
            if (Button(leftTurn, keys?"Q":"", "turnLeft")) RotatePlan(-1);
            if (Button(right, keys?"R":"", "turnRight")) RotatePlan(1);
            var snap=new Rect(leftTurn.xMax+2,23,mid-4,46);
            Box(snap,Ink,8);
            Center(new Rect(snap.x,23,snap.width,20),SnapEnabled?"Привязка":"Свободно",narrow?12:13,SnapEnabled?Mint:Faint,false);
            Center(new Rect(snap.x,42,snap.width,26),Conveyor.Degrees(plannedTurns)+"°",17,Cream);
            if(Hit(snap)){ToggleSnap();sounds.Play("click");return;}

            float nav=narrow?36:45, gap=narrow?5:7;
            if(Button(new Rect(x+10,81,nav,44),"<",null,false,editing>0,20)){SelectSection(editing-1,keepDraft:true);return;}
            if(Button(new Rect(x+10+nav+gap,81,nav,44),">",null,false,editing<Sections-1,20)){SelectSection(editing+1,keepDraft:true);return;}
            float bx=x+10+2*(nav+gap),room=w-20-2*nav-4*gap;
            float dock=room*.31f, choice=(room-dock)*.5f;
            string dockText=pickBelt?"Назад":!OutletTools?"Стыковка":Destination>=0?"Продавать":"На ленту";
            if(Button(new Rect(bx,81,dock,44),dockText,null,pickBelt,true,FitTitle(dockText,dock-4,narrow?13:16)))
            {
                if(pickBelt)SetInletPicker(false);
                else if(OutletTools)ToggleOutlet();
                else DockPlan(true);
                return;
            }
            var add=new Rect(bx+dock+gap,81,choice,44);
            if (Paint) extendButton=add;
            var separate=new Rect(add.xMax+gap,81,choice,44);
            if(LineMode)
            {
                LineChoices(add,separate,narrow);
            }
            else if(Adding)
            {
                Center(new Rect(add.x,add.y,choice,23),"Баланс",14,Faint,false);
                Center(new Rect(add.x,add.y+20,choice,24),Cash(g.money),narrow?13:16,g.money>=price?Gold:Rose);
            }
            else if(BuildChoice(add,Repairable?"Вставить":fork?"+ Ветка":"+ Секция",price,s.spareBelts,!fork && CanDraw)){NewSection();return;}
            if(BuyingLine)
            {
                if(Button(separate,"К секциям",null,false,true,narrow?13:15)){SelectSection(Sections-1);return;}
            }
            else if(!Restoring && !LineMode && BuildChoice(separate,"+ Линия",Conveyor.LinePrice(g),s.spareLines)){NewLine();return;}

            if (stroke!=null) { StrokeSummary(x,w,narrow); return; }
            float y = H-131;
            Card(new Rect(x, y, w, 118), Panel, 16);
            bool shortOnCash = Adding && g.money < price;
            string status = gesture==BeltGesture.Trim ? "Снято  ·  "+taken+"     "+SpareLabel(0,s.spareBelts) :
                strokeError!=null ? strokeError :
                pickBelt ? pickError??(OutletTools?"Выбери вход другой ленты":"Нажми на номер секции") :
                shortOnCash ? "Не хватает "+Cash(price-g.money) : invalid ??
                (splitAt>=0 ? (splitAt==0?"Выход не достаёт до приёмки":"Разрыв у секции №"+(splitAt+1)) :
                !joined ? (Destination==-1 ? "Выход не достаёт до приёмки" : "Нет стыка с секцией №"+(Destination+1)) :
                breaksLine ? "Одна из веток отсоединится" : !ready ? "Разрыв дальше по линии" :
                gapAfter>=0 ? "Соединит секции №"+(receiver+1)+" и №"+(gapAfter+1) :
                ChangeOutlet&&Destination>=0 ? "Передача на секцию №"+(Destination+1) :
                ChangeOutlet ? "Продажа на конце ленты" :
                LineMode ? HeightScope :
                shape!=null ? "Выбрано секций  ·  "+shape.Count :
                reconnect>=0 ? "Новый стык с секцией №"+(reconnect+1) :
                plannedRaised ? "Проход под лентой  ·  2,4 м" :
                Adding && price==0 ? "Из запаса  ·  Бесплатно" :
                BuyingLine ? "Место подходит  ·  Останется "+Cash(g.money-price) :
                LocalOutlet ? "Лента со своей приёмкой" : "Путь до приёмки открыт");
            string help = pickBelt ? "Нажми на номер входа или выбери ленту на карте" :
                movingPlan && spinning ? "Отпусти, чтобы зафиксировать угол" :
                movingPlan && planDragged ? (CanDropPlan ?
                    "Отпусти, чтобы поставить":"Тяни к краю для прокрутки") :
                shortOnCash ? "Уже купленные секции сохранены" :
                SectionInlets && (invalid!=null || !joined || breaksLine) && !Repairable ? "Нажми «Стыковка» или выбери номер входа" :
                invalid!=null ? "Поверни ленту или выбери другое место" :
                stepAside ? "При установке персонаж отойдёт в сторону" :
                ChangeOutlet && Destination>=0 && ready ? "Оплата после доставки в приёмку" :
                ChangeOutlet && Destination==Conveyor.Local ? "Дальше по ленте груз не поедет" :
                Repairable && !joined ? "«Вставить» — вернуть секцию из запаса" :
                gapAfter>=0 ? "После установки груз снова поедет" :
                !joined ? (OutletTools?"Подведи выход к ленте или включи продажу":"Нажми «Стыковка» для подбора места") :
                !ready ? "Груз остановится на разрыве" :
                editMode==EditMode.Snake ? "Тяни край ленты — звенья пойдут следом" :
                LineMode ? (spanEnd>=0 ? "Перенос и поворот действуют на всю линию" : "Тяни за любую секцию  ·  «Участок» для части линии") :
                CanDraw && fork ? "Тяни «+», чтобы добавить ветку" :
                CanDraw ? (Conveyor.CanTrim(g,editing) ? "Тяни «+» или зажми «+ Секция» / «Снять»" :
                    "Тяни «+» или зажми «+ Секция»") :
                Destination==Conveyor.Local ? "«На ленту» — передавать груз дальше" :
                Adding ? (keys?"E — поставить  ·  ":"")+"Дальше "+SpareLabel(Conveyor.AfterNextPrice(g),Max(1,s.spareBelts-1)) :
                narrow ? "Тяни за круг для поворота  ·  Градусы — привязка" :
                "Тяни круг для поворота  ·  Нажми на угол, чтобы "+(magnet?"отключить":"включить")+" привязку";
            Center(new Rect(x+4,y+2,w-8,32),status,FitTitle(status,w-12,narrow?14:17),
                invalid!=null||shortOnCash||pickError!=null||strokeError!=null?Rose:ready?Mint:Gold);
            bool showSite=siteToClear!=null && !pickBelt && invalid==null;
            if(showSite)help=gear[siteToClear].name+"  ·  "+(blocking<0?"Свободно":"Мешает секция №"+(blocking+1));
            Center(new Rect(x+5,y+31,w-10,24),help,FitTitle(help,w-12,narrow?13:15),showSite?(blocking<0?Mint:Rose):Cream,false);
            float gapX=narrow?5:8,area=w-20-3*gapX;
            float stopW=area*(LineMode?.18f:.204f), mapW=area*(LineMode?.15f:.188f), liftW=area*(LineMode?.40f:.27f);
            var stop=new Rect(x+10,y+60,stopW,44);
            var map=new Rect(stop.xMax+gapX,stop.yMax-44,mapW,44);
            var lift=new Rect(map.xMax+gapX,stop.y,liftW,44);
            var apply=new Rect(lift.xMax+gapX,stop.y,area-stopW-mapW-liftW,44);
            string action=Adding&&price>0?"Купить  "+Cash(price):
                ChangeOutlet&&Destination>=0?"Соединить":LineMode?"Применить":"Установить";
            string toggle=(plannedRaised?"Опустить":"Поднять")+(keys?"  H":"");
            bool idle=!movingPlan && (AtRest || GroupAtRest());
            if (idle)
            {
                if (CanUndoTrim)
                {
                    if (Button(stop,"Вернуть",null,false,true,narrow?13:14, cue:null)) { UndoTrim(); return; }
                }
                else map.xMin=stop.xMin;
            }
            else if(Button(stop,Adding&&!BuyingLine?"Готово":"Отмена",null,false,true,narrow?13:14)){Show("");return;}
            if(Button(map,"Карта",null,false,true,narrow?13:15)){movingPlan=false; Show("locate"); return;}
            if(LineMode) LineHeightButtons(lift,narrow);
            else if(Button(lift,toggle,null,plannedRaised,true,FitTitle(toggle,lift.width-6,narrow?13:15))){ToggleBridge();return;}
            if (idle)
            {
                if (Button(apply,"Готово",null,true)) Show("");
            }
            else if(Button(apply,action,null,true,CanInstall&&!confirmRemoval,FitTitle(action,apply.width-6,narrow?13:16), cue:null))Install();
        }
    }
}
