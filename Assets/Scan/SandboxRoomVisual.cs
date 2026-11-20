using RoomSiege.Visuals;
using UnityEngine;

namespace RoomSiege.Scan
{
    public sealed class SandboxRoomVisual : MonoBehaviour
    {
        private FacetedMesh geometry;
        private Material material;
        public void Build(RoomSnapshot room)
        {
            geometry=new FacetedMesh("Sandbox furniture surfaces");
            foreach(var volume in room.Volumes)
            {
                geometry.Box(volume.Center,volume.Size,volume.Rotation,new Color(.43f,.60f,.69f,1));
                if(volume.SupportsDeployment)
                {
                    var top=volume.Center+Vector3.up*(volume.Size.y*.5f+.002f);
                    geometry.Box(top,new Vector3(volume.Size.x*.9f,.004f,volume.Size.z*.9f),volume.Rotation,new Color(.8f,.9f,1,1));
                }
            }
            geometry.Upload();material=new Material(Resources.Load<Shader>("RoomSiegeWeaponSurface"));
            material.SetColor("_Color",new Color(.20f,.32f,.40f,.20f));material.SetColor("_RimColor",new Color(.21f,.39f,.49f,.2f));
            material.SetFloat("_Opacity",.22f);
            geometry.Attach(transform,"Living room furniture",material);
        }
        private void OnDestroy(){geometry?.Dispose();if(material!=null){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}}
    }
}
