using RoomSiege.Visuals;
using UnityEngine;

namespace RoomSiege.Scan
{
    /// <summary>Cosmetic entrance frame. No colliders and no influence on the room's navigation data.</summary>
    public sealed class PortalVisual : MonoBehaviour
    {
        private FacetedMesh geometry;
        private Material material;
        private MeshRenderer surface;
        private MaterialPropertyBlock block;
        private LineRenderer beacon;
        private Material beaconMaterial;
        public void Build(Vector3 direction)
        {
            if(direction.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(direction,Vector3.up));
            geometry=new FacetedMesh("Breach gateway assembly");
            var armor=new Color(.35f,.41f,.49f,1);var glow=new Color(1,1,1,0);
            geometry.Ring(Vector3.up*.014f,.34f,.018f,.018f,Quaternion.identity,armor,24);
            geometry.Ring(Vector3.up*.025f,.31f,.004f,.005f,Quaternion.identity,glow,32);
            for(int side=-1;side<=1;side+=2)
            {
                geometry.Taper(new Vector3(side*.32f,.05f,0),.065f,.041f,.10f,Quaternion.identity,armor,8);
                geometry.Box(new Vector3(side*.33f,.21f,0),new Vector3(.035f,.32f,.06f),Quaternion.Euler(0,0,-side*12),armor);
                geometry.Box(new Vector3(side*.33f,.22f,-.034f),new Vector3(.008f,.21f,.008f),Quaternion.Euler(0,0,-side*12),glow);
            }
            // Segmented arch leaves an open sightline to real furniture behind the breach.
            for(int i=0;i<11;i++)
            {
                float a=(20+i*14)*Mathf.Deg2Rad;
                var p=new Vector3(Mathf.Cos(a)*.34f,.30f+Mathf.Sin(a)*.34f,0);
                geometry.Box(p,new Vector3(.075f,.018f,.023f),Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90),glow);
            }
            for(int i=0;i<3;i++)geometry.Box(new Vector3(0,.027f,.12f+i*.065f),new Vector3(.035f,.004f,.035f),Quaternion.Euler(0,45,0),glow);
            geometry.Upload();material=new Material(Resources.Load<Shader>("RoomSiegeWeaponSurface"));
            material.SetColor("_Color",RoomSiegeStyle.Alpha(RoomSiegeStyle.Enemy,.40f));material.SetColor("_RimColor",RoomSiegeStyle.Enemy);
            material.SetFloat("_Opacity",.75f);
            surface=geometry.Attach(transform,"Breach frame",material);block=new MaterialPropertyBlock();
            beaconMaterial=new Material(Resources.Load<Shader>("RoomSiegeScanOverlay"));beaconMaterial.SetColor("_Color",Color.white);
            var signal=new GameObject("Entrance vertical signal");signal.transform.SetParent(transform,false);
            beacon=signal.AddComponent<LineRenderer>();beacon.sharedMaterial=beaconMaterial;
            beacon.useWorldSpace=false;beacon.positionCount=2;
            beacon.SetPosition(0,Vector3.up*.12f);beacon.SetPosition(1,Vector3.up*.95f);
            beacon.startWidth=.018f;beacon.endWidth=.003f;
            beacon.startColor=RoomSiegeStyle.Alpha(RoomSiegeStyle.Enemy,.48f);beacon.endColor=RoomSiegeStyle.Alpha(RoomSiegeStyle.Enemy,.08f);
            var label=new GameObject("Entrance marker");label.transform.SetParent(transform,false);label.transform.localPosition=Vector3.up*1.03f;
            var text=label.AddComponent<TextMesh>();RoomSiegeLocalization.SetText(text,"敌人入口");text.fontSize=72;text.characterSize=.0065f;
            text.anchor=TextAnchor.MiddleCenter;text.color=RoomSiegeStyle.Enemy;
            label.AddComponent<PortalCaption>();
        }
        private void Update()
        {
            if(surface==null)return;
            block.SetColor("_Color",RoomSiegeStyle.Alpha(RoomSiegeStyle.Enemy*(.87f+.13f*Mathf.Sin(Time.unscaledTime*2)),.40f));surface.SetPropertyBlock(block);
        }
        private void OnDestroy(){geometry?.Dispose();if(material!=null){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}if(beaconMaterial!=null){if(Application.isPlaying)Destroy(beaconMaterial);else DestroyImmediate(beaconMaterial);}}
    }
    public sealed class PortalCaption:MonoBehaviour
    {
        private void LateUpdate()
        {var camera=Camera.main;if(camera!=null){var forward=transform.position-camera.transform.position;if(forward.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(forward,Vector3.up);}}
    }
}
