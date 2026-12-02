using System.Collections.Generic;
using System.Linq;
using RogueTactics.Core.G1;
using RogueTactics.Presentation.Gfx;
using UnityEngine;

namespace RogueTactics.Presentation
{
    public sealed partial class MobileG1View
    {
        private sealed class CompanionLook
        {
            public string Id { get; }
            public string Name { get; }
            // Slot in the serialized CharacterArt array and the matching authored puppet.
            public int ArtSlot { get; }
            public float FaceCenter { get; }
            public Color FrameTint { get; }
            public Color EffectTint { get; }
            public HudSymbol RoleSymbol { get; }
            public string RoleLabel { get; }

            public CompanionLook(string id, string name, int artSlot, float faceCenter,
                Color frameTint, Color effectTint, HudSymbol roleSymbol, string roleLabel)
            {
                Id=id;Name=name;ArtSlot=artSlot;FaceCenter=faceCenter;
                FrameTint=frameTint;EffectTint=effectTint;RoleSymbol=roleSymbol;RoleLabel=roleLabel;
            }
        }

        // Card order and the artist-authored presentation of each companion.
        private static readonly CompanionLook[] ApprovedCompanions =
        {
            new CompanionLook("A","シロ",0,.51f,new Color(.32f,.66f,1),HqVfx.Azure,HudSymbol.Counter,"反撃"),
            new CompanionLook("D","ミャル",3,.51f,new Color(.43f,.80f,.48f),HqVfx.Leaf,HudSymbol.Heal,"回復"),
            new CompanionLook("C","ガル",2,.55f,new Color(1,.77f,.32f),HqVfx.Steel,HudSymbol.Swords,"連携"),
            new CompanionLook("B","モモ",1,.51f,new Color(1,.46f,.63f),HqVfx.Rose,HudSymbol.Shield,"方針")
        };
        private static readonly IReadOnlyDictionary<string,CompanionLook> CompanionById =
            ApprovedCompanions.ToDictionary(look=>look.Id);

        private CompanionLook[] companionCards;
        private CompanionLook policyCompanion;

        private void BuildCompanionRoster(EncounterState state)
        {
            companionCards=ApprovedCompanions.Where(look=>state.Find(look.Id)?.Enemy==false).ToArray();
            policyCompanion=CompanionById[Rules.PolicyHolder(state).Id];
        }

        private static CompanionLook CompanionOf(string id)
            => id!=null && CompanionById.TryGetValue(id,out var look)?look:null;

        private static string NamedPartyHealth(string hp)
        {
            // History keeps its existing ID:value encoding. Preserve ordering and spacing on display.
            foreach(var look in ApprovedCompanions)
                hp=hp.Replace(look.Id+":",look.Name+":");
            return hp;
        }
    }
}
