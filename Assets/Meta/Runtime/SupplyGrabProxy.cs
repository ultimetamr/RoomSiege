using System.Collections.Generic;
using RoomSiege.Progression;
using RoomSiege.Towers;
using RoomSiege.UI;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace RoomSiege.Meta
{
    /// <summary>A physical inventory token; inventory is committed only by a valid release.</summary>
    public sealed class SupplyGrabProxy : MonoBehaviour
    {
        private Transform dock;
        private ProgressionController controller;
        private TowerGripInteractable grip;
        private Collider volume;
        private GameObject model;
        private MeshRenderer[] renderers;
        private readonly List<Material> materials=new List<Material>();
        private string id;
        private bool accepted;
        public bool Held {get;private set;}
        public string SupplyId=>id;
        public void Initialize(ProgressionController controller,Transform dock,SupplyDefinition item)
        {
            this.controller=controller;this.dock=dock;id=item.id;
            // Keep the token outside the modal hierarchy so closing its page cannot cancel the grip.
            transform.SetParent(controller.transform,false);SetDockPose();
            var body=gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var box=gameObject.AddComponent<BoxCollider>();box.size=new Vector3(.08f,.09f,.08f);volume=box;
            grip=gameObject.AddComponent<TowerGripInteractable>();grip.throwOnDetach=false;grip.retainTransformParent=false;
            grip.movementType=XRBaseInteractable.MovementType.Instantaneous;grip.useDynamicAttach=true;
            grip.CanStart=()=>dock!=null&&dock.gameObject.activeInHierarchy&&controller.CanGrabSupply(id);
            grip.selectEntered.AddListener(Grabbed);grip.selectExited.AddListener(Released);
            model=SupportDeviceModel.Create(transform,item);
            if(model!=null)
            {
                model.transform.localScale=Vector3.one*.26f;model.transform.localPosition=Vector3.down*.035f;
                renderers=model.GetComponentsInChildren<MeshRenderer>();
                foreach(var renderer in renderers)
                {
                    var copies=renderer.sharedMaterials;
                    for(int i=0;i<copies.Length;i++){copies[i]=new Material(copies[i]);materials.Add(copies[i]);}
                    renderer.sharedMaterials=copies;
                }
            }
        }
        private void Grabbed(SelectEnterEventArgs args)
        {Held=true;accepted=controller.BeginSpatialSupply(this,id);WorldInputPointer.ConsumePagePress();}
        private void Released(SelectExitEventArgs args)
        {
            Held=false;if(accepted&&controller!=null)controller.ReleaseSpatialSupply(this,transform.position,args.isCanceled);
            accepted=false;
        }
        private void LateUpdate()
        {
            if(dock==null){if(Held)grip.CancelGrip();Destroy(gameObject);return;}
            if(Held&&(!accepted||!controller.SpatialSupplyActive(this))){grip.CancelGrip();Held=accepted=false;}
            if(Held)controller.PreviewSpatialSupply(this,transform.position);else SetDockPose();
            bool visible=Held||dock.gameObject.activeInHierarchy;
            if(model!=null)model.SetActive(visible);
            volume.enabled=Held||visible&&controller.CanGrabSupply(id);
            foreach(var material in materials)material.renderQueue=Held?3000:4001;
            // The backpack uses a nested Canvas with order 110. Match the renderer's
            // sorting layer/order before queue sorting, otherwise its glass covers the token.
            if(renderers!=null)foreach(var renderer in renderers)renderer.sortingOrder=Held?0:120;
        }
        private void SetDockPose()
        {
            if(dock==null)return;
            transform.SetPositionAndRotation(dock.TransformPoint(new Vector3(0,0,-45)),dock.rotation*Quaternion.Euler(0,-28,0));
            transform.localScale=Vector3.one;
        }
        private void OnDisable(){if(grip!=null&&Held)grip.CancelGrip();controller?.CancelSpatialSupply(this);Held=accepted=false;}
        private void OnDestroy(){controller?.CancelSpatialSupply(this);foreach(var material in materials)if(material!=null)Destroy(material);}
    }
}
