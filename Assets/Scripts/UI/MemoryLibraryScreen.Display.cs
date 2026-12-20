using System;
using ArcaneArchive.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        TMP_Text displayStatus;
        float nextDisplayUpdate;

        void ShowDisplaySettings()
        {
            OpenPanel(new Vector2(830, 570));
            controlsSettings = true;
            Label(card,"PC VR title",L("显示模式","Display mode"),0,229,716,52,30,Ink,true);
            Rule(card,0,192,720,Muted);
            Label(card,"Headset","PICO Space Pro   ·   PC VR",0,148,714,40,23,Sepia,true,TextAlignmentOptions.Center);
            displayStatus = Label(card,"Device status",PcVrSession.Status(),0,99,714,42,19,Teal,true,TextAlignmentOptions.Center);
            void Option(PcVrSession.DisplayMode value, string caption, float x)
            {
                ActionButton(card, caption, x, 29, 215, 51, () =>
                {
                    if (PcVrSession.Switching) return;
                    PcVrSession.Choose(value);
                    ShowDisplaySettings();
                }, PcVrSession.Mode == value ? Tone.Main : Tone.Soft, Symbol.None, 19);
            }
            Option(PcVrSession.DisplayMode.Auto,L("自动检测","Auto"),-240);
            Option(PcVrSession.DisplayMode.Desktop,L("桌面","Desktop"),0);
            Option(PcVrSession.DisplayMode.Headset,"PC VR",240);
            Label(card,"VR help", L("先连接头显和两个手柄，开启 PC 串流，再点 PC VR 重试。\n自动模式会在启动时检测，连接失败仍可使用键鼠。",
                "Connect the headset and both controllers, start PC streaming, then press PC VR to retry. Auto checks at startup and falls back to desktop."),0,-73,691,95,18,Ink,false,TextAlignmentOptions.Center);
            Label(card,"Desktop help", L("在封面按 F10 回到桌面模式","Press F10 on the title screen to return to desktop"),0,-148,710,38,17,Muted,false,TextAlignmentOptions.Center);
            ActionButton(card,L("返回","Back"),0,-219,260,51,ShowLanguageSettings,Tone.Main,Symbol.Left,19);
        }

        Action queuedStory;
        RectTransform waitNotice;

        bool WaitForDisplay(Action retry)
        {
            if (startingStory || queuedStory != null) return true;
            if (!PcVrSession.Switching) return false;
            queuedStory = retry;
            waitNotice = Box(card, "Connecting to headset", 0, 0, 370, 68, Sheet, true);
            Label(waitNotice, "Status", PcVrSession.Status(), 0, 0, 354, 48, 18, Teal, true, TextAlignmentOptions.Center);
            return true;
        }

        void UpdateDisplayStatus()
        {
            if (mode != Mode.Menu || startingStory) return;
            if (queuedStory != null && !PcVrSession.Switching)
            {
                Action enter = queuedStory;
                queuedStory = null;
                if (waitNotice) Destroy(waitNotice.gameObject);
                enter();
                return;
            }
            if (Keyboard.current?.f10Key.wasPressedThisFrame == true && !PcVrSession.Switching)
            {
                PcVrSession.Choose(PcVrSession.DisplayMode.Desktop);
                ShowDisplaySettings();
            }
            if (!displayStatus || Time.unscaledTime < nextDisplayUpdate) return;
            nextDisplayUpdate = Time.unscaledTime + .4f;
            displayStatus.text = PcVrSession.Status();
        }
    }
}
