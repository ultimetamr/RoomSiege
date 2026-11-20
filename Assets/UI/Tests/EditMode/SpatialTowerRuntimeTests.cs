using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RoomSiege.Scan;
using RoomSiege.Towers;
using RoomSiege.Waves;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace RoomSiege.UI.Tests
{
    public sealed class SpatialTowerRuntimeTests
    {
        [UnityTest]
        public IEnumerator RealXriSelectionsBuyMoveCancelAndManageWithoutDoubleCharges()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/RoomSiege_Start.unity");
            CampaignRuntimeTests.SavePrefs();bool previous=LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages=true;
            yield return new EnterPlayMode();LogAssert.ignoreFailingMessages=true;
            float until=Time.realtimeSinceStartup+25;
            while((WaveController.Instance==null||!WaveController.Instance.IsReady||TowerHost.Instance?.Placement==null)&&Time.realtimeSinceStartup<until)yield return null;
            string failure=null;
            try
            {
                Assert.IsNotNull(TowerHost.Instance?.Placement);
                GameManager.Instance.SetState(GameState.SCAN);ScanController.Instance.UseSandbox();
                WaveController.Instance.StartNewCampaign();WorldPanelHost.Instance.Tutorial.Cancel();
                GameManager.Instance.AddCoins(1000);
            }
            catch(Exception error){failure=error.ToString();}
            yield return null;yield return null;
            XRDirectInteractor direct=null;
            if(failure==null)try
            {
                var host=TowerHost.Instance;var panels=WorldPanelHost.Instance;
                var manager=UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();Assert.IsNotNull(manager);
                var hand=new GameObject("Test physical pinch");hand.SetActive(false);
                var sphere=hand.AddComponent<SphereCollider>();sphere.isTrigger=true;sphere.radius=.055f;
                direct=hand.AddComponent<XRDirectInteractor>();direct.improveAccuracyWithSphereCollider=true;hand.SetActive(true);
                var dock=panels.Panels[1].GetComponentsInChildren<TowerGrabProxy>().First();
                var grab=dock.GetComponent<TowerGripInteractable>();
                Assert.IsNotNull(dock.GetComponentInChildren<SpatialTowerDisplay>());
                Assert.IsTrue(grab.IsSelectableBy((IXRSelectInteractor)direct));
                int coins=GameManager.Instance.Coins;
                direct.transform.position=dock.transform.position;
                manager.SelectEnter((IXRSelectInteractor)direct,grab);
                Assert.IsTrue(dock.Held);Assert.IsTrue(host.SpatialManipulationActive);
                Assert.AreEqual(coins,GameManager.Instance.Coins,"Grabbing never spends money");
                var target=host.Placement.Grid.PlaceableCells.First(c=>host.Placement.CanBuild("MG",c,out _,out _));
                dock.transform.SetPositionAndRotation(target.Center+Vector3.up*.35f,Quaternion.Euler(12,120,9));
                manager.SelectExit((IXRSelectInteractor)direct,grab);
                var tower=host.Placement.Towers.Single(t=>!t.Removed);
                Assert.AreEqual(target.Center,tower.Cell.Center);Assert.AreEqual(120,tower.PlacementYaw,.01f);
                Assert.AreEqual(coins-tower.Definition.buildCost,GameManager.Instance.Coins);
                Assert.IsFalse(host.SpatialManipulationActive);Assert.IsFalse(panels.PlacementMode);
                // A canceled grip returns the model and cannot become another purchase.
                manager.SelectEnter((IXRSelectInteractor)direct,grab);Assert.IsTrue(host.SpatialManipulationActive);
                grab.CancelGrip();Assert.IsFalse(host.SpatialManipulationActive);
                Assert.AreEqual(1,host.Placement.Towers.Count);
                // Existing tower movement keeps the investment and doesn't sell/buy the object.
                var view=UnityEngine.Object.FindObjectsByType<TowerView>(FindObjectsSortMode.None).Single(v=>ReferenceEquals(v.Tower,tower));
                var move=view.GetComponent<TowerGripInteractable>();
                Assert.IsTrue(move.IsSelectableBy((IXRSelectInteractor)direct));
                manager.SelectEnter((IXRSelectInteractor)direct,move);Assert.IsTrue(view.IsManipulated);
                var destination=host.Placement.Grid.PlaceableCells.First(c=>c.Center!=tower.Cell.Center&&host.Placement.CanRelocate(tower,c,out _,out _));
                coins=GameManager.Instance.Coins;
                view.transform.SetPositionAndRotation(destination.Center+Vector3.up*.4f,Quaternion.Euler(0,210,0));
                manager.SelectExit((IXRSelectInteractor)direct,move);
                Assert.AreEqual(destination.Center,tower.Cell.Center);Assert.AreEqual(210,tower.PlacementYaw,.01f);Assert.AreEqual(coins,GameManager.Instance.Coins);
                // Invalid release rolls back the same paid object.
                manager.SelectEnter((IXRSelectInteractor)direct,move);view.transform.position=new Vector3(100,1,100);
                manager.SelectExit((IXRSelectInteractor)direct,move);
                Assert.AreEqual(destination.Center,view.transform.position);Assert.AreEqual(coins,GameManager.Instance.Coins);
                host.OpenTowerManagement(tower);
                var inspector=host.transform.Find("Tower management");Assert.IsTrue(inspector.gameObject.activeInHierarchy);
                Assert.AreEqual(3,inspector.GetComponent<UnityEngine.UI.CanvasScaler>().dynamicPixelsPerUnit);
                Assert.Less(Vector3.Distance(inspector.position,tower.Cell.Center),1.8f);
                Assert.AreEqual(RenderMode.WorldSpace,inspector.GetComponent<Canvas>().renderMode);
                host.GetComponent<TowerPanelUi>().HideUpgrade();
                GameManager.Instance.SetState(GameState.WAVE);
                Assert.IsFalse(move.IsSelectableBy((IXRSelectInteractor)direct),"Combat must refuse to grab a paid tower before its transform moves");
                Assert.IsTrue(view.GetComponent<IWorldNearAction>().TryNearAction(),"A nearby combat pinch opens management without moving the tower");
                Assert.AreSame(tower,host.ManagedTower);Assert.AreEqual(destination.Center,view.transform.position);
                host.GetComponent<TowerPanelUi>().HideUpgrade();
                GameManager.Instance.SetState(GameState.BUILD);
                // Remote grip uses the same callbacks, with an aim ray selecting the landing cell.
                var rayObject=new GameObject("Test remote grip");var ray=rayObject.AddComponent<XRRayInteractor>();
                ray.transform.SetPositionAndRotation(target.Center+Vector3.up,Quaternion.LookRotation(Vector3.down,Vector3.forward));
                manager.SelectEnter((IXRSelectInteractor)ray,grab);Assert.IsTrue(host.SpatialManipulationActive);
                coins=GameManager.Instance.Coins;
                manager.SelectExit((IXRSelectInteractor)ray,grab);
                Assert.AreEqual(2,host.Placement.Towers.Count);Assert.AreEqual(coins-host.Catalog.GetTower(dock.TowerId).buildCost,GameManager.Instance.Coins);
                UnityEngine.Object.Destroy(rayObject);UnityEngine.Object.Destroy(hand);
            }
            catch(Exception error){failure=error.ToString();}
            yield return null;yield return null;
            if(failure==null)try
            {
                var host=TowerHost.Instance;var panels=WorldPanelHost.Instance;
                var proxies=panels.Panels[1].GetComponentsInChildren<TowerGrabProxy>();
                Assert.IsTrue(proxies.All(p=>p.GetComponentInChildren<SpatialTowerDisplay>()!=null));
                host.OpenTowerManagement(host.Placement.Towers[0]);
                CaptureInspector(host.transform.Find("Tower management"));
                host.GetComponent<TowerPanelUi>().HideUpgrade();
                CampaignRuntimeTests.CaptureUi("spatial-armory");
                Assert.IsTrue(host.Choose("Frost"));
            }
            catch(Exception error){failure=error.ToString();}
            yield return null;
            if(failure==null)try
            {
                var host=TowerHost.Instance;
                Assert.IsTrue(WorldPanelHost.Instance.Panels[1].GetComponentsInChildren<TowerGrabProxy>().All(p=>p.GetComponentInChildren<SpatialTowerDisplay>()==null),"Idle meshes must disappear with the placement UI");
                host.Cancel();
            }
            catch(Exception error){failure=error.ToString();}
            yield return new ExitPlayMode();CampaignRuntimeTests.RestorePrefs();LogAssert.ignoreFailingMessages=previous;
            if(failure!=null)Assert.Fail(failure);
        }
        private static void CaptureInspector(Transform inspector)
        {
            var node=new GameObject("Inspector review camera");var camera=node.AddComponent<Camera>();
            var target=new RenderTexture(1280,900,24){antiAliasing=4};var pixels=new Texture2D(1280,900,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                camera.stereoTargetEye=StereoTargetEyeMask.None;camera.fieldOfView=42;camera.nearClipPlane=.01f;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.052f,.069f);
                camera.transform.SetPositionAndRotation(inspector.position-inspector.forward*.75f,inspector.rotation);
                Canvas.ForceUpdateCanvases();camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
                System.IO.File.WriteAllBytes("TestResults/VisualPolish/spatial-inspector.png",pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();
                UnityEngine.Object.DestroyImmediate(node);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
