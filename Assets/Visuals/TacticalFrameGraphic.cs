using UnityEngine;
using UnityEngine.UI;

namespace RoomSiege.Visuals
{
    /// <summary>Static vector brackets and indexing marks, with no texture shimmer or input surface.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TacticalFrameGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=GetPixelAdjustedRect();float margin=9;
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
            {
                var p=new Vector2(x*(r.width*.5f-margin),y*(r.height*.5f-margin));
                Stroke(mesh,p,p-new Vector2(x*19,0),1.2f,color);
                Stroke(mesh,p,p-new Vector2(0,y*19),1.2f,color);
            }
            if(r.width>400)
            {
                for(int i=0;i<5;i++)Stroke(mesh,new Vector2(24+i*8,r.yMin+9),new Vector2(28+i*8,r.yMin+9),2,color*.65f);
                Stroke(mesh,new Vector2(r.xMax-115,r.yMax-9),new Vector2(r.xMax-46,r.yMax-9),1,color*.45f);
            }
        }
        private static void Stroke(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int start=mesh.currentVertCount;
            foreach(var p in new[]{a-n,a+n,b+n,b-n})mesh.AddVert(p,tint,new Vector2(.5f,.5f));
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
