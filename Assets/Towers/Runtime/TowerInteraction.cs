using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace RoomSiege.Towers
{
    public sealed class TowerShopDrag : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public TowerHost Host;
        public string TowerId;
        private bool dragged;
        private bool selecting;
        public void OnPointerDown(PointerEventData data){dragged=selecting=false;}
        public void OnPointerClick(PointerEventData data)
        { if(!dragged)Host.Choose(TowerId);Host.SuppressTap();dragged=false; }
        public void OnBeginDrag(PointerEventData data){dragged=true;selecting=Host.Choose(TowerId);if(selecting)OnDrag(data);}
        public void OnDrag(PointerEventData data)
        {if(selecting&&TryRay(data,out var ray))Host.Preview(ray);Host.SuppressTap();}
        public void OnEndDrag(PointerEventData data)
        {
            if(selecting&&TryRay(data,out var ray))Host.Tap(ray);
            Host.SuppressTap();selecting=false;
        }
        private void OnDisable(){dragged=selecting=false;}
        private bool TryRay(PointerEventData data,out Ray ray)
        {
            if(data is TrackedDeviceEventData tracked && tracked.rayPoints!=null && tracked.rayPoints.Count>=2)
            {ray=new Ray(tracked.rayPoints[0],tracked.rayPoints[1]-tracked.rayPoints[0]);return true;}
            if(Host.Head!=null){ray=Host.Head.ScreenPointToRay(data.position);return true;}
            ray=default;return false;
        }
    }

    public sealed class TowerGrabProxy : MonoBehaviour
    {
        private TowerHost host;
        private string id;
        private Transform home;
        private Vector3 homePosition,homeScale;
        private Quaternion homeRotation;
        private TowerGripInteractable grab;
        private Collider hitBox;
        private bool available,visible=true;
        public bool Held {get;private set;}
        public string TowerId=>id;
        private SpatialTowerDisplay display;
        private Material material;
        private Transform hand;
        private bool near,accepted,returnHome;
        private string appearanceKey;
        public void SetTowerId(string value){if(!Held)id=value;}
        public void SetAppearance(string key,Color tint)
        {
            if(Held||appearanceKey==key)return;
            appearanceKey=key;
            if(display!=null)display.Show(id,material,tint);
        }
        public void Initialize(TowerHost host,string id)
        {
            this.host=host;this.id=id;home=transform.parent;homePosition=transform.localPosition;homeScale=transform.localScale;
            transform.localRotation=Quaternion.Euler(0,-30,0);homeRotation=transform.localRotation;
            var box=gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*.003f;box.size=new Vector3(.09f,.078f,.11f);hitBox=box;
            var body=gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            grab=gameObject.AddComponent<TowerGripInteractable>();grab.movementType=XRBaseInteractable.MovementType.Instantaneous;
            grab.CanStart=()=>visible&&host!=null&&!host.ExternalPlacementMode&&host.CanChoose(this.id,out _);
            grab.throwOnDetach=false;grab.retainTransformParent=false;
            grab.useDynamicAttach=true;
            grab.selectEntered.AddListener(Grabbed);grab.selectExited.AddListener(Released);
            material=new Material(Resources.Load<Shader>("RoomSiegeHologram")){renderQueue=4001};
            var model=new GameObject("Actual 3D weapon preview");model.transform.SetParent(transform,false);
            model.transform.localPosition=Vector3.down*.03f;model.transform.localScale=Vector3.one*.24f;
            display=model.AddComponent<SpatialTowerDisplay>();
            display.PresentationOverlay=true;
            SetAppearance(id,TowerVisuals.ColorFor(id));
        }
        public void SetAvailable(bool value)
        {
            available=value;
            // Finish an ongoing grip cleanly. The transaction still rechecks funds on placement.
            if(Held)return;
            if(grab!=null)grab.enabled=value;
            if(hitBox!=null)hitBox.enabled=value;
        }
        public void SetVisible(bool value)
        {
            visible=value;
            if(display!=null)display.gameObject.SetActive(value||Held);
        }
        private void Grabbed(SelectEnterEventArgs args)
        {
            hand=args.interactorObject.transform;near=args.interactorObject is XRDirectInteractor;
            Held=true;returnHome=false;accepted=host.BeginSpatialPurchase(this,id);
            host.SuppressTap();
        }
        private void Released(SelectExitEventArgs args)
        {
            Held=false;returnHome=true;
            if(host!=null&&accepted)host.ReleaseSpatial(this,transform.position,transform.rotation,near,hand,null,args.isCanceled);
            accepted=false;
            SetAvailable(available);
        }
        private void LateUpdate()
        {
            if(Held&&!accepted){grab.CancelGrip();Held=false;returnHome=true;}
            if(Held&&accepted)
            {
                if(!host.SpatialContextValid(this))
                {grab.CancelGrip();accepted=Held=false;host.CancelSpatial(this);returnHome=true;}
                else host.PreviewSpatial(this,transform.position,near,hand,null);
            }
            if(returnHome||Held&&!accepted)RestoreHome();
            if(display!=null)display.gameObject.SetActive(visible||Held);
            if(display!=null)display.SetHovered(grab!=null&&(grab.isHovered||Held));
        }
        private void RestoreHome()
        {
            if(home==null)return;
            transform.SetParent(home,false);transform.localPosition=homePosition;transform.localRotation=homeRotation;transform.localScale=homeScale;
            returnHome=false;
        }
        private void OnDisable(){if(host!=null)host.CancelSpatial(this);Held=accepted=false;RestoreHome();}
        private void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
