using UnityEngine;
using UnityEngine.UI;

namespace RogueTactics.Presentation
{
    public sealed partial class MobileG1View
    {
        // Layout is presentation only: one current-floor marker, no invented
        // floor number, total, locked floor, reward, or traversal state.
        private void BuildReferenceTypography()
        {
            var journey=SafeRoot.Find("Observed journey").GetComponent<RectTransform>();
            journey.Find("Illustrated frame").gameObject.SetActive(false);
            journey.Find("Journey emblem").gameObject.SetActive(false);
            discoveredStatus.gameObject.SetActive(false);
            var state=Rect(journey,"Phase backing",16,-40,80,24);
            var phaseRibbon=state.gameObject.AddComponent<HudRibbonGraphic>();phaseRibbon.Mirrored=true;phaseRibbon.raycastTarget=false;
            state.SetAsFirstSibling();
            // Floor rail on the left, like the reference: lettering over a glass track with a dotted axis,
            // one gold marker and its caption beside it. Still no floor number, total or locked floor.
            var heading=Rect(journey,"Floor heading",0,0,40,20);
            HudOutlined(Label(heading,"Meaning","階層",0,0,40,20,11,TextAnchor.MiddleCenter),new Color(.92f,.95f,1));
            var track=Rect(journey,"Floor track",8,22,24,112);
            var glass=Frame(track,new Color(.03f,.06f,.11f,.55f),new Color(.78f,.85f,.94f,.45f),12);glass.Radius=12;
            var axis=Rect(journey,"Floor axis",16,26,8,104).gameObject.AddComponent<HudAxisGraphic>();
            axis.color=new Color(.90f,.93f,.97f,.85f);axis.raycastTarget=false;
            var current=Rect(journey,"Current floor marker",0,44,40,40);
            Frame(current,Color.clear,new Color(Gold.r,Gold.g,Gold.b,.55f),20);
            Glyph(current,"Current floor emblem",HudSymbol.Descend,8,8,24,Gold,true,true);
            var caption=Rect(journey,"Current floor caption",44,52,52,24);
            HudOutlined(Label(caption,"Meaning","現在階",0,0,52,24,12,TextAnchor.MiddleLeft),Gold);
        }
        private static void HudOutlined(Text label,Color color)
        {
            label.color=color;label.fontStyle=FontStyle.Bold;
            var outline=label.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.02f,.04f,.09f,.92f);outline.effectDistance=new Vector2(1.2f,-1.2f);
        }
        private static void ReferenceText(Text text,float x,float y,float width,float height,int size,TextAnchor alignment)
        {
            text.rectTransform.anchoredPosition=new Vector2(x,-y);
            text.rectTransform.sizeDelta=new Vector2(width,height);
            text.fontSize=size;text.alignment=alignment;text.lineSpacing=1;
            text.resizeTextForBestFit=false;
        }
        private void LayoutReferenceTypography(float w,float h)
        {
            if(referenceFooter==null || DeveloperMode)return;
            var plate=SafeRoot.Find("Title plate").GetComponent<RectTransform>();
            plate.sizeDelta=new Vector2(Mathf.Min(w-86,226),48);
            ReferenceText(SafeRoot.Find("Title").GetComponent<Text>(),58,14,176,36,20,TextAnchor.MiddleLeft);
            plate.Find("Ruin emblem").GetComponent<RectTransform>().anchoredPosition=new Vector2(10,-10);
            var instruction=SafeRoot.Find("Context instruction").GetComponent<RectTransform>();
            instruction.anchoredPosition=new Vector2(12,-60);instruction.sizeDelta=new Vector2(226,24);
            ReferenceText(SafeRoot.Find("Boundary").GetComponent<Text>(),20,60,210,24,11,TextAnchor.MiddleLeft);
            var journey=SafeRoot.Find("Observed journey").GetComponent<RectTransform>();
            journey.anchoredPosition=new Vector2(12,-96);journey.sizeDelta=new Vector2(96,136);
            // The phase tag stays at the top right, under the record button, while the rail sits on the left.
            journey.Find("Phase backing").GetComponent<RectTransform>().anchoredPosition=new Vector2(w-104,36);
            ReferenceText(journeyStatus,w-104,-36,72,24,11,TextAnchor.MiddleRight);journeyStatus.fontStyle=FontStyle.Bold;
            const float cardBottomInset=68;
            const float instructionBottom=84;
            var fullHeight=canvas.GetComponent<RectTransform>().rect.height;
            var compact=h-cardBottomInset-144-instructionBottom<fullHeight*.55f;
            var cardHeight=compact?132:144;
            roster.anchoredPosition=new Vector2(9,-(h-cardBottomInset-cardHeight));roster.sizeDelta=new Vector2(w-18,cardHeight);
            var width=(w-36)/companionCards.Length;
            foreach(var look in companionCards)
            {
                var id=look.Id;var setsPolicy=look==policyCompanion;
                var card=cardValues[id].transform.parent.GetComponent<RectTransform>();
                card.sizeDelta=new Vector2(width,cardHeight);
                // Reference card: tall portrait with the role gem in its corner and the name on its lower edge,
                // then actual HP, a thick bar and the role (or Momo's policy) underneath.
                var art=card.Find("Approved portrait").GetComponent<RectTransform>();
                art.anchoredPosition=new Vector2(4,-4);art.sizeDelta=new Vector2(width-8,94);
                // Crop approved pixels to the actual display aspect; never stretch a face.
                var portrait=art.GetComponent<RawImage>();var uvHeight=.43f;
                var uvWidth=art.rect.width/art.rect.height*portrait.texture.height/portrait.texture.width*uvHeight;
                portrait.uvRect=new Rect(look.FaceCenter-uvWidth/2,.47f,uvWidth,uvHeight);
                var fade=card.Find("Portrait name fade").GetComponent<RectTransform>();fade.anchoredPosition=new Vector2(4,-68);fade.sizeDelta=new Vector2(width-8,30);
                var name=card.Find("Name").GetComponent<Text>();
                ReferenceText(name,6,74,width-13,20,setsPolicy?12:13,TextAnchor.MiddleRight);name.fontStyle=FontStyle.Bold;
                var unavailable=dead.Contains(id);
                var role=card.Find("Core role").GetComponent<RectTransform>();role.gameObject.SetActive(!unavailable);
                role.anchoredPosition=new Vector2(width-27,-9);role.sizeDelta=new Vector2(18,18);
                var roleSymbol=role.Find("Role symbol").GetComponent<RectTransform>();roleSymbol.anchoredPosition=Vector2.zero;roleSymbol.sizeDelta=new Vector2(18,18);
                var maxHp=Session.Replay.State.Find(id).MaxHp;
                var shownHp=hp.TryGetValue(id,out var displayedHp)?displayedHp:maxHp;
                var healthLabel=cardValues[id];
                healthLabel.text=compact?$"{shownHp}/{maxHp}":$"HP {shownHp} / {maxHp}";
                healthLabel.fontStyle=FontStyle.Bold;
                if(compact)ReferenceText(healthLabel,width-43,95,36,16,11,TextAnchor.MiddleRight);
                else ReferenceText(healthLabel,7,95,width-14,20,11,TextAnchor.MiddleLeft);
                var track=card.Find("Health track").GetComponent<RectTransform>();
                var trackWidth=width-(compact?54:14);
                track.anchoredPosition=new Vector2(7,compact?-100:-115);track.sizeDelta=new Vector2(trackWidth,7);
                cardHealth[id].rectTransform.anchoredPosition=track.anchoredPosition;
                cardHealth[id].rectTransform.sizeDelta=new Vector2(trackWidth*shownHp/maxHp,7);
                // Low actual HP reads warm; the bar still only mirrors Core health.
                cardHealth[id].color=shownHp*100<=maxHp*35?new Color(1,.45f,.36f):new Color(.34f,.94f,.49f);
                var roleRow=compact?111:123;
                ReferenceText(card.Find("Role meaning").GetComponent<Text>(),4,roleRow,setsPolicy && !unavailable?width-20:width-8,19,11,TextAnchor.MiddleCenter);
                if(setsPolicy)
                {
                    var policyRow=card.Find("Policy row").GetComponent<RectTransform>();policyRow.anchoredPosition=new Vector2(4,-roleRow);policyRow.sizeDelta=new Vector2(width-8,19);
                    card.Find("Policy disclosure").GetComponent<RectTransform>().anchoredPosition=new Vector2(width-17,-(roleRow+4));
                }
            }
            eventCaption.alignment=TextAnchor.MiddleLeft;
            ReferenceText(headline,46,8,w-84,36,20,TextAnchor.MiddleLeft);
            policyHeading.alignment=TextAnchor.MiddleLeft;
            if(policyEditing)setup.anchoredPosition=new Vector2(0,320);
            foreach(var id in new[]{"Close","ClosePolicy","RecordUp","RecordDown"})
            {
                var button=buttons[id].GetComponent<RectTransform>();
                ReferenceText(button.Find("Label").GetComponent<Text>(),4,2,button.rect.width-8,button.rect.height-4,13,TextAnchor.MiddleCenter);
            }
            if(floorMini!=null)
            {
                var map=floorMini.transform.parent.GetComponent<RectTransform>();
                // Compact map in the lower right, above every lower banner (crisis, result, event shelf).
                map.anchoredPosition=new Vector2(w-128,-(h-396));map.sizeDelta=new Vector2(116,104);
                ReferenceText(map.Find("Known map caption").GetComponent<Text>(),8,4,60,18,11,TextAnchor.MiddleLeft);
                if(discoveredStatus.transform.parent!=map)discoveredStatus.transform.SetParent(map,false);
                discoveredStatus.gameObject.SetActive(true);
                ReferenceText(discoveredStatus,52,4,56,18,10,TextAnchor.MiddleRight);
                floorMini.rectTransform.anchoredPosition=new Vector2(8,-26);floorMini.rectTransform.sizeDelta=new Vector2(100,70);
                var search=buttons["Map"].GetComponent<RectTransform>();search.anchoredPosition=new Vector2(68,-56);
                // Initiative sits in the sky gap beside the map, clear of the board and the floor column.
                orderStrip.anchoredPosition=(Vector2)Field.InverseTransformPoint(SafeRoot.TransformPoint(new Vector3(142,-96,0)));
                PositionReferenceAction("Explore",12,h-268,w-24,"この先の遺跡を探索する");
            }
        }
    }
}
