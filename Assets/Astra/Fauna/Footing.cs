using UnityEngine;
using static UnityEngine.Mathf;
using static Astra.Anatomy.Joint;

namespace Astra
{
    public sealed partial class AnimalModel
    {
        // Upper and lower terrain can occupy the same XZ in caves. Use the
        // caller's flat floor there and in a burrow, never the mountain above.
        bool terrain=true, paddling, supportValid;
        Contact[] contacts;
        Vector3 previousRoot, lastTravel, travelDirection=Vector3.forward;
        Vector3 support; // right and forward gradients, then height at the pelvis

        struct Contact
        {
            public Vector3 sole, plant, sample, direction, release;
            public Quaternion normal;
            public float lift, curl;
            public bool planted, sampled;
        }

        public void SetSurface(bool grounded, bool swimming)
        {
            if(terrain!=grounded || paddling!=swimming) supportValid=false;
            terrain=grounded;
            paddling=swimming;
        }

        void Stride(float speed,bool digging,bool firstPerson,float dt)
        {
            bool rabbit=kind==Species.Rabbit;
            float size=rabbit?.205f:rig.size;
            Vector3 origin=transform.position;
            Quaternion yaw=transform.rotation;
            Quaternion inverseYaw=Quaternion.Inverse(yaw);
            Vector3 forward=yaw*Vector3.forward, right=yaw*Vector3.right;
            Vector3 travel=origin+(firstPerson?forward*rig.eye.z:Vector3.zero);
            Vector3 delta=travel-lastTravel;
            delta.y=0;
            lastTravel=travel;
            if ((origin-previousRoot).sqrMagnitude>4 || delta.sqrMagnitude>4) supportValid=false;
            previousRoot=origin;
            if (!supportValid) travelDirection=Vector3.forward;
            else if (delta.sqrMagnitude>.000001f)
            {
                Vector3 local=inverseYaw*delta.normalized;
                travelDirection=Vector3.Lerp(travelDirection,local,1-Exp(-dt*18));
            }

            var pads=firstPerson ? rig.nearFeet : distant ? rig.farFeet : rig.feet;
            float run=InverseLerp(rabbit?1.2f:2,rabbit?3.6f:6,Abs(speed));
            if(firstPerson)run=Min(run,.48f+.52f*boost);
            float rate=rabbit?Lerp(2.18f,4.1f,run):Lerp(1.33f,2.92f,run);
            if(digging)rate=4.9f;
            if(paddling)rate=(rabbit?2.45f:1.34f)+effort*.62f;
            float cadence=rate*(digging || paddling?1:Max(.24f,Sqrt(effort)));
            phase=Repeat(phase+dt*2*PI*cadence,2*PI);
            float duty=rabbit?.41f:Lerp(.6f,.245f,run);
            float reach=Min(size*(rabbit?.46f:.44f),Max(0,speed)*duty/(2*cadence));
            float cycle=phase/(2*PI);
            float hop=rabbit&&!digging ? Max(0,Sin(PI*InverseLerp(.6f,1,cycle)))*effort : 0;
            float bob=hop*.047f;
            if(!rabbit)bob=effort*size*Lerp(.015f*Cos(2*phase),.039f*Sin(phase),run);
            bob+=(1-effort)*Sin(age*2.47f)*.009f*size;
            if(digging) bob=-.012f+Sin(phase)*.008f;
            if(paddling) bob=size*(.021f*Sin(phase*2)+.008f*Sin(age*3));
            if(firstPerson) bob*=.58f;

            for(int i=0;i<4;i++)
            {
                bool front=i<2, left=(i&1)==0;
                bool extended=front && firstPerson;
                float side=left?-1:1;
                Vector3 rest=pads[i].center;
                float offset=rabbit ? (front?0:-.19f) :
                    (front?0:.5f)+(left?0:Lerp(.5f,.16f,run));
                if(extended && !rabbit)offset=left?0:.5f;
                float progress=Repeat(cycle+offset,1);
                bool stance=progress<duty;
                float swing=InverseLerp(duty,1,progress);
                float distance=extended?Min(reach,rig.eye.y*.16f):reach;
                float stroke=stance ? 1-2*progress/duty : -Cos(PI*swing);
                float lift=Sin(PI*swing)*size*effort*Lerp(.089f,.201f,run);
                float curl=lift/size*68*Cos(PI*swing);
                Vector3 action=travelDirection*(distance*stroke);
                action.x*=.72f;
                if(rabbit)lift+=.035f*hop;
                if(digging && front)
                {
                    float angle=phase+(left?PI:0);
                    action=P(0,0,.057f*(1+Cos(angle)));
                    lift=firstPerson?.059f*(1+Cos(angle+.72f)):.038f*Max(0,-Sin(angle));
                    curl=17*Sin(angle);
                }
                if(paddling)
                {
                    // Reach, press down and back, then fold the wrist under
                    // the chest on recovery. Hind feet kick behind the pelvis.
                    float angle=phase+(left?0:PI)+(front?0:PI*.68f);
                    float push=Sin(angle);
                    float power=.63f+.37f*effort;
                    float radius=extended?.218f:front?.34f:.25f;
                    float bias=extended?.098f:front?.14f:-.21f;
                    action=P(side*(.038f+.077f*Max(0,push)),0,bias+radius*power*Cos(angle))*size;
                    lift=size*((front?.286f:.36f)-.124f*push*power+.078f*Max(0,-push));
                    curl=(front?15:28)+34*push;
                }

                ref Contact c=ref contacts[i];
                c.lift=lift;
                c.curl=curl;
                Vector3 p=rest+action;
                p.y=0;
                Vector3 groundSite=origin+yaw*p;
                // Keep a planted foot still in world space through the stance.
                // At sprint speed, cap correction so a step cannot stretch the leg.
                bool track=!digging && !paddling && !distant && !extended && speed>.1f;
                Vector3 correction=Vector3.zero;
                if(track && supportValid && stance && c.planted)
                {
                    correction=c.plant-groundSite;
                    correction.y=0;
                    correction=Vector3.ClampMagnitude(correction,size*.095f);
                }
                // Carry the last bit of correction into toe-off, then blend
                // it away by mid-swing, avoiding a snap when turning.
                if(!track || !supportValid || stance)c.release=correction;
                else if(swing<.5f)correction=c.release*(1-SmoothStep(0,1,swing*2));
                if(correction.sqrMagnitude>0)
                {
                    groundSite+=correction;
                    p+=inverseYaw*correction;
                }
                c.plant=groundSite;
                c.planted=track && stance;
                if(terrain && !digging && !paddling)
                {
                    Probe(ref c,pads[i],groundSite,right,forward);
                    float floor=c.sample.y-origin.y;
                    // A cliff beyond the leg's reach cannot pull the skeleton
                    // onto the top of a waterfall or through a cavern roof.
                    float range=size*(firstPerson?1.65f:.88f);
                    p.y=Clamp(floor,-range,range);
                }
                else
                {
                    c.normal=Quaternion.identity;
                    c.sampled=false;
                }
                c.sole=p;
            }

            // The body follows the plane under the footprint. The view and
            // world-space root stay under the locomotion controller's control.
            Vector3 plane=terrain && !paddling && !digging ? SupportPlane(size) : Vector3.zero;
            float blend=supportValid?1-Exp(-dt*18):1;
            support=Vector3.Lerp(support,plane,blend);
            supportValid=true;
            float pitch=-Atan(support.y)*Rad2Deg;
            float bank=Atan(support.x)*Rad2Deg;
            if(paddling)
            {
                pitch=-7+2*Sin(phase*2);
                bank=3.6f*Sin(phase);
            }
            Quaternion rotation=Quaternion.Euler(pitch,0,bank);
            Vector3 spine=rig.pivot[0]+Vector3.up*(support.z+bob);
            Bone(Spine).SetLocalPositionAndRotation(spine,rotation);
            Bone(Tail).localRotation=Quaternion.Euler((paddling?-21:-3)+5*Sin(age*3.6f),
                (rabbit?5:17)*Sin(age*2.36f),5*Cos(phase)*effort);
            Bone(TailEnd).localRotation=Quaternion.Euler(7*Cos(age*2.7f),22*Sin(age*2.36f-.9f),0);
            Quaternion inverse=Quaternion.Inverse(rotation);
            for(int i=0;i<4;i++)
            {
                ref Contact c=ref contacts[i];
                int index=(int)LeftArm+i*4;
                Vector3 goal=c.sole;
                goal.y+=c.lift-.003f*size;
                Quaternion footAngle=inverse*c.normal*Quaternion.Euler(c.curl,0,0);
                // The measured pad is a different point from the ankle. Rotate
                // around the real contact, including the forward first-person offsets.
                Vector3 ankleToSole=pads[i].center-rig.pivot[index+3];
                Vector3 paw=rig.pivot[0]+inverse*(goal-spine)-footAngle*ankleToSole;
                bones[index+3].SetLocalPositionAndRotation(paw-rig.pivot[0],footAngle);
                if(!firstPerson || i>=2)PlaceLeg(index,i<2,paw);
            }
        }

        void Probe(ref Contact c,Anatomy.Sole pad,Vector3 site,Vector3 right,Vector3 forward)
        {
            if (supportValid && c.sampled && (distant || (c.direction-forward).sqrMagnitude<.0004f) &&
                Abs(c.sample.x-site.x)<.0001f && Abs(c.sample.z-site.z)<.0001f) return;
            c.sample=site;
            c.direction=forward;
            c.sample.y=Valley.Height(site.x,site.z);
            c.sampled=true;
            if(distant)
            {
                c.normal=Quaternion.identity;
                return;
            }
            float x=site.x, z=site.z;
            Vector3 side=right*pad.width, tip=forward*pad.length;
            float left=Valley.Height(x-side.x,z-side.z), r=Valley.Height(x+side.x,z+side.z);
            float heel=Valley.Height(x-tip.x,z-tip.z), toe=Valley.Height(x+tip.x,z+tip.z);
            float dx=Clamp((r-left)/(2*pad.width),-1.26f,1.26f);
            float dz=Clamp((toe-heel)/(2*pad.length),-1.26f,1.26f);
            c.normal=Quaternion.FromToRotation(Vector3.up,P(-dx,1,-dz));
            // At a triangle boundary prefer slight embed to daylight below a toe.
            float midpoint=(left+r+heel+toe)*.25f;
            c.sample.y+=Clamp((midpoint-c.sample.y)*.5f,-pad.length*.083f,0);
        }

        Vector3 SupportPlane(float size)
        {
            Vector3 a=contacts[0].sole,b=contacts[1].sole,c=contacts[2].sole,d=contacts[3].sole;
            Vector3 span=a+b-c-d;
            Vector3 width=b+d-a-c;
            // Fit both axes together. During a turn the stride can cross the
            // fall line, so the diagonal spacing changes with each step.
            float determinant=Max(.08f*size*size,width.x*span.z-span.x*width.z);
            float grade=(span.y*width.x-width.y*span.x)/determinant;
            float bank=(width.y*span.z-span.y*width.z)/determinant;
            if(distant)
            {
                // Reuse this plane for the four pads without another sixteen
                // height queries. Torso roll is limited separately below.
                Quaternion normal=Quaternion.FromToRotation(Vector3.up,
                    P(-Clamp(bank,-1.26f,1.26f),1,-Clamp(grade,-1.26f,1.26f)));
                for(int i=0;i<4;i++)contacts[i].normal=normal;
            }
            grade=Clamp(grade,-.61f,.61f);
            bank=Clamp(bank,-.26f,.26f);
            Vector3 mean=(a+b+c+d)*.25f;
            float y=mean.y-mean.x*bank-mean.z*grade;
            return P(bank,grade,Clamp(y,-size*.78f,size*.78f));
        }

        // Solve both segments in the plane containing the wrist and shoulder.
        // A forward-facing knee and a backward-facing elbow remain distinct
        // even when the leg reaches sideways across a bank.
        void PlaceLeg(int index,bool front,Vector3 paw)
        {
            Vector3[] v=rig.pivot;
            Vector3 hip=v[index], knee=v[index+1], ankle=v[index+2], foot=v[index+3];
            float a=(knee-hip).magnitude,b=(ankle-knee).magnitude;
            Vector3 wrist=paw+ankle-foot;
            hip.z+=(paw.z-foot.z)*.25f;
            hip.x+=(paw.x-foot.x)*.13f;
            Vector3 axis=wrist-hip;
            float len=Clamp(axis.magnitude,Abs(a-b)+.0001f,a+b-.0001f);
            axis.Normalize();
            hip=wrist-axis*len;
            float along=(a*a-b*b+len*len)/(2*len);
            float offset=Sqrt(Max(0,a*a-along*along));
            Vector3 bend=Vector3.ProjectOnPlane(Vector3.forward,axis).normalized;
            Vector3 hinge=hip+axis*along+bend*(front?-offset:offset);
            SetSegment(index,hip,hinge);
            SetSegment(index+1,hinge,wrist);
            SetSegment(index+2,wrist,paw);
        }

        void SetSegment(int index,Vector3 start,Vector3 end)
        {
            bones[index].SetLocalPositionAndRotation(start-rig.pivot[0],
                Quaternion.FromToRotation(rig.pivot[index+1]-rig.pivot[index],end-start));
        }
    }
}
