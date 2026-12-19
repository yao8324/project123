using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ArcaneArchive.Core;

namespace ArcaneArchive.UI
{
    internal sealed class CoverClock : MaskableGraphic
    {
        float clock;
        Vector2 parallaxOffset;
        void Update()
        {
            if(WorldMergeSettings.ReducedMotion)return;
            clock+=Time.unscaledDeltaTime;
            if(Mouse.current!=null)
            {
                Vector2 p=Mouse.current.position.ReadValue();
                var parallax=new Vector2(p.x/Screen.width-.5f,.5f-p.y/Screen.height);
                parallaxOffset=Vector2.Lerp(parallaxOffset,Vector2.ClampMagnitude(parallax,.63f)*9,Time.unscaledDeltaTime*4);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            Vector3 At(Vector2 p)=>new Vector3(r.x+r.width*p.x/634,r.yMax-r.height*p.y/423);
            void Glow(Vector2 p,float radius,Color color,int count)
            {
                int start=vh.currentVertCount;
                vh.AddVert(At(p),color,Vector2.zero);
                color.a=0;
                for(int j=0;j<count;j++)
                {
                    float a=j*Mathf.PI*2/count;
                    vh.AddVert(At(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius),color,Vector2.zero);
                    vh.AddTriangle(start,start+1+j,start+1+(j+1)%count);
                }
            }
            Glow(new Vector2(199,269)+parallaxOffset*.35f,52,new Color(1,.82f,.34f,.15f+.09f*Mathf.Sin(clock*1.8f)),36);
            var center=new Vector2(183,111);
            float theta=clock*Mathf.PI/30+.95f;
            var axis=new Vector2(Mathf.Sin(theta),-Mathf.Cos(theta));
            var normal=new Vector2(axis.y,-axis.x)*.63f;
            int k=vh.currentVertCount;
            var brass=new Color32(251,195,90,206);
            foreach(var end in new[]{center-axis*9,center+axis*64})
            {
                vh.AddVert(At(end+normal),brass,Vector2.zero);
                vh.AddVert(At(end-normal),brass,Vector2.zero);
            }
            vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k+1,k+3,k+2);
            Glow(center,7,new Color(1,.85f,.4f,.75f),12);
            for(int i=0;i<54;i++)
            {
                float u=Mathf.Repeat(i*.618f+clock*(.022f+.005f*(i%3)),1);
                float x=69+Mathf.Repeat(i*.381f,1)*176+7*Mathf.Sin(6*u+i);
                var tint=i%3==0?new Color(.39f,.66f,1):new Color(1,.84f,.39f);
                tint.a=Mathf.Sin(u*Mathf.PI)*.87f;
                Glow(new Vector2(x,348-298*u)+parallaxOffset*(1+i%3),1.15f+i%4*.45f,tint,7);
            }
        }
    }
}
