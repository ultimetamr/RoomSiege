using UnityEngine;
using RoomSiege.Visuals;

namespace RoomSiege.Towers
{
    // Bounded effects: one placement tether and four reusable deployment pulses.
    public sealed class TowerDeploymentFx : MonoBehaviour
    {
        private LineRenderer tether,guide;
        private readonly LineRenderer[] pulses=new LineRenderer[4];
        private readonly float[] ages=new float[4];
        private readonly Color[] colors=new Color[4];
        private int next;
        public void Initialize(Material material)
        {
            tether=TowerVisuals.Line(transform,"Hand to landing point",material,RoomSiegeStyle.Friendly,.0018f);
            tether.useWorldSpace=true;tether.positionCount=2;tether.enabled=false;
            guide=TowerVisuals.Ring(transform,"Landing contour",material,RoomSiegeStyle.Friendly,.19f,.003f);guide.enabled=false;
            for(int i=0;i<4;i++)
            {pulses[i]=TowerVisuals.Ring(transform,"Deployment pulse "+i,material,RoomSiegeStyle.Friendly,1,.004f);pulses[i].enabled=false;ages[i]=1;}
        }
        public void Preview(Vector3 landing,Vector3 hand,bool valid)
        {
            Color color=valid?RoomSiegeStyle.Friendly:RoomSiegeStyle.Enemy;
            guide.enabled=tether.enabled=true;guide.transform.position=landing+Vector3.up*.009f;
            guide.startColor=guide.endColor=color;tether.startColor=tether.endColor=RoomSiegeStyle.Alpha(color,.4f);
            tether.SetPosition(0,hand);tether.SetPosition(1,landing);
        }
        public void HidePreview(){if(tether!=null)tether.enabled=false;if(guide!=null)guide.enabled=false;}
        public void Emit(Vector3 point,Color color)
        {
            int slot=next++%4;ages[slot]=0;colors[slot]=color;
            pulses[slot].transform.position=point+Vector3.up*.015f;pulses[slot].enabled=true;
        }
        private void Update()
        {
            for(int i=0;i<4;i++)
            {
                if(pulses[i]==null||!pulses[i].enabled)continue;
                ages[i]+=Time.deltaTime/.65f;float t=Mathf.Clamp01(ages[i]);
                pulses[i].transform.localScale=Vector3.one*Mathf.Lerp(.11f,.4f,1-(1-t)*(1-t));
                Color color=colors[i];color.a=(1-t)*.85f;pulses[i].startColor=pulses[i].endColor=color;
                if(t>=1)pulses[i].enabled=false;
            }
        }
    }
}
