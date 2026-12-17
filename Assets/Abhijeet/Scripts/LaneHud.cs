using UnityEngine;
using UnityEngine.UI;

namespace Blooddeep.Combat
{
    internal sealed class LaneHud
    {
        readonly RectTransform root, timer, cursor;
        readonly Image[] slots = new Image[3];
        readonly Text[] keys = new Text[3];
        static readonly Color32 Gold = new(255,205,103,255);
        static readonly Color32 Ink = new(32,13,27,255);

        public LaneHud(Transform parent, Font font)
        {
            root = Box(parent,"Blood ritual",0,58,422,48,Ink).rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(.5f,0);
            for (int i=0; i<3; i++)
            {
                slots[i] = Box(root,"Lane "+i,(i-1)*139,3,135,34,Ink);
                var key = new GameObject("Key",typeof(RectTransform)).AddComponent<Text>();
                key.rectTransform.SetParent(slots[i].transform,false);
                key.rectTransform.sizeDelta = new Vector2(134,34);
                key.font = font;
                key.fontSize = 21;
                key.fontStyle = FontStyle.Bold;
                key.alignment = TextAnchor.MiddleCenter;
                key.text = "ASD"[i].ToString();
                key.raycastTarget = false;
                keys[i] = key;
            }
            timer = Box(root,"Time left",-206,-19,412,5,Gold).rectTransform;
            timer.pivot = new Vector2(0,.5f);
            cursor = Box(root,"Your lane",0,3,11,11,Color.white).rectTransform;
            cursor.localRotation = Quaternion.Euler(0,0,45);
        }

        static Image Box(Transform parent,string name,float x,float y,float w,float h,Color color)
        {
            var image = new GameObject(name,typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent,false);
            image.rectTransform.anchoredPosition = new Vector2(x,y);
            image.rectTransform.sizeDelta = new Vector2(w,h);
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        public void Render(CombatSession battle,bool visible)
        {
            root.gameObject.SetActive(visible);
            if (!visible) return;
            bool ready = battle.Phase==CombatPhase.Ready;
            for (int i=0; i<3; i++)
            {
                bool safe = !ready && i==battle.SafeLane;
                slots[i].color = safe ? Gold : ready ? new Color32(81,54,58,255) : new Color32(134,23,48,255);
                keys[i].color = safe ? Ink : Color.white;
            }
            cursor.anchoredPosition = new Vector2((battle.Lane-1)*139-42,3);
            timer.sizeDelta = new Vector2(412*(ready ? 1 : 1-(float)battle.Marker),5);
        }
    }
}
