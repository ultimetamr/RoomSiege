using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RoomSiege.Meta;
using RoomSiege.Progression;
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
    public sealed class SupplySpatialRuntimeTests
    {
        [UnityTest]
        public IEnumerator PhysicalInventoryGripsCancelRejectAndConsumeExactlyOnce()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/RoomSiege_Start.unity");CampaignRuntimeTests.SavePrefs();
            for(int slot=0;slot<2;slot++)PlayerPrefs.DeleteKey("RoomSiege.Progression.v1."+slot);PlayerPrefs.Save();
            bool previous=LogAssert.ignoreFailingMessages;LogAssert.ignoreFailingMessages=true;
            yield return new EnterPlayMode();LogAssert.ignoreFailingMessages=true;
            float until=Time.realtimeSinceStartup+30;string failure=null;
            while((ProgressionController.Instance==null||!ProgressionController.Instance.IsReady)&&Time.realtimeSinceStartup<until)yield return null;
            try
            {
                var p=ProgressionController.Instance;Assert.IsTrue(p.IsReady);
                Assert.IsTrue(new PlaytestAccess{unlockAllContent=true,supplyStock=50}.Apply(p.Store));
                GameManager.Instance.SetState(GameState.SCAN);ScanController.Instance.UseSandbox();
                WaveController.Instance.StartNewCampaign();WorldPanelHost.Instance.Tutorial.Cancel();
                var placement=TowerHost.Instance.Placement;
                var cell=placement.Grid.PlaceableCells.First(c=>placement.CanBuild("MG",c,out _,out _));
                Assert.IsTrue(placement.TryBuild("MG",cell,out _,out _));
            }
            catch(Exception error){failure=error.ToString();}
            yield return null;yield return null;
            if(failure==null)try{WaveController.Instance.StartWaveFromUi();Assert.IsTrue(WaveController.Instance.IsWaveActive);ProgressionController.Instance.GetComponent<ProgressionPanelUi>().ShowSupplies();}
            catch(Exception error){failure=error.ToString();}
            yield return null;yield return null;
            GameObject hand=null;
            if(failure==null)try
            {
                var p=ProgressionController.Instance;var panels=WorldPanelHost.Instance;
                CampaignRuntimeTests.CaptureUi("spatial-supply-inventory");
                var token=p.GetComponentsInChildren<SupplyGrabProxy>().First(t=>t.SupplyId=="emp");
                Assert.IsTrue(token.GetComponentsInChildren<MeshRenderer>().All(r=>r.sortingOrder>110),"Physical tokens must render above the nested backpack Canvas");
                Assert.AreEqual(0,token.GetComponentInChildren<SupportDeviceModel>().GetComponentsInChildren<Collider>().Length);
                var grip=token.GetComponent<TowerGripInteractable>();
                hand=new GameObject("Supply test physical hand");hand.SetActive(false);
                var sphere=hand.AddComponent<SphereCollider>();sphere.isTrigger=true;sphere.radius=.055f;
                var direct=hand.AddComponent<XRDirectInteractor>();hand.SetActive(true);
                var manager=UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();
                int stock=p.Store.Count(token.SupplyId);Assert.IsTrue(grip.IsSelectableBy((IXRSelectInteractor)direct));
                manager.SelectEnter((IXRSelectInteractor)direct,grip);Assert.IsTrue(token.Held);
                Assert.AreEqual(stock,p.Store.Count(token.SupplyId));Assert.IsTrue(p.SpatialSupplyActive(token));
                token.transform.position=new Vector3(100,1,100);manager.SelectExit((IXRSelectInteractor)direct,grip);
                Assert.AreEqual(stock,p.Store.Count(token.SupplyId),"Invalid floor cannot consume inventory");
                Assert.IsFalse(panels.PlacementMode);
            }
            catch(Exception error){failure=error.ToString();}
            yield return null;yield return null;
            if(failure==null)ProgressionController.Instance.GetComponent<ProgressionPanelUi>().ShowSupplies();
            yield return null;yield return null;
            if(failure==null)try
            {
                var p=ProgressionController.Instance;var token=p.GetComponentsInChildren<SupplyGrabProxy>().First(t=>t.SupplyId=="emp");
                var grip=token.GetComponent<TowerGripInteractable>();var manager=UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();
                var direct=hand.GetComponent<XRDirectInteractor>();int stock=p.Store.Count(token.SupplyId);
                manager.SelectEnter((IXRSelectInteractor)direct,grip);grip.CancelGrip();
                Assert.AreEqual(stock,p.Store.Count(token.SupplyId),"Tracking loss or cancelled grip never consumes");
            }
            catch(Exception error){failure=error.ToString();}
            yield return null;yield return null;
            if(failure==null)ProgressionController.Instance.GetComponent<ProgressionPanelUi>().ShowSupplies();
            yield return null;yield return null;
            if(failure==null)try
            {
                var p=ProgressionController.Instance;var token=p.GetComponentsInChildren<SupplyGrabProxy>().First(t=>t.SupplyId=="emp");
                var grip=token.GetComponent<TowerGripInteractable>();var manager=UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();
                var direct=hand.GetComponent<XRDirectInteractor>();int stock=p.Store.Count(token.SupplyId);var placement=TowerHost.Instance.Placement;
                var point=placement.Grid.SupportedCells.First(c=>c.Surface==SurfaceKind.Floor&&placement.Routes.CanReach(c.Center)&&
                    placement.Towers.All(t=>Vector3.Distance(t.Cell.Center,c.Center)>.5f)).Center;
                manager.SelectEnter((IXRSelectInteractor)direct,grip);token.transform.position=point+Vector3.up*.4f;
                p.PreviewSpatialSupply(token,token.transform.position);manager.SelectExit((IXRSelectInteractor)direct,grip);
                Assert.AreEqual(stock-1,p.Store.Count(token.SupplyId));Assert.Greater(p.SupplyCooldown,0);
                Assert.IsFalse(p.ReleaseSpatialSupply(token,point,false),"Duplicate release cannot spend again");
                Assert.AreEqual(stock-1,p.Store.Count(token.SupplyId));Assert.IsFalse(WorldPanelHost.Instance.PlacementMode);
                Assert.IsFalse(grip.IsSelectableBy((IXRSelectInteractor)direct),"Shared cooldown disables another grip");
                // Isolate the remaining target families without waiting through the real shared cooldown.
                typeof(ProgressionController).GetField("cooldown",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(p,0f);
                int repairs=p.Store.Count("repair");Assert.IsTrue(p.BeginSpatialSupply(hand,"repair"));
                Assert.IsFalse(p.ReleaseSpatialSupply(hand,placement.Grid.SafeZoneCenter+Vector3.up*.4f,false),"Full health rejects a repair after a valid core drop");
                Assert.AreEqual(repairs,p.Store.Count("repair"));
                int batteries=p.Store.Count("overload");Assert.IsTrue(p.BeginSpatialSupply(hand,"overload"));
                Assert.IsTrue(p.ReleaseSpatialSupply(hand,placement.Towers[0].Cell.Center+Vector3.up*.3f,false));
                Assert.AreEqual(batteries-1,p.Store.Count("overload"));Assert.Greater(placement.Towers[0].OverloadRemaining,0);
                typeof(ProgressionController).GetField("cooldown",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(p,0f);
                int freezes=p.Store.Count("freeze");Assert.IsTrue(p.BeginSpatialSupply(hand,"freeze"));
                WorldPanelHost.Instance.Follower.SetPaused(true);
                Assert.IsFalse(p.ReleaseSpatialSupply(hand,placement.Grid.SafeZoneCenter+Vector3.up*.4f,false));
                Assert.AreEqual(freezes,p.Store.Count("freeze"));WorldPanelHost.Instance.Follower.SetPaused(false);
                WaveController.Instance.ReturnToMenu();
            }
            catch(Exception error){failure=error.ToString();}
            if(hand!=null)UnityEngine.Object.Destroy(hand);
            yield return new ExitPlayMode();CampaignRuntimeTests.RestorePrefs();LogAssert.ignoreFailingMessages=previous;
            if(failure!=null)Assert.Fail(failure);
        }
    }
}
