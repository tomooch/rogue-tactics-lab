using RogueTactics.Core.G1;

namespace RogueTactics.Presentation.Sfx
{
    public static class BattleCues
    {
        public static Cue? Windup(EventKind kind,Role actor)
            => kind switch
            {
                EventKind.Move=>Cue.Step,
                EventKind.Protect=>Cue.GuardUp,
                EventKind.Heal=>Cue.HealRise,
                EventKind.Damage=>actor switch
                {
                    Role.Anchor=>Cue.WindCast,
                    Role.Protector=>Cue.WindShield,
                    Role.Flanker=>Cue.WindBlade,
                    Role.Support=>Cue.WindBow,
                    _=>Cue.WindCreature
                },
                _=>null
            };

        public static Cue? Impact(BattleEvent shown,Role actor,bool enemyTarget,bool fast)
            => shown.Kind switch
            {
                EventKind.Damage or EventKind.Counter=>(shown.Tags & EventTags.Guarded)!=0?Cue.HitGuarded:actor switch
                {
                    Role.Anchor=>Cue.HitBlast,
                    Role.Flanker=>Cue.HitCut,
                    Role.Support=>Cue.HitPierce,
                    _=>Cue.HitSlam
                },
                EventKind.Heal=>Cue.HealLand,
                EventKind.Death=>enemyTarget?Cue.VanishFoe:Cue.DownAlly,
                EventKind.End=>shown.Result==Outcome.Victory?Cue.Victory:Cue.Defeat,
                EventKind.Telegraph=>Cue.UiCrisis,
                EventKind.Strike=>Cue.HitSlam,
                EventKind.Move when fast=>Cue.Step,
                EventKind.Protect when fast=>Cue.GuardUp,
                _=>null
            };
    }
}
