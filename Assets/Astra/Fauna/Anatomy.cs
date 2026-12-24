using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    // A single skinned mesh per species, with a second material for fin membranes.
    // Rest positions and small details are model-local metres.
    internal partial class Anatomy
    {
        internal enum Joint
        {
            Spine, Head, Tail, TailEnd, LeftEar, RightEar,
            LeftArm, LeftForearm, LeftWrist, LeftPaw,
            RightArm, RightForearm, RightWrist, RightPaw,
            LeftThigh, LeftShin, LeftAnkle, LeftFoot,
            RightThigh, RightShin, RightAnkle, RightFoot, Count
        }

        internal sealed class Rig
        {
            internal readonly Vector3[] pivot = new Vector3[(int)Joint.Count];
            internal readonly int[] parent = new int[(int)Joint.Count];
            internal Mesh mesh;
            internal Mesh distant;
            internal Mesh ridden;
            internal Vector3 eye;
            internal float size = 1;
            internal bool bird;
            internal bool fish;
            internal Sole[] feet, nearFeet, farFeet;
        }

        // In model coordinates. The ankle joint is well behind the pads on a
        // rabbit, and the forelimbs are extended in the first-person mesh.
        internal struct Sole
        {
            internal Vector3 center;
            internal float width, length;
        }

        Sole[] MeasureFeet()
        {
            var soles=new Sole[4];
            for(int leg=0;leg<4;leg++)
            {
                int paw=(int)Joint.LeftPaw+leg*4;
                float y=float.PositiveInfinity;
                for(int n=0;n<points.Count;n++)
                    if(weights[n].boneIndex0==paw && weights[n].weight0>.99f)
                        y=Mathf.Min(y,points[n].y);
                Vector3 min=Vector3.one*float.PositiveInfinity;
                Vector3 max=Vector3.one*float.NegativeInfinity;
                float band=rig.pivot[paw].y*.52f;
                for(int n=0;n<points.Count;n++)
                {
                    if(weights[n].boneIndex0!=paw || weights[n].weight0<.99f || points[n].y>y+band)
                        continue;
                    min=Vector3.Min(min,points[n]);
                    max=Vector3.Max(max,points[n]);
                }
                Vector3 center=(min+max)*.5f;
                center.y=y;
                soles[leg]=new Sole
                {
                    center=center,
                    width=Mathf.Max(.019f,.42f*(max.x-min.x)),
                    length=Mathf.Max(.03f,.42f*(max.z-min.z))
                };
            }
            return soles;
        }

        readonly Rig rig = new Rig();
        readonly List<Vector3> points = new List<Vector3>(9800);
        readonly List<Color32> paint = new List<Color32>(9800);
        readonly List<Vector2> strands = new List<Vector2>(9800);
        readonly List<BoneWeight> weights = new List<BoneWeight>(9800);
        readonly List<int> triangles = new List<int>(42000);
        readonly List<int> membranes = new List<int>();
        Joint joint;
        bool lowDetail;
        const int Dark = 0x1E1919, Ivory = 0xFFF4D7;
        const float Fur = .1f, Polished = .55f, Glow = 1;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Color Tint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        void Attach(Joint id, Vector3 p, Joint parent = Joint.Spine)
        {
            joint = id;
            rig.pivot[(int)id] = p * rig.size;
            rig.parent[(int)id] = (int)parent;
        }

        internal Rig Build(Species species, bool distant = false)
        {
            lowDetail = distant;
            if (species == Species.ReefTang || species == Species.Lionfish || species == Species.Moonray)
                Marine(species);
            else if (species == Species.Eagle || species == Species.Sunwing || species == Species.Kestrel)
                Raptor(species);
            else if (species == Species.Rabbit) Hare();
            else Mammal(species);

            rig.eye *= rig.size;
            var bind = new Matrix4x4[rig.pivot.Length];
            for (int i = 0; i < bind.Length; i++)
                bind[i] = Matrix4x4.Translate(-rig.pivot[i]);
            rig.mesh = Skin(species + (distant ? " silhouette" : " coat"), bind);
            if (rig.fish)
            {
                rig.ridden=rig.mesh;
                return rig;
            }
            if (!rig.bird) rig.feet=MeasureFeet();
            if (!distant)
            {
                if (rig.bird) Mantle(species);
                else
                {
                    Forelegs(species);
                    rig.nearFeet=MeasureFeet();
                }
                rig.ridden = Skin(species + " first person", bind);
            }
            return rig;
        }

        Mesh Skin(string label, Matrix4x4[] bind)
        {
            var mesh = new Mesh { name = label };
            mesh.SetVertices(points);
            mesh.SetColors(paint);
            mesh.SetUVs(0, strands);
            if (membranes.Count>0) mesh.subMeshCount=2;
            mesh.SetTriangles(triangles, 0);
            if (membranes.Count>0) mesh.SetTriangles(membranes, 1);
            mesh.bindposes = bind;
            mesh.boneWeights = weights.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }

        // The lens at the end of a real muzzle would put both forepaws behind
        // the player. Extend the wrists in the inhabited pose, keeping the
        // shoulder fixed and distributing the stride across the upper arm.
        void Forelegs(Species species)
        {
            bool rabbit = species == Species.Rabbit;
            float height = rig.eye.y;
            if (species==Species.Lion)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    joint=side<0 ? Joint.LeftPaw : Joint.RightPaw;
                    Vector3 paw=rig.pivot[(int)joint]/rig.size;
                    for(int i=0;i<4;i++)
                    {
                        float t=i-1.5f;
                        Vector3 toe=paw+P(.041f*t,-.008f,.172f-.014f*t*t);
                        Sweep(8,R(toe,.01f,0x533220),
                            R(toe+P(.002f*t,-.002f,.014f),.008f,0xA4825A),
                            R(toe+P(.004f*t,-.016f,.028f),0,0xFCDDA0));
                    }
                }
            }
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 p = points[i];
                int j = weights[i].boneIndex0;
                if (j==(int)Joint.Spine && weights[i].weight1>0 &&
                    weights[i].boneIndex1>=(int)Joint.LeftArm && weights[i].boneIndex1<=(int)Joint.RightPaw)
                    j=weights[i].boneIndex1;
                if (j >= (int)Joint.LeftArm && j <= (int)Joint.RightPaw)
                {
                    bool left = j <= (int)Joint.LeftPaw;
                    int paw = (int)(left ? Joint.LeftPaw : Joint.RightPaw);
                    Vector3 rest = rig.pivot[paw];
                    float t = Mathf.InverseLerp(height*.68f, rest.y, p.y);
                    float extend = Mathf.SmoothStep(0, 1, t);
                    float outward = (left ? -1 : 1) * height * (rabbit ? .13f : .23f);
                    float pad = Mathf.InverseLerp(rest.y*2.6f,rest.y,p.y);
                    p.x += extend * (outward + (p.x-rest.x)*(.27f+pad*.39f));
                    p.z += extend * (rig.eye.z + height*(rabbit?.06f:.175f) - rest.z + (p.z-rest.z)*.25f);
                    weights[i] = Pair(Joint.Spine, (Joint)paw, extend);
                }
                else if (j==(int)Joint.Spine && p.z>0)
                {
                    // Recess the neck so it sits outside the near field.
                    float tuck = Mathf.InverseLerp(.4f, .88f, p.z/rig.eye.z);
                    p.z -= height*.16f*tuck;
                    p.y -= height*.14f*tuck;
                }
                points[i] = p;
            }
        }

        static BoneWeight Pair(Joint a, Joint b, float t)
        {
            return t>=.5f
                ? new BoneWeight { boneIndex0=(int)b, weight0=t, boneIndex1=(int)a, weight1=1-t }
                : new BoneWeight { boneIndex0=(int)a, weight0=1-t, boneIndex1=(int)b, weight1=t };
        }

        void Add(Vector3 p, Color c, float surface, float u, float v)
        {
            points.Add(p * rig.size);
            c.a = surface;
            paint.Add(c);
            strands.Add(new Vector2(u, v));
            weights.Add(new BoneWeight { boneIndex0 = (int)joint, weight0 = 1 });
        }

        // Cross sections are smoothly shaded from the underside into the back.
        // The first and last radii may be zero for closed tips.
        readonly struct Ring
        {
            public readonly Vector3 p;
            public readonly float w, h;
            public readonly Color top, belly, ridge;
            public Ring(Vector3 p, float w, float h, int top, int belly = -1, int ridge = -1)
            {
                this.p = p;
                this.w = w;
                this.h = h;
                this.top = Tint(top);
                this.belly = Tint(belly < 0 ? top : belly);
                this.ridge = Tint(ridge < 0 ? top : ridge);
            }
        }

        static Ring R(Vector3 p, float radius, int c) => new Ring(p, radius, radius, c);
        static Ring S(float y, float z, float w, float h, int c, int belly = -1, int ridge = -1)
            => new Ring(P(0, y, z), w, h, c, belly, ridge);

        void Sweep(int n, params Ring[] rings) => Sweep(n, Vector3.right, Fur, rings);
        void Sweep(int n, Vector3 widthAxis, float surface, params Ring[] rings)
        {
            float distance = 0;
            float width = 0;
            for (int i = 0; i < rings.Length; i++) width = Mathf.Max(width, Mathf.Max(rings[i].w, rings[i].h));
            if (lowDetail)
            {
                if (width < .012f && surface != Glow) return;
                n = Mathf.Max(4, n / 2);
            }
            float strandsAcross = Mathf.Max(.3f, 15f * width);
            for (int i = 0; i < rings.Length; i++)
            {
                Ring r = rings[i];
                Vector3 direction = (rings[Mathf.Min(rings.Length-1, i+1)].p - rings[Mathf.Max(0, i-1)].p).normalized;
                Vector3 up = Vector3.Cross(direction, widthAxis).normalized;
                if (up.sqrMagnitude < .01f) up = Vector3.Cross(direction, Vector3.up).normalized;
                Vector3 across = Vector3.Cross(up, direction);
                int start = points.Count;
                if (i > 0) distance += Vector3.Distance(r.p, rings[i-1].p);
                for (int j = 0; j < n; j++)
                {
                    float u = (float)j / n;
                    float angle = u * 2 * Mathf.PI;
                    Vector3 offset = across * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    Vector3 p = r.p + across * (Mathf.Max(.00005f, r.w) * Mathf.Cos(angle))
                                    + up * (Mathf.Max(.00005f, r.h) * Mathf.Sin(angle));
                    float t = Mathf.Clamp01(.61f + offset.y * .76f);
                    Color color = Color.Lerp(r.belly, r.top, t);
                    float crest=Mathf.InverseLerp(.69f,1,offset.y);
                    color=Color.Lerp(color,r.ridge,crest*crest)*(.945f+.055f*offset.y);
                    // Mirror the strand texture at the back of the sweep to
                    // avoid a visible UV discontinuity along the closing edge.
                    float arc=.5f-Mathf.Abs(u-.5f);
                    Add(p, color, surface, arc * strandsAcross, distance * 2.5f);
                    if (i == 0) continue;
                    int a = start + j;
                    int b = start + (j + 1) % n;
                    triangles.Add(a - n); triangles.Add(b - n); triangles.Add(a);
                    triangles.Add(a); triangles.Add(b - n); triangles.Add(b);
                }
            }
        }

        void Oval(Vector3 p, float w, float h, float depth, int c, int lower = -1,
                  int n = 10, float surface = Fur, float tilt = 0)
        {
            int steps = lowDetail ? Mathf.Max(3,n/4) : Mathf.Max(4,n/2);
            var rings = new Ring[steps + 1];
            Vector3 axis = Quaternion.AngleAxis(tilt, Vector3.right) * Vector3.forward;
            for (int j = 0; j <= steps; j++)
            {
                float a = Mathf.PI * ((float)j / steps - .5f);
                float k = Mathf.Cos(a);
                rings[j] = new Ring(p + axis * (Mathf.Sin(a) * depth), w * k, h * k, c, lower);
            }
            Sweep(n, Vector3.right, surface, rings);
        }

        void Spike(Vector3 a, Vector3 b, float width, int tint, int tip, float surface = Fur)
        {
            Vector3 dir = b - a;
            Sweep(6, Mathf.Abs(dir.normalized.x) > .8f ? Vector3.forward : Vector3.right, surface,
                R(a - dir*.09f, 0, tint), R(a, width, tint), R(a + dir*.5f, width*.72f, tint), R(b, 0, tip));
        }

        void EyePair(Vector3 center, float radius, int iris, float sideways = .42f, bool slit = false)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = P(s*center.x, center.y, center.z);
                Vector3 direction = P(s*sideways, 0, 1-sideways).normalized;
                Oval(p, radius*1.18f, radius*1.04f, radius*1.14f, Dark, n: 10, surface: Polished);
                p += direction * radius * .46f;
                Oval(p, radius*.83f, radius*.84f, radius*.83f, iris, n: 10, surface: Polished);
                p += direction * radius * .48f;
                Oval(p, radius*(slit?.29f:.49f), radius*(slit?.68f:.54f), radius*.44f, 0x100E11, n: 10, surface: Polished);
                Oval(p + direction*radius*.39f + P(-.12f,.25f,0)*radius, radius*.13f, radius*.13f, radius*.13f,
                     Ivory, n: 6, surface: Glow);
            }
        }
    }
}
