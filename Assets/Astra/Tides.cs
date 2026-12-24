using UnityEngine;
using static UnityEngine.Mathf;
using Random=UnityEngine.Random;

namespace Astra
{
    internal static class Tides
    {
        // A periodic, mipmapped noise field drives the water, spray and fine streaks.
        static Texture2D Flow()
        {
            const int n=256;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true) {name="Turbulence",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            Color32[] data=new Color32[n*n];
            float Tile(float x,float y,float r)
            {
                float u=x*r,v=y*r;
                return Lerp(Lerp(Valley.Noise(u,v),Valley.Noise(u-r,v),x),
                    Lerp(Valley.Noise(u,v-r),Valley.Noise(u-r,v-r),x),y);
            }
            for(int i=0;i<n*n;i++)
            {
                float u=(float)(i%n)/n,v=(float)(i/n)/n;
                float a=Tile(u,v,8),b=Tile(u,v,21),c=Tile(u,v,51);
                data[i]=new Color(a,b,c,.46f*a+.34f*b+.2f*c);
            }
            tex.SetPixels32(data); tex.Apply(true,true);
            return tex;
        }

        public static void Build(Transform parent)
        {
            var noise=Flow();
            var water=Valley.Mat("Tide");
            water.SetTexture("_Flow",noise);
            water.SetTexture("_Sky",Resources.Load<Texture2D>("Skydome"));
            var g=new Grid();
            void Lake(int width,int depth,System.Func<int,int,Vector3> sample)
            {
                for(int j=0;j<=depth;j++)
                for(int i=0;i<=width;i++)
                {
                    Vector3 p=sample(i,j);
                    float h=p.y-Valley.Height(p.x,p.z);
                    float turbulence=1-Valley.Step(1,17,Abs(p.z-Valley.Lip(p.x)+2));
                    g.Add(p,new Color(Clamp01((h+1)/5),turbulence,p.y>1?1:0));
                    if(i>0 && j>0)g.Quad(g.Count-width-3,width+1);
                }
            }
            Lake(224,118,(i,j)=>new Vector3(i*4-448,0,j*2-126));
            Lake(84,65,(i,j)=>{
                float x=i-28;
                float lip=Valley.Lip(x);
                return new Vector3(x,Valley.Rim,Lerp(lip+3f,228,j/65f));
            });
            Lake(64,20,(i,j)=>new Vector3(i*32-1024,0,Lerp(-1024,-126,j/20f)));
            Valley.Draw(parent,"Mare Lumen • delta & headwaters",g.Make("Rolling water"),water);
            g=new Grid();
            // A broad horseshoe, from the river above the precipice to the plunge pool.
            for(int j=0;j<=30;j++)
            for(int i=0;i<=176;i++)
            {
                float x=i*.46f-26.5f;
                float t=j/30f;
                float drop=Valley.Rim*t*t;
                float seed=Valley.Noise(x*.89f,145);
                float z=Valley.Lip(x)+3.15f-10.8f*t+(seed-.5f)*t*3.4f+
                    (Valley.Noise(x*.28f,15)-.5f)*4*t;
                g.Add(new Vector3(x,Valley.Rim+.025f-drop*1.06f,z),new Color(seed,1,1),new Vector2(x,t));
                if(i>0 && j>0)g.Quad(g.Count-179,177);
            }
            var sheet=Valley.Mat("Cataract");
            sheet.SetTexture("_Flow",noise);
            Valley.Draw(parent,"Vesper Falls",g.Make("Horseshoe curtain"),sheet);
            var mist=Valley.Mat("Spindrift");
            mist.SetTexture("_Flow",noise);
            g=new Grid();
            for(int i=0;i<136;i++)
            {
                float x=Random.Range(-27f,54f);
                float z=Valley.Lip(x)-Random.Range(7,14f);
                float size=Random.Range(2,6.8f);
                float phase=Random.value;
                Vector3 p=new Vector3(x,Random.Range(-1,5),z);
                for(int j=0;j<4;j++)
                    g.Add(p,new Color(size/7f,phase,0),new Vector2(j%2,j/2));
                g.Quad(g.Count-4,2);
            }
            Mesh mesh=g.Make("Spray",false);
            mesh.bounds=new Bounds(new Vector3(14,4,82),new Vector3(112,45,62));
            Valley.Draw(parent,"Drifting mist",mesh,mist);
        }
    }
}
