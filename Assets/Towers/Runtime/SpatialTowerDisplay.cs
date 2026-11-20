using UnityEngine;
using RoomSiege.Visuals;

namespace RoomSiege.Towers
{
    // Reuses the actual weapon geometry: the object in the armory is the weapon
    // the player receives, not a flat portrait with an invisible grab collider.
    public sealed class SpatialTowerDisplay : MonoBehaviour
    {
        private Transform assembly;
        private LineRenderer socket;
        public bool PresentationOverlay {get;set;}
        public void Show(string id,Material lineMaterial,Color tint)
        {
            if(assembly!=null){assembly.gameObject.SetActive(false);Destroy(assembly.gameObject);}
            assembly=new GameObject(id+" miniature").transform;assembly.SetParent(transform,false);
            var turret=new GameObject("Weapon assembly").transform;turret.SetParent(assembly,false);turret.localPosition=Vector3.up*(id=="Trap"?.035f:.16f);
            if(id=="MG")
            {
                var model=turret.gameObject.AddComponent<MachineGunModel>();model.Build(assembly,lineMaterial);model.SetAppearance(1,tint);
            }
            else
            {
                var model=turret.gameObject.AddComponent<HoloTowerModel>();model.Build(id,lineMaterial);model.SetAppearance(1,tint);
            }
            socket=TowerVisuals.Ring(assembly,"Display socket",lineMaterial,RoomSiegeStyle.Alpha(tint,.6f),.13f,.003f);
            socket.transform.localPosition=Vector3.up*.008f;
            // WorldPanel deliberately ignores depth. Dock models draw afterwards,
            // otherwise the glass UI paints over their front faces and makes them unreadable.
            if(PresentationOverlay)
                foreach(var surface in assembly.GetComponentsInChildren<MeshRenderer>(true))surface.sharedMaterial.renderQueue=4001;
        }
        public void SetHovered(bool hovered)
        {
            if(socket==null)return;
            socket.startWidth=socket.endWidth=hovered?.008f:.003f;
            socket.startColor=socket.endColor=RoomSiegeStyle.Alpha(RoomSiegeStyle.Friendly,hovered?1:.4f);
        }
    }
}
