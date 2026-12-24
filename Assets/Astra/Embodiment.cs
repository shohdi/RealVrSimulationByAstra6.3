using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    public sealed partial class Expedition
    {
        Traveller controls;
        WildAudio audioRig;
        ExplorerBody explorer;
        WakeTrail wakes;
        FieldGuide hud;
        Burrow warren;
        Immersion waterLight;
        Tracks tracks;
        List<Creature> herd;
        Creature body, aim;
        Quaternion bodyRotation;
        Vector3 feet, velocity;
        float ascend, speed;
        bool cave, underground, airborne, transitioning, ready, gentle;
        float EyeLevel => body==null ? 1.64f : body.model.Eye.y;
        bool Rabbit => body?.species==Species.Rabbit;
        bool Wings => body?.bird==true;
        bool Fish => body?.fish==true;
        string Form => body?.name ?? "Human";
        Quaternion Heading {
            get {
                Vector3 dir=Vector3.ProjectOnPlane(view.transform.forward,Up);
                if(dir.sqrMagnitude<.004f) dir=Vector3.Cross(view.transform.right,Up);
                return Quaternion.LookRotation(dir,Up);
            }
        }
        static readonly Vector3 Up=Vector3.up;

        void Start()
        {
            controls=new Traveller(rig,view);
            hud=new FieldGuide(view.transform,controls.vr);
            gentle=!controls.scripted && PlayerPrefs.GetInt("vesper.gentle")!=0;
            hud.Pace(gentle);
            audioRig=WildAudio.Create(view.transform);
            herd=Creature.Populate(transform);
            explorer=ExplorerBody.Create(transform);
            wakes=new WakeTrail(habitat);
            warren=Burrow.Create(transform);
            waterLight=new Immersion(habitat,view);
            tracks=new Tracks(habitat);
            Home();
            ready=true;
            if(controls.scripted)StartCoroutine(Survey());
            else hud.Say("V E S P E R    W I L D S",controls.vr ?
                "Look at an animal and press the right trigger   ·   X opens your guide" :
                "Look at an animal and click to take its form   ·   Tab opens your guide",9);
        }

        void Home()
        {
            diver=enteringWater=rising=surfaceHint=false;
            if(underground)Dig();
            if(body!=null)Switch(null);
            if(ready && !controls.scripted)
                foreach(var a in herd)a.Reset();
            feet=new Vector3(0,Valley.Height(0,0),0);
            velocity=Vector3.zero;
            ascend=speed=0;
            airborne=cave=false;
            controls.Recenter();
            StopMotion();
            wakes.Clear();
            Pose();
        }

        void OnDestroy() => controls?.Dispose();

        void LateUpdate()
        {
            if(ready && !underground)
            {
                tracks.Update(herd,body,view.transform.position);
                wakes.Draw(herd,body,feet,Swimming || (diver && !Submerged),speed,Time.deltaTime);
            }
        }

        void Update()
        {
            if(!ready || controls.scripted)return;
            controls.Read();
            if(controls.guide && !transitioning)hud.Toggle();
            if(hud.Open && controls.boost && !controls.guide && !transitioning)
            {
                hud.Toggle();
                StartCoroutine(Fade(Lookout));
            }
            if(controls.pace)
            {
                gentle=!gentle;
                PlayerPrefs.SetInt("vesper.gentle",gentle?1:0);
                PlayerPrefs.Save();
                hud.Pace(gentle);
                hud.Say(gentle?"Gentle pace":"Natural pace",
                    gentle?"Level view, slower cruise and no running shake.":"Banking and running motion restored.",2.6f);
            }
            float dt=Min(Time.deltaTime,.06f);
            if(!transitioning && !hud.Open && !controls.paused)Move(dt);
            else
            {
                if(!jumping)velocity=Vector3.zero;
                groundMotion=Vector3.zero; ascend=speed=rock=heave=turnRate=0;
                if(plungeSpeed==0)thrust=0;
                if(controls.paused)cruising=runLatched=false;
                if(hud.Open && controls.vr && !jumping && !transitioning && controls.roomStep.sqrMagnitude>0)
                    Advance(controls.roomStep.x,controls.roomStep.z,0);
            }
            Pose();
            Wildlife(dt);
            aim=underground || transitioning || hud.Open ? null : Select(view.transform.position,view.transform.forward);
            if(!transitioning)
            {
                if(controls.reset)StartCoroutine(Fade(Home));
                else if(!hud.Open)
                {
                    if(controls.release && body!=null)StartCoroutine(Fade(()=>Switch(null)));
                    else if(controls.shift && aim!=null)
                    {
                        var target=aim;
                        StartCoroutine(Fade(()=>Switch(target)));
                    }
                    else if(controls.ability && Rabbit)
                    {
                        if(underground || Diggable(feet.x,feet.z))StartCoroutine(Fade(Dig));
                        else hud.Say("Find dry soil","Leave the water, crags or cave to start a burrow.",3);
                    }
                    else if(controls.shift && !underground)
                        hud.Say("Focus on an animal","Wait for its name to appear, then select it.",2);
                }
            }
            bool surface=body==null && Swimming;
            if(surface && !surfaceHint && !transitioning)
                hud.Say("Surface swim",controls.vr?"Right grip to dive   ·   B to resurface":
                    "Space to dive   ·   Q to resurface",4);
            surfaceHint=surface && !transitioning;
            Mix();
            hud.Show(aim,Form,feet,speed,airborne,cave,underground,diver);
            hud.Motion(Pilot,Fast,Swimming,underground,speed,cruising,diver,rising,bank,jumping);
        }

        void Pose()
        {
            float height=EyeLevel;
            bool swim=Swimming;
            explorer.Visible=body==null;
            if(body!=null)
            {
                var local=body.model.Eye;
                if(!Pilot && velocity.sqrMagnitude>.05f)
                    bodyRotation=Quaternion.RotateTowards(bodyRotation,Heading,Time.deltaTime*295);
                var orientation=bodyRotation;
                Vector3 anchor=feet+Up*height-orientation*local;
                body.model.transform.SetPositionAndRotation(anchor,orientation);
                body.model.SetSurface(!Pilot && !cave && !underground && !swim,swim);
                body.model.Animate(speed,airborne,underground,true);
            }
            else
            {
                // Allow the observer to turn their head without the entire body
                // spinning underneath it. Catch up once the shoulders turn.
                float gap=Quaternion.Angle(bodyRotation,Heading);
                if(!diver && (speed>.16f || gap>36))
                    bodyRotation=Quaternion.RotateTowards(bodyRotation,Heading,Time.deltaTime*Min(235,gap*7));
                explorer.Pose(feet,bodyRotation,diver?bodyRotation*Vector3.forward*speed:velocity.normalized*speed,
                    diver?0:controls.crouch,swim || diver,cave,Min(Time.deltaTime,.06f),diver,jumping,verticalSpeed);
            }
            float lift=diver?0:controls.crouch*Min(1,height/1.64f);
            Vector3 eyes=feet+Up*(height+lift)+groundMotion;
            if(swim)eyes.y=Max(eyes.y,Valley.Water(feet.x,feet.z)+.064f);
            waterLight.Set(Submerged,eyes,diver?waterline:0);
            rig.position=eyes-rig.rotation*view.transform.localPosition;
            if(underground)warren.Dig(eyes,view.transform.forward);
        }

        void Mix()
        {
            float x=feet.x,z=feet.z;
            float falls=Vector2.Distance(new Vector2(x,z),new Vector2(Clamp(x,-26,54),Valley.Lip(x)-5));
            audioRig.Mix(Valley.RiverDistance(x,z),Max(0,z-Valley.Beach(x)),falls,cave,underground,speed,airborne,Form,Submerged,Swimming || diver,jumping,verticalSpeed);
        }

        void Wildlife(float dt)
        {
            if(underground)return;
            foreach(var a in herd)
                if(a!=body && a.Roam(dt,view.transform.position))
                    audioRig.Call(a.name,a.Center);
        }

        // Aim assistance is angular so a bird can be selected against the sky.
        // Sample the path only for plausible targets, rejecting intervening land and trunks.
        Creature Select(Vector3 origin,Vector3 ray)
        {
            Creature candidate=null;
            float score=float.PositiveInfinity;
            foreach(var a in herd)
            {
                if(a==body || !a.model.gameObject.activeInHierarchy)continue;
                Vector3 v=a.Center-origin;
                if(a.fish && !Submerged && (v.sqrMagnitude>26*26 || a.Position.y< -3.6f))continue;
                if(Submerged && !a.fish && (origin.y< -2 || v.sqrMagnitude>18*18))continue;
                if(a.fish && v.sqrMagnitude>44*44)continue;
                float depth=Vector3.Dot(v,ray);
                if(depth<=.12f || depth>200)continue;
                float off=(v-depth*ray).magnitude;
                float miss=off/(a.size+depth*(controls.vr?.078f:.044f));
                if(miss>1.08f)continue;
                float rank=off<a.size ? -1+depth/210 : miss;
                if(rank>=score)continue;
                bool hidden=false;
                int steps=CeilToInt(v.magnitude/.62f);
                for(int k=1;k<steps;k++)
                {
                    Vector3 p=origin+v*(k/(float)steps);
                    if((Submerged || a.fish) && p.y<0 && Reef.Blocked(p,.02f)){hidden=true;break;}
                    float ground=Valley.Height(p.x,p.z);
                    if(p.y<ground && (!Strata.Tunnel(p.x,p.z,out float floor,out float roof,0) ||
                        p.y<floor || p.y>roof)) {hidden=true;break;}
                    if(p.y>ground && p.y-ground<8 && Forest.IsTrunk(p.x,p.z,.015f))
                        {hidden=true;break;}
                }
                if(hidden)continue;
                score=rank;
                candidate=a;
            }
            return candidate;
        }

        IEnumerator Fade(System.Action action)
        {
            transitioning=true;
            for(float f=0;f<1;f+=Time.unscaledDeltaTime*8)
            {
                hud.Fade(f);
                yield return null;
            }
            hud.Fade(1);
            yield return null;
            action();
            Pose();
            yield return null;
            for(float f=1;f>0;f-=Time.unscaledDeltaTime*5)
            {
                hud.Fade(f);
                yield return null;
            }
            hud.Fade(0);
            transitioning=false;
        }

        void Switch(Creature next)
        {
            if(underground)Dig();
            if(body!=null)body.Release(feet,cave);
            diver=enteringWater=rising=surfaceHint=false;
            body=next;
            StopMotion();
            if(body!=null)
            {
                bodyRotation=Heading;
                feet=body.Position;
                cave=Strata.Tunnel(feet.x,feet.z,out float ground,out float roof) && feet.y<roof;
                airborne=!cave && body.Flying;
                if(cave)feet.y=ground;
                else if(!Wings && !Fish)
                    feet.y=Max(Valley.Height(feet.x,feet.z),Valley.Water(feet.x,feet.z)-draft);
                var gait=body.gait;
                hud.Say(FieldGuide.DisplayName(body.name)+"   /   "+RoundToInt(gait.y*3.6f)+" km/h max",
                    Pilot?(controls.vr?"Left stick   ·   Pull to climb, push to dive, tilt to turn   ·   A boost":
                        "S climb   ·   W dive   ·   A/D bank   ·   Space cruise   ·   Ctrl brake"):
                    Rabbit?(controls.vr?"A toggles run   ·   Right grip to dig in dry soil":"Shift toggles run   ·   Space to dig in dry soil"):
                    controls.vr?"Tap A to run   ·   Tap again to walk":"Tap Shift to run   ·   Tap again to walk",5.2f);
                if(!controls.scripted)hud.Discover(body.species);
            }
            else
            {
                if(cave && Strata.Tunnel(feet.x,feet.z,out float ground,out _))feet.y=ground;
                else { feet=Landing(feet); cave=false; }
                airborne=false;
                hud.Say("Human","Explore on foot or choose another creature.",2.8f);
            }
            aim=null;
            Pose();
        }

        static Vector3 Landing(Vector3 p)
        {
            // A bird may be over a tree or a near-vertical wall. Find a nearby
            // patch with room for the human before returning control.
            for(int i=0;i<420;i++)
            {
                float a=i*2.39996f,r=.52f*Sqrt(i);
                float x=p.x+r*Cos(a),z=p.z+r*Sin(a);
                if(Abs(x)>Valley.Limit || Abs(z)>Valley.Limit || z< -277 || Forest.IsTrunk(x,z,.36f))continue;
                float h=Valley.Height(x,z);
                if(h<Valley.Water(x,z)-1.26f)return new Vector3(x,Valley.Water(x,z)-1.26f,z);
                if(Abs(h-Valley.Height(x+.5f,z))>.48f || Abs(h-Valley.Height(x,z+.5f))>.48f)continue;
                if(Abs(h-Valley.Height(x-.5f,z))>.48f || Abs(h-Valley.Height(x,z-.5f))>.48f)continue;
                if(Strata.Tunnel(x,z,out _,out _,0) && z<(x< -35?46:104))continue;
                return new Vector3(x,Max(h,Valley.Water(x,z)-1.26f),z);
            }
            return new Vector3(0,Valley.Height(0,0),0);
        }

        bool Diggable(float x,float z)
        {
            float h=Valley.Height(x,z);
            return !cave && h>Valley.Water(x,z)+.25f && h<95 &&
                Abs(x)<Valley.Limit && Abs(z)<Valley.Limit &&
                !Strata.Tunnel(x,z,out _,out _,0) &&
                Abs(Valley.Height(x+1,z)-h)<.86f && Abs(Valley.Height(x,z+1)-h)<.86f;
        }

        void Dig()
        {
            underground=!underground;
            StopMotion();
            habitat.gameObject.SetActive(!underground);
            foreach(var a in herd)if(a!=body)a.model.gameObject.SetActive(!underground);
            feet.y=Valley.Height(feet.x,feet.z);
            if(underground)
            {
                feet.y-=2+EyeLevel;
                warren.Enter(feet+Up*EyeLevel,view.transform.forward);
                hud.Say("Rabbit warren",controls.vr?"Move to excavate   ·   Right grip to surface":"Move to excavate   ·   Space to surface",3);
            }
            else
            {
                warren.Leave();
                hud.Say("Back above ground",controls.vr?"B to return to human form":"Q to return to human form",2);
            }
        }

        bool Advance(float dx,float dz,float dy)
        {
            float x=feet.x+dx,z=feet.z+dz;
            if(Abs(x)>Valley.Limit || Abs(z)>Valley.Limit || z< -277)return false;
            float h=Valley.Height(x,z);
            float water=Valley.Water(x,z);
            if(diver)return DiveStep(x,z,h,water,dy);
            if(Fish)
            {
                bool ray=body.species==Species.Moonray;
                float bottom=h+(ray?1.05f:.45f);
                float top=ray?-.56f:-.32f;
                if(bottom>top || bottom>feet.y+.31f && Abs(dx)+Abs(dz)>.001f || z>90)return false;
                var nextFish=new Vector3(x,Clamp(feet.y+dy,bottom,top),z);
                if(Reef.Blocked(nextFish,ray?.66f:.15f) && !Reef.Blocked(feet,ray?.66f:.15f))return false;
                feet=nextFish;
                return true;
            }
            float width=Rabbit?.14f:body==null?.25f:.33f;
            if(underground)
            {
                if(!Diggable(x,z) || Abs(h-2-EyeLevel-feet.y)>.31f || Forest.IsTrunk(x,z,width))return false;
                feet=new Vector3(x,h-2-EyeLevel,z);
                return true;
            }
            bool tunnel=Strata.Tunnel(x,z,out float floor,out float roof, width+.54f);
            if(cave)
            {
                if(!tunnel && z>=(feet.x< -35?42:100))return false;
            }
            else tunnel = tunnel && feet.y<roof && feet.y>=floor-.75f && z<=(x< -35?42:100)+.45f;
            if(jumping)return AirStep(x,z,dy,h,water,tunnel,floor,roof);
            float landing=tunnel ? floor : Max(h,water-draft);
            float distance=Sqrt(dx*dx+dz*dz);
            float next=landing;
            if(Wings)
            {
                if(!tunnel)landing=Max(h,water+Valley.Step(0,.85f,water-h)*.6f);
                if(landing>feet.y+Max(.27f,distance*1.35f)) return false;
                next=Max(landing,Min(242,feet.y+dy));
                if(tunnel)next=Min(next,roof-EyeLevel-.45f);
            }
            else if(Abs(landing-feet.y)>.016f+distance*1.16f)
            {
                if(body!=null || landing>=feet.y || cave || tunnel || Swimming)return false;
                TakeOff(false);
                return AirStep(x,z,0,h,water,tunnel,floor,roof);
            }
            if(!tunnel && next-h<8 && Forest.IsTrunk(x,z,width) &&
                !Forest.IsTrunk(feet.x,feet.z,width))return false;
            feet=new Vector3(x,next,z);
            airborne=Wings && (next>landing+.09f || (!tunnel && h<water));
            cave=tunnel;
            return true;
        }
    }
}
