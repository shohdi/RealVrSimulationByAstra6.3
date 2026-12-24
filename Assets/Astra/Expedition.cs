using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astra
{
    public sealed partial class Expedition : MonoBehaviour
    {
        Camera view;
        Transform habitat, rig;
        Light sun;

        void Awake()
        {
            Random.InitState(62819);
            var cameraObject=new GameObject("Eyes",typeof(Camera),typeof(AudioListener));
            cameraObject.tag="MainCamera";
            view=cameraObject.GetComponent<Camera>();
            view.nearClipPlane=.035f;
            view.farClipPlane=910;
            view.fieldOfView=68;
            view.allowHDR=false;
            view.allowMSAA=true;
            rig=new GameObject("Tracking origin").transform;
            view.transform.SetParent(rig,false);
            habitat=new GameObject("The Vesper basin").transform;
            habitat.SetParent(transform,false);
            Lighting();
            Valley.Build(habitat);
            rig.position=new Vector3(0,Valley.Height(0,0)+1.63f,0);
            Forest.Grow(habitat,Valley.Height,Valley.Tree,Valley.Meadow);
            Debug.Log("Valley generated in "+Time.realtimeSinceStartup+"s");
        }

        void Lighting()
        {
            QualitySettings.antiAliasing=Application.isMobilePlatform ? 2 : 4;
            QualitySettings.shadowDistance=Application.isMobilePlatform ? 36:68;
            QualitySettings.shadows=ShadowQuality.HardOnly;
            QualitySettings.shadowResolution=ShadowResolution.High;
            QualitySettings.shadowCascades=2;
            QualitySettings.pixelLightCount=1;
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            QualitySettings.vSyncCount=Application.isMobilePlatform ? 0 : 1;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.66f,.76f,.88f);
            RenderSettings.ambientEquatorColor=new Color(.55f,.61f,.64f);
            RenderSettings.ambientGroundColor=new Color(.36f,.32f,.27f);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.71f,.83f,.89f);
            RenderSettings.fogDensity=.00365f;
            var sky=Valley.Mat("Sky");
            sky.mainTexture=Resources.Load<Texture2D>("Skydome");
            sky.SetTexture("_Dust",Resources.Load<Texture2D>("aerial_grass_rock"));
            RenderSettings.skybox=sky;
            sun=new GameObject("Vesper sun").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.LookRotation(new Vector3(.55f,-.79f,-.47f));
            sun.intensity=1.19f;
            sun.color=new Color(1,.927f,.81f);
            sun.shadows=LightShadows.Hard;
            sun.shadowStrength=.76f;
            sun.shadowBias=.025f;
            sun.shadowNormalBias=.37f;
            RenderSettings.sun=sun;
        }
    }
}
