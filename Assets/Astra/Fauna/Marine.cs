using UnityEngine;
using static Astra.Anatomy.Joint;
using static UnityEngine.Mathf;

namespace Astra
{
    internal partial class Anatomy
    {
        const int Coral=0xA1241B, Pearl=0xFFE4B7, Wine=0x601723;
        const int Cobalt=0x084CB9, Ink=0x091938, Saffron=0xFFCA20;
        const int Midnight=0x081D44, Jade=0x0F747E, Aqua=0x36FFFF;

        void Marine(Species kind)
        {
            rig.fish=true;
            Attach(Spine,Vector3.zero);
            if (kind==Species.Moonray) Ray();
            else ReefFish(kind==Species.Lionfish);
        }

        // Every membrane is drawn after opaque anatomy. Root and edge values
        // allow thin spaces between the stronger spines to transmit more light.
        void Sail(int cols,int rows,System.Func<float,float,Vector3> sample,
                  System.Func<float,float,int> tint,System.Func<float,float,float> opacity)
        {
            for(int j=0;j<=rows;j++)
            for(int i=0;i<=cols;i++)
            {
                float s=i/(float)cols, t=j/(float)rows;
                Add(sample(s,t),Tint(tint(s,t)),opacity(s,t),s,t);
                if(i>0 && j>0) Patch(membranes,points.Count-1,cols+1);
            }
        }

        static void Patch(System.Collections.Generic.List<int> target,int end,int row)
        {
            target.Add(end-row-1); target.Add(end-row); target.Add(end-1);
            target.Add(end-1); target.Add(end-row); target.Add(end);
        }

        // Coordinates run from the caudal peduncle to the lips. The tang is
        // laterally compressed. The lionfish has a broad head and shorter back.
        static Vector3 FishPoint(float u,float a,bool lion)
        {
            float arc=Max(0,Sin(PI*u));
            float round=Pow(arc,lion?.68f:.76f);
            float taper=1-Pow(u,22);
            float width=(lion?.082f:.062f)*round*(.63f+u*.72f) + .013f*taper;
            float height=(lion?.119f:.154f)*round*(.62f+u*.74f) + .021f*taper;
            float y0=lion ? .014f*arc-.019f*u*u : .009f*arc-.029f*Pow(u,7);
            float z=Lerp(lion?-.225f:-.251f,lion?.228f:.273f,u);
            return P(Cos(a)*width, y0+Sin(a)*height, z);
        }

        static Color FishColor(float u,float y,bool lion)
        {
            if (lion)
            {
                // Interleave broad and narrow bars, swept back over the spine.
                float arc=6.18f*u-.288f*y+.212f*y*y+.067f*Sin(u*36+y*5);
                float f=Abs(Repeat(arc,1)-.5f);
                Color c=Color.Lerp(Tint(0xDA5432),Tint(Wine),Clamp01(.36f+y*.48f));
                c=Color.Lerp(c,Tint(Pearl),InverseLerp(.284f,.346f,f));
                float secondary=1-InverseLerp(.008f,.052f,Abs(f-.453f));
                c=Color.Lerp(c,Tint(Coral),secondary);
                c=Color.Lerp(c,Tint(0xF3824B),.51f*(1-InverseLerp(.001f,.024f,Abs(f-.171f))));
                float crest=Sin(12*y+4*Sin(u*41))*Cos(u*84+2*Cos(y*14));
                c=Color.Lerp(c,Tint(Wine),InverseLerp(.79f,.9f,crest)*.67f);
                return Color.Lerp(c,Tint(0xFFBC7F),.36f*InverseLerp(-.43f,-1,y));
            }
            Color blue=Color.Lerp(Tint(0x66E0E6),Tint(0x1233C6),Clamp01(.55f+y*.52f));
            float arch=.42f*Sin(PI*u)+.274f*InverseLerp(.51f,.79f,u);
            float band=1-InverseLerp(.12f,.182f,Abs(y-arch+.035f*Sin(17*u)));
            float lens=Pow((u-.44f)*4.4f,2)+Pow((y-.36f)*4.3f,2);
            float opening=1-InverseLerp(.45f,1.1f,lens);
            float lower=1-InverseLerp(.074f,.208f,Abs(y+.48f*Sin(u*PI*1.54f)));
            Color c1=Color.Lerp(blue,Tint(Ink),Max(lower*(1-InverseLerp(.24f,.56f,u)),band*(1-opening)));
            c1=Color.Lerp(c1,Tint(0x0ACFE4),opening*.8f);
            float contour=Abs(y-arch-.219f);
            c1=Color.Lerp(c1,Tint(0x47EBD7),.9f*(1-InverseLerp(.003f,.029f,contour)));
            float freckles=Sin(y*28+u*39)*Cos(u*98-y*6);
            c1=Color.Lerp(c1,Tint(0xAFEDE9),InverseLerp(.81f,.96f,freckles)*InverseLerp(.45f,.86f,u));
            c1=Color.Lerp(c1,Tint(Saffron),1-InverseLerp(.026f,.143f,u+Abs(y)*.096f));
            return Color.Lerp(c1,Tint(0x061D53),InverseLerp(.87f,.995f,y));
        }

        // A shared, mipmapped pigment atlas preserves the fine stripes at nose
        // distance and keeps them stable on the low-resolution swimming mesh.
        internal static Texture2D Pigment(bool lion)
        {
            const int w=320,h=160;
            var atlas=new Texture2D(w,h,TextureFormat.RGBA32,true,false)
            {
                name=lion?"Coral bars":"Surgeonfish mantle",
                filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
            };
            var pixels=new Color32[w*h];
            for(int j=0;j<h;j++)
            {
                float y=Sin(((j+.5f)/h-.25f)*2*PI);
                for(int i=0;i<w;i++) pixels[i+j*w]=FishColor((i+.5f)/w,y,lion);
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(true,true);
            return atlas;
        }

        void ReefFish(bool lion)
        {
            float baseZ=lion?-.225f:-.251f;
            rig.eye=lion ? P(0,.061f,.19f) : P(0,.071f,.22f);
            Attach(Tail,P(0,0,-.021f));
            Attach(TailEnd,P(0,0,baseZ+.016f),Tail);
            Attach(Head,P(0,.011f,.104f));
            joint=Spine;
            int along=lowDetail?16:39;
            int around=lowDetail?10:26;
            for (int i=0;i<=along;i++)
            for (int j=0;j<=around;j++)
            {
                float u=i/(float)along, v=j/(float)around;
                float angle=(v-.25f)*2*PI;
                Vector3 p=FishPoint(u,angle,lion);
                Add(p,FishColor(u,Sin(angle),lion),.30f,u*5,v*8);
                weights[weights.Count-1]=Pair(Spine,Tail,InverseLerp(-.018f,baseZ+.024f,p.z));
                if(i>0 && j>0) Patch(triangles,points.Count-1,around+1);
            }
            joint=Head;
            int lip=lion?0xB14628:0x3078B4;
            float end=lion?.214f:.258f;
            float y=lion?-.022f:-.025f;
            Oval(P(0,y,end),.024f,.007f,.021f,Dark,n:12);
            Oval(P(0,y+.008f,end),.026f,.007f,.022f,lip,n:12);
            Oval(P(0,y-.007f,end-.002f),.024f,.006f,.024f,lip,Ivory,12);
            Vector3 eye=lion?P(.054f,.061f,.157f):P(.043f,.071f,.183f);
            EyePair(eye,lion?.025f:.019f,lion?0xE7A455:0xFFB52B,.82f);
            for (int s=-1;s<=1;s+=2)
            {
                joint=Head;
                Vector3 brow=P(eye.x*s,eye.y,eye.z);
                if (lion)
                {
                    // Forked supraocular cirri and red cheek streamers.
                    Vector3 tip=brow+P(.023f*s,.127f,-.026f);
                    Sweep(7,R(brow,.014f,Wine),R(brow+P(.012f*s,.043f,-.002f),.011f,Coral),
                        R(brow+P(.013f*s,.079f,.009f),.008f,Pearl),R(tip,0,Wine));
                    Spike(brow+P(.014f*s,.068f,.006f),tip+P(.017f*s,-.018f,.042f),.006f,Coral,Wine);
                    Spike(P(s*.049f,-.022f,.173f),P(s*.069f,-.112f,.216f),.009f,Wine,Pearl);
                }
                else
                {
                    Spike(brow+P(0,.015f,-.006f),brow+P(s*.018f,.026f,-.084f),.008f,0x35C5F1,Ink);
                    Oval(P(s*.041f,.019f,.222f),.004f,.004f,.006f,Ink,n:6);
                }
                if (!lowDetail) GillPlate(s,lion);
                Pectoral(s,lion);
            }
            FinCrown(lion);
            Caudal(lion,baseZ);
        }

        void GillPlate(int side,bool lion)
        {
            Attach(side<0?LeftEar:RightEar,P(side*(lion?.071f:.057f),0,.142f));
            const int cols=9,rows=16;
            for(int j=0;j<=rows;j++)
            for(int i=0;i<=cols;i++)
            {
                float a=Lerp(-.912f,.58f,j/(float)rows);
                float f=i/(float)cols;
                float lobe=Sin(PI*j/rows);
                float u=.802f-.152f*lobe*f;
                Vector3 p=FishPoint(u,a,lion);
                p.x=side*(p.x-.0015f+.008f*f*lobe);
                Color hue=FishColor(u,Sin(a),lion);
                if (i==cols) hue=Tint(lion?Wine:Ink);
                else if (i==cols-1) hue=Tint(lion?Pearl:0x33C3EB);
                Add(p,hue,i>=cols-1?.39f:.30f,u*5,(.25f+a/(2*PI))*8);
                weights[weights.Count-1]=Pair(Spine,joint,lobe*f);
                if(i>0 && j>0)
                {
                    int end=points.Count-1;
                    if(side>0) Patch(triangles,end,cols+1);
                    else
                    {
                        int r=cols+1;
                        triangles.Add(end-r-1); triangles.Add(end-1); triangles.Add(end-r);
                        triangles.Add(end-1); triangles.Add(end); triangles.Add(end-r);
                    }
                }
            }
        }

        void Pectoral(int s,bool lion)
        {
            Vector3 start=P(s*(lion?.082f:.066f),-.009f,lion?.073f:.108f);
            Attach(s<0?LeftArm:RightArm,start);
            int rays=lion?13:9;
            int rows=lowDetail?4:lion?22:9;
            Vector3 Point(float a,float t)
            {
                float turn=Lerp(-.92f,.73f,a);
                float span=lion?.279f:.169f;
                float scallop=1-.086f*Pow(t,4)*Abs(Sin(PI*a*rays));
                float l=span*t*scallop;
                return start+P(s*l*(lion?.78f:.61f)+s*.024f*Sin(PI*t),
                    l*Sin(turn)*(lion?.77f:.51f)+.008f*(a-.5f),
                    -l*Cos(turn)*(lion?.72f:.87f));
            }
            int Pigment(float a,float t)
            {
                if (!lion) return t>.91f?Ink:t>.66f?Saffron:t>.35f?0x44DCEC:Cobalt;
                float spot=Sin(2*PI*(a*6.2f+.24f*Sin(t*13)))*Cos(t*27);
                return spot>.43f ? Wine : t>.92f?Coral:t<.28f?Wine:t<.45f?Coral:Pearl;
            }
            Sail(lowDetail?rays:rays*3,rows,Point,Pigment,(a,t)=>lion ?
                (Pigment(a,t)==Wine?.87f:.39f+.26f*(1-t)) : .72f+.2f*t);
            if (lowDetail) return;
            for(int k=0;k<=rays;k++)
            {
                float a=k/(float)rays;
                int root=lion?Wine:Ink, c=lion?Coral:0x42B9EC;
                Sweep(5,Vector3.up,Polished,
                    R(Point(a,0),.0037f,root),R(Point(a,.22f),.003f,c),
                    R(Point(a,.52f),.0025f,lion?Pearl:c),
                    R(Point(a,.77f),.0019f,lion?Wine:Saffron),
                    R(Point(a,lion?1.098f:1.017f),.00045f,lion?Coral:Ink));
            }
        }

        void FinCrown(bool lion)
        {
            for(int s=-1;s<=1;s+=2)
            {
                int first=points.Count;
                bool dorsal=s>0;
                Attach(dorsal ? LeftThigh:RightThigh,P(0,s*.114f,.011f));
                int rays=lion&&dorsal?13:15;
                Vector3 Point(float a,float t)
                {
                    float u=Lerp(.1f,dorsal?.821f:.63f,a);
                    Vector3 root=FishPoint(u,s*PI*.5f,lion);
                    root.y-=s*.01f;
                    float flare=lion && dorsal ?
                        .062f+.082f*Sin(a*2.61f)+.025f*a :
                        .024f+.061f*Pow(1-a,1.43f)+.018f*Sin(a*PI);
                    float notch=Abs(Sin(a*PI*rays));
                    float r=t*(1-(lion?.37f:.085f)*notch*t*t);
                    return root+P(.009f*Sin(a*4)*r,s*flare*r,r*(-.106f+.094f*a));
                }
                int ColorAt(float a,float t)
                {
                    if(!lion) return t>.93f?Saffron:t>.76f?0x57CDE6:t>.53f?Cobalt:Ink;
                    return Repeat(a*5+t,1)<.44f ? Coral:Pearl;
                }
                Sail(lowDetail?rays:rays*2,lowDetail?3:8,Point,ColorAt,(a,t)=>lion?.56f:.92f);
                if(!lowDetail || (lion && dorsal))
                for(int j=0;j<=rays;j++)
                {
                    float a=j/(float)rays;
                    float radius=lion?.0055f:.0022f;
                    Sweep(5,R(Point(a,0),radius,lion?Wine:Ink),
                        R(Point(a,.42f),radius*.9f,lion?Pearl:Cobalt),
                        R(Point(a,.73f),radius*.76f,lion?Coral:Cobalt),
                        R(Point(a,lion?1.21f:1),.0002f,lion?Pearl:Saffron));
                }
                for(int i=first;i<points.Count;i++)
                    weights[i]=Pair(joint,Tail,InverseLerp(-.018f,lion?-.201f:-.227f,points[i].z));
            }
        }

        void Caudal(bool lion,float root)
        {
            joint=TailEnd;
            const int spokes=15;
            Vector3 Point(float a,float t)
            {
                float y=2*a-1;
                float length=lion?.177f-.053f*y*y:.106f+.061f*y*y;
                return P(.005f*Sin(y*5)*t,y*Lerp(.022f,lion?.112f:.139f,t),
                    root+.009f-t*length+.007f*Abs(Sin(a*PI*spokes))*t);
            }
            int Shade(float a,float t)
            {
                if (!lion) return t>.865f||a<.061f||a>.939f ? Ink:t<.25f ? 0xE88A15:Saffron;
                if(t>.91f) return Coral;
                return Cos(a*38+Sin(t*8))*Sin(t*22)>.31f ? Wine:Pearl;
            }
            Sail(lowDetail?10:32,lowDetail?5:17,Point,Shade,(a,t)=>lion?.67f:.96f);
            if (lowDetail) return;
            for(int i=0;i<=spokes;i++)
            {
                float a=i/(float)spokes;
                Spike(Point(a,.03f),Point(a,1.02f),.0023f,lion?Wine:0xF9AA19,lion?Coral:Ink);
            }
        }
    }
}
