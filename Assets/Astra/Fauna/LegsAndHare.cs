using UnityEngine;
using static Astra.Anatomy.Joint;

namespace Astra
{
    internal partial class Anatomy
    {
        void Legs(int side, float y, float w, int coat, int cream, Species species)
        {
            bool deer=species==Species.Stag, hare=species==Species.Rabbit;
            bool wolf=species==Species.Wolf, moon=species==Species.Moonrunner;
            for(int pair=0; pair<2; pair++)
            {
                bool front=pair==0;
                Joint leg = front ? (side<0?LeftArm:RightArm) : (side<0?LeftThigh:RightThigh);
                float x=side*w*(front?.171f:.159f);
                float z=front?.434f:-.504f;
                float hoof=deer?.069f:.061f;
                Vector3 hip=P(x,y+(front?.04f:0),z);
                Vector3 knee=P(x,y*.572f,z+(front?-.126f:.187f));
                Vector3 ankle=P(x,y*(front?.173f:.312f),z+(front?.017f:-.094f));
                Vector3 foot=P(x,hoof,z+(front?.023f:-.053f));
                float breadth=deer?.75f:wolf?.911f:1;
                if (hare)
                {
                    x=side*(front?.055f:.069f);
                    z=front?.103f:-.106f;
                    hip=P(x,.165f,z);
                    knee=P(x,.092f,z+(front?-.029f:.064f));
                    ankle=P(x,front?.044f:.049f,z+(front?.02f:-.057f));
                    foot=P(x,.018f,z+(front?.017f:-.034f));
                    breadth=front?.265f:.388f;
                }

                // One continuous pelt follows scapula, elbow, hock and wrist.
                // Adjacent bones share each joint ring to avoid hard knee seams.
                Attach(leg,hip);
                Attach(leg+1,knee);
                Attach(leg+2,ankle);
                Attach(leg+3,foot);
                int boot=deer?0x532D23:moon?0x244661:wolf?0xC8BFB1:hare?cream:0xD8A362;
                int cuff=deer?0x87472D:moon?0x183A58:wolf?0xAEA89C:hare?coat:0xC58A4D;
                float a=(front?.127f:.151f)*breadth;
                float d=(front?.164f:.196f)*breadth;
                float r=(deer?.04f:.06f)*breadth;
                Vector3 cap=hip+P(0,.176f*breadth,0);
                int start=points.Count;
                int sides=lowDetail?10:16;
                Sweep(sides,
                     R(cap,0,coat),
                     new Ring(Vector3.Lerp(cap,hip,.27f),a*.58f,d*.62f,coat),
                     new Ring(Vector3.Lerp(cap,hip,.65f),a*.89f,d*.92f,coat),
                     new Ring(hip,a,d,coat),
                     new Ring(Vector3.Lerp(hip,knee,.31f),a*.97f,d*.982f,coat),
                     new Ring(Vector3.Lerp(hip,knee,.63f),a*.826f,d*.8f,coat),
                     new Ring(Vector3.Lerp(hip,knee,.86f),.096f*breadth,.126f*breadth,coat),
                     new Ring(knee,.087f*breadth,.109f*breadth,coat),
                     new Ring(Vector3.Lerp(knee,ankle,.16f),.076f*breadth,.094f*breadth,coat),
                     new Ring(Vector3.Lerp(knee,ankle,.41f),.065f*breadth,.077f*breadth,coat),
                     R(Vector3.Lerp(knee,ankle,.76f),r,cuff),
                     R(Vector3.Lerp(knee,ankle,.91f),1.05f*r,cuff),
                     new Ring(ankle,r*1.11f,r*1.23f,boot),
                     R(Vector3.Lerp(ankle,foot,.28f),r*1.06f,boot),
                     R(Vector3.Lerp(ankle,foot,.62f),r*(front?1.05f:.9f),boot),
                     R(foot,r*(deer?.92f:1.12f),boot),
                     R(foot+P(0,-r*.48f,0),r*.82f,boot),
                     R(foot+P(0,-r*.89f,0),0,cream));
                int count=lowDetail ? sides/2:sides;
                for (int k=start;k<points.Count;k++)
                {
                    int ring=(k-start)/count;
                    weights[k]=ring<5 ? Pair(Spine,leg,Mathf.SmoothStep(0,1,ring*.26f)) :
                        ring<10 ? Pair(leg,leg+1,Mathf.InverseLerp(5,9,ring)) :
                        ring<14 ? Pair(leg+1,leg+2,Mathf.InverseLerp(10,13,ring)) :
                        Pair(leg+2,leg+3,Mathf.InverseLerp(13,16,ring));
                    float flank=side*(points[k].x/rig.size-x)/a;
                    Color c=paint[k];
                    float alpha=c.a;
                    c=Color.Lerp(c,Tint(cream),Mathf.Clamp01(.11f-.56f*flank));
                    c.a=alpha;
                    paint[k]=c;
                }
                if (deer)
                {
                    for (int toe=-1;toe<=1;toe+=2)
                        Oval(foot+P(toe*.022f,-.017f,.025f),.025f,.051f,.074f,0x40332D,0x261F1D,n:8,tilt:10);
                }
                else if (hare)
                {
                    float length=front?.051f:.081f;
                    Oval(foot+P(0,0,length*.6f),.027f,.0185f,length,cream,Ivory,n:10);
                    for(int toe=-1;toe<=1;toe++)
                        Oval(foot+P(.012f*toe,-.002f,length*1.46f),.009f,.013f,.016f,Ivory,n:6);
                }
                else
                {
                    Oval(foot+P(0,.001f,.036f),.082f*breadth,.061f,.093f*breadth,boot,cream,n:14,tilt:9);
                    for(int toe=0;toe<4;toe++)
                    {
                        float t=toe-1.5f;
                        Vector3 p=foot+P(.041f*t*breadth,-.013f,(.127f-.014f*t*t)*breadth);
                        Oval(p,.029f*breadth,.047f,.058f,boot,cream,n:12,tilt:6);
                        if (wolf || moon) Spike(p+P(0,.004f,.04f),p+P(0,-.018f,.077f),.01f,Dark,Dark);
                    }
                }
                if (moon)
                {
                    for (int i=0;i<2;i++)
                    {
                        joint=leg+1;
                        Vector3 stripe=Vector3.Lerp(knee,ankle,.35f+i*.21f);
                        Spike(stripe+P(.051f*side,.036f,-.053f),stripe+P(.077f*side,-.033f,.044f),
                              .011f,0x36B7CD,0xA0FFDB,Glow);
                    }
                }
            }
        }

        void Hare()
        {
            const int coat=0xAE8A6C, back=0x745443, pale=0xEACAA7;
            rig.eye=P(0,.245f,.219f);
            Attach(Spine,P(0,.143f,0));
            Sweep(20,
                 S(.146f,-.212f,0,0,pale),
                 S(.141f,-.183f,.082f,.09f,coat,pale,back),
                 S(.148f,-.116f,.109f,.113f,coat,pale,back),
                 S(.154f,-.037f,.108f,.105f,coat,pale,back),
                 S(.167f,.062f,.09f,.087f,coat,Ivory,back),
                 S(.187f,.13f,.068f,.075f,coat,Ivory),
                 S(.196f,.168f,0,0,pale));
            Attach(Tail,P(0,.141f,-.186f));
            Oval(P(0,.153f,-.211f),.043f,.047f,.047f,Ivory,pale,12);
            for (int side=-1; side<=1; side+=2)
                Legs(side,.143f,1,coat,pale,Species.Rabbit);
            Attach(Head,P(0,.216f,.122f));
            Sweep(16,
                 S(.231f,.078f,0,0,coat),
                 S(.235f,.106f,.059f,.065f,coat,pale),
                 S(.239f,.149f,.076f,.078f,coat,pale),
                 S(.228f,.196f,.071f,.064f,coat,pale),
                 S(.211f,.238f,.036f,.034f,pale,Ivory),
                 S(.211f,.253f,0,0,Ivory));
            for (int s=-1;s<=1;s+=2)
            {
                joint=Head;
                Oval(P(s*.032f,.208f,.214f),.033f,.03f,.036f,pale,Ivory,12);
                Oval(P(s*.014f,.206f,.239f),.019f,.016f,.019f,Ivory,n:10);
                Oval(P(s*.055f,.253f,.182f),.019f,.022f,.027f,pale,coat,n:12);
                Sweep(7,Vector3.up,Fur,R(P(s*.069f,.259f,.199f),.002f,back),
                    R(P(s*.073f,.268f,.18f),.004f,pale),R(P(s*.069f,.258f,.153f),0,coat));
                Oval(P(s*.077f,.252f,.202f),.0028f,.0027f,.003f,Ivory,n:6,surface:Glow);
                for (int i=0;i<4;i++)
                {
                    Vector3 a=P(s*.029f,.206f+i*.003f,.243f-.002f*i);
                    Spike(a,a+P(.082f*s,.009f*i-.022f,-.007f*i),.0009f,pale,Ivory);
                }
                Vector3 ear=P(.032f*s,.289f,.139f);
                Attach(s<0?LeftEar:RightEar,ear,Head);
                Vector3 tip=ear+P(.05f*s,.159f,-.068f);
                Sweep(12,R(ear,.018f,back),
                      new Ring(ear+P(s*.013f,.047f,-.017f),.027f,.013f,coat),
                      new Ring(ear+P(s*.033f,.11f,-.044f),.029f,.014f,coat),
                      new Ring(ear+P(s*.044f,.141f,-.058f),.019f,.009f,back),R(tip,0,back));
                Sweep(10,R(ear+P(.007f*s,.023f,.006f),0,pale),
                      new Ring(ear+P(s*.016f,.061f,-.013f),.018f,.007f,0xCA8977),
                      new Ring(ear+P(s*.032f,.108f,-.033f),.017f,.006f,0xE5AC93),
                      R(tip+P(-s*.009f,-.021f,.018f),0,pale));
            }
            joint=Head;
            EyePair(P(.062f,.247f,.197f),.015f,0x694030,.69f);
            Oval(P(0,.215f,.254f),.012f,.008f,.007f,0x9D5F57,n:12,surface:Polished);
            Spike(P(0,.213f,.258f),P(0,.196f,.255f),.0019f,back,Dark);
        }
    }
}
