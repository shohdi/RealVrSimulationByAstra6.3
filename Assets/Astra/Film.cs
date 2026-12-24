#if UNITY_STANDALONE_WIN
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    public sealed partial class Expedition
    {
        // Deterministic in-engine walk-through for checking the shaders and
        // animations over time on the Windows player. No external media.
        IEnumerator Film()
        {
            Time.captureFramerate=30;
            Application.targetFrameRate=-1;
            QualitySettings.vSyncCount=0;
            var target=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            var frame=new Texture2D(1600,900,TextureFormat.RGB24,false);
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Frames"));
            Directory.CreateDirectory(dir);
            view.targetTexture=target;
            view.enabled=false;
            hud.Visible=false;
            int number=0;
            foreach(int cut in new[]{0,8,9,1,2,3,10,4,5,11,6,7})
            {
                Home();
                foreach(var a in herd)a.Reset();
                controls.move=controls.steer=Vector2.zero;
                if(cut==1 || cut==2 || cut==7)Switch(herd[2]);
                if(cut==9)Switch(herd[0]);
                if(cut==4) {Switch(herd[1]);Dig();}
                if(cut==5 || cut==6)
                {
                    view.transform.rotation=Quaternion.Euler(0,180,0);
                    Switch(herd.Find(a=>a.species==(cut==5?Species.Moonray:Species.ReefTang) && a.Position.z< -119));
                }
                Creature portrait=cut==10?herd[1]:cut==11?herd.Find(a=>a.species==Species.Moonray && a.Position.z< -119):herd[0];
                if(cut==11)
                {
                    view.transform.rotation=Quaternion.Euler(0,180,0);
                    Switch(herd.Find(a=>a.species==Species.ReefTang && a.Position.z< -119));
                }
                for(int index=-28;index<120;index++)
                {
                    float t=Clamp01(index/119f),s=SmoothStep(0,1,t);
                    var ray=Vector3.zero;
                    switch(cut)
                    {
                        case 0:
                            feet.x=-.16f-.83f*t;
                            feet.z=.12f+2.24f*t;
                            feet.y=Valley.Height(feet.x,feet.z);
                            view.transform.rotation=Quaternion.Euler(Lerp(-7,7,s),Lerp(5,-3,t),0);
                            break;
                        case 1:
                            airborne=true;
                            feet=new Vector3(18-6*t,6+9*s,19+30*t);
                            view.transform.rotation=Quaternion.Euler(-9+6*s,-6+6*t,0);
                            speed=9;
                            break;
                        case 2:
                            airborne=true;
                            feet=new Vector3(11+7*t,35+13*s,47+39*t);
                            view.transform.rotation=Quaternion.Euler(70-12*s,2,0);
                            speed=12;
                            break;
                        case 3:
                            cave=true;
                            float z=98.5f+13*t;
                            Strata.Tunnel(14,z,out float floor,out _);
                            feet=new Vector3(14,z<100?.73f:floor,z);
                            view.transform.rotation=Quaternion.Euler(0,4*Sin(t*4),0);
                            break;
                        case 4:
                            if(index>0) Advance(-.03f*Sin(t*5),.049f,0);
                            view.transform.rotation=Quaternion.Euler(3*Sin(t*4),-14*Sin(t*5),0);
                            speed=1.55f;
                            break;
                        case 5:
                            feet=new Vector3(.6f-2*t,-5.6f-.84f*s,-142-10*t);
                            view.transform.rotation=Quaternion.Euler(4-8*t,182-8*s,0);
                            speed=2.5f;
                            break;
                        case 6:
                            feet=new Vector3(-.71f+s,-8.9f-.82f*t,-163-17.9f*t);
                            view.transform.rotation=Quaternion.Euler(-6+10*s,178,0);
                            speed=4.5f;
                            break;
                        case 7:
                            airborne=true;
                            feet=new Vector3(17-6*t,46+12*t,36+53*t);
                            view.transform.rotation=Quaternion.Euler(27-32*s,-6+18*s,0);
                            speed=13.5f;
                            break;
                        case 8:
                        case 10:
                            // Approach the creature from the side, then put it in focus.
                            var animal=portrait.model.transform;
                            Vector3 aimAt=portrait.Center;
                            Vector3 arc=Quaternion.AngleAxis(41-43*s,Vector3.up)*animal.forward;
                            Vector3 point=aimAt+portrait.size*(arc*(3.55f-1.1f*s)+Vector3.up*(.58f-.35f*s));
                            feet=point-Vector3.up*EyeLevel;
                            view.transform.rotation=Quaternion.LookRotation(aimAt-point);
                            if(index==70)
                            {
                                hud.Visible=true;
                                hud.Show(Select(point,view.transform.forward),Form,feet,speed,false,false,false);
                            }
                            break;
                        case 9:
                            if(index>0)Advance(.011f,.155f,0);
                            speed=4.65f;
                            view.transform.rotation=Quaternion.Euler(71-69*SmoothStep(0,1,Clamp01((t-.28f)*1.42f)),0,0);
                            break;
                        case 11:
                            ray=new Vector3(-.9f+1.8f*t,-6.4f+.58f*Sin(t*4),-154-8*t);
                            feet=ray+new Vector3(2.13f-3.47f*s,1.74f+.88f*s,-2.51f+.37f*s);
                            view.transform.rotation=Quaternion.LookRotation(ray-feet-Up*EyeLevel);
                            bodyRotation=Heading;
                            speed=2.4f;
                            break;
                    }
                    Pose(); Wildlife(1f/30); Mix();
                    if(cut==11)portrait.model.transform.SetPositionAndRotation(ray,Quaternion.Euler(0,168,0));
                    yield return new WaitForEndOfFrame();
                    if(index<0)continue;
                    view.Render();
                    var prior=RenderTexture.active;
                    RenderTexture.active=target;
                    frame.ReadPixels(new Rect(0,0,1600,900),0,0);
                    frame.Apply();
                    RenderTexture.active=prior;
                    File.WriteAllBytes(Path.Combine(dir,number++.ToString("D4")+".jpg"),frame.EncodeToJPG(93));
                }
                hud.Visible=false;
                hud.Show(null,Form,feet,0,false,false,false);
                Debug.Log("Captured shot "+cut);
            }
            target.Release();
            Destroy(frame);
            Application.Quit();
        }
    }
}
#endif
