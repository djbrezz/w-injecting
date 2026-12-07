using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using WInjecting.Stuff;

namespace WInjecting.Libraries;

internal sealed class Presence : IDisposable
{
    private const string ClientId = "1577901266393239652";

    private const string LargeImageKey = "logo";

    private DiscordRpc? rpc;
    private string lastJson = "";
    private string lastRoom = "\0";
    private long startUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public void Tick(bool enabled, bool showRoomCode, bool showMods, string mods)
    {
        if (!enabled)
        {
            if (rpc != null && lastJson.Length > 0)
            {
                rpc.SetActivity(null, true);
                lastJson = "";
            }
            return;
        }

        if (rpc == null) rpc = new DiscordRpc(ClientId);

        JObject activity = Build(showRoomCode, showMods, mods);
        string json = activity.ToString(Formatting.None);
        if (json == lastJson) return;

        lastJson = json;
        rpc.SetActivity(activity);
    }

    public void Dispose()
    {
        rpc?.Dispose();
        rpc = null;
    }

    private static string Summarize(string mods)
    {
        string[] parts = mods.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length <= 3) return string.Join(", ", parts);
        return string.Join(", ", parts, 0, 3) + " +" + (parts.Length - 3);
    }

    private JObject Build(bool showRoomCode, bool showMods, string mods)
    {
        var room = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        string roomName = room != null ? room.Name : "";

        if (roomName != lastRoom)
        {
            lastRoom = roomName;
            startUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        JObject activity = new JObject();
        string details;

        if (room != null)
        {
            string kind = room.IsVisible ? "public" : "private";
            details = showRoomCode ? "In lobby " + roomName : "In a " + kind + " lobby";

            int count = room.PlayerCount;
            int max = Math.Max(room.MaxPlayers, count);
            if (count > 0)
            {
                activity["party"] = new JObject
                {
                    ["id"] = "wi-" + roomName.GetHashCode().ToString("x"),
                    ["size"] = new JArray(count, max)
                };
            }
        }
        else
        {
            details = "Not in a lobby";
        }

        activity["details"] = details;
        activity["state"] = showMods && mods.Length > 0 ? Summarize(mods) : "made by dj";
        activity["timestamps"] = new JObject { ["start"] = startUnix };
        activity["assets"] = new JObject
        {
            ["large_image"] = LargeImageKey,
            ["large_text"] = WiInfo.Name + " v" + WiInfo.Version + " - made by dj"
        };
        return activity;
    }
}
