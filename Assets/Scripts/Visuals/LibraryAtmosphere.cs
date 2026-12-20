using UnityEngine;
using ArcaneArchive.Core;
using System.Collections.Generic;

namespace ArcaneArchive.Visuals
{
    public sealed class LibraryAtmosphere : MonoBehaviour
    {
        Material haze;
        readonly List<Light> lamps=new();
        readonly List<(ParticleSystem system,float rate)> fields = new();
        float lastDensity = -1, nextFlicker;
        bool still;
        public void Install(Transform boss)
        {
            still=WorldMergeSettings.ReducedMotion;
            foreach(var lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(lamp.name=="Warm bay lamp")lamps.Add(lamp);
            var rim=new GameObject("Violet mantle").AddComponent<Light>();
            rim.transform.SetParent(boss,false);
            rim.transform.position=boss.position+Vector3.up*2.6f+Vector3.forward*.74f;
            rim.type=LightType.Point;
            rim.color=new Color(.62f,.39f,1);
            rim.range=4.8f;
            rim.intensity=9;
            for(int i=-1;i<=1;i++)
            {
                var beam=new GameObject("Clerestory moonlight").AddComponent<Light>();
                beam.transform.SetParent(transform,false);
                beam.transform.position=new Vector3(-8,8,7*i);
                beam.transform.rotation=Quaternion.LookRotation(new Vector3(8,-8,2));
                beam.type=LightType.Spot;
                beam.spotAngle=29;
                beam.innerSpotAngle=12;
                beam.color=new Color(.55f,.73f,1);
                beam.range=19;
                beam.intensity=92;
                Motes(beam.transform.position+beam.transform.forward*6,beam.transform.rotation,
                    new Vector3(1.9f,2.4f,11),new Color(.72f,.84f,1,.68f),.045f,11);
            }
        }

        public ParticleSystem Motes(Vector3 center,Quaternion rotation,Vector3 box,Color color,float size,float rate,bool steam=false)
        {
            if(!haze)haze=new Material(Resources.Load<Shader>("WorldMerge/SoftLight"));
            var root=new GameObject(steam?"Tea vapour":"Sunlit motes");
            root.transform.SetParent(transform,false);
            root.transform.SetPositionAndRotation(center,rotation);
            var ps=root.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.startLifetime=steam?1.65f:6;
            main.startSpeed=0;
            main.startColor=color;
            main.startSize=new ParticleSystem.MinMaxCurve(size*.46f,size);
            float density = PcVrQuality.Density;
            main.maxParticles = Mathf.CeilToInt(180*density);
            main.prewarm=true;
            main.loop=true;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=box;
            var emit=ps.emission;emit.rateOverTime=rate*density;
            fields.Add((ps,rate));
            var velocity=ps.velocityOverLifetime;
            velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.y=steam?.095f:-.075f;
            velocity.x=steam?.016f:.046f;
            var noise=ps.noise;noise.enabled=true;noise.strength=steam?.036f:.22f;noise.frequency=.5f;noise.scrollSpeed=.13f;
            var fade=ps.colorOverLifetime;fade.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.3f),new GradientAlphaKey(0,1)});
            fade.color=g;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=haze;
            if(!WorldMergeSettings.ReducedMotion)ps.Play();
            return ps;
        }

        void Update()
        {
            float density = PcVrQuality.Density;
            if (density != lastDensity)
            {
                lastDensity = density;
                foreach (var (system,rate) in fields)
                {
                    if (!system) continue;
                    var emission = system.emission;
                    emission.rateOverTime = rate*density;
                    var main = system.main;
                    main.maxParticles = Mathf.CeilToInt(180*density);
                    var noise = system.noise;
                    noise.quality = density < .6f ? ParticleSystemNoiseQuality.Low : ParticleSystemNoiseQuality.High;
                }
            }
            if(still)return;
            float t=Time.time;
            if (density<1 && t < nextFlicker) return;
            nextFlicker=t+1f/30f;
            for(int i=0;i<lamps.Count;i++)
                if(lamps[i])lamps[i].intensity=4.8f+.24f*Mathf.Sin(t*5+i)+.14f*Mathf.Sin(t*8.6f+i*2);
        }
        void OnDestroy(){if(haze)Destroy(haze);}
    }
}
