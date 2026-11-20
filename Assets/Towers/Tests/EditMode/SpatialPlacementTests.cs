using System.IO;
using NUnit.Framework;
using RoomSiege.Data;
using RoomSiege.Scan;
using UnityEngine;

namespace RoomSiege.Towers.Tests
{
    public sealed class SpatialPlacementTests
    {
        private sealed class Wallet:ITowerWallet
        {
            public int Coins{get;private set;}=1000;
            public bool TrySpend(int amount){if(amount<0||Coins<amount)return false;Coins-=amount;return true;}
            public void Credit(int amount){Coins+=amount;}
        }
        private static GridCell Cell(int x,float height=0,string surface="floor")=>
            new GridCell(surface,height>0?SurfaceKind.Table:SurfaceKind.Floor,new Vector2Int(x,0),new Vector3(x*.4f,height,0));
        private static GridModel Grid(params GridCell[] cells)=>new GridModel(ScanMode.Sandbox,Vector3.zero,cells,new SpawnPoint[0]);
        private TowerPlacement placement;
        private Wallet wallet;
        [SetUp]public void SetUp()
        {
            wallet=new Wallet();placement=new TowerPlacement(BalanceJson.Parse(File.ReadAllText("Assets/Data/Config/roomsiege.balance.json")),wallet);
            placement.SetGrid(Grid(Cell(5),Cell(6),Cell(7)));
        }
        [Test]public void MoveRetainsIdentityUpgradesInvestmentAndWallet()
        {
            Assert.IsTrue(placement.TryBuild("MG",Cell(5),out var tower,out _));
            Assert.IsTrue(placement.TryUpgrade(tower,2,out _));
            int coins=wallet.Coins,investment=tower.InvestedGold,id=tower.Id;
            Assert.IsTrue(placement.TryRelocate(tower,Cell(6),405,out var reason),reason);
            Assert.AreEqual(Cell(6).Center,tower.Cell.Center);Assert.AreEqual(45,tower.PlacementYaw);
            Assert.AreEqual(id,tower.Id);Assert.AreEqual(2,tower.Level);Assert.AreEqual(investment,tower.InvestedGold);
            Assert.AreEqual(coins,wallet.Coins);Assert.AreEqual(1,placement.Towers.Count);
            Assert.IsTrue(placement.TryBuild("Frost",Cell(5),out _,out reason),reason);
        }
        [Test]public void OccupiedOrUnsupportedDropIsAtomic()
        {
            placement.TryBuild("MG",Cell(5),out var tower,out _);placement.TryBuild("Frost",Cell(6),out var other,out _);
            int coins=wallet.Coins;
            Assert.IsFalse(placement.TryRelocate(tower,Cell(6),90,out _));
            Assert.IsFalse(placement.TryRelocate(tower,Cell(10),90,out _));
            Assert.AreEqual(Cell(5).Center,tower.Cell.Center);Assert.AreEqual(0,tower.PlacementYaw);
            Assert.AreEqual(Cell(6).Center,other.Cell.Center);Assert.AreEqual(coins,wallet.Coins);
            Assert.IsFalse(tower.Removed);Assert.AreEqual(2,placement.Towers.Count);
        }
        [Test]public void DropRevalidatesAfterScanSnapshotChanges()
        {
            placement.TryBuild("MG",Cell(5),out var tower,out _);
            Assert.IsTrue(placement.CanRelocate(tower,Cell(6),out _,out _));
            placement.SetGrid(Grid(Cell(5)));int coins=wallet.Coins;
            Assert.IsFalse(placement.TryRelocate(tower,Cell(6),90,out _));
            Assert.AreEqual(Cell(5).Center,tower.Cell.Center);Assert.AreEqual(coins,wallet.Coins);
            placement.SetGrid(null);
            Assert.IsFalse(placement.TryRelocate(tower,Cell(5),90,out _));
        }
        [TestCase(float.NaN)][TestCase(float.PositiveInfinity)]
        public void InvalidTrackingCannotCommitOrientationOrLocation(float yaw)
        {
            placement.TryBuild("MG",Cell(5),out var tower,out _);int coins=wallet.Coins;
            Assert.IsFalse(placement.TryRelocate(tower,Cell(6),yaw,out _));
            Assert.AreEqual(Cell(5).Center,tower.Cell.Center);Assert.AreEqual(coins,wallet.Coins);
        }
        [Test]public void SoldTowerCannotBeResurrectedByLateRelease()
        {
            placement.TryBuild("MG",Cell(5),out var tower,out _);placement.TrySell(tower,out _);int coins=wallet.Coins;
            Assert.IsFalse(placement.TryRelocate(tower,Cell(6),90,out _));Assert.AreEqual(coins,wallet.Coins);Assert.IsTrue(tower.Removed);
        }
        [Test]public void NearProjectionPrefersTableAndRejectsDistantOrInvalidHands()
        {
            var table=Cell(5,.75f,"table");var grid=Grid(Cell(5),table);
            Assert.IsTrue(SpatialPlacementRules.TryUnderHand(grid,new Vector3(2,1,0),out var selected));
            Assert.AreEqual("table",selected.SurfaceId);
            Assert.IsTrue(SpatialPlacementRules.TryUnderHand(grid,new Vector3(2,.4f,0),out selected));
            Assert.AreEqual("floor",selected.SurfaceId);
            Assert.IsFalse(SpatialPlacementRules.TryUnderHand(grid,new Vector3(20,1,0),out _));
            Assert.IsFalse(SpatialPlacementRules.TryUnderHand(grid,new Vector3(float.NaN,1,0),out _));
            Assert.IsFalse(SpatialPlacementRules.TryUnderHand(null,Vector3.zero,out _));
        }
        [Test]public void WristRotationProducesUprightYawWithVerticalAndInvalidFallback()
        {
            Assert.AreEqual(125,SpatialPlacementRules.UprightYaw(Quaternion.Euler(20,125,15)),.001f);
            Assert.AreEqual(37,SpatialPlacementRules.UprightYaw(Quaternion.Euler(90,0,0),37));
            Assert.AreEqual(37,SpatialPlacementRules.UprightYaw(new Quaternion(float.NaN,0,0,1),37));
        }
        [Test]public void RelocationCannotTrapActiveEnemiesEvenAfterPreviewCache()
        {
            var grid=GridBuilder.Build(SandboxRoom.Create(Vector3.zero),Vector3.zero,ScanMode.Sandbox);
            placement.SetGrid(grid);TowerInstance tower=null;GridCell destination=default;
            foreach(var candidate in grid.PlaceableCells)
                if(placement.TryBuild("MG",candidate,out tower,out _))break;
            Assert.IsNotNull(tower);
            bool found=false;
            foreach(var candidate in grid.PlaceableCells)
                if(candidate.Center!=tower.Cell.Center&&placement.CanRelocate(tower,candidate,out _,out _)){destination=candidate;found=true;break;}
            Assert.IsTrue(found);var origin=tower.Cell.Center;int coins=wallet.Coins;
            placement.ActiveEnemyPositions=()=>new[]{new Vector3(100,0,100)};
            Assert.IsFalse(placement.TryRelocate(tower,destination,0,out _));
            Assert.AreEqual(origin,tower.Cell.Center);Assert.AreEqual(coins,wallet.Coins);
        }
    }
}
