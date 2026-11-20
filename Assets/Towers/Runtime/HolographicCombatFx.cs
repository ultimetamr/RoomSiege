using UnityEngine;
using RoomSiege.Visuals;

namespace RoomSiege.Towers
{
    // Shared, bounded cosmetic pool. No particles, lights, collision or gameplay damage.
    public sealed class HolographicCombatFx : MonoBehaviour
    {
        private sealed class Pulse
        {
            public LineRenderer Ring;
            public MeshRenderer Sparks;
            public Mesh Mesh;
            public readonly Vector3[] Vertices=new Vector3[48];
            public readonly Color[] Colors=new Color[48];
            public float Age=2, Duration, Radius;
            public Vector3 Center;
            public Color Tint;
            public bool Ice;
        }
        private readonly Pulse[] pool=new Pulse[20];
        private int cursor;
        private Material material;
        public void Initialize(Material source)
        {
            material=source;
            for(int i=0;i<pool.Length;i++)
            {
                var p=new Pulse();pool[i]=p;
                p.Ring=TowerVisuals.Ring(transform,"Impact halo "+i,source,Color.white,1,.006f);
                var node=new GameObject("Energy fragments "+i);node.transform.SetParent(transform,false);
                p.Mesh=new Mesh{name="Pooled impact fragments "+i};p.Mesh.MarkDynamic();
                p.Mesh.vertices=p.Vertices;
                var uv=new Vector2[48];var triangles=new int[72];
                for(int s=0;s<12;s++)
                {
                    uv[s*4]=new Vector2(0,0);uv[s*4+1]=new Vector2(0,1);uv[s*4+2]=new Vector2(1,1);uv[s*4+3]=new Vector2(1,0);
                    int v=s*4,t=s*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
                }
                p.Mesh.uv=uv;p.Mesh.triangles=triangles;
                node.AddComponent<MeshFilter>().sharedMesh=p.Mesh;p.Sparks=node.AddComponent<MeshRenderer>();p.Sparks.sharedMaterial=source;
                p.Sparks.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;p.Sparks.receiveShadows=false;
                p.Ring.enabled=p.Sparks.enabled=false;
            }
        }
        public void Emit(Vector3 point,Color tint,float radius,bool ice=false)
        {
            if(material==null||!RoomSiege.UI.WorldPanelMotion.Valid(point))return;
            var p=pool[cursor++%pool.Length];p.Age=0;p.Duration=ice?.65f:.32f;
            p.Center=point;p.Tint=tint;p.Radius=Mathf.Clamp(radius,.045f,2.5f);p.Ice=ice;
            p.Ring.transform.position=point;p.Ring.transform.rotation=Quaternion.identity;
            p.Ring.enabled=p.Sparks.enabled=true;Render(p);
        }
        private void Render(Pulse p)
        {
            float t=Mathf.Clamp01(p.Age/p.Duration),fade=(1-t)*(1-t);
            float radius=p.Radius*Mathf.Lerp(.18f,1,1-(1-t)*(1-t));
            p.Ring.transform.localScale=Vector3.one*radius;
            p.Ring.startWidth=p.Ring.endWidth=.009f;
            var tint=p.Tint;tint.a=.6f*fade;p.Ring.startColor=p.Ring.endColor=tint;
            tint.a=.8f*fade;
            for(int j=0;j<6;j++)
            {
                float angle=j*Mathf.PI/3;
                var radial=new Vector3(Mathf.Cos(angle),p.Ice?0:.35f,Mathf.Sin(angle));
                Vector3 a=p.Center+radial*radius*.45f;
                Vector3 b=p.Center+radial*radius;
                if(p.Ice){a=p.Center+radial*radius*.9f;b=p.Center+radial*radius+Vector3.up*.035f;}
                Vector3 c=b+(p.Ice?Vector3.up:new Vector3(-radial.z,.7f,radial.x))*.025f*(1-t);
                Strip(p,j*8,a,b,tint);Strip(p,j*8+4,b,c,tint);
            }
            p.Sparks.transform.position=Vector3.zero;p.Sparks.transform.rotation=Quaternion.identity;
            p.Mesh.vertices=p.Vertices;p.Mesh.colors=p.Colors;p.Mesh.RecalculateBounds();
        }
        private static void Strip(Pulse p,int index,Vector3 a,Vector3 b,Color tint)
        {
            Vector3 camera=Camera.main!=null?Camera.main.transform.position:b+Vector3.up;
            Vector3 side=Vector3.Cross(b-a,camera-(a+b)*.5f).normalized*.0045f;
            if(side.sqrMagnitude<.000001f)side=Vector3.right*.0045f;
            p.Vertices[index]=a-side;p.Vertices[index+1]=a+side;p.Vertices[index+2]=b+side;p.Vertices[index+3]=b-side;
            for(int i=0;i<4;i++)p.Colors[index+i]=tint;
        }
        private void Update()
        {
            var panels=RoomSiege.UI.WorldPanelHost.Instance;
            Tick(Time.deltaTime,panels!=null&&(panels.Navigation.HasOpenPage||panels.Follower.IsPaused));
        }
        public void Tick(float dt,bool paused)
        {
            if(paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            foreach(var p in pool)
            {
                if(p==null||!p.Ring.enabled)continue;
                p.Age+=dt;
                p.Ring.enabled=p.Sparks.enabled=p.Age<p.Duration;
                if(p.Ring.enabled)Render(p);
            }
        }
        public void Clear(){foreach(var p in pool)if(p!=null)p.Ring.enabled=p.Sparks.enabled=false;}
        private void OnDestroy(){foreach(var p in pool)if(p?.Mesh!=null){if(Application.isPlaying)Destroy(p.Mesh);else DestroyImmediate(p.Mesh);}}
    }
}
