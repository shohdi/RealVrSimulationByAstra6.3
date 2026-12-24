using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Astra.Anatomy.Joint;

namespace Astra
{
    public sealed partial class AnimalModel
    {
        static readonly Material[][] shoals=new Material[3][];
        static Texture2D scales;
        static int finQueue=(int)RenderQueue.Transparent-25;

        // The water surface writes depth at Transparent-20. From the bank we
        // must draw the membranes before it, and from below, after it.
        static void SortFins(bool submerged)
        {
            int queue=(int)RenderQueue.Transparent-(submerged?3:25);
            if (queue==finQueue) return;
            finQueue=queue;
            foreach(var materials in shoals)
                if(materials!=null && materials[1]) materials[1].renderQueue=queue;
        }
        static Texture2D ScaleMap()
        {
            if (scales) return scales;
            // A small mipmapped, seamless field of overlapping scales. Keeping
            // it separate from pigment lets the same texture serve every fish.
            const int n=128;
            var texels=new byte[n*n];
            for (int y=0;y<n;y++)
            for (int x=0;x<n;x++)
            {
                float v=(y+.5f)/16;
                float s=Repeat((x+.5f)/16+.5f*Floor(v),1)-.5f;
                float t=Repeat(v,1)-.5f;
                float edge=1-InverseLerp(.02f,.13f,Abs(s-.33f+1.25f*t*t));
                float value=.51f+.15f*s-.08f*Abs(t)+.29f*edge;
                texels[x+y*n]=(byte)(255*value);
            }
            var map=new Texture2D(n,n,TextureFormat.R8,true,true)
            {
                name="Overlapping scales",wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear
            };
            map.SetPixelData(texels,0);
            map.Apply(true,true);
            scales=map;
            return map;
        }

        Material[] FishMaterials()
        {
            int slot=(int)kind-(int)Species.ReefTang;
            var shoal=shoals[slot];
            if (shoal!=null && shoal[0] && shoal[1]) return shoal;
            var skin=new Material(Resources.Load<Shader>("AstraPelagic"))
            {
                name="Iridescent skin", mainTexture=ScaleMap(), enableInstancing=true
            };
            if(kind!=Species.Moonray)
            {
                skin.SetTexture("_Pattern",Anatomy.Pigment(kind==Species.Lionfish));
                skin.SetFloat("_ApplyPattern",1);
            }
            var veil=new Material(skin)
            {
                name="Translucent fins", renderQueue=finQueue
            };
            veil.SetFloat("_Membrane",1);
            veil.SetFloat("_Depth",0);
            veil.SetFloat("_Cull",(float)CullMode.Off);
            veil.SetFloat("_Src",(float)BlendMode.SrcAlpha);
            veil.SetFloat("_Dst",(float)BlendMode.OneMinusSrcAlpha);
            veil.SetOverrideTag("RenderType","Transparent");
            shoal=new[]{skin,veil};
            shoals[slot]=shoal;
            return shoal;
        }

        void Swim(float speed,bool firstPerson,float dt)
        {
            bool ray=kind==Species.Moonray;
            bool lion=kind==Species.Lionfish;
            float dash=InverseLerp(.2f,ray?7:4,Abs(speed));
            if(firstPerson)dash=Min(.72f,dash)+.28f*boost;
            float rate=ray?Lerp(.27f,.69f,dash):lion?Lerp(.72f,2.4f,dash):Lerp(1.08f,3.1f,dash);
            phase=Repeat(phase+dt*(2*PI)*rate,2*PI);
            float beat=Sin(phase), swim=Sin(phase-.98f), follow=Sin(phase-1.94f);
            float force=.46f+.54f*effort+.1f*boost;
            float nod=Sin(1.68f*age);
            Vector3 shift=Vector3.up*(ray?.041f:.009f)*nod;
            if (firstPerson)
            {
                // A sight line over the shoulders leaves a clear central cone.
                // The forked cephalic lobes or paired pectoral fins flank it.
                shift+=ray?P(0,-.78f,-.056f):P(0,-.239f,-.096f);
            }
            Bone(Spine).SetLocalPositionAndRotation(shift,Quaternion.Euler(
                nod*(ray?2:3), beat*(ray?1.5f:4.3f)*force, -beat*(ray?2.6f:3.1f)));
            Bone(Tail).localRotation=Quaternion.Euler(ray?swim*9:0,swim*force*(ray?11:22),0);
            Bone(TailEnd).localRotation=Quaternion.Euler(ray?follow*14:0,follow*force*(ray?21:34),0);
            for (int side=-1;side<=1;side+=2)
            {
                var fin=side<0?LeftArm:RightArm;
                var gill=side<0?LeftEar:RightEar;
                if (ray)
                {
                    float amount=(firstPerson?.64f:1)*(.74f+.26f*effort);
                    Bone(fin).localRotation=Quaternion.Euler(0,0,side*(beat*21*amount-3));
                    Bone(fin+1).localRotation=Quaternion.Euler(0,0,side*swim*18*amount);
                    Bone(fin+2).localRotation=Quaternion.Euler(0,0,side*follow*19*amount);
                    Bone(gill).localRotation=Quaternion.Euler(7*Sin(phase*.94f+side*.21f),side*nod*5,0);
                }
                else
                {
                    float flutter=Sin(phase+side*.23f);
                    float fan=firstPerson ? (lion?-85:-106) : 8;
                    float spread=firstPerson ? (lion?1.18f:1.83f) : 1;
                    Bone(fin).localScale=Vector3.one*spread;
                    Bone(fin).localRotation=Quaternion.Euler(4*nod,side*(fan+flutter*11),
                        side*((firstPerson?15:23)*swim-5));
                    Bone(gill).localRotation=Quaternion.Euler(0,side*(-6-5.5f*Sin(age*6.3f)),0);
                    Bone(side<0?LeftThigh:RightThigh).localRotation=Quaternion.Euler(
                        0,swim*6.5f*force,side*beat*6);
                }
            }
        }
    }
}
