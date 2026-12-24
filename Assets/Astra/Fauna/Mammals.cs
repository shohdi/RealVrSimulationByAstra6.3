using UnityEngine;
using static Astra.Anatomy.Joint;

namespace Astra
{
    internal partial class Anatomy
    {
        void Mammal(Species species)
        {
            bool lion = species == Species.Lion;
            bool deer = species == Species.Stag;
            bool wolf = species == Species.Wolf;
            bool moon = species == Species.Moonrunner;
            rig.size = wolf ? .76f : moon ? 1.18f : 1;
            int coat = lion ? 0xD59A55 : deer ? 0xA86233 : wolf ? 0x968F86 : 0x245773;
            int spine = lion ? 0xB37540 : deer ? 0x613322 : wolf ? 0x332F32 : 0x12233A;
            int cream = lion ? 0xF3D39A : deer ? 0xEABF87 : wolf ? 0xE8E1D1 : 0x86C8BF;
            int mane = lion ? 0x6C331D : deer ? 0x6F432C : wolf ? 0x575559 : 0x122840;
            float y = deer ? 1.005f : wolf ? .84f : .81f;
            float w = deer ? .80f : wolf ? .89f : 1;
            float head = deer ? 1.56f : wolf ? 1.045f : 1.12f;
            float z = deer ? .84f : wolf ? .91f : .895f;
            rig.eye = P(0, head+.028f, z+.15f);
            Attach(Spine, P(0,y,0));
            Sweep(20,
                S(y, -.805f,0,0,spine),
                S(y+.015f,-.754f,.155f*w,.145f,coat,cream,spine),
                S(y,-.64f,.254f*w,.222f,coat,cream,spine),
                S(y,-.45f,.261f*w,.243f,coat,cream,spine),
                S(y+.005f,-.2f,.228f*w,.22f,coat,cream,spine),
                S(y-.025f,.08f,.259f*w,.268f,coat,cream,spine),
                S(y-.045f,.29f,.282f*w,.307f,coat,cream,spine),
                S(y-.03f,.43f,.278f*w,.32f,coat,cream,spine),
                S(y-.015f,.59f,.231f*w,.28f,coat,cream,spine),
                S(y+.025f,.696f,.14f*w,.208f,coat,cream,spine),
                S(y+.046f,.731f,0,0,cream));

            float neck = deer ? .15f : .206f;
            Sweep(16,
                S(y-.10f,.38f,.04f,.05f,mane),
                S(y+.02f,.47f,.23f*w,.281f,mane,cream),
                S(Mathf.Lerp(y,head,.52f),Mathf.Lerp(.47f,z,.45f),neck,.209f,mane,cream),
                S(head-.04f,z-.085f,neck*.8f,neck*.89f,coat,cream),
                S(head,z+.025f,0,0,coat));
            if (wolf || deer)
            {
                for (int side=-1; side<=1; side+=2)
                for (int i=0; i<9; i++)
                {
                    float t = i / 9f;
                    Vector3 root = P(side*(.165f-.054f*t), Mathf.Lerp(y+.06f,head,t), Mathf.Lerp(.43f,z-.14f,t));
                    Spike(root, root+P(.046f*side,-.139f,-.141f),.086f-t*.042f,mane,spine);
                }
            }
            for (int side=-1; side<=1; side+=2)
            {
                Legs(side, y, w, coat, cream, species);
                joint=Spine;
                if (deer)
                {
                    for (int i=0; i<12; i++)
                    {
                        float r = (i%4==0?.019f:.011f);
                        float dz=-.389f+.052f*i;
                        float dh=.079f+.035f*Mathf.Sin(i*2.2f);
                        float dx=(.182f+Mathf.Abs(dz+.2f)*.067f)*Mathf.Sqrt(1-dh*dh/.058f);
                        Oval(P(side*dx, y+dh,dz),.011f,r,r*1.24f,0xF1D4A2,n:6);
                    }
                }
                if (moon)
                {
                    const int shine = 0x58FEE2;
                    for (int i=0; i<8; i++)
                    {
                        float t = -.416f + .112f*i;
                        float width=.226f+Mathf.Abs(t+.2f)*.115f;
                        Sweep(6,Vector3.forward, Glow,
                            R(P(side*.048f,y+.233f,t),.004f,shine),
                            R(P(side*.167f,y+.177f,t+.07f),.015f,shine),
                            R(P(side*width,y+.088f,t+.085f),.009f,shine),
                            R(P(side*(width+.005f),y+.022f,t+.046f),0,shine));
                    }
                    for (int i=0; i<5; i++)
                    {
                        Vector3 basePoint = P(.08f*side,y+.185f,.56f-i*.166f);
                        Spike(basePoint,basePoint+P(.07f*side,.19f-i*.026f,-.221f),.053f,spine,0x64DBBE);
                    }
                }
            }
            TailShape(y,coat,spine,mane,species);

            Attach(Head,P(0,head-.05f,z-.085f));
            if (lion) { LionFace(head,z); return; }
            // Skull, cheeks and upper lip are continuous across the nose bridge.
            float faceWidth = deer ? .124f : wolf ? .163f : .183f;
            float muzzle = deer ? .309f : wolf ? .325f : .234f;
            float jaw = deer ? .148f : wolf ? .13f : .105f;
            float end = z + muzzle;
            float ny = head - jaw*.57f;
            Sweep(20,
                S(head,z-.197f,0,0,mane),
                S(head,z-.141f,faceWidth*.81f,.147f,mane,cream),
                S(head,z-.046f,faceWidth,.191f,coat,cream),
                S(head-.008f,z+.05f,faceWidth*.97f,.17f,coat,cream),
                S(head-.03f,z+.124f,faceWidth*.75f,.124f,coat,cream),
                S(ny+.004f,end-.061f,faceWidth*.532f,.076f,coat,cream),
                S(ny-.009f,end,.056f,.055f,coat,cream),
                S(ny-.03f,end+.019f,0,0,cream));
            if (wolf || moon)
            {
                for (int side=-1;side<=1;side+=2)
                for (int i=0;i<6;i++)
                    Spike(P(.111f*side,head+.037f-.03f*i,z+.02f),
                          P(side*(.223f-.007f*i),head-.045f-i*.031f,z-.096f),.05f,i<2?mane:cream,cream);
            }
            int line = moon ? 0x42FAE3 : 0x271918;
            Oval(P(0,ny-.077f,end-.107f),faceWidth*.572f,.054f,.129f,cream,n:12,tilt:10);
            Oval(P(0,ny-.063f,end-.066f),faceWidth*.566f,.017f,.103f,Dark,n:10,tilt:8);
            float fx=faceWidth*(deer?.84f:.51f);
            float fz=z+(deer?.089f:wolf?.157f:.142f);
            for (int side=-1;side<=1;side+=2)
            {
                Vector3 eye = P(side*fx,head+.026f,fz);
                Oval(eye+P(-.005f*side,.033f,-.03f),.051f,.028f,.047f,moon?0x356889:coat,n:10);
                Spike(eye+P(.016f*side,.009f,0),eye+P(.073f*side,.046f,-.062f),.018f,line,line,moon?Glow:Fur);
                Spike(eye+P(-.011f*side,-.008f,.006f),eye+P(-.024f*side,-.067f,.026f),.01f,Dark,mane);
                if (!deer)
                {
                    Oval(P(side*.049f,ny-.035f,end-.03f),.061f,.049f,.067f,cream,Ivory,12);
                    for (int i=0;i<4;i++)
                    {
                        Vector3 root = P(.082f*side,ny-.027f-.009f*i,end+.01f-.003f*i);
                        Oval(root,.006f,.005f,.006f,mane,n:6);
                        if (moon)
                            Spike(root,root+P(side*(.127f+i*.008f),-.019f*i,.058f-.038f*i),.0016f,cream,Ivory);
                    }
                }
                Vector3 ear = P(side*faceWidth*.76f,head+.105f,z-.05f);
                Attach(side<0?LeftEar:RightEar,ear,Head);
                {
                    Vector3 tip = ear+P(side*(deer?.179f:.069f),deer?.105f:.197f,-.066f);
                    Sweep(10,Vector3.forward,Fur,R(ear-P(0,.047f,0),.042f,coat),
                          new Ring(ear+P(.016f*side,.025f,0),.039f,.073f,spine),
                          new Ring(Vector3.Lerp(ear,tip,.52f),.019f,.054f,coat),R(tip,0,spine));
                    Spike(ear+P(.02f*side,.033f,.018f),Vector3.Lerp(ear,tip,.93f)+P(0,0,.011f),.034f,
                          moon?0x42FFCE:0xB97E74,cream,moon?Glow:Fur);
                }
                joint=Head;
                if (deer) Antler(ear+P(-side*.036f,.014f,.024f),side);
                if (moon)
                {
                    Vector3 a=P(side*.084f,head+.151f,z+.029f);
                    Sweep(9,Vector3.right,Polished,R(a,.057f,0x7C9BAB),
                        R(a+P(side*.055f,.095f,-.033f),.046f,0x274961),
                        R(a+P(side*.081f,.143f,-.165f),.024f,0x90BDB2),
                        R(a+P(side*.091f,.153f,-.306f),0,0xB7FFE8));
                    for (int i=0;i<4;i++)
                        Spike(a+P(.037f*side,-i*.044f,-.081f),
                              a+P(.177f*side,-i*.064f+.025f,-.233f),
                              .034f,0x144A58,0x73FFDC);
                }
            }
            EyePair(P(fx,head+.026f,fz),
                    deer?.028f:.029f,moon?0x41FFF6:wolf?0xD69940:deer?0x85401D:0xCC852E,deer?.77f:.38f,moon);
            Oval(P(0,ny+.002f,end+.021f),deer?.057f:.063f,.034f,.036f,Dark,n:12,surface:Polished);
            for (int side=-1;side<=1;side+=2)
                Oval(P(.031f*side,ny+.002f,end+.049f),.013f,.009f,.007f,0x0D0909,n:8);
        }

        void Antler(Vector3 a, int s)
        {
            Vector3 b=a+P(.113f*s,.202f,-.069f), c=b+P(.144f*s,.136f,-.134f);
            Vector3 d=c+P(.068f*s,.151f,-.117f), e=d+P(-.082f*s,.112f,-.118f);
            const int baseTone=0x71523B, tip=0xF2DAB9;
            Sweep(9,R(a,.034f,baseTone),R(b,.026f,baseTone),R(c,.022f,0xA88357),R(d,.016f,0xC4A67C),R(e,0,tip));
            Spike(Vector3.Lerp(a,b,.57f),a+P(s*.11f,.244f,.149f),.018f,baseTone,tip);
            Spike(b,b+P(-s*.043f,.233f,.076f),.022f,baseTone,tip);
            Spike(c,c+P(s*.04f,.197f,.087f),.019f,0xA88357,tip);
            Spike(d,d+P(.101f*s,.119f,.019f),.014f,0xBBA078,tip);
        }

        void TailShape(float y,int coat,int spine,int mane,Species species)
        {
            bool wolf=species==Species.Wolf, moon=species==Species.Moonrunner;
            Vector3 start=P(0,y+.08f,-.69f);
            Attach(Tail,start);
            if (species==Species.Stag)
            {
                Sweep(9,R(start,.059f,spine),R(start+P(0,-.063f,-.11f),.06f,Ivory),R(start+P(0,-.202f,-.132f),0,Ivory));
                return;
            }
            Vector3 mid=start+P(0,wolf?-.208f:-.352f,wolf?-.285f:-.168f);
            Sweep(10,R(start,.068f,spine),R(start+P(0,-.055f,-.127f),wolf?.092f:.048f,coat),
                  R(mid,wolf?.105f:.034f,coat),R(mid+P(0,-.05f,-.009f),0,coat));
            Attach(TailEnd,mid,Tail);
            if (wolf)
            {
                Sweep(12,R(mid+P(0,.06f,.057f),.07f,coat),R(mid,.105f,coat),
                    R(mid+P(0,-.161f,-.138f),.094f,spine),R(mid+P(0,-.267f,-.215f),.067f,0xE9DBCB),
                    R(mid+P(0,-.286f,-.35f),0,Ivory));
                return;
            }
            for (int side=moon?-1:1;side<=1;side+=2)
            {
                float x = moon ? side*.16f : 0;
                Vector3 tip=mid+P(x,-.299f,-.224f);
                Sweep(9,R(mid+P(0,.024f,.005f),.031f,coat),R(mid+P(x*.33f,-.18f,-.026f),.029f,coat),
                      R(mid+P(x*.61f,-.276f,-.103f),.024f,coat),R(tip,.021f,mane));
                Spike(tip,tip+P(x*.5f,.095f,-.136f),.049f,mane,moon?0x63FFDC:spine,moon?Glow:Fur);
            }
        }
    }
}
