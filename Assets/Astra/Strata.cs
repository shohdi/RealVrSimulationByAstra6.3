using UnityEngine;
using static UnityEngine.Mathf;
using Random=UnityEngine.Random;

namespace Astra
{
    public static class Strata
    {
        const int Length=36;
        static float Floor(Vector2 m,float dz) => (m.x>0?.74f:6f)+.037f*dz+.42f*Sin(dz*.34f);
        static float Bend(float d) => 1.75f*Sin(d*.24f)*Valley.Step(3,14,d);
        static float Span(float d) => 6-2.5f*Valley.Step(1,9,d)+2.6f*Valley.Step(14,25,d)-2*Valley.Step(29,36,d);
        static float Roof(float dx,float d) =>
            (.4f+Sqrt(Max(0,1-dx*dx))*.79f)*(Span(d)+.45f*Sin(4*dx+d)) + .3f*Sin(9*dx+.65f*d);

        // Return a walkable height only for a position inside the accessible tunnel.
        public static bool Tunnel(float x,float z,out float floor,out float roof,float margin=.55f)
        {
            foreach(var m in Valley.Mouths)
            {
                float d=z-m.y;
                if(d<0 || d>Length-margin)continue;
                float u=(x-m.x-Bend(d))/Span(d);
                if(Abs(u)>1-margin/Span(d))continue;
                floor=Floor(m,d);
                roof=floor+Roof(u,d);
                return true;
            }
            floor=roof=0;
            return false;
        }

        static void Cave(Transform caveRoot,Material flowstone,Vector2 m,Grid crystals,Grid motes)
        {
            var walls=new Grid();
            const int across=24;
            Vector3 Point(float u,float d,bool high) =>
                new Vector3(m.x+Bend(d)+Span(d)*u,Floor(m,d)+(high?Roof(u,d):0),m.y+d);
            void Strip(int cols,int rows,System.Func<int,int,Vector3> sample)
            {
                for(int j=0;j<=rows;j++)
                for(int i=0;i<=cols;i++)
                {
                    Vector3 v=sample(i,j);
                    float d=v.z-m.y;
                    float grit=Valley.Noise(v.x*1.6f,v.z*1.4f+v.y);
                    walls.Add(v,new Color(0,0,grit,1-Valley.Step(0,9,d)*.88f));
                    if(j>0 && i>0)walls.Quad(walls.Count-cols-3,cols+1);
                }
            }
            Strip(across,Length,(i,j)=>Point(i/12f-1,j,false));
            Strip(across,Length,(i,j)=>Point(i/12f-1,j,true));
            void End(float u,int j,out Vector3 low,out Vector3 high)
            {
                low=Point(u,j,false); high=Point(u,j,true);
            }
            foreach(int side in new[]{-1,1})
            {
                Strip(7,Length,(i,j)=>{
                    End(side,j,out Vector3 a,out Vector3 b);
                    Vector3 p=Vector3.Lerp(a,b,i/7f);
                    p.x+=side*Sin(i*PI/7)*(.48f*Sin(i+j)+.25f);
                    return p;
                });
                Strip(1,4,(i,j)=>{
                    Vector3 p=Point(side,0,true);
                    float z=m.y+j;
                    return i==0 ? new Vector3(p.x,Valley.Height(p.x,z),z) :
                        Vector3.Lerp(p,new Vector3(p.x,Valley.Height(p.x,m.y+4),m.y+4),j/4f);
                });
            }
            Strip(across,8,(i,j)=>{
                float u=i/12f-1;
                End(u,Length,out Vector3 a,out Vector3 b);
                return Vector3.Lerp(a,b,j/8f);
            });
            Strip(across,4,(i,j)=>{
                Vector3 p=Point(i/12f-1,0,true);
                return Vector3.Lerp(p,new Vector3(p.x,Valley.Height(p.x,m.y+4),m.y+4),j/4f);
            });
            // Bake the light pools from each geode once on the rock vertices.
            // Even the largest chamber uses a single unlit pass in stereo.
            var lamps=new System.Collections.Generic.List<(Vector3 point,Color color,float power)>();
            bool amber=m.x<0;
            Color tint=amber?new Color(1,.35f,.036f):new Color(.045f,.93f,.83f);
            Color accent=amber?new Color(1,.76f,.165f):new Color(.4f,.17f,1);
            void Spark(Vector3 point,Color c,float size)
            {
                for(int i=0;i<4;i++)motes.Add(point,new Color(c.r,c.g,c.b,size),
                    new Vector2(i%2,i/2));
                motes.Quad(motes.Count-4,2);
            }
            void Cluster(Vector3 p,float scale,int side,int count)
            {
                var hue=Color.Lerp(tint,accent,Pow(Random.value,1.5f));
                lamps.Add((p+Vector3.up*scale*.87f,hue,scale));
                for(int k=0;k<count;k++)
                {
                    float angle=k*2.4f,sprawl=Sqrt(k/(float)count);
                    Vector3 lean=new Vector3(Cos(angle),0,Sin(angle))*sprawl;
                    float h=scale*Random.Range(.86f,1.7f)*(1-.63f*sprawl);
                    var origin=p+.57f*lean*scale;
                    var axis=(lean*.79f+new Vector3(-side*.18f,1,0))*h;
                    Color c=Color.Lerp(hue,accent,Random.value*.62f);
                    Gem(crystals,origin,axis,Random.Range(.079f,.18f)*scale,c);
                    if(k<4)Spark(origin+axis*.85f,c,.29f*scale);
                }
            }
            for(int j=1;j<Length;j++)
            {
                int side=j%2==0 ? 1 : -1;
                Vector3 p=Point(side*.9f,j,false);
                Boulder(walls,p,new Vector3(Random.Range(.42f,1.16f),Random.Range(.75f,2.2f),1.42f),.27f);
                for(int k=0;k<6;k++)
                {
                    Vector3 pebble=Point(side*Random.Range(.41f,.94f),j+Random.value,false);
                    float r=Random.Range(.038f,.29f);
                    Boulder(walls,pebble,new Vector3(r,r*.6f,r*.8f),.2f);
                }
                // Flowstone curtains, mineral flecks and calcite straws.
                for(int k=0;k<9;k++)
                {
                    float u=Random.Range(-.96f,.96f),d=j+Random.value;
                    Vector3 top=Point(u,d,true);
                    float h=Min(Random.Range(.18f,amber?2.4f:1.54f),
                        top.y-Floor(m,d)-2.48f);
                    if(h>.1f)
                    {
                        Tooth(walls,top,h);
                        if(k<3)Spark(top-Vector3.up*h,tint,Random.Range(.032f,.118f));
                    }
                    if(k<5)Spark(Point(u,d,false)+Vector3.up*Random.Range(.6f,2.54f),
                        Color.Lerp(tint,accent,Random.value),Random.Range(.014f,.056f));
                }
                if(j%3==0 || j==1)
                    Cluster(Point(side*.78f,j,false)-.12f*Vector3.up,Random.Range(.88f,1.72f),side,11);
            }
            Cluster(Point(0,Length,false)-.36f*Vector3.forward,3.05f,0,30);
            var mesh=walls.Make("Calcite");
            var radiance=new Color32[walls.Count];
            for(int i=0;i<walls.Count;i++)
            {
                Vector3 p=walls.v[i];
                float d=p.z-m.y, sky=1-Valley.Step(0,11,d);
                var glow=new Color(.044f,.06f,.1f)+new Color(.67f,.79f,.89f)*(sky*sky);
                foreach(var lamp in lamps)
                {
                    float dist=(p-lamp.point).sqrMagnitude;
                    if(dist>76)continue;
                    float light=1/(1+.35f*dist);
                    glow+=lamp.color*(light*light*lamp.power*2.5f);
                }
                glow*=.52f;
                glow.a=Valley.Step(.1f,1.3f,Abs(p.y-Floor(m,d)));
                radiance[i]=glow;
            }
            mesh.colors32=radiance;
            Valley.Draw(caveRoot,amber?"Echo Cavern":"Veil Grotto",mesh,flowstone);
        }

        static void Tooth(Grid g,Vector3 top,float length)
        {
            float rad=Random.Range(.11f,.25f)*length;
            for(int j=0;j<=4;j++)
            for(int i=0;i<=6;i++)
            {
                float a=PI*i/3;
                float r=rad*(1.48f/(j+1)-.232f);
                var local=new Vector3(Cos(a)*r,(.18f-.295f*j)*length,Sin(a)*r);
                g.Add(top+local,Color.white);
                if(i>0 && j>0)g.Quad(g.Count-9,7);
            }
        }

        static void Gem(Grid g,Vector3 origin,Vector3 length,float rad,Color color)
        {
            for(int j=0;j<3;j++)
            for(int i=0;i<=5;i++)
            {
                float a=2*PI*i/5;
                Vector3 v=new Vector3(Cos(a),0,Sin(a))*(j==2 ? .003f:rad);
                g.Add(origin+v+length*(j==0?0:j==1?.78f:1),color*(.31f+j*.51f));
                if(i>0 && j>0)g.Quad(g.Count-8,6);
            }
        }

        static void Boulder(Grid g,Vector3 pos,Vector3 scale,float ao=1)
        {
            float seed=Random.value*80;
            for(int j=0;j<=5;j++)
            for(int i=0;i<=9;i++)
            {
                float a=2*PI*i/9, t=j*PI/5;
                var v=new Vector3(Sin(t)*Cos(a),Cos(t),Sin(t)*Sin(a));
                float r=.72f+.54f*Valley.Noise(seed+v.x+v.y,seed+v.z);
                v.x+=v.y*.22f;
                v.y=Sign(v.y)*Pow(Abs(v.y),.76f);
                g.Add(pos+Vector3.Scale(v*r,scale),new Color(0,0,Random.Range(.12f,.81f),ao));
                if(i>0 && j>0)g.Quad(g.Count-12,10);
            }
        }

        public static void Build(Transform root,Material rock)
        {
            var state=Random.state;
            var flowstone=Valley.Mat("Flowstone");
            flowstone.mainTexture=rock.GetTexture("_Rock");
            var gems=new Grid();
            var motes=new Grid();
            foreach(var m in Valley.Mouths)Cave(root,flowstone,m,gems,motes);
            Valley.Draw(root,"Luminous geodes",gems.Make("Quartz"),Valley.Mat("Quartz"));
            Valley.Draw(root,"Cave lights",motes.Make("Flecks",false),Valley.Mat("Flecks"));
            Random.state=state;
            var g=new Grid();
            for(int k=0;k<405;k++)
            {
                float z=Random.Range(-118,90);
                int side=k%2==0?-1:1;
                float x=Valley.River(z)+side*(Valley.Width(z)+Random.Range(-2.5f,2.8f));
                float r=Random.Range(.12f,.76f);
                if(z>Valley.Lip(x)-6)continue;
                Boulder(g,new Vector3(x,Valley.Height(x,z),z),new Vector3(r,r*.61f,r*1.1f));
            }
            for(int i=0;i<145;i++)
            {
                float x=Random.Range(-105,131);
                float z=Max(72,Valley.Lip(x)+2);
                if(Abs(x-14)<7.6f || Abs(x+82)<7) continue;
                bool edge=Abs(x-14)>38;
                float size=edge?Random.Range(2,8):Random.Range(.5f,1.55f);
                Boulder(g,new Vector3(x,Valley.Height(x,z),z),new Vector3(size,size*Random.Range(1,2.5f),size));
            }
            // Staggered basalt stacks crop the edges of the spillway and break up the rim.
            foreach(float x in new[]{-30f,-26,-23,-18,-15,32,46,49,54,57})
            {
                bool edge=Abs(x-14)>34;
                float r=edge?Random.Range(3.8f,7):Random.Range(1.7f,3.4f);
                float z=Valley.Lip(x);
                for(int j=0;j<7;j++)
                {
                    float y=4.2f+j*(edge?5.4f:4.8f);
                    float depth=edge?1.8f:1;
                    Vector3 basePoint=new Vector3(x+Sin(j*1.9f)*.48f,y,z+1.5f-(6-j)*.81f);
                    Boulder(g,basePoint,new Vector3(r*Random.Range(.64f,1.05f),Random.Range(3.7f,5.6f),r*depth));
                }
                if(edge)
                    for(int i=0;i<6;i++)
                        Boulder(g,new Vector3(x+Random.Range(-3,3),1,z-10+Random.Range(-4,4)),
                            new Vector3(4,Random.Range(2,6),5));
            }
            foreach(var m in Valley.Mouths)
                for(int side=-1;side<=1;side+=2)
                    for(int j=0;j<7;j++)
                    {
                        float y=(m.x>0?.74f:6)+j*1.42f;
                        Boulder(g,new Vector3(m.x+side*Random.Range(5.4f,7.5f),y,m.y+.04f*j),
                            new Vector3(1.72f,2.62f,2.32f));
                    }
            Valley.Draw(root,"Basalt and river stones",g.Make("Boulders"),rock,true);
        }
    }
}
