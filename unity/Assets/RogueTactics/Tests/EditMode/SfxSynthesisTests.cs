using System;
using System.Linq;
using NUnit.Framework;
using RogueTactics.Presentation.Sfx;

namespace RogueTactics.Tests
{
    public class SfxSynthesisTests
    {
        [TestCase(AmbientCue.Wind)]
        [TestCase(AmbientCue.Water)]
        public void AmbientBedReturnsToTheSameSampleAfterFourSeconds(AmbientCue cue)
        {
            const int rate=44100;
            var signal=Synth.RenderAmbient(cue,rate);
            Assert.That(signal.Length,Is.EqualTo(4*rate));
            Assert.That(signal.Max(Math.Abs),Is.EqualTo(.8f).Within(.0001f));
            Assert.That(signal[0],Is.EqualTo(signal[signal.Length-1]));
        }

        [Test]
        public void CuesMatchDurationPeakAndImpactOnset()
        {
            const int rate=44100;
            var duration=new[]{.42,.30,.34,.18,.36,.24,.35,.50,.28,.14,.20,.22,.50,.08,.70,.30,.60,.90,.90,.04,.30,.30,.35,1.20,.80,.18};
            var cues=(Cue[])Enum.GetValues(typeof(Cue));
            Assert.That(cues.Length,Is.EqualTo(duration.Length));
            foreach(var cue in cues)
            {
                var signal=Synth.Render(cue,rate);
                var peak=signal.Max(Math.Abs);
                Assert.That(signal.Length,Is.EqualTo((int)Math.Round(rate*duration[(int)cue])),cue.ToString());
                Assert.That(peak,Is.GreaterThan(0).And.LessThanOrEqualTo(.8f),cue.ToString());
                Assert.That(signal[0],Is.Zero,cue.ToString());
                Assert.That(signal[signal.Length-1],Is.Zero,cue.ToString());
                if(cue<Cue.HitBlast || cue>Cue.HealLand)continue;
                var onset=Array.FindIndex(signal,x=>Math.Abs(x)>peak*.01f);
                Assert.That(onset,Is.InRange(0,220),cue.ToString());
            }
        }
    }
}
