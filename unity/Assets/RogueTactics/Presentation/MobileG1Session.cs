using System;
using System.Collections.Generic;
using System.Linq;
using RogueTactics.Core;
using RogueTactics.Core.G1;
using RogueTactics.Core.Exploration;

namespace RogueTactics.Presentation
{
    // Presentation session over the unchanged G1 Core. No new combat rules.
    public sealed class MobileG1Session
    {
        public Replay Replay { get; private set; }
        public Preference Preference { get; private set; }
        public bool Started { get; private set; }
        internal string AttemptId { get; private set; } = "";
        public string Prediction { get; private set; } = "";
        public int EncounterIndex { get; private set; }
        public int EncounterCount { get; }
        public string RoomId => FloorNumber switch
        {
            1 => "G"+EncounterIndex,
            2 => SecondFloorRooms[EncounterIndex],
            3 => ThirdFloorRooms[EncounterIndex],
            4 => FourthFloorRooms[EncounterIndex],
            _ => EncounterIndex==0?"R03":EncounterIndex==1?"R11":"守護者"
        };
        public int FloorNumber { get; }
        public string Relic { get; private set; } = "";
        public bool RewardResolved { get; private set; }
        private static readonly string[] FourthFloorRooms={"R08","R06","R10"};
        private static readonly string[] ThirdFloorRooms={"R07","R02","R05"};
        private static readonly string[] SecondFloorRooms={"R01","R04","R09"};
        private EncounterState entryState;
        internal EncounterState EntryState=>entryState;
        private IReadOnlyDictionary<string,int> entryHealth;
        internal IReadOnlyDictionary<string,int> FloorStartHealth { get; private set; }
        internal bool CanRetryFloor=>FloorNumber==1 || FloorStartHealth!=null;
        private BattleInput correction;
        public Dictionary<Preference, MobileTrial> Trials { get; } = new Dictionary<Preference, MobileTrial>();
        public MobileG1Session(int floorNumber=1,string relic="")
        {
            if(floorNumber<1 || floorNumber>5)throw new ArgumentOutOfRangeException(nameof(floorNumber));
            if(floorNumber<3 && relic!="")throw new ArgumentException("Relic cannot carry into this floor",nameof(relic));
            Relic=BattleRules.WithRelic(relic).Relic;
            FloorNumber=floorNumber;
            EncounterCount=floorNumber==1?Fixture.EncounterCount:floorNumber==2?SecondFloorRooms.Length:floorNumber==3?ThirdFloorRooms.Length:floorNumber==4?FourthFloorRooms.Length:3;
            entryState=Room(0);
            Reset();
        }

        public MobileG1Session(EncounterState encounter)
        {
            FloorNumber=1;
            EncounterCount=1;
            entryState=encounter ?? throw new ArgumentNullException(nameof(encounter));
            Reset();
        }

        public void Select(Preference preference)
        { if(Started) throw new InvalidOperationException("Reset before changing preference"); Preference=preference; Reset(); }
        public void Reset()
        {
            if(FloorNumber>=2 && FloorNumber<=4){RewardResolved=false;Relic=entryState.RuleSet.Relic;}
            Replay=new Replay(entryState,Preference);
            Started=false;
            AttemptId="";
            Prediction="";
            correction=null;
        }
        private EncounterState Room(int index)
            => FloorNumber switch
            {
                1 => Fixture.Encounter(index),
                2 => FloorTwoRooms.Build(SecondFloorRooms[index]),
                3 => FloorThreeRooms.Build(ThirdFloorRooms[index],BattleRules.WithRelic(Relic)),
                4 => FloorFourRooms.Build(FourthFloorRooms[index],BattleRules.WithRelic(Relic)),
                _ => FloorFiveRooms.Build(index,BattleRules.WithRelic(Relic))
            };

        public void ResolveReward(string relic)
        {
            if((FloorNumber<2 || FloorNumber>4) || EncounterIndex!=EncounterCount-1 || Replay.State.Outcome!=Outcome.Victory || RewardResolved)
                throw new InvalidOperationException("No pending expedition reward");
            if(relic!="" && !(FloorNumber==2?relic==BattleRules.WatchLantern || relic==BattleRules.ThornCharm:
                FloorNumber==3?relic==BattleRules.PetalCrest || relic==BattleRules.RingOfAccord:
                relic==BattleRules.DawnDew || relic==BattleRules.PilgrimBell))
                throw new ArgumentException("Relic is unavailable on this floor",nameof(relic));
            if(relic!="")Relic=BattleRules.WithRelic(Relic==""?relic:Relic+","+relic).Relic;
            RewardResolved=true;
        }

        internal static EncounterState FindHistoryRoom(int floor,string roomId)
        {
            var session=new MobileG1Session(floor);
            for(var index=0;index<session.EncounterCount;index++)
            {
                session.LoadEncounter(index);
                if(session.RoomId==roomId)return session.EntryState;
            }
            return null;
        }

        public void LoadEncounter(int index) => LoadEncounter(index,null);
        public void LoadEncounter(int index,IReadOnlyDictionary<string,int> partyHp)
        {
            if(index<0 || index>=EncounterCount) throw new ArgumentOutOfRangeException(nameof(index));
            var room=EncounterCount==1?entryState:Room(index);
            var next=partyHp==null?room:EncounterBuilder.Build(room,partyHp);
            entryHealth=partyHp==null?null:next.Units.Where(unit=>!unit.Enemy).ToDictionary(unit=>unit.Id,unit=>unit.Hp);
            if(index==0)FloorStartHealth=entryHealth;
            entryState=next;
            EncounterIndex=index;
            Trials.Clear();
            Reset();
        }
        // The encounter's one correction changes B's preference for the remaining steps.
        public void Correct(Preference preference)
        {
            if(!Started)throw new InvalidOperationException("Start first");
            Replay.Correct(preference);
            Preference=preference;
            correction=new BattleInput(Replay.State.Step,preference);
        }

        public void TargetOnce(string actor,string target)
        {
            if(!Started)throw new InvalidOperationException("Start first");
            Replay.TargetOnce(actor,target);
            correction=new BattleInput(Replay.State.Step,actor,target);
        }

        public void RetreatOnce()
        {
            Replay.RetreatOnce();
            correction=new BattleInput(Replay.State.Step);
        }

        internal bool HasReachedAnotherRoom=>FloorNumber>1 || EncounterIndex>0;

        public BattleCheckpoint CaptureBattle(FloorCheckpoint floor=null,string preparationNote=null)
        {
            if(!Started && !HasReachedAnotherRoom && preparationNote==null)throw new InvalidOperationException("Start first");
            return new BattleCheckpoint(EncounterIndex,Replay.InitialPreference,Replay.State.Step,Started?Prediction:preparationNote??Prediction,correction,floor,entryHealth,FloorNumber,Started,Relic,RewardResolved,AttemptId,FloorStartHealth);
        }

        public void RestoreBattle(BattleCheckpoint checkpoint) => RestoreBattle(checkpoint,out _);

        internal void RestoreBattle(BattleCheckpoint checkpoint,out ResolvedStep directedResult)
        {
            directedResult=null;
            if(checkpoint==null)throw new ArgumentNullException(nameof(checkpoint));
            if(checkpoint.FloorNumber!=FloorNumber || checkpoint.EncounterIndex!=EncounterIndex)throw new ArgumentException("Load the saved encounter before restoring its battle",nameof(checkpoint));

            var restored=new Replay(entryState,checkpoint.InitialPreference);
            for(var step=0;step<=checkpoint.Steps;step++)
            {
                if(checkpoint.Input?.At==step)checkpoint.Input.Apply(restored);
                if(step==checkpoint.Steps)break;
                var directedActor=restored.PendingTargetActor;
                var result=restored.Advance();
                if(directedActor!=null && restored.PendingTargetActor==null)directedResult=result;
            }

            if(checkpoint.RewardResolved && (EncounterIndex!=EncounterCount-1 || restored.State.Outcome!=Outcome.Victory))
                throw new ArgumentException("Saved reward requires the final victory",nameof(checkpoint));
            if(FloorNumber>=3 && checkpoint.EntryRelic!=Relic)
                throw new ArgumentException("Load the saved relic before restoring its battle",nameof(checkpoint));
            Relic=checkpoint.Relic;
            RewardResolved=checkpoint.RewardResolved;
            if(checkpoint.FloorStartHealth!=null)
            {
                // Validate keys and HP bounds against the floor's initial party.
                EncounterBuilder.Build(EncounterCount==1?entryState:Room(0),checkpoint.FloorStartHealth);
                FloorStartHealth=checkpoint.FloorStartHealth;
            }

            Replay=restored;
            Preference=restored.Preference;
            Prediction=checkpoint.Prediction;
            correction=checkpoint.Input;
            Started=checkpoint.Started;
            AttemptId=checkpoint.AttemptId;
            if(Started && restored.State.Outcome==Outcome.Active && AttemptId=="")AttemptId=Guid.NewGuid().ToString("N");
            if(restored.State.Outcome!=Outcome.Active)
                Trials[restored.InitialPreference]=new MobileTrial(restored,Prediction);
        }

        public void Start(string prediction)
        { if(Started) throw new InvalidOperationException("Already started"); Prediction=prediction??""; AttemptId=Guid.NewGuid().ToString("N"); Started=true; }
        public ResolvedStep Advance()
        {
            if(!Started) throw new InvalidOperationException("Start first");
            var step=Replay.Advance();
            if(step.State.Outcome!=Outcome.Active) Trials[Replay.InitialPreference]=new MobileTrial(Replay,Prediction);
            return step;
        }
    }
    public sealed class BattleInput
    {
        public int At { get; }
        public bool IsRetreat { get; }

        public BattleInput(int at) { At=at; IsRetreat=true; }
        public Preference? Policy { get; }
        public string Actor { get; }
        public string Target { get; }

        public BattleInput(int at,Preference policy)
        {
            At=at;
            Policy=policy;
        }

        public BattleInput(int at,string actor,string target)
        {
            At=at;
            Actor=actor;
            Target=target;
        }

        internal void Apply(Replay replay)
        {
            if(IsRetreat)replay.RetreatOnce();
            else if(Policy.HasValue)replay.Correct(Policy.Value);
            else replay.TargetOnce(Actor,Target);
        }
    }

    public sealed class BattleCheckpoint
    {
        public int EncounterIndex { get; }
        public Preference InitialPreference { get; }
        public int Steps { get; }
        public string Prediction { get; }
        public BattleInput Input { get; }
        public FloorCheckpoint Floor { get; }
        public IReadOnlyDictionary<string,int> EntryHealth { get; }
        public int FloorNumber { get; }
        public bool Started { get; }
        public string Relic { get; }
        public bool RewardResolved { get; }
        internal string AttemptId { get; }
        internal IReadOnlyDictionary<string,int> FloorStartHealth { get; }
        public string EntryRelic => RelicsBeforeFloor(FloorNumber,Relic);
        internal static string RelicsBeforeFloor(int floor,string relic)
            => floor<3?"":string.Join(",",relic.Split(',').Where(id=>RelicFloor(id)<floor));
        private static int RelicFloor(string id)
            => id==BattleRules.DawnDew || id==BattleRules.PilgrimBell?4:
                id==BattleRules.PetalCrest || id==BattleRules.RingOfAccord?3:2;

        public BattleCheckpoint(int encounterIndex,Preference initialPreference,int steps,string prediction,BattleInput input,FloorCheckpoint floor=null,IReadOnlyDictionary<string,int> entryHealth=null,int floorNumber=1,bool started=true,string relic="",bool rewardResolved=false,string attemptId="",IReadOnlyDictionary<string,int> floorStartHealth=null)
        {
            if(steps<0 || steps>Rules.ActionLimit)throw new ArgumentOutOfRangeException(nameof(steps));
            if(input!=null && (input.At<0 || input.At>steps))throw new ArgumentException("The correction must be within the saved battle",nameof(input));
            if(floorNumber<1 || floorNumber>5)throw new ArgumentOutOfRangeException(nameof(floorNumber));
            if(!started && (encounterIndex<0 || steps!=0 || input!=null || floor!=null))
                throw new ArgumentException("Invalid battle preparation checkpoint");
            if((rewardResolved && ((floorNumber<2 || floorNumber>4) || !started)) ||
                (relic!="" && floorNumber<3 && !rewardResolved))
                throw new ArgumentException("Relic is inconsistent with floor progress");
            Relic=BattleRules.WithRelic(relic).Relic;
            if(relic!="" && relic.Split(',').Any(id=>RelicFloor(id)>floorNumber ||
                (RelicFloor(id)==floorNumber && !rewardResolved)))
                throw new ArgumentException("Relic is unavailable before the floor reward");
            RewardResolved=rewardResolved;
            if(attemptId!="" && (!started || !Guid.TryParseExact(attemptId,"N",out _)))
                throw new ArgumentException("Invalid battle attempt",nameof(attemptId));
            AttemptId=attemptId;
            FloorNumber=floorNumber;
            Started=started;
            EncounterIndex=encounterIndex;
            InitialPreference=initialPreference;
            Steps=steps;
            Prediction=prediction??"";
            Input=input;
            Floor=floor;
            EntryHealth=CopyHealth(entryHealth);
            FloorStartHealth=CopyHealth(floorStartHealth);
        }
        private static IReadOnlyDictionary<string,int> CopyHealth(IReadOnlyDictionary<string,int> health)
            => health==null?null:new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(
                health.ToDictionary(entry=>entry.Key,entry=>entry.Value));

    }

    public sealed class MobileTrial
    {
        public string Prediction { get; }
        public string Hash { get; }
        public Outcome Outcome { get; }
        public int Actions { get; }
        public int Heals { get; }
        public int Alive { get; }
        public string Hp { get; }
        public MobileTrial(Replay replay,string prediction)
        {
            Prediction=prediction; Hash=replay.Hash(); Outcome=replay.State.Outcome; Actions=replay.State.Step;
            Heals=replay.State.HealCharges; Alive=replay.State.Units.Count(u=>!u.Enemy && u.Alive);
            Hp=string.Join("  ",replay.State.Units.Where(u=>!u.Enemy).Select(u=>u.Id+":"+u.Hp));
        }
    }
}
