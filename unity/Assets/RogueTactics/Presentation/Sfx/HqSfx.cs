using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RogueTactics.Presentation.Sfx
{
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
        private readonly System.Random jitter=new System.Random(605);
        private long order;
        private bool battlePaused;
        private float volume=.8f;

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
        }
    }
}
