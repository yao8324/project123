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



        internal void Bind(Func<bool> available, Func<bool> cursorLocked, Action skip, Font font = null)
        {
            this.available = available;
            this.cursorLocked = cursorLocked;
            this.skip = skip;
            this.font = font;
        }

        public const float HoldSeconds=.72f;
        internal float Progress { get; private set; }
        bool armed;
        void Update()
        {
            var key=Keyboard.current?.f6Key;
            if(key==null || !key.isPressed || available?.Invoke()!=true || cursorLocked?.Invoke()!=true)
            {
                armed=false;
                Progress=0;
                return;
            }
            if(key.wasPressedThisFrame)armed=true;
            if(!armed)return;
            Progress=Mathf.Clamp01(Progress+Mathf.Min(.1f,Time.unscaledDeltaTime)/HoldSeconds);
            if(Progress<1)return;
            armed=false;
            Progress=0;
            skip();
        }
    }
}
