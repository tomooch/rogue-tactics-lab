using System;

namespace RogueTactics.Presentation.Sfx
{
    public enum Cue
    {
        WindCast, WindBow, WindBlade, WindShield, WindCreature, Step, GuardUp, HealRise,
        HitBlast, HitPierce, HitCut, HitSlam, HitGuarded, Counter, HealLand, VanishFoe, DownAlly, Victory, Defeat,
        UiTap, UiEntrust, UiCrisis, UiCorrect, Fountain, RelicPick, RelicProc
    }

    public enum AmbientCue { Wind, Water, Bird, Heartbeat }

    /// <summary>Deterministic offline synthesis for the cues in design/specs/05_AUDIO.md.</summary>
    public static class Synth
    {
        private const double Tau=2*Math.PI;
        private enum Wave { Sine, Triangle, Bell, Noise }
        private readonly struct Voice
        {
            public readonly Wave Wave;
            public readonly double Duration, FirstHz, LastHz, Attack, Gain, Delay, Bandwidth;
            public Voice(Wave wave,double duration,double firstHz,double lastHz,double attack,double gain,double delay,double bandwidth)
            {Wave=wave;Duration=duration;FirstHz=firstHz;LastHz=lastHz;Attack=attack;Gain=gain;Delay=delay;Bandwidth=bandwidth;}
        }
        private static Voice Tone(double seconds,double first,double last=0,double attack=.002,double gain=1,double delay=0,Wave wave=Wave.Sine)
            => new Voice(wave,seconds,first,last>0?last:first,attack,gain,delay,0);
        private static Voice Bell(double seconds,double hz,double delay=0,double gain=1)
            => Tone(seconds,hz,gain:gain,delay:delay,wave:Wave.Bell);
        private static Voice Noise(double seconds,double first,double bandwidth,double last=0,double attack=.003,double gain=1,double delay=0)
            => new Voice(Wave.Noise,seconds,first,last>0?last:first,attack,gain,delay,bandwidth);

        public static float[] Render(Cue cue,int sampleRate)
        {
            if(sampleRate<=0)throw new ArgumentOutOfRangeException(nameof(sampleRate));
            return cue switch
            {
                Cue.WindCast=>Mix(sampleRate,.42,.50,Tone(.42,440,880,.080),Noise(.32,3000,1900,attack:.08,gain:.17)),
                Cue.WindBow=>Mix(sampleRate,.30,.40,Noise(.30,800,600,350,.025)),
                Cue.WindBlade=>Mix(sampleRate,.34,.50,Noise(.34,400,900,1200,.120)),
                Cue.WindShield=>Mix(sampleRate,.18,.50,Tone(.16,160,100,wave:Wave.Triangle),Noise(.13,300,450,gain:.36)),
                Cue.WindCreature=>Mix(sampleRate,.36,.45,Tone(.18,300,180,.07),Tone(.22,180,360,.025,delay:.14)),
                Cue.Step=>Mix(sampleRate,.24,.30,Noise(.075,1500,1800),Noise(.075,1500,1800,gain:.78,delay:.16)),
                Cue.GuardUp=>Mix(sampleRate,.35,.50,Tone(.30,220,wave:Wave.Triangle),Bell(.33,660,gain:.45)),
                Cue.HealRise=>Mix(sampleRate,.50,.45,Tone(.34,523,attack:.06),Tone(.35,659,attack:.06,delay:.04),Tone(.40,784,attack:.06,delay:.08)),
                Cue.HitBlast=>Mix(sampleRate,.28,.80,Bell(.26,1200),Noise(.04,4000,3100,gain:.55)),
                Cue.HitPierce=>Mix(sampleRate,.14,.70,Noise(.032,5000,2600),Tone(.13,240,110,gain:.75,wave:Wave.Triangle)),
                Cue.HitCut=>Mix(sampleRate,.20,.90,Noise(.14,2000,1600,600),Tone(.10,120,85,gain:.70)),
                Cue.HitSlam=>Mix(sampleRate,.22,.90,Tone(.22,150,70),Noise(.06,500,900,gain:.48)),
                Cue.HitGuarded=>Mix(sampleRate,.50,.80,Bell(.50,880)),
                Cue.Counter=>Mix(sampleRate,.08,.70,Tone(.08,1500,900)),
                Cue.HealLand=>Mix(sampleRate,.70,.60,Bell(.70,1568)),
                Cue.VanishFoe=>Mix(sampleRate,.30,.70,Tone(.09,500,1200),Noise(.23,3800,3600,gain:.45,delay:.06)),
                Cue.DownAlly=>Mix(sampleRate,.60,.60,Tone(.60,392,196,.020)),
                Cue.Victory=>Mix(sampleRate,.90,.70,Bell(.46,523),Bell(.46,659,.09),Bell(.48,784,.18),Bell(.63,1047,.27)),
                Cue.Defeat=>Mix(sampleRate,.90,.60,new[]{Bell(.42,440),Bell(.46,349,.16),Bell(.58,330,.32)},3000),
                Cue.UiTap=>Mix(sampleRate,.04,.30,Tone(.04,900)),
                Cue.UiEntrust=>Mix(sampleRate,.30,.50,Tone(.24,523,784,.012),Bell(.24,1568,.05,.35)),
                Cue.UiCrisis=>Mix(sampleRate,.30,.60,Tone(.16,330,wave:Wave.Triangle),Tone(.18,330,delay:.12,wave:Wave.Triangle)),
                Cue.UiCorrect=>Mix(sampleRate,.35,.50,Bell(.32,1047),Bell(.35,1319,gain:.55)),
                Cue.Fountain=>Mix(sampleRate,1.20,.60,Noise(1.20,4000,4000,attack:.10,gain:.40),Bell(.70,1568),Bell(.70,1568,.18,.8),Bell(.70,1568,.36,.64)),
                Cue.RelicPick=>Mix(sampleRate,.80,.60,Bell(.80,784),Bell(.76,988,.03,.74),Bell(.72,1175,.06,.58)),
                Cue.RelicProc=>Mix(sampleRate,.18,.30,Bell(.18,2093)),
                _=>throw new ArgumentOutOfRangeException(nameof(cue))
            };
        }

        public static float[] RenderAmbient(AmbientCue cue,int sampleRate)
        {
            if(sampleRate<=0)throw new ArgumentOutOfRangeException(nameof(sampleRate));
            return cue switch
            {
                AmbientCue.Wind=>AmbientLoop(sampleRate,false),
                AmbientCue.Water=>AmbientLoop(sampleRate,true),
                AmbientCue.Bird=>Mix(sampleRate,.40,.40,Tone(.08,2500,3500,.012),
                    Tone(.08,2500,3500,.012,.86,.13),Tone(.08,2500,3500,.012,.65,.27)),
                AmbientCue.Heartbeat=>Mix(sampleRate,.20,.8,Tone(.20,60,attack:.012)),
                _=>throw new ArgumentOutOfRangeException(nameof(cue))
            };
        }

        private static float[] AmbientLoop(int rate,bool water)
        {
            var length=rate*4;
            var overlap=Math.Max(1,rate/5);
            var raw=new float[length+overlap-1];
            var random=new Random(water?947:201);
            var waterHigh=Smoothing(5000,rate);
            var waterLow=Smoothing(2000,rate);
            var outputSmoothing=Smoothing(9000,rate);
            double high=0,low=0,filtered=0;
            for(var i=0;i<raw.Length;i++)
            {
                var t=i/(double)rate;
                var noise=2*random.NextDouble()-1;
                double sample;
                if(water)
                {
                    high+=(noise-high)*waterHigh;
                    low+=(noise-low)*waterLow;
                    sample=(high-low)*(.72+.22*Math.Sin(Tau*7*t+.6*Math.Sin(Tau*.57*t)));
                }
                else
                {
                    var cutoff=600+80*Math.Sin(Tau*.1*t);
                    low+=(noise-low)*Smoothing(cutoff,rate);
                    sample=low;
                }
                filtered+=(sample-filtered)*outputSmoothing;
                raw[i]=(float)filtered;
            }

            // Meet the last sample at the seam, then blend back to the start over 200 ms.
            var loop=new float[length];
            Array.Copy(raw,loop,length);
            for(var i=0;i<overlap;i++)
            {
                var blend=i/(float)Math.Max(1,overlap-1);
                loop[i]=raw[i+length-1]*(1-blend)+raw[i]*blend;
            }
            var peak=0f;
            foreach(var sample in loop)peak=Math.Max(peak,Math.Abs(sample));
            if(peak==0)return loop;
            var scale=.8f/peak;
            for(var i=0;i<loop.Length;i++)loop[i]*=scale;
            return loop;
        }

        private static float[] Mix(int sampleRate,double seconds,double gain,params Voice[] voices)
            => Mix(sampleRate,seconds,gain,voices,9000);

        private static float[] Mix(int sampleRate,double seconds,double gain,Voice[] voices,double cutoff)
        {
            var pcm=new float[(int)Math.Round(sampleRate*seconds)];
            foreach(var voice in voices)AddVoice(pcm,sampleRate,voice);

            var smoothing=1-Math.Exp(-Tau*Math.Min(cutoff,sampleRate*.45)/sampleRate);
            var peak=0f;
            double filtered=0;
            var releaseSamples=Math.Max(1,sampleRate/100);
            for(var i=0;i<pcm.Length;i++)
            {
                filtered+=(pcm[i]-filtered)*smoothing;
                var release=Math.Min(1d,(pcm.Length-i-1)/(double)releaseSamples);
                pcm[i]=(float)(filtered*release);
                peak=Math.Max(peak,Math.Abs(pcm[i]));
            }
            if(peak==0)return pcm;
            var scale=(float)(.8*gain/peak);
            for(var i=0;i<pcm.Length;i++)pcm[i]*=scale;
            return pcm;
        }

        private static void AddVoice(float[] pcm,int rate,Voice voice)
        {
            var begin=(int)Math.Round(voice.Delay*rate);
            var length=Math.Min((int)Math.Round(voice.Duration*rate),pcm.Length-begin);
            double phase=0,high=0,low=0;
            var random=new Random(19237+begin+(int)voice.FirstHz);
            for(var i=0;i<length;i++)
            {
                var t=i/(double)Math.Max(1,length-1);
                var frequency=voice.FirstHz+(voice.LastHz-voice.FirstHz)*t;
                phase+=Tau*frequency/rate;
                double signal;
                switch(voice.Wave)
                {
                    case Wave.Bell:
                        signal=Math.Sin(phase)+.32*Math.Sin(phase*2.76)*(1-t)+.15*Math.Sin(phase*5.4)*(1-t)*(1-t);
                        break;
                    case Wave.Triangle:
                        signal=2*Math.Asin(Math.Sin(phase))/Math.PI;
                        break;
                    case Wave.Noise:
                        var noise=2*random.NextDouble()-1;
                        high+=(noise-high)*Smoothing(frequency+voice.Bandwidth/2,rate);
                        low+=(noise-low)*Smoothing(Math.Max(40,frequency-voice.Bandwidth/2),rate);
                        signal=high-low;
                        break;
                    default:
                        signal=Math.Sin(phase);
                        break;
                }
                var attack=Math.Min(1,i/(rate*voice.Attack));
                var decay=(1-t)*(1-t);
                pcm[begin+i]+=(float)(signal*attack*decay*voice.Gain);
            }
        }

        private static double Smoothing(double cutoff,int rate)=>1-Math.Exp(-Tau*Math.Min(cutoff,rate*.45)/rate);
    }
}
