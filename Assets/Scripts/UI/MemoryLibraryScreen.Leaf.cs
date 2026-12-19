using TMPro;
using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        // One reusable two-sided sheet. Each successive strip lags the hinge, with the
        // corner next to the player's thumb leading the top corner.
        const int LeafStrips=18;
        const int SheetSide=(LeafStrips+1)*2;
        readonly Vector3[] sheetPoints=new Vector3[SheetSide*2];
        Mesh sheet;

        // Use the real glyphs of the page being lifted. Cache the layout once
        // and bind its visible corners to the same strips as the paper.
        struct InkPoint
        {
            public int atlas, vertex, strip;
            public float u,v;
        }
        readonly System.Collections.Generic.List<InkPoint> movingType=new(640);
        TMP_Text leafType;
        Canvas inkPlane;
        const float PaperScale=.000508f;

        void SetLeafType(RectTransform page, string value, float offset)
        {
            if (!inkPlane)
            {
                var host=(RectTransform)new GameObject("Printed leaf",typeof(RectTransform)).transform;
                host.sizeDelta=new Vector2(800,600);
                host.SetParent(turningLeaf,false);
                host.localScale=Vector3.one*PaperScale;
                inkPlane=host.gameObject.AddComponent<Canvas>();
                inkPlane.renderMode=RenderMode.WorldSpace;
                inkPlane.worldCamera=bookSpace ? view : bookCamera;
                leafType=Label(host,"Moving text","",0,0,page.rect.width-24,page.rect.height,
                    readingSize,Ink,false,TextAlignmentOptions.TopLeft);
                leafType.rectTransform.pivot=new Vector2(0,1);
                leafType.lineSpacing=8;
                leafType.maskable=false;
            }
            inkPlane.enabled=true;
            leafType.fontSize=readingSize;
            leafType.text=value;
            leafType.ForceMeshUpdate();
            foreach (Transform item in inkPlane.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer=heldBook.layer;
            var info=leafType.textInfo;
            Vector2 origin=page.anchoredPosition + new Vector2(page.rect.xMin,page.rect.yMax);
            movingType.Clear();
            for (int i=0;i<info.characterCount;i++)
            {
                var glyph=info.characterInfo[i];
                if (!glyph.isVisible) continue;
                int atlas=glyph.materialReferenceIndex;
                var vertices=info.meshInfo[atlas].vertices;
                bool inside=glyph.baseLine+offset<=0 && glyph.baseLine+offset>=-page.rect.height;
                for(int c=0;c<4;c++)
                {
                    int index=glyph.vertexIndex+c;
                    if (!inside) { vertices[index]=Vector3.zero; continue; }
                    Vector2 position=origin+(Vector2)vertices[index]+Vector2.up*offset;
                    float x=Mathf.Clamp01(position.x*PaperScale/.19f)*LeafStrips;
                    int strip=Mathf.Min((int)x,LeafStrips-1);
                    movingType.Add(new InkPoint{atlas=atlas,vertex=index,strip=strip*2,
                        u=x-strip,v=Mathf.Clamp01(.5f+position.y*PaperScale/.29f)});
                }
            }
        }

        void BendType(float progress)
        {
            if (!inkPlane) return;
            inkPlane.enabled=progress<.52f;
            if (!inkPlane.enabled) return;
            var text=leafType.textInfo;
            foreach (var p in movingType)
            {
                var a=Vector3.Lerp(sheetPoints[p.strip],sheetPoints[p.strip+1],p.v);
                var b=Vector3.Lerp(sheetPoints[p.strip+2],sheetPoints[p.strip+3],p.v);
                var normal=Vector3.Cross(Vector3.up,b-a).normalized;
                text.meshInfo[p.atlas].vertices[p.vertex]=(Vector3.Lerp(a,b,p.u)+normal*.00052f)/PaperScale;
            }
            leafType.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        void PrepareSheet()
        {
            var face=turningLeaf.Find("Leaf");
            var surface=face.GetComponent<MeshFilter>();
            if(!sheet)
            {
                sheet=new Mesh{name="Reading leaf"};
                sheet.MarkDynamic();
                int[] faces=new int[LeafStrips*12];
                for(int n=0;n<LeafStrips;n++)
                {
                    int i=n*2,j=n*12,k=i+SheetSide;
                    faces[j]=i;faces[j+1]=i+1;faces[j+2]=i+2;
                    faces[j+3]=i+2;faces[j+4]=i+1;faces[j+5]=i+3;
                    faces[j+6]=k;faces[j+7]=k+2;faces[j+8]=k+1;
                    faces[j+9]=k+2;faces[j+10]=k+3;faces[j+11]=k+1;
                }
                sheet.vertices=sheetPoints;
                sheet.triangles=faces;
            }
            surface.sharedMesh=sheet;
            face.localPosition=Vector3.zero;
            face.localScale=Vector3.one;
            turningLeaf.localRotation=Quaternion.identity;
        }

        void CurlPage(float progress,bool forward,bool moveBook=true)
        {
            float arc=Mathf.Sin(progress*Mathf.PI);
            // Make room for the near corner only on the desktop viewmodel.
            if(moveBook && !bookSpace && !reducedMotion)
                heldBook.transform.localPosition=ReadingPosition+new Vector3(0,.012f,.126f)*arc;
            for(int edge=0;edge<2;edge++)
            {
                var p=new Vector3(0,edge==0?-.145f:.145f,-.019f);
                for(int n=0;n<=LeafStrips;n++)
                {
                    float u=(float)n/LeafStrips;
                    int i=n*2+edge;
                    sheetPoints[i]=sheetPoints[i+SheetSide]=p;
                    float lag=arc*((.54f-u)*56+(edge==0?4:-4))*(forward?1:-1);
                    float angle=(Mathf.Lerp(1,169,progress)+lag)*Mathf.Deg2Rad;
                    p+=new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle))*(.19f/LeafStrips);
                }
            }
            sheet.vertices=sheetPoints;
            sheet.RecalculateNormals();
            sheet.RecalculateBounds();
        }
    }
}
