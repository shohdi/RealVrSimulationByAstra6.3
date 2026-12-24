using UnityEngine;
using static Astra.Anatomy.Joint;

namespace Astra
{
    internal partial class Anatomy
    {
        // Collar and lesser coverts seen at close range between the flight
        // feathers. The individual vanes move with each shoulder's downstroke.
        void Mantle(Species species)
        {
            bool gold=species==Species.Sunwing, small=species==Species.Kestrel;
            int neck=gold?0xFFBB5B:small?0x8393A2:0xFFF2D9;
            int back=gold?0xA12253:small?0x9A4A2E:0x452D26;
            int shoulder=gold?0xEE6731:small?0xC28555:0x765343;
            int tip=gold?0xFFBC45:small?0x603D37:0xAE8863;
            joint=Joint.Spine;
            for(int i=-5;i<=5;i++)
            {
                float t=i*.2f;
                Feather(P(t*.081f,.325f-.04f*t*t,.22f-.034f*t*t),
                        P(t*.127f,.408f-.044f*t*t,-.087f+.049f*t*t),
                        .025f,neck,neck,neck,false);
            }
            for(int s=-1;s<=1;s+=2)
            {
                joint=s<0?Joint.LeftArm:Joint.RightArm;
                for (int i=0;i<12;i++)
                {
                    float t=i/11f;
                    float arc=Mathf.Sin(t*Mathf.PI);
                    Vector3 a=P(s*(.114f+t*.419f),.373f+.037f*arc,.108f+.034f*t);
                    Vector3 b=P(s*(.128f+t*.418f),.367f+.019f*arc,-.116f+.031f*t);
                    Feather(a,b,.036f,shoulder,back,tip,false);
                }
            }
        }

        void Raptor(Species species)
        {
            bool gold=species==Species.Sunwing;
            bool small=species==Species.Kestrel;
            rig.bird=true;
            rig.size=gold?2.32f:small?.54f:1;
            rig.eye=P(0,.386f,.26f);
            int crown=gold?0xFFA95B:small?0x758194:0xFFFAE9;
            int throat=gold?0xFFF29B:small?0xF7DEB5:0xEBDDC1;
            int mantle=gold?0x9E294A:small?0xB5693C:0x54382B;
            int chest=gold?0xD85E36:small?0xE4BB90:0x79553B;
            int quill=gold?0x61274F:small?0x634E47:0x30252A;
            int undertail=gold?0xFB8835:small?0x8B8785:0xEEE6CC;
            int beak=gold?0xFBEDB5:small?0xEABB52:0xFFC342;
            Attach(Spine,P(0,.249f,0));
            Sweep(18,S(.205f,-.306f,0,0,quill),S(.215f,-.249f,.066f,.056f,mantle,chest),
                S(.232f,-.148f,.105f,.103f,mantle,chest),S(.251f,-.013f,.138f,.144f,mantle,chest),
                S(.271f,.086f,.126f,.15f,mantle,chest),S(.294f,.161f,.091f,.113f,mantle,chest),
                S(.307f,.218f,0,0,chest));
            Attach(Tail,P(0,.22f,-.22f));
            for (int i=-5;i<=5;i++)
            {
                float t=i/5f;
                Vector3 a=P(t*.042f,.228f-t*t*.004f,-.192f);
                Vector3 b=P(t*.173f,.208f-t*t*.019f,-.56f+t*t*.046f);
                Feather(a,b,.03f,quill,undertail,small?Dark:undertail,false);
                if (gold && i%2==0)
                {
                    Vector3 tip=P(.282f*t,.149f-t*t*.078f,-.92f+t*t*.219f);
                    Feather(a-P(0,.006f,0),tip,.027f,quill,0xF0653F,0xFFD85A,true);
                }
            }
            for (int s=-1; s<=1; s+=2)
            {
                RaptorWing(s,gold,mantle,chest,quill);
                Joint leg=s<0?LeftThigh:RightThigh;
                Attach(leg,P(s*.063f,.184f,0));
                Oval(P(.063f*s,.133f,-.012f),.043f,.075f,.055f,mantle,chest,10,tilt:24);
                Sweep(8,R(P(.064f*s,.126f,-.033f),.019f,chest),
                    R(P(.067f*s,.083f,-.021f),.015f,beak),R(P(.073f*s,.026f,.006f),.014f,beak));
                for (int toe=-1;toe<=2;toe++)
                {
                    Vector3 a=P(.073f*s,.022f,.006f);
                    Vector3 b=toe==2?a+P(s*.01f,0,-.047f):a+P(toe*.023f,-.005f,.056f-.013f*toe*toe);
                    Sweep(6,R(a,.012f,beak),R(b,.009f,beak),
                        R(b+P(0,-.003f,toe==2?-.01f:.013f),.006f,Dark),
                        R(b+P(0,-.016f,toe==2?-.012f:.015f),0,Dark));
                }
                joint=Spine;
                for (int j=0;j<9;j++)
                {
                    float a=(j%3)*.028f+.014f, h=.275f-j/3*.031f;
                    Vector3 p=P(s*a,h,.185f-a*a*4.7f-.015f*(j/3));
                    Spike(p,p+P(s*.012f,-.066f,-.043f),.014f,mantle,small?quill:chest);
                }
            }
            Attach(Head,P(0,.307f,.138f));
            Sweep(16,S(.281f,.049f,0,0,crown),S(.318f,.095f,.081f,.092f,crown,throat),
                 S(.342f,.155f,.102f,.117f,crown,throat),S(.356f,.206f,.087f,.091f,crown,throat),
                 S(.359f,.246f,.047f,.056f,crown,throat),S(.352f,.271f,0,0,crown));
            for (int i=0;i<19;i++)
            {
                float a=i*2*Mathf.PI/19;
                float x=Mathf.Cos(a), z=Mathf.Sin(a);
                Vector3 start=P(.069f*x,.331f,.148f+.061f*z);
                Vector3 end=P(.104f*x,.228f+.018f*Mathf.Sin(i*3.14f/2),.115f+.085f*z);
                Spike(start,end,.031f,crown,throat);
            }
            if (gold)
            {
                for (int i=-3;i<=3;i++)
                {
                    float t=i/3f;
                    Vector3 a=P(.053f*t,.428f,.169f);
                    Vector3 b=P(.179f*t,.605f-.147f*t*t,-.093f+.051f*t*t);
                    Feather(a,b,.026f,quill,0xFB7E43,0xFEFC99,true);
                }
            }
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 brow=P(.057f*s,.408f,.217f);
                Spike(brow-P(s*.032f,0,-.034f),brow+P(.049f*s,.009f,-.069f),.024f,crown,crown);
                Spike(brow+P(.017f*s,0,-.028f),brow+P(-.043f*s,-.016f,.049f),.02f,crown,throat);
                if (small || gold)
                    Spike(P(s*.071f,.37f,.217f),P(s*.081f,.284f,.18f),.021f,quill,mantle);
            }
            EyePair(P(.061f,.384f,.226f),.017f,gold?0xFFD568:small?0x674325:0xE6BA4E,.57f);
            Sweep(12,S(.354f,.225f,.039f,.032f,beak),S(.363f,.268f,.033f,.029f,beak),
                    S(.355f,.302f,.023f,.022f,beak),
                    S(.336f,.32f,.014f,.015f,small?Dark:beak),
                    S(.312f,.316f,0,0,small?Dark:0xA15E23));
            Oval(P(0,.331f,.267f),.03f,.014f,.047f,0xA56D2B,beak,n:10);
            for(int s=-1;s<=1;s+=2)
                Oval(P(s*.029f,.374f,.277f),.005f,.004f,.009f,0x603B26,n:6);
        }

        void RaptorWing(int s,bool gold,int mantle,int chest,int quill)
        {
            Joint arm=s<0?LeftArm:RightArm;
            Vector3 shoulder=P(s*.086f,.314f,.076f), wrist=P(s*.568f,.33f,.097f);
            joint=Spine;
            // The scapulars stay tucked against the flanks during glides.
            Oval(P(.116f*s,.256f,-.049f),.046f,.105f,.219f,mantle,quill,n:12,tilt:-12);
            for(int j=0;j<8;j++)
            {
                float t=j/7f;
                Spike(P(.132f*s,.321f-.126f*t,.036f),
                      P(s*(.146f-.035f*t),.274f-.093f*t,-.361f+.13f*t*t),
                      .029f,mantle,quill);
            }

            Attach(arm,shoulder);
            Sweep(12,Vector3.forward,Fur,
                new Ring(shoulder,.074f,.041f,mantle,chest),
                new Ring(P(s*.204f,.339f,.028f),.113f,.052f,mantle,chest),
                new Ring(P(s*.364f,.35f,.026f),.142f,.043f,mantle,chest),
                new Ring(wrist,.081f,.03f,mantle,chest),
                new Ring(wrist+P(s*.045f,0,0),0,0,mantle,chest));
            // Overlapping secondaries anchored to the ulna.
            for(int j=0;j<12;j++)
            {
                float t=j/11f;
                Vector3 a=P(s*(.117f+.449f*t),.33f+.018f*Mathf.Sin(t*3),.082f+.032f*t);
                Vector3 b=P(s*(.112f+.561f*t),.265f+t*.014f,-.301f-.057f*Mathf.Sin(t*2.6f));
                Feather(a,b,.042f,mantle,quill,gold?0xFF9B39:quill,gold);
                if (lowDetail) continue;
                Feather(a+P(0,.019f,0),Vector3.Lerp(a,b,.62f)+P(0,.034f,0),
                        .038f,chest,mantle,gold?0xEE5124:chest,false);
            }
            Attach(arm+1,wrist,arm);
            Sweep(10,Vector3.forward,Fur,
                new Ring(wrist-P(.047f*s,0,0),.068f,.024f,mantle,chest),
                new Ring(wrist,.084f,.031f,mantle,chest),
                new Ring(wrist+P(.157f*s,-.004f,-.01f),.071f,.025f,mantle,chest),
                new Ring(wrist+P(.306f*s,-.023f,-.024f),0,0,mantle,chest));
            for (int i=0;i<11;i++)
            {
                float t=i/10f;
                float spread=Mathf.Sin(t*1.95f);
                Vector3 a=wrist+P(s*(.113f*t-.017f),-.004f,.066f*t-.03f);
                Vector3 b=P(s*(.637f+.508f*spread),.272f+.085f*t*t,
                            -.339f+.49f*t*t-.042f*t);
                Feather(a,b,.043f,mantle,quill,gold?0xFFBA35:0x251D25,gold);
                if (lowDetail) continue;
                Feather(a+P(0,.016f,0),Vector3.Lerp(a,b,.49f)+P(0,.018f,0),
                        .032f,chest,mantle,gold?0xFF7741:chest,false);
            }
        }

        void Feather(Vector3 a, Vector3 b, float width, int baseTone, int color, int tip, bool lit)
        {
            Vector3 axis=Vector3.Cross(b-a,Vector3.up).normalized;
            Vector3 mid=(a+b)*.5f+P(0,.016f,0);
            Sweep(6,axis,Fur,
                new Ring(a,width*.47f,.007f,baseTone),
                new Ring(mid,width,.008f,color),
                new Ring(Vector3.Lerp(mid,b,.69f),width*.77f,.005f,color),
                new Ring(Vector3.Lerp(mid,b,.91f),width*.49f,.003f,tip),R(b,0,tip));
            // The shaft catches the light along each separate vane.
            if (lowDetail) return;
            Sweep(4,axis,lit?Glow:Fur,R(a+P(0,.006f,0),.0029f,baseTone),
                R(mid+P(0,.007f,0),.0024f,lit?0xFFC95C:baseTone),
                R(b,.0003f,tip));
        }
    }
}
