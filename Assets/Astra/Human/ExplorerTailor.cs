using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Joint=Astra.ExplorerBody.Joint;

namespace Astra
{
    // The whole outfit shares one draw. Bind-space sections follow the cut of
    // the cloth, with two-bone blending through the knees, elbows and wrists.
    internal sealed class ExplorerTailor
    {
        const int Canvas=0x988566, Olive=0x787044, Hem=0x51452E, Gold=0xBE9558;
        const int Leather=0x69442D, Dark=0x34271F, Boot=0x835234, Sole=0x282726;
        const int Pants=0x555A48, Panel=0x404638, Seam=0x75755E;
        const int Skin=0xB87955, Palm=0xD29970, JointShade=0x975F44;
        const float Cloth=.04f, Hide=.32f, Flesh=.56f, Metal=.98f;
        static readonly Vector3 Up=Vector3.up, Right=Vector3.right, Front=Vector3.forward;
        readonly List<Vector3> p=new(7200);
        readonly List<Color32> dye=new(7200);
        readonly List<Vector2> grain=new(7200);
        readonly List<BoneWeight> bone=new(7200);
        readonly List<int> tri=new(28000);
        int joint;
        static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);
        static Color Tone(int value) => new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,255);

        public static Texture2D Textile()
        {
            // Fine diagonal cotton weave and a separate speckled hide grain.
            const int width=128;
            var pixels=new Color32[width*width];
            uint seed=41631;
            for(int y=0;y<width;y++)
            for(int x=0;x<width;x++)
            {
                seed=unchecked(1664525u*seed+1013904223u);
                float twist=Sin(PI*(x+y)*.5f)*.17f+.045f*Sin(PI*(x*2-y)*.125f);
                float grain=(seed>>24)/255f;
                float spot=grain*.47f+.31f+.12f*Sin((x+y*3)*PI*.0625f);
                pixels[x+width*y]=new Color(.49f+twist+.23f*(grain-.5f),spot,grain,1);
            }
            var texture=new Texture2D(width,width,TextureFormat.RGBA32,true,true) {
                name="Field cotton", wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        internal Mesh Build()
        {
            Clothes();
            for(int side=-1;side<=1;side+=2)
            {
                int id=side<0?(int)Joint.LeftSleeve:(int)Joint.RightSleeve;
                Leg(id+5,side);
                Shoe(id+7,side);
                Arm(id,side);
                Hand(id+2,side);
            }
            var bind=new Matrix4x4[(int)Joint.Count];
            for(int j=0;j<bind.Length;j++) bind[j]=Matrix4x4.Translate(-ExplorerBody.Rest(j));
            var mesh=new Mesh { name="Field expedition" };
            mesh.SetVertices(p);
            mesh.SetColors(dye);
            mesh.SetUVs(0,grain);
            mesh.SetTriangles(tri,0);
            mesh.bindposes=bind;
            mesh.boneWeights=bone.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }

        void Add(Vector3 point,Color c,float surface)
        {
            p.Add(point+ExplorerBody.Rest(joint));
            c.a=surface;
            dye.Add(c);
            grain.Add(new Vector2(point.x+point.z*.8f,point.y-point.z*.47f)*10);
            int first=joint;
            float blend=0;
            if (joint>=2)
            {
                int slot=(joint-2)%8;
                if(slot==0)
                {
                    if (point.y<-.46f)
                    {
                        first=joint+1;
                        blend=InverseLerp(-.549f,-.591f,point.y);
                    }
                    else blend=SmoothStep(0,1,InverseLerp(-.267f,-.357f,point.y));
                }
                if(slot==5) blend=SmoothStep(0,1,InverseLerp(-.383f,-.503f,point.y));
            }
            int second=blend>0?first+1:first;
            bone.Add(blend>.5f?
                new BoneWeight{boneIndex0=second,weight0=blend,boneIndex1=first,weight1=1-blend}:
                new BoneWeight{boneIndex0=first,weight0=1-blend,boneIndex1=second,weight1=blend});
        }

        void Quad(int a,int b,int c,int d)
        {
            tri.Add(a);tri.Add(b);tri.Add(c);
            tri.Add(a);tri.Add(c);tri.Add(d);
        }

        readonly struct Section
        {
            public readonly float y,x,z,w,d;
            public readonly Color tone;
            public Section(float y,float w,float d,int color,float z=0,float x=0)
            {
                this.y=y; this.w=w; this.d=d; tone=Tone(color); this.x=x; this.z=z;
            }
        }

        // Horizontal contours from top to bottom in local joint space.
        void Cut(int sides,float surface,params Section[] layers)
        {
            int prev=-1;
            bool pole=false;
            foreach(var layer in layers)
            {
                int current=p.Count;
                bool tip=layer.w==0 && layer.d==0;
                if(tip) Add(P(layer.x,layer.y,layer.z),layer.tone,surface);
                for(int k=0;k<sides;k++)
                {
                    float theta=k*2*PI/sides;
                    float variation=surface==Cloth?.014f*Sin(theta*5+layer.y*19):0;
                    float w=Cos(theta)*(1+variation),d=Sin(theta)*(1+variation);
                    float shadow=.87f+.11f*d+.027f*Cos(theta*4+layer.y*23);
                    if(!tip) Add(P(layer.x+w*layer.w,layer.y,layer.z+d*layer.d),layer.tone*shadow,surface);
                    if(prev<0) continue;
                    int next=(k+1)%sides;
                    if(tip)
                    {
                        tri.Add(prev+k); tri.Add(prev+next); tri.Add(current);
                    }
                    else if(pole)
                    {
                        tri.Add(prev); tri.Add(current+next); tri.Add(current+k);
                    }
                    else Quad(prev+k,prev+next,current+next,current+k);
                }
                prev=current;
                pole=tip;
            }
        }

        void Cord(Vector3 a,Vector3 b,float r,int color,float material=Cloth,int sides=6)
        {
            Vector3 axis=(b-a).normalized;
            Vector3 x=Vector3.Cross(axis,Abs(axis.y)>.87f?Front:Up).normalized;
            Vector3 y=Vector3.Cross(axis,x);
            Color c=Tone(color);
            int offset=p.Count;
            for(int i=0;i<sides;i++)
            {
                float angle=i*2*PI/sides;
                Vector3 radial=(x*Cos(angle)+y*Sin(angle))*r;
                Add(a+radial,c,material);
                Add(b+radial,c,material);
                int start=offset+2*i, next=offset+2*((i+1)%sides);
                Quad(start,next,next+1,start+1);
            }
            int end=p.Count;
            Add(b,c,material);
            for(int i=0;i<sides;i++)
            {
                tri.Add(end); tri.Add(offset+i*2+1); tri.Add(offset+((i+1)%sides)*2+1);
            }
        }

        // A beveled field pocket, strap or buckle. Each side is separately
        // shaded so the narrow hem catches light even from an oblique view.
        void Patch(Vector3 center,Vector3 across,Vector3 up,float depth,int color,float material=Cloth)
        {
            Vector3 normal=Vector3.Cross(across,up).normalized;
            var baseColor=Tone(color);
            int first=p.Count;
            for(int i=0;i<3;i++)
            {
                float size=i==0?1:i==1?.98f:.85f;
                Vector3 mid=center+normal*(i==0?0:i==1?depth*.76f:depth);
                Color tint=baseColor*(i==0?.48f:i==1?.81f:1);
                int curr=p.Count;
                for(int j=0;j<4;j++)
                {
                    Add(mid+size*((j==0||j==3?-1:1)*across+(j<2?-1:1)*up),tint,material);
                    int k=(j+1)%4;
                    if(i>0) Quad(curr-4+j,curr-4+k,curr+k,curr+j);
                }
            }
            Quad(first+8,first+9,first+10,first+11);
        }

        void Clothes()
        {
            joint=(int)Joint.Hips;
            Cut(18,Cloth,
                new(.123f,.119f,.084f,Panel),new(.086f,.158f,.11f,Pants),
                new(.027f,.18f,.135f,Pants),new(-.049f,.169f,.125f,Panel,-.004f),
                new(-.085f,.112f,.08f,Panel),new(-.097f,0,0,Panel));
            Cut(20,Hide,
                new(.111f,.151f,.117f,Dark),new(.109f,.16f,.125f,Leather),
                new(.103f,.165f,.129f,0x936644),new(.073f,.17f,.135f,Leather),
                new(.067f,.169f,.134f,Dark),new(.064f,.16f,.119f,Dark));
            Patch(P(0,.087f,.128f),Right*.042f,Up*.024f,.009f,Dark,Hide);
            Patch(P(0,.087f,.135f),Right*.033f,Up*.021f,.007f,Gold,Metal);
            Patch(P(0,.087f,.142f),Right*.026f,Up*.014f,.001f,Leather,Hide);
            Cord(P(-.03f,.087f,.145f),P(.011f,.087f,.145f),.0038f,Gold,Metal);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Patch(P(sign*.073f,.09f,.12f),P(.011f,0,-sign*.004f),Up*.034f,.007f,Pants);
                Patch(P(sign*.137f,.055f,.075f),P(.031f,0,-sign*.038f),Up*.043f,.023f,Leather,Hide);
                Patch(P(sign*.15f,.081f,.092f),P(.034f,0,-sign*.04f),Up*.018f,.009f,0x84573A,Hide);
            }
            joint=(int)Joint.Shirt;
            Cut(22,Cloth,
                new(.498f,0,0,Hem,-.035f),new(.478f,.123f,.088f,Hem,-.012f),
                new(.453f,.195f,.108f,Canvas),new(.411f,.215f,.131f,Olive),
                new(.36f,.195f,.144f,0x8D825D),new(.276f,.176f,.132f,Olive,.013f),
                new(.217f,.164f,.128f,0x766C4C,.023f),new(.179f,.161f,.128f,0x8D8057,.026f),
                new(.164f,.168f,.132f,Olive,.024f),new(.147f,.159f,.129f,Hem,.026f),
                new(.132f,.17f,.134f,0x8D8057,.03f),new(.114f,.158f,.118f,Hem,.032f),
                new(.087f,.148f,.102f,Hem,.04f));
            for(int s=-1;s<=1;s+=2)
            {
                Patch(P(s*.09f,.303f,.119f),P(.053f,0,-.019f*s),Up*.054f,.014f,Olive);
                Patch(P(s*.091f,.345f,.134f),P(.055f,0,-.018f*s),Up*.017f,.009f,Canvas);
                Cord(P(s*.091f,.339f,.139f),P(s*.092f,.339f,.146f),.006f,Gold,Metal,9);
                Patch(P(s*.15f,.376f,.091f),P(.022f,0,-s*.016f),P(s*.015f,.087f,-.034f),
                      .012f,Leather,Hide);
            }
            Patch(P(0,.268f,.145f),Right*.015f,P(0,.159f,-.013f),.011f,0x73694D);
            for(int i=0;i<5;i++)
            {
                Vector3 snap=P(0,.145f+i*.059f,.171f-i*.006f);
                Cord(snap-Front*.014f,snap,.0065f,Gold,Metal,9);
            }
        }

        void Leg(int id,int side)
        {
            joint=id;
            Cut(14,Cloth,
                new(.063f,.022f,.041f,Panel),new(.021f,.085f,.112f,Panel),
                new(-.059f,.099f,.119f,Pants),new(-.135f,.094f,.108f,0x686B56,.004f),
                new(-.191f,.085f,.101f,Pants,.01f),new(-.227f,.089f,.098f,Seam,.012f),
                new(-.25f,.085f,.086f,Panel,.009f),new(-.281f,.085f,.09f,Pants,.012f),
                new(-.35f,.074f,.081f,Pants,.005f),new(-.379f,.079f,.08f,Panel,.006f),
                new(-.401f,.076f,.087f,Seam,.007f),new(-.448f,.075f,.088f,0x5F614F,.013f),
                new(-.487f,.069f,.081f,Pants,.008f),new(-.505f,.068f,.076f,Panel),
                new(-.525f,.074f,.082f,0x686B56,-.005f),new(-.574f,.072f,.084f,Pants,-.011f),
                new(-.646f,.065f,.074f,Pants,-.016f),new(-.696f,.063f,.062f,Panel,-.01f),
                new(-.718f,.069f,.064f,Seam,-.006f),new(-.735f,.057f,.06f,Panel),
                new(-.764f,.063f,.064f,Pants),new(-.792f,.052f,.058f,Panel));
            Vector3 along=P(.032f,0,-side*.057f);
            Patch(P(.067f*side,-.219f,.047f),along,Up*.071f,.028f,Panel);
            Patch(P(.088f*side,-.172f,.06f),along,Up*.024f,.016f,Pants);
            Cord(P(.101f*side,-.18f,.068f),P(.108f*side,-.18f,.072f),.006f,Dark,Hide,8);
            Cord(P(.049f*side,-.11f,.092f),P(.085f*side,-.089f,.06f),.003f,Hem);
        }

        void Shoe(int id,int side)
        {
            joint=id;
            Cut(16,Hide,
                new(.023f,.067f,.141f,Dark,.068f),new(-.047f,.071f,.155f,Dark,.073f),
                new(-.055f,.074f,.159f,0x615444,.073f),new(-.067f,.074f,.16f,Sole,.073f),
                new(-.086f,.073f,.156f,Sole,.073f),new(-.092f,0,0,Sole,.073f));
            Cut(16,Hide,
                new(.144f,.045f,.052f,Dark),new(.137f,.068f,.077f,Dark),
                new(.12f,.071f,.082f,0x4E3425),new(.108f,.07f,.083f,Dark),
                new(.087f,.068f,.09f,Leather,.01f),new(.043f,.067f,.113f,Boot,.032f),
                new(.025f,.069f,.134f,0x955D38,.054f),new(.011f,.071f,.15f,Boot,.068f),
                new(-.013f,.073f,.155f,0x603C25,.069f),new(-.052f,.073f,.156f,Dark,.074f));
            // The protective rand curves up around the toe and heel.
            Cut(14,Hide,new(.016f,.044f,.039f,0x63422F,.167f),
                new(.011f,.052f,.053f,Leather,.166f),new(-.004f,.058f,.067f,Dark,.163f),
                new(-.048f,.061f,.074f,Sole,.158f));
            Patch(P(0,.063f,.121f),Right*.032f,P(0,.053f,-.053f),.011f,Dark,Hide);
            for(int i=0;i<4;i++)
            {
                float y=.105f-i*.021f, z=.086f+i*.021f;
                for(int s=-1;s<=1;s+=2)
                {
                    var eye=P(s*.034f,y,z);
                    Cord(eye-P(0,.006f,.012f),eye,.0063f,Gold,Metal,8);
                    Cord(eye,P(-s*.034f,y-.017f,z+.02f),.0038f,0xC29961,Cloth);
                }
            }
            for(int j=0;j<5;j++)
                Patch(P(side*.063f,-.072f,.015f+j*.028f),Front*(-side*.008f),Up*.012f,.01f,Sole,Hide);
        }

        void Arm(int id,int s)
        {
            joint=id;
            // Rounded sleeve cap with a folded edge just above the elbow.
            Cut(14,Cloth,
                new(.069f,0,0,Hem),new(.057f,.053f,.061f,Canvas),
                new(.027f,.082f,.081f,Olive),new(-.036f,.09f,.086f,0x847B55),
                new(-.09f,.082f,.08f,Olive),new(-.118f,.075f,.077f,Hem),
                new(-.136f,.084f,.083f,Canvas),new(-.162f,.074f,.076f,Olive),
                new(-.183f,.071f,.072f,Hem),new(-.189f,.08f,.081f,0xABA080),
                new(-.207f,.082f,.081f,Canvas),new(-.214f,.074f,.074f,Hem),
                new(-.217f,.08f,.079f,Canvas),new(-.237f,.075f,.075f,0x8A7C5E),
                new(-.244f,.058f,.058f,Hem));
            Patch(P(.074f*s,-.173f,.018f),P(.004f,0,-s*.019f),Up*.044f,.01f,Olive);
            Cord(P(.079f*s,-.143f,.018f),P(.089f*s,-.143f,.018f),.0075f,Gold,Metal,9);
            Cut(14,Flesh,
                new(-.221f,.054f,.059f,JointShade),new(-.245f,.06f,.061f,0x875539,.004f),
                new(-.267f,.055f,.058f,Skin,.005f),new(-.299f,.048f,.055f,0xBA7F5C),
                new(-.314f,.047f,.052f,JointShade,-.003f),new(-.327f,.047f,.053f,Skin,-.003f),
                new(-.355f,.051f,.058f,0xC0845F),new(-.401f,.05f,.056f,Skin,.003f),
                new(-.453f,.041f,.049f,0xBF805A,.004f),new(-.499f,.033f,.042f,0xBD805A,.003f),
                new(-.535f,.029f,.036f,Skin),new(-.561f,.028f,.035f,0xC38560),
                new(-.574f,.026f,.034f,Skin),new(-.591f,.024f,.032f,Skin));
            if (s>0) return;
            // Compact mechanical compass on a double-stitched leather strap.
            Cut(14,Hide,new(-.491f,.036f,.044f,Dark,.003f),
                new(-.494f,.039f,.049f,Leather,.003f),new(-.499f,.039f,.048f,Gold,.003f),
                new(-.501f,.039f,.048f,Leather,.003f),new(-.522f,.036f,.044f,Leather,.003f),
                new(-.525f,.036f,.044f,Gold,.003f),new(-.528f,.036f,.044f,Dark,.003f));
            var center=P(0,-.51f,.047f);
            Cord(center-Front*.008f,center+Front*.006f,.025f,Dark,Hide,18);
            Cord(center+Front*.006f,center+Front*.01f,.023f,Gold,Metal,18);
            Cord(center+Front*.01f,center+Front*.011f,.019f,0x203637,Hide,18);
            for(int i=0;i<8;i++)
            {
                float a=i*PI*.25f;
                Vector3 dir=P(Cos(a),Sin(a),0);
                Cord(center+dir*.014f+Front*.012f,center+dir*.018f+Front*.012f,.00081f,0xF4E2BA,Metal,4);
            }
            Vector3 pointer=P(.27f,.96f,0)*.013f;
            Cord(center+Front*.013f,center+pointer+Front*.013f,.0019f,0xCA452D,Hide,5);
            Cord(center+Front*.013f,center-pointer+Front*.013f,.0019f,0xF3E6BC,Hide,5);
        }

        void Nail(Vector3 center,Vector3 across,Vector3 length)
        {
            Vector3 outwards=Vector3.Cross(across,length).normalized;
            int start=p.Count;
            Add(center+outwards*.0012f,Tone(0xD09B7B),Flesh);
            for(int k=0;k<10;k++)
            {
                float a=k*PI*.2f;
                Add(center+across*Cos(a)+length*Sin(a),Tone(0xC38A6C),Flesh);
                tri.Add(start); tri.Add(start+k+1); tri.Add(start+(k+1)%10+1);
            }
        }

        void Hand(int id,int s)
        {
            joint=id;
            Cut(12,Flesh,
                new(.017f,.023f,.031f,Skin),
                new(.002f,.027f,.033f,Skin),new(-.019f,.026f,.038f,0xC0835E,.001f),
                new(-.039f,.025f,.045f,Skin,.002f),new(-.065f,.022f,.049f,0xC98962,.002f),
                new(-.081f,.021f,.048f,Skin,.002f),new(-.096f,.016f,.042f,0xB37751,.003f),
                new(-.102f,0,0,JointShade));
            // Thenar eminence bridges the base of the thumb to the palm.
            Cut(9,Flesh,new(-.015f,.009f,.015f,Skin,.021f,-.014f*s),
                new(-.034f,.019f,.024f,Palm,.023f,-.016f*s),
                new(-.065f,.016f,.021f,Palm,.02f,-.018f*s),
                new(-.084f,.003f,.008f,Skin,.02f,-.01f*s));

            joint=id+1;
            for(int i=0;i<4;i++)
            {
                float length=i==0?.083f:i==1?.089f:i==2?.082f:.065f;
                float radius=i==0?.0114f:i==1?.0117f:i==2?.0108f:.0093f;
                float baseZ=.035f-i*.0227f;
                float tip=baseZ+(.0015f*(1-i));
                float curve=(.019f+i*.004f)*-s;
                Cut(8,Flesh,
                    new(.014f,radius*1.16f,radius,JointShade,baseZ),
                    new(.002f,radius*1.26f,radius,Skin,baseZ),
                    new(-.016f,radius,radius*.95f,0xC28764,baseZ,curve*.08f),
                    new(-length*.39f,radius*.93f,radius*.91f,JointShade,baseZ,curve*.16f),
                    new(-length*.45f,radius*1.04f,radius*.92f,0xC78C67,tip,curve*.2f),
                    new(-length*.64f,radius*.85f,radius*.86f,Skin,tip,curve*.43f),
                    new(-length*.7f,radius*.87f,radius*.84f,JointShade,tip,curve*.54f),
                    new(-length*.83f,radius*.81f,radius*.81f,0xCC8D6B,tip,curve*.75f),
                    new(-length*.92f,radius*.71f,radius*.69f,Palm,tip,curve*.9f),
                    new(-length,.001f,.001f,Skin,tip,curve));
                Nail(P(curve*.803f+s*radius*.76f,-length*.853f,tip),
                     -Front*(s*radius*.52f),P(-curve*.138f,.0061f,0));
            }
            joint=id+2;
            Cut(9,Flesh,
                new(.011f,.014f,.013f,Skin),new(.001f,.018f,.018f,Palm,.002f),
                new(-.018f,.016f,.017f,Skin,.012f,-s*.009f),
                new(-.034f,.014f,.015f,0xCC8C65,.022f,-s*.017f),
                new(-.046f,.013f,.013f,JointShade,.026f,-s*.024f),
                new(-.054f,.013f,.013f,0xBE7F5D,.028f,-s*.029f),
                new(-.066f,.011f,.012f,Palm,.029f,-s*.034f),
                new(-.074f,.002f,.002f,0xBD7D5A,.028f,-s*.038f));
            Nail(P(-s*.031f,-.06f,.0407f),Right*.0069f,P(s*.004f,.007f,-.0008f));
        }
    }
}

