using UnityEngine;
using UnityEngine.UI;

namespace Blooddeep.Combat
{
    public sealed class BloodRitual : MaskableGraphic
    {
        // Positions relative to the centre of the playable area.
        static readonly Vector2[] path = {
            new(-.32f,.08f),new(-.16f,.22f),new(.04f,.06f),new(.24f,.19f),
            new(.33f,-.06f),new(.16f,-.22f),new(-.04f,-.09f),new(-.25f,-.22f),
            new(-.34f,.04f),new(-.12f,.19f),new(.11f,.2f),new(.29f,.01f),
            new(.13f,-.19f),new(-.11f,-.18f),new(-.21f,.07f),new(0,0)
        };
        static readonly Color32 Gold=new(255,204,100,255), Red=new(244,49,77,255),
            Wine=new(55,4,25,251), Ink=new(15,7,21,240);
        readonly Text[] numbers=new Text[3];
        CombatSession battle;
        float Radius => Mathf.Min(44,rectTransform.rect.height*.067f,rectTransform.rect.width*.066f);
        Vector2 Point(int i) => Vector2.Scale(path[i],rectTransform.rect.size);
        double Remaining(int i) => CombatSession.BeatTime(i)-battle.RhythmTime;

        public static BloodRitual Create(Transform parent,Font font)
        {
            var g=new GameObject("Heart of the abyss",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<BloodRitual>();
            g.raycastTarget=false;
            var rect=g.rectTransform;
            rect.SetParent(parent,false);
            rect.anchorMin=new Vector2(0,.19f);
            rect.anchorMax=new Vector2(1,.85f);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            for(int j=0;j<g.numbers.Length;j++)
            {
                var t=new GameObject("Seal",typeof(RectTransform)).AddComponent<Text>();
                t.rectTransform.SetParent(rect,false);
                t.rectTransform.sizeDelta=new Vector2(90,75);
                t.font=font;
                t.fontStyle=FontStyle.Bold;
                t.alignment=TextAnchor.MiddleCenter;
                t.raycastTarget=false;
                g.numbers[j]=t;
            }
            return g;
        }

        public void Display(CombatSession b,bool show)
        {
            gameObject.SetActive(show);
            if(!show)return;
            battle=b;
            for(int j=0;j<numbers.Length;j++)
            {
                int i=b.Note+j;
                var t=numbers[j];
                t.enabled=i<path.Length && Remaining(i)<1.12;
                if(!t.enabled)continue;
                t.rectTransform.anchorMin=t.rectTransform.anchorMax=Vector2.one*.5f+path[i];
                t.rectTransform.anchoredPosition=Vector2.zero;
                t.fontSize=Mathf.RoundToInt(Radius*.94f);
                t.color=j==0 ? Color.white : new Color32(235,153,154,255);
                t.text=(i+1).ToString();
            }
            SetVerticesDirty();
        }

        public bool Contains(Vector2 screen,int index)
        {
            var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,cam,out var p)
                && Vector2.Distance(p,Point(index))<=Radius;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(battle==null)return;
            float r=Radius;
            for(int i=Mathf.Min(path.Length-1,battle.Note+2);i>=battle.Note;i--)
            {
                float left=(float)Remaining(i);
                if(left>1.12f)continue;
                var p=Point(i);
                bool current=i==battle.Note;
                bool open=current && left<=CombatSession.HitWindow;
                var edge=current ? Gold : Red;
                Ring(vh,p,r+4,0,Ink);
                Ring(vh,p,r,0,open ? new Color32(171,31,51,255) : Wine);
                Ring(vh,p,r,r-4,edge);
                float outer=r*(1+Mathf.Max(0,left)*1.32f);
                Ring(vh,p,outer+3,outer,current ? Color.white : Red);
                if(open)Ring(vh,p,r-7,r-10,Gold);
            }
        }

        static void Ring(VertexHelper v,Vector2 p,float outer,float inner,Color32 color)
        {
            int n=v.currentVertCount;
            for(int k=0;k<=56;k++)
            {
                float a=k*Mathf.PI/28;
                var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                v.AddVert(p+dir*outer,color,Vector2.zero);
                v.AddVert(p+dir*inner,color,Vector2.zero);
                if(k==0)continue;
                int j=n+k*2;
                v.AddTriangle(j-2,j-1,j);
                v.AddTriangle(j,j-1,j+1);
            }
        }
    }
}
