using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    /// <summary>Switch optical conditions at the waterline during a form change.</summary>
    internal sealed class Immersion
    {
        readonly Camera camera;
        readonly Color atmosphere;
        readonly float density;
        readonly Transform marine;
        readonly Color pelagic=new Color(.042f,.34f,.451f);
        bool active;

        public Immersion(Transform parent,Camera observer)
        {
            camera=observer;
            atmosphere=RenderSettings.fogColor;
            density=RenderSettings.fogDensity;
            marine=new GameObject("Light suspended in water").transform;
            marine.SetParent(parent,false);
            var save=Random.state;
            Random.InitState(2929);
            Motes();
            Shafts();
            Random.state=save;
            marine.gameObject.SetActive(false);
        }

        void Motes()
        {
            // Points float in a periodic volume in world coordinates, with no
            // resets or emitters visible as the observer moves around it.
            var g=new Grid();
            for(int i=0;i<1650;i++)
            {
                Vector3 p=new Vector3(Random.value,Random.value,Random.value)*16;
                var c=new Color(Random.value,Random.value,Random.value,Random.value);
                for(int j=0;j<4;j++)g.Add(p,c,new Vector2(j%2,j/2));
                g.Quad(g.Count-4,2);
            }
            var m=g.Make("Plankton",false);
            m.bounds=new Bounds(Vector3.zero,Vector3.one*80);
            Valley.Draw(marine,"Suspended plankton",m,Valley.Mat("Plankton"));
        }

        void Shafts()
        {
            // Ribbons lie in oblique planes that run down from the sunlit surface.
            var g=new Grid();
            for(int i=0;i<74;i++)
            {
                float a=Random.value*PI;
                Vector3 width=new Vector3(Cos(a),0,Sin(a))*Random.Range(.97f,4.25f);
                Vector3 p=new Vector3(Random.value,0,Random.value)*64;
                Color c=new Color(Random.value,Random.value,Random.value,1);
                for(int j=0;j<4;j++)
                    g.Add(p,c,new Vector2((j%2==0?-1:1)*width.magnitude,j/2));
                g.Quad(g.Count-4,2);
            }
            var m=g.Make("Sun shafts",false);
            m.bounds=new Bounds(Vector3.zero,Vector3.one*182);
            Valley.Draw(marine,"Sun shafts",m,Valley.Mat("Shafts"));
        }

        public void Set(bool underwater,Vector3 eye,float waterline)
        {
            if(active!=underwater)
            {
                active=underwater;
                marine.gameObject.SetActive(underwater);
                camera.clearFlags=underwater?CameraClearFlags.SolidColor:CameraClearFlags.Skybox;
                camera.farClipPlane=underwater?72:910;
                if(!underwater)
                {
                    RenderSettings.fogColor=atmosphere;
                    RenderSettings.fogDensity=density;
                }
            }
            if(!active)return;
            Shader.SetGlobalFloat("_DiveSurface",waterline);
            float deep=Valley.Step(2,22,waterline-eye.y);
            marine.position=eye;
            camera.backgroundColor=RenderSettings.fogColor=Color.Lerp(pelagic,new Color(.014f,.179f,.29f),deep);
            RenderSettings.fogDensity=Lerp(.044f,.063f,deep);
        }
    }
}
