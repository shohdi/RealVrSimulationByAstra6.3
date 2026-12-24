using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    public sealed partial class Expedition
    {
        const float Gravity=9.81f, JumpSpeed=4.65f;
        bool jumping;
        float verticalSpeed,ledgeGrace,plungeSpeed,plungeDepth;

        void Lookout()
        {
            if(underground)Dig();
            if(body!=null)Switch(null);
            diver=enteringWater=rising=surfaceHint=cave=airborne=false;
            feet=new Vector3(Valley.Spur,Valley.Height(Valley.Spur,104),104);
            controls.Recenter(180);
            StopMotion();
            wakes.Clear();
            hud.Say("Falls lookout   /   41 m",controls.vr?
                "Tap A, run forward and squeeze the right grip near the edge":
                "Tap Shift, run forward and press Space near the edge",6);
        }

        void TakeOff(bool jump)
        {
            jumping=true;
            // A short grace period lets the grip press arrive just after a
            // running step crosses the edge. It never grants a second jump.
            ledgeGrace=jump?0:.14f;
            verticalSpeed=jump?JumpSpeed:0;
            groundMotion=Vector3.zero;
            heave=rock=0;
        }

        void MoveInAir(float dt)
        {
            ledgeGrace=Max(0,ledgeGrace-dt);
            // Keep takeoff velocity even if the player looks down or releases
            // the stick. Only a deliberate movement can trim the trajectory.
            var input=Vector2.ClampMagnitude(controls.move,1);
            if(input.sqrMagnitude>.04f)
            {
                Vector3 wish=Heading*new Vector3(input.x,0,input.y)*(Fast?Speeds.y:Speeds.x);
                velocity=Vector3.MoveTowards(velocity,wish,dt*2.4f);
            }
            var planar=velocity*dt+controls.roomStep;
            int count=Max(1,CeilToInt((planar.magnitude+(Abs(verticalSpeed)+Gravity*dt)*dt)/.14f));
            float h=dt/count;
            planar/=count;
            var start=feet;
            for(int i=0;i<count && jumping;i++)
            {
                float dy=(verticalSpeed-.5f*Gravity*h)*h;
                verticalSpeed-=Gravity*h;
                if(Advance(planar.x,planar.z,dy))continue;
                if(Abs(planar.x)>.0001f && Advance(planar.x,0,dy))continue;
                if(Abs(planar.z)>.0001f && Advance(0,planar.z,dy))continue;
                Advance(0,0,dy);
            }
            speed=Vector3.ProjectOnPlane(feet-start,Up).magnitude/Max(.0001f,dt);
        }

        // Swept substeps use the same terrain triangles, trunks and cave
        // openings as the walking solver. Test water at foot contact first.
        bool AirStep(float x,float z,float dy,float terrain,float water,bool tunnel,float floor,float roof)
        {
            float ground=tunnel?floor:terrain;
            float next=feet.y+dy;
            bool moved=x!=feet.x || z!=feet.z;
            if(moved && (ground>feet.y+.13f || (!tunnel && next-ground<8 &&
                Forest.IsTrunk(x,z,.25f) && !Forest.IsTrunk(feet.x,feet.z,.25f))))return false;
            if(tunnel && next+EyeLevel+.18f>roof)
            {
                if(moved && feet.y+EyeLevel+.18f>roof)return false;
                verticalSpeed=Min(0,verticalSpeed);
                next=roof-EyeLevel-.18f;
            }
            cave=tunnel;
            float depth=tunnel?0:water-ground;
            bool deep=depth>=1.26f;
            float contact=deep?water:ground;
            if(next>contact || (verticalSpeed>0 && next>=ground))
            {
                feet=new Vector3(x,next,z);
                return true;
            }
            float impact=Max(0,-verticalSpeed);
            feet=new Vector3(x,contact,z);
            jumping=false;
            verticalSpeed=ledgeGrace=0;
            audioRig.Land(impact,depth>.08f);
            if(depth>.08f)wakes.Splash(feet,impact);
            if(!deep)return true;

            // Carry downward momentum through the surface, then slow against
            // water resistance. At the end of the plunge the diver can steer.
            var carry=velocity;
            StopMotion();
            diver=enteringWater=true;
            rising=false;
            waterline=water;
            plungeDepth=Clamp(impact*.115f-.35f,.55f,3.4f);
            plungeSpeed=Clamp(impact*.62f,6.5f,18f);
            thrust=Min(4.5f,carry.magnitude*.68f);
            if(carry.sqrMagnitude>.05f)course=Quaternion.LookRotation(carry,Up).eulerAngles.y;
            hud.Say("Splashdown",controls.vr?"Left stick to swim underwater   ·   B to surface":
                "W A S D to swim underwater   ·   Q to surface",3);
            return true;
        }
    }
}
