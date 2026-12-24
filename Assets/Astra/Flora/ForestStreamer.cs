using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astra
{
    public static class Forest
    {
        // Store trunks independently of the visual LOD so collision is stable during flight.
        static readonly Dictionary<Vector2Int, List<Vector3>> trunks = new();

        static int Cell(float p) => Mathf.FloorToInt(p * .125f);

        internal static void AddTrunk(Vector3 position, float radius)
        {
            var key = new Vector2Int(Cell(position.x), Cell(position.z));
            if (!trunks.TryGetValue(key, out var list))
                trunks[key] = list = new List<Vector3>(2);
            list.Add(new Vector3(position.x, radius, position.z));
        }

        public static bool IsTrunk(float x, float z, float radius)
        {
            float reach = radius + .8f;
            int maxX = Cell(x + reach), maxZ = Cell(z + reach);
            for (int i = Cell(x - reach); i <= maxX; i++)
            for (int j = Cell(z - reach); j <= maxZ; j++)
            {
                if (!trunks.TryGetValue(new Vector2Int(i, j), out var list)) continue;
                foreach (Vector3 p in list)
                {
                    float dx = p.x - x, dz = p.z - z, r = radius + p.y;
                    if (dx * dx + dz * dz < r * r) return true;
                }
            }
            return false;
        }

        public static void Grow(Transform parent, Func<float,float,float> height,
            Func<float,float,bool> allowTree, Func<float,float,bool> allowGroundCover)
        {
            trunks.Clear();
            var go = new GameObject("Astra woodland");
            go.transform.SetParent(parent, true);
            go.AddComponent<ForestStreamer>().Plant(height, allowTree, allowGroundCover);
        }
    }

    // A grove has one permanent distant silhouette mesh. Bark, boughs and ground
    // cover are regenerated from local seeds and only resident near the observer.
    internal sealed class ForestStreamer : MonoBehaviour
    {
        const int GroveSize = 36, MeadowSize = 16;
        float nearDistance, releaseDistance, meadowDistance;
        bool compact;
        static readonly Vector3 Up = Vector3.up;
        static readonly Rect Oak = Rect.MinMaxRect(.003f, .505f, .498f, .997f);
        static readonly Rect Pine = Rect.MinMaxRect(.504f, .505f, .997f, .998f);
        static readonly Rect Grass = Rect.MinMaxRect(.009f, .013f, .484f, .49f);
        static readonly Rect Fern = Rect.MinMaxRect(.512f, .01f, .997f, .485f);
        static readonly Rect FarOak = Rect.MinMaxRect(.003f, .016f, .672f, .99f);
        static readonly Rect FarPine = Rect.MinMaxRect(.685f, .016f, .995f, .989f);

        struct Tree
        {
            public Vector3 root;
            public float size, radius, width, yaw;
            public bool pine;
            public Color tint;
            public int seed;
        }

        sealed class Grove
        {
            public readonly List<Tree> trees = new();
            public Vector3 center;
            public MeshRenderer close;
            public int first, last;
            public bool distant;
        }

        // A distant patch groups up to sixteen independently streamed groves.
        // Reuse its vertex buffer. Only a change in the set of visible groves
        // requires uploading a fresh index list.
        sealed class Woodline
        {
            public readonly List<Grove> groves = new(16);
            readonly List<int> indices = new();
            MeshRenderer renderer;
            Mesh mesh;
            int[] source;
            int active = -1;

            public void Init(MeshRenderer view)
            {
                renderer = view;
                mesh = view.GetComponent<MeshFilter>().sharedMesh;
                source = mesh.triangles;
                indices.Capacity = source.Length;
            }

            public void UpdateVisibility()
            {
                int visible = 0;
                for (int i=0; i<groves.Count; i++)
                    if (groves[i].distant) visible |= 1 << i;
                if (visible == active) return;
                active = visible;
                renderer.enabled = visible != 0;
                if (visible == 0) return;
                indices.Clear();
                foreach (var grove in groves)
                    if (grove.distant)
                        for (int k=grove.first; k<grove.last; k++) indices.Add(source[k]);
                mesh.SetTriangles(indices,0,false);
            }
        }

        readonly Dictionary<Vector2Int, Grove> groups = new();
        readonly Dictionary<Vector2Int, Woodline> skylinePatches = new();
        readonly Dictionary<Vector2Int, MeshRenderer> grass = new();
        readonly List<Vector2Int> expired = new();
        readonly Batch mesh = new();
        readonly List<Mesh> owned = new();
        Func<float, float, float> height;
        Func<float, float, bool> ground;
        Material leaves, bark, skyline, herbs;
        Texture2D canopy;
        Transform observer;
        Vector3 last;
        bool queued;
        uint seed;
        float RandomValue()
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed & 0xffffff) * (1f / 16777216);
        }
        float Range(float a, float b) => a + (b - a) * RandomValue();
        static Vector3 Radial(float angle) => new(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        internal void Plant(Func<float,float,float> surface, Func<float,float,bool> treeAllowed,
                            Func<float,float,bool> groundAllowed)
        {
            height = surface;
            ground = groundAllowed;
            compact = Application.isMobilePlatform;
            mesh.Compact = compact;
            nearDistance = compact ? 49f : 59f;
            releaseDistance = compact ? 63f : 75f;
            meadowDistance = compact ? 39f : 48f;
            var shader = Resources.Load<Shader>("AstraFoliage");
            Material Make(string atlas) => new(shader) {
                name = atlas, mainTexture = Resources.Load<Texture2D>(atlas)
            };
            leaves = Make("AstraLeaves");
            herbs = Make("AstraLeaves");
            herbs.SetFloat("_Grass", compact ? 1.88f : 1f);
            bark = Make("AstraBark");
            bark.SetFloat("_Bark", 1f);
            bark.renderQueue = 2000;
            skyline = Make("AstraWoodline");
            skyline.SetFloat("_Woodline",1f);

            void PlantTree(float x, float z, bool pine, float size)
            {
                if (!treeAllowed(x, z) || Forest.IsTrunk(x, z, 2.85f)) return;
                var pos = new Vector3(x, height(x, z), z);
                var key = new Vector2Int(Mathf.RoundToInt(x / GroveSize), Mathf.RoundToInt(z / GroveSize));
                if (!groups.TryGetValue(key, out var grove)) groups.Add(key, grove = new Grove());
                float hue = RandomValue();
                Color tint = pine
                    ? Color.Lerp(new Color(.39f,.73f,.82f), new Color(.73f,.94f,.91f), hue)
                    : Color.Lerp(new Color(.55f,.88f,.73f), new Color(1f,.87f,.53f), hue);
                var tree = new Tree {
                    root = pos, pine = pine, size = size, tint = tint * Range(.76f, 1.07f),
                    radius = size * (pine ? Range(.013f,.018f) : Range(.024f,.034f)),
                    width = size * (pine ? Range(.31f,.45f) : Range(.71f,.95f)),
                    yaw = Range(0,6.28f), seed = (int)Range(1, 12000000)
                };
                grove.trees.Add(tree);
                grove.center += pos;
                Forest.AddTrunk(pos, tree.radius * 1.12f);
            }

            seed = 22913;
            PlantTree(-6, 5, false, 13.4f);
            PlantTree(6.2f, 7.3f, true, 15f);
            PlantTree(-10, -3, true, 18f);
            PlantTree(-9, 16, true, 13.4f);
            PlantTree(-14, 13, true, 16.2f);
            PlantTree(-11, 22, false, 10f);
            PlantTree(9, -6, false, 10.6f);
            PlantTree(-18, 8, false, 13f);
            PlantTree(-13, 8, true, 10f);
            PlantTree(-21, 12, true, 14f);
            PlantTree(-24, 18, false, 12f);
            PlantTree(-17, 19, true, 17f);
            PlantTree(-19, 26, true, 13f);
            PlantTree(-23, 24, true, 18f);
            PlantTree(-26, 29, false, 11.5f);
            PlantTree(28, 18, false, 12.5f);
            PlantTree(31, 22, true, 15.7f);
            PlantTree(33, 16, true, 14.6f);
            PlantTree(28, 26, true, 12.3f);

            // Moist, uneven forest patches separated by open strips of meadow.
            for (int i = 0; i < 23500; i++)
            {
                float x = Range(-310,310), z = Range(-310,310);
                if (x*x + z*z < 76) continue;
                float grove = Mathf.PerlinNoise(x * .028f + 88f, z * .028f + 63f);
                if (RandomValue() > .115f + .84f * Mathf.SmoothStep(0,1,(grove - .34f) * 3.3f)) continue;
                float altitude = height(x, z);
                bool evergreen = RandomValue() < Mathf.PerlinNoise(32 + x*.017f, 36 + z*.017f)
                    + Mathf.Clamp01((altitude - 20f) / 50f);
                float h = evergreen ? Range(8,20) : Range(6,14);
                PlantTree(x,z,evergreen,h * Mathf.Lerp(1,.6f,Mathf.InverseLerp(55,95,altitude)));
            }

            BakeAmbientShade();
            foreach (var entry in groups)
            {
                var grove = entry.Value;
                grove.center /= grove.trees.Count;
                grove.center.y += 6f;
                var key = new Vector2Int(entry.Key.x >> 2,entry.Key.y >> 2);
                if (!skylinePatches.TryGetValue(key,out var patch))
                    skylinePatches.Add(key,patch=new Woodline());
                patch.groves.Add(grove);
            }
            foreach (var patch in skylinePatches.Values)
            {
                foreach (var grove in patch.groves)
                {
                    grove.first = mesh.IndexCount;
                    foreach (Tree t in grove.trees)
                    {
                        Vector3 basePoint = t.root - Up * .28f;
                        for (int i = 0; i < 2; i++)
                        {
                            float yaw = t.yaw + i * 1.571f;
                            Vector3 axis = Up * (t.size + .28f) + Radial(yaw + 1.571f) * (.074f * t.width);
                            mesh.Card(basePoint, axis, Radial(yaw) * t.width, Up, t.pine ? FarPine : FarOak,
                                      t.tint * .76f, t.tint, 0);
                        }
                        mesh.Crown(t);
                    }
                    grove.last = mesh.IndexCount;
                }
                patch.Init(Bake("Woodline", false, skyline));
            }
            var main = Camera.main;
            if (main) observer = main.transform;
            Stream(observer ? observer.position : Vector3.zero, int.MaxValue);
        }

        // Ambient shade persists out to the horizon, beyond dynamic shadows.
        // A single lookup replaces a transparent decal draw for every tree.
        void BakeAmbientShade()
        {
            const int width = 1024;
            const float meter = width / 640f;
            var mask = new byte[width * width];
            Array.Fill(mask,(byte)255);
            foreach (var grove in groups.Values)
            foreach (var tree in grove.trees)
            {
                float x = tree.root.x*meter + width*.5f - .5f;
                float z = tree.root.z*meter + width*.5f - .5f;
                float size = (tree.width*.54f + 1.65f) * meter;
                for (int j = Mathf.FloorToInt(z-size); j <= z+size; j++)
                for (int i = Mathf.FloorToInt(x-size); i <= x+size; i++)
                {
                    if (i < 0 || i >= width || j < 0 || j >= width) continue;
                    float d2 = (x-i)*(x-i) + (z-j)*(z-j);
                    float shade = Mathf.Max(0,1 - d2/(size*size));
                    float core = Mathf.Max(0,1 - d2*.14f);
                    float value = 1 - .49f*shade*shade - .27f*core*core;
                    int index = j*width+i;
                    mask[index] = (byte)Mathf.Min(mask[index], value*255);
                }
            }
            canopy = new Texture2D(width,width,TextureFormat.R8,true,true)
            {
                name = "Canopy shade",
                wrapMode = TextureWrapMode.Clamp
            };
            canopy.SetPixelData(mask,0);
            canopy.Apply(true,true);
            Shader.SetGlobalTexture("_AstraCanopy",canopy);
        }

        void LateUpdate()
        {
            if (!observer)
            {
                var main = Camera.main;
                if (!main) return;
                observer = main.transform;
            }
            if (queued || (observer.position - last).sqrMagnitude > 2.25f)
                Stream(observer.position, 2);
        }

        static Vector3 TileCenter(Vector2Int key)
            => new((key.x + .5f)*MeadowSize, 0, (key.y + .5f)*MeadowSize);

        void Stream(Vector3 eye, int budget)
        {
            last = eye;
            queued = false;
            foreach (var grove in groups.Values)
            {
                float d = (eye - grove.center).sqrMagnitude;
                if (!grove.close && d < nearDistance * nearDistance)
                {
                    if (budget-- > 0)
                    {
                        foreach (Tree t in grove.trees) DrawTree(t);
                        grove.close = Bake("Canopy", true, leaves, bark);
                    }
                    else queued = true;
                }
                else if (grove.close && d > releaseDistance * releaseDistance)
                {
                    Release(grove.close);
                    grove.close = null;
                }
                grove.distant = !grove.close && d < 325 * 325;
            }
            foreach (var patch in skylinePatches.Values) patch.UpdateVisibility();

            expired.Clear();
            foreach (var entry in grass)
            {
                Vector3 p = TileCenter(entry.Key);
                p.y = entry.Value ? entry.Value.bounds.center.y : eye.y;
                float distance = (p-eye).sqrMagnitude;
                if (distance > (meadowDistance+9)*(meadowDistance+9))
                    expired.Add(entry.Key);
                else if (entry.Value)
                    entry.Value.enabled = distance < meadowDistance*meadowDistance;
            }
            foreach (var key in expired)
            {
                if (grass[key]) Release(grass[key]);
                grass.Remove(key);
            }

            int u = Mathf.FloorToInt(eye.x / MeadowSize);
            int v = Mathf.FloorToInt(eye.z / MeadowSize);
            for (int i = u-3; i <= u+3; i++)
            for (int j = v-3; j <= v+3; j++)
            {
                var key = new Vector2Int(i,j);
                if (grass.ContainsKey(key)) continue;
                Vector3 p = TileCenter(key);
                if (Mathf.Abs(p.x)>310 || Mathf.Abs(p.z)>310) continue;
                p.y = height(p.x,p.z);
                if ((p-eye).sqrMagnitude > meadowDistance * meadowDistance) continue;
                if (budget-- <= 0) { queued = true; return; }
                Meadow(key);
                grass.Add(key, mesh.Count > 0 ? Bake("Meadow",false,herbs) : null);
            }
        }

        MeshRenderer Bake(string label, bool shadows, params Material[] materials)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, true);
            Mesh asset = mesh.Flush(label, materials[0] == skyline);
            owned.Add(asset);
            go.AddComponent<MeshFilter>().sharedMesh = asset;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        void Release(MeshRenderer renderer)
        {
            Mesh asset = renderer.GetComponent<MeshFilter>().sharedMesh;
            owned.Remove(asset);
            Destroy(asset);
            Destroy(renderer.gameObject);
        }

        void OnDestroy()
        {
            foreach (var asset in owned) Destroy(asset);
            Destroy(leaves);
            Destroy(bark);
            Destroy(herbs);
            Destroy(skyline);
            Destroy(canopy);
        }

        void DrawTree(Tree t)
        {
            seed = (uint)t.seed;
            Vector3 p = t.root;
            float h = t.size, r = t.radius;
            Understory(t);
            Vector3 sway = Radial(t.yaw) * (t.pine ? h * .022f : h * .065f);
            Vector3 fork = p + Up * (.31f * h) + sway * .3f;
            Vector3 trunkMid = p + Up * (.58f * h) - sway * .35f;
            Vector3 crown = p + Up * ((t.pine ? .98f : .84f) * h) + sway;
            var wood = Color.Lerp(new Color(.79f,.78f,.72f), new Color(.91f,.99f,.95f), RandomValue());

            mesh.Branch(p - Up * (.5f + r), p + Up * r * 1.8f, fork, r * 1.8f, r, r * .84f, 10, wood);
            mesh.Branch(fork, trunkMid, crown, r * .86f, r * .56f, .016f, 7, wood);
            for (int k = 0; k < 5; k++)
            {
                Vector3 dir = Radial(t.yaw + k * 1.256f + Range(-.4f,.4f));
                mesh.Branch(p + Up * (r * 2), p + dir * r * 1.3f, p + dir * r * Range(3f,5f) - Up * (r + .42f),
                            r * .49f, r * .62f, .02f, 4, wood * .8f);
            }
            if (t.pine)
            {
                int levels = compact ? 9 : 11;
                for (int i = 0; i < levels; i++)
                {
                    float layer = i / (levels-1f);
                    float y = .205f + layer * .76f;
                    Vector3 basePoint = y < .31f ? Vector3.Lerp(p, fork, y / .31f)
                        : y < .58f ? Vector3.Lerp(fork, trunkMid, (y-.31f)/.27f)
                        : Vector3.Lerp(trunkMid, crown, (y-.58f)/.4f);
                    float extent = t.width * .54f * (1f - .81f*layer);
                    int arms = layer < .55f ? 6 : 5;
                    float yaw = Range(0,6.28f);
                    for (int j = 0; j < arms; j++)
                    {
                        float a = yaw + j * (6.28f/arms) + Range(-.18f,.18f);
                        Vector3 radial = Radial(a);
                        Vector3 across = Radial(a+1.571f);
                        float len = extent * Range(.86f,1.16f);
                        Vector3 delta = (radial + Up * (Range(-.34f, .05f) + layer*layer * 1.55f)) * len;
                        Vector3 origin = basePoint + Up * Range(-.125f,.125f);
                        Color tint = t.tint * Range(.74f,1.06f) * (.77f + .28f*layer);
                        if (i < (compact ? 2 : 3))
                            mesh.Branch(origin, origin + delta*.34f, origin + delta*.76f - Up * .04f,
                                        r*.19f, r*.09f, .012f, 3, wood);
                        mesh.Card(origin, delta, (across + Up*Range(-.48f,.48f))*len*.95f,
                                  (radial + Up*.6f).normalized, Pine, tint*.56f,tint,.42f);
                        // Tilt an offset secondary fan to keep the bough full from below.
                        if (!compact || j%2==0 || layer>.72f)
                            mesh.Card(origin, delta * .84f + Up * len * .21f,
                                      (across*.47f + Up*.8f) * len, radial, Pine, tint*.63f,tint,.33f);
                    }
                }
                return;
            }

            // Golden-angle forks put the outer limb tips on a rounded, irregular crown.
            for (int i = 0; i < 10; i++)
            {
                float tier = i/9f;
                float a = t.yaw + 2.4f*i + Range(-.18f,.18f);
                Vector3 outward = Radial(a), side = Radial(a+1.571f);
                Vector3 start = Vector3.Lerp(fork, trunkMid, Mathf.Clamp01(1.45f*tier));
                if (tier > .69f) start = Vector3.Lerp(trunkMid, crown, (tier-.69f)*2.6f);
                Vector3 knee = start + outward * (t.width * Range(.095f,.19f)) +
                               side * Range(-r,r) + Up * h * Range(.055f,.13f);
                Vector3 end = p + Up * h * (.455f + tier*.4f + Range(-.04f,.04f))
                              + outward * (t.width * Range(.27f,.37f) * (1-tier*tier*.56f));
                mesh.Branch(start,knee,end,r*.49f,r*.29f,r*.115f,5,wood);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 dir = Radial(a + k * 1.04f + Range(-.24f,.24f));
                    Vector3 basePoint = Vector3.Lerp(knee,end,k == 0 ? .88f : Range(.19f,.76f));
                    Vector3 tip = basePoint + (dir + Up*Range(.32f,1.1f)) * (t.width * .11f);
                    Vector3 middle = Vector3.Lerp(basePoint,tip,.48f) + side*Range(-r,r)*.4f;
                    if (!compact || k!=0) mesh.Branch(basePoint,middle,tip,r*.172f,r*.105f,.014f,3,wood);
                    float spread = t.width * Range(.19f,.30f);
                    Color tint = t.tint * Range(.73f,1.09f);
                    Vector3 normal = (dir*.75f + Up * (.28f + tier*.7f)).normalized;
                    for (int j = 0; j < 3; j++)
                    {
                        float angle = a + k + j * 2.095f;
                        Vector3 axis = (Radial(angle) + Up * Range(.1f,1.35f)).normalized;
                        Vector3 span = (Radial(angle + 1.571f) + Up * Range(-.7f,.7f)).normalized;
                        mesh.Card(Vector3.Lerp(basePoint,tip,.63f), axis*spread, span*spread*1.15f,
                                  normal,Oak,tint*.52f,tint,.81f,.76f,.16f);
                    }
                }
            }
        }

        void Understory(Tree tree)
        {
            int bushes = (int)Range(2,6);
            for (int i = 0; i < bushes; i++)
            {
                Vector3 p = tree.root + Radial(tree.yaw+i*2.4f)*Range(.85f,3.6f);
                if (!ground(p.x,p.z)) continue;
                p.y = height(p.x,p.z)-.085f;
                float h = Range(.54f,1.38f);
                Color c = Color.Lerp(new Color(.37f,.58f,.47f),new Color(.68f,.79f,.41f),RandomValue());
                bool leafy = RandomValue() > .47f;
                for (int j = 0; j < 4; j++)
                {
                    float angle = tree.yaw + j * 1.571f + Range(-.35f,.35f);
                    Vector3 outwards = Radial(angle);
                    Vector3 delta = (Up * Range(.66f,1.12f) + outwards*.63f) * h;
                    Vector3 span = Radial(angle + 1.57f) * (h * 1.16f);
                    mesh.Card(p,delta,span,(Up+outwards*.37f).normalized,
                              leafy ? Oak : Fern,c*.42f,c,.29f,.45f);
                }
            }
        }

        void Meadow(Vector2Int key)
        {
            seed = (uint)(key.x * 371741 + key.y * 152489 + 94437);
            Vector3 tile = TileCenter(key);
            float hue = Mathf.PerlinNoise(57f + tile.x*.037f, 51f + tile.z*.037f);
            Color common = Color.Lerp(new Color(.85f,.76f,.44f),new Color(.33f,.66f,.41f),hue);
            int samples = compact ? 780 : 1030;
            for (int i = 0; i < samples; i++)
            {
                float x = tile.x + Range(-8,8), z = tile.z + Range(-8,8);
                float patch = Mathf.PerlinNoise(x * .277f + 19f, z * .277f + 83f);
                if (RandomValue() > .25f + patch*.96f || !ground(x,z)) continue;
                Vector3 p = new Vector3(x,height(x,z),z) - Up * .068f;
                float a = Range(0,6.28f);
                bool fern = patch > .57f && RandomValue() < .11f;
                float h = fern ? Range(.38f,.76f) : Range(.17f,.39f) * (.6f + patch*.89f);
                float spread = h * (fern ? 1.48f : Range(1.27f,2.1f));
                Color shade = fern ? new Color(.48f,.71f,.63f) : common * Range(.8f,1.25f);
                float bend = h * .59f;
                int blades = (fern || h > .36f) ? 3 : 2;
                for (int k=0; k<blades; k++)
                {
                    // Each tuft is a splayed fan with a narrow buried base.
                    // The overlapping tips cover the join even from above.
                    float angle = a + k*2.23f + Range(-.34f,.34f);
                    Vector3 outwards = Radial(angle);
                    float lean = k==0 ? Range(.05f,.23f) : Range(.35f,.76f);
                    Vector3 axis = Up*Range(.83f,1.09f) + outwards*lean;
                    Vector3 span = Radial(angle+1.57f) + Up*Range(-.24f,.24f);
                    mesh.Card(p,axis*h,span*spread,Up,fern ? Fern : Grass,
                              shade*.39f,shade,bend,fern ? .29f : .46f,.12f);
                }
                if (!fern && patch > .55f && RandomValue() < .045f)
                {
                    bool alien = RandomValue() < .16f && ground(x-.5f,z) && ground(x+.5f,z);
                    Color color = alien ? new Color(.055f,.81f,1f) : hue > .49f
                        ? new Color(1f,.66f,.085f) : new Color(.96f,.85f,.82f);
                    Bloom(p, alien ? .59f : h + .12f, a, color, alien);
                }
            }
        }

        void Bloom(Vector3 pos, float h, float yaw, Color petals, bool alien)
        {
            Color stem = alien ? new Color(.048f,.18f,.24f) : new Color(.086f,.17f,.04f);
            Vector3 center = pos + (Up + Radial(yaw)*.21f) * h;
            float radius = alien ? .09f : .043f;
            Vector3 side = Radial(yaw + 1.571f) * (radius * .12f);
            mesh.Solid(pos-side,pos+side,center+side*.56f,center-side*.56f,stem,stem);
            side = Radial(yaw) * (radius * .12f);
            mesh.Solid(pos-side,pos+side,center+side*.56f,center-side*.56f,stem,stem);
            Color core = alien ? new Color(.31f,.052f,.47f) : new Color(1f,.47f,.04f);
            int count = alien ? 8 : 6;
            for (int i=0; i<count; i++)
            {
                float angle = yaw + i * 6.283f / count;
                Vector3 dir = Radial(angle);
                Vector3 across = Radial(angle+1.571f) * radius * .24f;
                Vector3 end = center + radius*(dir + Up*(alien ? (i%2 == 0 ? 1.5f : .58f) : .31f));
                Vector3 mid = Vector3.Lerp(center,end,.63f) - Up * (.13f*radius);
                mesh.Solid(center,mid-across,end,mid+across,core,petals);
                if (!alien) continue;
                // Sweeping, glaucous blades with pale electric tips.
                Vector3 tip = pos + (dir*.25f + Up*Range(.21f,.48f));
                Vector3 bend = Vector3.Lerp(pos,tip,.48f) + Up * .125f;
                mesh.Solid(pos,bend-across*1.6f,tip,bend+across*1.6f,stem,new Color(.065f,.43f,.42f));
            }
        }

        // Reuse the working lists between tiles. One draw for the alpha atlas,
        // one for opaque bark. Only the geometry near the viewer casts shadows.
        sealed class Batch
        {
            readonly List<Vector3> points = new(), normals = new(), uv = new();
            readonly List<Color32> colors = new();
            readonly List<int> flora = new(), wood = new();
            public int Count => points.Count;
            public int IndexCount => flora.Count;
            public bool Compact { get; set; }

            void Vertex(Vector3 p, Vector3 normal, Color tint, float u, float v,
                        float flexibility = 0, float texture = 1)
            {
                points.Add(p);
                normals.Add(normal);
                tint.a = texture;
                colors.Add(tint);
                uv.Add(new Vector3(u,v,flexibility));
            }

            static void Quad(List<int> indices, int a, int b, int c, int d)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
                indices.Add(a); indices.Add(c); indices.Add(d);
            }

            // The crown is a low dome textured from the upper part of the
            // same atlas. The silhouette remains full directly beneath a bird.
            public void Crown(Tree t)
            {
                const int sides = 7;
                int center = Count;
                Rect tile = t.pine ? FarPine : FarOak;
                float u = tile.center.x, v = t.pine ? .459f : .622f;
                Vector3 peak = t.root + Up * t.size * (t.pine ? .59f : .866f);
                Vertex(peak,Up,t.tint,u,v,-1);
                for (int i=0; i<sides; i++)
                {
                    float angle = i*(6.283185f/sides);
                    Vector3 dir = Radial(t.yaw+angle);
                    float reach = t.width*((t.pine ? .42f : .49f)+.046f*Mathf.Sin(3*angle+t.yaw));
                    float level = (t.pine ? .398f : .663f) + .046f*Mathf.Sin(2*angle);
                    Vector3 p = t.root + dir*reach + Up*(level*t.size);
                    Vertex(p,(Up+dir*.76f).normalized,t.tint*.75f,
                           u+Mathf.Cos(angle)*tile.width*.514f,
                           v+Mathf.Sin(angle)*(t.pine ? .275f : .386f),-1);
                    flora.Add(center);
                    flora.Add(center+1+i);
                    flora.Add(center+1+(i+1)%sides);
                }
            }

            public void Card(Vector3 origin, Vector3 axis, Vector3 span, Vector3 normal,
                             Rect tile, Color low, Color high, float flex, float taper = 1, float curl = 0)
            {
                int n = Count;
                Vector3 half = span * .5f;
                Vertex(origin-half*taper,normal,low,tile.xMin,tile.yMin);
                Vertex(origin+half*taper,normal,low,tile.xMax,tile.yMin);
                // Offset the tips in opposite directions without adding vertices.
                // This gives each cluster a crease that catches light in flight.
                Vector3 bend = Vector3.zero;
                if (curl>0)
                {
                    bend = Vector3.Cross(span,axis).normalized*(span.magnitude*curl);
                    normal = (normal + bend*.21f).normalized;
                }
                Vertex(origin+axis+half+bend,normal,high,tile.xMax,tile.yMax,flex);
                Vertex(origin+axis-half-bend,normal,high*(1-curl),tile.xMin,tile.yMax,flex);
                Quad(flora,n,n+1,n+2,n+3);
            }

            public void Solid(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color low, Color high)
            {
                int n = Count;
                Color mid = Color.Lerp(low,high,.72f);
                Vertex(a,Up,low,0,0,0,0);
                Vertex(b,Up,mid,0,0,0,0);
                Vertex(c,Up,high,0,0,0,0);
                Vertex(d,Up,mid,0,0,0,0);
                Quad(flora,n,n+1,n+2,n+3);
            }

            public void Branch(Vector3 a, Vector3 b, Vector3 c, float r0, float r1,
                               float r2, int sides, Color tint)
            {
                if (Compact) sides = Mathf.Max(3,Mathf.RoundToInt(sides*.75f));
                Vector3 axis = (c - a).normalized;
                Vector3 side = Vector3.Cross(Mathf.Abs(axis.z) < .92f ? Vector3.forward : Up,axis).normalized;
                Vector3 front = Vector3.Cross(side,axis);
                float v1 = Vector3.Distance(a,b) * .69f;
                float v2 = v1 + Vector3.Distance(b,c) * .69f;
                int repeats = Mathf.Max(1,Mathf.RoundToInt(r1*4.5f));
                int n = Count;
                for (int i = 0; i <= sides; i++)
                {
                    float ratio = (float)i/sides;
                    float angle = ratio * 6.2831853f;
                    Vector3 normal = Mathf.Cos(angle)*side + Mathf.Sin(angle)*front;
                    float u = ratio * repeats;
                    Vertex(a + normal*r0,normal,tint*.68f,u,0);
                    Vertex(b + normal*r1,normal,tint,u,v1);
                    Vertex(c + normal*r2,normal,tint,u,v2);
                    if (i == 0) continue;
                    Quad(wood,n,n+1,n+4,n+3);
                    Quad(wood,n+1,n+2,n+5,n+4);
                    n += 3;
                }
            }

            public Mesh Flush(string label, bool dynamicIndices)
            {
                var asset = new Mesh { name = label };
                if (dynamicIndices) asset.MarkDynamic();
                if (Count > 65535) asset.indexFormat = IndexFormat.UInt32;
                asset.SetVertices(points);
                asset.SetNormals(normals);
                asset.SetColors(colors);
                asset.SetUVs(0,uv);
                asset.subMeshCount = wood.Count > 0 ? 2 : 1;
                asset.SetTriangles(flora,0,false);
                if (wood.Count > 0) asset.SetTriangles(wood,1,false);
                asset.RecalculateBounds();
                asset.UploadMeshData(!dynamicIndices);
                points.Clear(); normals.Clear(); colors.Clear(); uv.Clear();
                flora.Clear(); wood.Clear();
                return asset;
            }
        }
    }
}
