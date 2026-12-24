using UnityEngine;
using static Astra.Anatomy.Joint;
using static UnityEngine.Mathf;

namespace Astra
{
    internal partial class Anatomy
    {
        // The cephalic lobes roll into spirals on either side of the mouth.
        // Each wing and the main disc share a continuous, deforming skin.
        void Ray()
        {
            rig.eye=P(0,.122f,.623f);
            for(int side=-1;side<=1;side+=2)
            {
                Joint wing=side<0?LeftArm:RightArm;
                Attach(wing,P(.244f*side,0,0));
                Attach(wing+1,P(.849f*side,0,0),wing);
                Attach(wing+2,P(1.423f*side,0,0),wing+1);
            }
            joint=Spine;
            int span=lowDetail?32:98;
            int chord=lowDetail?14:48;
            for(int i=0;i<=span;i++)
            for(int j=0;j<=chord;j++)
            {
                float x=3.8f*(i/(float)span-.5f);
                float a=j*2*PI/chord;
                float d=.5f-.5f*Cos(a);
                bool back=j>=chord/2;
                Vector3 p=RayPoint(x,d,back);
                float lateral=Abs(x)/1.9f;
                float glow=0;
                Color color;
                if(back)
                {
                    float line=.218f+.128f*Cos(lateral*6.1f);
                    float ring=Abs(d-line)*1.34f;
                    float edge=Min(d,1-d);
                    float wave=Sin(34*lateral+9*d+1.51f*Cos(d*7));
                    color=Color.Lerp(Tint(Midnight),Tint(0x154D7A),.57f+.36f*wave);
                    color=Color.Lerp(color,Tint(Jade),1-InverseLerp(.009f,.133f,ring));
                    color=Color.Lerp(color,Tint(0x5B47A3),InverseLerp(.56f,.85f,d));
                    float pulse=Max(1-InverseLerp(.007f,.042f,ring),1-InverseLerp(.012f,.047f,edge));
                    pulse*=.52f+.42f*InverseLerp(-.76f,.55f,wave);
                    glow=pulse;
                    color=Color.Lerp(color,Tint(Aqua),pulse);
                }
                else
                {
                    float pattern=Sin(23*lateral+12*d);
                    color=Color.Lerp(Tint(0xB7EFE4),Tint(0x5498C1),lateral*.67f+.096f*pattern);
                    color=Color.Lerp(Tint(0x123358),color,InverseLerp(.01f,.14f,Min(d,1-d)));
                }
                Add(p,color,.31f+.68f*glow,x*3.7f,d*5.5f);
                weights[weights.Count-1]=RayBend(x);
                if(i>0 && j>0) Patch(triangles,points.Count-1,chord+1);
            }

            Attach(Head,P(0,0,.389f));
            Oval(P(0,-.019f,.528f),.357f,.086f,.081f,Midnight,0xE2FFE7,20);
            // Dark recessed mouth enclosed in two delicate curves.
            Sweep(8,Vector3.forward,Polished,
                R(P(-.268f,-.034f,.555f),.01f,0x122440),
                R(P(-.15f,-.051f,.594f),.027f,0x04091D),
                R(P(0,-.058f,.602f),.032f,0x030B16),
                R(P(.15f,-.051f,.594f),.027f,0x04091D),
                R(P(.268f,-.034f,.555f),.01f,0x122440));
            Sweep(8,Vector3.forward,Fur,
                R(P(-.26f,-.056f,.555f),.005f,Jade),
                R(P(-.139f,-.078f,.594f),.015f,0x63DFD0),
                R(P(0,-.086f,.602f),.018f,0xAFFFEA),
                R(P(.139f,-.078f,.594f),.015f,0x63DFD0),
                R(P(.26f,-.056f,.555f),.005f,Jade));
            for (int s=-1;s<=1;s+=2)
            {
                joint=Head;
                Oval(P(s*.341f,.049f,.449f),.086f,.082f,.115f,Midnight,Jade,n:14);
                Sweep(8,Vector3.right,Glow,
                    R(P(s*.366f,.11f,.487f),.007f,Aqua),
                    R(P(s*.339f,.131f,.42f),.013f,Aqua),
                    R(P(s*.276f,.103f,.327f),0,Jade));
                Attach(s<0?LeftEar:RightEar,P(s*.252f,-.009f,.492f));
                Sweep(14,Vector3.right,Fur,
                    R(P(s*.253f,-.012f,.409f),.047f,Jade),
                    new Ring(P(s*.261f,-.021f,.546f),.097f,.065f,Midnight,0x77D5BD),
                    new Ring(P(s*.318f,-.023f,.682f),.074f,.044f,0x155089,0x78C8C1),
                    new Ring(P(s*.352f,.013f,.816f),.048f,.038f,Jade,Aqua),
                    new Ring(P(s*.341f,.078f,.879f),.033f,.023f,0x59BCE1,Aqua),
                    R(P(s*.286f,.12f,.922f),0,Aqua));
                Vector3 Lobe(float a,float t)
                {
                    float k=Sin(PI*a);
                    return P(s*(.266f+.079f*a-.177f*k*t),-.03f+.078f*a*a+.03f*Sin(PI*t)*k,
                             .544f+.304f*a-.006f*t);
                }
                Sail(lowDetail?6:16,4,Lobe,(a,t)=>t>.68f?Aqua:0x4DA9C2,(a,t)=>.72f-.27f*t);
                if (!lowDetail)
                {
                    joint=Spine;
                    for (int g=0;g<5;g++)
                    {
                        float u=.30f+.055f*g;
                        Vector3 p=RayPoint(s*.058f,u,false);
                        Vector3 q=RayPoint(s*.192f,u+.019f,false);
                        Vector3 r=RayPoint(s*.303f,u+.044f,false);
                        Sweep(5,Vector3.forward,Fur,R(p,.002f,Jade),R(q,.009f,Midnight),R(r,.002f,Jade));
                    }
                    // Two constellations of luminous pores on the dorsal surface.
                    for (int j=0;j<22;j++)
                    {
                        float x=s*(.23f+j*.067f);
                        float d=.437f+.144f*Sin(j*1.18f)+.027f*Cos(j*2.21f);
                        Vector3 p=RayPoint(x,d,true);
                        float r=.012f+.007f*Sin(j*2.28f);
                        int first=points.Count;
                        Oval(p,r,.007f,r,Aqua,n:6,surface:Glow);
                        for(int k=first;k<points.Count;k++) weights[k]=RayBend(x);
                    }
                }
            }
            joint=Head;
            EyePair(P(.372f,.074f,.531f),.043f,0x3EFFE2,.68f,true);
            Attach(Tail,P(0,0,-.582f));
            Sweep(12,R(P(0,0,-.57f),.07f,Midnight),R(P(0,.016f,-.778f),.048f,Jade),
                R(P(0,.02f,-1.05f),.031f,Midnight),R(P(0,.062f,-1.379f),.021f,0x5864BA));
            Sail(9,5,(a,t)=>P(0,.045f+.192f*t*Sin(PI*a),-.41f-.412f*a-.058f*t),
                 (a,t)=>t>.81f?Aqua:Jade,(a,t)=>.93f-.3f*t);
            Attach(TailEnd,P(0,.062f,-1.352f),Tail);
            Sweep(8,R(P(0,.055f,-1.336f),.023f,0x5864BA),
                R(P(0,.06f,-1.531f),.019f,Midnight),R(P(0,.038f,-1.828f),.011f,Jade),
                R(P(0,.091f,-2.126f),.006f,Aqua),R(P(0,.186f,-2.33f),0,Aqua));
            Oval(P(0,.093f,-2.128f),.021f,.021f,.033f,Aqua,n:8,surface:Glow);
        }

        static Vector3 RayPoint(float x,float d,bool back)
        {
            float a=Abs(x)/1.9f;
            float front=.586f-.475f*a+.045f*Sin(2*PI*a);
            float rear=-.729f+.837f*Pow(a,.66f);
            float camber=.039f*Sin(1.9f*PI*a)+.124f*Pow(a,4);
            float thickness=(.167f*Exp(-5.2f*a)+.044f)*Pow(Max(.0002f,1-a),.54f);
            float profile=Sqrt(Max(0,4*d*(1-d)))*(1.14f-.34f*d);
            return P(x,camber+thickness*profile*(back?1:-.66f),Lerp(front,rear,d));
        }

        static BoneWeight RayBend(float x)
        {
            Joint shoulder=x<0?LeftArm:RightArm;
            float a=Abs(x);
            if(a<.54f) return Pair(Spine,shoulder,InverseLerp(.208f,.54f,a));
            if(a<1.12f) return Pair(shoulder,shoulder+1,InverseLerp(.54f,1.12f,a));
            return Pair(shoulder+1,shoulder+2,InverseLerp(1.12f,1.82f,a));
        }
    }
}
