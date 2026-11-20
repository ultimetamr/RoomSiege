using System.IO;
using System.Linq;
using NUnit.Framework;
using RoomSiege.Data;
using RoomSiege.Scan;
using RoomSiege.Towers;
using UnityEngine;

namespace RoomSiege.UI.Tests
{
    public sealed class CombatPresentationTests
    {
        [Test]public void AttackFamiliesRenderVisibleDistinctFeedback()
        {
            var stage=new GameObject("Combat art review");
            var material=new Material(Resources.Load<Shader>("RoomSiegeHologram"));
            var cameraObject=new GameObject("Combat review camera");var camera=cameraObject.AddComponent<Camera>();
            var target=new RenderTexture(1920,1080,24){antiAliasing=4};var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                var fx=stage.AddComponent<HolographicCombatFx>();fx.Initialize(material);
                var trap=stage.AddComponent<TrapExplosionVisuals>();trap.Build(material);
                var catalog=BalanceJson.Parse(File.ReadAllText("Assets/Data/Config/roomsiege.balance.json"));
                string[] ids={"MG","Frost","Laser","Trap"};
                for(int i=0;i<4;i++)
                {
                    var position=new Vector3((i-1.5f)*.8f,0,0);
                    var root=new GameObject(ids[i]);root.transform.SetParent(stage.transform,false);
                    var instance=TowerInstance.CreatePreview(catalog.GetTower(ids[i]),new GridCell("floor",SurfaceKind.Floor,new Vector2Int(i,0),position));
                    var view=root.AddComponent<TowerView>();view.Build(instance,material);
                    view.Fire(position+Vector3.up*.16f,position+new Vector3(.13f,.22f,.65f),ids[i]=="Frost"||ids[i]=="Laser");
                }
                fx.Tick(.12f,false);trap.Tick(.12f,false);
                foreach(var node in stage.GetComponentsInChildren<Transform>(true))node.gameObject.layer=29;
                camera.stereoTargetEye=StereoTargetEyeMask.None;camera.cullingMask=1<<29;camera.fieldOfView=42;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.052f,.069f);
                camera.nearClipPlane=.01f;camera.transform.position=new Vector3(1.5f,2,-3.5f);camera.transform.LookAt(new Vector3(0,.1f,.2f));
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
                Directory.CreateDirectory("TestResults/VisualPolish");File.WriteAllBytes("TestResults/VisualPolish/combat-feedback.png",pixels.EncodeToPNG());
                Assert.Greater(stage.GetComponentsInChildren<LineRenderer>().Length,45);
                Assert.AreEqual(20,stage.GetComponentsInChildren<MeshFilter>().Count(filter=>filter.sharedMesh.name.StartsWith("Pooled impact fragments")));
                Assert.AreEqual(4,stage.GetComponentsInChildren<Collider>().Length,"Only gameplay tower hitboxes are allowed");
            }
            finally
            {
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();
                Object.DestroyImmediate(stage);Object.DestroyImmediate(cameraObject);Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);Object.DestroyImmediate(material);
            }
        }
    }
}
