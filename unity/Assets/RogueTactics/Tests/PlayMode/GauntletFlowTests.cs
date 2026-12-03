using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RogueTactics.Core;
using RogueTactics.Core.Exploration;
using RogueTactics.Core.G1;
using RogueTactics.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RogueTactics.Tests
{
    // Gauntlet experiment: later rooms hold new encounters on the same field.
    public class GauntletFlowTests
    {
        private static void Press(MobileG1View view,string id)
        {
            Canvas.ForceUpdateCanvases();
            var button=view.Button(id);Assert.That(button.gameObject.activeInHierarchy && button.interactable,Is.True,id);
            var rect=button.GetComponent<RectTransform>();var canvas=button.GetComponentInParent<Canvas>();
            var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,rect.TransformPoint(rect.rect.center))};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Assert.That(hits.Count,Is.GreaterThan(0),id);
            Assert.That(hits[0].gameObject,Is.EqualTo(button.gameObject),id+" is not covered");Assert.That(rect.rect.height,Is.GreaterThanOrEqualTo(44));
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }
        private static void Tap(MobileG1View view,GridPosition target)
        {
            var v=view.FieldCamera.WorldToViewportPoint(new Vector3(target.X*2.5f,0,target.Y*2.5f));
            Assert.That(v.x,Is.InRange(.01f,.99f),"Requested known floor must really be on screen");Assert.That(v.y,Is.InRange(.01f,.99f));
            var local=new Vector3(v.x*view.Field.rect.width,(v.y-1)*view.Field.rect.height,0);
            var canvas=view.Field.GetComponentInParent<Canvas>();var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,view.Field.TransformPoint(local))};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Assert.That(hits.Count,Is.GreaterThan(0));
            Assert.That(hits[0].gameObject,Is.EqualTo(view.Field.gameObject),"Touch reaches real world surface, not a hidden control");
            ExecuteEvents.Execute(view.Field.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            Assert.That(view.TravelAnimating,Is.True,"Known corridor tap starts autonomous party traversal");
            Assert.That(view.TravelSelection,Is.EqualTo(target),"Only the accepted known selection is marked");
            var marker=GameObject.Find("Chosen known floor").GetComponent<LineRenderer>();
            Assert.That(marker.positionCount,Is.EqualTo(4));
            var center=Enumerable.Range(0,4).Select(marker.GetPosition).Aggregate(Vector3.zero,(a,p)=>a+p)/4;
            Assert.That(Vector3.Distance(center,new Vector3(target.X*2.5f,.04f,target.Y*2.5f)),Is.LessThan(.001f));
        }
        private static IEnumerator Capture(string name)
        {
            Canvas.ForceUpdateCanvases();yield return null;yield return null;
            var previous=RenderTexture.active;RenderTexture.active=Camera.main.targetTexture;var image=new Texture2D(390,844,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,390,844),0,0);image.Apply();var directory=Path.GetFullPath("Logs/hq/private");Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());RenderTexture.active=previous;Object.Destroy(image);
        }
        private static bool Touchable(MobileG1View view,GridPosition target)
        {
            var v=view.FieldCamera.WorldToViewportPoint(new Vector3(target.X*2.5f,0,target.Y*2.5f));
            if(v.x<=.01f || v.x>=.99f || v.y<=.01f || v.y>=.99f)return false;
            var canvas=view.Field.GetComponentInParent<Canvas>();var local=new Vector3(v.x*view.Field.rect.width,(v.y-1)*view.Field.rect.height,0);
            var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,view.Field.TransformPoint(local))};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);return hits.Count>0 && hits[0].gameObject==view.Field.gameObject;
        }
        // Human placed the known map in the lower right (2026-10-27); wherever it sits it must never hide the cast:
        // over an actor it turns see-through.
        private static void AssertMapClearOfCast(MobileG1View view,string when)
        {
            var map=(RectTransform)view.SafeRoot.Find("Explored floor map");if(!map.gameObject.activeInHierarchy)return;
            var corners=new Vector3[4];map.GetWorldCorners(corners);var field=view.Field.rect;
            Vector2 Normalized(Vector3 world){var local=(Vector2)view.Field.InverseTransformPoint(world);return new Vector2((local.x-field.xMin)/field.width,(local.y-field.yMin)/field.height);}
            var a=Normalized(corners[0]);var b=Normalized(corners[2]);var mapRect=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
            foreach(var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.gameObject.activeInHierarchy && (r.name=="Private approved static skin" || r.name=="Fixture slime")))
            {
                var points=renderer.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v=>(Vector2)view.FieldCamera.WorldToViewportPoint(renderer.transform.TransformPoint(v))).ToArray();
                var body=Rect.MinMaxRect(points.Min(p=>p.x),points.Min(p=>p.y),points.Max(p=>p.x),points.Max(p=>p.y));
                if(mapRect.Overlaps(body))Assert.That(view.KnownMapAlpha,Is.LessThanOrEqualTo(.35f),"Known map hides "+renderer.transform.parent.name+" at "+when);
            }
        }
        private static IEnumerator WalkTo(MobileG1View view,GridPosition destination,System.Func<bool> arrived=null)
        {
            arrived??=()=>view.Exploration.Party.Values.Contains(destination);
            var attempts=0;
            while(!arrived() && attempts++<60)
            {
                var floor=view.Exploration;var paths=floor.Party.Values.Select(p=>floor.Map.Path(p,destination)).Where(p=>p.Count>0).OrderBy(p=>p.Count).ToArray();
                Assert.That(paths,Is.Not.Empty);var occupied=floor.Party.Values.ToArray();var known=new HashSet<GridPosition>(floor.KnownCells);
                // Itinerary knowledge belongs to the test, never the UI: each actual
                // instruction must hit an already-seen, unobscured on-screen tile.
                var targets=paths[0].Skip(1).Take(5).Where(p=>known.Contains(p) && !occupied.Contains(p) && Touchable(view,p)).Reverse().ToArray();
                Assert.That(targets,Is.Not.Empty,"Known route must have an unobscured touch target");
                Tap(view,targets[0]);var deadline=Time.realtimeSinceStartup+30;
                while(view.TravelAnimating && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.TravelAnimating,Is.False);yield return null;
            }
            Assert.That(arrived(),Is.True,"Party reaches its goal through the visible field");
        }
        private static IEnumerator WaitBattle(MobileG1View view,bool stopAtCrisis)
        {
            var deadline=Time.realtimeSinceStartup+120;
            while(Time.realtimeSinceStartup<deadline && (view.Busy || view.Session.Replay.State.Outcome==Outcome.Active) && !(stopAtCrisis && view.CrisisPaused))yield return null;
        }
        private static IEnumerator WaitForFirstAction(MobileG1View view)
        {
            var deadline=Time.realtimeSinceStartup+5;
            while(view.Session.Replay.State.Step==0 && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(view.Session.Replay.State.Step,Is.EqualTo(1));
        }
        private static IEnumerator Encounter(MobileG1View view,int index,Preference start)
        {
            var room=view.Exploration.Map.Rooms[GauntletRooms.Room[index]];
            yield return new WaitForSecondsRealtime(1);yield return Capture("gauntlet-"+(index+1)+"-explore");
            yield return WalkTo(view,room.Center);
            Assert.That(view.ChallengeAvailable,Is.True,"A guardian room offers the next fight");
            yield return Capture("gauntlet-"+(index+1)+"-challenge");Press(view,"Challenge");
            var deadline=Time.realtimeSinceStartup+5;while(view.IsExploring || view.Session.EncounterIndex!=index || view.Busy)if(Time.realtimeSinceStartup>deadline)break;else yield return null;
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That(view.Session.EncounterIndex,Is.EqualTo(index));Assert.That(view.IsExploring,Is.False);
            var origin=GauntletRooms.Origin(view.Exploration==null?new FloorMap():view.Exploration.Map,index);
            foreach(var u in view.Session.Replay.State.Units)
            {var at=GameObject.Find("Fixture "+u.Id).transform.position;Assert.That(Vector3.Distance(at,new Vector3((u.Position.X+origin.X)*2.5f,0,(u.Position.Y+origin.Y)*2.5f)),Is.LessThan(.01f),u.Id+" stands on its room cell");}
            view.Select(start);AssertMapClearOfCast(view,"encounter "+(index+1)+" setup");yield return Capture("gauntlet-"+(index+1)+"-setup");
            Press(view,"Start");yield return new WaitForSecondsRealtime(.2f);
            Press(view,"Interrupt");
            var stopDeadline=Time.realtimeSinceStartup+10;
            while(!view.InstructionOpen && Time.realtimeSinceStartup<stopDeadline)yield return null;
            Assert.That(view.InstructionOpen,Is.True);Assert.That(view.Busy,Is.False);
            var state=view.Session.Replay.State.Serialize();yield return new WaitForSecondsRealtime(.3f);
            Assert.That(view.Session.Replay.State.Serialize(),Is.EqualTo(state));
            Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(1));
            yield return Capture("instruction-"+index+"-choose");
            Press(view,"DirectCancel");Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(1));
            yield return null;Press(view,"Interrupt");
            stopDeadline=Time.realtimeSinceStartup+10;
            while(!view.InstructionOpen && Time.realtimeSinceStartup<stopDeadline)yield return null;
            Assert.That(view.InstructionOpen,Is.True);
            yield return null;yield return null; // Let the reopened canvas submit its graphics before the next real click.
            var ally=view.Session.Replay.State.Units.First(u=>!u.Enemy && u.Alive).Id;
            var enemy=view.Session.Replay.State.Units.First(u=>u.Enemy && u.Alive).Id;
            Press(view,"DirectAlly"+ally);Press(view,"DirectEnemy"+enemy);
            var selection=view.SafeRoot.Find("Instruction overlay/Instruction sheet/Selection").GetComponent<Text>().text;
            Assert.That(selection,Does.Contain("今なら"));Assert.That(selection,Does.Contain("状況は変わります"));
            var routes=Object.FindObjectsByType<MobileRouteGraphic>(FindObjectsSortMode.None).Count(g=>g.name.StartsWith("Round intent") && g.gameObject.activeInHierarchy);
            Assert.That(routes,Is.LessThanOrEqualTo(1),"Only the chosen instruction is drawn while deciding");
            yield return Capture("instruction-"+index+"-confirm");
            Press(view,"DirectConfirm");Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(0));
            Assert.That(view.SafeRoot.Find("Instruction receipt panel/Instruction receipt").GetComponent<Text>().text,Does.Contain("待っています"));
            var receipt=view.SafeRoot.Find("Instruction receipt panel/Instruction receipt").GetComponent<Text>();
            var receiptDeadline=Time.realtimeSinceStartup+30;
            while((receipt.text.Contains("待っています") || receipt.text.Contains("実行中")) && Time.realtimeSinceStartup<receiptDeadline)yield return null;
            Assert.That(receipt.text,Does.Not.Contain("待っています"),"Confirmed instruction receives an observed outcome");
            Assert.That(receipt.text,Does.Contain("指示"));
            yield return Capture("instruction-"+index+"-outcome");
            yield return WaitBattle(view,false);
            Assert.That(view.Busy,Is.False);Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
            Assert.That(view.CrisisPaused,Is.False,"No forced crisis interruption");
            yield return null; // HUD Update follows the final presentation coroutine.
            Canvas.ForceUpdateCanvases();
            var resultDetail=view.SafeRoot.Find("Result banner/Result detail").GetComponent<Text>();
            Assert.That(resultDetail.text,Does.Contain(receipt.text),"The observed instruction outcome survives the victory transition");
            Canvas.ForceUpdateCanvases();
            var resultTitle=view.SafeRoot.Find("Result banner/Result title").GetComponent<Text>();
            Assert.That(resultTitle.cachedTextGenerator.vertexCount,Is.GreaterThan(0),"Victory title must actually render, not only contain text");
            AssertMapClearOfCast(view,"encounter "+(index+1));yield return Capture("gauntlet-"+(index+1)+"-end");
        }
        [UnityTest]
        public IEnumerator CompanionHealthNumbersHaveRenderedGlyphsAtPhoneScales()
        {
            yield return SceneManager.LoadSceneAsync("HqExploration");yield return null;yield return null;
            var view=Object.FindFirstObjectByType<MobileG1View>();
            Camera.main.targetTexture=new RenderTexture(390,844,24);
            view.SetTestSafeArea(new Rect(0,34,390,763),390,844);yield return null;
            Canvas.ForceUpdateCanvases();
            foreach(var id in new[]{"A","D","C","B"})
            {
                var label=view.SafeRoot.Find("Companion portraits/Companion "+id+"/Actual HP").GetComponent<Text>();
                Assert.That(label.text,Does.StartWith("HP "));
                Assert.That(label.cachedTextGenerator.vertexCount,Is.GreaterThan(0),"Actual health must create visible glyphs, not merely hold text");
                Assert.That(label.preferredHeight,Is.LessThanOrEqualTo(label.rectTransform.rect.height));
                foreach(var scale in new[]{1f,2f,3f})
                {
                    var settings=label.GetGenerationSettings(label.rectTransform.rect.size);settings.scaleFactor=scale;
                    using(var generator=new TextGenerator())
                    {generator.Populate(label.text,settings);Assert.That(generator.vertexCount,Is.GreaterThan(0),id+" health glyphs at "+scale+"x");}
                }
            }
            yield return Capture("health-number-layout");
        }
        // Diagnostic only: preserve the conservative readability gate. Real material/sorting,
        // no replacement shader, camera change, alpha threshold or acceptance threshold.
        [UnityTest,Timeout(120000)]
        public IEnumerator InitialActorRenderedContributionDiagnostic()
        {
            var oldTime=Time.timeScale;
            try
            {
                foreach(var scene in new[]{"MobileG1","HqExploration"})
                {
                    yield return SceneManager.LoadSceneAsync(scene);yield return null;yield return null;
                    var view=Object.FindFirstObjectByType<MobileG1View>();
                    view.SetTestSafeArea(new Rect(0,34,390,763),390,844);
                    Time.timeScale=0;
                    view.enabled=false; // Freeze unscaled breathing at its actual rendered pose.
                    var ambients=Object.FindObjectsByType<HqAmbient>(FindObjectsSortMode.None).Where(a=>a.enabled).ToArray();
                    foreach(var ambient in ambients)ambient.enabled=false;
                    yield return null;yield return null;
                    var bodies=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                        .Where(r=>r.enabled && r.gameObject.activeInHierarchy &&
                            (r.name=="Private approved static skin" || r.name=="Fixture slime"))
                        .OrderBy(r=>r.transform.parent.name).ToArray();
                    Assert.That(bodies.Length,Is.EqualTo(6));
                    var directory=Path.GetFullPath("Logs/hq/private/occlusion-"+scene);Directory.CreateDirectory(directory);
                    Color32[] Read(string name)
                    {
                        var previous=RenderTexture.active;RenderTexture.active=view.FieldCamera.targetTexture;
                        var image=new Texture2D(RenderTexture.active.width,RenderTexture.active.height,TextureFormat.RGB24,false);
                        image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();
                        var pixels=image.GetPixels32();File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());
                        RenderTexture.active=previous;Object.Destroy(image);return pixels;
                    }
                    bool Different(Color32 a,Color32 b)=>Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Abs(a.g-b.g),Mathf.Abs(a.b-b.b))>3;
                    var full=Read("full");yield return null;yield return null;var repeated=Read("repeat");
                    var csv=new List<string>{"actor,isolated_contribution_pixels,visible_contribution_pixels,hidden_contribution_pixels,unstable_baseline_pixels"};
                    try
                    {
                        foreach(var body in bodies)body.enabled=false;
                        yield return null;yield return null;var background=Read("without-bodies");
                        for(var n=0;n<bodies.Length;n++)
                        {
                            var body=bodies[n];body.enabled=true;yield return null;yield return null;
                            var isolated=Read("isolated-"+n);body.enabled=false;
                            foreach(var other in bodies)if(other!=body)other.enabled=true;
                            yield return null;yield return null;var without=Read("without-"+n);
                            int total=0,visible=0,unstable=0;
                            for(var i=0;i<isolated.Length;i++)if(Different(isolated[i],background[i]))
                            {total++;if(Different(full[i],without[i]))visible++;if(Different(full[i],repeated[i]))unstable++;}
                            csv.Add(body.transform.parent.name+","+total+","+visible+","+(total-visible)+","+unstable);
                            foreach(var other in bodies)other.enabled=false;
                        }
                    }
                    finally {foreach(var body in bodies)body.enabled=true;view.enabled=true;foreach(var ambient in ambients)ambient.enabled=true;}
                    File.WriteAllLines(Path.Combine(directory,"contribution.csv"),csv);
                    Assert.That(view.Session.Replay.State.Step,Is.EqualTo(0),"Diagnostic never advances Core");
                }
            }
            finally {Time.timeScale=oldTime;}
        }
        [UnityTest,Timeout(300000)]
        public IEnumerator FirstEncounterAlternativeInstructionChangesObservedOutcome()
        {
            yield return SceneManager.LoadSceneAsync("HqExploration");yield return null;yield return null;
            var view=Object.FindFirstObjectByType<MobileG1View>();
            var target=new RenderTexture(390,844,24);Camera.main.targetTexture=target;
            view.SetTestSafeArea(new Rect(0,34,390,763),390,844);
            Press(view,"Policy");yield return null;Press(view,"Attack");Press(view,"ClosePolicy");yield return null;
            Press(view,"Start");yield return WaitBattle(view,false);yield return null;
            Assert.That(view.Session.Replay.State.Units.Count(u=>!u.Enemy && u.Alive),Is.EqualTo(3));
            yield return Capture("choice-baseline-three-survivors");
            Press(view,"RetryEncounter");yield return null;yield return null;
            Assert.That(view.Session.Preference,Is.EqualTo(Preference.DirectAttack));
            Assert.That(view.Button("DirectCardC").gameObject.activeSelf,Is.False,"Preparation keeps original card behavior");
            Press(view,"Start");yield return WaitForFirstAction(view);Press(view,"DirectCardC");
            var deadline=Time.realtimeSinceStartup+15;
            while(!view.InstructionOpen && Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(view.InstructionOpen,Is.True);yield return null;yield return null;
            Assert.That(view.SafeRoot.Find("Instruction overlay/Instruction sheet/Help").GetComponent<Text>().text,Does.Contain("ガル"),"Portrait selects the requested living ally after the action boundary");
            Press(view,"DirectEnemyY");
            var reason=view.SafeRoot.Find("Companion portraits/Companion C/Role meaning").GetComponent<Text>();
            Assert.That(reason.text,Is.EqualTo("指示に従う"));
            Assert.That(reason.preferredWidth,Is.LessThanOrEqualTo(reason.rectTransform.rect.width+.1f));
            Assert.That(view.SafeRoot.Find("Instruction overlay/Instruction sheet/Selection").GetComponent<Text>().text,Does.Contain("攻撃"));
            yield return Capture("choice-garu-flower-selection");
            Press(view,"DirectConfirm");yield return WaitBattle(view,false);yield return null;
            Assert.That(view.Session.Replay.State.Units.Count(u=>!u.Enemy && u.Alive),Is.EqualTo(4));
            Assert.That(view.Button("DirectCardC").gameObject.activeSelf,Is.False,"Used instruction cannot be offered again");
            Assert.That(view.SafeRoot.Find("Result banner/Result detail").GetComponent<Text>().text,Does.Contain("ガルへの指示"));
            Assert.That(view.SafeRoot.Find("Result banner/Result detail").GetComponent<Text>().text,Does.Contain("4人が生還（前回3人）"));
            yield return Capture("choice-directed-four-survivors");
        }
        private static IEnumerator ReopenSavedBattle(BattleCheckpointStore store,RenderTexture target,
            System.Action<MobileG1View> opened,bool recovery=false,EncounterState encounter=null)
        {
            yield return SceneManager.LoadSceneAsync("HqExploration");
            var original=SceneManager.GetActiveScene();
            var template=Object.FindFirstObjectByType<MobileG1View>();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Resume with a battle checkpoint"));
            var host=new GameObject("Battle before initialization");
            host.SetActive(false);
            var view=Object.Instantiate(template,host.transform);
            var camera=Object.Instantiate(Camera.main);
            camera.targetTexture=target;
            if(store!=null)view.ConfigureBattlePersistence(store);
            if(encounter!=null)view.ConfigureEncounter(encounter);
            view.UseVictoryRecovery=recovery;
            yield return SceneManager.UnloadSceneAsync(original);
            host.SetActive(true);
            view.SetTestSafeArea(new Rect(0,34,390,763),390,844);
            yield return null;yield return null;
            opened(view);
        }

        [UnityTest]
        public IEnumerator CardsAndInstructionsUseTheCurrentCompanions()
        {
            var baseline=Fixture.Baseline();
            var units=baseline.Units.Where(unit=>unit.Id!="D").Select(unit=>unit.Id=="A"
                ?new Unit(unit.Id,unit.Role,27,unit.Attack,unit.Position):unit);
            var encounter=new EncounterState(5,5,units,baseline.Initiative.Where(id=>id!="D"));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                yield return ReopenSavedBattle(null,target,opened=>view=opened,encounter:encounter);
                var cards=view.SafeRoot.Find("Companion portraits");
                Assert.That(cards.Cast<Transform>().Select(card=>card.name),
                    Is.EqualTo(new[]{"Companion A","Companion C","Companion B"}));
                Assert.That(cards.Find("Companion A/Actual HP").GetComponent<Text>().text,Does.Contain("27"));
                Assert.That(cards.Find("Companion C/Role meaning").GetComponent<Text>().text,Is.EqualTo("連携"));
                Assert.That(cards.Find("Companion C/Approved portrait").GetComponent<RawImage>().texture,
                    Is.SameAs(view.CharacterArt[2]));
                Assert.That(view.Button("Policy").transform,Is.SameAs(cards.Find("Companion B")));
                Press(view,"Policy");yield return null;
                Press(view,"Attack");
                Press(view,"ClosePolicy");yield return null;
                Assert.That(view.Session.Preference,Is.EqualTo(Preference.DirectAttack));

                Press(view,"Start");
                view.RequestInstruction();
                var deadline=Time.realtimeSinceStartup+15;
                while(!view.InstructionOpen && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.InstructionOpen,Is.True);
                yield return null;yield return null;
                Assert.That(view.SafeRoot.Find("Instruction overlay/Instruction sheet/DirectAllyD"),Is.Null);
                Assert.That(view.Field.Find("Discrete actor order/Order D"),Is.Null);
                Press(view,"DirectAllyC");
                Press(view,"DirectEnemyY");
                Press(view,"DirectConfirm");
                Assert.That(view.Session.Replay.Serialize(),Does.Contain("target:C,Y"));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator CarriedHealthRestoresForTheConfiguredParty()
        {
            var encounter=new EncounterState(5,5,new[]{
                new Unit("B",Role.Protector,16,4,new GridPosition(2,2)),
                new Unit("X",Role.Enemy,18,6,new GridPosition(2,3))
            },new[]{"B","X"});
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session(encounter);
            source.LoadEncounter(0,new Dictionary<string,int>{{"B",9}});
            source.Start("モモの残りHP");
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,encounter:encounter);
                Assert.That(view.Paused,Is.True);
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(source.Replay.Hash()));
                Assert.That(view.Session.Replay.State.Find("B").Hp,Is.EqualTo(9));
                // The same data is incomplete for the ordinary four-companion room.
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.Replay.State.Find("B").Hp,Is.EqualTo(16));
                Assert.That(view.SafeRoot.Find("Boundary").GetComponent<Text>().text,Does.Contain("読み込めません"));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator SingleEncounterDefeatRetriesWithItsOwnCompanion()
        {
            var encounter=new EncounterState(5,5,new[]{
                new Unit("B",Role.Protector,1,4,new GridPosition(2,2)),
                new Unit("X",Role.Enemy,18,6,new GridPosition(2,3))
            },new[]{"X","B"});
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                yield return ReopenSavedBattle(null,target,opened=>view=opened,true,encounter);
                Press(view,"Start");
                yield return WaitBattle(view,false);
                yield return null;
                Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Defeat));
                Assert.That(view.Button("AbandonExpedition").gameObject.activeSelf,Is.False);
                Press(view,"RetryEncounter");
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.Replay.State.Serialize(),Is.EqualTo(encounter.Serialize()));
                Assert.That(view.SafeRoot.Find("Companion portraits").childCount,Is.EqualTo(1));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator LaterIntentsStayDashedWhenTheNextActorHasNoRoute()
        {
            var session=new MobileG1Session(5);
            session.LoadEncounter(2);
            session.Select(Preference.DirectAttack);
            session.Start("");
            Assert.That(session.Replay.Preview().Kind,Is.EqualTo(ActionKind.Telegraph));
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(session.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Session.FloorNumber,Is.EqualTo(5));
                Assert.That(view.Session.Started,Is.True);
                yield return null;
                var routes=view.Field.GetComponentsInChildren<MobileRouteGraphic>()
                    .Where(route=>route.name.StartsWith("Round intent")).ToArray();
                Assert.That(routes,Is.Not.Empty);
                Assert.That(routes.All(route=>route.Dashed),Is.True);
                Assert.That(view.Field.Find("Next intent mark").gameObject.activeInHierarchy,Is.False);

                session.Advance();
                Assert.That(session.Replay.Preview().Kind,Is.EqualTo(ActionKind.Move));
                Assert.That(store.TryWrite(session.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                yield return null;
                var first=view.Field.Find("Round intent 0").GetComponent<MobileRouteGraphic>();
                Assert.That(first.gameObject.activeInHierarchy,Is.True);
                Assert.That(first.Dashed,Is.False);
                Assert.That(view.Field.Find("Next intent mark").gameObject.activeInHierarchy,Is.True);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator EnemyAppearanceFollowsItsDefinitionAcrossTheBoardAndHud()
        {
            var allies=Fixture.Baseline().Units.Where(unit=>!unit.Enemy);
            var encounter=new EncounterState(5,5,allies.Concat(new[]{
                new Unit("Y",Role.Enemy,18,6,new GridPosition(2,3)),
                new Unit("alternate-warden",Role.Enemy,14,5,new GridPosition(3,2),EnemyKind.Hunter,alternateAppearance:true)
            }),new[]{"B","Y","A","C","alternate-warden","D"});
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                yield return ReopenSavedBattle(null,target,opened=>view=opened,encounter:encounter);
                void CheckWarden(string id,Color tint,float phase)
                {
                    var pawn=GameObject.Find("Fixture "+id);
                    var animation=pawn.GetComponent<RogueTactics.Presentation.Gfx.HqCreatureAnim>();
                    Assert.That(animation.Phase,Is.EqualTo(phase),id+" animation phase");
                    Assert.That(animation.Tint,Is.EqualTo(tint),id+" effect tint");
                    var marker=pawn.transform.Find("Spirit top/Spirit crown/Warden star/Star heart").GetComponent<Renderer>();
                    var renderedTint=marker.sharedMaterial.GetColor("_Color");
                    Assert.That(Vector4.Distance(renderedTint,tint),Is.LessThan(.001f),id+" rendered star");
                }
                CheckWarden("Y",HqCreature.WardenGold,0);
                CheckWarden("alternate-warden",HqCreature.WardenTeal,1.7f);
                Press(view,"Start");view.RequestInstruction();
                var deadline=Time.realtimeSinceStartup+15;
                while(!view.InstructionOpen && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.InstructionOpen,Is.True);
                yield return null;yield return null;
                var order=view.Field.Find("Discrete actor order");
                Assert.That(order.Find("Order Y/Actor").GetComponent<Text>().text,Is.EqualTo("金"));
                Assert.That(order.Find("Order alternate-warden/Actor").GetComponent<Text>().text,Is.EqualTo("碧"));
                Assert.That(view.Button("DirectEnemyY").GetComponentInChildren<Text>().text,Does.StartWith("金の番兵"));
                Assert.That(view.Button("DirectEnemyalternate-warden").GetComponentInChildren<Text>().text,Does.StartWith("碧の番兵"));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator BattleCameraSettlesBeforeCoreAndReleasesForExploration()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            float Width()=>2*view.FieldCamera.orthographicSize*view.FieldCamera.aspect;
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"settings.json"),"{\"format\":1,\"battleSpeed\":2,\"reduceMotion\":1}");
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(Width(),Is.EqualTo(15).Within(.001f));
                Press(view,"Policy");
                yield return null;
                Press(view,"Attack");
                Press(view,"ClosePolicy");
                yield return null;
                Press(view,"Start");
                Assert.That(view.Session.Replay.State.Step,Is.Zero);
                Assert.That(store.Read(out var preparing),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(preparing.Steps,Is.Zero);
                yield return null;
                Press(view,"Play");
                var pausedWidth=Width();
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(Width(),Is.EqualTo(pausedWidth).Within(.001f));
                Assert.That(view.DisplayedEvents,Is.Empty);
                Press(view,"Play");
                yield return WaitForFirstAction(view);
                Assert.That(Width(),Is.EqualTo(13.5f).Within(.001f));
                var followedRound=false;
                var deadline=Time.realtimeSinceStartup+60;
                while(view.Session.Replay.State.Outcome==Outcome.Active && Time.realtimeSinceStartup<deadline)
                {
                    var position=view.FieldCamera.transform.position;
                    var step=view.Session.Replay.State.Step;
                    yield return null;
                    if((view.FieldCamera.transform.position-position).sqrMagnitude<.000001f)continue;
                    followedRound=true;
                    Assert.That(view.Session.Replay.State.Step,Is.EqualTo(step),"Camera follow finishes before the next Core action");
                }
                Assert.That(followedRound,Is.True,"The selected policy moves the living bounds before a later round");
                yield return WaitBattle(view,false);
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo("85770bb4c9e2c4cd5247a515e15bbdb3995dd6d20d4f44917fae832c109c9c2e"));
                deadline=Time.realtimeSinceStartup+5;
                while(Width()<14.999f && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(Width(),Is.EqualTo(15).Within(.001f));
                Press(view,"Explore");
                deadline=Time.realtimeSinceStartup+5;
                while(!view.IsExploring && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.IsExploring,Is.True);
                Assert.That(Width(),Is.EqualTo(18.75f).Within(.001f));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator PlaybackSettingsPersistAndKeepTheSameDisplayedFight()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"settings.json"),"{");
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.BattlePlaybackRate,Is.EqualTo(1));
                Assert.That(view.ReducedMotion,Is.False);
                var vfx=Object.FindFirstObjectByType<RogueTactics.Presentation.Gfx.HqVfx>();
                vfx.Clear();vfx.Heal(Vector3.zero);
                var ordinaryParticles=vfx.Alive;
                vfx.Clear();
                var timeScale=Time.timeScale;
                var started=Time.realtimeSinceStartup;
                Press(view,"Start");
                yield return WaitBattle(view,false);
                var normalDuration=Time.realtimeSinceStartup-started;
                Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
                Assert.That(view.Busy,Is.False);
                var hash=view.Session.Replay.Hash();
                var events=view.DisplayedEvents.Select(e=>e.Serialize()).ToArray();
                Assert.That(events,Is.EqualTo(view.Session.Replay.Events.Select(e=>e.Serialize())));

                yield return null;
                Press(view,"Details");yield return null;
                Press(view,"PresentationSettings");yield return null;
                Press(view,"BattleSpeed");
                Assert.That(view.Button("BattleSpeed").transform.Find("Label").GetComponent<Text>().text,Does.Contain("2倍"));
                Press(view,"ReduceMotion");
                Assert.That(view.Button("ReduceMotion").transform.Find("Label").GetComponent<Text>().text,Does.EndWith("入"));
                Assert.That(view.Button("Effects").transform.Find("Label").GetComponent<Text>().text,Is.EqualTo("描画：通常"));

                // Create a fresh attempt while retaining the same device settings.
                File.Delete(Path.Combine(folder,"battle.json"));
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.BattlePlaybackRate,Is.EqualTo(2));
                Assert.That(view.ReducedMotion,Is.True);
                vfx=Object.FindFirstObjectByType<RogueTactics.Presentation.Gfx.HqVfx>();
                Assert.That(vfx.ReducedMotion,Is.True);
                vfx.Clear();vfx.Heal(Vector3.zero);
                Assert.That(vfx.Alive,Is.LessThan(ordinaryParticles));
                vfx.Clear();
                Assert.That(Time.timeScale,Is.EqualTo(timeScale));
                Press(view,"Start");yield return null;
                Assert.That(2*view.FieldCamera.orthographicSize*view.FieldCamera.aspect,
                    Is.EqualTo(13.5f).Within(.001f),"Reduced motion takes the final camera frame immediately");
                Press(view,"Play");
                Assert.That(view.Paused,Is.True);
                var pausedState=view.Session.Replay.State.Serialize();
                var pausedCursor=view.DisplayedEvents.Count;
                yield return new WaitForSecondsRealtime(.3f);
                Assert.That(view.Session.Replay.State.Serialize(),Is.EqualTo(pausedState));
                Assert.That(view.DisplayedEvents.Count,Is.EqualTo(pausedCursor));
                started=Time.realtimeSinceStartup;
                Press(view,"Play");
                var impactDeadline=started+15;
                while(!view.DisplayedEvents.Any(e=>e.Kind==EventKind.Damage) && Time.realtimeSinceStartup<impactDeadline)yield return null;
                Assert.That(view.Field.Find("Event number").localScale,Is.EqualTo(Vector3.one),"Reduced motion keeps damage numbers at their regular size");
                yield return WaitBattle(view,false);
                Assert.That(view.Busy,Is.False);
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(hash));
                Assert.That(view.DisplayedEvents.Select(e=>e.Serialize()),Is.EqualTo(events));
                Assert.That(Time.realtimeSinceStartup-started,Is.LessThan(normalDuration*.8f));
                Assert.That(Time.timeScale,Is.EqualTo(timeScale));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator OptionalPredictionMemoCanStayOpenBeforeBattles()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.False);
                Press(view,"Details");yield return null;
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.True,"The default still offers an optional memo in the record");
                Press(view,"PresentationSettings");yield return null;
                Press(view,"PredictionMemo");
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.False);
                Press(view,"Close");yield return null;
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.True);

                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.True);
                Assert.That(view.Prediction.transform.parent,Is.EqualTo(view.SafeRoot));
                Assert.That(view.Prediction.isFocused,Is.False);
                var memo=view.Prediction.GetComponent<RectTransform>();
                var canvas=memo.GetComponentInParent<Canvas>();
                var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,memo.TransformPoint(memo.rect.center))};
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                Assert.That(hits,Is.Not.Empty);
                Assert.That(hits[0].gameObject.GetComponentInParent<InputField>(),Is.EqualTo(view.Prediction));
                view.SendMessage("OnApplicationPause",true);
                Assert.That(store.Read(out _),Is.EqualTo(BattleCheckpointReadStatus.Missing));
                const string prediction="守れば全員で帰れる";
                view.Prediction.text=prediction;
                view.Select(Preference.DirectAttack);
                view.SendMessage("OnApplicationPause",true);
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.Preference,Is.EqualTo(Preference.DirectAttack));
                Assert.That(view.Prediction.text,Is.EqualTo(prediction));
                Press(view,"Policy");yield return null;
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.False);
                Press(view,"ClosePolicy");yield return null;
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.True);
                Assert.That(view.Prediction.text,Is.EqualTo(prediction));
                Press(view,"Start");
                Assert.That(view.Prediction.gameObject.activeInHierarchy,Is.False);
                Assert.That(view.Session.Prediction,Is.EqualTo(prediction));
                Assert.That(store.Read(out var saved),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(saved.Prediction,Is.EqualTo(prediction));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator SoundAndHapticsSettingsPersistAcrossBattleAndExploration()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Press(view,"Details");yield return null;
                Press(view,"PresentationSettings");yield return null;
                var control=view.SafeRoot.Find("Details panel/Sound effect volume/Control").GetComponent<Slider>();
                Assert.That(control.gameObject.activeInHierarchy,Is.True);
                Assert.That(control.value,Is.EqualTo(80));
                control.value=33;
                Assert.That(view.SafeRoot.Find("Details panel/Sound effect volume/Label").GetComponent<Text>().text,Does.EndWith("33"));
                var ambient=view.SafeRoot.Find("Details panel/Ambient sound volume/Control").GetComponent<Slider>();
                Assert.That(ambient.value,Is.EqualTo(60));
                ambient.value=25;
                Assert.That(view.HapticsEnabled,Is.True);
                Press(view,"Haptics");
                Assert.That(view.HapticsEnabled,Is.False);
                Assert.That(view.Button("Haptics").transform.Find("Label").GetComponent<Text>().text,Does.EndWith("切"));

                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Press(view,"Details");yield return null;
                Press(view,"PresentationSettings");yield return null;
                Assert.That(view.SafeRoot.Find("Details panel/Sound effect volume/Control").GetComponent<Slider>().value,Is.EqualTo(33));
                Assert.That(view.SafeRoot.Find("Details panel/Ambient sound volume/Control").GetComponent<Slider>().value,Is.EqualTo(25));
                Assert.That(view.HapticsEnabled,Is.False);
                Assert.That(view.Button("Haptics").transform.Find("Label").GetComponent<Text>().text,Does.EndWith("切"));
                Press(view,"Close");yield return null;
                Press(view,"Start");
                var sources=view.FieldCamera.GetComponents<AudioSource>();
                Assert.That(sources.Length,Is.EqualTo(8));
                Assert.That(sources.Any(source=>source.clip!=null && source.clip.name=="UiEntrust" && Mathf.Approximately(source.volume,.33f)),Is.True);
                var deadline=Time.realtimeSinceStartup+10;
                while(!sources.Any(source=>source.clip!=null && source.clip.name=="HitGuarded") && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(sources.Any(source=>source.clip!=null && source.clip.name=="HitGuarded" && Mathf.Approximately(source.volume,.33f)),Is.True);
                Assert.That(view.DisplayedEvents.Any(e=>e.Kind==EventKind.Damage && (e.Tags&EventTags.Guarded)!=0),Is.True);
                var wind=view.FieldCamera.transform.Find("Wind ambience").GetComponent<AudioSource>();
                yield return null;
                Assert.That(wind.volume,Is.EqualTo(.18f*.25f*.70f).Within(.003f),"The landing briefly ducks the wind bed");
                yield return new WaitForSecondsRealtime(.18f);
                Assert.That(wind.volume,Is.EqualTo(.18f*.25f).Within(.003f));

                yield return WaitBattle(view,false);
                Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
                yield return null;
                Press(view,"Explore");
                Assert.That(view.IsExploring,Is.True);
                yield return new WaitForSecondsRealtime(.72f);
                var bird=view.FieldCamera.transform.Find("Bird ambience").GetComponent<AudioSource>();
                Assert.That(wind.volume,Is.EqualTo(.25f*.25f).Within(.003f));
                Assert.That(bird.volume,Is.GreaterThan(0),"The bird layer is enabled during exploration");
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator SaveNoticeSurvivesAStorageFailureAndClearsAfterRecovery()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var checkpointPath=Path.Combine(folder,"battle.json");
            var store=new BattleCheckpointStore(checkpointPath);
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Directory.CreateDirectory(checkpointPath);
                Assert.That(store.Read(out _),Is.EqualTo(BattleCheckpointReadStatus.Unavailable));
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                var boundary=view.SafeRoot.Find("Boundary").GetComponent<Text>();
                var readNotice=boundary.text;
                Press(view,"Start");
                yield return WaitForFirstAction(view);
                yield return null;
                Assert.That(boundary.isActiveAndEnabled,Is.True);
                var writeNotice=boundary.text;
                Assert.That(new[]{readNotice,writeNotice},
                    Is.EqualTo(new[]{"保存を読み込めませんでした","戦闘を保存できませんでした"}),
                    $"Read notice: {readNotice}; write notice: {writeNotice}");

                Directory.Delete(checkpointPath);
                BattleCheckpoint saved=null;
                var deadline=Time.realtimeSinceStartup+12;
                while(store.Read(out saved)!=BattleCheckpointReadStatus.Loaded && Time.realtimeSinceStartup<deadline)
                    yield return null;
                Assert.That(saved,Is.Not.Null);
                Assert.That(saved.Steps,Is.GreaterThanOrEqualTo(1));
                Assert.That(boundary.text,Does.Not.Contain("保存"));
                Press(view,"Play");
                var expected=new MobileG1Session();
                expected.RestoreBattle(saved);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Paused,Is.True);
                Assert.That(view.Session.Replay.State.Step,Is.EqualTo(saved.Steps));
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(expected.Replay.Hash()));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator ReopenedJournalKeepsGuardAndOrderInEventSequence()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session();
            source.Start("");
            source.Advance();
            source.Advance();
            source.TargetOnce("C","X");
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                for(var elapsed=0;elapsed<2;elapsed++)
                {
                    Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                    yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                    Press(view,"Details");
                    yield return null;
                    var journal=view.SafeRoot.GetComponentsInChildren<Text>().Single(t=>t.text.Contains("見た出来事")).text;
                    Assert.That(journal,Does.Contain("守護でダメージ軽減"));
                    const string order="ガルに指示：金の番兵を狙う（次の1行動）";
                    Assert.That(journal.Split(new[]{order},System.StringSplitOptions.None).Length,Is.EqualTo(2));
                    var last=journal.Substring(journal.LastIndexOf('\n')+1);
                    if(elapsed==0)Assert.That(last,Is.EqualTo(order));
                    else Assert.That(last,Is.Not.EqualTo(order));
                    source.Advance();
                }
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator DiskCheckpointRestoresPausedHudAndTerminalResult()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session();
            source.Select(Preference.DirectAttack);
            source.Start("復元する予想");
            source.Advance();
            source.Advance();
            source.TargetOnce("C","X");
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(source.Replay.Hash()));
                Assert.That(view.DisplayedEvents.Select(e=>e.Serialize()),Is.EqualTo(source.Replay.Events.Select(e=>e.Serialize())));
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.Zero);
                Assert.That(view.Paused,Is.True);
                var receipt=view.SafeRoot.Find("Instruction receipt panel/Instruction receipt").GetComponent<Text>();
                Assert.That(receipt.gameObject.activeInHierarchy,Is.True);
                Assert.That(receipt.text,Does.Contain("ガル"));
                Assert.That(receipt.text,Does.Contain("次の行動を待っています"));
                var ally=source.Replay.State.Find("A");
                Assert.That(ally.Hp,Is.LessThan(ally.MaxHp));
                var hpLabel=view.SafeRoot.Find("Companion portraits/Companion A/Actual HP").GetComponent<Text>();
                Assert.That(hpLabel.text,Is.EqualTo("HP "+ally.Hp+" / "+ally.MaxHp));
                Assert.That(view.Busy,Is.False,"Starting from a checkpoint does not play historical events");
                var previousStep=view.Session.Replay.State.Step;
                Press(view,"Play");
                Assert.That(view.Session.Replay.State.Step,Is.EqualTo(previousStep+1));
                Assert.That(view.Busy,Is.True);
                view.SendMessage("OnApplicationPause",true);
                Assert.That(store.Read(out var saved),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(saved.Steps,Is.EqualTo(previousStep),"Interruption during animation keeps the last fully shown step");

                while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Press(view,"Play");
                yield return WaitBattle(view,false);
                yield return null; // The HUD presents the settled result in LateUpdate.
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(source.Replay.Hash()));
                var liveReceipt=view.SafeRoot.Find("Result banner/Result detail").GetComponent<Text>().text;
                Assert.That(liveReceipt,Does.Contain("ガルへの指示"));
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.SafeRoot.Find("Result banner/Result detail").GetComponent<Text>().text,
                    Is.EqualTo(liveReceipt));
                var records=File.ReadAllText(Path.Combine(folder,"records.json"));
                Assert.That(records,Does.Contain("復元する予想"));
                Assert.That(records.Split(new[]{source.Replay.Hash()},System.StringSplitOptions.None).Length,Is.EqualTo(2));
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(source.Replay.Hash()));

                // Restore a finished battle into a different fresh view as though restarted.
                var finished=new MobileG1Session();
                finished.LoadEncounter(1);
                finished.Start("");
                while(finished.Replay.State.Outcome==Outcome.Active)finished.Advance();
                Assert.That(store.TryWrite(finished.CaptureBattle()),Is.True);
                Camera.main.targetTexture=null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(finished.Replay.Hash()));
                Assert.That(view.Session.EncounterIndex,Is.EqualTo(1));
                var roomOrigin=GauntletRooms.Origin(new FloorMap(),1);
                var position=finished.Replay.State.Find("B").Position.Offset(roomOrigin.X,roomOrigin.Y);
                var pawn=GameObject.Find("Fixture B").transform.position;
                Assert.That(pawn,Is.EqualTo(new Vector3(position.X*2.5f,0,position.Y*2.5f)));
                Assert.That(view.Button("Explore").gameObject.activeInHierarchy,Is.True);
                Assert.That(GameObject.Find("Fixture A"),Is.Null);
                Assert.That(GameObject.Find("Fallen rest A"),Is.Not.Null);
                Assert.That(view.Busy,Is.False,"Starting from a checkpoint does not play historical events");
                Press(view,"Explore");
                var floor=view.Exploration;
                var partyBefore=floor.Party.Values.ToArray();
                var cell=floor.Map.Neighbours(partyBefore[0]).First(p=>!partyBefore.Contains(p) && floor.KnownCells.Contains(p));
                Assert.That(view.EntrustTravel(cell),Is.True);
                var travelDeadline=Time.realtimeSinceStartup+15;
                while(view.TravelAnimating && Time.realtimeSinceStartup<travelDeadline)yield return null;
                Assert.That(view.TravelAnimating,Is.False);
                Assert.That(floor.Party.Values,Is.Not.EqualTo(partyBefore));
                var expected=floor.Capture();
                Assert.That(store.Read(out var afterTravel),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(afterTravel.Floor.Party,Is.EqualTo(expected.Party));
                Camera.main.targetTexture=null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened);
                Assert.That(view.IsExploring,Is.True);
                Assert.That(view.Exploration.Party,Is.EqualTo(expected.Party));
                Assert.That(view.Exploration.KnownCells,Is.EqualTo(expected.KnownCells));
                Assert.That(view.Exploration.DiscoveredRooms,Is.EqualTo(expected.DiscoveredRooms.Count));
                Assert.That(view.Exploration.Health,Is.EqualTo(floor.Health));
                view.ResetBaseline();
                Assert.That(store.Read(out _),Is.EqualTo(BattleCheckpointReadStatus.Missing));
                yield return null;yield return null;
                Press(view,"Start");
                Assert.That(store.Read(out var started),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(started.Steps,Is.Zero);
                view.RequestInstruction();
                var deadline=Time.realtimeSinceStartup+15;
                while(!view.InstructionOpen && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.InstructionOpen,Is.True);
                yield return null;yield return null;
                Press(view,"DirectAllyC");
                Press(view,"DirectEnemyY");
                var instructionStep=view.Session.Replay.State.Step;
                Press(view,"DirectConfirm");
                Assert.That(store.Read(out var instructed),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(instructed.Steps,Is.EqualTo(instructionStep));
                Assert.That(instructed.Input.Target,Is.EqualTo("Y"));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator ExpeditionChallengeCarriesRecoveredHealthThroughStartup()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session();
            source.Select(Preference.DirectAttack);
            source.Start("");
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Press(view,"Explore");
                var recoveryDeadline=Time.realtimeSinceStartup+8;
                while(!view.IsExploring && Time.realtimeSinceStartup<recoveryDeadline)yield return null;
                Assert.That(view.IsExploring,Is.True);
                Assert.That(view.Exploration.Health["A"],Is.EqualTo(10));
                Assert.That(GameObject.Find("Fixture A"),Is.Not.Null);
                Assert.That(store.Read(out var recovered),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(recovered.Floor.VictoryRestApplied,Is.True);
                var map=view.Exploration.Map;
                var room=map.Rooms[1];
                var party=view.Exploration.Party.Keys.Select((id,index)=>
                    new KeyValuePair<string,GridPosition>(id,new GridPosition(room.X+index,room.Y)));
                var floor=new FloorCheckpoint(party,map.Cells,map.Rooms.Select(item=>item.Id),true);
                Assert.That(store.TryWrite(source.CaptureBattle(floor)),Is.True);
                Camera.main.targetTexture=null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Exploration.Health["A"],Is.EqualTo(10));
                Assert.That(view.ChallengeAvailable,Is.True);
                Press(view,"Challenge");
                var deadline=Time.realtimeSinceStartup+15;
                while((!view.Button("Start").gameObject.activeInHierarchy || !view.Button("Start").interactable) && Time.realtimeSinceStartup<deadline)yield return null;
                yield return null;yield return null;
                Assert.That(view.Session.EncounterIndex,Is.EqualTo(1));
                Assert.That(view.Session.Replay.State.Find("A").Hp,Is.EqualTo(10));
                var card=view.SafeRoot.Find("Companion portraits/Companion A/Actual HP").GetComponent<Text>();
                Assert.That(card.text,Is.EqualTo("HP 10 / 18"));
                Assert.That(store.Read(out var roomEntry),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(roomEntry.EncounterIndex,Is.EqualTo(1));
                Assert.That(roomEntry.Started,Is.False);
                view.Select(Preference.ProtectAnchor);
                view.Prediction.text="入口でシロを守る";
                view.SendMessage("OnApplicationPause",true);
                yield return ReopenSavedBattle(new BattleCheckpointStore(Path.Combine(folder,"battle.json")),target,opened=>view=opened,true);
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.EncounterIndex,Is.EqualTo(1));
                Assert.That(view.Session.Preference,Is.EqualTo(Preference.ProtectAnchor));
                Assert.That(view.Prediction.text,Is.EqualTo("入口でシロを守る"));
                Assert.That(view.Session.Replay.State.Find("A").Hp,Is.EqualTo(10));
                var entryHash=view.Session.Replay.Hash();
                Press(view,"Start");
                Assert.That(store.Read(out var checkpoint),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(checkpoint.EntryHealth["A"],Is.EqualTo(10));
                view.gameObject.SetActive(false);
                Camera.main.targetTexture=null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(entryHash));
                Assert.That(view.Paused,Is.True);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator FloorDescentCarriesRecoveryAndRestoresPreparedSecondFloor()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session();
            source.LoadEncounter(2);
            const string priorNote="1階の最後はモモが守る";
            source.Start(priorNote);
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            Assert.That(source.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
            var map=new FloorMap();
            var party=source.Replay.State.Units.Where(unit=>!unit.Enemy).Select((unit,index)=>
                new KeyValuePair<string,GridPosition>(unit.Id,map.Stairs.Offset(index-1,0)));
            var atStairs=new FloorCheckpoint(party,map.Cells,map.Rooms.Select(room=>room.Id),true);
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle(atStairs)),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.DescentAvailable,Is.True);
                Assert.That(view.Button("Balance").gameObject.activeSelf,Is.False);
                var health=view.Exploration.HealthAfterDescent();
                Press(view,"Descend");
                var deadline=Time.realtimeSinceStartup+12;
                while(view.Busy && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.Busy,Is.False);
                Assert.That(view.Session.FloorNumber,Is.EqualTo(2));
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.Replay.State.Find("X").Kind,Is.EqualTo(EnemyKind.Moss));
                Assert.That(view.Session.Replay.State.Find("Y").Kind,Is.EqualTo(EnemyKind.Bloom));
                Assert.That(view.Button("Balance").gameObject.activeSelf,Is.True);
                Press(view,"Policy");
                yield return null;
                Press(view,"Balance");
                Assert.That(view.Session.Preference,Is.EqualTo(Preference.Balanced));
                Assert.That(store.Read(out var prepared),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(view.Prediction.text,Is.Empty);
                Assert.That(prepared.Prediction,Is.Empty);
                Assert.That(File.ReadAllText(Path.Combine(folder,"records.json")),Does.Contain(priorNote));
                Assert.That(prepared.EntryHealth,Is.EqualTo(health));
                Assert.That(prepared.Started,Is.False);

                Camera.main.targetTexture=null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Session.FloorNumber,Is.EqualTo(2));
                Assert.That(view.Session.Preference,Is.EqualTo(Preference.Balanced));
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Button("Start").gameObject.activeInHierarchy,Is.True);
                Assert.That(Object.FindFirstObjectByType<RogueTactics.Presentation.Gfx.HqFloorLook>().Floor,Is.EqualTo(2));
                Press(view,"Start");
                Assert.That(view.Session.Started,Is.True);
                yield return WaitForFirstAction(view);
                Assert.That(view.Session.Replay.State.Find("Y").Kind,Is.EqualTo(EnemyKind.Bloom));
                Assert.That(store.Read(out var started),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(started.Started,Is.True);
                Assert.That(started.FloorNumber,Is.EqualTo(2));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator SecondFloorRewardSurvivesRestartAndAppliesOnDescent()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session(2);
            source.LoadEncounter(2);
            source.Start("");
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            Assert.That(source.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
            var map=new FloorMap(2);
            var party=source.Replay.State.Units.Where(unit=>!unit.Enemy).Select((unit,index)=>
                new KeyValuePair<string,GridPosition>(unit.Id,map.Stairs.Offset(index-1,0)));
            var checkpoint=new FloorCheckpoint(party,map.Cells,map.Rooms.Select(room=>room.Id),true);
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle(checkpoint)),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.RewardPending,Is.True);
                Assert.That(view.DescentAvailable,Is.False);
                Assert.That(view.Button("KeepRelic").interactable,Is.False);
                Press(view,"Relic0");
                Press(view,"KeepRelic");
                var deadline=Time.realtimeSinceStartup+10;
                while(view.Busy && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.Session.Relic,Is.EqualTo(BattleRules.WatchLantern));
                Assert.That(store.Read(out var saved),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(saved.RewardResolved,Is.True);

                Camera.main.targetTexture=null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.RewardPending,Is.False);
                Assert.That(view.Session.Relic,Is.EqualTo(BattleRules.WatchLantern));
                Press(view,"Descend");
                deadline=Time.realtimeSinceStartup+12;
                while(view.Busy && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.Busy,Is.False);
                Assert.That(view.Session.FloorNumber,Is.EqualTo(3));
                Assert.That(view.Session.Replay.State.RuleSet.ProtectRange,Is.EqualTo(2));
                Assert.That(store.Read(out var prepared),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(prepared.FloorNumber,Is.EqualTo(3));
                Assert.That(prepared.Relic,Is.EqualTo(BattleRules.WatchLantern));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator IncompatibleBattleKeepsTheEntryPointOfItsFloor()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var path=Path.Combine(folder,"battle.json");
            var store=new BattleCheckpointStore(path);
            var initial=new Dictionary<string,int>{{"A",14},{"B",11},{"C",8},{"D",7}};
            var source=new MobileG1Session(3,BattleRules.ThornCharm);
            source.LoadEncounter(0,initial);
            source.LoadEncounter(2,initial.ToDictionary(pair=>pair.Key,pair=>1));
            source.Start("");
            source.Advance();
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                var incompatible=File.ReadAllText(path).Replace("\"rules\":2","\"rules\":99");
                Assert.That(incompatible,Does.Contain("\"rules\":99"));
                File.WriteAllText(path,incompatible);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Session.FloorNumber,Is.EqualTo(3));
                Assert.That(view.Session.EncounterIndex,Is.Zero);
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.Relic,Is.EqualTo(BattleRules.ThornCharm));
                Assert.That(view.SafeRoot.Find("Boundary").GetComponent<Text>().text,Does.Contain("階の最初"));
                Assert.That(File.ReadAllText(Directory.GetFiles(folder,"battle.json.rejected.*").Single()),Is.EqualTo(incompatible));
                Assert.That(store.Read(out var recovered),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(recovered.EntryHealth,Is.EqualTo(initial));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator RestoredDefeatRetriesFloorWithItsOriginalHealthAndRelic()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var initial=new Dictionary<string,int>{{"A",14},{"B",11},{"C",8},{"D",7}};
            var depleted=initial.ToDictionary(pair=>pair.Key,pair=>1);
            var source=new MobileG1Session(3,BattleRules.ThornCharm);
            source.LoadEncounter(0,initial);
            source.LoadEncounter(2,depleted);
            source.Start("");
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            Assert.That(source.Replay.State.Outcome,Is.EqualTo(Outcome.Defeat));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                var retry=view.Button("RetryEncounter");
                Assert.That(retry.GetComponentInChildren<Text>().text,Is.EqualTo("この階の最初から"));
                Press(view,"RetryEncounter");
                Assert.That(view.Session.FloorNumber,Is.EqualTo(3));
                Assert.That(view.Session.EncounterIndex,Is.Zero);
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.Relic,Is.EqualTo(BattleRules.ThornCharm));
                Assert.That(view.Session.Replay.State.Units.Where(unit=>!unit.Enemy).ToDictionary(unit=>unit.Id,unit=>unit.Hp),
                    Is.EqualTo(initial));
                Assert.That(store.Read(out var saved),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(saved.EncounterIndex,Is.Zero);
                Assert.That(saved.EntryHealth,Is.EqualTo(initial));

                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Press(view,"AbandonExpedition");
                yield return null;
                Press(view,"CancelAbandon");
                Assert.That(store.Read(out _),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                yield return null;
                Press(view,"AbandonExpedition");
                yield return null;
                Press(view,"AbandonExpedition");
                view.SendMessage("OnApplicationPause",true);
                Assert.That(store.Read(out _),Is.EqualTo(BattleCheckpointReadStatus.Missing));
                Assert.That(File.ReadAllText(Path.Combine(folder,"records.json")),Does.Contain("Defeat"));
                yield return null;
                Press(view,"NewExpedition");
                Assert.That(view.Session.FloorNumber,Is.EqualTo(1));
                Assert.That(view.Session.Relic,Is.Empty);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator JournalRecoversFinishedAttemptAfterMovingOn()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var history=Path.Combine(folder,"records.json");
            var source=new MobileG1Session(5);
            source.LoadEncounter(2);
            source.Select(Preference.DirectAttack);
            source.Start("最後の戦いの予想");
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            Assert.That(source.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                Directory.CreateDirectory(history);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Press(view,"NewExpedition");
                Assert.That(view.Session.Started,Is.False);
                store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                var pending=Path.Combine(folder,"records.pending.json");
                var interruptedWrite=File.ReadAllText(pending);
                Directory.Delete(history);
                File.WriteAllText(history,"{");
                Press(view,"Details");
                yield return null;
                Assert.That(File.ReadAllText(history),Is.EqualTo("{"));
                Assert.That(File.ReadAllText(pending),Is.EqualTo(interruptedWrite));
                Press(view,"Close");
                yield return null;
                const string oldRecord="{\"format\":1,\"items\":[{\"rules\":3,\"floor\":1,\"room\":\"G0\",\"policy\":0,\"outcome\":\"Victory\",\"note\":\"以前の遠征\"}]}";
                File.WriteAllText(history,oldRecord);
                Press(view,"Details");
                yield return null;
                var journal=view.SafeRoot.GetComponentsInChildren<Text>()
                    .Single(label=>label.text.Contains("戦闘履歴（新しい順）")).text;
                Assert.That(journal,Does.Contain("最後の戦いの予想"));
                Assert.That(journal,Does.Contain("以前の遠征"));
                Assert.That(journal.IndexOf("最後の戦いの予想",System.StringComparison.Ordinal),
                    Is.LessThan(journal.IndexOf("以前の遠征",System.StringComparison.Ordinal)));
                Assert.That(journal,Does.Not.Contain("保存できませんでした"));
                Press(view,"Close");
                yield return null;
                Press(view,"Details");
                var persisted=File.ReadAllText(history);
                Assert.That(persisted.Split(new[]{source.Replay.Hash()},System.StringSplitOptions.None).Length,Is.EqualTo(2));
                Assert.That(File.Exists(pending),Is.False);

                // Recreate an interruption after the journal commit but before pending-file cleanup.
                File.WriteAllText(pending,interruptedWrite);
                yield return ReopenSavedBattle(new BattleCheckpointStore(Path.Combine(folder,"battle.json")),
                    target,opened=>view=opened,true);
                Press(view,"Details");
                Assert.That(File.ReadAllText(history),Is.EqualTo(persisted));
                Assert.That(File.Exists(pending),Is.False);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator HistoryUsesTheLatestMatchingRoomAndPagesTheRecord()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Directory.CreateDirectory(folder);
                var matching="{\"rules\":3,\"room\":\"G0\",\"floor\":1,\"policy\":1,\"outcome\":\"Victory\",\"note\":\"<b>橋を守る𠮷の予想\"}";
                var other="{\"rules\":3,\"room\":\"R01\",\"floor\":2,\"policy\":0,\"outcome\":\"Victory\",\"note\":\"別の部屋\"}";
                var oldRule="{\"rules\":2,\"room\":\"G0\",\"floor\":1,\"policy\":0,\"outcome\":\"Defeat\",\"note\":\"昔の予想\"}";
                File.WriteAllText(Path.Combine(folder,"records.json"),"{\"format\":1,\"items\":["+
                    string.Join(",",new[]{other,matching}.Concat(Enumerable.Repeat(other,8)).Concat(new[]{oldRule}))+"]}");
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                var summary=view.SafeRoot.Find("Boundary").GetComponent<Text>().text;
                Assert.That(summary,Does.Contain("勝利"));
                Assert.That(summary,Does.EndWith("<b>橋を守る𠮷…"));
                Assert.That(view.SafeRoot.Find("Boundary").GetComponent<Text>().supportRichText,Is.False);
                Assert.That(summary,Does.Not.Contain("別の部屋"));
                Press(view,"Details");
                yield return null;
                string Journal()=>view.SafeRoot.GetComponentsInChildren<Text>()
                    .Single(label=>label.text.Contains("戦闘履歴（新しい順）")).text;
                Assert.That(Journal(),Does.Contain("1 / 2"));
                Assert.That(Journal(),Does.Contain("<b>橋を守る𠮷の予想"));
                Assert.That(Journal(),Does.Contain("初期配置"));
                Press(view,"RecordDown");
                yield return null;
                Assert.That(Journal(),Does.Contain("2 / 2"));
                Assert.That(Journal(),Does.Contain("昔の規則での記録"));
                Assert.That(Journal(),Does.Not.Contain("初期配置"));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator GuardianVictoryCanStartANewExpedition()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session(5);
            source.LoadEncounter(2);
            source.Select(Preference.DirectAttack);
            source.Start("守護者の予想");
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            Assert.That(source.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                var beforeVictory=new BattleCheckpoint(2,Preference.DirectAttack,source.Replay.State.Step-1,
                    source.Prediction,null,floorNumber:5);
                Assert.That(store.TryWrite(beforeVictory),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Press(view,"Play");
                var deadline=Time.realtimeSinceStartup+12;
                while(view.Busy && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
                yield return null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Button("Explore").gameObject.activeInHierarchy,Is.False);
                Press(view,"NewExpedition");
                Assert.That(view.Session.FloorNumber,Is.EqualTo(1));
                Assert.That(view.Session.EncounterIndex,Is.EqualTo(0));
                Assert.That(view.Session.Started,Is.False);
                Assert.That(view.Session.Replay.State.Serialize(),Is.EqualTo(Fixture.Baseline().Serialize()));
                Assert.That(store.Read(out _),Is.EqualTo(BattleCheckpointReadStatus.Missing));
                Assert.That(GameObject.Find("HQ Sky Ruins Environment"),Is.Not.Null);
                yield return null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Press(view,"Details");
                var history=view.SafeRoot.GetComponentsInChildren<Text>()
                    .Single(label=>label.text.Contains("戦闘履歴（新しい順）")).text;
                Assert.That(history,Does.Contain("・・Ｘ・Ｙ"));
                Assert.That(history.Split(new[]{"予想：守護者の予想"},System.StringSplitOptions.None).Length,Is.EqualTo(2));
                yield return null;
                Press(view,"Close");
                yield return null;
                Press(view,"Start");
                yield return WaitForFirstAction(view);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator GuardianWarningRestoresItsTilesAndAcceptsRetreat()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session(5);
            source.LoadEncounter(2);
            source.Start("");
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                File.WriteAllText(Path.Combine(folder,"settings.json"),"{\"format\":1,\"battleSpeed\":2}");
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.BattlePlaybackRate,Is.EqualTo(2));
                Press(view,"Play");
                var warningDeadline=Time.realtimeSinceStartup+15;
                while((view.Busy || view.Auto) && Time.realtimeSinceStartup<warningDeadline)yield return null;
                source.Advance();
                Assert.That(view.Paused,Is.True,"Fast playback stops on the first guardian warning");
                yield return new WaitForSecondsRealtime(.72f);
                Assert.That(view.Session.Replay.Hash(),Is.EqualTo(source.Replay.Hash()));
                var water=view.FieldCamera.transform.Find("Water ambience").GetComponent<AudioSource>();
                var heartbeat=view.FieldCamera.transform.Find("Heartbeat ambience").GetComponent<AudioSource>();
                Assert.That(water.volume,Is.EqualTo(.05f*.6f).Within(.005f));
                Assert.That(heartbeat.volume,Is.EqualTo(.2f*.6f).Within(.005f));

                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                var tiles=view.FieldCamera.GetComponent<RogueTactics.Presentation.Gfx.HqDangerTiles>();
                Assert.That(tiles.Count,Is.EqualTo(source.Replay.State.Telegraphed.Count));
                Assert.That(view.Paused,Is.True);
                Press(view,"Retreat");
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(0));
                Assert.That(store.Read(out var saved),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(saved.Input.IsRetreat,Is.True);
                source.RetreatOnce();
                var restored=new MobileG1Session(5);
                restored.LoadEncounter(2);
                restored.RestoreBattle(saved);
                Assert.That(restored.Advance().Plan.Serialize(),Is.EqualTo(source.Advance().Plan.Serialize()));

                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.Zero);
                Assert.That(view.Button("Retreat").gameObject.activeInHierarchy,Is.False);
                Assert.That(view.Button("Interrupt").gameObject.activeInHierarchy,Is.False);
                Assert.That(view.SafeRoot.Find("Boundary").GetComponent<Text>().text,Does.Contain("修正を使いました"));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator GuardianLaterWarningAcceptsRetreatWithoutAnAutomaticPause()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session(5);
            source.LoadEncounter(2);
            source.Select(Preference.DirectAttack);
            source.Start("");
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                File.WriteAllText(Path.Combine(folder,"settings.json"),"{\"format\":1,\"battleSpeed\":2}");
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Press(view,"Play");
                var deadline=Time.realtimeSinceStartup+15;
                while((view.Busy || view.Auto) && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.Paused,Is.True);
                Assert.That(view.DisplayedEvents.Count(e=>e.Kind==EventKind.Telegraph),Is.EqualTo(1));
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(1));
                Press(view,"Play");

                deadline=Time.realtimeSinceStartup+60;
                while(view.DisplayedEvents.Count(e=>e.Kind==EventKind.Telegraph)<2 && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.DisplayedEvents.Count(e=>e.Kind==EventKind.Telegraph),Is.EqualTo(2));
                yield return null;yield return null; // Let the newly shown button submit its on-screen graphics.
                Assert.That(view.Auto && !view.Paused,Is.True,"A later warning does not stop the party automatically");
                Assert.That(view.Busy,Is.True,"The warning appears before its presentation finishes");
                Assert.That(view.Session.Replay.State.Telegraphed,Is.Not.Empty);
                var step=view.Session.Replay.State.Step;
                Press(view,"Retreat");
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(1),"A queued retreat waits for its current action to finish");
                Assert.That(view.Button("Retreat").interactable,Is.False);

                deadline=Time.realtimeSinceStartup+10;
                while(view.Session.Replay.CorrectionsLeft>0 && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.Zero);
                Assert.That(store.Read(out var saved),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(saved.Input.IsRetreat,Is.True);
                Assert.That(saved.Input.At,Is.EqualTo(step));

                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.Zero);
                Assert.That(view.Button("Retreat").gameObject.activeInHierarchy,Is.False);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator FourthFloorDescentKeepsTheRelicAndLoadsTheCap()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session(3,BattleRules.ThornCharm);
            source.LoadEncounter(2);
            source.Start("");
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            Assert.That(source.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
            var map=new FloorMap(3);
            var party=source.Replay.State.Units.Where(unit=>!unit.Enemy).Select((unit,index)=>
                new KeyValuePair<string,GridPosition>(unit.Id,map.Stairs.Offset(index-1,0)));
            var floor=new FloorCheckpoint(party,map.Cells,map.Rooms.Select(room=>room.Id),true);
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle(floor)),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Press(view,"Relic0");
                Press(view,"KeepRelic");
                var rewardDeadline=Time.realtimeSinceStartup+10;
                while(view.Busy && Time.realtimeSinceStartup<rewardDeadline)yield return null;
                Assert.That(view.Session.Relic,Is.EqualTo(BattleRules.ThornCharm+","+BattleRules.PetalCrest));
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.RewardPending,Is.False);
                Assert.That(view.Session.Replay.State.RuleSet.GuardReduction,Is.EqualTo(3));
                Press(view,"Descend");
                var deadline=Time.realtimeSinceStartup+12;
                while(view.Busy && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.Busy,Is.False);
                Assert.That(view.Session.FloorNumber,Is.EqualTo(4));
                Assert.That(view.Session.Replay.State.Find("X").Kind,Is.EqualTo(EnemyKind.Cap));
                Assert.That(GameObject.Find("Fixture X").transform.Find("Fixture slime"),Is.Not.Null);
                Assert.That(store.Read(out var prepared),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                Assert.That(prepared.FloorNumber,Is.EqualTo(4));
                Assert.That(prepared.Relic,Is.EqualTo(BattleRules.ThornCharm+","+BattleRules.PetalCrest));
                Assert.That(view.Session.Replay.State.RuleSet.GuardReduction,Is.EqualTo(4));
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator LaterThirdFloorRoomRestoresAllThreeEnemyPawns()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session(3,BattleRules.ThornCharm);
            source.LoadEncounter(2);
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle()),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Session.EncounterIndex,Is.EqualTo(2));
                Assert.That(view.Session.Replay.State.RuleSet.CounterDamage,Is.EqualTo(3));
                foreach(var id in new[]{"X","Y","Z"})
                {
                    Assert.That(GameObject.Find("Fixture "+id).transform.Find("Fixture slime"),Is.Not.Null);
                    Assert.That(view.Field.Find("HP "+id+"/HP bar").gameObject.activeInHierarchy,Is.True);
                }
                Press(view,"Start");
                yield return WaitForFirstAction(view);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator SpringHealsOnceAndRestoresSpentAppearance()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var source=new MobileG1Session();
            source.LoadEncounter(1);
            source.Start("");
            while(source.Replay.State.Outcome==Outcome.Active)source.Advance();
            var map=new FloorMap();
            var party=source.Replay.State.Units.Where(unit=>!unit.Enemy)
                .Select((unit,index)=>new KeyValuePair<string,GridPosition>(unit.Id,new GridPosition(20-index,4)));
            var floor=new FloorCheckpoint(party,map.Cells,map.Rooms.Select(room=>room.Id),true);
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                Assert.That(store.TryWrite(source.CaptureBattle(floor)),Is.True);
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Exploration.Health["A"],Is.EqualTo(10));
                Assert.That(GameObject.Find("Floor spring"),Is.Not.Null);
                Assert.That(view.EntrustTravel(GauntletRooms.Spring),Is.True);
                var deadline=Time.realtimeSinceStartup+15;
                while(view.TravelAnimating && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.TravelAnimating,Is.False);
                Assert.That(view.Exploration.SpringUsed,Is.True);
                Assert.That(view.Exploration.Health["A"],Is.EqualTo(18));
                Assert.That(view.Exploration.TryDrinkSpring(),Is.False);
                var card=view.SafeRoot.Find("Companion portraits/Companion A/Actual HP").GetComponent<Text>();
                Assert.That(card.text,Is.EqualTo("HP 18 / 18"));
                Camera.main.targetTexture=null;
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                Assert.That(view.Exploration.SpringUsed,Is.True);
                Assert.That(view.Exploration.Health["A"],Is.EqualTo(18));
                Assert.That(Object.FindFirstObjectByType<RogueTactics.Presentation.Gfx.HqSpringProp>().Spent,Is.True);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest]
        public IEnumerator ThreeEnemiesAppearOnBoardAndCanBeSelected()
        {
            yield return SceneManager.LoadSceneAsync("HqExploration");
            var original=SceneManager.GetActiveScene();
            var template=Object.FindFirstObjectByType<MobileG1View>();
            var testScene=SceneManager.CreateScene("Three-enemy presentation");
            SceneManager.SetActiveScene(testScene);
            var host=new GameObject("Encounter before initialization");
            host.SetActive(false);
            var view=Object.Instantiate(template,host.transform);
            var camera=Object.Instantiate(Camera.main);
            var target=new RenderTexture(390,844,24);
            camera.targetTexture=target;
            yield return SceneManager.UnloadSceneAsync(original);
            var encounter=FloorFiveRooms.Build(0,BattleRules.Default); // R03
            foreach(var preference in new[]{Preference.ProtectAnchor,Preference.DirectAttack,Preference.Balanced})
            {
                var replay=new Replay(encounter,preference);
                while(replay.State.Outcome==Outcome.Active)replay.Advance();
                var protect=preference==Preference.ProtectAnchor;
                Assert.That(replay.State.Outcome,Is.EqualTo(Outcome.Victory));
                Assert.That(replay.State.Step,Is.EqualTo(protect?27:29));
                Assert.That(replay.State.Units.Where(unit=>!unit.Enemy).Select(unit=>unit.Hp),
                    Is.EqualTo(new[]{protect?14:0,16,12,10}));
            }
            view.ConfigureEncounter(encounter);
            try
            {
                host.SetActive(true);
                view.SetTestSafeArea(new Rect(0,34,390,763),390,844);
                yield return null;
                Assert.That(GameObject.Find("Fixture Z").transform.Find("Fixture slime"),Is.Not.Null);
                Assert.That(view.Field.Find("HP Z/HP bar").gameObject.activeInHierarchy,Is.True);
                Press(view,"Start");
                view.RequestInstruction();
                var deadline=Time.realtimeSinceStartup+15;
                while(!view.InstructionOpen && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(view.InstructionOpen,Is.True);
                yield return null;yield return null;
                Assert.That(view.Field.Find("Discrete actor order/Order Z").gameObject.activeSelf,Is.True);
                Press(view,"DirectAllyC");
                Press(view,"DirectEnemyZ");
                Assert.That(view.Button("DirectEnemyZ").GetComponentInChildren<Text>().text,Does.Contain("苔の精  HP 18"));
                Assert.That(view.Button("DirectEnemyY").GetComponentInChildren<Text>().text,Does.Contain("花の精"));
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(1));
                Press(view,"DirectConfirm");
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.Zero);
                Assert.That(view.Session.Replay.Serialize(),Does.Contain("target:C,Z"));
            }
            finally
            {
                camera.targetTexture=null;
                Object.Destroy(target);
            }
        }

        [UnityTest,Timeout(900000)]
        public IEnumerator FirstFloorMatchesSimulationThroughThreeBattlesAndSpring()
        {
            yield return SceneManager.LoadSceneAsync("HqExploration");
            yield return null;yield return null;
            var view=Object.FindFirstObjectByType<MobileG1View>();
            var target=new RenderTexture(390,844,24);
            Camera.main.targetTexture=target;
            view.SetTestSafeArea(new Rect(0,34,390,763),390,844);
            view.UseVictoryRecovery=true;
            view.Select(Preference.DirectAttack);
            var entryHp=new[]{18,10,15};
            var exitHp=new[]{0,1,0};
            try
            {
                for(var encounter=0;encounter<3;encounter++)
                {
                    if(encounter>0)
                    {
                        var room=view.Exploration.Map.Rooms[GauntletRooms.Room[encounter]];
                        yield return WalkTo(view,room.Center);
                        yield return null;yield return null;
                        Assert.That(view.Exploration.SpringUsed,Is.EqualTo(encounter==2));
                        Press(view,"Challenge");
                        var deadline=Time.realtimeSinceStartup+15;
                        while((view.IsExploring || !view.Button("Start").interactable) && Time.realtimeSinceStartup<deadline)
                            yield return null;
                        yield return null;yield return null;
                    }
                    Assert.That(view.Session.EncounterIndex,Is.EqualTo(encounter));
                    Assert.That(view.Session.Replay.State.Find("A").Hp,Is.EqualTo(entryHp[encounter]));
                    Press(view,"Start");
                    yield return WaitBattle(view,false);
                    Assert.That(view.Busy,Is.False);
                    Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
                    Assert.That(view.Session.Replay.State.Find("A").Hp,Is.EqualTo(exitHp[encounter]));
                    if(encounter==2)break;
                    Press(view,"Explore");
                    var recoveryDeadline=Time.realtimeSinceStartup+10;
                    while(!view.IsExploring && Time.realtimeSinceStartup<recoveryDeadline)yield return null;
                    Assert.That(view.IsExploring,Is.True);
                }
                yield return null;yield return null;
                Assert.That(view.SafeRoot.Find("Boundary").GetComponent<Text>().text,
                    Does.Contain("3つの戦いを越えた"));
            }
            finally
            {
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator KeyControlsRemainReachableOnThreePortraitSizes()
        {
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var sizes=new[]{
                (Width:390,Height:844,Safe:new Rect(0,34,390,763)),
                (Width:402,Height:874,Safe:new Rect(0,34,402,778)),
                (Width:375,Height:667,Safe:new Rect(0,0,375,667))
            };
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                foreach(var size in sizes)
                {
                    target.Release();
                    target.width=size.Width;
                    target.height=size.Height;
                    view.SetTestSafeArea(size.Safe,size.Width,size.Height);
                    yield return null;
                    view.SetTestSafeArea(size.Safe,size.Width,size.Height);
                    yield return null;
                    var boundary=(RectTransform)view.SafeRoot.Find("Boundary");
                    var portraits=(RectTransform)view.SafeRoot.Find("Companion portraits");
                    var boardTop=Camera.main.WorldToViewportPoint(boundary.TransformPoint(0,boundary.rect.yMin,0)).y;
                    var boardBottom=Camera.main.WorldToViewportPoint(portraits.TransformPoint(0,portraits.rect.yMax,0)).y;
                    var fieldShare=boardTop-boardBottom;
                    TestContext.WriteLine($"{size.Width}×{size.Height}: central field height {fieldShare:P1}");
                    Assert.That(fieldShare,Is.GreaterThanOrEqualTo(.55f),$"Central field height on {size.Width}×{size.Height}");
                    foreach(Transform card in portraits)
                    {
                        var health=card.Find("Actual HP")?.GetComponent<Text>();
                        if(health==null)continue;
                        var track=(RectTransform)card.Find("Health track");
                        Assert.That(health.preferredWidth,Is.LessThanOrEqualTo(health.rectTransform.rect.width),card.name);
                        Assert.That(health.preferredHeight,Is.LessThanOrEqualTo(health.rectTransform.rect.height+1),card.name);
                        var overlapX=health.rectTransform.anchoredPosition.x<track.anchoredPosition.x+track.rect.width;
                        var overlapY=health.rectTransform.anchoredPosition.y-health.rectTransform.rect.height<track.anchoredPosition.y;
                        Assert.That(overlapX && overlapY,Is.False,$"{card.name} HP number covers the health bar");
                    }
                    Press(view,"Policy");
                    yield return null;
                    Press(view,"Protect");
                    Press(view,"ClosePolicy");
                    yield return null;
                    Press(view,"Details");
                    yield return null;
                    Press(view,"PresentationSettings");
                    yield return null;
                    var enabled=view.HapticsEnabled;
                    Press(view,"Haptics");
                    Assert.That(view.HapticsEnabled,Is.EqualTo(!enabled),$"Settings on {size.Width}×{size.Height}");
                    Press(view,"Close");
                    yield return null;
                }
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest,Timeout(1500000)]
        public IEnumerator FiveFloorExpeditionThroughDisplayedControls()
        {
            if(System.Environment.GetEnvironmentVariable("RT_VERIFY_EXPEDITION")!="1")
                Assert.Ignore("Owner-local full expedition. Set RT_VERIFY_EXPEDITION=1 for the integration route.");
            var folder=Path.Combine(Path.GetTempPath(),System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var store=new BattleCheckpointStore(Path.Combine(folder,"battle.json"));
            var policies=new[]{"Protect","Attack","Protect", "Protect","Protect","Protect", "Protect","Attack","Attack",
                "Protect","Attack","Protect", "Protect","Attack","Attack"};
            var rewards=new[]{BattleRules.ThornCharm,BattleRules.PetalCrest,BattleRules.DawnDew};
            var target=new RenderTexture(390,844,24);
            MobileG1View view=null;
            try
            {
                File.WriteAllText(Path.Combine(folder,"settings.json"),"{\"format\":1,\"battleSpeed\":2,\"soundEffectLevel\":1,\"ambientSoundLevel\":1}");
                yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                for(var floor=1;floor<=5;floor++)
                {
                    if(floor==4)
                    {
                        yield return ReopenSavedBattle(store,target,opened=>view=opened,true);
                        Assert.That(view.Session.Relic,Is.EqualTo(string.Join(",",rewards.Take(2))));
                    }
                    Assert.That(view.Session.FloorNumber,Is.EqualTo(floor));
                    for(var encounter=0;encounter<3;encounter++)
                    {
                        if(encounter>0)
                        {
                            var room=view.Exploration.Map.Rooms[GauntletRooms.Room[encounter]];
                            yield return WalkTo(view,room.Center,()=>view.ChallengeAvailable);
                            yield return null;
                            Press(view,"Challenge");
                            var entered=Time.realtimeSinceStartup+12;
                            while((view.IsExploring || view.Busy || !view.Button("Start").interactable) && Time.realtimeSinceStartup<entered)yield return null;
                        }
                        Assert.That(view.Session.EncounterIndex,Is.EqualTo(encounter));
                        Assert.That(view.Session.Started,Is.False);
                        yield return null;
                        Press(view,"Policy");yield return null;
                        Press(view,policies[(floor-1)*3+encounter]);
                        Press(view,"ClosePolicy");yield return null;
                        Press(view,"Start");
                        if(floor==5 && encounter==2)
                        {
                            var warning=Time.realtimeSinceStartup+45;
                            while((view.Auto || view.Busy) && Time.realtimeSinceStartup<warning)yield return null;
                            Assert.That(view.Paused,Is.True);
                            Assert.That(view.DisplayedEvents.Count(e=>e.Kind==EventKind.Telegraph),Is.EqualTo(1));
                            Press(view,"Play");
                            warning=Time.realtimeSinceStartup+60;
                            while(view.DisplayedEvents.Count(e=>e.Kind==EventKind.Telegraph)<2 && Time.realtimeSinceStartup<warning)yield return null;
                            Assert.That(view.DisplayedEvents.Count(e=>e.Kind==EventKind.Telegraph),Is.EqualTo(2));
                            yield return null;yield return null;
                            Press(view,"Retreat");
                        }
                        yield return WaitBattle(view,false);
                        Assert.That(view.Busy,Is.False);
                        Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Victory),$"Floor {floor}, battle {encounter+1}");
                        Debug.Log($"EXPEDITION_UI_FLOOR {floor} BATTLE {encounter+1} {view.Session.Replay.Hash()}");
                        yield return null;
                        if(floor==5 && encounter==2)break;
                        Press(view,"Explore");
                        var exploring=Time.realtimeSinceStartup+15;
                        while(!view.IsExploring && Time.realtimeSinceStartup<exploring)yield return null;
                        Assert.That(view.IsExploring,Is.True);
                        if(encounter==1)
                        {
                            yield return WalkTo(view,view.Exploration.Map.Spring,()=>view.Exploration.SpringUsed);
                            Assert.That(view.Exploration.SpringUsed,Is.True);
                        }
                    }
                    if(floor==5)break;
                    if(floor>=2)
                    {
                        Assert.That(view.RewardPending,Is.True);
                        yield return null;
                        Press(view,floor==2?"Relic1":"Relic0");
                        Press(view,"KeepRelic");
                        var reward=Time.realtimeSinceStartup+12;
                        while(view.Busy && Time.realtimeSinceStartup<reward)yield return null;
                        Assert.That(view.Session.Relic,Is.EqualTo(string.Join(",",rewards.Take(floor-1))));
                    }
                    yield return WalkTo(view,view.Exploration.Map.Stairs,()=>view.DescentAvailable);
                    Press(view,"Descend");
                    var descent=Time.realtimeSinceStartup+15;
                    while((view.Busy || view.Session.FloorNumber==floor) && Time.realtimeSinceStartup<descent)yield return null;
                    Assert.That(view.Session.FloorNumber,Is.EqualTo(floor+1));
                    Assert.That(store.Read(out var saved),Is.EqualTo(BattleCheckpointReadStatus.Loaded));
                    Assert.That(saved.FloorNumber,Is.EqualTo(floor+1));
                }
                Assert.That(view.Button("NewExpedition").gameObject.activeInHierarchy,Is.True);
                Assert.That(view.Session.Replay.State.Units.Count(unit=>!unit.Enemy && unit.Alive),Is.EqualTo(3));
                Assert.That(view.Session.Replay.CorrectionsLeft,Is.Zero);
            }
            finally
            {
                if(view!=null)view.gameObject.SetActive(false);
                if(Camera.main!=null)Camera.main.targetTexture=null;
                Object.Destroy(target);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }

        [UnityTest,Timeout(900000)]
        public IEnumerator ConsecutiveEncountersWithVoluntaryTargetInstruction()
        {
            yield return SceneManager.LoadSceneAsync("HqExploration");yield return null;yield return null;
            var view=Object.FindFirstObjectByType<MobileG1View>();
            var target=new RenderTexture(390,844,24);Camera.main.targetTexture=target;view.SetTestSafeArea(new Rect(0,34,390,763),390,844);
            Press(view,"Start");
            yield return WaitForFirstAction(view);
            var actionCaption=view.SafeRoot.GetComponentsInChildren<Text>(true).First(t=>t.name=="Events");
            Assert.That(actionCaption.text,Does.Contain("モモ"));
            Assert.That(actionCaption.text,Does.Contain("守護"));
            yield return Capture("gauntlet-current-action");
            yield return WaitBattle(view,false);
            Assert.That(view.CrisisPaused,Is.False,"Encounter 1 keeps the frozen G1 flow");
            Assert.That(view.Session.Replay.Hash(),Is.EqualTo("e6f35225a2e812bc9e1e12521abb2ae94546650fceb8b8e64e2bf3950718b15d"));
            Press(view,"Explore");
            yield return Encounter(view,1,Preference.ProtectAnchor);
            Press(view,"Explore");
            yield return Encounter(view,2,Preference.DirectAttack);
            Assert.That(view.SafeRoot.Find("Boundary").GetComponent<Text>().text,Does.Contain("3つの戦い"));
            var encounter=view.Session.EncounterIndex;var preference=view.Session.Preference;
            Press(view,"RetryEncounter");yield return null;yield return null;
            Assert.That(view.Session.EncounterIndex,Is.EqualTo(encounter),"Retry stays in the same encounter");
            Assert.That(view.Session.Preference,Is.EqualTo(preference));
            Assert.That(view.Session.Started,Is.False);Assert.That(view.Session.Replay.CorrectionsLeft,Is.EqualTo(1));
            Assert.That(view.Session.Replay.State.Serialize(),Is.EqualTo(Fixture.Encounter(encounter).Serialize()));
            Assert.That(view.SafeRoot.Find("Instruction receipt panel").gameObject.activeSelf,Is.False,"Previous instruction receipt clears");
            yield return Capture("gauntlet-retry-ready");
            Press(view,"Start");yield return WaitBattle(view,false);
            Assert.That(view.Session.Replay.State.Outcome,Is.EqualTo(Outcome.Victory));
        }
    }
}
