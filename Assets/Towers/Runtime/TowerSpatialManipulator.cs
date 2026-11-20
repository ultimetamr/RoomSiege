using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace RoomSiege.Towers
{
    // The model moves while held; placement/nav/economy commit together only on release.
    public sealed class TowerSpatialManipulator : MonoBehaviour,RoomSiege.UI.IWorldNearAction
    {
        private TowerHost host;
        private TowerView view;
        private TowerGripInteractable grab;
        private Transform hand;
        private bool accepted,near;
        private Vector3 gripStart;
        private Quaternion rotationStart;
        private float gripTime;
        public bool Held {get;private set;}
        public void Initialize(TowerHost owner,TowerView towerView)
        {
            host=owner;view=towerView;
            var body=gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            grab=gameObject.AddComponent<TowerGripInteractable>();grab.movementType=XRBaseInteractable.MovementType.Instantaneous;
            grab.CanStart=()=>host!=null&&host.CanManipulateExisting(view.Tower);
            grab.throwOnDetach=false;grab.retainTransformParent=true;grab.useDynamicAttach=true;
            grab.selectEntered.AddListener(Grabbed);grab.selectExited.AddListener(Released);
            grab.hoverEntered.AddListener(_=>view.SetHovered(true));
            grab.hoverExited.AddListener(_=>{if(!grab.isHovered)view.SetHovered(false);});
        }
        private void Grabbed(SelectEnterEventArgs args)
        {
            gripStart=transform.position;rotationStart=transform.rotation;gripTime=Time.unscaledTime;
            hand=args.interactorObject.transform;near=args.interactorObject is XRDirectInteractor;
            accepted=host.BeginSpatialMove(this,view.Tower);
            Held=accepted;view.IsManipulated=accepted;
            host.SuppressTap();
        }
        private void LateUpdate()
        {
            if(!accepted){Restore();return;}
            if(!host.SpatialContextValid(this))
            {grab.CancelGrip();host.CancelSpatial(this);accepted=Held=false;view.IsManipulated=false;Restore();return;}
            host.PreviewSpatial(this,transform.position,near,hand,view.Tower);
        }
        private void Released(SelectExitEventArgs args)
        {
            if(!accepted){Restore();return;}
            accepted=Held=false;view.IsManipulated=false;
            if(!args.isCanceled&&near&&host.SpatialContextValid(this)&&Time.unscaledTime-gripTime<.35f&&
               Vector3.Distance(gripStart,transform.position)<.045f&&Quaternion.Angle(rotationStart,transform.rotation)<12)
            {
                host.CancelSpatial(this);Restore();host.OpenTowerManagement(view.Tower);return;
            }
            host.ReleaseSpatial(this,transform.position,transform.rotation,near,hand,view.Tower,args.isCanceled);
            Restore();
        }
        public bool TryNearAction()=>host!=null&&host.TryNearInspect(view.Tower);
        private void Restore()
        {
            if(view==null||view.Tower==null)return;
            transform.SetPositionAndRotation(view.Tower.Cell.Center,Quaternion.Euler(0,view.Tower.PlacementYaw,0));
        }
        private void Update()
        {
            // Rejected selections cannot move a weapon during combat or a modal page.
            if(!Held)Restore();
        }
        private void OnDisable()
        {
            accepted=Held=false;if(view!=null)view.IsManipulated=false;
            if(host!=null)host.CancelSpatial(this);
        }
    }
}
