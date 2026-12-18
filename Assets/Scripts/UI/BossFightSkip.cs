using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcaneArchive.UI
{
    /// <summary>Only the current encounter owns the shortcut; the pause menu calls the same action.</summary>
    internal sealed class BossFightSkip : MonoBehaviour
    {
        private Func<bool> available;
        private Action skip;

        internal void Bind(Func<bool> available, Action skip)
        {
            this.available = available;
            this.skip = skip;
        }

        private void Update()
        {
            if (Keyboard.current?.f6Key.wasPressedThisFrame == true && available?.Invoke() == true)
                skip?.Invoke();
        }
    }
}
