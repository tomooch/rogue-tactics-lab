using System.Collections;
using RogueTactics.Core.G1;
using RogueTactics.Presentation.Sfx;
using UnityEngine;

namespace RogueTactics.Presentation
{
    public sealed partial class MobileG1View
    {
        private HqSfx sfx;

        private void BuildSoundEffects()
        {
            if(FindFirstObjectByType<AudioListener>()==null)FieldCamera.gameObject.AddComponent<AudioListener>();
            sfx=FieldCamera.gameObject.AddComponent<HqSfx>();
            sfx.Build();
        }

        private void UpdateSoundEffects()
        {
            if(sfx==null)return;
            sfx.SetBattlePaused(Paused);
            var inBattle=Session.Started && !terminalSeen;
            var atWarning=Paused && !Busy && (CrisisPaused || Session.Replay.State.Telegraphed.Count>0);
            sfx.SetBed(IsExploring?Bed.Exploration:inBattle?(atWarning?Bed.Crisis:Bed.Battle):Bed.Calm);
        }

        private void PlayWindupSound(BattleEvent e)
        {
            if(sfx==null || ActiveBattlePlaybackRate==2)return;
            var actor=Session.Replay.State.Find(e.Actor)?.Role??Role.Enemy;
            if(BattleCues.Windup(e.Kind,actor) is Cue cue)sfx.Play(cue,battle:true);
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void RogueTacticsPlayHaptic(int impact);
#endif
        private void PlayHaptic(bool impact=false)
        {
            if(!AutonomousProduct || !HapticsEnabled)return;
#if UNITY_IOS && !UNITY_EDITOR
            RogueTacticsPlayHaptic(impact?1:0);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            if(activity==null)return;
            activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>PlayAndroidHaptic(impact)));
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void PlayAndroidHaptic(bool impact)
        {
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            if(activity==null)return;
            using var window=activity.Call<AndroidJavaObject>("getWindow");
            using var view=window.Call<AndroidJavaObject>("getDecorView");
            using var constants=new AndroidJavaClass("android.view.HapticFeedbackConstants");
            view.Call<bool>("performHapticFeedback",constants.GetStatic<int>(impact?"CONTEXT_CLICK":"VIRTUAL_KEY"));
        }
#endif

        private void PlayImpactFeedback(BattleEvent e)
        {
            var hit=e.Kind==EventKind.Damage || e.Kind==EventKind.Counter;
            if(hit)PlayHaptic(impact:true);
            if(sfx==null)return;
            sfx.SetBattlePaused(Paused);
            var actor=Session.Replay.State.Find(e.Actor)?.Role??Role.Enemy;
            var enemyTarget=Session.Replay.State.Find(e.Target)?.Enemy==true;
            if(BattleCues.Impact(e,actor,enemyTarget,BattlePlaybackRate==2) is Cue cue)sfx.Play(cue,battle:true);
            if(hit)sfx.DuckOnImpact();
            if(e.Kind==EventKind.Death && !enemyTarget)sfx.DuckOnAllyDown();
            if(e.Kind==EventKind.Counter)sfx.PlayCounterAccent();
            if(e.Relic!="")sfx.Play(Cue.RelicProc,battle:true);
        }

        private IEnumerator PresentEvent(BattleEvent e)
        {
            while(Paused)yield return null;
            if(e.Relic!=""){flashingRelic=e.Relic;relicFlashUntil=Time.unscaledTime+.3f;}
            if(!EventMotion){PlayWindupSound(e);Display(e);PlayImpactFeedback(e);Refresh();PopEventNumber(e);yield return PresentationDelay(e.Kind==EventKind.Action?.22f:.42f);yield break;}
            // Every motion is caused by this queued Core event; visible state changes at the impact/end boundary.
            if(e.Kind==EventKind.Action)
            {
                Display(e);Refresh();
                actionLink.gameObject.SetActive(false);ghost.gameObject.SetActive(false);
                var target=executingPlan.Kind==ActionKind.Move?Shown(executingPlan.Destination):executingPlan.Target!=""?positions[executingPlan.Target]:positions[e.Actor];
                if(executingPlan.Kind==ActionKind.Move)
                {actionLink.gameObject.SetActive(true);Link(actionLink,positions[e.Actor],target);}
                var route=actionLink.GetComponent<MobileRouteGraphic>();route.Progress=0;
                var elapsed=0f;while(elapsed<.38f){if(!Paused){elapsed+=BattlePresentationDelta;route.Progress=Mathf.Clamp01(elapsed/.38f);}yield return null;}
                route.Progress=1;yield break;
            }
            var hasActor=pawns.TryGetValue(e.Actor,out var actor);var hasTarget=pawns.TryGetValue(e.Target,out var targetRoot);
            var original=hasActor?actor.position:Vector3.zero;
            var targetPosition=hasTarget?targetRoot.position:Vector3.zero;
            // Long enough to read the wind-up; the event still lands exactly at the end of this tween.
            var duration=e.Kind==EventKind.Move?.52f:e.Kind==EventKind.Death?.72f:e.Kind==EventKind.Damage?.62f:e.Kind==EventKind.Heal?.60f:e.Kind==EventKind.End?.2f:.50f;
            PlayWindupSound(e);
            KickPoses(e,hasActor && hasTarget?original:targetPosition,targetPosition,duration);
            if(e.Kind==EventKind.Move && executingPlan.Why==IntentReason.Retreat)
                vfx?.Retreat(original,World(Shown(e.Position)),TintOf(e.Actor));
            var elapsedMotion=0f;visualTweenActive=true;
            if(e.Kind==EventKind.Counter){reaction=HeroName(e.Actor)+" 反撃（割込）";RefreshProductHud();}
            while(elapsedMotion<duration)
            {
                if(!Paused)
                {
                    elapsedMotion+=BattlePresentationDelta;var t=Mathf.Clamp01(elapsedMotion/duration);var pulse=Mathf.Sin(t*Mathf.PI);
                    if(e.Kind==EventKind.Move && hasActor)
                    {var destination=World(Shown(e.Position));var lift=executingPlan.Why==IntentReason.Leap?.95f:.16f;
                        actor.position=Vector3.Lerp(original,destination,t*t*(3-2*t))+Vector3.up*(pulse*lift);}
                    // Strikes, guards, mending and falls are posed by the puppets and spirits (HqPose); pawns stay on their cells.
                }
                // Geometry follows the visible pose while pause/resume retains the tween's exact phase.
                bodyRects.Clear();
                foreach(var unit in Session.Replay.State.Units)if(!dead.Contains(unit.Id))
                {bodyRects[unit.Id]=ProjectedBody(bodies[unit.Id]);}
                LayoutFootBadges();RefreshRelationCues();
                RefreshShownGuard();
                if(actionLink.gameObject.activeSelf && hasActor && hasTarget)Link(actionLink,positions[e.Actor],positions[e.Target]);
                yield return null;
            }
            visualTweenActive=false;
            if(hasActor)actor.position=original;if(hasTarget){targetRoot.position=targetPosition;targetRoot.localScale=Vector3.one;}
            Display(e);PlayImpactFeedback(e);Refresh();PopEventNumber(e);
            LandPoses(e,hasActor && hasTarget?original:targetPosition,targetPosition);
            // Leave the reaction (recoil, flash, burst) on screen before the next event starts.
            if(e.Kind==EventKind.Damage || e.Kind==EventKind.Counter || e.Kind==EventKind.Heal || e.Kind==EventKind.Protect)yield return PresentationDelay(.26f);
            yield return PresentationDelay(.14f);
        }
        private IEnumerator PresentationDelay(float duration)
        {var t=0f;while(t<duration){if(!Paused)t+=BattlePresentationDelta;yield return null;}}
    }
}
