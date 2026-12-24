using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    public sealed partial class Expedition
    {
        bool Pilot => Wings || Aquatic;
        bool Fast => runLatched || controls.sprint;
        bool runLatched,braking,cruising;
        float course,nose,bank,viewBank,turnRate,thrust,heave,rock,phase,lean;
        Vector3 groundMotion;
        float immersion => Valley.Water(feet.x,feet.z)-Valley.Height(feet.x,feet.z);
        float draft => body==null?1.26f:body.Draft;
        bool Swimming => !jumping && !Pilot && !underground && !cave && immersion>=draft-.008f;
        Vector2 Speeds => diver?new Vector2(2.65f,6.1f):body?.gait??new Vector2(2.05f,6.84f);

        void StopMotion()
        {
            runLatched=cruising=braking=false;
            turnRate=thrust=nose=bank=viewBank=rock=heave=phase=0;
            jumping=false;
            verticalSpeed=ledgeGrace=plungeSpeed=plungeDepth=0;
            groundMotion=velocity=Vector3.zero;
            speed=ascend=0;
            lean=gentle?0:1;
            controls.Orient();
            course=Heading.eulerAngles.y;
            bodyRotation=Heading;
        }

        void ToggleRun()
        {
            runLatched=!runLatched;
            if(Pilot && runLatched) {cruising=true; braking=false;}
            var mode=Pilot?(runLatched?"Boost":"Cruise"):underground?(runLatched?"Fast digging":"Digging"):
                Swimming?(runLatched?"Fast swim":"Swim"):runLatched?"Run":"Walk";
            string key=controls.vr?"A":"Shift";
            hud.Say(FieldGuide.DisplayName(Form)+"   /   "+mode,
                Pilot?(controls.vr?"Right stick back to brake":"Ctrl to brake"):
                runLatched?key+" to walk":key+" to run",1.6f);
        }

        static float Stick(float axis) => Sign(axis)*InverseLerp(.14f,1,Abs(axis));

        // Bank, pitch and forward speed belong to the animal. The visor can
        // turn independently without steering a diving fish into the bottom.
        void FlyOrSwim(float dt)
        {
            bool plunging=plungeSpeed>0;
            Vector2 yoke=plunging?Vector2.zero:controls.move;
            float throttle=Stick(controls.steer.y);
            bool brake=rising || throttle<-.19f;
            if(brake)
            {
                runLatched=cruising=false;
                braking=true;
            }
            else if(throttle>.12f || controls.sprint)
            {
                cruising=true;
                braking=false;
            }
            else if(yoke.sqrMagnitude<.04f)braking=false;
            else if(!braking)cruising=true;

            float limit=Aquatic?62:55;
            float pitchRequest=-Stick(yoke.y)*limit;
            if(brake)pitchRequest=0;
            nose=Lerp(nose,pitchRequest,1-Exp(-dt*6.8f));
            float cruise=gentle?Min(Speeds.x,Aquatic?1.9f:5.2f):Speeds.x;
            float desired=cruising?(Fast?Speeds.y:cruise):0;
            float acceleration=brake ? (Aquatic?25:110) : Max(6,Speeds.y*(desired<thrust?1.7f:1.22f));
            thrust=plunging?thrust*Exp(-3.5f*dt):MoveTowards(thrust,desired,acceleration*dt);

            // Aileron input sets a roll rate. A centred stick preserves the
            // existing bank, even upside down or with the airbrake engaged.
            float stick=Stick(yoke.x);
            float rollStep=90*stick*(.55f+.45f*Abs(stick))*dt;
            if(rising)rollStep=Clamp(-bank,-140*dt,140*dt);
            float midRoll=bank+rollStep*.5f;
            if(rollStep!=0)bank=DeltaAngle(0,bank+rollStep);
            float rudder=rising || plunging?0:Stick(controls.steer.x);
            float lift=Clamp01(thrust/(cruise*.66f));
            turnRate=(Sin(midRoll*Deg2Rad)*(Aquatic?96:78)*lift+rudder*46)*(gentle?.67f:1);
            float yawStep=turnRate*dt;
            course=Repeat(course+yawStep,360);
            // Follow the entire roll in both eyes. Transition across +/-180
            // along the short arc if the level-view comfort option is changed.
            lean=MoveTowards(lean,gentle?0:1,dt*3.6f);
            viewBank=MoveTowardsAngle(viewBank,gentle?0:bank,150*dt);
            controls.Orient(yawStep,course,nose*lean*(controls.vr?.5f:.72f),viewBank);
            bodyRotation=Quaternion.Euler(-nose,course,-bank);
            Vector3 travel=bodyRotation*Vector3.forward*thrust;
            ascend=travel.y;
            if(enteringWater)ascend=Min(ascend,gentle?-1:-1.85f);
            if(plunging)
            {
                plungeSpeed=Max(1.2f,plungeSpeed*Exp(-2.15f*dt));
                ascend=-plungeSpeed;
            }
            if(rising)ascend=gentle?1.55f:Clamp((waterline+.42f-feet.y-EyeLevel)*2.3f,.78f,4.5f);
            if(Wings && !cave && thrust>.1f)
            {
                // Let a perched bird launch without a separate jump button.
                // At speed, skim the ground instead of running with folded wings.
                float clearance=feet.y-Creature.Ground(feet.x,feet.z);
                float takeoff=Min(thrust*.72f,(1.52f-clearance)*4.4f);
                if(clearance<1.52f)ascend=Max(ascend,takeoff);
            }
            velocity=new Vector3(travel.x,0,travel.z);
        }

        void Walk(float dt)
        {
            float turn=Stick(controls.steer.x);
            float request=turn*(.44f+.56f*Abs(turn))*(gentle?54:103);
            turnRate=Lerp(turnRate,request,1-Exp(-dt*13));
            controls.Orient(turnRate*dt);
            if(jumping)return;
            float target=Fast?Speeds.y:gentle?Min(1.9f,Speeds.x*.74f):Speeds.x;
            if(underground)target=Fast?3.6f:1.55f;
            else if(!cave && immersion>0)
            {
                float paddle=body==null?(Fast?3.8f:1.8f):body.SwimSpeed*(Fast?1.48f:1);
                target=Lerp(target,paddle,Valley.Step(.04f,1,immersion/draft));
            }
            var planar=Vector2.ClampMagnitude(controls.move,1);
            Vector3 desired=Heading*new Vector3(planar.x,0,planar.y)*target;
            float accel=Max(12,Speeds.y*(desired.sqrMagnitude<velocity.sqrMagnitude?2.75f:1.86f));
            if(gentle && !Fast && velocity.sqrMagnitude<16)accel=6;
            velocity=Vector3.MoveTowards(velocity,desired,dt*accel);
            ascend=0;
        }

        void StrideMotion(float dt,Vector3 from)
        {
            // Rhythmic translation only. Leave pitch, yaw and roll to the head.
            bool active=Fast && !gentle && !Swimming && !underground && speed>2.6f;
            float stride=active?InverseLerp(2.6f,Speeds.y*.78f,speed):0;
            float size=Clamp(EyeLevel,.42f,1.35f)*(controls.vr?.018f:.034f);
            rock=Lerp(rock,size*stride,1-Exp(-dt*12));
            phase=Repeat(phase+dt*PI*(Rabbit?4.25f:body==null?3.3f:3.05f),2*PI);
            float limit=Min(.085f,EyeLevel*.22f);
            heave=Clamp((heave+from.y-feet.y)*Exp(-dt*18),-limit,limit);
            float bob=rock*(Sin(phase*2)+.17f*Sin(phase*4+.3f));
            groundMotion=Up*(heave+bob)+Heading*Vector3.right*(rock*.44f*Cos(phase));
        }

        void Move(float dt)
        {
            if(controls.boost && !rising)ToggleRun();
            // Consume this press once, in the mode at the start of the frame.
            if(WantsSurface)Rise();
            else if(controls.ability && body==null && !diver)
            {
                if(Swimming)Dive();
                else if(!jumping || ledgeGrace>0)TakeOff(true);
            }
            if(Pilot)FlyOrSwim(dt); else Walk(dt);
            if(jumping)
            {
                MoveInAir(dt);
                return;
            }
            Vector3 step=(velocity+Up*ascend)*dt+controls.roomStep;
            Vector3 old=feet;
            bool divingBefore=diver;
            int slices=Max(1,CeilToInt(step.magnitude/.19f));
            step/=slices;
            for(int i=0;i<slices;i++)
            {
                if(!Advance(step.x,step.z,step.y) &&
                    (Abs(step.x)<.0001f || !Advance(step.x,0,step.y)) &&
                    (Abs(step.z)<.0001f || !Advance(0,step.z,step.y)) && Pilot)Advance(0,0,step.y);
                if(jumping || (divingBefore && !diver))break;
            }
            var actual=(feet-old)/Max(.001f,dt);
            speed=Pilot?actual.magnitude:Vector3.ProjectOnPlane(actual,Up).magnitude;
            if(!Pilot && !jumping)StrideMotion(dt,old);
        }
    }
}
