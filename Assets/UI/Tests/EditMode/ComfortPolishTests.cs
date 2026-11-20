using System.Reflection;
using NUnit.Framework;
using RoomSiege.Towers;
using UnityEngine;

namespace RoomSiege.UI.Tests
{
    public sealed class ComfortPolishTests
    {
        [Test]public void PinnedDeskStaysPutAcrossHeadTurnTranslationAndMovingOccluders()
        {
            var motion=new WorldPanelMotion();var head=new Pose(Vector3.up*1.6f,Quaternion.identity);
            var start=motion.Step(head,default,0,false);
            for(int i=0;i<180;i++)
            {
                head=new Pose(Vector3.up*1.6f+Vector3.right*.25f,Quaternion.Euler(-18,110,0));
                motion.Step(head,motion.Current,1f/60,i%30<15);
            }
            Assert.Less(Vector3.Distance(start.position,motion.Current.position),.00001f);
            Assert.Less(Quaternion.Angle(start.rotation,motion.Current.rotation),.00001f);
            Assert.IsFalse(motion.Turning);Assert.AreEqual(1,motion.ResetCount);
            motion.RequestReset();float largest=0;
            for(int i=0;i<60;i++)
            {var before=motion.Current;motion.Step(head,before,1f/60,false);largest=Mathf.Max(largest,Vector3.Distance(before.position,motion.Current.position));}
            Assert.Less(largest,.08f);Assert.AreEqual(1.2f,Vector3.Distance(head.position,motion.Current.position),.001f);
        }
        [Test]public void HandJitterIsReducedWhileIntentionalAimStaysResponsive()
        {
            var filter=new HandRayStabilizer();var start=new Pose(Vector3.zero,Quaternion.identity);
            filter.Step(start,1f/72,true,false,false);
            for(int i=0;i<72;i++)filter.Step(new Pose(Vector3.zero,Quaternion.Euler(0,i%2==0?1:-1,0)),1f/72,true,false,false);
            Assert.Less(Quaternion.Angle(filter.Current.rotation,Quaternion.identity),.25f);
            for(int i=0;i<12;i++)filter.Step(new Pose(Vector3.zero,Quaternion.Euler(0,45,0)),1f/72,true,false,false);
            Assert.Less(Quaternion.Angle(filter.Current.rotation,Quaternion.Euler(0,45,0)),2);
            var previous=filter.Current;
            filter.Step(new Pose(Vector3.zero,previous.rotation*Quaternion.Euler(0,2,0)),1f/72,true,true,true);
            Assert.Less(Quaternion.Angle(filter.Current.rotation,previous.rotation),.01f,"Closing fingers over a button must not twitch the aim");
            var controller=new Pose(Vector3.one,Quaternion.Euler(20,30,40));
            var exact=filter.Step(controller,1f/72,false,true,false);
            Assert.Less(Vector3.Distance(controller.position,exact.position),.00001f);
            Assert.Less(Quaternion.Angle(controller.rotation,exact.rotation),.01f);
            filter.Reset();Assert.IsFalse(filter.Initialized);
        }
        [Test]public void CombatFeedbackPoolStaysBoundedAndAddsNoCollisionOrLights()
        {
            var go=new GameObject("Combat FX test");var material=new Material(Resources.Load<Shader>("RoomSiegeHologram"));
            try
            {
                var fx=go.AddComponent<HolographicCombatFx>();fx.Initialize(material);
                int count=go.transform.childCount;
                for(int i=0;i<200;i++)fx.Emit(new Vector3(i%4,0,2),Color.cyan,.15f,i%2==0);
                Assert.AreEqual(count,go.transform.childCount);Assert.AreEqual(0,go.GetComponentsInChildren<Collider>().Length);
                Assert.AreEqual(0,go.GetComponentsInChildren<Light>().Length);
                fx.Tick(10,true);Assert.IsTrue(go.GetComponentsInChildren<LineRenderer>()[0].enabled,"Pause holds the visual age");
                Assert.AreEqual(20,go.GetComponentsInChildren<MeshFilter>().Length);
                foreach(var filter in go.GetComponentsInChildren<MeshFilter>())
                {
                    Assert.AreEqual(48,filter.sharedMesh.vertexCount);
                    foreach(var vertex in filter.sharedMesh.vertices)Assert.IsTrue(WorldPanelMotion.Valid(vertex));
                }
                fx.Tick(1,false);foreach(var renderer in go.GetComponentsInChildren<Renderer>())Assert.IsFalse(renderer.enabled);
                fx.Clear();foreach(var line in go.GetComponentsInChildren<LineRenderer>())Assert.IsFalse(line.enabled);
            }
            finally{Object.DestroyImmediate(go);Object.DestroyImmediate(material);}
        }
        [Test]public void SlowAmbientMusicHasNoSharpLoopSeamOrSampleDiscontinuities()
        {
            var type=typeof(RoomSiege.Audio.AudioDirector).Assembly.GetType("RoomSiege.Audio.SpatialClipBank");
            var bank=System.Activator.CreateInstance(type);var clip=(AudioClip)type.GetField("Music").GetValue(bank);
            try
            {
                Assert.GreaterOrEqual(clip.length,30);var samples=new float[clip.samples];clip.GetData(samples,0);
                Assert.Less(Mathf.Abs(samples[0]-samples[samples.Length-1]),.001f);
                float largest=0;for(int i=1;i<samples.Length;i++)largest=Mathf.Max(largest,Mathf.Abs(samples[i]-samples[i-1]));
                Assert.Less(largest,.10f,"Slow pad should not contain hard sample discontinuities");
            }
            finally
            {foreach(var field in type.GetFields(BindingFlags.Public|BindingFlags.Instance))if(field.FieldType==typeof(AudioClip)&&field.GetValue(bank) is AudioClip value)Object.DestroyImmediate(value);}
        }
    }
}
