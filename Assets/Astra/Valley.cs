using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

namespace Astra
{
    // All coordinates are metres. Terrain and locomotion share the exact same triangulation.
    public static class Valley
    {
        public const float Rim = 36;
        public const float Spur = -5;
        public const float Limit = 348;
        public static readonly Vector2[] Mouths = { new Vector2(14,100), new Vector2(-82,42) };
        static float[] xs, zs;
        static float[,] field;
        static Material surface, stone;
        static Transform root;

        public static float Step(float a, float b, float t) => SmoothStep(0,1,InverseLerp(a,b,t));
        public static float River(float z) => 14 + (Sin(z*.049f)*6 - Sin(z*.095f)*2 + Sin(z*.013f)*4) * (1-Step(20,65,z));
        public static float Width(float z) => 6.3f+1.2f*Cos(z*.1f) + Step(29,80,z)*32 + Step(-60,-115,z)*12;
        public static float Lip(float x) => 96 - .011f * Pow(Clamp(x-14,-45,45),2) + .46f*Sin(x*.71f)+.34f*Sin(1.27f*x);
        public static float Beach(float x) => -106 + 8*Sin(.09f*x)+12*Sin(x*.032f);
        public static float Trail(float z) => 1.6f*Sin(.17f*z) + 2.4f*Sin(.079f*z) - Step(16,70,z)*34;
        public static float RiverDistance(float x, float z) => Max(0, Abs(x-River(z))-Width(z));
        public static float Noise(float x, float z) => PerlinNoise(201.53f+x,313.13f+z);
        static float Peak(float x, float z, float r) => Max(0,1-Sqrt(x*x+z*z)/r);
        static float Ridge(float x,float z) => 1-Abs(2*Noise(x,z)-1);
        static float CoastBed(float x,float z,float shelf)
        {
            float shallow=Step(0,32,-shelf);
            float outer=Step(30,130,-shelf);
            float channel=1-Step(1,13,Abs(x+1.6f*Sin(z*.096f)));
            float bank=1.4f*Ridge(.073f*x,.048f*z)+2.2f*Noise(.036f*x,.045f*z);
            float floor=-.18f-8.7f*shallow-17*outer+(bank-1.42f)*shallow;
            floor+=shallow*(.14f*Sin(x*2.3f+.2f*z)+.25f*Sin(.85f*z+.5f*x)-1.2f*channel);
            float islands=Max(Peak(x-96,z+188,50)*31,Peak(x+131,z+218,63)*49);
            islands=Max(islands,Peak(x+68,z+184,31)*32);
            return floor+islands*(.65f+.53f*Ridge(.037f*x,.041f*z));
        }

        static float Natural(float x,float z)
        {
            float shelf = z-Beach(x);
            if(shelf < -16) return CoastBed(x,z,shelf);
            float n = Noise(x*.028f,z*.028f);
            float rough = .53f*Ridge(x*.009f,z*.011f)+.27f*Ridge(x*.025f,z*.019f)+.13f*Ridge(x*.053f,z*.047f)+.07f*Ridge(x*.11f,z*.094f);
            float hills = Step(14,94,Abs(x)) * (3 + 9*n + 7*Noise(.015f*x,.013f*z));
            float flanks = Step(68,211,Abs(x)) * Step(-106,35,z);
            float crags = Max(Peak(x+154,z-147,103)*89, Peak(x-162,z-114,114)*74);
            crags = Max(crags, Peak(x-135,z-191,100)*76);
            crags = Max(crags, Peak(x+63,z-258,132)*95);
            crags = Max(crags, Peak(x-33,z-308,117)*75);
            crags = Max(crags, Peak(x+115,z-87,63)*50);
            float outer = Step(258,391,Max(Abs(x),z));
            float mountains = (flanks*29 + crags + outer*(18+59*Ridge(.007f*x,.007f*z))) * (.20f+.93f*rough);
            float land = 1.8f + (n-.5f)*2.7f + .18f*Sin(z*.44f+x*.27f)+hills + mountains;
            land += .14f*(Noise(x*.38f,z*.38f)-.5f);
            float bank = Abs(x-River(z))-Width(z)+1.15f*(Noise(x*.24f,z*.24f)-.5f)+2.35f*(Noise(.056f*x,.062f*z)-.5f);
            float depth = -2.7f-Step(27,58,z)*3.5f-.6f*Noise(x*.1f,z*.121f);
            float river = Lerp(depth,land,Step(-6.7f,5.4f,bank));
            float basin = Lerp(-1.3f,land,Step(-7,18,shelf));
            float y = Min(river,basin);
            if(shelf<0)y=Lerp(y,CoastBed(x,z,shelf),Step(0,16,-shelf));
            float delta = z-Lip(x);
            float lakeShore = Max(Abs(x-14) - 39 + Step(114,198,z)*(30+14*(n-.5f)), z-220);
            float mesa = Rim - 2.3f + (3+land*.83f)*Step(-4,12,lakeShore);
            float cliff = Step(4,8,delta);
            float shelfBlend=1-Step(50,128,Abs(x-14));
            y = Lerp(y,Max(y,mesa),Lerp(Step(-28,26,delta),cliff,shelfBlend));
            // A dry shelf behind the spray, plus two steep, cuttable faces.
            if(Abs(x-14)<45 && delta<8)
                y = Lerp(y,.65f + .16f*Sin(x), Step(-4,2,delta)*(1-cliff)*(1-Step(37,45,Abs(x-14))));
            foreach(var m in Mouths)
            {
                float dx=Abs(x-m.x), dz=z-m.y;
                if(dx>20 || dz < -35 || dz>14) continue;
                float reach=m.x>0?Step(-14,-7,dz):Step(-35,-1,dz);
                float influence = (1-Step(8,20,dx))*reach*(1-Step(4,14,dz));
                float h = m.x>0 ? .74f : 6;
                float crown = m.x>0 ? Rim-2.3f : Max(29+rough*9,land);
                float f = Lerp(h,crown,Step(0,4,dz));
                if(m.x>0 && dz< -1)f+=.31f*(dz+1);
                y = Lerp(y,f,influence);
            }
            // A rocky spur splits the upper flow and overlooks the deep pool.
            // Shape the actual height field so the edge, map and feet agree.
            if(z>87 && z<126 && Abs(x-Spur)<13)
            {
                float across=Abs(x-Spur+.55f*Sin(z*.56f));
                float nose=91.4f+.16f*across*across+.53f*Sin(x*1.3f);
                float strength=Step(nose-1.7f,nose+.45f,z)*(1-Step(3.6f,8.5f,across))*(1-Step(109,125,z));
                float top=41+.22f*Sin(.5f*z+x*.12f)+.48f*(Noise(.4f*x,.36f*z)-.5f);
                y=Lerp(y,Max(y,top),strength);
            }
            return y;
        }

        static float[] Axis(int min,int max)
        {
            var a = new List<float>();
            for(int i=-768;i<=768;)
            {
                a.Add(i);
                i += i < -384 || i>=384 ? 16 : i<min || i>=max ? 4 : 1;
            }
            return a.ToArray();
        }

        static int Cell(float[] a, float x)
        {
            int i=Array.BinarySearch(a,x);
            return Clamp(i<0? ~i-1 : i,0,a.Length-2);
        }

        public static float Height(float x,float z)
        {
            int i=Cell(xs,x),j=Cell(zs,z);
            float u=InverseLerp(xs[i],xs[i+1],x);
            float v=InverseLerp(zs[j],zs[j+1],z);
            return u+v<=1 ?
                field[i,j]*(1-u-v)+field[i+1,j]*u+field[i,j+1]*v :
                field[i+1,j+1]*(u+v-1)+field[i,j+1]*(1-u)+field[i+1,j]*(1-v);
        }

        public static float Water(float x, float z) =>
            z>Max(Lip(x)+4,Abs(x-14)<8?100.5f:0) && z<=228 && Abs(x-14)<42 ? Rim : 0;

        public static bool Tree(float x,float z)
        {
            float y=Height(x,z);
            if(y<Water(x,z)+.88f || y>94 || (Abs(x)<5.45f && z>-6 && z<26))return false;
            if(Abs(Trail(z)-x)<2.9f && z<77 && z>-82) return false;
            if(Abs(x-14)<48 && z>Lip(x)-3 && z<112) return false;
            if(Abs(x+82)<9 && Abs(z-42)<14) return false;
            return Abs(y-Height(x+1,z))<.85f && Abs(y-Height(x,z+1))<.85f;
        }

        public static bool Meadow(float x,float z)
        {
            float y=Height(x,z);
            if(y<Water(x,z)+.46f || y>79 || (z>-82 && z<77 && Abs(x-Trail(z))<.78f))return false;
            if(Abs(x-14)<48 && z>Lip(x)-3 && z<112) return false;
            if(Abs(x+82)<8 && Abs(z-42)<8) return false;
            return Abs(y-Height(x+.7f,z))<.72f && Abs(y-Height(x,z+.7f))<.72f;
        }

        public static Material Mat(string name)
        {
            var s=Resources.Load<Shader>(name);
            if(!s) throw new InvalidOperationException("Missing shader " + name);
            return new Material(s){name=name};
        }

        public static MeshRenderer Draw(Transform parent,string name,Mesh mesh,Material mat,bool shadows=false)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;
            return r;
        }

        public static void Build(Transform parent)
        {
            root=parent;
            surface=Mat("Highlands");
            surface.SetTexture("_Grass",Resources.Load<Texture2D>("grass_ground"));
            surface.SetTexture("_Soil",Resources.Load<Texture2D>("forrest_ground_01"));
            surface.SetTexture("_Rock",Resources.Load<Texture2D>("rock_face"));
            surface.SetTexture("_Alpine",Resources.Load<Texture2D>("rocky_terrain_02"));
            surface.SetTexture("_Sand",Resources.Load<Texture2D>("coast_sand_01"));
            stone=new Material(surface);
            stone.SetFloat("_Stone",1);
            stone.SetTexture("_Alpine",Resources.Load<Texture2D>("aerial_grass_rock"));
            xs=Axis(-116,108);
            zs=Axis(-224,148);
            field=new float[xs.Length,zs.Length];
            for(int j=0;j<zs.Length;j++)
                for(int i=0;i<xs.Length;i++)
                    field[i,j]=Natural(xs[i],zs[j]);
            const int tile=60;
            for(int j=0;j<zs.Length-1;j+=tile)
                for(int i=0;i<xs.Length-1;i+=tile)
                    Land(i,j,Min(xs.Length-1,i+tile),Min(zs.Length-1,j+tile));
            Strata.Build(root,stone);
            Tides.Build(root);
            Reef.Grow(root,Height,(x,_)=>Beach(x));
        }

        static void Land(int startX,int startZ,int endX,int endZ)
        {
            var g=new Grid();
            var normals=new List<Vector3>();
            int row=endX-startX+1;
            for(int j=startZ;j<=endZ;j++)
                for(int i=startX;i<=endX;i++)
                {
                    float x=xs[i],z=zs[j],y=field[i,j];
                    float path=(1-Step(.62f,1.72f,Abs(x-Trail(z))))*Step(-85,-60,z)*(1-Step(57,74,z));
                    if(z>90 && z<112)path+=Step(91,94,z)*(1-Step(106,112,z))*
                        (1-Step(.58f,1.66f,Abs(x-Spur+.24f*Sin(z*.56f))));
                    float beach=1-Step(.3f,1.7f,y);
                    float paint=Noise(x*.079f,z*.079f);
                    g.Add(new Vector3(x,y,z),new Color(path,beach,paint,1));
                    int l=Max(0,i-1),r=Min(xs.Length-1,i+1),b=Max(0,j-1),t=Min(zs.Length-1,j+1);
                    normals.Add(new Vector3((field[l,j]-field[r,j])/(xs[r]-xs[l]),1,
                        (field[i,b]-field[i,t])/(zs[t]-zs[b])).normalized);
                    if(j==startZ || i==startX)continue;
                    bool gap=false;
                    foreach(var m in Mouths)
                        gap |= x>m.x-6 && x<=m.x+6 && z>m.y && z<=m.y+4;
                    if(!gap) g.Quad(g.Count-1-row-1,row);
                }
            var mesh=g.Make("Watershed",false);
            mesh.SetNormals(normals);
            Draw(root,"Highlands",mesh,surface,true);
        }
    }

    internal class Grid
    {
        public readonly List<Vector3> v=new List<Vector3>();
        public readonly List<int> t=new List<int>();
        readonly List<Color32> c=new List<Color32>();
        readonly List<Vector2> uv=new List<Vector2>();
        public int Count => v.Count;
        public void Add(Vector3 p,Color color,Vector2 coord=default)
        {
            v.Add(p); c.Add(color); uv.Add(coord);
        }
        public void Quad(int a,int row)
        {
            t.Add(a); t.Add(a+row); t.Add(a+1);
            t.Add(a+1); t.Add(a+row); t.Add(a+row+1);
        }
        public Mesh Make(string name,bool normals=true)
        {
            var m=new Mesh{name=name};
            if(Count>65534)m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0,uv); m.SetTriangles(t,0);
            if(normals)m.RecalculateNormals();
            return m;
        }
    }
}
