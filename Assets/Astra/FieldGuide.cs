using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Astra
{
    // The world-space canvas is rendered by both eyes. Only the small focus point
    // stays visible during normal play. X/Tab opens the notebook on demand.
    internal sealed class FieldGuide
    {
        readonly Font regular,bold;
        readonly RectTransform screen,card,toast,prompt,marker,meter;
        readonly Canvas canvas;
        readonly Material ink;
        readonly Image focus,black;
        readonly Text title,detail,target,subheading,stats,landmarks,discovered,pace,mode,reading,roll;
        readonly Text[] keys=new Text[7], descriptions=new Text[7];
        bool piloting,diving;
        int lastReading=-1,lastRoll=-999;
        float sampleTime;
        readonly bool vr;
        readonly Color ivory=new(.985f,.977f,.889f), gold=new(.98f,.805f,.44f), mint=new(.55f,.954f,.826f);
        readonly Color dark=new(.027f,.095f,.106f,.92f);
        readonly Sprite circle;
        int seen;
        float until,refresh;
        Creature hover;
        public bool Open => card.gameObject.activeSelf;
        public bool Visible { set => canvas.enabled=value; }
        public static string DisplayName(string species) => species=="ReefTang" ? "Reef tang" : species;

        public FieldGuide(Transform camera,bool xr)
        {
            vr=xr;
            seen=PlayerPrefs.GetInt("vesper.forms",0);
            ink=Valley.Mat("Sight");
            regular=Resources.Load<Font>("AtkinsonHyperlegible-Regular");
            bold=Resources.Load<Font>("AtkinsonHyperlegible-Bold");
            var go=new GameObject("Field guide",typeof(RectTransform),typeof(Canvas));
            canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.sortingOrder=310;
            canvas.worldCamera=camera.GetComponent<Camera>();
            screen=go.GetComponent<RectTransform>();
            screen.SetParent(camera,false);
            screen.sizeDelta=new Vector2(1600,900);
            screen.localScale=Vector3.one*(xr?.00305f:.00275f);
            screen.localPosition=Vector3.forward*2;
            circle=Disc();
            Box(screen,"Finder rim",0,0,11,11,new Color(0,0,0,.45f),true);
            focus=Box(screen,"Focus",0,0,6,6,ivory,true);
            prompt=Panel(0,-58,312,42,"In focus",dark);
            target=Label(prompt,0,0,300,40,21,ivory,true);
            prompt.gameObject.SetActive(false);
            meter=Panel(0,xr?-208:-221,270,38,"Movement",dark);
            mode=Label(meter,-57,0,148,34,17,gold,true);
            Box(meter,"Divider",16,0,1,19,new Color(.74f,.86f,.86f,.43f));
            reading=Label(meter,73,0,112,34,19,ivory,true);
            roll=Label(meter,0,34,245,28,17,ivory,true);
            var plate=Box(meter,"Bank angle",0,34,144,28,dark);
            plate.rectTransform.SetAsFirstSibling();
            roll.gameObject.SetActive(false);
            plate.gameObject.SetActive(false);
            rollPlate=plate;
            meter.gameObject.SetActive(false);
            toast=Panel(0,xr?-307:-332,748,88,"Arrival",dark);
            Box(toast,"Mark",0,43,76,3,gold);
            title=Label(toast,0,14,708,41,27,ivory,true);
            detail=Label(toast,0,-19,742,36,20,mint);
            toast.gameObject.SetActive(false);

            var binding=Panel(0,0,1080,556,"Field journal",new Color(.018f,.065f,.075f,.978f));
            card=binding;
            marker=MakeMap(binding);
            var page=Rect(card,"Field notes",170,0,732,556);
            Box(page,"Sun",0,275,152,5,gold);
            Label(page,0,228,720,44,30,ivory,true).text="V E S P E R     /     FIELD GUIDE";
            subheading=Label(page,0,187,720,38,22,mint);
            Box(page,"Divider",0,158,658,1,new Color(.65f,.83f,.8f,.38f));
            for(int i=0;i<keys.Length;i++)
            {
                keys[i]=Label(page,-236,131-i*28,176,28,20,gold,true,TextAnchor.MiddleLeft);
                descriptions[i]=Label(page,89,131-i*28,476,28,20,ivory,false,TextAnchor.MiddleLeft);
            }
            Controls(false);
            Label(page,-236,-65,176,28,20,gold,true,TextAnchor.MiddleLeft).text=vr?"Left trigger":"G";
            pace=Label(page,89,-65,476,28,20,ivory,false,TextAnchor.MiddleLeft);
            Box(page,"Divider",0,-94,658,1,new Color(.65f,.83f,.8f,.38f));
            landmarks=Label(page,0,-123,727,37,19,mint);
            stats=Label(page,0,-161,711,36,20,gold,true);
            discovered=Label(page,0,-195,737,35,18,ivory);
            Label(page,0,-244,715,33,18,mint,true).text=vr?
                "A   GO TO FALLS LOOKOUT             X   CLOSE GUIDE":
                "SHIFT   GO TO FALLS LOOKOUT             TAB   CLOSE GUIDE";
            card.gameObject.SetActive(false);
            black=Box(screen,"Blink",0,0,5000,5000,Color.black);
            Fade(0);
        }

        RectTransform MakeMap(RectTransform binding)
        {
            const int w=321,h=514;
            var relief=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels=new Color32[w*h];
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++)
            {
                float x=i-160,z=j-257;
                float y=Valley.Height(x,z);
                float level=Valley.Water(x,z);
                float slope=Valley.Height(x+.85f,z-.62f)-y;
                float shadow=Clamp(.86f-.19f*slope,.51f,1.19f);
                Color dye=Color.Lerp(new Color(.29f,.50f,.344f),new Color(.96f,.885f,.691f),y/111);
                dye=Color.Lerp(dye,new Color(.17f,.36f,.235f),.52f*Valley.Noise(.072f*x,.072f*z));
                if(y-level<.46f)dye=new Color(.85f,.75f,.5f);
                if(y<=level)dye=Color.Lerp(new Color(.11f,.57f,.56f),new Color(.016f,.163f,.257f),
                    Valley.Step(0,18,level-y));
                else if(Repeat(y,9)<.75f)shadow*=.77f;
                if((i+15)%50==0 || (j-7)%50==0)shadow+=.065f;
                dye*=shadow; dye.a=1;
                pixels[j*w+i]=dye;
            }
            relief.SetPixels32(pixels);
            relief.Apply(false,true);
            var sheet=Box(binding,"Survey", -357,0,w,h,Color.white);
            sheet.sprite=Sprite.Create(relief,new Rect(0,0,w,h),Vector2.one*.5f);
            var chart=sheet.rectTransform;
            void Site(string name,int x,int z,int offset,int height)
            {
                Box(chart,"Pin",x,z,13,13,dark,true);
                Box(chart,"Pin",x,z,8,8,gold,true);
                float width=name.Length*8.4f+17;
                Box(chart,"Legend",x+offset,z+height,width,24,dark);
                Label(chart,x+offset,z+height,width,26,16,ivory,true).text=name;
            }
            Site("Vesper Falls",14,100,39,24);
            Site("Lookout",(int)Valley.Spur,104,-51,8);
            Site("Echo Cave",-82,42,-21,23);
            Site("Meadow",0,0,-49,-22);
            Site("Prism Reef",0,-156,-56,20);
            Site("Sea Arch",0,-178,52,-8);
            Label(chart,-121,226,50,28,19,ivory,true).text="N";
            Box(chart,"Scale",97,-229,50,2,ivory);
            Label(chart,97,-212,76,24,16,ivory).text="50 m";
            var cursor=Rect(chart,"You",0,0,26,26);
            Box(cursor,"Halo",0,0,20,20,dark,true);
            Box(cursor,"Pointer",0,10,4,13,Color.white);
            Box(cursor,"Position",0,0,13,13,mint,true);
            return cursor;
        }

        static Sprite Disc()
        {
            const int n=64;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float d=new Vector2(x-31.5f,y-31.5f).magnitude;
                tex.SetPixel(x,y,new Color(1,1,1,Clamp01(31-d)));
            }
            tex.Apply();
            return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f);
        }

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchoredPosition=new Vector2(x,y);
            rect.sizeDelta=new Vector2(w,h);
            return rect;
        }

        Image Box(Transform parent,string name,float x,float y,float w,float h,Color color,bool disc=false)
        {
            var image=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            image.color=color;
            image.material=ink;
            image.raycastTarget=false;
            if(disc)image.sprite=circle;
            return image;
        }

        RectTransform Panel(float x,float y,float w,float h,string name,Color color) =>
            Box(screen,name,x,y,w,h,color).rectTransform;

        Text Label(Transform parent,float x,float y,float w,float h,int size,Color color,bool heavy=false,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var label=Rect(parent,"Lettering",x,y,w,h).gameObject.AddComponent<Text>();
            label.material=ink;
            label.font=heavy?bold:regular;
            label.color=color;
            label.raycastTarget=false;
            label.alignment=align;
            label.fontSize=size;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            return label;
        }

        public void Pace(bool gentle) => pace.text=gentle?"Gentle on   /   restore lean and stride motion":"Gentle pace   /   no view tilt or run shake";

        void Controls(bool pilot)
        {
            piloting=pilot;
            void Line(int index,string input,string note)
            {
                keys[index].text=input;
                descriptions[index].text=note;
            }
            if(pilot)
            {
                Line(0,vr?"Left stick":"S / W",vr?"Pull back to climb, push forward to dive":"Climb / dive");
                Line(1,vr?"Left stick":"A / D","Roll to turn, centre to hold, reverse to level");
                Line(2,vr?"Right stick":"Space / Ctrl",vr?"Push for cruise, pull to brake and hover":"Start cruising / brake to a stop");
                Line(3,vr?"A":"Shift","Tap to toggle boost");
            }
            else
            {
                Line(0,vr?"Left stick":"W A S D","Walk or swim in the direction you face");
                Line(1,vr?"A":"Shift","Tap to run, tap again to walk");
                Line(2,vr?"Right stick":"Mouse",vr?"Turn smoothly left or right":"Look around and aim");
                Line(3,vr?"Right grip":"Space","Jump on land, dive in water, dig as a rabbit");
            }
            Line(4,vr?"Right trigger":"Click or E","Take the form of the animal in focus");
            Line(5,vr?"B":"Q",diving?"Rise to the surface":"Return to human form");
            Line(6,vr?"Y":"R","Return to the starting meadow");
        }

        readonly Image rollPlate;
        public void Motion(bool pilot,bool fast,bool swim,bool digging,float speed,bool cruising,bool diver=false,bool rising=false,float bank=0,bool jumping=false)
        {
            if(pilot!=piloting || diver!=diving)
            {
                diving=diver;
                Controls(pilot);
            }
            bool show=!Open && (pilot || fast || swim || jumping);
            if(meter.gameObject.activeSelf!=show)meter.gameObject.SetActive(show);
            if(!show)return;
            if(roll.gameObject.activeSelf!=pilot){roll.gameObject.SetActive(pilot);rollPlate.gameObject.SetActive(pilot);}
            string label=jumping?"IN AIR":rising?"RISING":pilot?(!cruising?"HOVER":fast?"BOOST":"CRUISE"):
                swim?(fast?"FAST SWIM":"SWIM"):digging?"FAST DIG":"RUN";
            if(mode.text!=label) mode.text=label;
            if(Time.time<sampleTime)return;
            sampleTime=Time.time+.12f;
            int angle=RoundToInt(bank);
            if(pilot && angle!=lastRoll)
            {
                roll.text=angle==0?"LEVEL":Abs(angle)==180?"INVERTED":
                    (angle<0?"LEFT   ":"RIGHT   ")+Abs(angle)+"°";
                lastRoll=angle;
            }
            int km=RoundToInt(speed*3.6f);
            if(km!=lastReading)reading.text=km+" km/h";
            lastReading=km;
        }

        public void Fade(float value)
        {
            black.enabled=value>.001f;
            black.color=new Color(.002f,.007f,.012f,value);
        }

        public void Discover(Species s)
        {
            int mask=1<<(int)s;
            if((seen&mask)!=0)return;
            seen|=mask;
            PlayerPrefs.SetInt("vesper.forms",seen);
            PlayerPrefs.Save();
        }

        public void Say(string line1,string line2,float seconds)
        {
            title.text=line1; detail.text=line2;
            until=Time.time+seconds;
        }

        public void Toggle()
        {
            card.gameObject.SetActive(!Open);
            until=refresh=0;
            if(!Open)return;
            string log="";
            int count=0;
            int total=System.Enum.GetValues(typeof(Species)).Length;
            for(int i=0;i<total;i++)
            {
                if((seen&(1<<i))==0)continue;
                if(count++>0)log+="   ·   ";
                log+=DisplayName(((Species)i).ToString());
            }
            stats.text=$"FORMS DISCOVERED     {count} / {total}";
            discovered.fontSize=count>9?14:count>7?16:18;
            discovered.text=count>0?log:"Look for a lion, rabbit and eagle in the meadow.";
        }

        public void Show(Creature aim,string form,Vector3 p,float speed,bool air,bool cave,bool digging,bool diver=false)
        {
            if(aim!=hover)
            {
                hover=aim;
                prompt.gameObject.SetActive(aim!=null);
                focus.color=aim!=null?gold:ivory;
                if(aim!=null)target.text=DisplayName(aim.name)+"    /    "+(vr?"Right trigger":"Click to become");
            }
            bool note=!Open && Time.time<until;
            if(toast.gameObject.activeSelf!=note)toast.gameObject.SetActive(note);
            if(!Open || Time.time<refresh)return;
            refresh=Time.time+.15f;
            marker.anchoredPosition=new Vector2(Clamp(p.x,-150,150),Clamp(p.z,-245,245));
            marker.localRotation=Quaternion.Euler(0,0,-screen.eulerAngles.y);
            bool underwater=diver || form=="ReefTang" || form=="Lionfish" || form=="Moonray";
            string place=underwater?p.z< -118?"Prism Reef":p.z>100?"Headwaters":p.z>39?"The Blue Pool":"River Basin":
                digging?"Underground":cave?p.x<0?"Echo Cavern":"Veil Grotto":
                air?"Open sky":p.z<Valley.Beach(p.x)+6?"Mare Lumen":p.y>32?"The Highlands":"River Basin";
            float depth=Valley.Water(p.x,p.z)-p.y-(diver?1.64f:0);
            subheading.text=DisplayName(form)+"     /     "+place+"     /     "+RoundToInt(underwater?Max(0,depth):p.y)+(underwater?" m deep":" m elevation");
            Vector2 here=new Vector2(p.x,p.z);
            string Bearing(Vector2 destination)
            {
                var d=destination-here;
                float angle=Atan2(d.x,d.y)*Rad2Deg-screen.eulerAngles.y;
                float delta=DeltaAngle(0,angle);
                string cue=Abs(delta)<13?"ahead":Abs(delta)>158?"behind":delta<0?"left":"right";
                return RoundToInt(d.magnitude)+" m "+cue;
            }
            landmarks.text=underwater ?
                "Sea arch   "+Bearing(new Vector2(0,-178))+"      ·      Lagoon   "+Bearing(new Vector2(14,64))+"      ·      Reef   "+Bearing(new Vector2(0,-152)):
                "Falls   "+Bearing(Valley.Mouths[0])+"      ·      Mountain cave   "+Bearing(Valley.Mouths[1])+"      ·      Reef   "+Bearing(new Vector2(0,-152));
        }
    }
}
