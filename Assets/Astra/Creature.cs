using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    sealed class Creature
    {
        // Cruising speed and short-burst speed in metres/second. These are game tuning values.
        static readonly Vector2[] Gaits = {
            new(3.6f,19.6f), new(2.9f,11.2f), new(21,37.8f), new(3.8f,16.8f),
            new(4.1f,15.4f), new(14,25.9f), new(26,47.6f), new(5,27.3f),
            new(3.7f,7), new(2.4f,4.9f), new(6.2f,12.6f)
        };
        internal static Vector2 SpeedsFor(Species kind) => Gaits[(int)kind];
        public readonly Species species;
        public readonly string name;
        public readonly AnimalModel model;
        public readonly bool bird;
        public readonly bool fish;
        public readonly Vector2 gait;
        public readonly float size;
        public Vector3 Position => model.transform.position;
        public Vector3 Center => fish ? Position : Position+Vector3.up*(model.Eye.y*(Returning?.94f:.74f));
        public Vector3 Eyes => model.transform.TransformPoint(model.Eye);
        public float Draft => model.Eye.y*.73f;
        public float SwimSpeed => species==Species.Rabbit?1.18f:species==Species.Moonrunner?4.35f:2.7f;
        public bool Returning {get; private set;}
        public bool Paddling => Returning && Position.y<Valley.Water(Position.x,Position.z)-Draft+.009f;
        Vector3 home, goal;
        readonly Vector3 start;
        readonly float startHeading,startRadius,startHeight,startPhase;
        bool sheltered;
        float radius,altitude,phase,delay,callTime,idleSpeed;
        public bool Flying => bird && !sheltered && Position.y > Ground(Position.x,Position.z)+.18f;
        public static float Ground(float x,float z)=>Max(Valley.Height(x,z),Valley.Water(x,z));

        public Creature(Species kind,Transform parent,float x,float z,float heading,float range,float height=0)
        {
            species=kind;
            name=kind.ToString();
            bird=kind==Species.Eagle || kind==Species.Kestrel || kind==Species.Sunwing;
            fish=kind>=Species.ReefTang;
            model=AnimalModel.Create(kind,parent);
            gait=SpeedsFor(kind);
            size=fish ? kind==Species.Moonray?1.21f:.31f :
                kind==Species.Rabbit?.23f : bird ? model.Eye.y*1.8f : model.Eye.y*.69f;
            startRadius=range;
            startHeight=height;
            startPhase=Random.Range(0f,6.28f);
            start=new Vector3(x,fish?height:Ground(x,z)+height,z);
            startHeading=heading;
            Reset();
        }

        public void Reset()
        {
            radius=startRadius;
            altitude=startHeight;
            phase=startPhase;
            home=start;
            idleSpeed=0;
            sheltered=Returning=false;
            model.gameObject.SetActive(true);
            if(bird && altitude>0)home-=new Vector3(Cos(phase),0,Sin(phase))*radius;
            model.transform.SetPositionAndRotation(start,Quaternion.Euler(0,startHeading,0));
            goal=Position;
            delay=Random.Range(5f,13f);
            callTime=Random.Range(4,26);
            model.SetSurface(!fish && !bird,false);
            model.Animate(0,bird && altitude>0,false,false);
        }

        public void Release(Vector3 origin, bool cave)
        {
            Returning=false;
            if(bird || fish)
            {
                // A player can release mid-roll or in a vertical dive. Return
                // control upright, including birds left perched inside caves.
                var tr=model.transform;
                var heading=Vector3.ProjectOnPlane(tr.forward,Vector3.up);
                if(heading.sqrMagnitude<.0001f) heading=Vector3.Cross(tr.right,Vector3.up);
                tr.rotation=Quaternion.LookRotation(heading);
            }
            if(fish)
            {
                model.transform.position=home=origin;
                phase=Random.value*6.28f;
                model.Animate(0,false,false,false);
                return;
            }
            // Set down the animal just ahead of the returning observer. Keep
            // a released cave animal in the chamber below the terrain surface.
            sheltered=cave;
            var spot=origin;
            if(!bird && !cave && Valley.Height(origin.x,origin.z)<Valley.Water(origin.x,origin.z))
            {
                // Keep the released body in the water, lift only its head
                // above the surface, and swim it to a walkable shore.
                var exit=FindShore(origin);
                var dir=Vector3.ProjectOnPlane(exit-origin,Vector3.up).normalized;
                spot=Vector3.MoveTowards(origin,origin+dir*(1.18f+size),
                    Vector3.ProjectOnPlane(exit-origin,Vector3.up).magnitude*.55f);
                float h=Valley.Height(spot.x,spot.z);
                spot.y=Max(h,Valley.Water(spot.x,spot.z)-Draft);
                goal=exit;
                Returning=true;
                idleSpeed=0;
                model.transform.SetPositionAndRotation(spot,Quaternion.LookRotation(dir));
                model.SetSurface(!Paddling,Paddling);
                model.Animate(0,false,false,false);
                return;
            }
            if(!bird || cave || origin.y<Ground(origin.x,origin.z)+1)
            {
                for(int i=0;i<12;i++)
                {
                    Vector3 p=origin+Quaternion.Euler(0,i*30,0)*model.transform.forward*(1.3f+size);
                    if(Mathf.Abs(p.x)>Valley.Limit || Mathf.Abs(p.z)>Valley.Limit || p.z< -277)continue;
                    if(cave)
                    {
                        if(!Strata.Tunnel(p.x,p.z,out float floor,out _,1.35f))continue;
                        p.y=floor;
                    }
                    else
                    {
                        p.y=Valley.Height(p.x,p.z);
                        if(p.y<Valley.Water(p.x,p.z))continue;
                        if(Abs(p.y-origin.y)>1 || Forest.IsTrunk(p.x,p.z,.55f))continue;
                    }
                    spot=p;
                    break;
                }
            }
            if(cave && Strata.Tunnel(spot.x,spot.z,out float level,out _))spot.y=level;
            model.transform.position=spot;
            home=goal=Position;
            delay=3;
            idleSpeed=0;
            if(bird && !cave)
            {
                altitude=Max(3,Position.y-Ground(Position.x,Position.z));
                radius=Max(8,radius);
                home-=new Vector3(Cos(phase),0,Sin(phase))*radius;
                home.x=Clamp(home.x,-Valley.Limit+radius,Valley.Limit-radius);
                home.z=Clamp(home.z,-277+radius,Valley.Limit-radius);
            }
            model.SetSurface(!cave && !bird,false);
            model.Animate(0,Flying,false,false);
        }

        // Find the nearest reachable stretch of beach, avoiding trunks and the
        // drop at the lip of the falls. Only evaluated when leaving a body.
        static Vector3 FindShore(Vector3 origin)
        {
            float water=Valley.Water(origin.x,origin.z);
            float best=236;
            Vector3 coast=origin+Vector3.forward;
            for(int i=0;i<40;i++)
            {
                float a=i*(PI/20);
                Vector3 dir=new Vector3(Sin(a),0,Cos(a));
                float previous=Max(water,Valley.Height(origin.x,origin.z));
                for(float d=.62f;d<best;d+=.62f)
                {
                    var p=origin+dir*d;
                    if(Abs(p.x)>Valley.Limit || p.z< -277 || p.z>Valley.Limit)break;
                    float h=Valley.Height(p.x,p.z);
                    if(Valley.Water(p.x,p.z)!=water || h>previous+.72f)break;
                    previous=Max(h,water);
                    if(h<water)continue;
                    if(Forest.IsTrunk(p.x,p.z,.57f) || Strata.Tunnel(p.x,p.z,out _,out _))break;
                    if(h<water+.22f)continue;
                    p.y=h;
                    best=d;
                    coast=p;
                    break;
                }
            }
            return coast;
        }

        void SwimHome(float dt,bool visible)
        {
            var tr=model.transform;
            float water=Valley.Water(Position.x,Position.z);
            var target=goal;
            target.y=Position.y;
            idleSpeed=MoveTowards(idleSpeed,SwimSpeed,dt*5);
            var p=Vector3.MoveTowards(Position,target,dt*idleSpeed);
            float h=Valley.Height(p.x,p.z);
            p.y=Max(h,water-Draft);
            tr.position=p;
            if(h>=water+.19f)
            {
                Returning=false;
                home=goal=p;
                idleSpeed=0;
                delay=Random.Range(1.3f,3.1f);
            }
            else if((p-target).sqrMagnitude<.00001f)
            {
                goal=FindShore(p);
                tr.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(goal-p,Vector3.up));
            }
            if(!visible)return;
            model.SetSurface(!Paddling,Paddling);
            model.Animate(idleSpeed,false,false,false);
        }

        public bool Roam(float dt,Vector3 camera)
        {
            var tr=model.transform;
            float dist=(camera-Position).sqrMagnitude;
            if(dist>(fish?62*62:195*195))
            {
                if(tr.gameObject.activeSelf)tr.gameObject.SetActive(false);
                if(Returning)SwimHome(dt,false);
                return false;
            }
            if(!tr.gameObject.activeSelf)tr.gameObject.SetActive(true);
            if(Returning){SwimHome(dt,true);return false;}
            if(fish)
            {
                Swim(dt);
                callTime-=dt;
                if(callTime>0)return false;
                callTime=Random.Range(16f,32f);
                return dist<14*14;
            }
            if(sheltered) {model.Animate(0,false,false,false); return false;}
            bool airborne=bird && altitude>0;
            if(airborne)
            {
                float patrol=Min(8f,gait.x*.54f);
                phase+=dt*Min(1,patrol/radius);
                Vector3 p=home+radius*new Vector3(Cos(phase),0,Sin(phase));
                float y=Max(Ground(p.x,p.z)+2,home.y+2.1f*Sin(phase*2));
                p.y=Max(Ground(p.x,p.z)+.6f,MoveTowards(Position.y,y,dt*6));
                Vector3 delta=p-Position;
                if(delta.sqrMagnitude>.00001f)tr.rotation=Quaternion.Slerp(tr.rotation,Quaternion.LookRotation(delta),dt*5);
                tr.position=p;
                idleSpeed=Min(radius,patrol);
            }
            else if(!bird)
            {
                delay-=dt;
                if(delay<=0)
                {
                    var offset=Random.insideUnitCircle*radius;
                    goal=home+new Vector3(offset.x,0,offset.y);
                    delay=Random.Range(6,14);
                }
                Vector3 move=Vector3.ProjectOnPlane(goal-Position,Vector3.up);
                bool walk=move.sqrMagnitude>.2f;
                if(walk)
                {
                    tr.rotation=Quaternion.RotateTowards(tr.rotation,Quaternion.LookRotation(move),130*dt);
                    walk=Vector3.Dot(move.normalized,tr.forward)>.6f;
                }
                idleSpeed=MoveTowards(idleSpeed,walk?gait.x*.31f:0,dt*3);
                Vector3 next=Position+tr.forward*(idleSpeed*dt);
                float ground=Valley.Height(next.x,next.z);
                if(Abs(next.x)>Valley.Limit || Abs(next.z)>Valley.Limit || next.z< -277 ||
                    Abs(ground-next.y)>.19f || ground<Valley.Water(next.x,next.z)+.08f ||
                    Forest.IsTrunk(next.x,next.z,.41f) || Strata.Tunnel(next.x,next.z,out _,out _))
                {
                    goal=Position;
                    idleSpeed=0;
                }
                else tr.position=new Vector3(next.x,ground,next.z);
            }
            if(dist<98*98)
            {
                model.SetSurface(!bird,false);
                model.Animate(idleSpeed,airborne,false,false);
            }
            callTime-=dt;
            if(callTime>0)return false;
            callTime=Random.Range(18,52);
            return dist<65*65;
        }

        void Swim(float dt)
        {
            var tr=model.transform;
            bool ray=species==Species.Moonray;
            float pace=ray?2.8f:species==Species.Lionfish?.48f:1.18f;
            float time=Time.time*pace/Max(1,radius);
            float arc=phase+time;
            Vector3 desired=home+new Vector3(Cos(arc)*radius,Sin(arc*1.54f)*Min(1,radius*.15f),Sin(arc)*radius*.73f);
            Vector3 d=desired-tr.position;
            var direction=Quaternion.LookRotation(d.sqrMagnitude>.001f?d:tr.forward);
            tr.rotation=Quaternion.RotateTowards(tr.rotation,direction,(ray?66:127)*dt);
            Vector3 next=tr.position+tr.forward*(pace*dt);
            float min=Valley.Height(next.x,next.z)+(ray?1.05f:.45f);
            float max=ray?-.76f:-.32f;
            next.y=Clamp(next.y,min,max);
            if(min>max || Reef.Blocked(next,ray?.79f:.17f) || next.z< -275 ||
                Abs(next.x)>Valley.Limit || next.z>90)
            {
                phase+=2.3f;
                tr.Rotate(0,92,0,Space.World);
            }
            else tr.position=next;
            model.Animate(pace,false,false,false);
        }

        public static List<Creature> Populate(Transform parent)
        {
            var herd=new List<Creature>();
            void Add(Species s,float x,float z,float yaw,float r,float height=0) =>
                herd.Add(new Creature(s,parent,x,z,yaw,r,height));
            Add(Species.Lion,-1.35f,6.5f,128,3.1f);
            Add(Species.Rabbit,1.36f,3.45f,-66,1.55f);
            Add(Species.Eagle,2.8f,13,85,10,4.3f);
            Add(Species.Stag,-4.4f,13,97,4.2f);
            Add(Species.Wolf,4.2f,-3,-98,3);
            Add(Species.Moonrunner,-4,-8,67,3);
            Add(Species.Kestrel,3.25f,8.8f,210,6);
            Add(Species.Sunwing,1,27,197,23,10);
            Add(Species.Rabbit,-2.6f,-2,41,3);
            Add(Species.Eagle,-4.2f,3.8f,125,6);
            Add(Species.Sunwing,-31,53,100,33,26);
            Add(Species.Kestrel,29,-85,0,13,8);
            Add(Species.Eagle,22,91,210,26,52);
            Add(Species.Eagle,-68,29,10,18,23);
            Add(Species.Kestrel,51,51,60,11,8);
            Add(Species.Sunwing,-95,-67,15,45,31);
            Add(Species.Moonrunner,-34,68,141,3);
            for(int i=0;i<42;i++)
            {
                float x=Random.Range(-182,180),z=Random.Range(-98,194);
                float y=Valley.Height(x,z);
                if(y>67 || y<Valley.Water(x,z)+1 || !Valley.Tree(x,z) ||
                   Forest.IsTrunk(x,z,.78f) || Abs(y-Valley.Height(x+1,z))>.55f)continue;
                Species s=(Species)(i%8);
                bool bird=s==Species.Kestrel || s==Species.Eagle || s==Species.Sunwing;
                Add(s,x,z,Random.value*360,bird?17:5,bird?14:0);
            }
            // Bright shallows in the starting river lead to two deeper communities.
            void Shoal(Species fish,float x,float y,float z,int count,float extent)
            {
                for(int i=0;i<count;i++)
                {
                    float a=2.4f*i;
                    float dx=i==0 ? 0:Cos(a)*Min(4,extent*.52f);
                    float dz=i==0 ? 0:Sin(a)*Min(6,extent*.86f);
                    var p=new Vector3(x+dx,Min(-.39f,y+Sin(a*4)*.47f),z+dz);
                    float floor=Valley.Height(p.x,p.z);
                    if(floor> -1.25f || Reef.Blocked(p,.51f))continue;
                    Add(fish,p.x,p.z,90+a*4,extent,Max(floor+.8f,p.y));
                }
            }
            Shoal(Species.ReefTang,Valley.River(5)-2,-.53f,5,4,2.3f);
            Shoal(Species.Lionfish,Valley.River(-11),-1.16f,-11,2,2);
            for(int i=-5;i<=1;i++)Shoal(Species.ReefTang,Valley.River(i*17),-.92f,i*17,2,3);
            Shoal(Species.Moonray,14,-2.8f,64,2,9);
            Shoal(Species.ReefTang,13,-1.6f,57,7,5);
            Shoal(Species.Lionfish,15,-3.3f,73,4,4);
            Shoal(Species.ReefTang,0,-.65f,-128,6,5);
            Shoal(Species.Lionfish,-2,-5,-145,5,5);
            Shoal(Species.Moonray,-3,-4.3f,-158,3,11);
            Shoal(Species.ReefTang,0,-6.7f,-155,11,6);
            Shoal(Species.Lionfish,2,-8,-166,4,3.5f);
            Shoal(Species.ReefTang,0,-6.1f,-183,9,7);
            Shoal(Species.Moonray,17,-8,-192,2,15);
            for(int i=0;i<15;i++)
            {
                float x=Random.Range(25,167)*(i%2==0?1:-1);
                float z=Valley.Beach(x)-Random.Range(22,132);
                Shoal(i%3==1?Species.Moonray:i%3==2?Species.Lionfish:Species.ReefTang,x,-3,z,i%3==1?1:4,6);
            }
            return herd;
        }
    }
}
