using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Astra
{
    /// <summary>
    /// Local surface nets for the rabbit. Each dig expands an implicit cavity,
    /// so hairpins, intersections and doubling back never put a wall through the eye.
    /// The outer sample layer always stays solid, including when the window moves.
    /// </summary>
    public sealed class Burrow : MonoBehaviour
    {
        const int N = 64, Row = N, Slice = N*N, Volume = N*N*N;
        const float Unit = .125f, Radius = .515f, Reach = .81f;
        readonly float[] field = new float[Volume];
        readonly int[] cache = new int[Volume];
        readonly List<int> interior = new(2304);
        readonly List<Vector3> cuts = new(512);
        readonly List<Vector3> points = new(12000), normals = new(12000);
        readonly List<Color32> tint = new(12000);
        readonly List<int> faces = new(45000);
        readonly List<int> details = new(1800);
        Vector3 anchor, last;
        Material earth;
        Mesh shell, debris;
        static readonly Vector3 Up = Vector3.up;
        static readonly Color32 Soil = new(255,255,255,0);
        static readonly Color32 Stone = new(214,199,178,64);
        static readonly Color32 Fiber = new(193,132,80,128);
        static readonly Color32 Stem = new(132,202,169,128);
        static readonly Color32 Dust = new(241,188,126,192);
        static readonly Color32 Gills = new(26,110,121,255);
        static readonly Color32 Lumen = new(77,242,214,255);

        public static Burrow Create(Transform parent)
        {
            var root = new GameObject("Rabbit warren");
            root.transform.SetParent(parent,true);
            var burrow = root.AddComponent<Burrow>();
            burrow.earth = new Material(Resources.Load<Shader>("AstraLoam"));
            burrow.earth.SetTexture("_Soil", Resources.Load<Texture2D>("forrest_ground_01"));
            burrow.earth.SetTexture("_Rock", Resources.Load<Texture2D>("rock_face"));
            burrow.shell = burrow.Dynamic("Excavated soil");
            burrow.debris = burrow.Dynamic("Falling crumbs");
            root.SetActive(false);
            return burrow;
        }

        Mesh Dynamic(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform,true);
            var mesh = new Mesh { name = label };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = earth;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mesh;
        }

        void OnDestroy()
        {
            Destroy(earth);
            Destroy(shell);
            Destroy(debris);
        }

        public void Enter(Vector3 eye, Vector3 forward)
        {
            gameObject.SetActive(true);
            last = eye;
            Vector3 dir = Vector3.ProjectOnPlane(forward,Up).normalized;
            if (dir.sqrMagnitude < .5f) dir = Vector3.forward;
            cuts.Clear();
            // A starter den wide enough to see the body, with a short tunnel ahead.
            for (int i = -5; i <= 5; i++) cuts.Add(eye + dir*(i*.17f));
            cuts.Add(eye + Vector3.Cross(Up,dir)*.23f);
            cuts.Add(eye - Vector3.Cross(Up,dir)*.23f);
            Recenter(eye);
            Rebuild();
            debris.Clear();
            count = 0;
            Scatter(eye + dir*(Reach+.30f),dir);
        }

        public void Leave()
        {
            gameObject.SetActive(false);
            cuts.Clear();
        }

        public void Dig(Vector3 eye, Vector3 forward)
        {
            Vector3 step = eye - last;
            if (step.sqrMagnitude >= .084f*.084f)
            {
                Vector3 delta = eye - anchor;
                if (Max(Abs(delta.x),Max(Abs(delta.y),Abs(delta.z))) > 1.38f)
                    Recenter(eye);
                Vector3 dir = step.normalized;
                int old = interior.Count;
                // Sweep even across a long frame or a steep change in floor height.
                int samples = Clamp(CeilToInt(step.magnitude / .205f),1,20);
                for (int k = 1; k <= samples; k++)
                    Excavate(Vector3.Lerp(last,eye,(float)k/samples));
                // Open a continuous passage ahead. Damp sharp changes in the
                // surface slope so a bumpy hillside does not block the view.
                Vector3 advance = dir;
                advance.y *= .32f;
                advance.Normalize();
                for (int k=1; k<=3; k++)
                    Excavate(eye + advance*(k*Reach/3));
                if (interior.Count > old + 2)
                    Scatter(eye + advance*(Reach+.30f), advance);
                last = eye;
                Rebuild();
            }
            if (count > 0) Fall(Time.deltaTime);
        }

        void Recenter(Vector3 eye)
        {
            anchor = new Vector3(Round(eye.x), Round(eye.y), Round(eye.z));
            interior.Clear();
            System.Array.Clear(field,0,Volume);
            foreach (Vector3 p in cuts)
                if ((anchor-p).sqrMagnitude < 70) Stamp(p);
        }

        void Excavate(Vector3 p)
        {
            int before = interior.Count;
            Stamp(p);
            if (interior.Count != before) cuts.Add(p);
        }

        void Stamp(Vector3 p)
        {
            // Bias the section above the eye so the floor meets the rabbit's paws.
            Vector3 c = (p + Up*.145f - anchor) / Unit + Vector3.one*(N/2);
            int x0 = Max(1,FloorToInt(c.x)-5), x1 = Min(N-2,CeilToInt(c.x)+5);
            int y0 = Max(1,FloorToInt(c.y)-4), y1 = Min(N-2,CeilToInt(c.y)+4);
            int z0 = Max(1,FloorToInt(c.z)-5), z1 = Min(N-2,CeilToInt(c.z)+5);
            for (int z=z0; z<=z1; z++)
            for (int y=y0; y<=y1; y++)
            {
                float dy = (c.y-y)*Unit*1.29f, dz = (c.z-z)*Unit;
                float section = Radius*Radius - dz*dz - dy*dy;
                int offset = z*Slice+y*Row;
                for (int x=x0; x<=x1; x++)
                {
                    int n = offset+x;
                    float dx = (c.x-x)*Unit;
                    // A narrow negative band outside the surface supplies gradients.
                    float d = section - dx*dx + .18f;
                    if (d <= field[n]) continue;
                    if (d > .18f && field[n] <= .18f) interior.Add(n);
                    field[n] = d;
                }
            }
        }

        void Rebuild()
        {
            foreach (int n in interior)
            {
                if (field[n-1] <= .18f) Quad(n-1,Row,Slice);
                if (field[n+1] <= .18f) Quad(n,Row,Slice);
                if (field[n-Row] <= .18f) Quad(n-Row,Slice,1);
                if (field[n+Row] <= .18f) Quad(n,Slice,1);
                if (field[n-Slice] <= .18f) Quad(n-Slice,1,Row);
                if (field[n+Slice] <= .18f) Quad(n,1,Row);
            }
            foreach (int cell in details)
            {
                int i = cache[cell]-1;
                if ((points[i]-last).sqrMagnitude < 10)
                    Dress(cell,points[i],normals[i]);
            }
            foreach (int cell in details) cache[cell] = 0;
            details.Clear();
            Upload(shell);
        }

        // The four cells sharing a sign-changing lattice edge form a closed quad.
        void Quad(int n, int u, int v)
        {
            int a = Vertex(n), b = Vertex(n-u), c = Vertex(n-u-v), d = Vertex(n-v);
            Tri(a,b,c);
            Tri(a,c,d);
        }

        int Vertex(int n)
        {
            if (cache[n] > 0) return cache[n]-1;
            float a=field[n], b=field[n+1], c=field[n+Row], d=field[n+Row+1];
            float e=field[n+Slice], f=field[n+Slice+1], g=field[n+Slice+Row], h=field[n+Slice+Row+1];
            var gradient = new Vector3(b+d+f+h-a-c-e-g,c+d+g+h-a-b-e-f,e+f+g+h-a-b-c-d);
            Vector3 normal = gradient.normalized;
            // Project the centre onto a local linear approximation of the isosurface.
            float average = (a+b+c+d+e+f+g+h) * .125f;
            float delta = Clamp((.18f-average)*4 / Max(.001f,gradient.magnitude),-.47f,.47f);
            Vector3 xyz = new Vector3((n&63)-31.5f, ((n>>6)&63)-31.5f, (n>>12)-31.5f);
            Vector3 p = anchor + Unit * xyz;
            float crag = Hash(p) * .044f - .022f;
            // Keep the soil rough. Recessed vertices receive less skylight.
            var clay = Soil;
            clay.r = clay.g = clay.b = (byte)(211 + crag*1800);
            details.Add(n);
            cache[n] = points.Count+1;
            return Add(p + normal*(Unit*delta + crag),normal,clay);
        }

        static float Hash(Vector3 p)
        {
            int x = RoundToInt(p.x*16), y = RoundToInt(p.y*16), z = RoundToInt(p.z*16);
            uint h = unchecked((uint)(x*73856093 ^ y*19349663 ^ z*83492791));
            h = unchecked((h ^ (h >> 16)) * 2246822519u);
            return (h & 65535) / 65536f;
        }

        int Add(Vector3 p, Vector3 normal, Color32 color)
        {
            points.Add(p);
            normals.Add(normal);
            tint.Add(color);
            return points.Count-1;
        }

        void Tri(int a, int b, int c)
        {
            faces.Add(a); faces.Add(b); faces.Add(c);
        }

        void Upload(Mesh m)
        {
            m.Clear();
            if (points.Count >= 65535 && m.indexFormat != IndexFormat.UInt32)
                m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetColors(tint);
            m.SetTriangles(faces,0);
            points.Clear();
            normals.Clear();
            tint.Clear();
            faces.Clear();
        }

        void Dress(int cell, Vector3 p, Vector3 normal)
        {
            // Select features by fixed lattice address. A neighbouring stroke
            // can deform a wall vertex without rerolling its dressing.
            Vector3 site = anchor + Unit * new Vector3((cell&63)-32,((cell>>6)&63)-32,(cell>>12)-32);
            float chance = Hash(site);
            float seed = Hash(site + new Vector3(.23f,.77f,.106f));
            if (chance < .19f)
            {
                float scale = .012f + chance*chance*1.87f;
                Pebble(p - normal*scale*.27f, scale, Stone);
                if (seed>.62f)
                    Pebble(p + Vector3.Cross(normal,Vector3.forward)*scale,scale*.38f,Stone);
            }
            if (normal.y < -.37f && chance > .947f)
            {
                Vector3 a = p - normal*.023f;
                Vector3 dir = new Vector3(Cos(seed*41),0,Sin(seed*41));
                float length = .022f + seed*.041f;
                float width = .006f + seed*.007f;
                for (int j=0;j<6;j++)
                {
                    Vector3 b = a + (normal*.18f - Up*.84f + dir*(.43f*Sin(j*1.6f+chance*177)))*length;
                    Strand(a,b,width,width*.69f,Fiber);
                    if (j==1 || j==3)
                    {
                        Vector3 fork = b + (dir*(j==1 ? 1 : -.7f)-Up*.55f)*length;
                        Strand(b,fork,width*.55f,width*.29f,Fiber);
                        Strand(fork,fork - (Up + dir*.25f)*length,width*.3f,.0008f,Fiber);
                    }
                    a = b;
                    width *= .69f;
                }
            }
            // Pinhead mushrooms grow toward the opening in the soil.
            if (chance > .955f && normal.y > -.34f && normal.y < .84f)
            {
                Vector3 side = Vector3.Cross(normal,Up).normalized;
                for (int j=-1;j<=1;j++)
                {
                    float scale = j==0 ? 1+seed*.52f : .63f+.23f*Sin(seed*11+j*3);
                    Vector3 stem = p - normal*.014f + side*(.012f*j);
                    Vector3 elbow = stem + side*(.018f*j) + normal*(.043f*scale);
                    Vector3 axis = (normal*.57f + Up + side*(.25f*j)).normalized;
                    Vector3 tip = elbow + axis*(.046f*scale);
                    Strand(stem,elbow,.005f*scale,.004f*scale,Stem);
                    Strand(elbow,tip,.004f*scale,.003f*scale,Stem);
                    Cap(tip,axis,side,.024f*scale);
                }
                // Bake a tiny pool of cyan light into the surrounding wall.
                // The low 0..43 alpha range is reserved for indirect light.
                for (int z=-2;z<=2;z++)
                for (int y=-2;y<=2;y++)
                for (int x=-2;x<=2;x++)
                {
                    int n = cell + x + Row*y + Slice*z;
                    if ((uint)n>=Volume || cache[n]==0) continue;
                    int i = cache[n]-1;
                    float w = Clamp01(1-(points[i]-p).sqrMagnitude*13);
                    var c = tint[i];
                    c.a = (byte)Max(c.a,43*w*w);
                    tint[i] = c;
                }
            }
        }

        void Cap(Vector3 p, Vector3 axis, Vector3 side, float r)
        {
            Vector3 across = Vector3.Cross(axis,side).normalized;
            Vector3 along = Vector3.Cross(across,axis);
            int baseIndex = Add(p,-axis,Gills);
            Add(p + axis*r*.78f,axis,Lumen);
            for (int j=0;j<8;j++)
            {
                float angle = j*PI*.25f;
                Vector3 radial = along*Cos(angle)+across*Sin(angle);
                Add(p+radial*r-axis*r*.08f,radial,Gills);
                Add(p+radial*r*.7f+axis*r*.48f,(radial+axis).normalized,Lumen);
                int a = baseIndex+2+j*2, b = baseIndex+2+(j+1)%8*2;
                Tri(baseIndex,a,b);
                Tri(a,a+1,b);
                Tri(b,a+1,b+1);
                Tri(baseIndex+1,b+1,a+1);
            }
        }

        void Pebble(Vector3 p, float radius, Color32 color)
        {
            int a = Add(p+Up*radius*.84f,Up,color);
            int b = Add(p-Up*radius*.71f,-Up,color);
            for (int j=0;j<5;j++)
            {
                float yaw = j*1.256637f + 5*p.y;
                Vector3 direction = new Vector3(Cos(yaw),.19f*Sin(2*yaw),Sin(yaw));
                Add(p+direction*radius,direction,color);
            }
            for (int j=0;j<5;j++)
            {
                int x = a+2+j, y = a+2+(j+1)%5;
                Tri(a,x,y);
                Tri(b,y,x);
            }
        }

        void Strand(Vector3 a, Vector3 b, float width, float endWidth, Color32 color)
        {
            Vector3 axis = (b-a).normalized;
            Vector3 left = Vector3.Cross(axis, Abs(axis.z)>.92f ? Up : Vector3.forward).normalized;
            Vector3 right = Vector3.Cross(left,axis);
            int start = points.Count;
            for (int j=0;j<4;j++)
            {
                Vector3 dir = j==0 ? left : j==1 ? right : j==2 ? -left : -right;
                Add(a+dir*width,dir,color);
                Add(b+dir*endWidth,dir,color);
                int x = start + j*2, y = start + ((j+1)%4)*2;
                Tri(x,x+1,y);
                Tri(y,x+1,y+1);
            }
        }

        struct Crumb
        {
            public Vector3 p, velocity;
            public float age, size, life;
            public bool mote;
        }

        readonly Crumb[] crumbs = new Crumb[156];
        int count;

        void Scatter(Vector3 p, Vector3 dir)
        {
            Vector3 side = Vector3.Cross(dir,Up);
            for (int i=0; i<11 && count < crumbs.Length; i++)
            {
                float f = Hash(p + new Vector3(i*.125f,0,0));
                float g = Hash(p + new Vector3(0,i*.125f,.7f));
                float k = Hash(p + new Vector3(.3f,.1f,i*.125f));
                bool fine = i>3;
                crumbs[count++] = new Crumb {
                    p = p + side*(f-.5f)*.55f + Up*(g-.31f)*.43f - dir*k*.12f,
                    velocity = Up*(g+.11f) - dir*(k*.65f+.16f) + side*(f-.5f)*.72f,
                    size = fine ? .0013f + .0029f*k : .006f + .014f*k,
                    life = fine ? .4f + .26f*g : .25f + .16f*g,
                    mote = fine
                };
            }
        }

        void Fall(float dt)
        {
            for (int i=count-1;i>=0;i--)
            {
                Crumb c = crumbs[i];
                c.age += dt;
                float near = (last-c.p).sqrMagnitude;
                if (c.age > c.life || near < .025f)
                {
                    crumbs[i] = crumbs[--count];
                    continue;
                }
                if (c.mote) c.velocity *= Max(0,1-dt*4);
                c.velocity.y -= (c.mote ? 2.7f : 9.81f)*dt;
                c.p += c.velocity*dt;
                crumbs[i] = c;
                float fade = Clamp01((1-c.age/c.life)*3)*InverseLerp(.025f,.13f,near);
                Pebble(c.p,c.size*fade,c.mote ? Dust : Fiber);
            }
            Upload(debris);
        }
    }
}

