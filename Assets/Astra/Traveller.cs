using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Management;
using static UnityEngine.Mathf;

namespace Astra
{
    // The camera remains driven by OpenXR, including its late pose update.
    // Locomotion turns the parent around the current eye position. Physical
    // head motion is never quantised or filtered through the steering model.
    internal sealed class Traveller
    {
        public bool vr { get; private set; }
        public Vector2 move, steer;
        public bool sprint, boost, shift, release, ability, reset, guide, pace, paused;
        public Vector3 roomStep;
        public float crouch;
        public bool scripted;
        readonly Transform rig,head;
        InputActionAsset actions;
        InputAction turn,walk,run,change,back,use,help,home,tracking,fast;
        bool calibrated, centerOnFirstPose;
        Vector3 last,reference;
        float pitch,yaw,initialCourse;
        XRManagerSettings manualXR;

        public Traveller(Transform origin, Camera camera)
        {
            head=camera.transform;
            rig=origin;
            actions=Resources.Load<InputActionAsset>("Traveller");
            actions.Enable();
            turn=actions["Turn"]; walk=actions["Move"]; run=actions["Sprint"]; change=actions["Shift"];
            back=actions["Release"]; use=actions["Ability"]; help=actions["Guide"]; home=actions["Reset"];
            tracking=actions["Tracking"];
            fast=actions["Boost"];
            var args=Environment.GetCommandLineArgs();
            scripted=Array.IndexOf(args,"-survey")>=0;
            if(Array.IndexOf(args,"-vr")>=0 && !Application.isMobilePlatform && XRGeneralSettings.Instance)
            {
                manualXR=XRGeneralSettings.Instance.Manager;
                if(!manualXR.isInitializationComplete) manualXR.InitializeLoaderSync();
                if(manualXR.activeLoader)manualXR.StartSubsystems();
                else Debug.LogWarning("No OpenXR runtime found. Starting in desktop mode.");
            }
            vr=XRGeneralSettings.Instance && XRGeneralSettings.Instance.Manager &&
                XRGeneralSettings.Instance.Manager.activeLoader!=null;
            if(vr)
            {
                var driver=head.gameObject.AddComponent<TrackedPoseDriver>();
                driver.positionInput=new InputActionProperty(InputActionReference.Create(actions["Head"]));
                driver.rotationInput=new InputActionProperty(InputActionReference.Create(actions["Look"]));
                driver.trackingStateInput=new InputActionProperty(InputActionReference.Create(tracking));
                driver.updateType=TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
                driver.ignoreTrackingState=false;
                UnityEngine.XR.XRSettings.eyeTextureResolutionScale=Application.isMobilePlatform?.9f:1;
            }
            else if(!scripted)LockCursor(true);
            Debug.Log(vr ? "OpenXR tracking active" : "Desktop tracking active");
        }

        public void Dispose()
        {
            if(actions) actions.Disable();
            if(manualXR && manualXR.activeLoader)
            {
                manualXR.StopSubsystems();
                manualXR.DeinitializeLoader();
            }
            if(!scripted) LockCursor(false);
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!locked;
        }

        public void Recenter(float heading=0)
        {
            initialCourse=heading;
            yaw=heading-(vr?head.localEulerAngles.y:0);
            rig.localRotation=Quaternion.Euler(0,yaw,0);
            pitch=0;
            if(!vr)head.localRotation=Quaternion.identity;
            calibrated=false;
            centerOnFirstPose=vr;
            crouch=0;
        }

        // Apply artificial bank about the travel axis, independent of where
        // the user looks. The tracked head remains a normal child transform.
        public void Orient(float yawStep=0,float course=0,float nose=0,float bank=0)
        {
            yaw=Repeat(yaw+yawStep+180,360)-180;
            rig.localRotation=Quaternion.Euler(0,course,0)*Quaternion.Euler(-nose,0,-bank)*
                Quaternion.Euler(0,yaw-course,0);
        }

        public void Read()
        {
            move=steer=Vector2.zero;
            roomStep=Vector3.zero;
            sprint=boost=shift=release=ability=reset=guide=pace=false;
            paused=true;
            if(vr)
            {
                if(!Application.isFocused || (tracking.ReadValue<int>() & 3)!=3)
                {
                    calibrated=false;
                    return;
                }
                paused=false;
                steer=turn.ReadValue<Vector2>();
                Vector3 pos=actions["Head"].ReadValue<Vector3>();
                if(!calibrated)
                {
                    if(centerOnFirstPose)
                    {
                        yaw=initialCourse-actions["Look"].ReadValue<Quaternion>().eulerAngles.y;
                        Orient();
                        centerOnFirstPose=false;
                    }
                    last=reference=pos;
                    calibrated=true;
                }
                if(calibrated)
                {
                    roomStep=Quaternion.Euler(0,yaw,0)*Vector3.ProjectOnPlane(pos-last,Vector3.up);
                    if(roomStep.magnitude>.4f) { roomStep=Vector3.zero; reference=pos; }
                    crouch=Clamp(pos.y-reference.y,-1.16f,.48f);
                    last=pos;
                }
                move=walk.ReadValue<Vector2>();
                if(move.sqrMagnitude<.028f)move=Vector2.zero;
                boost=fast.WasPressedThisFrame();
                sprint=run.IsPressed(); shift=change.WasPressedThisFrame(); release=back.WasPressedThisFrame();
                ability=use.WasPressedThisFrame(); guide=help.WasPressedThisFrame(); reset=home.WasPressedThisFrame();
                pace=actions["Pace"].WasPressedThisFrame();
                return;
            }
            var k=Keyboard.current;
            var m=Mouse.current;
            if(k==null || m==null)return;
            if(k.escapeKey.wasPressedThisFrame)
            {
                if(Cursor.lockState==CursorLockMode.Locked)LockCursor(false);
                else Application.Quit();
                return;
            }
            if(Cursor.lockState!=CursorLockMode.Locked)
            {
                if(m.leftButton.wasPressedThisFrame)LockCursor(true);
                return;
            }
            paused=false;
            var delta=m.delta.ReadValue()*.096f;
            yaw+=delta.x;
            pitch=Clamp(pitch-delta.y,-87,87);
            head.localRotation=Quaternion.Euler(pitch,0,0);
            move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)).normalized;
            boost=k.shiftKey.wasPressedThisFrame;
            shift=m.leftButton.wasPressedThisFrame || k.eKey.wasPressedThisFrame;
            release=k.qKey.wasPressedThisFrame || m.rightButton.wasPressedThisFrame;
            steer.y=(k.spaceKey.isPressed?1:0)-(k.ctrlKey.isPressed?1:0);
            ability=k.spaceKey.wasPressedThisFrame;
            guide=k.tabKey.wasPressedThisFrame || k.hKey.wasPressedThisFrame;
            reset=k.rKey.wasPressedThisFrame;
            pace=k.gKey.wasPressedThisFrame;
        }
    }
}
