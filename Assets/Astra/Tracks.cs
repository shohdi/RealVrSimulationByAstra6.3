using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    // Near-field contact shade conforms to the ground even where real-time
    // shadow bias would otherwise make a small animal look suspended.
    internal sealed class Tracks
    {
        const int N=6;
        readonly Mesh mesh;
        readonly List<Vector3> positions=new(768);
        readonly List<Color32> shades=new(768);
        readonly List<int> tris=new(3456);
        readonly List<Vector2> uv=new(768);
        readonly MeshRenderer renderer;

        public Tracks(Transform root)
        {
            mesh=new Mesh{name="Contact shade"};
            mesh.MarkDynamic();
            renderer=Valley.Draw(root,"Wildlife shade",mesh,Valley.Mat("Shade"));
        }

        public void Update(List<Creature> animals,Creature active,Vector3 eye)
        {
            positions.Clear(); shades.Clear(); tris.Clear(); uv.Clear();
            foreach(var a in animals)
            {
                if(a.fish || a==active || !a.model.gameObject.activeInHierarchy ||
                    (a.Position-eye).sqrMagnitude>33*33)continue;
                Vector3 p=a.Position;
                float h=Valley.Height(p.x,p.z);
                if(h<0 || Mathf.Abs(h-p.y)>.4f)continue;
                Quaternion turn=a.model.transform.rotation;
                float size=Mathf.Max(a.bird?.31f:.23f,a.size);
                int start=positions.Count;
                for(int j=0;j<=N;j++)
                for(int i=0;i<=N;i++)
                {
                    Vector2 st=new Vector2(i*2f/N-1,j*2f/N-1);
                    var q=p+turn*new Vector3(st.x*size*.94f,0,st.y*size*1.62f);
                    q.y=Valley.Height(q.x,q.z)+.021f;
                    positions.Add(q);
                    uv.Add(st);
                    shades.Add(new Color32(13,19,22,157));
                    if(i==0 || j==0)continue;
                    int k=start+(j-1)*(N+1)+i-1;
                    tris.Add(k); tris.Add(k+N+1); tris.Add(k+1);
                    tris.Add(k+1); tris.Add(k+N+1); tris.Add(k+N+2);
                }
            }
            renderer.enabled=positions.Count>0;
            if(!renderer.enabled)return;
            mesh.Clear();
            mesh.SetVertices(positions);
            mesh.SetUVs(0,uv);
            mesh.SetColors(shades);
            mesh.SetTriangles(tris,0);
        }
    }
}
