using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Astra.Anatomy.Joint;

namespace Astra
{
    public enum Species { Lion, Rabbit, Eagle, Stag, Wolf, Kestrel, Sunwing, Moonrunner, ReefTang, Lionfish, Moonray }

    // One shared mesh per species, with a small independent skeleton per individual.
    // External movement supplies the velocity. Feet follow the implied ground motion,
    // while the camera mount remains stationary relative to the root.
    public sealed partial class AnimalModel : MonoBehaviour
    {
        public Vector3 Eye => rig.eye;
        public static event System.Action<float> Downstroke;
        static readonly Dictionary<Species,Anatomy.Rig> Shapes = new Dictionary<Species,Anatomy.Rig>();
        static Material plumage;
        static int cameraFrame = -1;
        static Camera observer;
        SkinnedMeshRenderer skin;
        Anatomy.Rig rig;
        Species kind;
        Transform[] bones;
        float age, phase, effort, boost, wingOpen, detailRange, elapsed;
        bool wasInFlight, distant, ridden;

        public static AnimalModel Create(Species species, Transform parent)
        {
            var body = new GameObject(species.ToString());
            body.transform.SetParent(parent, false);
            AnimalModel model = body.AddComponent<AnimalModel>();
            model.Assemble(species);
            return model;
        }

        void Assemble(Species species)
        {
            kind = species;
            if (!Shapes.TryGetValue(kind, out rig) || !rig.mesh)
            {
                rig = new Anatomy().Build(kind);
                var simplified = new Anatomy().Build(kind, true);
                rig.distant = simplified.mesh;
                rig.farFeet = simplified.feet;
                Shapes[kind] = rig;
            }
            if (!rig.fish && !rig.bird) contacts=new Contact[4];
            if (!plumage)
            {
                var shader = Resources.Load<Shader>("AstraWildlife");
                plumage = new Material(shader) { name = "Wilderness • fur and flight feathers" };
                plumage.mainTexture = StrandPattern();
                plumage.enableInstancing = true;
            }
            bones = new Transform[rig.pivot.Length];
            for (int i=0; i<bones.Length; i++)
            {
                Transform t = new GameObject(((Anatomy.Joint)i).ToString()).transform;
                int parent = rig.parent[i];
                t.SetParent(i==0 ? transform : bones[parent],false);
                t.localPosition = i==0 ? rig.pivot[i] : rig.pivot[i]-rig.pivot[parent];
                bones[i] = t;
            }
            skin = gameObject.AddComponent<SkinnedMeshRenderer>();
            if (rig.fish) skin.sharedMaterials=FishMaterials();
            else skin.sharedMaterial = plumage;
            skin.bones = bones;
            skin.rootBone = transform;
            skin.sharedMesh = rig.mesh;
            skin.quality = rig.bird ? SkinQuality.Bone1 : SkinQuality.Bone2;
            skin.shadowCastingMode = rig.fish ? ShadowCastingMode.Off : ShadowCastingMode.On;
            skin.receiveShadows = true;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            Bounds reach = rig.mesh.bounds;
            reach.Expand(rig.bird ? P(.4f,3.1f,2.3f)*rig.size : reach.size*.9f);
            if (rig.fish) reach.Expand(kind==Species.Moonray ? P(1,4.2f,1) : P(1,1,1));
            skin.localBounds = reach;
            detailRange = species==Species.Rabbit ? 10 : rig.size * 26;
            if (rig.fish) detailRange=kind==Species.Moonray ? 29 : 12;
            age = Mathf.Repeat(GetInstanceID()*.0371f,31);
            phase = age*2;
            wasInFlight = rig.bird;
            wingOpen = rig.bird?1:0;
        }

        static Texture2D StrandPattern()
        {
            // A seamless field of curved guard hairs over a short undercoat.
            // Dark roots and bright tips remain stable under minification.
            const int n=256, mask=n-1;
            var map = new Texture2D(n,n,TextureFormat.RGBA32,true,true)
            { name="Hair grain", wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Trilinear };
            var random = new System.Random(13425);
            float Next()=>(float)random.NextDouble();
            var values = new Color[n*n];
            for(int i=0;i<values.Length;i++)
                values[i]=new Color(.33f+Next()*.34f,.5f,.5f,1);
            for(int pass=0;pass<3;pass++)
            {
                int hairs=pass==0?11000:pass==1?4200:820;
                for(int i=0;i<hairs;i++)
                {
                    int x=random.Next(n), y=random.Next(n);
                    int length=pass==0?13:pass==1?41:74;
                    float drift=(Next()-.5f)*(pass==0?3:pass==1?7:17);
                    float pigment=(Next()-.5f)*.79f;
                    for(int k=0;k<length;k++)
                    {
                        float t=k/(float)length;
                        float falloff=4*t*(1-t);
                        int xx=x+Mathf.RoundToInt(drift*t*t);
                        int index=((y+k)&mask)*n+(xx&mask);
                        float delta=(pigment+(t-.5f)*.42f)*falloff;
                        if(pass==0) values[index].r+=delta;
                        else if(pass==1) values[index].g+=delta;
                        else for(int w=-2;w<=2;w++)
                            values[(index&~mask)+((xx+w)&mask)].b+=delta*.65f;
                    }
                }
            }
            map.SetPixels(values);
            map.Apply(true,true);
            return map;
        }
        static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);
        Transform Bone(Anatomy.Joint part) => bones[(int)part];

        public void Animate(float speed, bool flying, bool digging, bool firstPerson)
        {
            if (cameraFrame!=Time.frameCount)
            {
                cameraFrame=Time.frameCount;
                observer=Camera.main;
                if(observer) SortFins(observer.transform.position.y<-.05f);
            }
            // Hysteresis keeps feathers and coat detail stable near the boundary.
            float limit = detailRange * (distant ? .86f : 1);
            bool far = !firstPerson && observer &&
                       (observer.transform.position-transform.position).sqrMagnitude>limit*limit;
            if (far!=distant || firstPerson!=ridden)
            {
                supportValid=false;
                distant=far;
                ridden=firstPerson;
                skin.sharedMesh=distant ? rig.distant : ridden ? rig.ridden : rig.mesh;
                skin.quality=rig.bird ? SkinQuality.Bone1 : SkinQuality.Bone2;
            }
            elapsed+=Time.deltaTime;
            if (distant && (rig.fish || rig.bird || supportValid) && elapsed<(skin.isVisible ? 1f/32 : 1f/12)) return;
            float dt = Mathf.Min(elapsed,.1f);
            elapsed=0;
            age += dt;
            if (age > 800) age -= 754;
            effort = Mathf.MoveTowards(effort, Mathf.Clamp01(Mathf.Abs(speed)/1.65f), 7*dt);
            // Preserve a distinct faster beat above each animal's own cruise
            // speed. Smooth contact with obstructions and changes in throttle.
            Vector2 pace=Creature.SpeedsFor(kind);
            float power=Mathf.InverseLerp(pace.x,pace.y,Mathf.Abs(speed));
            boost=Mathf.MoveTowards(boost,firstPerson?power:0,5*dt);
            if (rig.fish)
            {
                Swim(speed,firstPerson,dt);
                return;
            }
            if (rig.bird) Fly(speed,flying,firstPerson,dt);
            else Stride(speed,digging,firstPerson,dt);

            bool rabbit=kind==Species.Rabbit;
            float scan=(1-effort)*Mathf.Sin(age*1.36f);
            float tilt=digging?31:rabbit?6:4;
            Transform head=Bone(Head);
            // Scaling the head subtree also tucks antlers, ears and mane into the
            // neck. The movable body and feet remain visible below the eyes.
            head.localScale = firstPerson ? Vector3.one*.0005f : Vector3.one;
            head.localRotation = Quaternion.Euler(digging?tilt:tilt*Mathf.Sin(age*2.4f),
                 (rig.bird?21:15)*scan, 2*Mathf.Sin(1.2f*age));
            if (!rig.bird)
            {
                for(int i=0;i<2;i++)
                {
                    float flick=Mathf.Pow(Mathf.Max(0,Mathf.Sin(2.6f*age+i*3.6f)),14);
                    Bone(LeftEar+i).localRotation=Quaternion.Euler((rabbit?-44*effort:0)-flick*18,0,(i==0?1:-1)*flick*12);
                }
            }
        }

        void Fly(float speed,bool flight,bool firstPerson,float dt)
        {
            float rate=kind==Species.Kestrel?4.4f:kind==Species.Sunwing?1.03f:2.13f;
            rate*=1+.21f*boost;
            float lastPhase = phase;
            phase=Mathf.Repeat(phase+dt*2*Mathf.PI*rate,Mathf.PI*2);
            // A burst shortens the glide. Animate in the body's local frame
            // so the wings continue through a complete roll with the pilot.
            float glide=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Sin(age*1.23f)*1.65f));
            glide*=Mathf.Clamp01(Mathf.Abs(speed)*.22f)*(1-.84f*boost);
            if (flight && firstPerson && lastPhase<Mathf.PI && phase>=Mathf.PI)
                Downstroke?.Invoke(1-glide);
            if (flight!=wasInFlight)
            {
                if (!flight) wingOpen=0;
                wasInFlight=flight;
            }
            wingOpen=Mathf.MoveTowards(wingOpen,flight?1:0,dt*3.2f);
            float beat=(1-glide)*(firstPerson?.46f:1);
            float lift=(firstPerson?-7:6) + Mathf.Sin(phase)*34*beat;
            float flex=-2 + Mathf.Sin(phase-1.19f)*17*beat;
            // Sweep the leading edge into peripheral vision and lower the
            // shoulders below the eyes. Keep the horizon and centre unobstructed.
            float sweep=firstPerson ? -34*wingOpen : 0;
            for (int side=-1;side<=1;side+=2)
            {
                var arm=side<0?LeftArm:RightArm;
                Bone(arm).localScale=Vector3.one*Mathf.Max(wingOpen,.0005f);
                Bone(arm).localRotation=Quaternion.Euler(-3+3*Mathf.Cos(phase)*beat,side*((1-wingOpen)*58+sweep),side*lift);
                Bone(arm+1).localRotation=Quaternion.Euler(0,side*beat*6*Mathf.Cos(phase),side*flex);
                Bone(side<0?LeftThigh:RightThigh).localRotation=Quaternion.Euler(wingOpen*72,0,0);
            }
            Bone(Tail).localRotation=Quaternion.Euler(-7+8*Mathf.Cos(phase-.41f)*beat,Mathf.Sin(age*2)*5,0);
            Bone(Spine).localPosition=rig.pivot[0]+Vector3.up*rig.size*
                (flight?.018f*Mathf.Sin(phase+.93f)*beat:.002f*Mathf.Sin(age*3));
            if (firstPerson)
            {
                float drop=Mathf.Max(.48f*rig.size,.29f);
                Bone(Spine).localPosition+=P(0,-drop*wingOpen,-.103f*rig.size);
            }
        }

    }
}
