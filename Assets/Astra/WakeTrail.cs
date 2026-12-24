using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    // A shared pool of expanding bow waves, anchored to the local waterline.
    sealed class WakeTrail
    {
        struct Wave
        {
            public Vector3 center;
            public float life,radius,amount;
        }
        readonly Wave[] ripples=new Wave[48];
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly List<Vector3> points=new(3200);
        readonly List<Color32> colors=new(3200);
        readonly List<int> indices=new(9200);
        int cursor;
        float next;

        public WakeTrail(Transform root)
        {
            mesh=new Mesh {name="Swimming ripples"};
            mesh.MarkDynamic();
            renderer=Valley.Draw(root,"Swimmers' wakes",mesh,Valley.Mat("Wake"));
        }

        public void Clear()
        {
            System.Array.Clear(ripples,0,ripples.Length);
            cursor=0;
            next=0;
            renderer.enabled=false;
        }

        void Emit(Vector3 p,float size,float amount)
        {
            p.y=Valley.Water(p.x,p.z)+.012f;
            ripples[cursor]=new Wave {center=p,radius=size,life=1,amount=amount};
            cursor=(cursor+1)%ripples.Length;
        }

        public void Splash(Vector3 p,float impact)
        {
            float r=Lerp(.57f,1.55f,InverseLerp(3,24,impact));
            Emit(p,r,1);
            Emit(p,r*.65f,.85f);
            for(int i=0;i<10;i++)
            {
                float a=i*2*PI/10;
                Emit(p+new Vector3(Cos(a),0,Sin(a))*r*.7f,r*(.2f+.045f*Cos(7*a)),.75f);
            }
        }

        public void Draw(List<Creature> herd,Creature body,Vector3 eye,bool swimming,float speed,float dt)
        {
            next-=dt;
            if(next<=0)
            {
                next=.195f;
                if(swimming)Emit(eye,body==null?.56f:Max(.2f,body.size),Clamp(.24f+speed*.31f,.24f,1));
                foreach(var animal in herd)
                    if(animal!=body && animal.Paddling && (animal.Position-eye).sqrMagnitude<48*48)
                        Emit(animal.Position,Max(.19f,animal.size),.95f);
            }

            points.Clear(); colors.Clear(); indices.Clear();
            const int segments=26;
            for(int i=0;i<ripples.Length;i++)
            {
                ref var w=ref ripples[i];
                if(w.life<=0)continue;
                w.life-=dt*.8f;
                float t=1-w.life;
                float alpha=Clamp01(t*11)*Clamp01(w.life)*w.amount;
                for(int k=0;k<=segments;k++)
                {
                    float a=2*PI*k/segments;
                    Vector3 dir=new Vector3(Cos(a),0,Sin(a));
                    float r=w.radius*(.41f+t*1.83f+.046f*Sin(a*6+i+t*8));
                    Vector3 p=w.center+dir*r;
                    float width=w.radius*.11f*w.life;
                    points.Add(p-dir*width);
                    points.Add(p);
                    points.Add(p+dir*width);
                    colors.Add(Color.clear);
                    colors.Add(new Color(.62f,.92f,1,alpha*(.6f+.27f*Sin(i+a*7))));
                    colors.Add(Color.clear);
                    if(k==0)continue;
                    for(int j=points.Count-6;j<points.Count-4;j++)
                    {
                        indices.Add(j);indices.Add(j+3);indices.Add(j+1);
                        indices.Add(j+1);indices.Add(j+3);indices.Add(j+4);
                    }
                }
            }
            renderer.enabled=points.Count>0;
            if(!renderer.enabled)return;
            mesh.Clear();mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
        }
    }
}
