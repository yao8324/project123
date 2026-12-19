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

        void Update()
        {
            if (available?.Invoke() == true && cursorLocked?.Invoke() == true && Keyboard.current?.f6Key.wasPressedThisFrame == true)
                skip();
        }

    }
}
