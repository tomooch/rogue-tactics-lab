using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RogueTactics.Core;
using RogueTactics.Core.Exploration;
using RogueTactics.Core.G1;
using UnityEngine;
using UnityEngine.UI;

namespace RogueTactics.Presentation
{
    // Gauntlet experiment (Human 2026-10-27): consecutive encounters in later rooms of the same floor.
    // Encounter 0 stays the frozen G1 flow. From encounter 1 on, every living actor's present intent is
    // drawn, auto play stops when Core reports a newly threatened ally, and B's preference can be
    // corrected once per encounter. All of it reads Core; nothing here decides combat.
    public sealed partial class MobileG1View
    {
        private GridPosition battleOrigin;
        private bool crisisActive, enteringEncounter;
        private IReadOnlyList<string> crisisAllies=new string[0];
        private readonly List<MobileRouteGraphic> roundIntents=new List<MobileRouteGraphic>();
        private HudGlyphGraphic nextIntentMark;
        private RectTransform resultBanner;
        private Text resultTitle, resultDetail;
        private int previousResultEncounter=-1, previousSurvivors;
        private readonly List<HudGlyphGraphic> crisisMarks=new List<HudGlyphGraphic>();
        private bool GauntletRules=>ExplorationEnabled && (Session.FloorNumber>1 || Session.EncounterIndex>0);
        private GridPosition Shown(GridPosition core)=>core.Offset(battleOrigin.X,battleOrigin.Y);
        private Vector3 BattleCenter()
            =>new Vector3(2*Cell,HqWorld?-2f-(!DeveloperMode && policyEditing?3.5f:0):-1.4f,2*Cell*DepthSpacing-.4f)+World(battleOrigin);
        public bool CrisisPaused=>crisisActive && Paused && !Auto;
        public IReadOnlyList<string> CrisisAllies=>crisisAllies;

        private void EnsureGauntletUi()
        {
            if(buttons.ContainsKey("Challenge") || !ExplorationEnabled || !HqWorld)return;
            MakeButton(SafeRoot,"Challenge","守り手に挑む",12,0,366,48,ChallengeNextEncounter,15);
            StyleReferenceButton("Challenge",HudSymbol.Swords,Gold);PrimaryFill("Challenge");
            MakeButton(SafeRoot,"Retreat","危険な床から退く",12,0,366,48,RetreatFromWarning,15);
            StyleReferenceButton("Retreat",HudSymbol.Steps,Gold);
            buttons["Retreat"].gameObject.SetActive(false);
            MakeButton(SafeRoot,"Correct","",12,0,366,48,RequestInstruction,13);
            StyleReferenceButton("Correct",HudSymbol.Shield,new Color(1,.46f,.42f));
            PrimaryFill("Correct",new Color(1,.26f,.26f),new Color(1,.66f,.60f));
            EnsureRoundIntentCapacity(Session.Replay.State.Initiative.Count);
            nextIntentMark=Glyph(Field,"Next intent mark",HudSymbol.Swords,0,0,16,Color.white,true,true);nextIntentMark.gameObject.SetActive(false);
            EnsureCrisisMarkCapacity(Session.Replay.State.Units.Count(unit=>!unit.Enemy));
            // Encounter result: a gold banner between the board and the cards. Display only; Core decided the outcome.
            resultBanner=Rect(SafeRoot,"Result banner",12,0,366,66);
            Frame(resultBanner,new Color(.08f,.065f,.03f,.95f),Gold,16).TopFill=new Color(.24f,.17f,.06f,.95f);
            resultBanner.GetComponentInChildren<HudPanelGraphic>().PortraitSurface=true;
            Glyph(resultBanner,"Left star",HudSymbol.Star,20,21,24,Gold,true,true);Glyph(resultBanner,"Right star",HudSymbol.Star,322,21,24,Gold,true,true);
            resultTitle=Label(resultBanner,"Result title","",60,3,246,36,20,TextAnchor.MiddleCenter);resultTitle.fontStyle=FontStyle.Bold;resultTitle.color=new Color(1,.88f,.55f);
            var titleShadow=resultTitle.gameObject.AddComponent<Shadow>();titleShadow.effectColor=new Color(.10f,.05f,0,.95f);titleShadow.effectDistance=new Vector2(1.5f,-1.5f);
            resultDetail=Label(resultBanner,"Result detail","",60,39,246,22,12,TextAnchor.MiddleCenter);
            resultBanner.gameObject.SetActive(false);
            RefreshRoundIntents();
        }
        private void EnsureRoundIntentCapacity(int count)
        {
            while(roundIntents.Count<count)
            {
                var strip=Strip(Field,"Round intent "+roundIntents.Count,Color.white);
                var graphic=strip.GetComponent<MobileRouteGraphic>();
                graphic.Glow=true;
                strip.gameObject.SetActive(false);
                roundIntents.Add(graphic);
            }
        }

        private void EnsureCrisisMarkCapacity(int count)
        {
            while(crisisMarks.Count<count)
            {
                var mark=Glyph(Field,"Crisis mark "+crisisMarks.Count,HudSymbol.Alert,0,0,16,new Color(1,.28f,.26f),true,true);
                mark.rectTransform.pivot=new Vector2(.5f,.5f);
                mark.gameObject.SetActive(false);
                crisisMarks.Add(mark);
            }
        }
        private void RetryCurrentEncounter()
        {
            if(Busy || IsExploring || !terminalSeen || expeditionAbandoned || confirmAbandon)return;
            if(CanRetryFloor){RetryFloor();return;}
            previousResultEncounter=Session.EncounterIndex;
            previousSurvivors=Session.Replay.State.Units.Count(u=>!u.Enemy && u.Alive);
            Auto=false;Paused=false;policyEditing=false;
            Session.Reset();Prediction.text="";ResetProjection();SetComparisonCamera(CameraPitch);
            if(Session.HasReachedAnotherRoom)SaveSettledBattle();else ClearSavedBattle();
        }
        private int NextEncounter=>Session.EncounterIndex+1;
        private bool PartyInRoom(int room)
            =>traveller!=null && traveller.Party.Values.Any(p=>floorMap.RoomAt(p)==room);
        private bool CanChallenge=>ExplorationEnabled && IsExploring && travelRoutine==null && !modalObject.activeSelf &&
            NextEncounter<Session.EncounterCount && PartyInRoom(GauntletRooms.Room[NextEncounter]);
        public bool ChallengeAvailable=>CanChallenge;

        public void ChallengeNextEncounter()
        {
            if(!CanChallenge || enteringEncounter)return;
            StartCoroutine(EnterEncounter(NextEncounter));
        }
        private IEnumerator EnterEncounter(int index)
        {
            enteringEncounter=true;
            var from=pawns.ToDictionary(p=>p.Key,p=>p.Value.position);var cameraFrom=FieldCamera.transform.position;
            var widthFrom=currentCameraWidth;
            var recovered=UseVictoryRecovery?(traveller.VictoryRestApplied?traveller.Health:
                PartyRecovery.AfterVictory(Session.Replay.State,25)):null;
            traveller.Cancel();traveller=null;IsExploring=false;TravelSelection=null;selectedFloorMarker.gameObject.SetActive(false);
            if(floorSpring!=null)floorSpring.gameObject.SetActive(false);
            battleOrigin=GauntletRooms.Origin(floorMap,index);
            Session.LoadEncounter(index,recovered);Auto=false;Paused=false;policyEditing=false;Prediction.text="";ResetProjection();
            SetComparisonCamera(CameraPitch);var cameraTo=FieldCamera.transform.position;var widthTo=currentCameraWidth;
            // Allies walk into the room's formation; guardians rise where Core placed them.
            visualTweenActive=true;
            foreach(var u in Session.Replay.State.Units)pawns[u.Id].gameObject.SetActive(true);
            for(var t=0f;t<1;t+=Time.deltaTime/.6f)
            {
                var k=t*t*(3-2*t);
                foreach(var u in Session.Replay.State.Units)
                {
                    var to=World(positions[u.Id]);
                    pawns[u.Id].position=u.Enemy?to+Vector3.down*(1-k)*1.2f:Vector3.Lerp(from[u.Id],to,k);
                }
                FieldCamera.transform.position=ReducedMotion?cameraTo:Vector3.Lerp(cameraFrom,cameraTo,k);
                SetCameraWidth(ReducedMotion?widthTo:Mathf.Lerp(widthFrom,widthTo,1-(1-t)*(1-t)));
                RefreshActors();
                yield return null;
            }
            visualTweenActive=false;FieldCamera.transform.position=cameraTo;SetCameraWidth(widthTo);enteringEncounter=false;Refresh();
            SaveSettledBattle();
        }
        private bool interruptRequested;
        private string directedAlly="", directedEnemy="";
        private RectTransform instructionOverlay, instructionSheet;
        private readonly Dictionary<string,Button> instructionEnemies=new Dictionary<string,Button>();
        private Text instructionSummary, instructionReceipt;
        private string orderedActor="", orderedTarget="", instructionReceiptText="";
        private void SetPendingInstructionReceipt(string actor,string target)
        {
            orderedActor=actor;
            orderedTarget=target;
            instructionReceiptText=HeroName(actor)+" → "+HeroName(target)+" · 次の行動を待っています";
        }

        private void UpdateInstructionReceipt(ResolvedStep step)
        {
            if(orderedActor=="")return;
            if(step.Plan.Actor==orderedActor)
            {
                var hits=step.Events.Where(e=>e.Actor==orderedActor && e.Kind==EventKind.Damage).Sum(e=>e.Amount);
                instructionReceiptText=HeroName(orderedActor)+"への指示："+(step.Plan.Kind==ActionKind.Attack?HeroName(orderedTarget)+"に"+hits+"ダメージ":step.Plan.Kind==ActionKind.Move?"1マス接近した":"進めず待機した");
                orderedActor="";orderedTarget="";
            }
            else if(!step.State.Find(orderedActor).Alive || !step.State.Find(orderedTarget).Alive)
            {
                instructionReceiptText="指示は終了：仲間か対象が戦闘不能になった";
                orderedActor="";orderedTarget="";
            }
        }
        public bool InstructionOpen=>instructionOverlay!=null && instructionOverlay.gameObject.activeSelf;
        private string requestedInstructionAlly="";
        private bool retreatRequested;
        public void RequestInstruction()=>RequestInstructionForAlly("");
        private void RequestInstructionForAlly(string ally)
        {
            if(!Session.Started || terminalSeen || IsExploring || Session.Replay.CorrectionsLeft<1 || InstructionOpen || interruptRequested || retreatRequested)return;
            requestedInstructionAlly=ally;interruptRequested=true;Auto=false;
            // Finish the already resolved action's presentation before exposing any new state.
            Paused=false;if(!Busy)OpenInstruction();Refresh();
        }
        private void OpenInstruction()
        {
            interruptRequested=false;
            if(terminalSeen || Session.Replay.State.Outcome!=Outcome.Active)return;
            Paused=true;directedAlly=requestedInstructionAlly!="" && Session.Replay.State.Find(requestedInstructionAlly).Alive?requestedInstructionAlly:"";directedEnemy="";requestedInstructionAlly="";
            instructionOverlay.gameObject.SetActive(true);instructionOverlay.SetAsLastSibling();RefreshInstruction();Canvas.ForceUpdateCanvases();
        }
        private void EnsureInstructionUi()
        {
            if(instructionOverlay!=null)return;
            foreach(var look in companionCards)
            {
                var id=look.Id;
                var card=cardValues[id].transform.parent.GetComponent<RectTransform>();
                MakeButton(card,"DirectCard"+id,"",0,0,card.rect.width,144,()=>RequestInstructionForAlly(id),12);
                var direct=buttons["DirectCard"+id];direct.GetComponent<Image>().color=Color.clear;
                direct.transition=Selectable.Transition.None;direct.gameObject.SetActive(false);
            }

            MakeButton(SafeRoot,"Interrupt","指示する · 残り1回（顔からも）",12,0,366,48,RequestInstruction,16);
            StyleReferenceButton("Interrupt",HudSymbol.Swords,Gold);
            var receiptRoot=Rect(SafeRoot,"Instruction receipt panel",12,0,366,48);
            Frame(receiptRoot,new Color(.045f,.085f,.12f,.95f),new Color(.45f,.57f,.66f),10);
            instructionReceipt=Label(receiptRoot,"Instruction receipt","",8,0,350,48,13,TextAnchor.MiddleCenter);
            instructionOverlay=Rect(SafeRoot,"Instruction overlay",0,0,390,844);
            instructionOverlay.gameObject.AddComponent<Image>().color=new Color(0,0,0,.15f);
            instructionSheet=Rect(instructionOverlay,"Instruction sheet",10,0,370,320);
            instructionSheet.gameObject.AddComponent<Image>().color=new Color(.045f,.085f,.12f,1);
            Frame(instructionSheet,new Color(.045f,.085f,.12f,1),new Color(.45f,.57f,.66f),14);
            Label(instructionSheet,"Heading","仲間に一手を託す",16,6,338,40,19);
            Label(instructionSheet,"Help","仲間と狙う相手を選ぶ · 残り1回",16,40,338,24,12);
            for(var i=0;i<companionCards.Length;i++)
            {
                var look=companionCards[i];var id=look.Id;
                MakeButton(instructionSheet,"DirectAlly"+id,look.Name,16+i*85,72,80,76,()=>{directedAlly=id;RefreshInstruction();},15);
                var button=buttons["DirectAlly"+id];
                var portrait=Rect(button.transform,"Approved face",4,3,42,54).gameObject.AddComponent<RawImage>();
                var art=CharacterArt[look.ArtSlot];portrait.texture=art;
                var uw=.5f*42/54*art.height/art.width;portrait.uvRect=new Rect(.5f-uw/2,.43f,uw,.5f);portrait.raycastTarget=false;
                var name=button.transform.Find("Label").GetComponent<Text>();name.fontSize=12;name.rectTransform.anchoredPosition=new Vector2(2,-49);name.rectTransform.sizeDelta=new Vector2(76,25);
                Label(button.transform,"HP", "",47,9,31,40,10,TextAnchor.MiddleCenter);
            }
            instructionSummary=Label(instructionSheet,"Selection","",16,223,338,40,12);
            MakeButton(instructionSheet,"DirectCancel","やめて任せる",16,266,164,44,CancelInstruction,15);
            MakeButton(instructionSheet,"DirectConfirm","この一手を託す",190,266,164,44,ConfirmInstruction,15);
            instructionOverlay.gameObject.SetActive(false);
        }
        private void LayoutInstructionSheet()
        {
            var extraHeight=instructionSheet.sizeDelta.y-320;
            instructionSheet.anchoredPosition=new Vector2(10,-(SafeRoot.rect.height-330-extraHeight));
        }

        private void RefreshInstructionEnemies()
        {
            var enemies=Session.Replay.State.Units.Where(unit=>unit.Enemy).ToArray();
            foreach(var entry in instructionEnemies)
                if(!enemies.Any(enemy=>enemy.Id==entry.Key))entry.Value.gameObject.SetActive(false);
            var plans=Session.Replay.Intents().ToDictionary(plan=>plan.Actor);
            for(var i=0;i<enemies.Length;i++)
            {
                var enemy=enemies[i];
                var id=enemy.Id;
                var key="DirectEnemy"+id;
                if(!instructionEnemies.TryGetValue(id,out var button))
                {
                    MakeButton(instructionSheet,key,HeroName(id),16,158,164,60,()=>{directedEnemy=id;RefreshInstruction();},15);
                    button=buttons[key];
                    instructionEnemies.Add(id,button);
                    var face=Rect(button.transform,"Spirit portrait",6,3,38,38).gameObject.AddComponent<SpiritPortraitGraphic>();
                    face.raycastTarget=false;
                    var label=button.transform.Find("Label").GetComponent<Text>();
                    label.fontSize=11;label.rectTransform.anchoredPosition=new Vector2(46,-2);label.rectTransform.sizeDelta=new Vector2(114,56);
                }
                var portrait=button.GetComponentInChildren<SpiritPortraitGraphic>();
                var appearance=HqCreature.AppearanceOf(enemy);
                portrait.Kind=appearance.Kind;portrait.Alt=appearance.Alternate;portrait.SetVerticesDirty();
                button.GetComponent<RectTransform>().anchoredPosition=new Vector2(16+i%2*174,-(158+i/2*66));
                button.gameObject.SetActive(true);
                button.interactable=enemy.Alive;
                button.GetComponent<Image>().color=id==directedEnemy?new Color(.4f,.3f,.10f):new Color(.12f,.24f,.26f);
                plans.TryGetValue(id,out var plan);
                var intentText=!enemy.Alive?"戦闘不能":plan==null?"待機":PlanName(plan.Kind)+(plan.Target!=""?"→"+HeroName(plan.Target):"");
                button.transform.Find("Label").GetComponent<Text>().text=HeroName(id)+"  HP "+enemy.Hp+"\n"+intentText;
            }
            var extraHeight=Mathf.Max(0,(enemies.Length-1)/2)*66;
            instructionSheet.sizeDelta=new Vector2(370,320+extraHeight);
            instructionSummary.rectTransform.anchoredPosition=new Vector2(16,-(223+extraHeight));
            buttons["DirectCancel"].GetComponent<RectTransform>().anchoredPosition=new Vector2(16,-(266+extraHeight));
            buttons["DirectConfirm"].GetComponent<RectTransform>().anchoredPosition=new Vector2(190,-(266+extraHeight));
            LayoutInstructionSheet();
        }

        private void RefreshInstruction()
        {
            foreach(var look in companionCards)
            {var id=look.Id;var b=buttons["DirectAlly"+id];var u=Session.Replay.State.Find(id);b.interactable=u.Alive;b.transform.Find("HP").GetComponent<Text>().text="HP\n"+u.Hp;b.GetComponent<Image>().color=id==directedAlly?new Color(.4f,.3f,.10f):new Color(.12f,.24f,.26f);}
            RefreshInstructionEnemies();
            buttons["DirectConfirm"].interactable=directedAlly!="" && directedEnemy!="";
            instructionSummary.text=directedAlly==""?"誰に一手を託しますか？\n確定するまで回数は減りません":directedEnemy==""?HeroName(directedAlly)+"が狙う相手を選んでください":"";
            var usual=directedAlly==""?null:Session.Replay.Intents().FirstOrDefault(plan=>plan.Actor==directedAlly);
            instructionSheet.Find("Help").GetComponent<Text>().text=usual==null?"仲間と狙う相手を選ぶ · 残り1回":"現在の自動行動："+HeroName(directedAlly)+" · "+PlanName(usual.Kind)+(usual.Target!=""?" → "+HeroName(usual.Target):"");
            buttons["DirectConfirm"].transform.Find("Label").GetComponent<Text>().text="この一手を託す";
            if(directedAlly!="" && directedEnemy!="")
            {
                var p=Rules.Preview(Session.Replay.State,new Command(Session.Preference),directedAlly,directedEnemy);
                var same=usual!=null && usual.Kind==p.Kind && (p.Kind==ActionKind.Move?usual.Destination.Equals(p.Destination):p.Kind==ActionKind.Maintain || usual.Target==p.Target);
                if(same)buttons["DirectConfirm"].transform.Find("Label").GetComponent<Text>().text="同じ一手を指定";
                var action=p.Kind==ActionKind.Attack?"攻撃":p.Kind==ActionKind.Move?"1マス接近":"進路が塞がれて待機";
                instructionSummary.text=HeroName(directedAlly)+" → "+HeroName(directedEnemy)+"：今なら"+action+"\n"+(same?"今の自動行動と同じです。":"次の1行動だけ変更。")+"順番までに状況は変わります。";
            }
            RefreshCompanionReasons();
            RefreshRoundIntents();
        }
        private void CancelInstruction()
        {instructionOverlay.gameObject.SetActive(false);Paused=false;Auto=true;Refresh();RefreshGauntletUi();Next();}
        private void ConfirmInstruction()
        {
            if(directedAlly=="" || directedEnemy=="" || Busy)return;
            Session.TargetOnce(directedAlly,directedEnemy);
            PlayHaptic();
            sfx?.Play(Sfx.Cue.UiCorrect);
            SaveSettledBattle();
            SetPendingInstructionReceipt(directedAlly,directedEnemy);
            AddTargetOrderCaption(directedAlly,directedEnemy);
            CancelInstruction();
        }
        private void AddTargetOrderCaption(string actor,string target)
            => captions.Add(HeroName(actor)+"に指示："+HeroName(target)+"を狙う（次の1行動）");

        private IReadOnlyList<Plan> CurrentVisibleIntents()
        {
            if(!InstructionOpen)return Session.Replay.Intents();
            if(directedAlly=="" || directedEnemy=="")return System.Array.Empty<Plan>();
            return new[]{Rules.Preview(Session.Replay.State,new Command(Session.Preference),directedAlly,directedEnemy)};
        }

        private void RefreshRoundIntents()
        {
            if(nextIntentMark==null)return;
            var show=GauntletRules && Session.Started && !Busy && !terminalSeen && !modalObject.activeSelf && !IsExploring;
            var plans=(show || InstructionOpen)?CurrentVisibleIntents():System.Array.Empty<Plan>();
            EnsureRoundIntentCapacity(plans.Count);
            nextIntentMark.gameObject.SetActive(false);
            for(var i=0;i<roundIntents.Count;i++)
            {
                var g=roundIntents[i];
                var active=i<plans.Count && (plans[i].Kind==ActionKind.Move || plans[i].Target!="");
                g.gameObject.SetActive(active);if(!active)continue;
                var p=plans[i];var actor=Session.Replay.State.Find(p.Actor);
                // First actor is the next to move: solid and bright. Later ones are dashed and fainter: still their
                // present intent, not a forecast.
                var tint=actor.Enemy?new Color(1,.40f,.38f):new Color(.42f,.84f,1);tint.a=i==0?1:.58f;g.color=tint;g.Dashed=i>0;
                // An arc from the actor's upper body to the target (or destination cell): who acts on whom reads at a glance.
                var from=BodyRect(positions[p.Actor]);var start=new Vector2(from.center.x,from.yMax-from.height*.32f);
                var move=p.Kind==ActionKind.Move;Vector2 end;
                if(move)end=Point(Shown(p.Destination),.05f);
                else{var target=BodyRect(positions[p.Target]);end=new Vector2(target.center.x,target.yMax-target.height*.38f);}
                var span=end-start;if(span.sqrMagnitude<64){g.gameObject.SetActive(false);continue;}
                var lift=Mathf.Clamp(span.magnitude*(move?.28f:.5f),move?14:26,70);var control=(start+end)/2+Vector2.up*lift;
                var arc=new Vector2[18];
                for(var k=0;k<arc.Length;k++){var t=k/(arc.Length-1f);arc[k]=(1-t)*(1-t)*start+2*(1-t)*t*control+t*t*end;}
                g.rectTransform.anchoredPosition=Vector2.zero;g.rectTransform.sizeDelta=Field.rect.size;g.SetPath(arc);
                if(i>0)continue;
                g.transform.SetAsLastSibling();
                // The next actor's action kind sits on its arc's apex as a gem.
                var apex=.25f*start+.5f*control+.25f*end;
                nextIntentMark.Symbol=p.Kind==ActionKind.Attack?HudSymbol.Swords:p.Kind==ActionKind.Heal?HudSymbol.Heal:p.Kind==ActionKind.Protect?HudSymbol.Shield:HudSymbol.Steps;
                nextIntentMark.color=actor.Enemy?new Color(.95f,.32f,.30f):new Color(.30f,.66f,.98f);nextIntentMark.SetVerticesDirty();
                nextIntentMark.rectTransform.anchoredPosition=apex+new Vector2(-8,8);nextIntentMark.gameObject.SetActive(true);nextIntentMark.transform.SetAsLastSibling();
            }
        }
        private bool CanRetreat=>Session.Started && !IsExploring && !terminalSeen && guardianWarningShown &&
            Session.Replay.State.Outcome==Outcome.Active && Session.Replay.CorrectionsLeft>0 &&
            Session.Replay.State.Telegraphed.Count>0 && !modalObject.activeSelf && !InstructionOpen && !interruptRequested;

        private void RetreatFromWarning()
        {
            if(!CanRetreat || retreatRequested)return;
            if(Busy)
            {
                retreatRequested=true;
                Paused=false;
                Refresh();
                RefreshGauntletUi();
                return;
            }
            CommitRetreat();
            Refresh();SaveSettledBattle();Next();
        }

        private void CommitRetreat()
        {
            retreatRequested=false;
            Session.RetreatOnce();
            PlayHaptic();
            sfx?.Play(Sfx.Cue.UiCorrect);
            Paused=false;Auto=true;
        }

        private void RefreshGauntletUi()
        {
            if(!ExplorationEnabled || !HqWorld || DeveloperMode)return;
            EnsureGauntletUi();EnsureInstructionUi();
            var w=SafeRoot.rect.width;var h=SafeRoot.rect.height;
            var challenge=buttons["Challenge"];challenge.gameObject.SetActive(CanChallenge && !enteringEncounter);
            if(challenge.gameObject.activeSelf)PositionReferenceAction("Challenge",12,h-268,w-24,"守り手に挑む（"+(NextEncounter+1)+" / "+Session.EncounterCount+"戦目）");
            instructionOverlay.sizeDelta=SafeRoot.rect.size;
            LayoutInstructionSheet();
            var canDirect=Session.Started && !terminalSeen && !IsExploring && !modalObject.activeSelf && Session.Replay.CorrectionsLeft>0 && !retreatRequested;
            buttons["Interrupt"].gameObject.SetActive(canDirect);
            foreach(var look in companionCards)
            {
                var id=look.Id;
                var direct=buttons["DirectCard"+id];
                direct.gameObject.SetActive(canDirect && !interruptRequested && !InstructionOpen && !dead.Contains(id));
                direct.GetComponent<RectTransform>().sizeDelta=direct.transform.parent.GetComponent<RectTransform>().rect.size;
            }

            buttons["Retreat"].gameObject.SetActive(CanRetreat);
            buttons["Retreat"].interactable=!retreatRequested;
            if(CanRetreat)PositionReferenceAction("Retreat",12,h-268,w-24,retreatRequested?"いまの行動後に退きます":"危険な床から退く · 残り1回");
            PositionReferenceAction("Interrupt",12,h-(CanRetreat?322:268),w-24,interruptRequested?"行動が終わるのを待っています…":"指示する · 残り1回（顔からも）");
            buttons["Interrupt"].interactable=!interruptRequested;
            instructionReceipt.transform.parent.GetComponent<RectTransform>().anchoredPosition=new Vector2(12,-(h-268));
            instructionReceipt.text=instructionReceiptText;
            instructionReceipt.transform.parent.gameObject.SetActive(instructionReceiptText!="" && !terminalSeen && !IsExploring && !InstructionOpen && !modalObject.activeSelf);
            var correct=buttons["Correct"];correct.gameObject.SetActive(false);
            if(correct.gameObject.activeSelf)
            {
                var names=string.Join("・",crisisAllies.Select(HeroName));
                PositionReferenceAction("Correct",12,h-268,w-24,names+"が危ない！ モモを「"+PolicyLabels[Policies.First(preference=>preference!=Session.Preference)].Action+"」に変える（残り1回）");
                correct.transform.Find("Label").GetComponent<Text>().fontSize=12;
            }
            var alive=companionCards.Count(look=>!dead.Contains(look.Id));
            var result=terminalSeen && !IsExploring && !Busy && !modalObject.activeSelf && Session.Started;
            resultBanner.gameObject.SetActive(result);
            if(result)
            {
                var hasReceipt=instructionReceiptText!="";
                var bannerHeight=hasReceipt?88:66;
                resultBanner.anchoredPosition=new Vector2(12,-(h-218-bannerHeight));resultBanner.sizeDelta=new Vector2(w-24,bannerHeight);
                resultBanner.Find("Right star").GetComponent<RectTransform>().anchoredPosition=new Vector2(w-24-44,-21);
                var won=Session.Replay.State.Outcome==Outcome.Victory;var final=won && Session.EncounterCount>1 && Session.EncounterIndex==Session.EncounterCount-1;
                resultTitle.text=won?"勝利！":"戦闘終了";resultTitle.rectTransform.sizeDelta=new Vector2(w-24-120,36);
                resultDetail.text=(final?Session.EncounterCount+"つの戦いを越えた・":"")+alive+"人が生還"+(previousResultEncounter==Session.EncounterIndex?"（前回"+previousSurvivors+"人）":"")+(hasReceipt?"\n"+instructionReceiptText:"");
                resultDetail.rectTransform.anchoredPosition=new Vector2(12,-39);
                resultDetail.rectTransform.sizeDelta=new Vector2(w-48,hasReceipt?44:22);
            }
            RefreshEventShelf();
            EnsureCrisisMarkCapacity(crisisAllies.Count);
            var pulse=1+.12f*Mathf.Sin(Time.unscaledTime*6);
            for(var i=0;i<crisisMarks.Count;i++)
            {
                var mark=crisisMarks[i];var on=CrisisPaused && !Busy && !modalObject.activeSelf && i<crisisAllies.Count && positions.ContainsKey(crisisAllies[i]);
                mark.gameObject.SetActive(on);if(!on)continue;
                var body=BodyRect(positions[crisisAllies[i]]);mark.rectTransform.anchoredPosition=new Vector2(body.center.x,body.yMax+16);
                mark.rectTransform.localScale=Vector3.one*pulse;mark.transform.SetAsLastSibling();
            }
            if(Session.EncounterIndex>0 || IsExploring)
            {
                var boundary=SafeRoot.Find("Boundary").GetComponent<Text>();
                if(CrisisPaused)boundary.text="危機で停止中：変えるか、そのまま再開する";
                else if(CanChallenge)boundary.text="守り手の気配がする部屋だ";
                else if(Session.EncounterCount>1 && Session.EncounterIndex==Session.EncounterCount-1 && terminalSeen && Session.Replay.State.Outcome==Outcome.Victory)boundary.text=Session.EncounterCount+"つの戦いを越えた！";
                else if(GauntletRules && !Session.Started)boundary.text=(Session.EncounterIndex+1)+"戦目：モモの方針を選んで託す";
                else if(CanRetreat && Paused)boundary.text="守護者が危険な床を予告した";
                else if(GauntletRules && Session.Started && !terminalSeen)
                    boundary.text=Session.Replay.CorrectionsLeft>0?"修正 残り1回・任意に指示できる":"修正を使いました · 仲間を見守る";
            }
        }
    }
}
