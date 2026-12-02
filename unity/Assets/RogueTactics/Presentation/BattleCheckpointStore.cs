using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using RogueTactics.Core;
using RogueTactics.Core.Exploration;
using RogueTactics.Core.G1;
using UnityEngine;

namespace RogueTactics.Presentation
{
    public enum BattleCheckpointReadStatus { Loaded, Missing, Rejected, Unavailable }

    public sealed class BattleCheckpointStore
    {
        private const int FormatVersion = 1;
        private const int FixedBattleRules = 1;
        private const int CarriedHealthRules = 2;
        private readonly string path;
        private string HistoryPath=>Path.Combine(Path.GetDirectoryName(path),"records.json");
        private string PendingHistoryPath=>Path.Combine(Path.GetDirectoryName(path),"records.pending.json");
        private const int HistoryLimit=200;
        internal const int HistoryRules=3;

        public BattleCheckpointStore(string path)
        {
            this.path = Path.GetFullPath(path);
        }

        public bool TryWrite(BattleCheckpoint checkpoint)
        {
            if(checkpoint==null)throw new ArgumentNullException(nameof(checkpoint));
            var record=new SavedBattle
            {
                format=FormatVersion,
                rules=checkpoint.EntryHealth==null?FixedBattleRules:CarriedHealthRules,
                entryHealth=EncodeHealth(checkpoint.EntryHealth),
                floorStart=EncodeHealth(checkpoint.FloorStartHealth),
                room=checkpoint.EncounterIndex,
                floor=checkpoint.FloorNumber,
                preparing=!checkpoint.Started,
                attempt=checkpoint.AttemptId,
                relic=checkpoint.Relic,
                rewardResolved=checkpoint.RewardResolved,
                policy=(int)checkpoint.InitialPreference,
                steps=checkpoint.Steps,
                note=checkpoint.Prediction,
                exploring=checkpoint.Floor!=null,
                exploration=checkpoint.Floor==null?null:new SavedExploration(checkpoint.Floor),
                inputs=checkpoint.Input==null?Array.Empty<SavedInput>():new[]{new SavedInput(checkpoint.Input)}
            };
            return TryWriteJson(path,JsonUtility.ToJson(record));
        }

        private static bool TryWriteJson(string path,string json)
        {
            var temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporary,json);
                if(File.Exists(path))File.Replace(temporary,path,null);
                else File.Move(temporary,path);
                return true;
            }
            catch(Exception error) when(IsFileAccessError(error))
            {
                return false;
            }
            finally
            {
                try { File.Delete(temporary); }
                catch(Exception error) when(IsFileAccessError(error)) { }
            }
        }

        [Serializable]
        internal sealed class SavedSettings
        {
            public int format=1;
            public int battleSpeed=1;
            // Zero follows the system default. One and two are explicit off and on.
            public int reduceMotion;
            public bool showPredictionMemo;
            public bool hapticsDisabled;
            // Zero means a save written before the sound setting existed.
            public int soundEffectLevel;
            public int ambientSoundLevel;
            public int SoundEffectVolume=>soundEffectLevel is >=1 and <=101?soundEffectLevel-1:80;
            public int AmbientSoundVolume=>ambientSoundLevel is >=1 and <=101?ambientSoundLevel-1:60;
            public SavedSettings Copy()=>(SavedSettings)MemberwiseClone();
        }

        private string SettingsPath=>Path.Combine(Path.GetDirectoryName(path),"settings.json");

        internal SavedSettings ReadSettings()
        {
            try
            {
                var settings=JsonUtility.FromJson<SavedSettings>(File.ReadAllText(SettingsPath));
                if(settings?.format!=1)return new SavedSettings();
                settings.battleSpeed=settings.battleSpeed==2?2:1;
                if(settings.reduceMotion<0 || settings.reduceMotion>2)settings.reduceMotion=0;
                return settings;
            }
            catch(Exception error) when(IsFileAccessError(error) || error is ArgumentException) { return new SavedSettings(); }
        }

        internal bool TryWriteSettings(SavedSettings settings)
            => TryWriteJson(SettingsPath,JsonUtility.ToJson(settings));

        [Serializable]
        internal sealed class HistoryEntry
        {
            public string when,room,note,outcome,hp,hash,attempt;
            public int rules,floor,policy,corrected,survivors,steps;
            public string[] board;
        }

        [Serializable]
        private sealed class SavedHistory
        {
            public int format;
            public HistoryEntry[] items;
        }

        private readonly List<HistoryEntry> pendingHistory=new List<HistoryEntry>();
        internal bool HasUnsavedHistory=>pendingHistory.Count>0;

        internal bool TryReadHistory(out HistoryEntry[] entries)
        {
            var recoveryReadable=TryReadStoredHistory(PendingHistoryPath,out var recovered);
            if(recovered.Length>0)
            {
                var attempts=new HashSet<string>(pendingHistory.Select(entry=>entry.attempt));
                pendingHistory.AddRange(recovered.Where(entry=>!string.IsNullOrEmpty(entry.attempt) &&
                    attempts.Add(entry.attempt)).Take(HistoryLimit-pendingHistory.Count));
            }
            var readable=TryReadStoredHistory(HistoryPath,out entries);
            if(!HasUnsavedHistory)return readable;
            if(readable)
            {
                var storedAttempts=new HashSet<string>(entries.Select(entry=>entry.attempt));
                var additions=pendingHistory.Where(entry=>!storedAttempts.Contains(entry.attempt)).ToArray();
                var merged=additions.Concat(entries).Take(HistoryLimit).ToArray();
                if(additions.Length==0 || WriteHistory(HistoryPath,merged))
                {
                    entries=merged;
                    pendingHistory.Clear();
                    if(recovered.Length>0)
                    {
                        try { File.Delete(PendingHistoryPath); }
                        catch(Exception error) when(IsFileAccessError(error)) { } // Retried by attempt ID on next read.
                    }
                    return true;
                }
            }
            if(recoveryReadable && !pendingHistory.Select(e=>e.attempt).SequenceEqual(recovered.Select(e=>e.attempt)))
                WriteHistory(PendingHistoryPath,pendingHistory.ToArray());
            return readable;
        }

        private static bool WriteHistory(string file,HistoryEntry[] items)
            => TryWriteJson(file,JsonUtility.ToJson(new SavedHistory {format=1,items=items}));

        private static bool TryReadStoredHistory(string file,out HistoryEntry[] entries)
        {
            entries=Array.Empty<HistoryEntry>();
            try
            {
                var data=JsonUtility.FromJson<SavedHistory>(File.ReadAllText(file));
                if(data==null || data.format!=1 || data.items==null)return false;
                entries=data.items.Where(e=>e!=null && e.floor>=1 && e.floor<=5 &&
                    Enum.IsDefined(typeof(Preference),e.policy) && !string.IsNullOrEmpty(e.room))
                    .Take(HistoryLimit).ToArray();
                return true;
            }
            catch(FileNotFoundException) { return true; }
            catch(DirectoryNotFoundException) { return true; }
            catch(Exception error) when(IsFileAccessError(error) || error is ArgumentException) { return false; }
        }

        internal static string[] CaptureRoomBoard(EncounterState room)
        {
            var board=new char[room.Height][];
            for(var row=0;row<board.Length;row++)
                board[row]=Enumerable.Repeat('.',room.Width).ToArray();
            foreach(var unit in room.Units)
                board[room.Height-1-unit.Position.Y][unit.Position.X]=unit.Id[0];
            return board.Select(row=>new string(row)).ToArray();
        }

        internal void Record(MobileG1Session session)
        {
            var replay=session.Replay;
            if(replay.State.Outcome==Outcome.Active || session.AttemptId=="")return;
            if(pendingHistory.Any(entry=>entry.attempt==session.AttemptId))
            {
                TryReadHistory(out _);
                return;
            }
            var trial=new MobileTrial(replay,session.Prediction);
            var entry=new HistoryEntry
            {
                when=DateTime.UtcNow.ToString("O",System.Globalization.CultureInfo.InvariantCulture),
                attempt=session.AttemptId,rules=HistoryRules,room=session.RoomId,floor=session.FloorNumber,
                policy=(int)replay.InitialPreference,corrected=replay.CorrectionsLeft==0?1:0,
                note=trial.Prediction,outcome=trial.Outcome.ToString(),survivors=trial.Alive,
                hp=trial.Hp,steps=trial.Actions,hash=trial.Hash,board=CaptureRoomBoard(session.EntryState)
            };
            pendingHistory.Insert(0,entry);
            if(pendingHistory.Count>HistoryLimit)pendingHistory.RemoveAt(HistoryLimit);
            TryReadHistory(out _);
        }

        private static SavedHealth[] EncodeHealth(IReadOnlyDictionary<string,int> health)
            => health?.Select(entry=>new SavedHealth{actor=entry.Key,hp=entry.Value}).ToArray();

        private static IReadOnlyDictionary<string,int> DecodeHealth(SavedHealth[] health)
        {
            if(health==null || health.Length!=4 ||
                health.Any(entry=>entry==null || string.IsNullOrEmpty(entry.actor) || entry.hp<=0))
                throw new ArgumentException("Invalid saved health");
            return health.ToDictionary(entry=>entry.actor,entry=>entry.hp);
        }

        public BattleCheckpointReadStatus Read(out BattleCheckpoint checkpoint)
        {
            checkpoint=null;
            string json;
            try { json=File.ReadAllText(path); }
            catch(FileNotFoundException) { return BattleCheckpointReadStatus.Missing; }
            catch(DirectoryNotFoundException) { return BattleCheckpointReadStatus.Missing; }
            catch(Exception error) when(IsFileAccessError(error)) { return BattleCheckpointReadStatus.Unavailable; }

            var record=new SavedBattle();
            try
            {
                JsonUtility.FromJsonOverwrite(json,record);
                if(record.format!=FormatVersion || (record.rules!=FixedBattleRules && record.rules!=CarriedHealthRules) || record.room<0
                    || !IsSavedPolicy(record.policy,record.floor) || record.inputs==null || record.inputs.Length>1)
                    throw new ArgumentException("Invalid or unsupported saved battle");
                var input=record.inputs.Length==0?null:record.inputs[0]?.ToBattleInput(record.floor)
                    ?? throw new ArgumentException("Missing saved battle input");
                var health=record.rules==CarriedHealthRules?DecodeHealth(record.entryHealth):null;
                var floorStart=record.floorStart==null || record.floorStart.Length==0?null:DecodeHealth(record.floorStart);
                checkpoint=new BattleCheckpoint(record.room,(Preference)record.policy,record.steps,record.note,input,record.exploring
                    ? (record.exploration ?? throw new ArgumentException("Missing saved exploration")).ToFloorCheckpoint()
                    : null,health,record.floor,!record.preparing,record.relic??"",record.rewardResolved,record.attempt??"",floorStart);
                return BattleCheckpointReadStatus.Loaded;
            }
            catch(ArgumentException)
            {
                var status=RejectCurrent();
                if(status==BattleCheckpointReadStatus.Rejected)checkpoint=RecoveryFrom(record);
                return status;
            }
        }

        private static BattleCheckpoint RecoveryFrom(SavedBattle record)
        {
            if(record.format!=FormatVersion || record.floor<2 || record.floor>5 ||
                record.floorStart==null || record.floorStart.Length==0)return null;
            try
            {
                var health=DecodeHealth(record.floorStart);
                var relic=BattleCheckpoint.RelicsBeforeFloor(record.floor,record.relic??"");
                return new BattleCheckpoint(0,Preference.ProtectAnchor,0,"",null,entryHealth:health,
                    floorNumber:record.floor,started:false,relic:relic,floorStartHealth:health);
            }
            catch(ArgumentException) { return null; }
        }

        internal BattleCheckpointReadStatus RejectCurrent()
        {
            try { File.Move(path,path+".rejected."+Guid.NewGuid().ToString("N")); }
            catch(Exception error) when(IsFileAccessError(error)) { return BattleCheckpointReadStatus.Unavailable; }
            return BattleCheckpointReadStatus.Rejected;
        }

        internal bool TryClear()
        {
            try { File.Delete(path); return true; }
            catch(DirectoryNotFoundException) { return true; }
            catch(Exception error) when(IsFileAccessError(error)) { return false; }
        }

        private static bool IsSavedPolicy(int value,int floor)
            =>value==(int)Preference.ProtectAnchor || value==(int)Preference.DirectAttack || (floor>=2 && value==(int)Preference.Balanced);

        private static bool IsFileAccessError(Exception error)
            => error is IOException || error is UnauthorizedAccessException || error is NotSupportedException;

        [Serializable]
        private sealed class SavedBattle
        {
            public int format;
            public int rules;
            public int room=-1;
            public int floor=1;
            public bool preparing;
            public string attempt;
            public string relic;
            public bool rewardResolved;
            public int policy=-1;
            public int steps=-1;
            public string note;
            public SavedInput[] inputs;
            public SavedHealth[] entryHealth;
            public SavedHealth[] floorStart;
            public bool exploring;
            public SavedExploration exploration;
        }

        [Serializable]
        private sealed class SavedHealth
        {
            public string actor;
            public int hp;
        }

        [Serializable]
        private sealed class SavedExploration
        {
            public SavedCell[] party;
            public SavedCell[] known;
            public int[] rooms;
            public bool victoryRestApplied;
            public bool springUsed;

            public SavedExploration(FloorCheckpoint floor)
            {
                party=floor.Party.Select(entry=>new SavedCell(entry.Value,entry.Key)).ToArray();
                known=floor.KnownCells.Select(cell=>new SavedCell(cell,"")).ToArray();
                rooms=floor.DiscoveredRooms.ToArray();
                victoryRestApplied=floor.VictoryRestApplied;
                springUsed=floor.SpringUsed;
            }

            public FloorCheckpoint ToFloorCheckpoint()
            {
                if(party==null || known==null || rooms==null || party.Any(cell=>cell==null || string.IsNullOrEmpty(cell.actor))
                    || known.Any(cell=>cell==null))
                    throw new ArgumentException("Invalid saved exploration");
                return new FloorCheckpoint(party.Select(cell=>new KeyValuePair<string,GridPosition>(cell.actor,cell.Position)),
                    known.Select(cell=>cell.Position),rooms,victoryRestApplied,springUsed);
            }
        }

        [Serializable]
        private sealed class SavedCell
        {
            public string actor;
            public int x;
            public int y;
            public GridPosition Position=>new GridPosition(x,y);

            public SavedCell(GridPosition position,string actor)
            {
                this.actor=actor;
                x=position.X;
                y=position.Y;
            }
        }

        [Serializable]
        private sealed class SavedInput
        {
            public int at;
            public string kind;
            public int policy;
            public string actor;
            public string target;

            public SavedInput(BattleInput input)
            {
                at=input.At;
                kind=input.IsRetreat?"retreat":input.Policy.HasValue?"correct":"target";
                policy=input.Policy.HasValue?(int)input.Policy.Value:-1;
                actor=input.Actor;
                target=input.Target;
            }

            public BattleInput ToBattleInput(int floor)
            {
                if(kind=="retreat" && floor==5)return new BattleInput(at);
                if(kind=="correct" && IsSavedPolicy(policy,floor))
                    return new BattleInput(at,(Preference)policy);
                if(kind=="target" && !string.IsNullOrEmpty(actor) && !string.IsNullOrEmpty(target))
                    return new BattleInput(at,actor,target);
                throw new ArgumentException("Invalid saved battle input");
            }
        }
    }
}
