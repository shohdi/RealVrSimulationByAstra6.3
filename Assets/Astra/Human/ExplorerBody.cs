using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Astra
{
    /// <summary>Camera-independent joints for a first-person explorer. All distances are metres.</summary>
    public sealed class ExplorerBody : MonoBehaviour
    {
        // Indices in each arm/leg group are identical on both sides.
        internal enum Joint
        {
            Hips, Shirt,
            LeftSleeve, LeftForearm, LeftPalm, LeftFingers, LeftThumb, LeftThigh, LeftCalf, LeftBoot,
            RightSleeve, RightForearm, RightPalm, RightFingers, RightThumb, RightThigh, RightCalf, RightBoot,
            Count
        }
        const int Arm=0, Forearm=1, Palm=2, Fingers=3, Thumb=4, Thigh=5, Calf=6, Boot=7;
        const float Upper=.313f, Lower=.265f, Femur=.448f, Tibia=.437f;
        static readonly Vector3 Up=Vector3.up, Right=Vector3.right, Front=Vector3.forward;
        static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);

        readonly Transform[] joint = new Transform[(int)Joint.Count];
        Mesh suit;
        Material cotton;
        Texture2D weave;
        float phase, age, paddle;
        Vector3 motion;
        bool inAir;
        int leadingSide;
        float airBlend, airTime, launch, falling, plunge, dropSpeed, landing, impact;
        Vector3 takeoff;
        bool fresh=true;

        public bool Visible
        {
            get => gameObject.activeSelf;
            set
            {
                if (value==gameObject.activeSelf) return;
                fresh=true;
                gameObject.SetActive(value);
            }
        }

        public static ExplorerBody Create(Transform parent)
        {
            var root=new GameObject("Explorer");
            root.transform.SetParent(parent,false);
            var body=root.AddComponent<ExplorerBody>();
            for(int i=0;i<body.joint.Length;i++)
            {
                var pivot=new GameObject(((Joint)i).ToString()).transform;
                pivot.SetParent(root.transform,false);
                body.joint[i]=pivot;
            }
            body.suit=new ExplorerTailor().Build();
            body.weave=ExplorerTailor.Textile();
            body.cotton=new Material(Resources.Load<Shader>("AstraExplorer")) {
                name="Twill, leather and brass", mainTexture=body.weave
            };
            var renderer=root.AddComponent<SkinnedMeshRenderer>();
            renderer.bones=body.joint;
            renderer.rootBone=root.transform;
            renderer.quality=SkinQuality.Bone2;
            renderer.sharedMesh=body.suit;
            renderer.sharedMaterial=body.cotton;
            renderer.localBounds=new Bounds(P(0,.92f,-.36f),P(2.85f,3.1f,3.7f));
            renderer.shadowCastingMode=ShadowCastingMode.On;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            return body;
        }

        void OnDestroy()
        {
            Destroy(suit);
            Destroy(cotton);
            Destroy(weave);
        }

        internal static Vector3 Rest(int id)
        {
            if(id<2) return Vector3.zero;
            int slot=(id-2)%8, side=id<(int)Joint.RightSleeve?-1:1;
            Vector3 wrist=Vector3.down*(Upper+Lower);
            switch(slot)
            {
                case Forearm: return Vector3.down*Upper;
                case Palm: return wrist;
                case Fingers: return wrist + P(0,-.092f,0);
                case Thumb: return wrist + P(-.018f*side,-.034f,.029f);
                case Calf: return Vector3.down*Femur;
                case Boot: return Vector3.down*(Femur+Tibia);
                default: return Vector3.zero;
            }
        }

        void Place(int id, Vector3 at, Quaternion rotation,float stretch=1)
        {
            joint[id].SetLocalPositionAndRotation(at,rotation);
            joint[id].localScale=P(1,stretch,1);
        }

        // Analytic two-link IK. The guide vector chooses the joint's bend
        // plane. Stretch only the small residual at full extension on slopes.
        Quaternion Chain(int id,Vector3 start,ref Vector3 end,Vector3 guide,float upper,float lower,
                         float limit,Vector3 across)
        {
            Vector3 dir=end-start;
            float dist=Max(.01f,dir.magnitude);
            dir/=dist;
            float reach=Clamp(dist,Abs(upper-lower)+.03f,(upper+lower)*limit);
            end=start+dir*reach;
            float stretch=Max(1,reach/(upper+lower-.001f));
            float a=upper*stretch,b=lower*stretch;
            float along=Clamp((a*a-b*b+reach*reach)/(2*reach),-a,a);
            Vector3 bend=Vector3.ProjectOnPlane(guide,dir);
            if (bend.sqrMagnitude<.0001f) bend=Vector3.ProjectOnPlane(Up,dir);
            Vector3 mid=start+dir*along+bend.normalized*Sqrt(Max(0,a*a-along*along));
            Quaternion upperFrame=Frame(start-mid,across);
            Quaternion lowerFrame=Frame(mid-end,across);
            Place(id,start,upperFrame,stretch);
            Place(id+1,mid,lowerFrame,stretch);
            return lowerFrame;
        }

        static Quaternion Frame(Vector3 up,Vector3 across)
        {
            Vector3 forward=Vector3.Cross(across,up);
            if(forward.sqrMagnitude<.00001f) forward=Vector3.Cross(Front,up);
            return Quaternion.LookRotation(forward,up);
        }

        public void Pose(Vector3 feet,Quaternion yaw,Vector3 velocity,float crouch,
                         bool swimming,bool cave,float dt,bool diving=false,
                         bool jumping=false,float verticalSpeed=0)
        {
            if(!Visible) return;
            dt=Clamp(dt,0,.08f);
            if(diving)
            {
                // Use the complete rotation, including inverted rolls. Keep the
                // eye fixed in world space as every local joint rotates around it.
                Vector3 pivot=Up*1.64f;
                transform.SetPositionAndRotation(feet+pivot-yaw*pivot,yaw);
                transform.localScale=Vector3.one;
                inAir=false;
                airBlend=impact=0;
                Vector3 relative=Quaternion.Inverse(yaw)*velocity;
                motion=fresh?relative:Vector3.Lerp(motion,relative,1-Exp(-9*dt));
                fresh=false;
                paddle=1;
                age+=dt;
                Dive(motion.magnitude,dt);
                return;
            }
            transform.SetPositionAndRotation(feet,yaw);
            Vector3 local=Quaternion.Inverse(yaw)*velocity;
            local.y=0;
            motion=fresh ? local : Vector3.Lerp(motion,local,1-Exp(-21*dt));
            float speed=motion.magnitude;
            float effort=SmoothStep(0,1,speed/.97f);
            float run=SmoothStep(0,1,InverseLerp(2.08f,5.95f,speed));
            float low=Clamp01(-crouch/1.16f);
            float stance=Lerp(.57f,.255f,run);
            UpdateJump(jumping,verticalSpeed,swimming,stance,dt);
            float swim=swimming && !jumping?1:0;
            paddle=fresh ? swim : MoveTowards(paddle,swim,dt*4.9f);
            fresh=false;
            age+=dt;
            float cadence=Lerp(1.14f,1.77f,run);
            phase=Repeat(phase+dt*Lerp(cadence*effort,.51f+.23f*effort,paddle)*(1-airBlend),1);

            // Taller tracked poses scale above the ankle. Lower poses flex the 
            // knees and hips instead of shrinking the character.
            float stature=1+Max(0,crouch)/1.64f;
            transform.localScale=P(1,stature,1);
            float wave=Sin(phase*PI*2), stride=Cos(phase*PI*2);
            float breathing=Sin(age*2.18f)*.0038f;
            float bounce=-Sin(phase*PI*4)*Lerp(.014f,.037f,run)*effort*(1-airBlend);
            float brace=impact*Sin(PI*Clamp01(landing/.205f));
            float tuck=airBlend*(1-falling);
            bounce-=(.033f*tuck+.071f*brace);
            float hipHeight=.923f-.685f*low+bounce*(1-low)-run*.029f
                          +.026f*(1-effort)*(1-low);
            float setback=.103f+low*low*.476f+.042f*tuck+.023f*brace;
            Vector3 hips=P(.012f*wave*effort,hipHeight,-setback);
            hips=Vector3.Lerp(hips,P(.017f*wave,.99f,-.56f),paddle);
            float shoulderTwist=wave*effort*(5.5f+run*5f);
            shoulderTwist=Lerp(shoulderTwist,-leadingSide*launch*8f*(1-falling),airBlend);
            Quaternion waist=Quaternion.Euler(0,-shoulderTwist*.52f,effort*stride*1.5f);
            Quaternion chest=Quaternion.Euler(Lerp(1.2f+low*50f+run*4f+4*tuck+3*brace,51f,paddle),
                                              shoulderTwist*(1-paddle),wave*(effort*2+paddle*5));
            // Keep the upper chest well behind the pupil as the headset drops.
            float shirtScale=Lerp(1-.36f*low,1,paddle);
            Vector3 spine=hips+P(0,breathing,-.092f-low*.055f-run*.048f);
            Place((int)Joint.Hips,hips,waist);
            Place((int)Joint.Shirt,spine,chest,shirtScale);
            Vector3 dir=speed>.01f ? motion/speed : Front;

            for(int side=-1;side<=1;side+=2)
            {
                int id=side<0 ? (int)Joint.LeftSleeve : (int)Joint.RightSleeve;
                float cycle=Repeat(phase+(side>0?.5f:0),1);
                Vector3 hip=hips+waist*P(.096f*side,0,0);
                Leg(id,side,hip,feet,yaw,dir,speed,effort,run,low,cycle,cadence,stance,
                    cave,swimming,stature);
                Vector3 shoulder=spine+chest*P(side*.195f,.425f*shirtScale,.006f);
                Reach(id,side,shoulder,cycle,effort,run,low,dir);
            }
        }

        void UpdateJump(bool jumping,float verticalSpeed,bool swimming,float stance,float dt)
        {
            if(fresh)
            {
                inAir=false;
                airBlend=impact=0;
            }
            if(jumping)
            {
                if(!inAir)
                {
                    // Continue the last stride instead of switching the lead foot.
                    leadingSide=Repeat(phase-.5f*stance,1)<.5f ? 1 : -1;
                    takeoff=Vector3.ClampMagnitude(motion/6.84f,1);
                    launch=takeoff.magnitude;
                    airTime=impact=0;
                }
                airTime+=dt;
                dropSpeed=Max(0,-verticalSpeed);
                falling=SmoothStep(0,1,InverseLerp(1.2f,-5.4f,verticalSpeed));
                plunge=SmoothStep(0,1,InverseLerp(5f,13f,dropSpeed));
            }
            else
            {
                if(inAir)
                {
                    landing=0;
                    impact=Clamp01(dropSpeed/7);
                }
                landing+=dt;
                if(swimming || landing>.205f) impact=0;
            }
            inAir=jumping;
            float target=jumping?1:0;
            airBlend=fresh?target:MoveTowards(airBlend,target,dt*(jumping?7.5f:9f));
        }

        // Drive the lead knee up while the trailing heel comes through.
        // With increasing fall speed both boots settle beneath the pelvis.
        void JumpFeet(int side,float low,ref Vector3 ankle,ref float pitch)
        {
            bool lead=side==leadingSide;
            float tuck=1-falling;
            float gather=SmoothStep(0,1,airTime/.34f);
            float split=(lead ? .28f : -.37f)*tuck*(1-.55f*gather);
            float rise=(lead ? .22f+.084f*launch : .123f+.047f*launch)+.077f*gather;
            float outwards=.157f+low*.11f+.049f*falling-.066f*plunge;
            float height=.118f+tuck*rise*(1-.81f*low)+.039f*plunge;
            float stagger=(lead ? 1 : -1)*.059f*(1-plunge);
            Vector3 target=P(side*outwards+takeoff.x*split*.23f,height,
                             takeoff.z*split+stagger-.054f*tuck);
            ankle=Vector3.Lerp(ankle,target,airBlend);
            pitch=Lerp(pitch,Lerp(lead?-8f:32f,-3f+14f*plunge,falling),airBlend);
        }

        Vector3 JumpReach(int side,float low)
        {
            // Opposite arm leads, then both arms open for balance. The small
            // phase lag between the wrists persists during a long cliff drop.
            float drive=(side==leadingSide ? -1:1)*launch*(1-falling);
            float floatTime=airTime*4.3f+side*.74f;
            float sweep=.5f+.5f*Sin(floatTime);
            float width=.117f+.084f*falling+.041f*sweep-.094f*drive;
            float lift=-.131f+.16f*falling+.128f*drive+.055f*Sin(floatTime);
            float reach=.321f+.207f*drive+.149f*falling+.042f*Cos(floatTime);
            return P(side*width,lift*(1-low)-.125f*low,reach);
        }

        // One continuous cycle in shoulder space. Each key holds lateral
        // reach, height, forward reach, and hand pitch in degrees. The relaxed
        // recovery stays under the surface instead of lifting above the head.
        static readonly Vector4[] Stroke =
        {
            new(.016f, .059f, .571f,-88),
            new(.048f, .019f, .548f,-78),
            new(.111f,-.154f, .415f,-54),
            new(.097f,-.384f,-.125f, -9),
            new(.091f,-.157f,-.519f, 34),
            new(.173f,-.214f,-.103f,-28),
            new(.123f,-.117f, .391f,-65),
            new(.042f, .019f, .549f,-81)
        };

        static Vector4 StrokeAt(float cycle)
        {
            float u=cycle*8;
            int i=FloorToInt(u);
            float t=u-i;
            Vector4 a=Stroke[(i+7)&7], b=Stroke[i&7], c=Stroke[(i+1)&7], d=Stroke[(i+2)&7];
            return b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
        }

        void Dive(float speed,float dt)
        {
            float power=SmoothStep(0,1,InverseLerp(.08f,1.45f,speed));
            float sprint=SmoothStep(0,1,InverseLerp(1.45f,5.8f,speed));
            phase=Repeat(phase+dt*(.24f+.33f*power+.33f*sprint),1);
            float stroke=phase*2*PI;
            float roll=Cos(stroke)*power;
            Quaternion shirt=Quaternion.Euler(81f+1.5f*Sin(stroke*2),roll*6f,0);
            Quaternion pelvis=Quaternion.Euler(81,roll*2.8f,0);
            Vector3 shoulders=P(.008f*Sin(stroke),1.456f+.009f*Sin(stroke*2),-.134f);
            Vector3 hips=shoulders-shirt*(Up*.425f);
            Place((int)Joint.Hips,hips,pelvis);
            Place((int)Joint.Shirt,hips,shirt);
            for(int side=-1;side<=1;side+=2)
            {
                int id=side<0?(int)Joint.LeftSleeve:(int)Joint.RightSleeve;
                float cycle=Repeat(phase+(side>0?.5f:0),1);
                float kick=Sin(stroke*2+.73f)*side;
                Vector3 hip=hips+pelvis*P(.096f*side,0,0);
                Vector3 ankle=hip+P(.041f*side,-.084f+kick*(.063f+.119f*power),
                                    -.862f+.037f*power*Max(0,kick));
                Chain(id+Thigh,hip,ref ankle,Vector3.down,Femur,Tibia,1.015f,Right);
                Place(id+Boot,ankle,Quaternion.Euler(161+kick*11,side*6,0));
                Vector3 shoulder=shoulders+shirt*P(side*.195f,0,0);
                DiveArm(id,side,shoulder,cycle,power);
            }
        }

        void DiveArm(int id,int side,Vector3 shoulder,float cycle,float power)
        {
            float beat=cycle*2*PI;
            // At rest both hands scull just inside peripheral vision.
            Vector4 idle=new(.072f+.031f*Sin(beat),-.016f+.039f*Cos(beat),
                             .495f+.036f*Cos(beat),-79+Sin(beat)*10);
            Vector4 key=Vector4.Lerp(idle,StrokeAt(cycle),power);
            Vector3 wrist=shoulder+P(side*key.x,key.y,key.z);
            Vector3 guide=P(side,.066f-.084f*Cos(beat),-.26f);
            Quaternion fore=Chain(id+Arm,shoulder,ref wrist,guide,Upper,Lower,1.003f,Right);

            // Reach with open palms, then angle the palms back on the catch.
            // Limit wrist flexion and let the forearm take most of the twist.
            float pull=Max(0,-Cos(beat))*power;
            Quaternion palm=Quaternion.Euler(key.w,-side*5f,0)*
                            Quaternion.AngleAxis(-side*(80-36*pull),Up);
            Vector3 foreAxis=fore*Vector3.down;
            Vector3 requested=palm*Vector3.down;
            Vector3 direction=Vector3.RotateTowards(foreAxis,requested,39*Deg2Rad,0);
            Quaternion hand=Quaternion.FromToRotation(requested,direction)*palm;
            Quaternion aligned=Quaternion.FromToRotation(direction,foreAxis)*hand;
            joint[id+Forearm].localRotation=Quaternion.Slerp(fore,aligned,.52f);
            Place(id+Palm,wrist,hand);
            Vector3 rest=Rest(id+Palm);
            Place(id+Fingers,wrist+hand*(Rest(id+Fingers)-rest),
                  hand*Quaternion.Euler(0,0,-side*(2.5f+12*pull)));
            Place(id+Thumb,wrist+hand*(Rest(id+Thumb)-rest),
                  hand*Quaternion.Euler(-11,-side*pull*12,side*7));
        }

        void Leg(int id,int side,Vector3 hip,Vector3 feet,Quaternion yaw,Vector3 dir,float speed,
                 float effort,float run,float low,float cycle,float cadence,float stance,
                 bool cave,bool swimming,float stature)
        {
            float halfStep=Min(.535f,speed*stance/(2*cadence))*(1-.45f*low);
            float swing=Clamp01((cycle-stance)/(1-stance));
            float lift=Sin(swing*PI);
            float travel=cycle<stance ? Lerp(halfStep,-halfStep,cycle/stance)
                                     : -halfStep*Cos(swing*PI);
            float wide=.135f+low*.11f;
            float x=side*wide+Clamp(dir.x*travel,-.108f,.108f);
            float z=.008f+.078f*(1-effort)*(1-low)+travel*dir.z;
            Vector3 ankle=P(x,.092f,z);
            float pitch=0;
            if(!cave && !swimming && !inAir)
            {
                Vector3 world=feet+yaw*ankle;
                Vector3 facing=yaw*Front;
                float floor=Valley.Height(world.x,world.z);
                float heel=Valley.Height(world.x-facing.x*.074f,world.z-facing.z*.074f);
                float toe=Valley.Height(world.x+facing.x*.18f,world.z+facing.z*.18f);
                pitch=Clamp(-Atan2(toe-heel,.254f)*Rad2Deg,-31,31);
                ankle.y+=Clamp((floor-feet.y)/stature,-.31f,.34f);
            }
            ankle.y+=lift*Lerp(.109f,.358f,run)*effort;
            pitch+=lift*(Cos(swing*PI)*25+run*33)*effort;
            float toeOut=side*(8+low*15)+dir.x*effort*19;
            Vector3 swimKick=P(side*.186f,.91f+Sin(cycle*4*PI)*.14f,-1.39f);
            ankle=Vector3.Lerp(ankle,swimKick,paddle);
            if(airBlend>0) JumpFeet(side,low,ref ankle,ref pitch);
            Vector3 guide=Vector3.Lerp(Front+Right*side*(.12f+low*1.85f),Vector3.down,paddle);
            Chain(id+Thigh,hip,ref ankle,guide,Femur,Tibia,1.155f,Right);
            Place(id+Boot,ankle,Quaternion.Euler(Lerp(pitch,103,paddle),toeOut,0));
        }

        void Reach(int id,int side,Vector3 shoulder,float cycle,float effort,float run,float low,Vector3 dir)
        {
            float pump=-Cos((cycle-.06f)*PI*2)*effort;
            if (dir.z<0) pump=-pump;
            float front=Max(0,pump);
            float relax=Sin(age*1.72f+side)*.007f;
            Vector3 relative=P(side*(.049f+low*.035f-.10f*front*run),
                               -.511f+.092f*effort+.19f*run+.114f*front,
                               .208f+relax+pump*(.251f+.079f*run)+run*.064f);
            // In a deep squat the hands come forward outside the knees.
            relative=Vector3.Lerp(relative,P(side*.115f,-.157f,.465f),low*low);
            float stroke=phase*PI*2+side*.078f;
            Vector3 scull=P(side*(.17f+.204f*Sin(stroke)),
                            -.108f+.096f*Cos(stroke+.7f),.286f+.271f*Cos(stroke));
            Vector3 wrist=shoulder+Vector3.Lerp(relative,scull,paddle);
            Vector3 guide=Vector3.Lerp(P(side*(.25f+low*.35f),-.68f,-1),
                                        P(side,-.28f,-.38f),paddle);
            if(airBlend>0)
            {
                wrist=Vector3.Lerp(wrist,shoulder+JumpReach(side,low),airBlend);
                guide=Vector3.Lerp(guide,P(side*.76f,-.53f,-.38f),airBlend);
            }
            Quaternion fore=Chain(id+Arm,shoulder,ref wrist,guide,Upper,Lower,1.02f,Right);
            // Local +Z follows the thumb, and the palm faces the thigh at rest.
            Quaternion hand=fore*Quaternion.Euler(-6+12*run,side*(7-8*run),side*5);
            // Roll about the hand's own long axis after the reach. The fingers
            // skim forward along the surface and the palms push down on the pull.
            Quaternion swimHand=Quaternion.Euler(-83+Cos(stroke)*13,side*(23*Sin(stroke)-13),0)
                                *Quaternion.AngleAxis(-side*80,Up);
            hand=Quaternion.Slerp(hand,swimHand,paddle);
            float curl=Lerp(12+run*42,2,paddle);
            if(airBlend>0)
            {
                float openness=SmoothStep(0,1,airTime/.44f);
                float roll=-side*(22f+openness*37f);
                Quaternion balance=fore*Quaternion.Euler(-10,roll,side*4f);
                hand=Quaternion.Slerp(hand,balance,airBlend);
                joint[id+Forearm].localRotation=fore*Quaternion.AngleAxis(.48f*airBlend*roll,Up);
                curl=Lerp(curl,4+launch*(1-openness)*22,airBlend);
            }
            Place(id+Palm,wrist,hand);
            Vector3 handRest=Rest(id+Palm);
            Place(id+Fingers,wrist+hand*(Rest(id+Fingers)-handRest),
                  hand*Quaternion.Euler(0,0,-side*curl));
            Place(id+Thumb,wrist+hand*(Rest(id+Thumb)-handRest),
                  hand*Quaternion.Euler(Lerp(0,-12,paddle),-side*run*19,side*(9-run*18)));
        }
    }
}

