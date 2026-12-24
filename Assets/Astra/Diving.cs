using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    public sealed partial class Expedition
    {
        // Surface travel uses walking controls so continuing to push forward
        // when crossing the beach never unexpectedly puts the player under.
        bool diver, enteringWater, rising, surfaceHint;
        float waterline;
        bool Aquatic => Fish || diver;
        bool Submerged => Fish || (diver && feet.y+EyeLevel<waterline-.038f);
        // Space starts a dive at the surface, but becomes the cruise key
        // underwater. Only the VR grip is free to double as a resurfacing key.
        bool WantsSurface => diver && (controls.release || (controls.vr && controls.ability));

        void Dive()
        {
            if(body!=null || !Swimming)return;
            StopMotion();
            diver=enteringWater=true;
            rising=false;
            waterline=Valley.Water(feet.x,feet.z);
            hud.Say("Free dive",controls.vr?
                "Pull back to rise   ·   Push to dive   ·   B to surface":
                "S to rise   ·   W to dive   ·   A / D to turn   ·   Q to surface",4);
        }

        void Rise()
        {
            enteringWater=runLatched=cruising=false;
            plungeSpeed=plungeDepth=0;
            rising=true;
        }

        void FinishDive()
        {
            enteringWater=rising=diver=false;
            feet.y=Max(Valley.Height(feet.x,feet.z),waterline-1.26f);
            StopMotion();
            surfaceHint=true;
            hud.Say("At the surface",controls.vr?"Left stick to swim   ·   Right grip to dive":
                "W A S D to swim   ·   Space to dive",2.6f);
        }

        // Test the swim path at head height. In a dive, the human's feet
        // trail behind the head rather than standing 1.64 m below it.
        bool DiveStep(float x,float z,float ground,float level,float dy)
        {
            if(level!=waterline)return false;
            float old=feet.y+EyeLevel;
            if(ground>level-1.18f)
            {
                Rise();
                return false;
            }
            float bottom=ground+.64f;
            if(bottom>old+.33f && (x!=feet.x || z!=feet.z))return false;
            bool plunge=plungeSpeed>0;
            float target=Max(bottom,level-(plunge?plungeDepth:.62f));
            float ceiling=Max(level+.38f,old);
            float height=Clamp(old+dy,bottom,ceiling);
            if(plunge)height=Max(height,target);
            var point=new Vector3(x,height,z);
            if(Reef.Blocked(point,.29f) && !Reef.Blocked(feet+Up*EyeLevel,.29f))
            {
                if(rising || enteringWater)
                {
                    rising=enteringWater=false;
                    plungeSpeed=plungeDepth=0;
                    hud.Say("Reef ahead","Swim clear of the rock before changing depth.",3);
                    if(old>level-.1f)FinishDive();
                }
                return false;
            }
            feet=point-Up*EyeLevel;
            if(enteringWater && point.y<=target+.012f)
            {
                enteringWater=false;
                plungeSpeed=plungeDepth=0;
            }
            if(!enteringWater && !rising && point.y>=level-.1f && dy>0)Rise();
            if(rising && point.y>=level+.375f && Abs(DeltaAngle(viewBank,0))<1)FinishDive();
            return true;
        }
    }
}
