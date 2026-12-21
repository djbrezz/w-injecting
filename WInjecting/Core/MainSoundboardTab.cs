using System;
using System.Diagnostics;
using UnityEngine;
using WInjecting.Libraries;
using WInjecting.Stuff;

namespace WInjecting.Core;

public partial class Main
{
    private const int SoundboardTab = 5;

    private readonly Soundboard soundboard = new();
    private float nextSoundboardScan;

    private void TickSoundboard()
    {
        if (!loader.Done) return;
        if (!open || tab != SoundboardTab) return;
        if (Time.unscaledTime < nextSoundboardScan) return;
        nextSoundboardScan = Time.unscaledTime + 2f;
        soundboard.Scan();
    }

    private void DrawSoundboard()
    {
        if (soundboard.Devices.Count == 0) soundboard.RefreshDevices();

        GUILayout.BeginVertical(cardStyle);
        Cfg.SoundboardEnabled.Value = Toggle(Cfg.SoundboardEnabled.Value, "Soundboard", false);
        if (Btn("Open sounds folder")) OpenSoundboardFolder();
        Expand(Cfg.SoundboardEnabled.Value, () =>
        {
            Cfg.SoundboardVolume.Value = Slider("Volume", Cfg.SoundboardVolume.Value, 0f, 1f);
            Cfg.SoundboardMonitor.Value = Toggle(Cfg.SoundboardMonitor.Value, "Also play on my normal speakers", false);
            Cfg.SoundboardLoop.Value = Toggle(Cfg.SoundboardLoop.Value, "Loop until stopped", false);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Output", rowStyle, GUILayout.Width(92f));
            if (Btn("<", 28f)) StepSoundboardDevice(-1);
            GUILayout.Label(CurrentSoundboardDeviceName(), centerStyle, GUILayout.ExpandWidth(true));
            if (Btn(">", 28f)) StepSoundboardDevice(1);
            GUILayout.EndHorizontal();
            GUILayout.Label("Pick the device here, then set it as your microphone in Windows Sound settings " +
                             "(or point a virtual audio cable at it) so voice chat picks it up.", labelStyle);

            GUILayout.BeginHorizontal();
            if (Btn("Refresh list")) soundboard.Scan(true);
            if (Btn("Refresh devices")) soundboard.RefreshDevices();
            if (Btn("Stop all")) soundboard.StopAll();
            GUILayout.EndHorizontal();
        });
        GUILayout.EndVertical();

        if (!Cfg.SoundboardEnabled.Value) return;

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label(soundboard.Status.Length > 0 ? soundboard.Status : Soundboard.Folder, labelStyle);
        if (soundboard.Files.Count == 0)
            GUILayout.Label("Drop .wav, .mp3 or .ogg files in that folder, then press Refresh list.", labelStyle);

        foreach (SoundEntry s in soundboard.Files)
        {
            bool playing = soundboard.IsPlaying(s.Path);
            if (Toggle(playing, s.Name, false) != playing)
                soundboard.Toggle(s, Cfg.SoundboardVolume.Value, Cfg.SoundboardMonitor.Value, Cfg.SoundboardLoop.Value);
        }
        GUILayout.EndVertical();
    }

    private string CurrentSoundboardDeviceName()
    {
        IReadOnlyList<OutputDevice> devices = soundboard.Devices;
        if (devices.Count == 0) return "system default";
        int idx = IndexOfSoundboardDevice(Cfg.SoundboardDeviceId.Value);
        return idx >= 0 ? devices[idx].Name : "system default";
    }

    private int IndexOfSoundboardDevice(string id)
    {
        IReadOnlyList<OutputDevice> devices = soundboard.Devices;
        for (int i = 0; i < devices.Count; i++)
            if (devices[i].Id == id) return i;
        return -1;
    }

    private void StepSoundboardDevice(int dir)
    {
        IReadOnlyList<OutputDevice> devices = soundboard.Devices;
        if (devices.Count == 0) return;
        int idx = IndexOfSoundboardDevice(Cfg.SoundboardDeviceId.Value);
        idx = idx < 0 ? 0 : (idx + dir + devices.Count) % devices.Count;
        Cfg.SoundboardDeviceId.Value = devices[idx].Id;
        soundboard.EnsureOutput(devices[idx].Id);
    }

    private static void OpenSoundboardFolder()
    {
        try
        {
            Directory.CreateDirectory(Soundboard.Folder);
            Process.Start("explorer.exe", Soundboard.Folder);
        }
        catch (Exception e)
        {
            OnScreenNotify.SendIT("couldn't open sounds folder: " + e.Message, 4f);
        }
    }

    private List<HmItem> HandSoundboard() => new List<HmItem>
    {
        HmItem.Open("Sounds", HandSoundboardFiles, true),
        HmItem.Do("Open sounds folder", OpenSoundboardFolder),
        HmItem.Do("Stop all", () => soundboard.StopAll()),
        HmItem.Do("Refresh list", () => soundboard.Scan(true)),
        HmItem.Toggle("Loop until stopped", () => Cfg.SoundboardLoop.Value, v => Cfg.SoundboardLoop.Value = v, null, false),
        HmItem.Num("Volume", () => Cfg.SoundboardVolume.Value, v => Cfg.SoundboardVolume.Value = v, 0f, 1f),
        HmItem.Toggle("Also play on my speakers", () => Cfg.SoundboardMonitor.Value, v => Cfg.SoundboardMonitor.Value = v, null, false),
        HmItem.Open("Output device", HandSoundboardDevices),
    };

    private List<HmItem> HandSoundboardDevices() => new List<HmItem>
    {
        HmItem.Info("Output", CurrentSoundboardDeviceName),
        HmItem.Do("Next device", () => StepSoundboardDevice(1)),
        HmItem.Do("Previous device", () => StepSoundboardDevice(-1)),
        HmItem.Do("Refresh devices", () => soundboard.RefreshDevices()),
    };

    private List<HmItem> HandSoundboardFiles()
    {
        soundboard.Scan();

        List<HmItem> list = new List<HmItem>
        {
            HmItem.Do("Refresh list", () => soundboard.Scan(true)),
            HmItem.Do("Stop all", () => soundboard.StopAll()),
        };

        if (soundboard.Files.Count == 0)
        {
            list.Add(HmItem.Info("Sounds", () => "none yet"));
            list.Add(HmItem.Info("Put files in", () => "config, w injecting, soundboard"));
            return list;
        }

        foreach (SoundEntry s in soundboard.Files)
        {
            SoundEntry entry = s;
            list.Add(HmItem.Toggle(
                entry.Name,
                () => soundboard.IsPlaying(entry.Path),
                v => soundboard.Toggle(entry, Cfg.SoundboardVolume.Value, Cfg.SoundboardMonitor.Value, Cfg.SoundboardLoop.Value),
                null,
                false));
        }
        return list;
    }
}
