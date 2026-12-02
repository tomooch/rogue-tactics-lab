using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RogueTactics.Core.G1
{
    // Anonymous experiment roles. These are NOT the approved named character roster.
    public enum EnemyKind { Hunter=0, Moss=1, Bloom=2, Cap=3, Bat=4, Guardian=5 }
    public enum Role { Anchor, Protector, Flanker, Support, Enemy }
    public enum Preference { ProtectAnchor=0, DirectAttack=1, Balanced=2 }
    public enum ActionKind { Maintain, Move, Attack, Protect, Heal, Telegraph, Strike }
    public enum IntentReason { Protect, ApproachToProtect, HealLowest, ApproachWounded, FlankAttack,
        AttackAdjacent, ApproachEnemy, Blocked, NoTarget, Ordered, HuntNearest, HuntWeakest, GuardNeighbour, Leap, Telegraph, Strike, Retreat }
    public enum EventKind { Action, Move, Protect, Damage, Heal, Counter, Death, End, Telegraph, Strike }
    [Flags]
    public enum EventTags { None=0, Guarded=1, Lethal=2, Flanked=4, Counter=8, Overkill=16 }
    public enum Outcome { Active, Victory, Defeat, Limit }

    public sealed class Unit
    {
        public string Id { get; }
        public Role Role { get; }
        public EnemyKind Kind { get; }
        // Authored encounter metadata. Combat and replay serialization ignore appearance.
        public bool AlternateAppearance { get; }
        public bool Enemy => Role == Role.Enemy;
        public int MaxHp { get; }
        public int Attack { get; }
        public int Hp { get; internal set; }
        public GridPosition Position { get; internal set; }
        public bool Alive => Hp > 0;
        public Unit(string id, Role role, int hp, int attack, GridPosition position)
            : this(id,role,hp,attack,position,EnemyKind.Hunter) {}
        public Unit(string id, Role role, int hp, int attack, GridPosition position, EnemyKind kind)
            : this(id,role,hp,attack,position,kind,false) {}
        public Unit(string id, Role role, int hp, int attack, GridPosition position, EnemyKind kind, bool alternateAppearance)
        {
            if(!Enum.IsDefined(typeof(EnemyKind),kind) || (role!=Role.Enemy && kind!=EnemyKind.Hunter))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if(alternateAppearance && role!=Role.Enemy)
                throw new ArgumentOutOfRangeException(nameof(alternateAppearance));
            Id=id; Role=role; Hp=MaxHp=hp; Attack=attack; Position=position; Kind=kind;
            AlternateAppearance=alternateAppearance;
        }
        internal Unit(string id, Role role, int maxHp, int hp, int attack, GridPosition position)
            : this(id, role, maxHp, attack, position)
        {
            if(hp<=0 || hp>maxHp)throw new ArgumentOutOfRangeException(nameof(hp));
            Hp=hp;
        }
        internal Unit Copy() => new Unit(Id, Role, MaxHp, Attack, Position, Kind, AlternateAppearance) { Hp = Hp };
    }

    public sealed class BattleRules
    {
        public const string WatchLantern = "watch_lantern";
        public const string ThornCharm = "thorn_charm";
        public const string PetalCrest = "petal_crest";
        public const string RingOfAccord = "ring_of_accord";
        public const string DawnDew = "dawn_dew";
        public const string PilgrimBell = "pilgrim_bell";
        public int InitialHeals => Has(DawnDew)?1:Has(PilgrimBell)?3:2;
        public int HealAmount => Has(DawnDew)?6:Has(PilgrimBell)?3:4;
        public static BattleRules Default { get; } = new BattleRules("");
        public string Relic { get; }
        private readonly string[] relics;
        public bool Has(string id) => relics.Contains(id);
        public int ProtectRange => Has(WatchLantern) ? 2 : 1;
        public int CounterDamage => Has(ThornCharm) ? 3 : 2;
        public int GuardReduction => Has(PetalCrest) ? 4 : 3;

        private BattleRules(string relic)
        {
            Relic=relic;
            relics=relic==""?Array.Empty<string>():relic.Split(',');
            if(relics.Any(id=>id!=WatchLantern && id!=ThornCharm && id!=PetalCrest && id!=RingOfAccord && id!=DawnDew && id!=PilgrimBell) ||
                relics.Count(id=>id==WatchLantern || id==ThornCharm)>1 ||
                relics.Count(id=>id==PetalCrest || id==RingOfAccord)>1 ||
                relics.Count(id=>id==DawnDew || id==PilgrimBell)>1)
                throw new ArgumentException("Invalid expedition relics",nameof(relic));
        }

        public static BattleRules WithRelic(string relic) => relic==""?Default:new BattleRules(relic);

    }

    public sealed class EncounterState
    {
        private readonly Unit[] units;
        public IReadOnlyList<Unit> Units => Array.AsReadOnly(units);
        public int Width { get; }
        public int Height { get; }
        public int Step { get; internal set; }
        public int Cursor { get; internal set; }
        public int HealCharges { get; internal set; } = 2;
        public BattleRules RuleSet { get; }
        public bool Guard { get; internal set; }
        public IReadOnlyList<GridPosition> Telegraphed { get; internal set; } = Array.Empty<GridPosition>();
        public string EnemyGuard { get; internal set; } = "";
        public Outcome Outcome { get; internal set; }
        private readonly string[] initiative;
        public IReadOnlyList<string> Initiative => Array.AsReadOnly(initiative);
        public EncounterState(int width, int height, IEnumerable<Unit> source) : this(width, height, source, Fixture.Initiative) {}
        public EncounterState(int width, int height, IEnumerable<Unit> source, IEnumerable<string> order, BattleRules ruleSet = null)
        {
            RuleSet = ruleSet ?? BattleRules.Default;
            HealCharges=RuleSet.InitialHeals;
            Width = width; Height = height; units = source.Select(u => u.Copy()).ToArray(); initiative = order.ToArray();
            if (width < 1 || height < 1 || units.Select(u => u.Id).Distinct().Count() != units.Length ||
                units.Any(u => u.Hp <= 0 || u.Attack < 0 || !Inside(u.Position)) ||
                units.Select(u => u.Position).Distinct().Count() != units.Length ||
                // A supplied order must name exactly these actors; the implied G1 order keeps its old leniency.
                (!ReferenceEquals(order, Fixture.Initiative) && (initiative.Length != units.Length ||
                 !initiative.OrderBy(i => i, StringComparer.Ordinal).SequenceEqual(units.Select(u => u.Id).OrderBy(i => i, StringComparer.Ordinal)))))
                throw new ArgumentException("Invalid encounter fixture");
        }
        public Unit Find(string id) => units.FirstOrDefault(u => u.Id == id);
        public bool Inside(GridPosition p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;
        public bool Empty(GridPosition p) => Inside(p) && !units.Any(u => u.Alive && u.Position.Equals(p));
        private EncounterState(EncounterState source)
        { Width = source.Width; Height = source.Height; units = source.units.Select(u => u.Copy()).ToArray(); initiative = source.initiative;
          RuleSet = source.RuleSet; Step = source.Step; Cursor = source.Cursor; HealCharges = source.HealCharges; Guard = source.Guard; EnemyGuard = source.EnemyGuard; Telegraphed=source.Telegraphed; Outcome = source.Outcome; }
        public EncounterState Copy() => new EncounterState(this);
        public string Serialize()
        {
            var b = new StringBuilder();
            b.AppendFormat(CultureInfo.InvariantCulture, "g1-v1|{0},{1}|{2},{3},{4},{5},{6}", Width, Height, Step, Cursor, HealCharges, Guard ? 1 : 0, (int)Outcome);
            foreach (var u in units)
                b.AppendFormat(CultureInfo.InvariantCulture, "|{0},{1},{2},{3},{4},{5},{6}", u.Id, (int)u.Role, u.MaxHp, u.Hp, u.Attack, u.Position.X, u.Position.Y);
            // The frozen G1 order is implied, which keeps existing G1 serializations and hashes byte-identical.
            if (!initiative.SequenceEqual(Fixture.Initiative)) b.Append("|order:").Append(string.Join(",", initiative));
            var kinds=units.Where(unit=>unit.Kind!=EnemyKind.Hunter).OrderBy(unit=>unit.Id,StringComparer.Ordinal)
                .Select(unit=>unit.Id+"="+((int)unit.Kind).ToString(CultureInfo.InvariantCulture)).ToArray();
            if(kinds.Length>0)b.Append("|kinds:").Append(string.Join(",",kinds));
            if(Telegraphed.Count>0)b.Append("|area:").Append(string.Join(";",Telegraphed.Select(cell=>cell.X+","+cell.Y)));
            if(EnemyGuard!="")b.Append("|enemyGuard:").Append(EnemyGuard);
            if(RuleSet.Relic!="")b.Append("|relic:").Append(RuleSet.Relic);
            return b.ToString();
        }
    }

    public readonly struct Command
    {
        // One explicitly requested Core action. Chunk/horizon belong to adapters, not game UX defaults.
        public Preference Preference { get; }
        public Command(Preference preference)
        { if (!Enum.IsDefined(typeof(Preference), preference)) throw new ArgumentOutOfRangeException(nameof(preference)); Preference = preference; }
    }
    public sealed class Plan
    {
        public string Actor { get; }
        public string Target { get; }
        public ActionKind Kind { get; }
        public GridPosition Destination { get; }
        public string Reason { get; }
        public IntentReason Why { get; }
        public IReadOnlyList<GridPosition> Area { get; }
        internal Plan(Unit actor, ActionKind kind, Unit target, GridPosition destination, string reason, IntentReason why, IReadOnlyList<GridPosition> area=null)
        { Area=area??Array.Empty<GridPosition>(); Actor = actor.Id; Kind = kind; Target = target?.Id ?? ""; Destination = destination; Reason = reason; Why = why; }
        public string Serialize() => string.Join(",", Actor, (int)Kind, Target, Destination.X.ToString(CultureInfo.InvariantCulture), Destination.Y.ToString(CultureInfo.InvariantCulture), Reason)+(Area.Count==0?"":"|area:"+string.Join(";",Area.Select(cell=>cell.X+","+cell.Y)));
    }
    public sealed class BattleEvent
    {
        public int Step { get; }
        public EventKind Kind { get; }
        public string Actor { get; }
        public string Target { get; }
        public int Amount { get; }
        public int HpAfter { get; }
        public GridPosition Position { get; }
        public string Detail { get; }
        public EventTags Tags { get; }
        public int Prevented { get; }
        public string Guardian { get; }
        public Outcome Result { get; }
        public string Relic { get; }
        public IReadOnlyList<GridPosition> Area { get; }
        internal BattleEvent(int step, EventKind kind, string actor, string target, int amount, int hp, GridPosition position, string detail,
            EventTags tags = EventTags.None, int prevented = 0, string guardian = "", Outcome result = Outcome.Active, string relic = "", IReadOnlyList<GridPosition> area=null)
        {
            Step = step; Kind = kind; Actor = actor; Target = target; Amount = amount; HpAfter = hp; Position = position; Detail = detail;
            Tags = tags; Prevented = prevented; Guardian = guardian; Result = result; Relic = relic; Area=area??Array.Empty<GridPosition>();
        }
        // Keep the existing replay representation stable. The typed fields are derived during resolution.
        public string Serialize() => string.Join(",", Step.ToString(CultureInfo.InvariantCulture), (int)Kind, Actor, Target,
            Amount.ToString(CultureInfo.InvariantCulture), HpAfter.ToString(CultureInfo.InvariantCulture), Position.X.ToString(CultureInfo.InvariantCulture), Position.Y.ToString(CultureInfo.InvariantCulture), Detail);
    }
    public sealed class ResolvedStep
    {
        public EncounterState State { get; }
        public Plan Plan { get; }
        public IReadOnlyList<BattleEvent> Events { get; }
        internal ResolvedStep(EncounterState state, Plan plan, List<BattleEvent> events)
        { State = state; Plan = plan; Events = events.AsReadOnly(); }
    }

    public static class PartyRecovery
    {
        public static IReadOnlyDictionary<string,int> AfterVictory(EncounterState battle,int revivalPercent)
        {
            if(battle==null)throw new ArgumentNullException(nameof(battle));
            if(battle.Outcome!=Outcome.Victory)throw new InvalidOperationException("Recovery requires a victory");
            if(revivalPercent<1 || revivalPercent>100)throw new ArgumentOutOfRangeException(nameof(revivalPercent));
            return new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(
                battle.Units.Where(unit=>!unit.Enemy).ToDictionary(unit=>unit.Id,unit=>
                {
                    var baseHp=unit.Alive?unit.Hp:RoundedPercent(unit.MaxHp,revivalPercent);
                    return (int)Math.Min(unit.MaxHp,(long)baseHp+RoundedPercent(unit.MaxHp,25));
                }));
        }

        private static int RoundedPercent(int maxHp,int percent)=>(int)(((long)maxHp*percent+99)/100);
    }

    public static class EncounterBuilder
    {
        public static EncounterState Build(EncounterState room, IReadOnlyDictionary<string,int> partyHp)
        {
            if(room==null)throw new ArgumentNullException(nameof(room));
            if(partyHp==null)throw new ArgumentNullException(nameof(partyHp));
            var allies=room.Units.Where(unit=>!unit.Enemy).ToArray();
            if(partyHp.Count!=allies.Length || allies.Any(unit=>!partyHp.ContainsKey(unit.Id)))
                throw new ArgumentException("Health is required for exactly the allies in the room",nameof(partyHp));

            var units=room.Units.Select(unit=>unit.Enemy
                ? unit
                : new Unit(unit.Id,unit.Role,unit.MaxHp,partyHp[unit.Id],unit.Attack,unit.Position));
            return new EncounterState(room.Width,room.Height,units,room.Initiative,room.RuleSet);
        }
    }

    public static class Fixture
    {
        internal static readonly string[] Initiative = { "B", "X", "A", "C", "Y", "D" };
        public static EncounterState Baseline() => new EncounterState(5, 5, new[] {
            new Unit("A", Role.Anchor, 18, 5, new GridPosition(2,2)),
            new Unit("B", Role.Protector, 16, 4, new GridPosition(1,2)),
            new Unit("C", Role.Flanker, 12, 4, new GridPosition(3,3)),
            new Unit("D", Role.Support, 10, 2, new GridPosition(1,1)),
            new Unit("X", Role.Enemy, 18, 6, new GridPosition(2,3)),
            new Unit("Y", Role.Enemy, 14, 5, new GridPosition(3,2), EnemyKind.Hunter, alternateAppearance:true) });
        // Gauntlet experiment: the same four allies meet differently placed guardians.
        // Encounter 0 is the frozen G1 fixture. Later layouts were chosen so that neither
        // preference is always right (see VERIFICATION). Allies always start at full HP.
        public static EncounterState Encounter(int index)
        {
            switch (index)
            {
                case 0: return Baseline();
                case 1: return new EncounterState(5, 5, new[] {
                    new Unit("A", Role.Anchor, 18, 5, new GridPosition(4,4)),
                    new Unit("B", Role.Protector, 16, 4, new GridPosition(2,1)),
                    new Unit("C", Role.Flanker, 12, 4, new GridPosition(1,0)),
                    new Unit("D", Role.Support, 10, 2, new GridPosition(0,4)),
                    new Unit("X", Role.Enemy, 15, 5, new GridPosition(1,3)),
                    new Unit("Y", Role.Enemy, 11, 4, new GridPosition(2,3), EnemyKind.Hunter, alternateAppearance:true) }, new[] { "B", "D", "Y", "X", "A", "C" });
                case 2: return new EncounterState(5, 5, new[] {
                    new Unit("A", Role.Anchor, 18, 5, new GridPosition(2,3)),
                    new Unit("B", Role.Protector, 16, 4, new GridPosition(3,0)),
                    new Unit("C", Role.Flanker, 12, 4, new GridPosition(4,3)),
                    new Unit("D", Role.Support, 10, 2, new GridPosition(1,4)),
                    new Unit("X", Role.Enemy, 18, 5, new GridPosition(2,1)),
                    new Unit("Y", Role.Enemy, 22, 7, new GridPosition(0,2), EnemyKind.Hunter, alternateAppearance:true) }, new[] { "Y", "D", "A", "X", "C", "B" });
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
        public const int EncounterCount = 3;
    }

    public static class FloorTwoRooms
    {
        public static EncounterState Build(string id) => id switch
        {
            "R01" => Room((0,1),(4,0),(0,0),(3,1),
                new Unit("X",Role.Enemy,14,5,new GridPosition(2,0),EnemyKind.Moss),
                new Unit("Y",Role.Enemy,10,5,new GridPosition(2,2),EnemyKind.Bloom,alternateAppearance:true),
                new[]{"C","X","D","A","B","Y"}),
            "R04" => Room((0,0),(1,4),(3,1),(2,2),
                new Unit("X",Role.Enemy,13,5,new GridPosition(0,2),EnemyKind.Bloom),
                new Unit("Y",Role.Enemy,15,5,new GridPosition(1,1),EnemyKind.Moss,alternateAppearance:true),
                new[]{"C","D","X","Y","A","B"}),
            "R09" => Room((3,3),(0,2),(4,0),(1,3),
                new Unit("X",Role.Enemy,15,6,new GridPosition(2,2),EnemyKind.Moss),
                new Unit("Y",Role.Enemy,14,4,new GridPosition(3,1),EnemyKind.Bloom,alternateAppearance:true),
                new[]{"D","Y","A","B","X","C"}),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        private static EncounterState Room((int X,int Y) a,(int X,int Y) b,(int X,int Y) c,(int X,int Y) d,
            Unit firstEnemy,Unit secondEnemy,string[] initiative)
            => BuildRoom(new[]{a,b,c,d},new[]{firstEnemy,secondEnemy},initiative,BattleRules.Default);

        internal static EncounterState BuildRoom((int X,int Y)[] positions,Unit[] enemies,string[] initiative,BattleRules rules)
        {
            var party=Fixture.Baseline().Units.Where(unit=>!unit.Enemy).OrderBy(unit=>unit.Id,StringComparer.Ordinal)
                .Select((unit,index)=>new Unit(unit.Id,unit.Role,unit.MaxHp,unit.Attack,
                    new GridPosition(positions[index].X,positions[index].Y)));
            return new EncounterState(5,5,party.Concat(enemies),initiative,rules);
        }
    }

    public static class FloorThreeRooms
    {
        public static EncounterState Build(string id, BattleRules rules=null) => id switch
        {
            "R07" => FloorTwoRooms.BuildRoom(new[]{(2,3),(3,3),(4,3),(4,4)},new[]{
                new Unit("X",Role.Enemy,16,6,new GridPosition(2,1),EnemyKind.Moss),
                new Unit("Y",Role.Enemy,14,6,new GridPosition(3,1),EnemyKind.Moss,alternateAppearance:true)},
                new[]{"A","B","C","D","X","Y"},rules),
            "R02" => FloorTwoRooms.BuildRoom(new[]{(1,1),(0,1),(3,2),(4,2)},new[]{
                new Unit("X",Role.Enemy,15,6,new GridPosition(3,0),EnemyKind.Moss),
                new Unit("Y",Role.Enemy,17,6,new GridPosition(1,3),EnemyKind.Moss,alternateAppearance:true)},
                new[]{"D","Y","A","B","X","C"},rules),
            "R05" => FloorTwoRooms.BuildRoom(new[]{(0,3),(4,0),(3,0),(3,4)},new[]{
                new Unit("X",Role.Enemy,11,4,new GridPosition(4,2),EnemyKind.Bloom),
                new Unit("Y",Role.Enemy,16,6,new GridPosition(1,2),EnemyKind.Moss,alternateAppearance:true),
                new Unit("Z",Role.Enemy,18,6,new GridPosition(2,2),EnemyKind.Moss)},
                new[]{"Y","C","X","D","B","Z","A"},rules),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }

    public static class FloorFourRooms
    {
        public static EncounterState Build(string id, BattleRules rules=null) => id switch
        {
            "R08" => FloorTwoRooms.BuildRoom(new[]{(0,3),(3,4),(1,1),(1,0)},new[]{
                new Unit("X",Role.Enemy,20,3,new GridPosition(4,2),EnemyKind.Cap),
                new Unit("Y",Role.Enemy,14,5,new GridPosition(3,2),EnemyKind.Moss,alternateAppearance:true)},
                new[]{"C","A","D","B","Y","X"},rules),
            "R06" => FloorTwoRooms.BuildRoom(new[]{(1,1),(2,0),(0,1),(0,3)},new[]{
                new Unit("X",Role.Enemy,18,6,new GridPosition(2,3),EnemyKind.Moss),
                new Unit("Y",Role.Enemy,8,4,new GridPosition(4,1),EnemyKind.Bat,alternateAppearance:true)},
                new[]{"B","A","Y","X","C","D"},rules),
            "R10" => FloorTwoRooms.BuildRoom(new[]{(3,3),(1,4),(2,2),(3,2)},new[]{
                new Unit("X",Role.Enemy,14,6,new GridPosition(3,0),EnemyKind.Moss),
                new Unit("Y",Role.Enemy,18,5,new GridPosition(4,1),EnemyKind.Moss,alternateAppearance:true),
                new Unit("Z",Role.Enemy,12,4,new GridPosition(1,1),EnemyKind.Bloom)},
                new[]{"Y","A","B","C","Z","D","X"},rules),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }

    public static class FloorFiveRooms
    {
        public static EncounterState Build(int index,BattleRules rules) => index switch
        {
            0 => FloorTwoRooms.BuildRoom(new[]{(3,1),(2,0),(3,4),(3,0)},new[]{
                new Unit("X",Role.Enemy,10,4,new GridPosition(1,3),EnemyKind.Bloom),
                new Unit("Y",Role.Enemy,12,5,new GridPosition(2,2),EnemyKind.Bloom,alternateAppearance:true),
                new Unit("Z",Role.Enemy,18,6,new GridPosition(4,2),EnemyKind.Moss)},
                new[]{"B","Z","C","Y","A","X","D"},rules),
            1 => FloorTwoRooms.BuildRoom(new[]{(4,0),(3,2),(1,3),(0,4)},new[]{
                new Unit("X",Role.Enemy,18,6,new GridPosition(4,4),EnemyKind.Moss),
                new Unit("Y",Role.Enemy,14,5,new GridPosition(2,4),EnemyKind.Moss,alternateAppearance:true)},
                new[]{"B","Y","X","C","A","D"},rules),
            2 => FloorTwoRooms.BuildRoom(new[]{(2,1),(3,1),(1,1),(4,1)},new[]{
                new Unit("X",Role.Enemy,40,8,new GridPosition(2,3),EnemyKind.Guardian),
                new Unit("Y",Role.Enemy,14,5,new GridPosition(4,3),EnemyKind.Moss,alternateAppearance:true)},
                new[]{"X","C","A","Y","B","D"},rules),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
    }

    public static class Rules
    {
        public const int ActionLimit = 120; // fixture stop condition only
        public static Unit PolicyHolder(EncounterState state) => state.Find("B");
        public static int Distance(GridPosition a, GridPosition b) => Math.Abs(a.X-b.X) + Math.Abs(a.Y-b.Y);
        private static Unit Next(EncounterState s)
        {
            var order = s.Initiative;
            for (var i = 0; i < order.Count; i++)
            { var u = s.Find(order[(s.Cursor+i) % order.Count]); if (u != null && u.Alive) return u; }
            return null;
        }
        public static Plan Preview(EncounterState s, Command command)
        {
            if (s.Outcome != Outcome.Active) return null;
            var actor = Next(s);
            return actor == null ? null : PlanFor(s, actor, command);
        }
        internal static Plan PreviewTarget(EncounterState s, Command command, string actorId, string targetId)
        {
            var actor = s.Find(actorId); var target = s.Find(targetId);
            if (actor == null || !actor.Alive || target == null || !target.Alive || actor.Enemy || !target.Enemy)
                return Preview(s, command);
            if (Distance(actor.Position, target.Position) == 1)
                return new Plan(actor, ActionKind.Attack, target, actor.Position, "Intervention: attack selected enemy", IntentReason.Ordered);
            return MoveOrMaintain(s, actor, target, "Intervention: approach selected enemy", IntentReason.Ordered);
        }
        public static Plan Preview(EncounterState s, Command command, string actorId, string targetId) => PreviewTarget(s, command, actorId, targetId);
        public static IReadOnlyList<Plan> Intents(EncounterState s, Command command, string actorId, string targetId)
        {
            var intents = Intents(s, command).ToList();
            var index = intents.FindIndex(p => p.Actor == actorId);
            if (index >= 0) intents[index] = PreviewTarget(s, command, actorId, targetId);
            return intents.AsReadOnly();
        }
        // Each living actor's present intention, in the order they will act from now.
        // Every plan reads the current state only: it is what they mean to do now, not a simulated future.
        public static IReadOnlyList<Plan> Intents(EncounterState s, Command command)
        {
            if (s.Outcome != Outcome.Active) return Array.Empty<Plan>();
            var order = s.Initiative; var plans = new List<Plan>();
            for (var i = 0; i < order.Count; i++)
            { var u = s.Find(order[(s.Cursor+i) % order.Count]); if (u != null && u.Alive) plans.Add(PlanFor(s, u, command)); }
            return plans.AsReadOnly();
        }
        // Allies whose current HP would be exhausted by the attacks enemies intend right now.
        public static IReadOnlyList<string> Threatened(EncounterState s, Command command)
        {
            var incoming = new Dictionary<string,int>();
            foreach (var p in Intents(s, command).Where(p => p.Kind == ActionKind.Attack))
            {
                var actor = s.Find(p.Actor); var target = s.Find(p.Target);
                if (!actor.Enemy || target.Enemy) continue;
                var protector = s.Find("B");
                var guarded = target.Id == "A" && s.Guard && protector != null && protector.Alive && Distance(protector.Position, target.Position) <= s.RuleSet.ProtectRange;
                incoming[target.Id] = (incoming.TryGetValue(target.Id, out var sum) ? sum : 0) + Math.Max(0, actor.Attack - (guarded ? s.RuleSet.GuardReduction : 0));
            }
            return s.Units.Where(u => !u.Enemy && u.Alive && incoming.TryGetValue(u.Id, out var n) && n >= u.Hp).Select(u => u.Id).ToList().AsReadOnly();
        }
        private static Plan PlanFor(EncounterState s, Unit actor, Command command)
        {
            if(actor.Kind==EnemyKind.Guardian)
            {
                if(s.Telegraphed.Count>0)
                    return new Plan(actor,ActionKind.Strike,null,actor.Position,"Strike the announced area",IntentReason.Strike,s.Telegraphed);
                var cross=LeapCells(actor.Position).Where(s.Inside).ToArray();
                var diagonal=new[]{actor.Position.Offset(1,1),actor.Position.Offset(1,-1),
                    actor.Position.Offset(-1,1),actor.Position.Offset(-1,-1)}.Where(s.Inside).ToArray();
                var allies=s.Units.Where(unit=>!unit.Enemy && unit.Alive);
                var area=allies.Count(unit=>diagonal.Contains(unit.Position))>allies.Count(unit=>cross.Contains(unit.Position))
                    ?diagonal:cross;
                return new Plan(actor,ActionKind.Telegraph,null,actor.Position,"Announce the more occupied area",IntentReason.Telegraph,Array.AsReadOnly(area));
            }
            var a = s.Find("A");
            var protect=command.Preference==Preference.ProtectAnchor ||
                (command.Preference==Preference.Balanced && a!=null && a.Hp<=a.MaxHp/2);
            if (actor.Role == Role.Protector && protect && a != null && a.Alive)
            {
                if (Distance(actor.Position, a.Position) <= s.RuleSet.ProtectRange)
                    return new Plan(actor, ActionKind.Protect, a, actor.Position,
                        Distance(actor.Position,a.Position)==1?"Protect preference; adjacent living A":"Watch lantern extends protect range", IntentReason.Protect);
                return MoveOrMaintain(s, actor, a, "Approach living A to protect", IntentReason.ApproachToProtect);
            }
            if (actor.Role == Role.Support && s.HealCharges > 0)
            {
                var wounded = s.Units.Where(u => !u.Enemy && u.Alive && u.Hp <= u.MaxHp-4)
                    .OrderBy(u => u.Hp).ThenBy(u => u.Id, StringComparer.Ordinal).FirstOrDefault();
                if (wounded != null)
                {
                    if (Distance(actor.Position, wounded.Position) <= 2)
                        return new Plan(actor, ActionKind.Heal, wounded, actor.Position, "Lowest HP ally in heal range; charge available", IntentReason.HealLowest);
                    return MoveOrMaintain(s, actor, wounded, "Approach wounded ally", IntentReason.ApproachWounded);
                }
            }
            var opponents=s.Units.Where(unit=>unit.Alive && unit.Enemy!=actor.Enemy);
            if(actor.Kind==EnemyKind.Cap)
            {
                var adjacent=opponents.Where(unit=>Distance(actor.Position,unit.Position)==1)
                    .OrderBy(unit=>unit.Id,StringComparer.Ordinal).FirstOrDefault();
                if(adjacent!=null)return new Plan(actor,ActionKind.Attack,adjacent,actor.Position,
                    "Adjacent opponent",IntentReason.AttackAdjacent);
                var neighbour=GuardNeighbour(s,actor);
                return neighbour!=null
                    ?new Plan(actor,ActionKind.Protect,neighbour,actor.Position,"Shelter adjacent enemies",IntentReason.GuardNeighbour)
                    :new Plan(actor,ActionKind.Maintain,null,actor.Position,"No adjacent ally to shelter",IntentReason.NoTarget);
            }
            if(actor.Kind==EnemyKind.Bat)
            {
                var weakest=opponents.OrderBy(unit=>unit.MaxHp).ThenBy(unit=>unit.Id,StringComparer.Ordinal).FirstOrDefault();
                if(weakest==null)return new Plan(actor,ActionKind.Maintain,null,actor.Position,"No living opponent",IntentReason.NoTarget);
                if(Distance(actor.Position,weakest.Position)==1)
                    return new Plan(actor,ActionKind.Attack,weakest,actor.Position,"Target the lowest maximum HP",IntentReason.AttackAdjacent);
                var landing=LeapCells(actor.Position).Where(s.Empty).OrderBy(cell=>Distance(cell,weakest.Position))
                    .Select(cell=>(GridPosition?)cell).FirstOrDefault();
                return landing.HasValue
                    ?new Plan(actor,ActionKind.Move,weakest,landing.Value,"Leap toward the lowest maximum HP",IntentReason.Leap)
                    :new Plan(actor,ActionKind.Maintain,weakest,actor.Position,"No empty landing",IntentReason.Blocked);
            }
            var target=actor.Enemy && actor.Kind==EnemyKind.Hunter && a!=null && a.Alive
                ? a
                : opponents.OrderBy(unit=>actor.Kind==EnemyKind.Bloom?unit.Hp:0)
                    .ThenBy(unit=>Distance(actor.Position,unit.Position)).ThenBy(unit=>unit.Id,StringComparer.Ordinal).FirstOrDefault();
            var hunt=actor.Kind==EnemyKind.Bloom?IntentReason.HuntWeakest:
                actor.Kind==EnemyKind.Moss?IntentReason.HuntNearest:(IntentReason?)null;
            if (target == null) return new Plan(actor, ActionKind.Maintain, null, actor.Position, "No living opponent", IntentReason.NoTarget);
            if (Distance(actor.Position, target.Position) == 1)
            {
                var flanked=Flank(s,actor,target);
                return new Plan(actor,ActionKind.Attack,target,actor.Position,
                    flanked?"Adjacent attack; complementary flank +2":"Adjacent living opponent",
                    hunt ?? (flanked?IntentReason.FlankAttack:IntentReason.AttackAdjacent));
            }
            return MoveOrMaintain(s, actor, target, "Approach opponent by legal unoccupied step", hunt ?? IntentReason.ApproachEnemy);
        }
        internal static Plan RetreatPlan(EncounterState state,Plan normal)
        {
            var unit=state.Find(normal.Actor);
            if(!state.Telegraphed.Contains(unit.Position))return normal;
            var candidates=LeapCells(unit.Position).Take(4)
                .Where(cell=>state.Empty(cell) && !state.Telegraphed.Contains(cell)).ToArray();
            return candidates.Length==0?normal:new Plan(unit,ActionKind.Move,null,candidates[0],
                "Retreat out of the announced area",IntentReason.Retreat);
        }

        private static Unit GuardNeighbour(EncounterState s,Unit cap)
            => s.Units.Where(unit=>unit.Enemy && unit.Alive && Distance(cap.Position,unit.Position)==1)
                .OrderBy(unit=>unit.Id,StringComparer.Ordinal).FirstOrDefault();

        private static IEnumerable<GridPosition> LeapCells(GridPosition from)
        {
            for(var distance=1;distance<=2;distance++)
            {
                yield return from.Offset(0,distance);
                yield return from.Offset(distance,0);
                yield return from.Offset(0,-distance);
                yield return from.Offset(-distance,0);
            }
        }

        private static Plan MoveOrMaintain(EncounterState s, Unit actor, Unit target, string reason, IntentReason why)
        {
            // Stable N/E/S/W tie break; no routing/product traversal semantics are implied.
            foreach (var p in new[] { actor.Position.Offset(0,1), actor.Position.Offset(1,0), actor.Position.Offset(0,-1), actor.Position.Offset(-1,0) })
                if (s.Empty(p) && Distance(p, target.Position) < Distance(actor.Position, target.Position))
                    return new Plan(actor, ActionKind.Move, target, p, reason, why);
            return new Plan(actor, ActionKind.Maintain, target, actor.Position, "No empty step reduces distance", IntentReason.Blocked);
        }
        private static bool AnchorFlank(EncounterState s,Unit actor,Unit target)
        {
            var anchor=s.Find("A");
            return anchor!=null && anchor.Alive && actor!=anchor && Distance(anchor.Position,target.Position)==1;
        }

        private static bool Flank(EncounterState s, Unit actor, Unit target)
            => actor.Role==Role.Flanker && Distance(actor.Position,target.Position)==1 &&
                (s.RuleSet.Has(BattleRules.RingOfAccord)
                    ?s.Units.Any(ally=>!ally.Enemy && ally.Alive && ally!=actor && Distance(ally.Position,target.Position)==1)
                    :AnchorFlank(s,actor,target));
        public static bool IsLegal(EncounterState s, Plan p)
        {
            if (p == null || s.Outcome != Outcome.Active) return false;
            var u = s.Find(p.Actor); var t = s.Find(p.Target);
            if (u == null || !u.Alive || Next(s)?.Id != u.Id) return false;
            switch (p.Kind)
            {
                case ActionKind.Move: return s.Empty(p.Destination) && (u.Kind==EnemyKind.Bat?LeapCells(u.Position).Contains(p.Destination):
                    u.Kind!=EnemyKind.Cap && Distance(u.Position,p.Destination)==1);
                case ActionKind.Attack: return t != null && t.Alive && u.Enemy != t.Enemy && Distance(u.Position,t.Position) == 1;
                case ActionKind.Protect: return u.Kind==EnemyKind.Cap ? t!=null && GuardNeighbour(s,u)==t : u.Role == Role.Protector && t?.Id == "A" && t.Alive && Distance(u.Position,t.Position) <= s.RuleSet.ProtectRange;
                case ActionKind.Heal: return u.Role == Role.Support && t != null && t.Alive && !t.Enemy && t.Hp < t.MaxHp && s.HealCharges > 0 && Distance(u.Position,t.Position) <= 2;
                case ActionKind.Telegraph: return u.Kind==EnemyKind.Guardian && s.Telegraphed.Count==0 && p.Area.Count>0;
                case ActionKind.Strike: return u.Kind==EnemyKind.Guardian && s.Telegraphed.Count>0 && p.Area.SequenceEqual(s.Telegraphed);
                case ActionKind.Maintain: return true;
                default: return false;
            }
        }
        public static ResolvedStep Resolve(EncounterState source, Command command)
        {
            var plan = Preview(source, command);
            return Resolve(source, command, plan);
        }
        internal static ResolvedStep Resolve(EncounterState source, Command command, Plan plan)
        {
            if (!IsLegal(source, plan)) throw new InvalidOperationException("No legal action in terminal/invalid state");
            var s = source.Copy(); s.Step++;
            var u = s.Find(plan.Actor); var t = s.Find(plan.Target);
            var events = new List<BattleEvent>();
            Action<EventKind,string,string,int,int,GridPosition,string> emit = (k,actor,target,n,hp,p,d) =>
                events.Add(new BattleEvent(s.Step,k,actor,target,n,hp,p,d));
            if (u.Role == Role.Protector) s.Guard = false;
            if (s.EnemyGuard==u.Id) s.EnemyGuard="";
            emit(EventKind.Action,u.Id,plan.Target,0,u.Hp,u.Position,plan.Kind + ": " + plan.Reason);
            switch (plan.Kind)
            {
                case ActionKind.Move:
                    u.Position = plan.Destination; emit(EventKind.Move,u.Id,u.Id,0,u.Hp,u.Position,"Legal step"); break;
                case ActionKind.Protect:
                    if(u.Kind==EnemyKind.Cap)
                    {
                        s.EnemyGuard=u.Id;
                        emit(EventKind.Protect,u.Id,t.Id,2,t.Hp,t.Position,"Reduce damage to adjacent enemies by 2");
                        break;
                    }
                    s.Guard = true;
                    events.Add(new BattleEvent(s.Step,EventKind.Protect,u.Id,t.Id,s.RuleSet.GuardReduction,t.Hp,t.Position,
                        "Reduce incoming damage by "+s.RuleSet.GuardReduction+" until B acts",relic: Distance(u.Position,t.Position)>1?BattleRules.WatchLantern:s.RuleSet.Has(BattleRules.PetalCrest)?BattleRules.PetalCrest:""));
                    break;
                case ActionKind.Heal:
                    var healed = Math.Min(s.RuleSet.HealAmount,t.MaxHp-t.Hp); t.Hp += healed; s.HealCharges--;
                    events.Add(new BattleEvent(s.Step,EventKind.Heal,u.Id,t.Id,healed,t.Hp,t.Position,"Heal charge spent",
                        relic:s.RuleSet.Has(BattleRules.DawnDew)?BattleRules.DawnDew:s.RuleSet.Has(BattleRules.PilgrimBell)?BattleRules.PilgrimBell:""));
                    break;
                case ActionKind.Telegraph:
                    s.Telegraphed=plan.Area;
                    events.Add(new BattleEvent(s.Step,EventKind.Telegraph,u.Id,"",0,u.Hp,u.Position,plan.Reason,area:plan.Area));
                    break;
                case ActionKind.Strike:
                    events.Add(new BattleEvent(s.Step,EventKind.Strike,u.Id,"",0,u.Hp,u.Position,plan.Reason,area:plan.Area));
                    s.Telegraphed=Array.Empty<GridPosition>();
                    foreach(var victim in s.Units.Where(unit=>!unit.Enemy && unit.Alive && plan.Area.Contains(unit.Position)))
                    {
                        var ward=s.Find("B");
                        var protectedAnchor=victim.Id=="A" && s.Guard && ward!=null && ward.Alive &&
                            Distance(ward.Position,victim.Position)<=s.RuleSet.ProtectRange;
                        var blocked=protectedAnchor?Math.Min(u.Attack,s.RuleSet.GuardReduction):0;
                        Hit(s,events,u,victim,u.Attack-blocked,EventKind.Damage,"Guardian strike",
                            protectedAnchor?EventTags.Guarded:EventTags.None,blocked,protectedAnchor?ward.Id:"");
                    }
                    break;
                case ActionKind.Attack:
                    var flanked = Flank(s,u,t);
                    var damage = u.Attack + (flanked ? 2 : 0);
                    var protector = s.Find("B");
                    var guarded = t.Id == "A" && s.Guard && protector != null && protector.Alive && Distance(protector.Position,t.Position) <= s.RuleSet.ProtectRange;
                    var adjustedDamage = guarded ? Math.Max(0,damage-s.RuleSet.GuardReduction) : damage;
                    var prevented = Math.Max(0, damage-adjustedDamage);
                    var tags = flanked ? EventTags.Flanked : EventTags.None;
                    if (guarded) tags |= EventTags.Guarded;
                    Hit(s,events,u,t,adjustedDamage,EventKind.Damage,guarded ? "Guard reduced damage by "+s.RuleSet.GuardReduction : (flanked ? "Flank +2" : "Attack"),
                        tags, prevented, guarded ? protector.Id : "",
                        guarded && s.RuleSet.Has(BattleRules.PetalCrest)?BattleRules.PetalCrest:
                        guarded && Distance(protector.Position,t.Position)>1?BattleRules.WatchLantern:
                        flanked && s.RuleSet.Has(BattleRules.RingOfAccord) && !AnchorFlank(s,u,t)?BattleRules.RingOfAccord:"");
                    if (t.Alive && t.Role == Role.Anchor && u.Alive && adjustedDamage > 0)
                        Hit(s,events,t,u,s.RuleSet.CounterDamage,EventKind.Counter,"Living A counters a surviving adjacent hit",
                            EventTags.Counter,relic:s.RuleSet.CounterDamage>2?BattleRules.ThornCharm:"");
                    break;
            }
            s.Cursor = (s.Initiative.ToList().IndexOf(u.Id)+1) % s.Initiative.Count;
            if (!s.Units.Any(x=>x.Enemy && x.Alive)) s.Outcome = Outcome.Victory;
            else if (!s.Units.Any(x=>!x.Enemy && x.Alive)) s.Outcome = Outcome.Defeat;
            else if (s.Step >= ActionLimit) s.Outcome = Outcome.Limit;
            if (s.Outcome != Outcome.Active)
                events.Add(new BattleEvent(s.Step,EventKind.End,"","",0,0,new GridPosition(0,0),s.Outcome.ToString(),result: s.Outcome));
            return new ResolvedStep(s,plan,events);
        }
        private static void Hit(EncounterState s, List<BattleEvent> events, Unit actor, Unit target, int amount, EventKind kind, string detail,
            EventTags tags, int prevented = 0, string guardian = "", string relic = "")
        {
            var cap=s.Find(s.EnemyGuard);
            if(target.Enemy && cap!=null && cap.Alive && Distance(cap.Position,target.Position)==1)
            {
                prevented=Math.Min(2,amount);
                amount-=prevented;
                tags|=EventTags.Guarded;
                guardian=cap.Id;
                detail="Cap reduced damage by 2";
            }
            if (amount > target.Hp) tags |= EventTags.Overkill;
            var actual = Math.Min(target.Hp, amount); target.Hp -= actual;
            if (!target.Alive)
            {
                tags |= EventTags.Lethal;
                if (s.EnemyGuard==target.Id)s.EnemyGuard="";
                if (target.Kind==EnemyKind.Guardian)s.Telegraphed=Array.Empty<GridPosition>();
            }
            events.Add(new BattleEvent(s.Step,kind,actor.Id,target.Id,actual,target.Hp,target.Position,detail,tags,prevented,guardian,relic:relic));
            if (!target.Alive) events.Add(new BattleEvent(s.Step,EventKind.Death,actor.Id,target.Id,0,0,target.Position,"Lethal resolution"));
        }
    }

    public sealed class Replay
    {
        public EncounterState State { get; private set; }
        public Preference Preference { get; private set; }
        public Preference InitialPreference { get; }
        public int CorrectionsLeft { get; private set; } = 1;
        public string PendingTargetActor { get; private set; }
        public string PendingTarget { get; private set; }
        private readonly HashSet<string> retreating=new HashSet<string>();
        private readonly List<BattleEvent> events = new List<BattleEvent>();
        private readonly List<string> commands = new List<string>();
        private readonly string baseline;
        public IReadOnlyList<BattleEvent> Events => events.AsReadOnly();
        public Replay(EncounterState initial, Preference preference)
        { State = initial.Copy(); baseline = initial.Serialize(); InitialPreference = Preference = new Command(preference).Preference; }
        // The encounter's single correction: B's preference for every following step. Explicit, recorded, never automatic.
        public void Correct(Preference preference)
        {
            if (CorrectionsLeft < 1) throw new InvalidOperationException("Correction already used in this encounter");
            if (State.Outcome != Outcome.Active) throw new InvalidOperationException("Encounter already resolved");
            if (preference == Preference) throw new ArgumentException("Correction must change the preference");
            Preference = new Command(preference).Preference; CorrectionsLeft--;
        }
        public void TargetOnce(string actorId, string targetId)
        {
            if (CorrectionsLeft < 1) throw new InvalidOperationException("Correction already used in this encounter");
            if (State.Outcome != Outcome.Active) throw new InvalidOperationException("Encounter already resolved");
            var actor = State.Find(actorId); var target = State.Find(targetId);
            if (actor == null || !actor.Alive || actor.Enemy) throw new ArgumentException("Actor must be a living ally", nameof(actorId));
            if (target == null || !target.Alive || !target.Enemy) throw new ArgumentException("Target must be a living enemy", nameof(targetId));
            PendingTargetActor = actorId; PendingTarget = targetId; CorrectionsLeft--;
            commands.Add("target:" + actorId + "," + targetId);
        }
        public void RetreatOnce()
        {
            if(CorrectionsLeft<1 || State.Outcome!=Outcome.Active || State.Telegraphed.Count==0)
                throw new InvalidOperationException("No announced attack to retreat from");
            CorrectionsLeft--;
            retreating.UnionWith(State.Units.Where(unit=>!unit.Enemy && unit.Alive).Select(unit=>unit.Id));
            commands.Add("retreat");
        }
        public Plan Preview()
        {
            var normal = Rules.Preview(State, new Command(Preference));
            if(normal!=null && retreating.Contains(normal.Actor))return Rules.RetreatPlan(State,normal);
            return normal != null && normal.Actor == PendingTargetActor ?
                Rules.Preview(State, new Command(Preference), PendingTargetActor, PendingTarget) : normal;
        }
        public IReadOnlyList<Plan> Intents() => PendingTargetActor == null ? Rules.Intents(State, new Command(Preference)).Select(plan=>retreating.Contains(plan.Actor)?Rules.RetreatPlan(State,plan):plan).ToArray() :
            Rules.Intents(State, new Command(Preference), PendingTargetActor, PendingTarget);
        public ResolvedStep Advance()
        {
            var plan = Preview();
            if (!Rules.IsLegal(State, plan)) throw new InvalidOperationException("No legal action in terminal/invalid state");
            var step = Rules.Resolve(State,new Command(Preference), plan); State = step.State;
            retreating.Remove(plan.Actor);
            if(State.Telegraphed.Count==0)retreating.Clear();
            if (PendingTargetActor == plan.Actor) { PendingTargetActor = null; PendingTarget = null; }
            else if (PendingTargetActor != null && (!State.Find(PendingTargetActor).Alive || !State.Find(PendingTarget).Alive))
            { PendingTargetActor = null; PendingTarget = null; }
            commands.Add(((int)Preference).ToString(CultureInfo.InvariantCulture)); events.AddRange(step.Events); return step;
        }
        public string Serialize()
        {
            var pending = PendingTargetActor == null ? "" : "\npending-target:" + PendingTargetActor + "," + PendingTarget;
            return baseline + "\ncommands:" + string.Join(";", commands) + pending + "\n" +
                string.Join("\n",events.Select(e=>e.Serialize())) + "\nfinal:" + State.Serialize();
        }
        public string Hash()
        { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Serialize()))).Replace("-","").ToLowerInvariant(); }
    }
}
