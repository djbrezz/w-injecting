using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WInjecting.Libraries;

internal sealed class DiscordRpc : IDisposable
{
    private const int MinIntervalSeconds = 5;
    private const int OpHandshake = 0;
    private const int OpFrame = 1;
    private const int OpClose = 2;
    private const int OpPing = 3;
    private const int OpPong = 4;

    private readonly string clientId;
    private readonly object gate = new();
    private readonly AutoResetEvent wake = new(false);
    private readonly Thread thread;

    private volatile bool running = true;
    private NamedPipeClientStream? pipe;
    private JObject? pending;
    private bool dirty;
    private bool urgent;
    private DateTime lastSend = DateTime.MinValue;

    public DiscordRpc(string clientId)
    {
        this.clientId = clientId;
        thread = new Thread(Run) { IsBackground = true, Name = "winjecting-discord-rpc" };
        thread.Start();
    }

    public void SetActivity(JObject? activity, bool urgentNow = false)
    {
        lock (gate)
        {
            pending = activity;
            dirty = true;
            urgent |= urgentNow;
        }
        wake.Set();
    }

    public void Dispose()
    {
        running = false;
        wake.Set();
        try { pipe?.Dispose(); } catch (Exception) { }
    }

    private void Run()
    {
        while (running)
        {
            try
            {
                NamedPipeClientStream? p = Connect();
                if (p != null)
                {
                    pipe = p;
                    using (p)
                    {
                        Handshake(p);
                        lastSend = DateTime.MinValue;
                        lock (gate) { if (pending != null) dirty = true; }

                        while (running && p.IsConnected)
                        {
                            wake.WaitOne(1000);

                            JObject? activity;
                            bool due;
                            lock (gate)
                            {
                                due = dirty && (urgent || (DateTime.UtcNow - lastSend).TotalSeconds >= MinIntervalSeconds);
                                activity = pending;
                                if (due)
                                {
                                    dirty = false;
                                    urgent = false;
                                }
                            }
                            if (!due) continue;

                            Send(p, activity);
                            lastSend = DateTime.UtcNow;
                        }
                    }
                }
            }
            catch (Exception)
            {

            }
            finally
            {
                pipe = null;
            }

            if (running) wake.WaitOne(5000);
        }
    }

    private static NamedPipeClientStream? Connect()
    {
        for (int i = 0; i < 10; i++)
        {
            NamedPipeClientStream p = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut);
            try
            {
                p.Connect(250);
                return p;
            }
            catch (Exception)
            {
                p.Dispose();
            }
        }
        return null;
    }

    private void Handshake(NamedPipeClientStream p)
    {
        JObject hello = new JObject { ["v"] = 1, ["client_id"] = clientId };
        WriteFrame(p, OpHandshake, hello.ToString(Formatting.None));
        ReadReply(p);
    }

    private static void Send(NamedPipeClientStream p, JObject? activity)
    {
        JObject args = new JObject { ["pid"] = Process.GetCurrentProcess().Id };
        if (activity != null) args["activity"] = activity.DeepClone();

        JObject payload = new JObject
        {
            ["cmd"] = "SET_ACTIVITY",
            ["args"] = args,
            ["nonce"] = Guid.NewGuid().ToString()
        };
        WriteFrame(p, OpFrame, payload.ToString(Formatting.None));
        ReadReply(p);
    }

    private static void ReadReply(NamedPipeClientStream p)
    {
        while (true)
        {
            ReadFrame(p, out int op, out string json);
            if (op == OpPing)
            {
                WriteFrame(p, OpPong, json);
                continue;
            }
            if (op == OpClose) throw new IOException("Discord closed the pipe: " + json);
            return;
        }
    }

    private static void WriteFrame(Stream s, int op, string json)
    {
        byte[] body = Encoding.UTF8.GetBytes(json);
        byte[] buf = new byte[8 + body.Length];
        BitConverter.GetBytes(op).CopyTo(buf, 0);
        BitConverter.GetBytes(body.Length).CopyTo(buf, 4);
        body.CopyTo(buf, 8);
        s.Write(buf, 0, buf.Length);
        s.Flush();
    }

    private static void ReadFrame(Stream s, out int op, out string json)
    {
        byte[] head = ReadExact(s, 8);
        op = BitConverter.ToInt32(head, 0);
        int len = BitConverter.ToInt32(head, 4);
        if (len < 0 || len > 1 << 20) throw new IOException("Bad IPC frame length");
        json = Encoding.UTF8.GetString(ReadExact(s, len));
    }

    private static byte[] ReadExact(Stream s, int count)
    {
        byte[] buf = new byte[count];
        int read = 0;
        while (read < count)
        {
            int n = s.Read(buf, read, count - read);
            if (n <= 0) throw new EndOfStreamException();
            read += n;
        }
        return buf;
    }
}
