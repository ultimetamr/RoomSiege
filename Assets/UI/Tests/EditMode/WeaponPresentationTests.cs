using System.IO;
using NUnit.Framework;
using RoomSiege.Towers;
using UnityEditor;
using UnityEngine;

namespace RoomSiege.UI.Tests
{
    public sealed class WeaponPresentationTests
    {
        [Test]public void EnemyFamiliesAndGatewayRenderWithoutCosmeticCollision()
        {
            var shader=Resources.Load<Shader>("RoomSiegeEnemySilhouette");Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var stage=new GameObject("Enemy art review");var body=new Material(shader);
            var accent=new Material(Resources.Load<Shader>("RoomSiegeHologram"));
            var cameraObject=new GameObject("Enemy review camera");var camera=cameraObject.AddComponent<Camera>();
            var target=new RenderTexture(1920,1080,24){antiAliasing=4};var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                string[] ids={"Grunt","Runner","Tank","Shielded","Boss"};
                for(int i=0;i<ids.Length;i++)
                {
                    var root=new GameObject(ids[i]);root.transform.SetParent(stage.transform,false);root.transform.localPosition=new Vector3((i-2)*.52f,0,0);
                    var model=root.AddComponent<RoomSiege.Enemies.EnemyVisual>();model.Build(body,accent);
                    model.Configure(ids[i],ids[i]=="Boss"?.72f:ids[i]=="Tank"?.52f:ids[i]=="Runner"?.28f:.34f,
                        ids[i]=="Boss"?.28f:ids[i]=="Tank"?.20f:ids[i]=="Runner"?.09f:.12f,ids[i]=="Shielded");
                    model.Tick(.05f,ids[i]=="Shielded",0,.01f);Assert.IsTrue(model.BodyReady);
                    Assert.AreEqual(0,root.GetComponentsInChildren<Collider>().Length);
                }
                var portal=new GameObject("Portal review");portal.transform.SetParent(stage.transform,false);portal.transform.localPosition=new Vector3(1.7f,0,.35f);
                portal.AddComponent<RoomSiege.Scan.PortalVisual>().Build(Vector3.forward);
                Assert.AreEqual(0,portal.GetComponentsInChildren<Collider>().Length);
                foreach(var part in stage.GetComponentsInChildren<Transform>(true))part.gameObject.layer=29;
                camera.stereoTargetEye=StereoTargetEyeMask.None;camera.cullingMask=1<<29;camera.nearClipPlane=.01f;camera.fieldOfView=43;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.052f,.069f);
                camera.transform.position=new Vector3(.65f,1.10f,-3.8f);camera.transform.LookAt(new Vector3(.25f,.30f,0));
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
                Directory.CreateDirectory("TestResults/VisualPolish");File.WriteAllBytes("TestResults/VisualPolish/spatial-enemies.png",pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();
                Object.DestroyImmediate(stage);Object.DestroyImmediate(cameraObject);Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);Object.DestroyImmediate(body);Object.DestroyImmediate(accent);
            }
        }
        [Test]public void ActualWeaponModelsRenderWithDistinctSilhouettesAndCompiledSurfaceShader()
        {
            var shader=Resources.Load<Shader>("RoomSiegeWeaponSurface");Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var stage=new GameObject("Weapon visual review");
            var lineMaterial=new Material(Resources.Load<Shader>("RoomSiegeHologram"));
            var cameraObject=new GameObject("Weapon review camera");var camera=cameraObject.AddComponent<Camera>();
            var target=new RenderTexture(1920,1080,24){antiAliasing=4};
            var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                string[] ids={"MG","Frost","Laser","Trap"};
                for(int i=0;i<ids.Length;i++)
                {
                    var root=new GameObject(ids[i]);root.transform.SetParent(stage.transform,false);
                    root.transform.localPosition=new Vector3((i-1.5f)*.36f,0,0);
                    var display=root.AddComponent<SpatialTowerDisplay>();display.Show(ids[i],lineMaterial,TowerVisuals.ColorFor(ids[i]));
                    var mg=root.GetComponentInChildren<MachineGunModel>();if(mg!=null)mg.SetAppearance(3,TowerVisuals.ColorFor(ids[i]));
                    var holo=root.GetComponentInChildren<HoloTowerModel>();if(holo!=null)holo.SetAppearance(3,TowerVisuals.ColorFor(ids[i]));
                    Assert.Greater(root.GetComponentsInChildren<MeshRenderer>().Length,0);
                    Assert.AreEqual(0,root.GetComponentsInChildren<Collider>().Length,"Visual parts never add placement obstacles");
                }
                foreach(var part in stage.GetComponentsInChildren<Transform>(true))part.gameObject.layer=29;
                camera.stereoTargetEye=StereoTargetEyeMask.None;camera.cullingMask=1<<29;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.052f,.069f);
                camera.nearClipPlane=.01f;camera.fieldOfView=42;
                camera.transform.position=new Vector3(.55f,.72f,-1.65f);camera.transform.LookAt(new Vector3(0,.1f,0));
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
                Directory.CreateDirectory("TestResults/VisualPolish");File.WriteAllBytes("TestResults/VisualPolish/spatial-weapons.png",pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();
                Object.DestroyImmediate(stage);Object.DestroyImmediate(cameraObject);Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);Object.DestroyImmediate(lineMaterial);
            }
        }
    }
}
