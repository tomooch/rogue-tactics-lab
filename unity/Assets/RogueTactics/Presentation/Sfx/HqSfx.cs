using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RogueTactics.Presentation.Sfx
{
    public enum Bed { Calm, Exploration, Battle, Crisis }

    [DisallowMultipleComponent]
    public sealed class HqSfx:MonoBehaviour
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public Cue Cue;
            public long Order;
            public float Gain;
            public bool Battle, Paused;
            public bool Occupied=>Paused || Source.isPlaying;
        }

        private const int SampleRate=44100;
        private readonly Dictionary<Cue,AudioClip> clips=new Dictionary<Cue,AudioClip>();
        private readonly Voice[] voices=new Voice[8];
        private readonly List<AudioClip> ambientClips=new List<AudioClip>(4);
        private readonly System.Random jitter=new System.Random(605);
        private long order;
        private bool battlePaused;
        private float volume=.8f;
        private float bedVolume=.6f;
        private const float BedFade=.6f;
        private AudioSource wind,water,bird,heartbeat;
        private Bed bed;
        private Vector4 bedMix,bedFrom,bedTo;
        private float bedElapsed,birdIn,heartbeatIn,impactDuckIn;
        private float fallElapsed=float.PositiveInfinity,fallFrom=1,fallGain=1;

        public void Build()
        {
            foreach(Cue cue in Enum.GetValues(typeof(Cue)))
            {
                var samples=Synth.Render(cue,SampleRate);
                var clip=AudioClip.Create(cue.ToString(),samples.Length,1,SampleRate,false);
                clip.SetData(samples,0);
                clips.Add(cue,clip);
            }
            for(var i=0;i<voices.Length;i++)
            {
                var source=gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                voices[i]=new Voice{Source=source};
            }
            wind=BuildAmbientSource(AmbientCue.Wind,true);
            water=BuildAmbientSource(AmbientCue.Water,true);
            bird=BuildAmbientSource(AmbientCue.Bird,false);
            heartbeat=BuildAmbientSource(AmbientCue.Heartbeat,false);
            bedTo=MixFor(Bed.Calm);
            wind.Play();water.Play();
        }

        private AudioSource BuildAmbientSource(AmbientCue cue,bool loop)
        {
            var host=new GameObject(cue+" ambience");
            host.transform.SetParent(transform,false);
            var source=host.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=loop;source.volume=0;
            var samples=Synth.RenderAmbient(cue,SampleRate);
            var clip=AudioClip.Create(cue.ToString(),samples.Length,1,SampleRate,false);
            clip.SetData(samples,0);source.clip=clip;ambientClips.Add(clip);
            return source;
        }

        private static Vector4 MixFor(Bed value)
        {
            var fighting=value==Bed.Battle || value==Bed.Crisis;
            return new Vector4(fighting?.18f:.25f,value==Bed.Crisis?.05f:.15f,
                value==Bed.Exploration?.13f:0,value==Bed.Crisis?.2f:0);
        }

        public void SetBed(Bed next)
        {
            if(bed==next)return;
            bed=next;
            bedFrom=bedMix;bedTo=MixFor(next);bedElapsed=0;
            if(next==Bed.Exploration)birdIn=BirdInterval();
            if(next==Bed.Crisis)heartbeatIn=0;
        }

        private float BirdInterval()=>8+(float)jitter.NextDouble()*12;
        public void SetBedVolume(float value)=>bedVolume=Mathf.Clamp01(value);
        public void DuckOnImpact()=>impactDuckIn=.12f;
        public void DuckOnAllyDown(){fallFrom=fallGain;fallElapsed=0;}

        private void Update()
        {
            if(wind==null)return;
            var dt=Time.unscaledDeltaTime;
            bedElapsed=Mathf.Min(BedFade,bedElapsed+dt);
            bedMix=Vector4.Lerp(bedFrom,bedTo,bedElapsed/BedFade);
            fallElapsed+=dt;
            fallGain=fallElapsed<1?Mathf.Lerp(fallFrom,.6f,fallElapsed):Mathf.Lerp(.6f,1,(fallElapsed-1)/BedFade);
            var gain=bedVolume*fallGain*(impactDuckIn>0?.70f:1);
            impactDuckIn=Mathf.Max(0,impactDuckIn-dt);
            wind.volume=bedMix.x*gain;water.volume=bedMix.y*gain;
            bird.volume=bedMix.z*gain;heartbeat.volume=bedMix.w*gain;
            if(bed==Bed.Exploration && (birdIn-=dt)<=0){bird.Play();birdIn=BirdInterval();}
            if(bed==Bed.Crisis && (heartbeatIn-=dt)<=0){heartbeat.Play();heartbeatIn=1;}
        }

        public void SetVolume(float value)
        {
            volume=Mathf.Clamp01(value);
            foreach(var voice in voices)voice.Source.volume=volume*voice.Gain;
        }

        public void Play(Cue cue,float gain=1,bool battle=false)
        {
            if(volume==0 || (battle && battlePaused))return;
            Voice free=null, oldest=null, oldestSame=null;
            var copies=0;
            foreach(var voice in voices)
            {
                if(!voice.Occupied){free??=voice;continue;}
                if(oldest==null || voice.Order<oldest.Order)oldest=voice;
                if(voice.Cue!=cue)continue;
                copies++;
                if(oldestSame==null || voice.Order<oldestSame.Order)oldestSame=voice;
            }
            var slot=copies>=2?oldestSame:free??oldest;
            slot.Source.Stop();
            slot.Source.clip=clips[cue];
            slot.Source.pitch=.94f+(float)jitter.NextDouble()*.12f;
            slot.Gain=Mathf.Clamp01(gain);
            slot.Source.volume=volume*slot.Gain;
            slot.Cue=cue;
            slot.Battle=battle;
            slot.Paused=false;
            slot.Order=++order;
            slot.Source.Play();
        }

        public void SetBattlePaused(bool paused)
        {
            if(battlePaused==paused)return;
            battlePaused=paused;
            foreach(var voice in voices)
            {
                if(!voice.Battle)continue;
                if(paused && voice.Source.isPlaying){voice.Source.Pause();voice.Paused=true;}
                else if(!paused && voice.Paused){voice.Source.UnPause();voice.Paused=false;}
            }
        }

        public void PlayCounterAccent()=>StartCoroutine(CounterAccent());

        private IEnumerator CounterAccent()
        {
            var remaining=.10f;
            while(remaining>0)
            {
                yield return null;
                if(!battlePaused)remaining-=Time.unscaledDeltaTime;
            }
            Play(Cue.Counter,battle:true);
        }

        public void StopBattle()
        {
            StopAllCoroutines();
            foreach(var voice in voices)
            {
                if(!voice.Battle)continue;
                voice.Source.Stop();
                voice.Paused=false;
            }
            battlePaused=false;
        }

        private void OnDestroy()
        {
            foreach(var clip in clips.Values)Destroy(clip);
            foreach(var clip in ambientClips)Destroy(clip);
        }
    }
}
