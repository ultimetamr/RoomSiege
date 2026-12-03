using RoomSiege.Scan;
using RoomSiege.Visuals;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace RoomSiege.UI
{
    // A small room-fixed command point remains accessible when the main desk is behind the player.
    public sealed class CoreCommandBeacon : MonoBehaviour
    {
        private WorldPanelHost host;
        private Canvas canvas;
        private Text balance;
        private CanvasGroup group;
        public void Initialize(WorldPanelHost owner)
        {
            host=owner;
            canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=Camera.main;canvas.sortingOrder=8;
            WorldUiSampling.Configure(canvas);
            gameObject.AddComponent<GraphicRaycaster>();gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            group=gameObject.AddComponent<CanvasGroup>();
            ((RectTransform)transform).sizeDelta=new Vector2(240,112);
            transform.localScale=Vector3.one*.001f;
            var sample=host.Panels[0].transform.Find("Title").GetComponent<Text>();
            balance=Label("Core wallet",Vector2.up*28,new Vector2(240,44),sample);
            balance.fontSize=32;balance.color=RoomSiegeStyle.Gold;
            var go=new GameObject("召回面板",typeof(RectTransform),typeof(RoundedGlassImage),typeof(Button));
            go.layer=5;go.transform.SetParent(transform,false);
            var rect=(RectTransform)go.transform;rect.anchoredPosition=new Vector2(0,-27);rect.sizeDelta=new Vector2(212,42);
            var image=go.GetComponent<RoundedGlassImage>();image.color=RoomSiegeStyle.Glass;image.material=sample.material;
            var button=go.GetComponent<Button>();button.targetGraphic=image;RoomSiegeStyle.StyleButton(button);
            button.onClick.AddListener(()=>{WorldInputPointer.ConsumePagePress();host.Follower.ResetToDefault();});
            var text=Label("Label",Vector2.zero,new Vector2(200,38),sample);text.transform.SetParent(go.transform,false);RoomSiegeLocalization.SetText(text,"召回面板");
        }
        private Text Label(string name,Vector2 position,Vector2 size,Text sample)
        {
            var node=new GameObject(name,typeof(RectTransform),typeof(Text));node.layer=5;node.transform.SetParent(transform,false);
            var rect=(RectTransform)node.transform;rect.anchoredPosition=position;rect.sizeDelta=size;
            var text=node.GetComponent<Text>();text.font=sample.font;text.material=sample.material;
            RoomSiegeStyle.StyleText(text,22);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;
        }
        private void LateUpdate()
        {
            var manager=GameManager.Instance;var scanner=ScanController.Instance;var head=Camera.main;
            bool visible=host!=null&&manager!=null&&scanner?.CurrentGrid!=null&&head!=null&&
                (manager.State==GameState.BUILD||manager.State==GameState.WAVE)&&!host.Navigation.HasOpenPage;
            canvas.enabled=visible;
            group.interactable=group.blocksRaycasts=visible;
            group.alpha=host?.Follower?.Group!=null?host.Follower.Group.alpha:1;
            if(!visible)return;
            transform.position=scanner.CurrentGrid.SafeZoneCenter+Vector3.up*.65f;
            Vector3 forward=Vector3.ProjectOnPlane(transform.position-head.transform.position,Vector3.up);
            if(forward.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(forward,Vector3.up);
            RoomSiegeLocalization.SetText(balance,manager.Coins+" G");
        }
    }
}
