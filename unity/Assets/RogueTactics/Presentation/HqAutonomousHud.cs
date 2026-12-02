using System.Globalization;
using System.Linq;
using RogueTactics.Core.G1;
using UnityEngine;
using UnityEngine.UI;

namespace RogueTactics.Presentation
{
    public sealed partial class MobileG1View
    {
        private Text optionalMemoCaption;
        private string previousRoomSummary;
        private BattleCheckpointStore.HistoryEntry[] journalEntries;
        private const int HistoryPageSize=10;
        private int historyPage;
        private bool recoveredFloorSave;
        private RectTransform terminalTransportReserve;
        private Text terminalTransportResult;
        private bool AutonomousProduct=>HqWorld && ExplorationEnabled && !DeveloperMode;
        private bool NormalJournal=>modalObject.activeSelf && !showingResults && !referenceSettingsOpen &&
            (expandedKnownMap==null || !expandedKnownMap.gameObject.activeSelf);
        private bool RecordMemoVisible=>AutonomousProduct && NormalJournal && !Session.Started;
        private bool PreparedMemoVisible=>AutonomousProduct && presentationSettings.showPredictionMemo && !Session.Started &&
            !IsExploring && !enteringEncounter && !policyEditing && !modalObject.activeSelf;

        private void BuildAutonomousHud()
        {
            if(!ExplorationEnabled)return;
            terminalTransportReserve=Rect(SafeRoot,"Terminal transport reserve",0,0,104,48);
            terminalTransportReserve.gameObject.AddComponent<Image>().color=Color.clear;
            terminalTransportResult=Label(terminalTransportReserve,"Terminal result","",0,2,104,44,12,TextAnchor.MiddleCenter);
            if(HqWorld)Frame(terminalTransportReserve,new Color(.045f,.085f,.14f,.92f),new Color(Gold.r,Gold.g,Gold.b,.8f),10);
            var resultOutline=terminalTransportResult.gameObject.AddComponent<Outline>();
            resultOutline.effectColor=new Color(.025f,.045f,.08f,.95f);resultOutline.effectDistance=new Vector2(1,-1);
            terminalTransportReserve.gameObject.SetActive(false);
            MakeButton(SafeRoot,"RetryEncounter","同じ戦い",0,0,104,48,RetryCurrentEncounter,13);
            StyleReferenceButton("RetryEncounter",HudSymbol.Reset,new Color(.62f,.74f,.84f));
            buttons["RetryEncounter"].gameObject.SetActive(false);
            MakeButton(SafeRoot,"NewExpedition","新しい遠征",0,0,104,48,BeginNewExpedition,15);
            StyleReferenceButton("NewExpedition",HudSymbol.Compass,Gold);
            PrimaryFill("NewExpedition");
            buttons["NewExpedition"].gameObject.SetActive(false);
            MakeButton(SafeRoot,"AbandonExpedition","遠征をやめる",0,0,104,48,AbandonExpedition,13);
            StyleReferenceButton("AbandonExpedition",HudSymbol.Close,new Color(.62f,.74f,.84f));
            buttons["AbandonExpedition"].gameObject.SetActive(false);
            MakeButton(SafeRoot,"CancelAbandon","戻る",0,0,104,48,()=>{confirmAbandon=false;ExpeditionSaveError=false;Refresh();},13);
            StyleReferenceButton("CancelAbandon",HudSymbol.Reset,new Color(.62f,.74f,.84f));
            buttons["CancelAbandon"].gameObject.SetActive(false);
            MakeButton(modal,"RecordCompare","戦いの記録",218,6,134,48,()=>OpenDetails(true),13);
            MakeButton(modal,"RecordRetry","もう一度試す",190,570,162,48,()=>{CloseReferenceMemo();modalObject.SetActive(false);SyncReferenceModal();if(CanRetryFloor)RetryCurrentEncounter();else ResetBaseline();},13);
            StyleReferenceButton("RecordCompare",HudSymbol.Compare,Gold);
            StyleReferenceButton("RecordRetry",HudSymbol.Reset,new Color(.62f,.74f,.84f));
            optionalMemoCaption=Label(modal,"Optional memo","メモ（任意）",18,438,334,22,12,TextAnchor.MiddleLeft);
        }
        private void CloseReferenceMemo()
        {
            if(!AutonomousProduct)return;
            Prediction.DeactivateInputField();
            if(Prediction.transform.parent!=setup)Prediction.transform.SetParent(setup,false);
            Prediction.gameObject.SetActive(false);
        }
        private bool ApplyAutonomousKeyboard(bool editing)
        {
            if(!RecordMemoVisible && !PreparedMemoVisible)return false;
            var input=Prediction.GetComponent<RectTransform>();
            input.anchoredPosition=RecordMemoVisible?new Vector2(18,-(modal.rect.height-166)):new Vector2(12,-(SafeRoot.rect.height-204));
            if(editing)input.position=SafeRoot.TransformPoint(new Vector3(RecordMemoVisible?18:12,-100,0));
            return true;
        }
        private void LayoutAutonomousJournal()
        {
            if(!AutonomousProduct || optionalMemoCaption==null)return;
            var record=modalObject.activeSelf && !referenceSettingsOpen &&
                (expandedKnownMap==null || !expandedKnownMap.gameObject.activeSelf);
            var canReview=Session.Trials.Count>0;
            buttons["RecordCompare"].gameObject.SetActive(record && !showingResults && canReview);
            buttons["RecordRetry"].gameObject.SetActive(record && canReview && !expeditionAbandoned);
            buttons["RecordCompare"].interactable=canReview && !Busy;
            buttons["RecordRetry"].interactable=canReview && !Busy;
            var w=SafeRoot.rect.width;var height=modal.rect.height;
            if(record && !showingResults)
            {
                height=Mathf.Clamp(54+Mathf.Min(280,modalText.preferredHeight)+(RecordMemoVisible?204:126),RecordMemoVisible?320:260,SafeRoot.rect.height-90);
                modal.sizeDelta=new Vector2(w-20,height);modal.anchoredPosition=new Vector2(10,-(SafeRoot.rect.height-height)/2);
                detailsViewport.sizeDelta=new Vector2(w-56,height-(RecordMemoVisible?258:180));
                ResizeButton("Close",18,height-58,w-56);
                ReferenceText(headline,46,8,canReview?w-220:w-84,36,20,TextAnchor.MiddleLeft);
            }
            if(record && showingResults)detailsViewport.sizeDelta=new Vector2(w-56,height-180);
            if(record && !showingResults && canReview)
            {
                ReferenceText(headline,46,8,w-220,36,20,TextAnchor.MiddleLeft);
                PositionReferenceAction("RecordCompare",w-172,6,134,"戦いの記録");
            }
            if(record && canReview && !expeditionAbandoned)
            {
                var width=(w-64)/2;
                ResizeButton("Close",18,height-58,width);
                PositionReferenceAction("RecordRetry",26+width,height-58,width,CanRetryFloor?"この階の最初から":"もう一度試す");
            }
            optionalMemoCaption.gameObject.SetActive(RecordMemoVisible);
            if(RecordMemoVisible || PreparedMemoVisible)
            {
                var parent=RecordMemoVisible?modal:SafeRoot;
                if(Prediction.transform.parent!=parent)Prediction.transform.SetParent(parent,false);
                Prediction.gameObject.SetActive(true);
                var width=w-(RecordMemoVisible?56:24);
                var placeholder=Prediction.placeholder.GetComponent<Text>();
                placeholder.text=RecordMemoVisible?"気になったことをメモ（任意）":"自分の予想（任意）";
                Prediction.GetComponent<RectTransform>().sizeDelta=new Vector2(width,44);
                Prediction.textComponent.rectTransform.sizeDelta=new Vector2(width-20,40);
                placeholder.rectTransform.sizeDelta=new Vector2(width-20,40);
                if(RecordMemoVisible)
                {
                    ReferenceText(optionalMemoCaption,18,height-190,w-56,22,12,TextAnchor.MiddleLeft);
                    detailsViewport.sizeDelta=new Vector2(w-56,height-258);
                }
                ApplyAutonomousKeyboard(Prediction.isFocused && TouchScreenKeyboard.isSupported);
            }
            else if(Prediction.gameObject.activeSelf || Prediction.transform.parent!=setup)CloseReferenceMemo();
            if(record)
            {
                var paged=!showingResults && HasHistoryPages;
                var overflow=paged || modalText.preferredHeight>detailsViewport.rect.height+1;
                buttons["RecordUp"].gameObject.SetActive(overflow);
                buttons["RecordDown"].gameObject.SetActive(overflow);
                buttons["RecordUp"].GetComponentInChildren<Text>().text=paged?"前へ":"上へ";
                buttons["RecordDown"].GetComponentInChildren<Text>().text=paged?"次へ":"下へ";
                buttons["RecordUp"].interactable=!paged || historyPage>0;
                buttons["RecordDown"].interactable=!paged || (historyPage+1)*HistoryPageSize<journalEntries.Length;
                ResizeButton("RecordUp",18,height-112,52);ResizeButton("RecordDown",76,height-112,52);
                if(!showingResults)PositionReferenceAction("PresentationSettings",overflow?134:18,height-112,overflow?w-172:w-56,"表示設定");
            }
        }
        private bool HasHistoryPages=>journalEntries!=null && journalEntries.Length>HistoryPageSize;

        private bool ChangeHistoryPage(int direction)
        {
            if(!AutonomousProduct || !NormalJournal || !HasHistoryPages)return false;
            historyPage=Mathf.Clamp(historyPage+direction,0,(journalEntries.Length-1)/HistoryPageSize);
            DescribeAutonomousRecord(false);
            LayoutDetails();
            detailsViewport.GetComponent<ScrollRect>().verticalNormalizedPosition=1;
            return true;
        }

        private void RefreshPreviousRoomRecord()
        {
            previousRoomSummary=null;
            if(!AutonomousProduct || battleStore==null || Session.Started ||
                !battleStore.TryReadHistory(out var entries))return;
            var entry=entries.FirstOrDefault(item=>item.floor==Session.FloorNumber && item.room==Session.RoomId);
            if(entry==null)return;
            var note=(entry.note??"").Replace("\r"," ").Replace("\n"," ").Trim();
            var elements=StringInfo.ParseCombiningCharacters(note);
            if(elements.Length>9)note=note.Substring(0,elements[8])+"…";
            var label=entry.rules==BattleCheckpointStore.HistoryRules?"前回":"旧規則";
            previousRoomSummary=label+" "+PolicyLabels[(Preference)entry.policy].Short+" · "+HistoryOutcome(entry)+
                (note.Length==0?"":" · 予想 "+note);
        }

        private void RefreshAutonomousHud()
        {
            if(terminalTransportReserve!=null)
                terminalTransportReserve.gameObject.SetActive(AutonomousProduct && terminalSeen && !IsExploring && !modalObject.activeSelf && Session.Replay.State.Outcome==Outcome.Victory);
            if(buttons.ContainsKey("RetryEncounter"))
            {
                var showResultActions=AutonomousProduct && terminalSeen && !Busy && !IsExploring && !modalObject.activeSelf;
                var canStartFresh=ExpeditionCleared || expeditionAbandoned;
                buttons["RetryEncounter"].gameObject.SetActive(showResultActions && !canStartFresh && !confirmAbandon);
                buttons["AbandonExpedition"].gameObject.SetActive(CanAbandonExpedition);
                buttons["CancelAbandon"].gameObject.SetActive(CanAbandonExpedition && confirmAbandon);
                if(CanAbandonExpedition)
                {
                    var width=(SafeRoot.rect.width-30)/2;
                    PositionReferenceAction("AbandonExpedition",12,SafeRoot.rect.height-112,width,
                        confirmAbandon?"進行を消して終了":"遠征をやめる");
                    if(confirmAbandon)PositionReferenceAction("CancelAbandon",18+width,SafeRoot.rect.height-112,width,"戻る");
                }
                buttons["NewExpedition"].gameObject.SetActive(showResultActions && canStartFresh);
                if(showResultActions && canStartFresh)
                {
                    PositionReferenceAction("NewExpedition",12,SafeRoot.rect.height-58,SafeRoot.rect.width-140,"新しい遠征");
                    CenterPrimaryAction("NewExpedition");
                }
                var retryWidth=CanRetryFloor?SafeRoot.rect.width-24:110;
                PositionReferenceAction("RetryEncounter",12,SafeRoot.rect.height-58,retryWidth,CanRetryFloor?"この階の最初から":"同じ戦い");
                if(CanRetryFloor)CenterPrimaryAction("RetryEncounter");
            }
            if(!AutonomousProduct)return;
            buttons["PolicyShortcut"].gameObject.SetActive(false);
            cardValues[policyCompanion.Id].transform.parent.Find("Name").GetComponent<Text>().text=
                Session.Started?policyCompanion.Name:policyCompanion.Name+"・方針";
            buttons["Policy"].interactable=!Session.Started;
            if(!Session.Started)
            {
                SafeRoot.Find("Boundary").GetComponent<Text>().text=recoveredFloorSave?"再開できず、階の最初に戻りました":previousRoomSummary ?? (Session.FloorNumber==2 && Session.EncounterIndex==0?
                    "モモが新しい戦い方を覚えた":"仲間は自動で戦う・方針はモモから");
                PositionReferenceAction("Start",12,0,SafeRoot.rect.width-24,"仲間に任せて戦う");
                CenterPrimaryAction("Start");
                if(policyEditing){setup.sizeDelta=new Vector2(SafeRoot.rect.width,104);setup.anchoredPosition=new Vector2(0,270);}
            }
            if(terminalSeen)
            {
                buttons["Compare"].gameObject.SetActive(false);buttons["Reset"].gameObject.SetActive(false);
                if(!IsExploring)
                {
                    var alive=companionCards.Count(look=>!dead.Contains(look.Id));
                    SafeRoot.Find("Boundary").GetComponent<Text>().text=ExpeditionSaveError?"保存を更新できません。もう一度試してください":(expeditionAbandoned?"遠征を終了しました":confirmAbandon?"現在の遠征を終了しますか？":ExpeditionCleared?"遠征踏破！":Session.Replay.State.Outcome==Outcome.Victory?"勝利":"戦闘終了")+"・"+alive+"人が生還";
                    eventCaption.gameObject.SetActive(false);eventBackdrop.gameObject.SetActive(false);
                    if(buttons.ContainsKey("Explore"))
                    {
                        var w=SafeRoot.rect.width;
                        PositionReferenceAction("Explore",128,SafeRoot.rect.height-58,w-252,"先へ進む");
                        CenterPrimaryAction("Explore");
                        terminalTransportReserve.anchoredPosition=new Vector2(w-116,-(SafeRoot.rect.height-58));
                        terminalTransportResult.text=(Session.Replay.State.Outcome==Outcome.Victory?"勝利":"戦闘終了")+"\n"+alive+"人が生還";
                    }
                }
                else
                {
                    var moving=travelRoutine!=null;var w=SafeRoot.rect.width;
                    eventCaption.alignment=TextAnchor.MiddleLeft;
                    eventCaption.rectTransform.anchoredPosition=new Vector2(18,-2);eventCaption.rectTransform.sizeDelta=new Vector2(moving?w-152:w-36,44);
                    eventBackdrop.rectTransform.anchoredPosition=new Vector2(12,0);eventBackdrop.rectTransform.sizeDelta=new Vector2(moving?w-140:w-24,48);
                }
            }
            LayoutAutonomousJournal();RefreshEventShelf();
        }
        private bool historyWriteFailed;
        private void RecordFinishedBattle()
        {
            if(battleStore!=null)historyWriteFailed=!battleStore.TryRecord(Session);
        }

        private void OpenSavedHistory()
        {
            historyPage=0;
            journalEntries=null;
            if(battleStore!=null && battleStore.TryReadHistory(out var entries))journalEntries=entries;
        }

        private static string HistoryOutcome(BattleCheckpointStore.HistoryEntry entry)
            => entry.outcome switch
            {
                nameof(Outcome.Victory) => "勝利",
                nameof(Outcome.Defeat) => "敗北",
                _ => "戦闘終了"
            };

        private static string DescribeRoomBoard(BattleCheckpointStore.HistoryEntry entry)
        {
            var rows=entry.board;
            if(rows==null)
            {
                var room=MobileG1Session.FindHistoryRoom(entry.floor,entry.room);
                if(room!=null)rows=BattleCheckpointStore.CaptureRoomBoard(room);
            }
            if(rows==null || rows.Length!=5 || rows.Any(row=>row==null || row.Length!=5))return "";
            return "\n初期配置　A–D 仲間 / X–Z 敵\n"+string.Join("\n",rows.Select(row=>
                string.Concat(row.Select(cell=>cell>='A' && cell<='Z'?(char)('Ａ'+cell-'A'):'・'))));
        }

        private string DescribeSavedHistory()
        {
            if(battleStore==null)return "";
            if(journalEntries==null)return "\n\n戦闘履歴を読み込めませんでした。";
            var warning=historyWriteFailed?"\n\n直近の戦闘履歴を保存できませんでした。":"";
            if(journalEntries.Length==0)return warning;
            var page=HasHistoryPages?"  "+(historyPage+1)+" / "+((journalEntries.Length-1)/HistoryPageSize+1):"";
            return warning+"\n\n戦闘履歴（新しい順）"+page+"\n"+string.Join("\n\n",
                journalEntries.Skip(historyPage*HistoryPageSize).Take(HistoryPageSize).Select(entry=>
                entry.floor+"階 · "+entry.room+" · "+PolicyLabels[(Preference)entry.policy].Action+
                " · "+HistoryOutcome(entry)+" · "+entry.survivors+"人生還"+
                (entry.rules==BattleCheckpointStore.HistoryRules?DescribeRoomBoard(entry):"\n昔の規則での記録")+
                (string.IsNullOrWhiteSpace(entry.note)?"":"\n予想："+entry.note)));
        }

        private void DescribeAutonomousRecord(bool trials)
        {
            if(!AutonomousProduct)return;
            if(trials)
            {
                headline.text="戦いの記録";
                modalText.text=string.Join("\n\n",Policies.Where(p=>Session.Trials.ContainsKey(p)).Select(p=>{
                    var t=Session.Trials[p];return "モモが"+PolicyLabels[p].Action+"\n"+
                        (t.Outcome==Outcome.Victory?"勝利":"戦闘終了")+"・"+t.Alive+"人が生還\nHP "+NamedPartyHealth(t.Hp)+
                        (string.IsNullOrWhiteSpace(t.Prediction)?"":"\nメモ："+t.Prediction);
                }));
            }
            else
            {
                headline.text="旅の記録";
                modalText.text="モモの方針："+PolicyLabels[Session.Preference].Action+
                    (!Session.Started || string.IsNullOrWhiteSpace(Prediction.text)?"":"\nメモ："+Prediction.text)+
                    (captions.Count==0?"\n\n仲間の動きや、気になった出来事をここで見返せます。":"\n\n見た出来事\n"+string.Join("\n",captions.Skip(Mathf.Max(0,captions.Count-6))))+DescribeSavedHistory();
            }
        }
    }
}
