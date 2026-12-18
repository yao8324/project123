using static ArcaneArchive.Core.RiftText;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcaneArchive.UI
{
    internal sealed class BossFightSkip : MonoBehaviour
    {
        Func<bool> available, cursorLocked;
        Action skip;
        Font font;
        bool ownsFont;
        GUIStyle label, hint;

        internal void Bind(Func<bool> available, Func<bool> cursorLocked, Action skip, Font font = null)
        {
            this.available = available;
            this.cursorLocked = cursorLocked;
            this.skip = skip;
            this.font = font;
        }

        void Update()
        {
            if (available?.Invoke() == true && Keyboard.current?.f6Key.wasPressedThisFrame == true)
                skip();
        }

        void OnGUI()
        {
            if (available?.Invoke() != true || cursorLocked?.Invoke() == true) return;
            if (label == null)
            {
                if (!font)
                {
                    font = Resources.Load<Font>("WorldMerge/NotoSansCJKsc-Regular");
                    if (!font) { font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans CJK SC" }, 22); ownsFont = true; }
                }
                label = MakeStyle(23, new Color(.96f, .89f, .75f));
                hint = MakeStyle(14, new Color(.83f, .76f, .63f));
            }

            var matrix = GUI.matrix;
            var color = GUI.color;
            int depth = GUI.depth;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.depth = -100;
            var rect = new Rect(18, 16, 140, 42);
            bool locked = cursorLocked();
            bool hover = !locked && rect.Contains(Event.current.mousePosition);
            BookPanelStyle.Draw(rect, BookPanelSize.Small, hover ? BookPanelStyle.Hover : BookPanelStyle.Toolbar);
            GUI.color = Color.white;
            bool clicked = false;
            if (locked) GUI.Label(rect, T("»  跳过"), label);
            else clicked = GUI.Button(rect, T("»  跳过"), label);
            GUI.Label(new Rect(18, 58, 140, 24), locked ? T("Esc 后点击 · F6") : T("跳过本场战斗"), hint);
            GUI.matrix = matrix;
            GUI.color = color;
            GUI.depth = depth;
            if (clicked) skip();
        }

        GUIStyle MakeStyle(int size, Color color)
        {
            var style = new GUIStyle { font = font, fontSize = size, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = style.hover.textColor = style.active.textColor = color;
            return style;
        }

        void OnDestroy()
        {
            if (ownsFont && font) Destroy(font);
        }
    }
}
