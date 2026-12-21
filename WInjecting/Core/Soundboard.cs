using BepInEx;
using NAudio.CoreAudioApi;
using NAudio.Vorbis;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using UnityEngine;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal readonly struct SoundEntry
{
    public readonly string Path;
    public readonly string Name;

    public SoundEntry(string path)
    {
        Path = path;
        Name = System.IO.Path.GetFileNameWithoutExtension(path);
    }
}

internal readonly struct OutputDevice
{
    public readonly string Id;
    public readonly string Name;

    public OutputDevice(string id, string name)
    {
        Id = id;
        Name = name;
    }
}

internal sealed class Soundboard : IDisposable
{
    private sealed class Voice
    {
        public string Path = "";
        public WaveStream Root = null!;
        public ISampleProvider Out = null!;
        public WaveStream? MonRoot;
        public ISampleProvider? Mon;
    }

    private const int MixRate = 48000;
    private const int MixChannels = 2;
    private const long MaxFileBytes = 200L * 1024 * 1024;
    private const int MaxFiles = 300;
    private static readonly string[] Extensions = { ".wav", ".mp3", ".ogg" };

    public static string Folder => Path.Combine(Paths.ConfigPath, "w injecting", "soundboard");

    public IReadOnlyList<SoundEntry> Files => files;
    public IReadOnlyList<OutputDevice> Devices => devices;
    public string Status { get; private set; } = "";

    private readonly List<SoundEntry> files = new();
    private readonly List<OutputDevice> devices = new();
    private readonly Dictionary<string, (long len, DateTime write)> stamps = new();
    private readonly object readerLock = new();
    private readonly List<Voice> voices = new();

    private WasapiOut? outDevice;
    private MixingSampleProvider? outMixer;
    private string openedDeviceId = "\0";

    private WasapiOut? monitorDevice;
    private MixingSampleProvider? monitorMixer;

    public void RefreshDevices()
    {
        devices.Clear();
        try
        {
            using MMDeviceEnumerator en = new();
            foreach (MMDevice d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                devices.Add(new OutputDevice(d.ID, d.FriendlyName));
                d.Dispose();
            }
        }
        catch (Exception e)
        {
            Status = "device list failed: " + e.Message;
        }
    }

    public void Scan(bool force = false)
    {
        try
        {
            Directory.CreateDirectory(Folder);

            string[] found = Directory.GetFiles(Folder)
                .Where(p => Array.IndexOf(Extensions, Path.GetExtension(p).ToLowerInvariant()) >= 0)
                .OrderBy(p => Path.GetFileNameWithoutExtension(p), StringComparer.OrdinalIgnoreCase)
                .Take(MaxFiles)
                .ToArray();

            if (!force && found.Length == stamps.Count)
            {
                bool same = true;
                foreach (string p in found)
                {
                    FileInfo fi = new(p);
                    if (!stamps.TryGetValue(p, out (long len, DateTime write) s) || s.len != fi.Length || s.write != fi.LastWriteTimeUtc)
                    {
                        same = false;
                        break;
                    }
                }
                if (same) return;
            }

            files.Clear();
            stamps.Clear();
            foreach (string p in found)
            {
                FileInfo fi = new(p);
                if (fi.Length <= 0 || fi.Length > MaxFileBytes) continue;
                files.Add(new SoundEntry(p));
                stamps[p] = (fi.Length, fi.LastWriteTimeUtc);
            }
            Status = files.Count + " file" + (files.Count == 1 ? "" : "s") + " in " + Folder;
        }
        catch (Exception e)
        {
            Status = "scan failed: " + e.Message;
        }
    }

    public bool EnsureOutput(string deviceId)
    {
        if (outDevice != null && openedDeviceId == deviceId) return true;
        CloseOutput();

        MMDevice? device = ResolveDevice(deviceId, out string resolvedId);
        if (device == null)
        {
            Status = "no playback device found";
            return false;
        }

        try
        {
            outMixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(MixRate, MixChannels)) { ReadFully = true };
            outDevice = new WasapiOut(device, AudioClientShareMode.Shared, true, 60);
            outDevice.Init(outMixer);
            outDevice.Play();
            openedDeviceId = resolvedId;
            return true;
        }
        catch (Exception e)
        {
            Status = "output open failed: " + e.Message;
            CloseOutput();
            return false;
        }
        finally
        {
            device.Dispose();
        }
    }

    private void EnsureMonitor()
    {
        if (monitorDevice != null) return;

        MMDeviceEnumerator? en = null;
        MMDevice? def = null;
        try
        {
            en = new MMDeviceEnumerator();
            def = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            monitorMixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(MixRate, MixChannels)) { ReadFully = true };
            monitorDevice = new WasapiOut(def, AudioClientShareMode.Shared, true, 60);
            monitorDevice.Init(monitorMixer);
            monitorDevice.Play();
        }
        catch (Exception e)
        {
            Status = "monitor open failed: " + e.Message;
        }
        finally
        {
            def?.Dispose();
            en?.Dispose();
        }
    }

    private static MMDevice? ResolveDevice(string deviceId, out string resolvedId)
    {
        using MMDeviceEnumerator en = new();

        if (!string.IsNullOrEmpty(deviceId))
        {
            try
            {
                MMDevice d = en.GetDevice(deviceId);
                if (d.State == DeviceState.Active)
                {
                    resolvedId = deviceId;
                    return d;
                }
                d.Dispose();
            }
            catch
            {

            }
        }

        resolvedId = "";
        try
        {
            return en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        }
        catch
        {
            return null;
        }
    }

    public bool IsPlaying(string path)
    {
        lock (readerLock)
        {
            foreach (Voice v in voices)
            {
                if (v.Path == path) return true;
            }
        }
        return false;
    }

    public void Toggle(SoundEntry entry, float volume, bool alsoMonitor, bool loop)
    {
        if (IsPlaying(entry.Path)) Stop(entry.Path);
        else Play(entry, volume, alsoMonitor, loop);
    }

    public void Play(SoundEntry entry, float volume, bool alsoMonitor, bool loop)
    {
        if (!EnsureOutput(Cfg.SoundboardDeviceId.Value)) return;
        if (!TryDecode(entry.Path, loop, out ISampleProvider? src, out WaveStream? root) || src == null || root == null) return;

        Voice voice = new Voice { Path = entry.Path, Root = root };
        VolumeSampleProvider vol = new(src) { Volume = Mathf.Clamp01(volume) };
        voice.Out = new FinishWatcher(vol, () => Finish(voice));
        lock (readerLock) voices.Add(voice);
        outMixer!.AddMixerInput(voice.Out);

        if (!alsoMonitor) return;
        EnsureMonitor();
        if (monitorMixer == null) return;
        if (!TryDecode(entry.Path, loop, out ISampleProvider? src2, out WaveStream? root2) || src2 == null || root2 == null) return;

        voice.MonRoot = root2;
        voice.Mon = new VolumeSampleProvider(src2) { Volume = Mathf.Clamp01(volume) };
        monitorMixer.AddMixerInput(voice.Mon);
    }

    public void Stop(string path)
    {
        List<Voice> hit = new();
        lock (readerLock)
        {
            foreach (Voice v in voices)
            {
                if (v.Path == path) hit.Add(v);
            }
            voices.RemoveAll(v => v.Path == path);
        }
        foreach (Voice v in hit) Release(v, true);
    }

    private void Finish(Voice voice)
    {
        lock (readerLock)
        {
            if (!voices.Remove(voice)) return;
        }
        Release(voice, false);
    }

    private void Release(Voice voice, bool removeOut)
    {
        if (removeOut) outMixer?.RemoveMixerInput(voice.Out);
        if (voice.Mon != null) monitorMixer?.RemoveMixerInput(voice.Mon);
        voice.Root.Dispose();
        voice.MonRoot?.Dispose();
    }

    private bool TryDecode(string path, bool loop, out ISampleProvider? result, out WaveStream? root)
    {
        result = null;
        root = null;
        try
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            ISampleProvider sample;
            WaveStream stream;

            if (ext == ".ogg")
            {
                VorbisWaveReader v = new(path);
                stream = v;
                sample = v;
            }
            else
            {
                AudioFileReader a = new(path);
                stream = a;
                sample = a;
            }
            root = stream;

            int ch = sample.WaveFormat.Channels;
            if (ch == 1)
            {
                sample = new MonoToStereoSampleProvider(sample);
            }
            else if (ch != 2)
            {
                Status = Path.GetFileName(path) + ": " + ch + "-channel audio is not supported, use mono or stereo";
                stream.Dispose();
                root = null;
                return false;
            }

            if (sample.WaveFormat.SampleRate != MixRate)
                sample = new WdlResamplingSampleProvider(sample, MixRate);

            if (loop) sample = new LoopProvider(sample, stream);

            result = sample;
            return true;
        }
        catch (Exception e)
        {
            Status = Path.GetFileName(path) + ": " + e.Message;
            root?.Dispose();
            root = null;
            return false;
        }
    }

    public void StopAll()
    {
        List<Voice> all;
        lock (readerLock)
        {
            all = new List<Voice>(voices);
            voices.Clear();
        }
        foreach (Voice v in all) Release(v, true);
    }

    private void CloseOutput()
    {
        try { outDevice?.Stop(); } catch {  }
        outDevice?.Dispose();
        outDevice = null;
        outMixer = null;
        openedDeviceId = "\0";
    }

    private void CloseMonitor()
    {
        try { monitorDevice?.Stop(); } catch { }
        monitorDevice?.Dispose();
        monitorDevice = null;
        monitorMixer = null;
    }

    public void Dispose()
    {
        StopAll();
        CloseOutput();
        CloseMonitor();
    }

    private sealed class LoopProvider : ISampleProvider
    {
        private readonly ISampleProvider inner;
        private readonly WaveStream reader;

        public LoopProvider(ISampleProvider inner, WaveStream reader)
        {
            this.inner = inner;
            this.reader = reader;
        }

        public WaveFormat WaveFormat => inner.WaveFormat;

        public int Read(float[] buffer, int offset, int count)
        {
            int total = 0;
            while (total < count)
            {
                int n = inner.Read(buffer, offset + total, count - total);
                if (n == 0)
                {
                    if (reader.Position == 0) break;
                    reader.Position = 0;
                    continue;
                }
                total += n;
            }
            return total;
        }
    }

    private sealed class FinishWatcher : ISampleProvider
    {
        private readonly ISampleProvider inner;
        private readonly Action onDone;
        private bool done;

        public FinishWatcher(ISampleProvider inner, Action onDone)
        {
            this.inner = inner;
            this.onDone = onDone;
        }

        public WaveFormat WaveFormat => inner.WaveFormat;

        public int Read(float[] buffer, int offset, int count)
        {
            int n = inner.Read(buffer, offset, count);
            if (n == 0 && !done)
            {
                done = true;
                onDone();
            }
            return n;
        }
    }
}
