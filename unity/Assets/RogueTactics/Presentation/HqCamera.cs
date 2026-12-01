using System.Collections;
using System.Linq;
using UnityEngine;
namespace RogueTactics.Presentation
{
    public sealed partial class MobileG1View
    {
        private const float ExplorationCameraWidth=18.75f;
        private const float PreparedCameraWidth=15f;
        private const float ActiveCameraWidth=13.5f;
        private float currentCameraWidth;
        private int cameraTransition;
        private int lastCameraActor=-1;

        public void SetComparisonYaw(float yaw){CameraYaw=yaw;SetComparisonCamera(CameraPitch);}
        public void SetComparisonCamera(float pitch)
        {
            cameraTransition++;
            CameraPitch=pitch;
            var center=AutonomousProduct && Session.Started && !terminalSeen && !IsExploring
                ? LivingBattleCameraCenter():BattleCenter();
            if(HqWorld)SetCameraWidth(CameraWidthForView());
            FieldCamera.transform.position=CameraPosition(center);
            FieldCamera.transform.LookAt(center);
            foreach(var r in bodies.Values)if(r.name=="Private approved static skin")
            {r.transform.rotation=FieldCamera.transform.rotation;r.transform.localPosition=Vector3.up*.12f+FieldCamera.transform.up*1.5f;}
            Refresh();
        }

        private float CameraWidthForView()
        {
            if(!AutonomousProduct)return GauntletRules?ExplorationCameraWidth:HqFieldWidth;
            if(IsExploring)return ExplorationCameraWidth;
            return Session.Started && !terminalSeen?ActiveCameraWidth:PreparedCameraWidth;
        }

        private Vector3 CameraPosition(Vector3 center)
        {
            var pitch=CameraPitch*Mathf.Deg2Rad;
            return center+Quaternion.Euler(0,CameraYaw,0)*new Vector3(0,Mathf.Sin(pitch)*21,-Mathf.Cos(pitch)*21);
        }

        private void SetCameraWidth(float width)
        {
            currentCameraWidth=width;
            FieldCamera.orthographicSize=width*.5f/FieldCamera.aspect;
            if(skyBackdrop!=null)skyBackdrop.localScale=new Vector3(width,FieldCamera.orthographicSize*2,1);
        }

        private Vector3 LivingBattleCameraCenter()
        {
            var center=BattleCenter();
            var living=Session.Replay.State.Units.Where(unit=>unit.Alive).Select(unit=>World(Shown(unit.Position))).ToArray();
            if(living.Length==0)return center;
            var x=(living.Min(at=>at.x)+living.Max(at=>at.x))*.5f;
            var z=(living.Min(at=>at.z)+living.Max(at=>at.z))*.5f;
            return center+Vector3.ClampMagnitude(new Vector3(x-center.x,0,z-center.z),1);
        }

        private bool ReframeBeforeAction(string nextActor)
        {
            var order=Session.Replay.State.Initiative;
            var actor=0;
            while(actor<order.Count && order[actor]!=nextActor)actor++;
            var newRound=actor<lastCameraActor;
            lastCameraActor=actor;
            // Keep the warned cells fixed while the player can still retreat.
            return Session.Replay.State.Step==0 ||
                (newRound && Session.Replay.State.Telegraphed.Count==0);
        }

        private IEnumerator MoveBattleCamera(float width,Vector3 center,float duration)
        {
            var transition=++cameraTransition;
            var startWidth=currentCameraWidth;
            var startPosition=FieldCamera.transform.position;
            var destination=CameraPosition(center);
            if(!ReducedMotion && (Mathf.Abs(startWidth-width)>.01f || (startPosition-destination).sqrMagnitude>.0001f))
            {
                var elapsed=0f;
                while(elapsed<duration && !ReducedMotion)
                {
                    if(transition!=cameraTransition)yield break;
                    if(!Paused)
                    {
                        elapsed+=BattlePresentationDelta;
                        var t=Mathf.Clamp01(elapsed/duration);
                        var blend=1-(1-t)*(1-t);
                        SetCameraWidth(Mathf.Lerp(startWidth,width,blend));
                        FieldCamera.transform.position=Vector3.Lerp(startPosition,destination,blend);
                        RefreshActors();
                        RefreshShownGuard();
                    }
                    yield return null;
                }
            }
            if(transition!=cameraTransition)yield break;
            SetCameraWidth(width);
            FieldCamera.transform.position=destination;
            Refresh();
        }
    }
}
