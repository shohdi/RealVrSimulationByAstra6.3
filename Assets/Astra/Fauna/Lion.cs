using UnityEngine;
using static Astra.Anatomy.Joint;
using static UnityEngine.Mathf;

namespace Astra
{
    internal partial class Anatomy
    {
        void LionFace(float h,float z)
        {
            LionMane(h,z);
            const int ochre=0xCE9155, gold=0xD59A57, cream=0xF0CE9D, pale=0xFFEACB;
            const int umber=0x95552F, eyeLine=0x311918;
            int skull=points.Count;
            Sweep(32,
                S(h-.031f,z-.222f,0,0,umber),
                S(h-.024f,z-.14f,.158f,.166f,umber,cream),
                S(h-.018f,z-.064f,.203f,.211f,ochre,cream),
                S(h-.021f,z+.011f,.205f,.207f,ochre,cream),
                S(h-.019f,z+.06f,.194f,.188f,gold,cream),
                S(h-.026f,z+.093f,.177f,.173f,gold,cream),
                S(h-.032f,z+.119f,.15f,.148f,gold,cream),
                S(h-.037f,z+.143f,.114f,.11f,ochre,cream),
                S(h-.05f,z+.159f,.086f,.095f,ochre,cream),
                S(h-.067f,z+.188f,.084f,.082f,ochre,cream),
                S(h-.073f,z+.228f,.069f,.063f,ochre,cream),
                S(h-.084f,z+.264f,.049f,.033f,umber,cream),
                S(h-.087f,z+.267f,0,0,umber));
            // Paint the fur in the profile of the skull. The brow, lachrymal
            // marking, nose bridge and cheek blend into the same surface.
            for(int i=skull;i<points.Count;i++)
            {
                float x=Abs(points[i].x), y=points[i].y-h;
                Color c=paint[i];
                float Patch(float cx,float cy,float w,float d) =>
                    1-SmoothStep(0,1,Clamp01(Pow((x-cx)/w,2)+Pow((y-cy)/d,2)));
                c=Color.Lerp(c,Tint(0xB97742),.88f*Patch(.038f,.097f,.085f,.121f));
                c=Color.Lerp(c,Tint(0x87502F),Patch(.129f,.043f,.101f,.075f));
                c=Color.Lerp(c,Tint(cream),.86f*Patch(.113f,-.041f,.09f,.061f));
                c=Color.Lerp(c,Tint(umber),.82f*Patch(.045f,-.043f,.026f,.069f));
                c=Color.Lerp(c,Tint(0xE7B469),.58f*Patch(0,-.021f,.032f,.124f));
                c.a=Fur;
                paint[i]=c;
            }

            // Chin, lower lip and the inverted triangle of the nose.
            Oval(P(0,h-.163f,z+.169f),.112f,.059f,.106f,cream,pale,16,tilt:4);
            Oval(P(0,h-.156f,z+.196f),.104f,.016f,.078f,eyeLine,n:16);
            Sweep(16,Vector3.right,Polished,
                R(P(0,h-.039f,z+.247f),0,0x603C32),
                new Ring(P(0,h-.049f,z+.256f),.057f,.027f,0x4C3029),
                new Ring(P(0,h-.063f,z+.26f),.067f,.034f,0x302020),
                new Ring(P(0,h-.079f,z+.263f),.049f,.032f,0x231B1A),
                new Ring(P(0,h-.092f,z+.264f),.028f,.023f,0x231917),
                R(P(0,h-.11f,z+.268f),0,0x231917));
            Sweep(7,R(P(0,h-.087f,z+.276f),.0055f,Dark),
                R(P(0,h-.131f,z+.258f),.004f,eyeLine),R(P(0,h-.159f,z+.272f),.005f,eyeLine));

            for(int s=-1;s<=1;s+=2)
            {
                Vector3 At(float x,float y,float d)=>P(s*x,h+y,z+d);
                joint=Head;
                // Lower lid, a warm iris shaded towards the upper lid, and a
                // single catchlight shared by the two eyes.
                Vector3 Eye(float x,float y,float d)=>At(x,y,d+.041f);
                Vector3 center=Eye(.083f,.026f,.141f);
                Oval(Eye(.087f,.026f,.118f),.05f,.037f,.031f,umber,cream,14);
                Oval(center,.038f,.026f,.022f,eyeLine,n:16);
                Oval(Eye(.083f,.025f,.151f),.026f,.022f,.019f,0x854024,0xFFC370,16,Polished);
                Oval(Eye(.083f,.026f,.164f),.011f,.014f,.008f,0x110E0C,n:12,surface:Polished);
                Oval(Eye(.083f,.032f,.171f)+P(-.004f,0,0),.0035f,.0031f,.003f,Ivory,n:8,surface:Glow);
                Sweep(9,Vector3.forward,Fur,
                    R(Eye(.031f,.03f,.147f),0,umber),R(Eye(.065f,.051f,.14f),.016f,ochre),
                    R(Eye(.096f,.058f,.129f),.02f,gold),R(Eye(.139f,.063f,.085f),.019f,ochre),
                    R(Eye(.165f,.063f,.04f),0,umber));
                Sweep(7,Vector3.forward,Fur,
                    R(Eye(.044f,.019f,.157f),0,eyeLine),R(Eye(.069f,.042f,.159f),.005f,eyeLine),
                    R(Eye(.094f,.048f,.153f),.006f,Dark),R(Eye(.12f,.042f,.129f),.009f,eyeLine),
                    R(Eye(.158f,.058f,.083f),0,umber));
                Sweep(8,Vector3.forward,Fur,
                    R(Eye(.053f,.003f,.147f),0,cream),R(Eye(.089f,-.005f,.143f),.011f,pale),
                    R(Eye(.113f,.003f,.134f),.011f,cream),R(Eye(.136f,.014f,.104f),0,cream));
                Sweep(7,
                    R(Eye(.062f,.025f,.157f),.008f,eyeLine),R(Eye(.052f,.011f,.166f),.007f,eyeLine),
                    R(Eye(.052f,-.014f,.172f),.006f,umber),R(Eye(.06f,-.054f,.195f),0,umber));
                // Rounded whisker pads, rows of follicles and curved whiskers.
                Oval(At(.054f,-.107f,.207f),.074f,.057f,.076f,cream,pale,16,tilt:7);
                Oval(At(.041f,-.067f,.283f),.013f,.008f,.008f,0x0E0B0C,n:10);
                Sweep(8,Vector3.up,Fur,
                    R(At(0,-.153f,.273f),.005f,eyeLine),R(At(.034f,-.161f,.259f),.006f,Dark),
                    R(At(.077f,-.161f,.229f),.006f,Dark),R(At(.118f,-.135f,.172f),0,eyeLine));
                if(!lowDetail)
                {
                    for(int i=0;i<11;i++)
                    {
                        float dx=.051f+.016f*(i%4)+.005f*(i/4);
                        float dy=-.095f-.014f*(i/4)+.003f*(i%4);
                        float cap=1-Pow((dx-.057f)/.068f,2)-Pow((dy+.107f)/.054f,2);
                        Vector3 a=At(dx,dy,.207f+.077f*Sqrt(Max(0,cap)));
                        Oval(a,.0041f,.0032f,.0041f,umber,n:6);
                        if (i%2==0) continue;
                        Sweep(4,Vector3.up,Fur,
                            R(a,.0017f,0x885D40),
                            R(a+P(.063f*s,.007f-.002f*i,.01f),.0014f,cream),
                            R(a+P(.123f*s,-.003f-.005f*i,.004f-.003f*i),.001f,pale),
                            R(a+P((.149f+.003f*i)*s,-.026f-.007f*i,-.022f-.006f*i),0,pale));
                    }
                }
                Vector3 ear=At(.165f,.13f,.038f);
                Attach(s<0?LeftEar:RightEar,ear,Head);
                Oval(At(.18f,.169f,.052f),.066f,.073f,.042f,0xAA6D3D,umber,14);
                Oval(At(.184f,.173f,.075f),.049f,.053f,.025f,0x492722,0xB37358,12);
                for(int k=-2;k<=2;k++)
                    Spike(At(.171f+.011f*k,.144f,.086f),At(.178f+.016f*k,.174f-.004f*Abs(k),.102f),.009f,ochre,cream);
            }
        }

        void LionMane(float h,float z)
        {
            Sweep(22,
                S(h-.208f,z-.536f,0,0,0x5E3724),
                S(h-.181f,z-.427f,.246f,.278f,0x804524,0x422215),
                S(h-.141f,z-.269f,.321f,.376f,0x99562C,0x41251B),
                S(h-.112f,z-.143f,.326f,.39f,0xA85F33,0x45251B),
                S(h-.082f,z-.034f,.279f,.323f,0xA85D31,0x4E2619),
                S(h-.048f,z+.081f,.201f,.232f,0x97502A,0x482719),
                S(h-.042f,z+.102f,0,0,0x5A3222));
            var rng=new System.Random(2491);
            float Jitter()=>(float)rng.NextDouble();
            for(int layer=0;layer<3;layer++)
            {
                int count=(lowDetail?14:29)+layer*3;
                for(int i=0;i<count;i++)
                {
                    float a=2*PI*(i+.48f*Jitter())/count;
                    float x=Cos(a), y=Sin(a), spread=Jitter();
                    float width=(layer==0?.031f:layer==1?.046f:.047f)*(.83f+.34f*Jitter());
                    Vector3 root=P(x*(.17f+.042f*layer),h-.018f-.027f*layer+y*(.181f+.053f*layer),z+.064f-.109f*layer);
                    Vector3 arc=P(x*(.24f+.051f*layer+.024f*spread),h-.09f+y*(.306f+.041f*layer+.029f*spread),
                                  z+.076f-.121f*layer+.024f*Jitter());
                    float length=(.24f+.105f*spread)*(1-.21f*y);
                    Vector3 tip=arc+P(x*(.043f-.014f*layer+Jitter()*.017f),-length*(.55f-.39f*y),-length*(.48f+.29f*y+.14f*layer));
                    float warmth=Jitter()+.36f*y;
                    int tint=warmth>.95f?0xB97036:warmth>.68f?0xA45D29:warmth>.39f?0x894521:warmth>.1f?0x703718:0x5C311F;
                    int baseTone=y>.3f?0xB37341:y<-.4f?0x512B1D:0x8B4929;
                    Vector3 curl=P(.017f*x,.014f,.019f);
                    Sweep(6,Vector3.right*.46f+Vector3.forward,.226f,
                        R(root,0,baseTone),R(Vector3.Lerp(root,arc,.44f),width*.7f,baseTone),
                        R(arc,width,tint),R(Vector3.Lerp(arc,tip,.36f)+curl,width*.85f,tint),
                        R(Vector3.Lerp(arc,tip,.71f)+curl*.94f,width*.49f,tint),
                        R(tip,.0004f,0x3A2015));
                }
            }
        }
    }
}
