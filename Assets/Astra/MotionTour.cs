#if UNITY_STANDALONE_WIN
using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    public sealed partial class Expedition
    {
        // Drive the same movement and sound code as the player at fixed intervals.
        // Store only a movie under Builds, never capture input or system audio.
        IEnumerator MotionTour()
        {
            Time.captureFramerate=30;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            const int width=1280,height=720;
            var buffer=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
            var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Motion"));
            Directory.CreateDirectory(dir);
            view.targetTexture=buffer;
            view.enabled=false;
            if(!AudioRenderer.Start()){ Debug.LogError("Offline mixer unavailable");Application.Quit(1);yield break; }
            Debug.Log("Motion sample rate "+AudioSettings.outputSampleRate+" channels "+AudioSettings.speakerMode);
            var stream=File.Create(Path.Combine(dir,"Sound.f32le"));
            int n=0;
            int[] lengths={120,120,120,228,165,120,120,207};
            for(int shot=0;shot<lengths.Length;shot++)
            {
                Home();
                foreach(var a in herd)a.Reset();
                if(shot==1 || shot==5)Switch(herd[0]);
                if(shot==2)Switch(herd[1]);
                if(shot==3)Switch(herd[2]);
                if(shot==4)Switch(herd.Find(a=>a.species==Species.ReefTang && a.Position.z< -135));
                if(shot==1 || shot==2)feet=new Vector3(.35f,Valley.Height(.35f,-27),-27);
                if(shot==3){feet=new Vector3(-8,68,-61);airborne=true;}
                if(shot==4)
                {
                    feet=new Vector3(0,-5.8f,-146);
                    course=180;
                    controls.Orient(180);
                }
                if(shot==5)feet=new Vector3(Valley.River(5),-draft,5);
                if(shot==6)
                {
                    feet=Landing(new Vector3(0,0,-163));
                    controls.Orient(180);
                    Dive();
                    feet.y=-6.8f-EyeLevel;
                    enteringWater=false;
                }
                if(shot==7)Lookout();
                controls.move=controls.steer=Vector2.zero;
                hud.Visible=true;
                for(int j=-18;j<lengths[shot];j++)
                {
                    float t=Clamp01(j/(float)(lengths[shot]-1));
                    controls.boost=controls.ability=false;
                    if(shot<=2)
                    {
                        controls.move=j<0?Vector2.zero:Vector2.up;
                        controls.boost=j==(shot==0?64:24);
                        var look=Lerp(shot==0?76:60,shot==2?-4:5,Valley.Step(.28f,.66f,t));
                        view.transform.localRotation=Quaternion.Euler(look,0,0);
                    }
                    else if(shot==3)
                    {
                        controls.boost=j==5 || j==60;
                        float roll=j<12?0:j<24?1:j<49?0:j<61?-1:j<83?0:j<143?-1:j<160?0:j<220?-1:0;
                        controls.move=new Vector2(roll,0);
                        view.transform.localRotation=Quaternion.Euler(26+10*Sin(t*PI*2),0,0);
                    }
                    else if(shot==4)
                    {
                        controls.boost=j==6;
                        float roll=j<12?0:j<31?-.54f:j<42?0:j<80?.54f:j<91?0:j<110?-.54f:0;
                        controls.move=j<0?Vector2.zero:new Vector2(roll,Lerp(.42f,-.18f,Valley.Step(.12f,.36f,t)));
                        view.transform.localRotation=Quaternion.Euler(3,0,0);
                    }
                    else if(shot==6)
                    {
                        controls.boost=j==0;
                        controls.move=j<0?Vector2.zero:new Vector2(0,Lerp(.41f,-.32f,Valley.Step(.2f,.5f,t)));
                        view.transform.localRotation=Quaternion.Euler(13+10*Sin(2*PI*t),0,0);
                    }
                    else if(shot==7)
                    {
                        controls.boost=j==0;
                        controls.ability=j==51;
                        controls.move=j<0 || j>51?Vector2.zero:Vector2.up;
                        float pitch=15+53*Valley.Step(.17f,.48f,t)-91*Valley.Step(.69f,.9f,t);
                        view.transform.localRotation=Quaternion.Euler(pitch,0,0);
                    }
                    else
                    {
                        if(j==43)Switch(null);
                        controls.move=j>=0 && j<43?Vector2.up:Vector2.zero;
                        view.transform.rotation=j<43?Quaternion.Euler(41,0,0):
                            Quaternion.LookRotation(herd[0].Center-(feet+Up*EyeLevel));
                    }
                    Move(1f/30);Pose();Wildlife(1f/30);Mix();
                    hud.Show(null,Form,feet,speed,airborne,cave,underground,diver);
                    hud.Motion(Pilot,Fast,Swimming,underground,speed,cruising,diver,rising,bank,jumping);
                    yield return new WaitForEndOfFrame();
                    int count=AudioRenderer.GetSampleCountForCaptureFrame();
                    using(var pcm=new NativeArray<float>(count*2,Allocator.Temp))
                    {
                        if(!AudioRenderer.Render(pcm))Debug.LogError("Audio capture failed");
                        if(j>=0)
                        {
                            var bytes=pcm.Reinterpret<byte>(sizeof(float)).ToArray();
                            stream.Write(bytes,0,bytes.Length);
                        }
                    }
                    if(j<0)continue;
                    if(j%30==0)Debug.Log($"Motion {shot}/{j} {Form} at {feet}, speed {speed:F2}, bank {bank:F2}");
                    view.Render();
                    var old=RenderTexture.active;
                    RenderTexture.active=buffer;
                    frame.ReadPixels(new Rect(0,0,width,height),0,0);
                    frame.Apply();
                    RenderTexture.active=old;
                    File.WriteAllBytes(Path.Combine(dir,n++.ToString("D4")+".jpg"),frame.EncodeToJPG(94));
                }
            }
            stream.Dispose();
            AudioRenderer.Stop();
            buffer.Release();
            Destroy(frame);
            Debug.Log("Motion frames "+n);
            Application.Quit();
        }
    }
}
#endif
