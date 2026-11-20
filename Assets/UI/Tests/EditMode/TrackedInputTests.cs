using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace RoomSiege.UI.Tests
{
    public sealed class TrackedInputTests
    {
        private static void Tracked(UnityEngine.InputSystem.Controls.ButtonControl control,bool value)
        {
            using(var state=StateEvent.From(control.device,out var e))
            {control.WriteValueIntoEvent(value?1f:0f,e);InputState.Change(control.device,e);}
        }
        [Test]public void OpenXrAimPinchAndUiReleaseUseTheSameTrackedHand()
        {
            InputSystem.RegisterLayout<HandInteractionProfile.HandInteraction>("RoomSiegeTestHand");
            var hand=InputSystem.AddDevice<HandInteractionProfile.HandInteraction>("RoomSiegeTestHand");
            InputSystem.SetDeviceUsage(hand,UnityEngine.InputSystem.CommonUsages.RightHand);
            var root=new GameObject("Input test tracking origin");
            var go=new GameObject("Right input test ray");go.SetActive(false);go.transform.SetParent(root.transform,false);
            WorldInputPointer pointer=null;
            try
            {
                go.AddComponent<XRRayInteractor>();pointer=go.AddComponent<WorldInputPointer>();go.SetActive(true);
                if(pointer.Interactor==null)typeof(WorldInputPointer).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pointer,null);
                var update=typeof(WorldInputPointer).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);
                InputState.Change(hand.devicePosition,new Vector3(.2f,1.1f,.3f));
                InputState.Change(hand.deviceRotation,Quaternion.identity);
                Tracked(hand.isTracked,true);
                InputState.Change(hand.pointerPosition,new Vector3(.25f,1.2f,.35f));
                InputState.Change(hand.pointerRotation,Quaternion.Euler(0,30,0));
                Tracked(hand.pointer.isTracked,true);
                InputState.Change(hand.pinchPosition,new Vector3(.22f,1.12f,.31f));
                InputState.Change(hand.pinchRotation,Quaternion.identity);
                Tracked(hand.pinchPose.isTracked,true);
                InputState.Change(hand.pinchValue,0f);InputState.Change(hand.pointerActivateValue,0f);Tracked(hand.pointerActivated,false);
                update.Invoke(pointer,null);
                Assert.IsTrue(pointer.Tracked);Assert.IsTrue(pointer.DirectInteractor.enabled);
                Assert.Less(Vector3.Distance(go.transform.localPosition,hand.pointerPosition.ReadValue()),.001f);
                Assert.Less(Quaternion.Angle(go.transform.localRotation,hand.pointerRotation.ReadValue()),.01f);
                Assert.Less(Vector3.Distance(pointer.DirectInteractor.transform.localPosition,hand.pinchPosition.ReadValue()),.001f);
                InputState.Change(hand.pointerActivateValue,1f);Tracked(hand.pointerActivated,true);InputState.Change(hand.pinchValue,1f);update.Invoke(pointer,null);
                Assert.IsTrue(pointer.Interactor.uiPressInput.manualPerformed);
                Assert.IsTrue(pointer.Interactor.selectInput.manualPerformed,"A remote pinch must grab weapon models too");
                WorldInputPointer.ConsumePagePress();update.Invoke(pointer,null);
                Assert.IsFalse(pointer.Interactor.uiPressInput.manualPerformed);
                InputState.Change(hand.pointerActivateValue,0f);Tracked(hand.pointerActivated,false);InputState.Change(hand.pinchValue,0f);update.Invoke(pointer,null);
                Assert.IsFalse(pointer.Interactor.uiPressInput.manualPerformed);Assert.IsFalse(pointer.Interactor.selectInput.manualPerformed);
                Tracked(hand.pointer.isTracked,false);Tracked(hand.isTracked,false);update.Invoke(pointer,null);
                Assert.IsFalse(pointer.Tracked);Assert.IsFalse(pointer.Interactor.enabled);
            }
            finally
            {InputSystem.RemoveDevice(hand);Object.DestroyImmediate(root);InputSystem.RemoveLayout("RoomSiegeTestHand");}
        }
    }
}
