using static ArcaneArchive.Core.LibraryLanguage;
using System;
using ArcaneArchive.Core;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private bool desktopOpen;
        private Texture2D wallpaper;

        private void ShowComputer()
        {
            desktopOpen = true;
            OpenPanel(new Vector2(820, 560));
            card.GetComponent<Image>().color = new Color32(13, 32, 45, 255);
            Label(card, "Receiver", L("馆外接收站", "Receiving Station"), -155, 220, 420, 52, 32, Color.white, true);
            Rule(card, 0, 177, 720, Brass);
            Label(card, "Sender", L("IRIS · 来信", "IRIS · Incoming message"), -160, 135, 440, 40, 23, new Color32(141,229,235,255), true);
            Label(card, "Message", L("屏幕前的你，能听见吗？请净化这里，让图书馆重现昔日的辉煌。", "Can you hear me, out there? Please cleanse this place, and let the library shine as it once did."), 0, 55, 650, 108, 24, Color.white);
            var replay=ActionButton(card, L("重看 IRIS 求救", "Replay IRIS's Call"), 0, -45, 620, 56,
                () => WorldMergeDirector.ReplayOpening(ShowComputer), Tone.Main, Symbol.Right, 22);
            var saved=StorySlots.Selected;
            replay.interactable=saved!=null && saved.checkpoint!=StoryCheckpoint.Opening;
            if(!replay.interactable)Label(card,"Replay status",L("观看正篇开场后解锁。","Unlocked after watching the story opening."),0,-89,620,24,16,Color.white);
            ActionButton(card,L("污染区练习与修复报告","Practice and Repair Report"),0,-138,620,48,MemoryLibraryFlow.EnterRiftwatch,Tone.Soft,Symbol.Library,19);
            ActionButton(card,L("离开电脑","Leave PC"),-150,-220,270,46,CloseCard,Tone.Soft,Symbol.Close,18);
            ActionButton(card,L("起身","Stand Up"),150,-220,270,46,StandUp,Tone.Soft,Symbol.Right,18).interactable=seated;
        }

        private void ApplyMonitorWallpaper()
        {
            wallpaper = CreateWallpaper();
            var surface = new MaterialPropertyBlock();
            surface.SetTexture("_BaseMap", wallpaper);
            surface.SetColor("_BaseColor", Color.white);
            surface.SetTexture("_EmissionMap", wallpaper);
            surface.SetColor("_EmissionColor", Color.white * .45f);
            surface.SetFloat("_Smoothness", .03f);
            computerScreen.SetPropertyBlock(surface);
        }

        private static Texture2D CreateWallpaper()
        {
            const int width = 360, height = 202;
            var background = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "The Sixth Chime receiver wallpaper" };
            var pixels = new Color32[width * height];
            var dark = new Color32(13, 46, 65, 255);
            var sea = new Color32(40, 112, 117, 255);
            var mist = new Color32(112, 154, 139, 255);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float ridge = .36f + .14f * Mathf.Sin(u * 5.4f - .8f) + u * .15f;
                    Color value = Color.Lerp(dark, sea, .20f + u * .56f);
                    if (v < ridge) value = Color.Lerp(sea, mist, Mathf.Clamp01((ridge - v) * 3.7f));
                    if (Mathf.Abs(v - ridge) < .004f) value = Color.Lerp(value, mist, .65f);
                    if (v < ridge - .09f) value = Color.Lerp(value, dark, .37f);
                    pixels[y * width + x] = value;
                }
            background.SetPixels32(pixels);
            background.Apply(false, true);
            return background;
        }
    }
}

