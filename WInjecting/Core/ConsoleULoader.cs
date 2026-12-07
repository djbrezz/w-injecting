#nullable disable
// Console loader stub. MIT licensed: https://tianjo.cc/Console/Client

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
#if !CONSOLEU_NO_UNITY
using System.Collections.Concurrent;
using UnityEngine;
#endif

namespace ConsoleU
{
    public static class Loader
    {

        internal const string BaseUrl = "https://gtconsole.space";
        internal const int LoaderVersion = 2;
        internal const string Target = "pc";

        internal const string ReleasePublicKey = "BO5WyOu6QuHJw8IOkePcseJmqPbtuIMRXiPDLSuZxBQMF+Sni6kmR9xyufnbZmqx3tOvFSfyGdpavkbbhGBk7mQ=";

        internal static readonly byte[] Sentinel =
        {
            0x43, 0x4F, 0x4E, 0x53, 0x4F, 0x4C, 0x45, 0x31,
            0x01,
            0xF2, 0x4F, 0x1F, 0x0D, 0xF3, 0x68, 0x40, 0xDD, 0xA7, 0xD7, 0x1B, 0x09, 0x5F, 0x07, 0x4F, 0xA3,
            0x8A, 0xB3, 0x51, 0x6D,
            0x00, 0x00, 0x00,
        };

#if !CONSOLEU_NO_UNITY
        private static int _started;

        public static void Load()
        {
            if (Interlocked.Exchange(ref _started, 1) == 1) return;
            if (!TryReadTenant(Sentinel, out var tenant)) { Log("tenant not stamped, not loading"); return; }

            var go = new GameObject("ConsoleULoader");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var pump = go.AddComponent<Pump>();
            new Thread(() =>
            {
                try
                {
                    var dll = Acquire(tenant);
                    pump.Post(() => Start(dll, tenant));
                }
                catch (Exception e) { Log("not loaded: " + e.Message); }
            }) { IsBackground = true, Name = "ConsoleU.Loader" }.Start();
        }

        public static bool AutoLogin = true;

        public static Action<string> OnNotify;
        public static Action<bool> OnToggleMenu;
        public static Action<string, bool> OnModSet;
        public static Action<string> OnModToggle;
        public static Action<string> OnCosmetic;

        private static Type _entry;
        private static string _tenant;

        private static void Start(byte[] dll, string tenant)
        {
            try
            {
                var asm = Assembly.Load(dll);
                _entry = asm.GetType("ConsoleU.Runtime.Entry", true);
                _tenant = tenant;
                var host = new Dictionary<string, object>
                {
                    ["verify"] = (Func<byte[], byte[], byte[], bool>)P256.Verify,
                    ["releaseKey"] = ReleasePublicKey,
                    ["autoLogin"] = (Func<bool>)(() => AutoLogin),
                    ["notify"] = (Action<string>)(s => OnNotify?.Invoke(s)),
                    ["toggleMenu"] = (Action<bool>)(b => OnToggleMenu?.Invoke(b)),
                    ["modSet"] = (Action<string, bool>)((n, v) => OnModSet?.Invoke(n, v)),
                    ["modToggle"] = (Action<string>)(n => OnModToggle?.Invoke(n)),
                    ["cosmetic"] = (Action<string>)(c => OnCosmetic?.Invoke(c)),
                };
                _entry.GetMethod("Start", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { tenant, BaseUrl, host });
            }
            catch (Exception e) { Log("runtime failed to start: " + (e.InnerException ?? e).Message); }
        }

        public static void ExecuteCommand(string cmd, string argsJson = null, string target = null, Action<string> onResult = null)
        {
            var m = _entry?.GetMethod("Execute", BindingFlags.Public | BindingFlags.Static);
            if (m == null) { onResult?.Invoke("not_loaded"); return; }
            m.Invoke(null, new object[] { _tenant, cmd, argsJson, target, onResult });
        }

        public static string ExecuteCommand(string command, object target, params object[] args)
        {
            var m = _entry?.GetMethod("ExecuteLegacy", BindingFlags.Public | BindingFlags.Static);
            if (m == null) return "not_loaded";
            return (string)m.Invoke(null, new object[] { _tenant, command, target, args });
        }

        public static int GetFreeAssetID() => (int)(_entry?.GetMethod("FreeAssetId", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { _tenant }) ?? -1);

        public static GameObject GetAssetObject(int id) => _entry?.GetMethod("AssetObject", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { _tenant, id }) as GameObject;

        public static void BeginLink() => _entry?.GetMethod("BeginLink", new[] { typeof(string) })?.Invoke(null, new object[] { _tenant });

        private static void Log(string m) => Debug.Log("[Console] " + m);

        private sealed class Pump : MonoBehaviour
        {
            private readonly ConcurrentQueue<Action> _q = new ConcurrentQueue<Action>();
            public void Post(Action a) => _q.Enqueue(a);
            private void Update() { while (_q.TryDequeue(out var a)) a(); }
        }
#endif

        internal static bool TryReadTenant(byte[] s, out string tenant)
        {
            tenant = null;
            if (s == null || s.Length != 32) return false;
            var magic = Encoding.ASCII.GetBytes("CONSOLE1");
            for (var i = 0; i < 8; i++) if (s[i] != magic[i]) return false;
            if (s[8] != 1) return false;
            var crc = Crc32(s, 25);
            if (s[25] != (byte)crc || s[26] != (byte)(crc >> 8) || s[27] != (byte)(crc >> 16) || s[28] != (byte)(crc >> 24)) return false;
            var zero = true;
            for (var i = 9; i < 25; i++) if (s[i] != 0) zero = false;
            if (zero) return false;
            var h = new StringBuilder();
            for (var i = 9; i < 25; i++) { h.Append(s[i].ToString("x2")); if (i == 12 || i == 14 || i == 16 || i == 18) h.Append('-'); }
            tenant = h.ToString();
            return true;
        }

        internal static uint Crc32(byte[] b, int len)
        {
            var c = 0xFFFFFFFFu;
            for (var i = 0; i < len; i++)
            {
                c ^= b[i];
                for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320u : c >> 1;
            }
            return ~c;
        }

        internal sealed class Manifest
        {
            public int Version, MinLoader;
            public long Size;
            public string Sha256, Sig, Url, Raw;

            public static Manifest Parse(string json)
            {
                var m = new Manifest { Raw = json };
                m.Version = int.Parse(Field(json, "version"), CultureInfo.InvariantCulture);
                m.MinLoader = int.Parse(Field(json, "minLoader"), CultureInfo.InvariantCulture);
                m.Size = long.Parse(Field(json, "size"), CultureInfo.InvariantCulture);
                m.Sha256 = Field(json, "sha256");
                m.Sig = Field(json, "sig");
                m.Url = TryField(json, "url");
                return m;
            }

            public string SignedMessage => "console-runtime-v1|" + Target + "|" + Version + "|" + Sha256 + "|" + Size + "|" + MinLoader;

            public bool Verify()
            {
                try
                {
                    if (Sha256.Length != 64) return false;
                    var hash = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(SignedMessage));
                    return P256.Verify(Convert.FromBase64String(ReleasePublicKey), hash, Convert.FromBase64String(Sig));
                }
                catch { return false; }
            }
        }

        internal static string Field(string json, string name)
        {
            var v = TryField(json, name);
            if (v == null) throw new FormatException("missing " + name);
            return v;
        }

        internal static string TryField(string json, string name)
        {
            var i = json.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
            if (i < 0) return null;
            i = json.IndexOf(':', i + name.Length + 2);
            if (i < 0) return null;
            i++;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (i >= json.Length) return null;
            if (json[i] == '"')
            {
                var e = json.IndexOf('"', i + 1);
                return e < 0 ? null : json.Substring(i + 1, e - i - 1);
            }
            var j = i;
            while (j < json.Length && (char.IsDigit(json[j]) || json[j] == '-')) j++;
            return json.Substring(i, j - i);
        }

        internal static byte[] Acquire(string tenant)
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ConsoleU", tenant);
            var cached = LoadCache(dir, out var cachedManifest);
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                var json = Get(BaseUrl + "/v1/runtime/manifest?tenant=" + tenant + "&target=" + Target + "&loader=" + LoaderVersion);
                var m = Manifest.Parse(Encoding.UTF8.GetString(json));
                if (!m.Verify()) throw new InvalidDataException("manifest signature invalid");
                if (m.MinLoader > LoaderVersion) throw new InvalidDataException("loader too old, update the mod");
                if (cached != null && m.Version <= cachedManifest.Version) return cached;

                if (m.Size < 1 || m.Size > 8 * 1024 * 1024) throw new InvalidDataException("bad size");
                var url = m.Url != null && m.Url.StartsWith("https://", StringComparison.Ordinal) ? m.Url : BaseUrl + "/v1/runtime/download/" + m.Version;
                var dll = Get(url);
                if (dll.Length != m.Size || !HexEquals(SHA256.Create().ComputeHash(dll), m.Sha256)) throw new InvalidDataException("runtime hash mismatch");

                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, "runtime.tmp"), dll);
                File.WriteAllText(Path.Combine(dir, "manifest.json"), m.Raw);
                var final = Path.Combine(dir, "runtime.dll");
                if (File.Exists(final)) File.Delete(final);
                File.Move(Path.Combine(dir, "runtime.tmp"), final);
                return dll;
            }
            catch (Exception) when (cached != null)
            {
                return cached;
            }
        }

        internal static byte[] LoadCache(string dir, out Manifest manifest)
        {
            manifest = null;
            try
            {
                var mp = Path.Combine(dir, "manifest.json");
                var dp = Path.Combine(dir, "runtime.dll");
                if (!File.Exists(mp) || !File.Exists(dp)) return null;
                var m = Manifest.Parse(File.ReadAllText(mp));
                var dll = File.ReadAllBytes(dp);
                if (!m.Verify() || dll.Length != m.Size || !HexEquals(SHA256.Create().ComputeHash(dll), m.Sha256)) return null;
                manifest = m;
                return dll;
            }
            catch { return null; }
        }

        private static byte[] Get(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = 15000;
            req.ReadWriteTimeout = 15000;
            req.UserAgent = "ConsoleU-Loader/" + LoaderVersion;
            using (var res = (HttpWebResponse)req.GetResponse())
            using (var s = res.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                var buf = new byte[8192];
                int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0)
                {
                    ms.Write(buf, 0, n);
                    if (ms.Length > 8 * 1024 * 1024) throw new InvalidDataException("response too large");
                }
                return ms.ToArray();
            }
        }

        private static bool HexEquals(byte[] hash, string hex)
        {
            if (hex.Length != hash.Length * 2) return false;
            var sb = new StringBuilder();
            foreach (var b in hash) sb.Append(b.ToString("x2"));
            return string.Equals(sb.ToString(), hex, StringComparison.OrdinalIgnoreCase);
        }

        internal static class P256
        {
            private static readonly BigInteger P = H("ffffffff00000001000000000000000000000000ffffffffffffffffffffffff");
            private static readonly BigInteger N = H("ffffffff00000000ffffffffffffffffbce6faada7179e84f3b9cac2fc632551");
            private static readonly BigInteger B = H("5ac635d8aa3a93e7b3ebbd55769886bc651d06b0cc53b0f63bce3c3e27d2604b");
            private static readonly BigInteger Gx = H("6b17d1f2e12c4247f8bce6e563a440f277037d812deb33a0f4a13945d898c296");
            private static readonly BigInteger Gy = H("4fe342e2fe1a7f9b8ee7eb4a7c0f9e162bce33576b315ececbb6406837bf51f5");

            private struct Pt { public BigInteger X, Y; public bool Inf; }

            private static BigInteger H(string hex) => BigInteger.Parse("0" + hex, NumberStyles.HexNumber);

            private static BigInteger FromBe(byte[] be, int off, int len)
            {
                var r = new byte[len + 1];
                for (var i = 0; i < len; i++) r[i] = be[off + len - 1 - i];
                return new BigInteger(r);
            }

            private static BigInteger Mod(BigInteger a, BigInteger m) { var r = a % m; return r.Sign < 0 ? r + m : r; }
            private static BigInteger Inv(BigInteger a, BigInteger m) => BigInteger.ModPow(Mod(a, m), m - 2, m);

            private static Pt Dbl(Pt a)
            {
                if (a.Inf || a.Y.IsZero) return new Pt { Inf = true };
                var l = Mod((3 * a.X * a.X - 3) * Inv(2 * a.Y, P), P);
                var x = Mod(l * l - 2 * a.X, P);
                return new Pt { X = x, Y = Mod(l * (a.X - x) - a.Y, P) };
            }

            private static Pt Add(Pt a, Pt b)
            {
                if (a.Inf) return b;
                if (b.Inf) return a;
                if (a.X == b.X) return a.Y == b.Y ? Dbl(a) : new Pt { Inf = true };
                var l = Mod((b.Y - a.Y) * Inv(b.X - a.X, P), P);
                var x = Mod(l * l - a.X - b.X, P);
                return new Pt { X = x, Y = Mod(l * (a.X - x) - a.Y, P) };
            }

            private static Pt Mul(BigInteger k, Pt p)
            {
                var r = new Pt { Inf = true };
                for (var i = (int)(k.ToByteArray().Length * 8) - 1; i >= 0; i--)
                {
                    r = Dbl(r);
                    if (!(k >> i).IsEven) r = Add(r, p);
                }
                return r;
            }

            public static bool Verify(byte[] pub65, byte[] hash32, byte[] sig64)
            {
                if (pub65 == null || pub65.Length != 65 || pub65[0] != 4 || hash32 == null || hash32.Length != 32 || sig64 == null || sig64.Length != 64) return false;
                var q = new Pt { X = FromBe(pub65, 1, 32), Y = FromBe(pub65, 33, 32) };
                if (q.X >= P || q.Y >= P || Mod(q.Y * q.Y, P) != Mod(q.X * q.X * q.X - 3 * q.X + B, P)) return false;
                var r = FromBe(sig64, 0, 32);
                var s = FromBe(sig64, 32, 32);
                if (r.Sign <= 0 || r >= N || s.Sign <= 0 || s >= N) return false;
                var e = FromBe(hash32, 0, 32);
                var w = Inv(s, N);
                var u1 = Mod(e * w, N);
                var u2 = Mod(r * w, N);
                var x = Add(Mul(u1, new Pt { X = Gx, Y = Gy }), Mul(u2, q));
                return !x.Inf && Mod(x.X, N) == r;
            }
        }
    }
}
