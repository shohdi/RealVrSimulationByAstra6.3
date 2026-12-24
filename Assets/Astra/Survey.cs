using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace Astra
{
    public sealed partial class Expedition
    {
        // Validate the real action asset against Unity's device layouts. This
        // checks binding paths and handedness, without claiming hardware IO.
        static bool Bindings<T>() where T:InputDevice
        {
            var actions=Resources.Load<InputActionAsset>("Traveller");
            InputSystem.RegisterLayout<T>();
            var left=InputSystem.AddDevice<T>();
            var right=InputSystem.AddDevice<T>();
            try
            {
                InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
                InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
                foreach(string label in new[]{"Move","Sprint","Guide","Reset","Pace","Turn","Boost","Ability","Shift","Release"})
                {
                    var device=label=="Move" || label=="Sprint" || label=="Guide" || label=="Reset" || label=="Pace" ? left : right;
                    bool found=false;
                    foreach(var control in actions[label].controls)found |= control.device==device;
                    if(!found){Debug.LogError("Unresolved "+typeof(T).Name+" control "+label);return false;}
                }
                bool Has(string label,string name)
                {
                    foreach(var control in actions[label].controls)
                        if(control.device==right && control.name==name)return true;
                    return false;
                }
                return Has("Boost","primaryButton") && Has("Ability","gripPressed");
            }
            finally
            {
                InputSystem.RemoveDevice(left);
                InputSystem.RemoveDevice(right);
            }
        }

        // A repeatable tour of the real player, used by Tools/Check.ps1.
        // No gameplay keys, preferences, camera hacks or external automation required.
        IEnumerator Survey()
        {
            Application.runInBackground=true;
#if UNITY_STANDALONE_WIN
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-motion")>=0)
            {
                yield return MotionTour();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-film")>=0)
            {
                yield return Film();
                yield break;
            }
#endif
            Time.captureFramerate=60;
            var buffer=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            view.targetTexture=buffer;
            int errors=0;
            void Check(bool condition,string label)
            {
                if(!condition){errors++;Debug.LogError("SURVEY FAIL "+label);}
                else Debug.Log("SURVEY PASS "+label);
            }
            string path=Path.Combine(Application.dataPath,"..","Survey");
            Directory.CreateDirectory(path);
            IEnumerator Shoot(string label,int frames=6)
            {
                for(int i=0;i<frames;i++)
                {
                    Pose(); Mix();
                    foreach(var a in herd)if(a!=body)a.model.Animate(0,a.Flying,false,false);
                    yield return null;
                }
                yield return new WaitForEndOfFrame();
                view.Render();
                var previous=RenderTexture.active;
                RenderTexture.active=buffer;
                var image=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
                image.Apply();
                RenderTexture.active=previous;
                File.WriteAllBytes(Path.Combine(path,label+".jpg"),image.EncodeToJPG(94));
                Destroy(image);
                Debug.Log("SURVEY captured "+label);
            }
            void Look(Vector3 at)
            {
                view.transform.rotation=Quaternion.LookRotation(at-view.transform.position);
            }
            void Site(float x,float y,float z,Vector3 at)
            {
                feet=new Vector3(x,y,z);
                Pose();
                Look(at);
            }

            hud.Visible=false;
            var landing=Landing(new Vector3(-6,32,5));
            Check(!Forest.IsTrunk(landing.x,landing.z,.32f) && Vector3.Distance(new Vector3(-6,landing.y,5),landing)<6,
                "Clear human landing near tree");
            yield return Shoot("Meadow");
            Look(new Vector3(14,24,85));
            yield return Shoot("Canopy");
            foreach(var subject in herd.GetRange(0,8))
            {
                var t=subject.model.transform;
                var target=subject.Center;
                var offset=(t.forward*2.35f+t.right*1.03f+Vector3.up*.49f)*subject.size;
                Vector3 eyePoint=target+offset;
                Site(eyePoint.x,eyePoint.y-EyeLevel,eyePoint.z,target);
                Check(Select(view.transform.position,view.transform.forward)==subject,"Nearby focus "+subject.name);
                yield return Shoot(subject.name);
            }
            Home();
            Check(herd.Count>=16,"Wildlife");
            var eye=view.transform.position;
            foreach(int id in new[]{0,1,2})
            {
                var a=herd[id];
                var choice=Select(eye,(a.Center-eye).normalized);
                Check(choice==a,"Focus "+a.name+" (got "+choice?.name+")");
            }
            Look(herd[0].Center);
            hud.Visible=true;
            hud.Show(herd[0],Form,feet,0,false,false,false);
            yield return Shoot("Focus");
            hud.Toggle();
            hud.Show(null,Form,feet,0,false,false,false);
            yield return Shoot("Guide");
            hud.Toggle(); hud.Visible=false;
            Home();
            view.transform.localRotation=Quaternion.Euler(74,0,0);
            yield return Shoot("Explorer",18);
            Check(explorer.Visible,"Visible first-person human body");
            Home();
            controls.steer=Vector2.right;
            float largestTurn=0,previous=Heading.eulerAngles.y;
            for(int i=0;i<60;i++)
            {
                Move(1f/60);
                largestTurn=Mathf.Max(largestTurn,Mathf.Abs(Mathf.DeltaAngle(previous,Heading.eulerAngles.y)));
                previous=Heading.eulerAngles.y;
            }
            Check(largestTurn<2 && previous>85 && previous<110,"Smooth right stick "+largestTurn+" degrees/frame");
            controls.steer=Vector2.zero;
            Home();
            int steps=audioRig.StepCount;
            controls.move=Vector2.up;
            for(int i=0;i<62;i++){Move(1f/60);Pose();Mix();yield return null;}
            Check(feet.z>1,"Human walk");
            Check(audioRig.StepCount-steps>=2,"Human walking footfall playback "+(audioRig.StepCount-steps));
            void PressBoost(){controls.boost=true;Move(1f/60);controls.boost=false;}
            PressBoost();
            for(int i=0;i<34;i++)Move(1f/60);
            Check(Fast && Mathf.Abs(speed-6.84f)<.01f && rock>.005f,"Human sprint with stride motion "+speed);
            view.transform.localRotation=Quaternion.Euler(65,0,0);
            yield return Shoot("HumanRun");
            PressBoost();
            Check(!Fast,"Single press returns to walking");
            controls.move=Vector2.zero;
            Home();
            void Tick(int n,int hz=60){for(int i=0;i<n;i++)Move(1f/hz);}
            void Jump(){controls.ability=true;Tick(1);controls.ability=false;}
            float floorY=feet.y;
            Jump();
            Tick(27);
            Check(jumping && feet.y>floorY+1 && feet.y<floorY+1.2f,"Standing jump reaches apex");
            Jump();
            Check(verticalSpeed<.1f,"No midair double jump");
            Tick(34);
            Check(!jumping && Mathf.Abs(feet.y-floorY)<.01f,"Standing jump lands on terrain");
            Lookout();
            view.transform.localRotation=Quaternion.Euler(18,0,0);
            yield return Shoot("Lookout",15);
            controls.move=Vector2.up;
            PressBoost();
            Tick(101);
            Check(!jumping && speed>6.8f && feet.z>92 && feet.z<96,"Run to cliff edge "+feet);
            float takeoffY=feet.y;
            Jump();
            int liftoffSteps=audioRig.StepCount;
            controls.move=Vector2.zero;
            Tick(94);
            view.transform.localRotation=Quaternion.Euler(63,0,0);
            yield return Shoot("Freefall",16);
            Check(jumping && verticalSpeed< -10 && feet.y<takeoffY-4 && speed>6.8f &&
                !Swimming && audioRig.StepCount==liftoffSteps,"Silent strides in free fall above pool "+feet);
            for(int i=0;i<160 && jumping;i++)Move(1f/60);
            Check(diver && !jumping && plungeSpeed>12 && feet.z<74 && feet.y>-.2f,
                "Running cliff jump enters the lower pool "+feet);
            float drop=0;
            for(int i=0;i<86;i++)
            {
                float before=feet.y;
                Move(1f/60);
                drop=Mathf.Max(drop,before-feet.y);
            }
            view.transform.localRotation=Quaternion.Euler(-24,0,0);
            yield return Shoot("Splashdown",14);
            Check(Submerged && feet.y+EyeLevel< -1.45f && plungeSpeed==0 &&
                feet.y+EyeLevel>Valley.Height(feet.x,feet.z)+.6f && drop<.34f,
                "Water drag and bottom clearance "+feet+" max step "+drop);
            Rise();Tick(130);
            Check(Swimming && !diver,"Resurface after cliff dive");
            Lookout();
            controls.move=Vector2.up;
            PressBoost();
            for(int i=0;i<180 && !jumping;i++)Move(1f/72);
            Check(jumping && ledgeGrace>0 && verticalSpeed<=0,"Running off a ledge starts a fall");
            Tick(4,72);Jump();
            Check(verticalSpeed>4 && ledgeGrace==0,"Grip just after takeoff still jumps");
            float[] previousCaps={28,16,54,24,22,37,68,39,10,7,18};
            bool caps=true;
            for(int i=0;i<previousCaps.Length;i++)
                caps &= Mathf.Abs(Creature.SpeedsFor((Species)i).y-previousCaps[i]*.7f)<.001f;
            Check(caps,"All eleven animal caps are 70 percent of v0.2");
            Home();
            for(int i=0;i<8;i++)
            {
                var animal=herd[i];
                Switch(animal);
                Check(Form==animal.name && Vector3.Distance(view.transform.position,animal.Eyes)<.02f,
                    "Eyes "+Form);
            }
            Home();
            foreach(var a in herd)a.Reset();
            Switch(herd[0]);
            Check(!explorer.Visible,"Hide explorer in animal form");
            PressBoost();
            for(int i=0;i<37;i++)Move(1f/60);
            Check(Mathf.Abs(speed-19.6f)<.02f && rock>.009f,"Lion sprint "+speed);
            hud.Motion(false,Fast,false,false,speed,false);
            view.transform.localRotation=Quaternion.Euler(63,0,0);
            yield return Shoot("Paws");
            Home();
            Switch(herd[1]);
            PressBoost();
            for(int i=0;i<36;i++)Move(1f/60);
            Check(Mathf.Abs(speed-11.2f)<.02f && rock>.004f,"Rabbit sprint "+speed);
            Home();
            foreach(var a in herd)a.Reset();
            Switch(herd[1]);
            Check(Diggable(feet.x,feet.z),"Diggable rabbit spawn");
            Dig();
            PressBoost();
            Vector3 start=feet;
            for(int i=0;i<90;i++)
            {
                Move(1f/60); Pose();
                if(i%6==0)yield return null;
            }
            Check(underground && feet.z-start.z>2 && feet.y<Valley.Height(feet.x,feet.z)-1,"Tunnel travel");
            yield return Shoot("Burrow");
            Dig();
            Check(!underground && Mathf.Abs(feet.y-Valley.Height(feet.x,feet.z))<.03f,"Emerge");
            Home();
            Switch(herd[2]);
            controls.move=Vector2.down;
            for(int i=0;i<137;i++)Move(1f/60);
            Check(airborne && feet.y>37 && nose>50,"Eagle pulls back to climb");
            controls.move=Vector2.zero;
            PressBoost();
            for(int i=0;i<34;i++)Move(1f/60);
            Check(Mathf.Abs(speed-37.8f)<.02f,"Eagle boosted airspeed "+speed);
            Look(new Vector3(14,16,91));
            yield return Shoot("Flight",28);
            view.transform.localRotation=Quaternion.Euler(74,0,0);
            yield return Shoot("Wings");
            view.transform.localRotation=Quaternion.Euler(25,109,0);
            yield return Shoot("WingSide");
            view.transform.localRotation=Quaternion.identity;
            controls.move=Vector2.right;
            float heading=course;
            Tick(30);
            Check(Mathf.Abs(bank-45)<.02f && Mathf.DeltaAngle(heading,course)>14 && (bodyRotation*Vector3.right).y<-.5f,
                "Eagle banks and turns right");
            view.transform.localRotation=Quaternion.Euler(21,0,0);
            yield return Shoot("Bank");
            heading=course;
            controls.move=Vector2.zero;
            Tick(30);
            Check(Mathf.Abs(bank-45)<.02f && Mathf.DeltaAngle(heading,course)>25,"Neutral holds bank and keeps turning");
            controls.move=Vector2.left;
            Tick(30);
            heading=course;
            controls.move=Vector2.zero;
            Tick(8);
            Check(Mathf.Abs(bank)<.01f && Mathf.Abs(Mathf.DeltaAngle(heading,course))<.02f,"Opposite stick levels and stops turn");
            feet=new Vector3(0,120,-12);
            controls.move=Vector2.left;
            Tick(144,72);
            Check(Mathf.Abs(bank)>179.95f && rig.up.y<-.99f && (bodyRotation*Up).y<-.99f,"Inverted flight at 72 Hz");
            controls.move=Vector2.zero;
            Tick(25);
            Check(rig.up.y<-.99f,"Inverted attitude persists on release");
            yield return Shoot("Inverted");
            controls.move=Vector2.left;
            Tick(180,90);
            Check(Mathf.Abs(bank)<.02f && rig.up.y>.99f,"Continuous 360 roll wraps upright at 90 Hz");
            controls.move=Vector2.up;
            float high=feet.y;
            Tick(32);
            Check(feet.y<high-5 && nose< -38,"Eagle pushes forward to dive");
            controls.move=Vector2.zero;
            controls.steer=Vector2.down;
            for(int i=0;i<39;i++)Move(1f/60);
            Check(speed<.03f && !Fast && !cruising,"Brake to hover");
            // Pull out above the lip before measuring the left bank. The
            // previous dive and brake can leave the eagle at the cliff face.
            float lowPoint=feet.y;
            controls.move=Vector2.down;
            controls.steer=Vector2.up;
            for(int i=0;i<90;i++)Move(1f/60);
            Check(feet.y>lowPoint+15,"Eagle can climb after braking at the falls");
            controls.steer=Vector2.up;
            gentle=true;
            controls.move=Vector2.left;
            for(int i=0;i<40;i++)Move(1f/60);
            Check(speed<5.3f && speed>4 && bank< -48 && Vector3.Dot(rig.up,Vector3.up)>.999f,
                $"Gentle level horizon in bank, speed {speed:F2}, roll {bank:F1}, up {rig.up}, position {feet}");
            gentle=false;
            controls.move=controls.steer=Vector2.zero;
            Home();
            foreach(var a in herd)a.Reset();
            Switch(herd[9]);
            controls.steer=Vector2.up;
            for(int i=0;i<56;i++)Move(1f/60);
            Check(airborne && feet.y>Creature.Ground(feet.x,feet.z)+.3f,"Perched eagle takes off");
            controls.steer=Vector2.zero;
            Home();
            foreach(var a in herd)a.Reset();
            Switch(herd[0]);
            feet=new Vector3(Valley.River(5),-draft,5);
            controls.move=Vector2.up;
            for(int i=0;i<46;i++)Move(1f/60);
            Check(Swimming && speed<3 && feet.y<-.4f,"Lion paddles in deep river");
            view.transform.localRotation=Quaternion.Euler(45,0,0);
            yield return Shoot("LionSwim");
            Switch(null);
            Check(herd[0].Paddling && Swimming,"Released lion stays partially submerged");
            Look(herd[0].Center);
            for(int i=0;i<37;i++){herd[0].Roam(1f/60,feet);yield return null;}
            yield return Shoot("Shorebound");
            for(int i=0;i<650;i++)herd[0].Roam(1f/60,feet);
            Check(!herd[0].Returning && herd[0].Position.y>0,"Released lion swims to land");
            Home();
            controls.move=Vector2.zero;
            foreach(var a in herd)a.Reset();
            Switch(herd[1]);
            feet=new Vector3(0,-draft,-150);
            Switch(null);
            for(int i=0;i<4200 && herd[1].Returning;i++)herd[1].Roam(1f/60,feet);
            Check(!herd[1].Returning && herd[1].Position.y>0,"Rabbit reaches the beach from the sea");
            Home();
            foreach(var mouth in Valley.Mouths)
            {
                bool falls=mouth.x>0;
                float z=mouth.y-15;
                float walkY=Mathf.Max(Valley.Height(mouth.x,z),Valley.Water(mouth.x,z)-draft);
                Site(mouth.x,walkY,z,new Vector3(mouth.x,falls?4:8,mouth.y+3));
                for(int i=0;i<48;i++)Advance(0,.125f,0);
                yield return Shoot(falls?"Veil":"Echo",30);
                for(int i=0;i<179;i++)Advance(0,.125f,0);
                Check(cave && feet.z>mouth.y+10,"Entered "+mouth+" reached "+feet);
                yield return Shoot(falls?"Cave":"Amber");
                for(int i=0;i<179;i++)Advance(0,-.125f,0);
                Check(!cave && feet.z<mouth.y-4,"Exited "+mouth);
                Home();
            }
            Switch(herd[2]);
            feet=new Vector3(14,.74f,100);
            for(int i=0;i<70;i++)Advance(0,.125f,.024f);
            Check(cave && airborne,"Hover inside cave");
            Switch(null);
            Check(cave && Strata.Tunnel(feet.x,feet.z,out float bottom,out _) &&
                Mathf.Abs(feet.y-bottom)<.01f && Advance(.14f,0,0),"Walk after releasing eagle in cave");
            Switch(herd[2]);
            Check(cave,"Rejoin animal in cave");
            Home();
            foreach(var a in herd)a.Reset();
            for(int i=0;i<200;i++)Wildlife(.05f);
            Check(herd[2].Flying && herd[0].Position.y>.15f,"Wild animals move");
            yield return Shoot("Riverbank",12);
            Site(20,8,26,new Vector3(15,14,91));
            yield return Shoot("Waterfall",25);
            Site(-10,7,-85,new Vector3(4,0,-128));
            yield return Shoot("Sea",30);
            Site(5,81,-69,new Vector3(16,15,29));
            yield return Shoot("Valley",26);
            Home();
            foreach(var a in herd)a.Reset();
            var tang=herd.Find(a=>a.species==Species.ReefTang);
            var lionfish=herd.Find(a=>a.species==Species.Lionfish && a.Position.z< -131);
            var moon=herd.Find(a=>a.species==Species.Moonray && a.Position.z< -131);
            Check(tang!=null && lionfish!=null && moon!=null,"Three aquatic species");
            if(tang!=null && moon!=null && lionfish!=null)
            {
                float x=Valley.River(5)-6.4f;
                Site(x,Mathf.Max(Valley.Height(x,5),-.68f),5,tang.Center);
                var near=Select(view.transform.position,view.transform.forward);
                Check(near!=null && near.fish,"Fish visible from river bank");
                yield return Shoot("Shallows",28);
                Switch(tang);
                Check(Fish && view.transform.position.y<0,"Become river fish");
                controls.move=Vector2.up;
                for(int i=0;i<65;i++)Move(1f/60);
                Check(feet.y< -1.5f && feet.y>Valley.Height(feet.x,feet.z),"Dive and respect river bed");
                controls.move=Vector2.down;
                for(int i=0;i<90;i++)Move(1f/60);
                Check(feet.y<0 && feet.y>-.6f,"Stay underwater");
                controls.move=Vector2.left;
                float fishHeading=course;
                for(int i=0;i<40;i++)Move(1f/60);
                Check(bank< -59 && Mathf.DeltaAngle(fishHeading,course)< -26,"Fish banks and turns left");
                controls.move=Vector2.zero;
                fishHeading=course;
                Tick(30);
                Check(Mathf.Abs(bank+60)<.01f && Mathf.DeltaAngle(fishHeading,course)< -39,"Fish holds bank and turns on neutral");
                controls.move=Vector2.left;
                Tick(80);
                controls.move=Vector2.zero;
                Check(rig.up.y<-.99f && (bodyRotation*Up).y<-.99f,"Inverted swimming as a fish");
                controls.steer=Vector2.down;
                for(int i=0;i<28;i++)Move(1f/60);
                Check(!cruising && speed<.03f,"Fish brakes to hover");
                controls.steer=Vector2.zero;
                bool connected=true;
                feet=new Vector3(Valley.River(5),-.4f,5);
                for(int i=1;i<=750;i++)
                {
                    float z=5-i*.2f;
                    float center=Valley.River(z)*(1-Valley.Step(-107,-142,z));
                    if(!Advance(center-feet.x,-.2f,0)){connected=false;break;}
                }
                Check(connected,"Swim the river to sea "+feet);
                Switch(lionfish);
                Check(Form=="Lionfish","Become lionfish");
                Switch(moon);
                Check(Form=="Moonray","Become Moonray");
                Site(1,-5.8f,-143,new Vector3(-1,-7.6f,-164));
                for(int i=0;i<10;i++)Wildlife(.03f);
                yield return Shoot("PrismReef",35);
                Look(new Vector3(-1,3,-151));
                yield return Shoot("Surface");
                Switch(tang);
                Site(-.45f,-7.3f,-166,new Vector3(.72f,-6.9f,-181));
                for(int i=0;i<6;i++)Wildlife(.03f);
                yield return Shoot("Arch");
                Site(2,-8.2f,-145,new Vector3(8,-7,-152));
                yield return Shoot("Corals");
                var shot=moon.Center+moon.model.transform.right*1.1f+Vector3.up*2.5f+moon.model.transform.forward*2.2f;
                Site(shot.x,Mathf.Min(-.4f,shot.y),shot.z,moon.Center);
                bodyRotation=Heading;
                Check(Select(view.transform.position,view.transform.forward)==moon,"Underwater focus on Moonray");
                yield return Shoot("Moonray");
                feet=new Vector3(0,-9,-172);
                bool passed=true;
                for(int i=0;i<60;i++)
                    if(!Advance(0,-.2f,0)){passed=false;break;}
                Check(passed,"Swim through central reef arch "+feet);
                Switch(null);
                Check(!Fish && Swimming && view.transform.position.y>.32f && Advance(.1f,0,0),"Return to a swimming human");
                view.transform.localRotation=Quaternion.Euler(52,0,0);
                yield return Shoot("HumanSwim",26);
                Home();
                feet=Landing(new Vector3(0,0,-144));
                view.transform.localRotation=Quaternion.Euler(0,180,0);
                controls.ability=true;
                Tick(1);
                controls.ability=false;
                for(int i=0;i<55;i++)Move(1f/60);
                Pose();
                Check(diver && Submerged && explorer.Visible && body==null && view.transform.position.y<-.55f,
                    "Human dive from surface");
                controls.move=Vector2.up;
                PressBoost();
                for(int i=0;i<74;i++)Move(1f/60);
                Check(feet.y+EyeLevel< -4 && speed>5.7f,"Human forward dive and boost");
                controls.move=Vector2.right;
                for(int i=0;i<22;i++)Move(1f/60);
                Check(bank>32 && Mathf.DeltaAngle(180,course)>9,"Human banked turn underwater");
                controls.move=Vector2.zero;
                float courseBefore=course;
                Tick(22);
                Check(Mathf.Abs(bank-33)<.02f && Mathf.DeltaAngle(courseBefore,course)>16,"Human underwater turn holds bank");
                controls.move=Vector2.right;
                Tick(98);
                controls.move=Vector2.zero;
                Check(rig.up.y<-.99f && (bodyRotation*Up).y<-.99f,"Inverted human swimming");
                controls.steer=Vector2.down;
                for(int i=0;i<48;i++)Move(1f/60);
                Check(!cruising && speed<.04f && Submerged,"Human underwater hover");
                controls.steer=Vector2.up;
                controls.ability=true;
                Move(1f/60);
                Check(!WantsSurface && cruising && Submerged,"Diver resumes cruise with Space after braking");
                controls.ability=false;
                controls.steer=Vector2.zero;
                controls.move=Vector2.left;
                Tick(120);
                controls.move=Vector2.zero;
                Check(Mathf.Abs(bank)<.01f && rig.up.y>.99f,"Diver reverses roll to level");
                feet=new Vector3(0,-9-EyeLevel,-172);
                controls.Recenter(180);
                view.transform.localRotation=Quaternion.Euler(10,0,0);
                StopMotion();
                controls.steer=Vector2.up;
                for(int i=0;i<90;i++)Move(1f/60);
                yield return Shoot("HumanDive",28);
                Check(diver && feet.z< -175,"Human enters arch");
                for(int i=0;i<230;i++)Move(1f/60);
                Check(diver && feet.z< -184,"Human swims through arch "+feet);
                controls.steer=Vector2.zero;
                controls.release=true;
                Tick(1);
                controls.release=false;
                for(int i=0;i<240 && diver;i++)Move(1f/60);
                Pose();
                Check(!diver && Swimming && !Submerged && view.transform.position.y>.3f,"Human returns to surface");
                Home();
                feet=Landing(new Vector3(Valley.River(4),0,4));
                Dive();
                for(int i=0;i<60;i++)Move(1f/60);
                controls.move=Vector2.down;
                for(int i=0;i<110 && diver;i++)Move(1f/60);
                Check(!diver && Swimming,"Pulling back on human dive reaches surface");
                controls.move=Vector2.zero;
                bool reached=true;
                for(int i=0;i<115;i++)
                    if(!Advance(-.125f,0,0)){reached=false;break;}
                Check(reached && !Swimming && !Pilot && feet.y>0,"Swimmer walks up the bank "+feet);
                Home();
                feet=Landing(new Vector3(14,38,133));
                Dive();
                for(int i=0;i<60;i++)Move(1f/60);
                Pose();
                Check(diver && Submerged && view.transform.position.y>34 && view.transform.position.y<35.6f,
                    "Human dives in upper lake");
                Home();
            }
            view.targetTexture=null;
            buffer.Release();
            try
            {
                InputSystem.RegisterLayout<UnityEngine.XR.OpenXR.Input.HapticControl>("Haptic");
                InputSystem.RegisterLayout<UnityEngine.InputSystem.XR.PoseControl>("Pose");
                Check(Bindings<MetaQuestTouchPlusControllerProfile.QuestTouchPlusController>(),"Touch Plus actions");
                Check(Bindings<OculusTouchControllerProfile.OculusTouchController>(),"Touch actions");
            }
            catch(System.Exception e){Check(false,"Controller layout "+e.Message);}
            Debug.Log($"SURVEY FINISHED with {errors} failures");
            Application.Quit(errors==0?0:1);
        }
    }
}
