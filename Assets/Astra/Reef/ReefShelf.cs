using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Astra
{
    public static class Reef
    {
        struct Solid
        {
            public Vector3 center, radii;
        }

        const float Cell = 8;
        static readonly Dictionary<Vector2Int,List<Solid>> rock = new();
        static int Grid(float x) => FloorToInt(x/Cell);

        // The broad phase is horizontal. A full 3D narrow phase leaves the
        // water under the arch and between individual ledges accessible.
        internal static void Register(Vector3 p, Vector3 size)
        {
            var solid = new Solid { center=p, radii=size };
            for (int x=Grid(p.x-size.x); x<=Grid(p.x+size.x); x++)
            for (int z=Grid(p.z-size.z); z<=Grid(p.z+size.z); z++)
            {
                var key = new Vector2Int(x,z);
                if (!rock.TryGetValue(key,out var list)) rock[key] = list = new List<Solid>();
                list.Add(solid);
            }
        }

        public static bool Blocked(Vector3 position,float radius)
        {
            for (int x=Grid(position.x-radius); x<=Grid(position.x+radius); x++)
            for (int z=Grid(position.z-radius); z<=Grid(position.z+radius); z++)
            {
                if (!rock.TryGetValue(new Vector2Int(x,z),out var list)) continue;
                foreach (var b in list)
                {
                    Vector3 q = position-b.center;
                    q.x /= b.radii.x+radius;
                    q.y /= b.radii.y+radius;
                    q.z /= b.radii.z+radius;
                    if (q.sqrMagnitude <= 1) return true;
                }
            }
            return false;
        }

        public static void Grow(Transform parent, Func<float,float,float> bed, Func<float,float,float> beach)
        {
            rock.Clear();
            var go = new GameObject("The living reef");
            go.transform.SetParent(parent,true);
            go.AddComponent<ReefShelf>().Build(bed,beach);
        }
    }

    internal sealed class ReefShelf : MonoBehaviour
    {
        static readonly Vector3 Up = Vector3.up;
        const float Tau = 6.2831853f;
        static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));
        static Color Pigment(float r,float g,float b) => new Color(r,g,b,1);
        static readonly Color[] Palette = {
            Pigment(.87f,.073f,.051f), Pigment(.7f,.07f,.27f), Pigment(.44f,.105f,.61f),
            Pigment(.99f,.29f,.034f), Pigment(.98f,.55f,.11f), Pigment(.98f,.26f,.17f),
            Pigment(.065f,.59f,.53f), Pigment(.47f,.19f,.77f), Pigment(.72f,.51f,.22f)
        };
        static readonly Rect[] Fans = {
            Rect.MinMaxRect(.005f,.515f,.49f,.996f), Rect.MinMaxRect(.51f,.525f,.995f,.991f),
            Rect.MinMaxRect(.004f,.01f,.493f,.49f), Rect.MinMaxRect(.51f,.012f,.994f,.49f)
        };
        struct Colony
        {
            public Vector3 center, size;
            public int detail;
            public uint seed;
        }
        sealed class Patch
        {
            public readonly List<Colony> colonies = new();
            public MeshRenderer relief, life;
            public Vector3 center;
        }
        readonly Dictionary<Vector2Int,Patch> patches = new();
        readonly List<Mesh> owned = new();
        readonly List<Vector3> v = new(), n = new();
        readonly List<Vector4> uv = new();
        readonly List<Color32> colors = new();
        readonly List<int> tri = new();
        Func<float,float,float> bed;
        Transform observer;
        Texture2D ripples;
        Material surface;
        bool compact;
        Vector3 last;
        uint seed = 953831;
        float Unit()
        {
            seed ^= seed<<13;
            seed ^= seed>>17;
            seed ^= seed<<5;
            return (seed & 0xffffff) * (1f/16777216);
        }
        float R(float a,float b) => a + Unit()*(b-a);
        int Pick(int options) => (int)(Unit()*options);

        internal void Build(Func<float,float,float> depth, Func<float,float,float> beach)
        {
            bed = depth;
            compact = Application.isMobilePlatform;
            surface = new Material(Resources.Load<Shader>("AstraReef")) { name="Living limestone" };
            surface.SetTexture("_Shell",Resources.Load<Texture2D>("AstraLimestone"));
            surface.SetTexture("_Fronds",Resources.Load<Texture2D>("AstraFronds"));
            ripples = Irradiance();
            Shader.SetGlobalTexture("_AstraRipple",ripples);

            Arch(0,-178,6.3f);
            Arch(34,-159,5.6f);
            Arch(-39,-197,7.2f);
            // Two coral gardens with a navigable channel down their middle.
            Gardens(0,-202,-130,1f);
            Gardens(14,47,85,.74f);

            for (int i=0;i<195;i++)
            {
                float x = R(-148,150), z = R(-245,-100);
                if (z > beach(x,0)-9 || (Abs(x)<22 && z>-207)) continue;
                if (Abs(x-34)<13 && Abs(z+159)<8 || Abs(x+39)<14 && Abs(z+197)<9) continue;
                float radius = R(1.1f,4.6f);
                Outcrop(x,z,radius,R(.58f,1.4f)*radius,1);
                if (Unit()<.56f)
                    Outcrop(x+radius*.86f,z+radius*.62f,radius*.58f,radius*.43f,0);
            }

            foreach(var patch in patches.Values)
            {
                foreach (var c in patch.colonies)
                {
                    seed = c.seed;
                    Limestone(c);
                }
                patch.relief = Flush("Porous limestone");
                patch.center = patch.relief.bounds.center;
                foreach(var c in patch.colonies)
                {
                    seed = c.seed ^ 78113;
                    Populate(c);
                }
                if (v.Count>0) patch.life = Flush("Coral gardens");
            }
            var camera = Camera.main;
            if (camera) observer = camera.transform;
            Cull(observer ? observer.position : Vector3.zero);
        }

        void Gardens(float x0,float start,float end,float scale)
        {
            for (int bank=-1; bank<=1; bank+=2)
            {
                for (float z=start; z<end; z+=R(3.5f,5.6f)*scale)
                {
                    if (Abs(z+178)<4.8f) continue;
                    float radius = R(1.37f,2.75f)*scale;
                    float x = x0+bank*(3.55f + radius*1.1f + R(.1f,1.8f));
                    Outcrop(x,z,radius, R(.92f,1.78f)*radius,3);
                    float xx = x+bank*R(2.6f,5.2f)*scale;
                    Outcrop(xx,z+R(-2,2),R(2.65f,4.34f)*scale,R(2.75f,6.8f)*scale,2);
                    if (Unit()>.18f)
                        Outcrop(xx+bank*R(4f,8.7f)*scale,z+R(-2,2),R(1.47f,3.65f)*scale,R(1.1f,5.4f)*scale,1);
                    Outcrop(x0+bank*R(4.2f,5.35f),z+2.1f,R(.48f,.98f),R(.36f,.91f),2);
                }
            }
        }

        void Outcrop(float x,float z,float radius,float height,int detail)
        {
            float floor = bed(x,z);
            if (floor >= -1.5f) return;
            height = Min(-floor-1.21f,height);
            float rise = height*.78f;
            float y = floor+height-rise;
            ColonyAt(new Vector3(x,y,z),new Vector3(radius,rise,radius*R(.79f,1.32f)),detail);
        }

        void ColonyAt(Vector3 p,Vector3 size,int detail)
        {
            if (bed(p.x,p.z)>=-1.5f) return;
            var key = new Vector2Int(RoundToInt(p.x/15f),RoundToInt(p.z/15f));
            if (!patches.TryGetValue(key,out var patch)) patches.Add(key,patch=new Patch());
            patch.colonies.Add(new Colony { center=p, size=size, detail=detail, seed=seed });
            Reef.Register(p,size*1.1f+Vector3.one*.095f);
        }

        void Arch(float x,float z,float radius)
        {
            float floor = bed(x,z);
            if (floor >= -4.8f) return;
            float crown = Min(-3.45f, floor + radius*1.67f);
            float spring = crown - Min(4.3f,(crown-floor)*.53f);
            // Asymmetric, overlapping buttresses grow into one arched bridge.
            for (int side=-1; side<=1; side+=2)
            {
                float xx=x+side*radius;
                float bottom=bed(xx,z)-1f;
                float extent=Max(1.9f,(spring-bottom)*.54f);
                ColonyAt(new Vector3(xx,bottom+extent,z),
                         new Vector3(2.24f,extent+.51f,R(2.5f,3.3f)),3);
                // Broken limestone ledges disguise the seam at the spring line.
                ColonyAt(new Vector3(xx+side*.53f,spring-.68f,z+1.16f),
                         new Vector3(1.96f,1.88f,1.73f),2);
                Outcrop(xx+side*1.15f,z-2.45f,2.48f,4.36f,3);
                Outcrop(xx+side*1.75f,z+1.5f,2.13f,3.53f,2);
                Outcrop(xx+side*2.73f,z+3.85f,2.67f,2.24f,2);
            }
            for (int j=0;j<=10;j++)
            {
                float a = PI*j/10;
                float y = Lerp(spring,crown,Sin(a)) + R(-.16f,.16f);
                Vector3 p = new Vector3(x+radius*Cos(a),y,z+.43f*Sin(a*3.14f));
                ColonyAt(p,new Vector3(R(1.61f,2.11f),R(1.19f,1.56f),R(1.84f,2.28f)),2);
            }
        }

        void LateUpdate()
        {
            if (!observer)
            {
                var camera = Camera.main;
                if (!camera) return;
                observer = camera.transform;
            }
            if ((observer.position-last).sqrMagnitude > 1) Cull(observer.position);
        }

        void Cull(Vector3 eye)
        {
            last = eye;
            float detail = compact ? 30 : 42;
            foreach(var patch in patches.Values)
            {
                float d = (eye-patch.center).sqrMagnitude;
                patch.relief.enabled = d < 62*62;
                if (patch.life) patch.life.enabled = d < detail*detail;
            }
        }

        void OnDestroy()
        {
            foreach(var mesh in owned) Destroy(mesh);
            Destroy(surface);
            Destroy(ripples);
        }

        // Splat a periodic field of refracted rays onto a horizontal receiver.
        // Green stores a second, meandering texture for living brain coral.
        static Texture2D Irradiance()
        {
            const int w = 256, rays = w*2;
            var wave = new float[rays];
            var flux = new float[w*w];
            var map = new Color32[w*w];
            for(int i=0;i<rays;i++) wave[i]=Cos(i*Tau/rays);
            for(int j=0;j<rays;j++)
            for(int i=0;i<rays;i++)
            {
                float a = wave[(5*i+3*j)&511], b = wave[(3*i-7*j)&511];
                float c = wave[(10*i-j)&511], d = wave[(7*i+9*j)&511];
                float longWave = wave[(i+2*j)&511], crossSwell = wave[(2*i-j)&511];
                float x = i*.5f + 5.7f*a + 2.78f*b + 2.54f*c + 1.56f*d + 4*longWave + 8*crossSwell;
                float y = j*.5f + 3.4f*a - 6.47f*b - .25f*c + 2f*d + 8*longWave - 4*crossSwell;
                int u=FloorToInt(x), v=FloorToInt(y), l=u&255, r=(u+1)&255;
                int row=(v&255)*w, next=((v+1)&255)*w;
                x-=u; y-=v;
                flux[row+l]+=(1-x)*(1-y);
                flux[row+r]+=x*(1-y);
                flux[next+l]+=(1-x)*y;
                flux[next+r]+=x*y;
            }
            for(int y=0;y<w;y++)
            for(int x=0;x<w;x++)
            {
                float a=x*Tau/w, b=y*Tau/w;
                float fold = Sin(8*a+2.8f*Sin(b*3)+1.7f*Cos(2*a-4*b)+Cos(a*3+3*b));
                int k=x+y*w;
                map[k] = new Color32((byte)(255*Clamp01((flux[k]-2.8f)*.073f)),
                                     (byte)(255*SmoothStep(0,1,.64f+fold*.53f)),0,255);
            }
            var tex = new Texture2D(w,w,TextureFormat.RGBA32,true,true) {
                name = "Refracted sunlight", wrapMode=TextureWrapMode.Repeat
            };
            tex.SetPixels32(map);
            tex.Apply(true,true);
            return tex;
        }

        int Add(Vector3 p,Vector3 normal,Color c,float type=1,float glow=0,float wind=0,float u=0,float t=0)
        {
            int index = v.Count;
            v.Add(p);
            n.Add(normal);
            c.a = glow;
            colors.Add(c);
            uv.Add(new Vector4(u,t,type,wind));
            return index;
        }
        void Quad(int a,int b,int c,int d)
        {
            tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d);
        }
        void Join(int root,int sides)
        {
            for (int i=0;i<sides;i++)
            {
                int a=root+i, b=root+(i+1)%sides;
                Quad(a,b,b+sides,a+sides);
            }
        }
        MeshRenderer Flush(string title)
        {
            var m = new Mesh { name=title };
            if (v.Count>65535) m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(colors);
            m.SetUVs(0,uv);
            m.SetTriangles(tri,0);
            Bounds bounds=m.bounds;
            bounds.Expand(1f);
            m.bounds=bounds;
            m.UploadMeshData(true);
            owned.Add(m);
            var go = new GameObject(title);
            go.transform.SetParent(transform,true);
            go.AddComponent<MeshFilter>().sharedMesh=m;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=surface;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            v.Clear(); n.Clear(); uv.Clear(); tri.Clear(); colors.Clear();
            return renderer;
        }

        static Vector3 Outward(Colony c,Vector3 dir)
            => new Vector3(dir.x/c.size.x,dir.y/c.size.y,dir.z/c.size.z).normalized;

        // The corals and rock use the same weathered ellipsoid parametrization,
        // so the base of every branch sits in a crevice rather than in open water.
        static Vector3 Surface(Colony c,Vector3 dir)
        {
            float phase=c.center.x*.71f+c.center.z*1.88f;
            float relief = 1 + .084f*Sin(dir.y*13+dir.x*3+phase)*Cos(dir.z*5+phase)
                             + .071f*Sin(dir.z*7-dir.x*4+dir.y*6);
            float taper = 1 - .074f*dir.y;
            dir.x*=relief*taper;
            dir.z*=relief*taper;
            dir.y*=1.5f-.5f*Abs(dir.y);
            return c.center + Vector3.Scale(c.size,dir);
        }

        void Limestone(Colony c)
        {
            int sides = c.detail>1 ? (compact?13:16) : 10, rings = c.detail>1 ? 9 : 6;
            Color tone = Color.Lerp(Pigment(.43f,.41f,.44f),Pigment(.65f,.59f,.44f),Unit());
            for (int r=0;r<=rings;r++)
            {
                float lat=PI*(r/(float)rings-.5f);
                for (int j=0;j<sides;j++)
                {
                    Vector3 d = Radial(Tau*(j+.28f*(r%2))/sides)*Cos(lat)+Up*Sin(lat);
                    if (r==0 || r==rings) d = r==0 ? -Up : Up;
                    Vector3 normal = Outward(c,d);
                    Vector3 pos = Surface(c,d);
                    float salt = r==0 || r==rings ? 0 : R(-.058f,.058f);
                    pos += normal*salt;
                    float tint = Clamp01(.6f + d.y*.54f + R(-.1f,.12f));
                    Color algae=Color.Lerp(tone,Pigment(.36f,.57f,.43f),.23f+.21f*Sin(pos.x*2.4f+pos.y*3.6f));
                    Add(pos,(normal+Radial(j*3.17f)*salt*3f).normalized,algae*(.35f+.76f*tint),0);
                }
                if (r>0) Join(v.Count-sides*2,sides);
            }
        }

        void Populate(Colony c)
        {
            Vector3 p = c.center;
            float radius = Min(c.size.x,c.size.z);
            float size = Clamp(radius*.56f,.43f,1.39f);
            int count = c.detail==3 ? 12 : c.detail==2 ? 7 : c.detail==1 ? 3 : 1;
            if (compact && count>1) count = Max(2,RoundToInt(count*.8f));
            float rotation=R(0,Tau);
            int family=Pick(6);
            for(int j=0;j<count;j++)
            {
                float a=rotation+j*2.39996f;
                float y = .06f + .93f*((j+.67f)/count);
                Vector3 d = Radial(a)*Sqrt(1-y*y)+Up*y;
                Vector3 normal=Outward(c,d);
                Vector3 root = Surface(c,d)-normal*Min(.21f,radius*.18f);
                Vector3 dir = (normal+Up*R(.58f,1.7f)).normalized;
                float s = Min(size*R(.63f,1.39f),(-root.y-.38f)*.68f);
                if (s < .2f) continue;
                Color tone=Palette[Pick(Palette.Length)];
                int kind=(j+family)%6;
                switch(kind)
                {
                    case 0: Table(root,dir,s,tone,a); break;
                    case 1: Fan(root,dir,s*1.17f,Pick(2),a); break;
                    case 2: Antlers(root,dir,s,tone,a); break;
                    case 3: Sponges(root,dir,s*.89f,tone,a); break;
                    case 4:
                        Brain(root-normal*(s*.067f),s,tone);
                        if (c.detail>1 && !compact)
                            Fan(root,dir,s*.64f,2+(j&1),a+.74f);
                        break;
                    default:
                        int species=2+Pick(2);
                        for(int k=0;k<3;k++)
                            Fan(root,dir,s*.75f,species,a+k*2.10f);
                        break;
                }
                if (s>.79f && kind!=1 && kind!=5)
                    Reef.Register(root+dir*(s*.28f),Vector3.one*(s*.37f));
            }

            if (c.detail==0) return;
            float floor=bed(p.x,p.z);
            if (p.y-c.size.y > floor+.22f)
            {
                // Overhanging blooms on the undercut bridge of each arch.
                Vector3 hang = (Vector3.down+Radial(rotation)*.36f).normalized;
                Vector3 root = Surface(c,hang)+Up*.12f;
                if (root.y-floor>1.6f)
                    Fan(root,hang,size*R(.48f,.93f),Pick(2),rotation);
                return;
            }

            int gardens=c.detail==1 ? 2 : 6;
            for(int j=0;j<gardens;j++)
            {
                float a=rotation+j*Tau/gardens;
                Vector3 root = p+Vector3.Scale(Radial(a),c.size)*R(.95f,1.37f);
                root.y=bed(root.x,root.z)-.055f;
                if (root.y> -1.55f) continue;
                if (j==0 && (c.detail>1 || Unit()<.31f))
                    Kelp(root,Min(-root.y-.56f,R(2.41f,5.93f)),a);
                else
                {
                    float tuft=R(.31f,.82f);
                    Grass(root,tuft,a);
                    if (c.detail>1)
                    {
                        root+=Radial(a+.54f)*tuft*.68f;
                        root.y=bed(root.x,root.z)-.055f;
                        if (root.y < -1.55f) Grass(root,tuft*.71f,a+1.7f);
                    }
                }
            }
        }

        void Fan(Vector3 origin,Vector3 dir,float size,int type,float angle)
        {
            bool large=type<=1;
            Rect tile=Fans[type];
            int cols=large?(compact?4:5):3, rows=large?(compact?4:5):3;
            Vector3 side=Radial(angle+1.57f);
            Vector3 facing=Radial(angle);
            Vector3 axis=(dir+facing*(large?.22f:.67f)).normalized;
            Vector3 front=Vector3.Cross(side,axis).normalized;
            float spread=size*R(.92f,1.43f);
            float tilt=R(-.2f,.2f);
            for(int j=0;j<=rows;j++)
            for(int i=0;i<=cols;i++)
            {
                float a=i/(float)cols,t=j/(float)rows,u=a-.5f;
                float curl=size*(u*u*.47f + .045f*Sin(10*u+5*t)+tilt*t*t);
                Vector3 p=origin + side*(u*spread*(.64f+t*.48f)) + axis*(size*t) + front*curl;
                Vector3 normal=(front + Up*.64f - side*u*.48f).normalized;
                Color tint=Color.white*(.39f+.64f*t);
                int index = Add(p,normal,tint,2,large ? .094f : .02f,size*t*t*.094f,
                                Mathf.Lerp(tile.xMin,tile.xMax,a),Mathf.Lerp(tile.yMin,tile.yMax,t));
                if(i>0 && j>0) Quad(index-cols-2,index-cols-1,index,index-1);
            }
        }

        // A connected sweep with flared bases and rounded terminal buds.
        void Branch(Vector3 a, Vector3 b, Vector3 c, float size, Color baseColor, Color tip,int sides=5)
        {
            if (compact) sides--;
            Vector3 axis=(c-a).normalized;
            Vector3 side=Vector3.Cross(axis,Abs(axis.x)<.8f?Vector3.right:Up).normalized;
            Vector3 across=Vector3.Cross(axis,side);
            for(int j=0;j<4;j++)
            {
                Vector3 p = j==0?a:j==1?b:j==2?c:c+axis*(size*.52f);
                float r = size*(j==0?1.38f:j==1?.89f:j==2?.57f:.01f);
                Color tone = Color.Lerp(baseColor,tip,j==3?1:j==2?.83f:j==1?.34f:0);
                for(int k=0;k<sides;k++)
                {
                    float yaw=Tau*k/sides;
                    Vector3 normal = side*Cos(yaw)+across*Sin(yaw);
                    Add(p+normal*r, j==3?axis:normal,tone,1,j>=2?.168f:0f);
                }
                if(j>0) Join(v.Count-2*sides,sides);
            }
        }

        void Antlers(Vector3 root,Vector3 axis,float size,Color tone,float yaw)
        {
            Color tip = Color.Lerp(tone,Pigment(.99f,.82f,.66f),.51f);
            for(int i=0;i<4;i++)
            {
                float a=yaw+i*2.4f;
                Vector3 outward=Radial(a);
                float height=R(.54f,.93f)*size;
                Vector3 knee=root + (axis*.41f+outward*.23f)*height;
                Vector3 end=root+(axis+outward*R(.17f,.55f))*height;
                Branch(root,knee,end,size*.082f,tone*.33f,tip);
                for(int j=-1;j<=1;j++)
                {
                    Vector3 d=Radial(a+j*1.22f);
                    Vector3 stem=Vector3.Lerp(knee,end,R(.04f,.7f));
                    Vector3 mid=stem+(d*.16f+axis*.1f)*size;
                    Vector3 bud=mid+(axis*R(.12f,.27f)+d*.051f)*size;
                    Branch(stem,mid,bud,size*.043f,tone*.71f,tip,4);
                }
            }
        }

        void Table(Vector3 root, Vector3 axis,float size,Color tone,float yaw)
        {
            int sides=compact?14:21;
            Color lip=Color.Lerp(tone,Pigment(1,.78f,.58f),.6f);
            for(int k=0;k<3;k++)
            {
                float phase=yaw+k*2.39f;
                float height=.18f+k*.19f;
                float span=R(.43f,.65f)-.048f*k;
                Vector3 offset=Radial(phase)*.21f;
                for(int j=0;j<=4;j++)
                {
                    float r = j==0?.05f:j==1?.12f:j==2?span:j==3?span*.94f:.003f;
                    float rise = j==0?0:j==1?height*.77f:j==2?height+.03f:j==3?height+.09f:height+.013f;
                    Color tint = j==0?tone*.27f:j==1?tone*.55f:j==2?lip:j==3?tone:tone*.49f;
                    for(int i=0;i<sides;i++)
                    {
                        float a=Tau*i/sides;
                        float wave=.078f*Sin(5*a+phase)+.069f*Cos(3*a+phase)+.042f*Sin(8*a);
                        float edge=(j==2||j==3)?wave:0;
                        Vector3 radial=Radial(a);
                        Vector3 pos=axis*rise + radial*r*(1+wave) + Up*edge*.45f;
                        Vector3 normal=j<2?(radial-Up*.38f).normalized:j==2?radial:Up;
                        Add(root+size*(pos+(j==0?Vector3.zero:offset)),normal,tint,1,j==2?.24f:.04f);
                    }
                    if(j>0) Join(v.Count-sides*2,sides);
                }
            }
        }

        void Sponges(Vector3 root,Vector3 axis,float size,Color tone,float yaw)
        {
            int sides=compact?7:9;
            for(int k=0;k<4;k++)
            {
                Vector3 outwards=Radial(yaw+2.4f*k);
                Vector3 dir=(axis + outwards*.37f).normalized;
                Vector3 side=Vector3.Cross(dir,Abs(dir.x)<.85f ? Vector3.right : Up).normalized;
                Vector3 across=Vector3.Cross(side,dir);
                float h=R(.4f,.83f), radius=R(.087f,.154f);
                for(int j=0;j<6;j++)
                {
                    float t=j==0?0:j==1?.35f:j==2?.94f:j==3?1:j==4?.71f:.47f;
                    float r=radius*(j==0?.65f:j==1?1.1f:j==2?.95f:j==3?.72f:j==4?.56f:.001f);
                    Color c=j==0?tone*.47f:j==1?tone*.83f:j==2?tone:j==3?Color.Lerp(tone,Color.white,.48f):
                            j==4?tone*.27f:tone*.035f;
                    for(int i=0;i<sides;i++)
                    {
                        float angle=i*Tau/sides;
                        Vector3 normal=side*Cos(angle)+across*Sin(angle);
                        Vector3 pos=root+size*(dir*t*h+outwards*(t*.13f)+normal*r*(1+.09f*Sin(4*angle)));
                        Add(pos,j==3?dir:j>3?-normal:normal,c,1,j==3?.3f:0);
                    }
                    if(j>0) Join(v.Count-2*sides,sides);
                }
            }
        }

        void Brain(Vector3 p,float size,Color tone)
        {
            int sides=compact?11:15;
            for(int k=0;k<2;k++)
            {
                float s=size*(k==0?.51f:.32f);
                Vector3 center=p + Radial(p.z+k*2.1f)*size*(k==0?.16f:.39f);
                for(int j=0;j<=6;j++)
                {
                    float angle=PI*(j/6f-.5f);
                    for(int i=0;i<sides;i++)
                    {
                        Vector3 normal=Radial(Tau*i/sides)*Cos(angle)+Up*Sin(angle);
                        Vector3 pos=Vector3.Scale(normal,new Vector3(1,.82f,1.04f))*s;
                        Add(center+pos,normal,tone*(.44f+.51f*j/6f),3,.13f);
                    }
                    if(j>0) Join(v.Count-2*sides,sides);
                }
            }
        }

        void Kelp(Vector3 root,float length,float yaw)
        {
            // Long, buoyant stipes, with alternate twisted blades.
            int stalks=length>3.4f ? 2 : 1;
            for (int j=0;j<stalks;j++)
            {
                float angle=yaw+j*2.1f;
                Vector3 side=Radial(angle);
                float h=length*(1-.32f*j);
                const int rings=9;
                for(int i=0;i<=rings;i++)
                {
                    float t=i/(float)rings;
                    Vector3 p=root+Up*(h*t)+side*(t*h*.18f+Sin(9*t)*.085f);
                    float wind=t*t*h*.092f;
                    int first=v.Count;
                    for (int k=0;k<3;k++)
                    {
                        Vector3 normal=Radial(k*Tau/3);
                        Add(p+normal*(.026f-.018f*t),normal,Pigment(.26f,.32f,.021f),1,0,wind);
                    }
                    if (i>0)
                    {
                        for(int k=0;k<3;k++)
                        {
                            int next=(k+1)%3;
                            Quad(first-3+k,first-3+next,first+next,first+k);
                        }
                    }
                }
                for(int i=1;i<=rings;i++)
                {
                    float t=i/(float)rings;
                    Vector3 p=root+Up*(h*t)+side*(t*h*.18f+Sin(9*t)*.085f);
                    float span=Min(-p.y-.19f,R(.49f,1.23f));
                    if (span<.16f) continue;
                    Blade(p,angle+i*2.39f,span,.075f,6,
                          Pigment(.028f,.15f,.067f),Pigment(.39f,.49f,.026f),t*t*h*.092f);
                }
            }
        }

        void Grass(Vector3 p,float size,float yaw)
        {
            Color c=Color.Lerp(Pigment(.12f,.46f,.17f),Pigment(.42f,.54f,.06f),Unit());
            int count=compact?6:8;
            for(int k=0;k<count;k++)
            {
                float a=yaw+k*2.4f;
                Blade(p+Radial(a)*size*.114f,a,size*R(.53f,1.22f),size*.066f,3,
                      Pigment(.019f,.091f,.062f),c,0);
            }
        }

        void Blade(Vector3 origin,float yaw,float height,float width,int segments,
                   Color from,Color to,float baseWind)
        {
            Vector3 dir=Radial(yaw);
            float bend=R(.24f,.73f);
            float twist=R(-1.67f,1.67f);
            for(int j=0;j<=segments;j++)
            {
                float t=j/(float)segments;
                Vector3 center=origin+height*(dir*bend*t+Up*(1.18f*t-bend*t*t*.6f));
                Vector3 across=Radial(yaw+PI*.5f+t*twist);
                Vector3 normal=(Vector3.Cross(across,Up)+.68f*Up).normalized;
                float half=width*(Sin(PI*t)+.09f)*(1+.21f*Sin(18*t+yaw));
                float wind=baseWind+t*t*height*.16f;
                Color tint=Color.Lerp(from,to,t);
                int index=Add(center-half*across,normal,tint,1,0,wind);
                Add(center+half*across,normal,tint*.84f,1,0,wind);
                if(j>0) Quad(index-2,index-1,index+1,index);
            }
        }
    }
}

