using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using WInjecting.Libraries;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal sealed class Updater
{
    [Serializable]
    internal class Release
    {
        public string tag_name = "";
        public string html_url = "";
    }

    [Serializable]
    internal class NewsItem
    {
        public string gid = "";
        public string title = "";
        public string url = "";
    }

    [Serializable]
    internal class AppNews
    {
        public NewsItem[] newsitems = Array.Empty<NewsItem>();
    }

    [Serializable]
    internal class NewsRoot
    {
        public AppNews appnews = new AppNews();
    }

    public bool Busy { get; private set; }
    public bool Available { get; private set; }
    public bool GameChanged { get; private set; }
    public bool MenuCheckFailed { get; private set; }
    public string LatestTag { get; private set; } = "";
    public string ReleaseUrl { get; private set; } = "";
    public string ReleasePage => ReleaseUrl.Length > 0 ? ReleaseUrl : "https://github.com/" + WiInfo.Repo + "/releases";
    public string MenuStatus { get; private set; } = "not checked";
    public string GameStatus { get; private set; } = "";
    public string NewsTitle { get; private set; } = "";
    public string NewsUrl { get; private set; } = "";

    private static string GameVersion => string.IsNullOrEmpty(Application.version) ? "unknown" : Application.version;

    public IEnumerator Startup()
    {
        CheckGameVersion();
        if (Cfg.UpdateCheck.Value) yield return CheckMenu();
        if (Cfg.GameNews.Value) yield return CheckNews();
    }

    public IEnumerator CheckAll()
    {
        CheckGameVersion();
        yield return CheckMenu();
        yield return CheckNews();
    }

    private void CheckGameVersion()
    {
        string cur = GameVersion;
        string last = Cfg.LastGameVersion.Value;
        if (last.Length == 0)
        {
            Cfg.LastGameVersion.Value = cur;
            Cfg.Save();
            GameStatus = cur;
        }
        else if (last != cur)
        {
            GameChanged = true;
            GameStatus = cur + " (was " + last + ")";
            Cfg.LastGameVersion.Value = cur;
            Cfg.Save();
            OnScreenNotify.SendIT("gorilla tag updated to " + cur + ", if a mod breaks look for a menu update");
        }
        else
        {
            GameStatus = cur;
        }
    }

    private IEnumerator CheckMenu()
    {
        Busy = true;
        MenuCheckFailed = false;
        MenuStatus = "checking";
        string url = "https://api.github.com/repos/" + WiInfo.Repo + "/releases/latest";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            req.SetRequestHeader("User-Agent", "w-injecting/" + WiInfo.Version);
            req.SetRequestHeader("Accept", "application/vnd.github+json");
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                MenuStatus = req.responseCode == 404 ? "no releases yet" : "check failed";
                MenuCheckFailed = req.responseCode != 404;
            }
            else
            {
                Release? r = JsonUtility.FromJson<Release>(req.downloadHandler.text);
                if (r == null || string.IsNullOrEmpty(r.tag_name))
                {
                    MenuStatus = "check failed";
                    MenuCheckFailed = true;
                }
                else
                {
                    bool wasAvailable = Available;
                    LatestTag = r.tag_name;
                    ReleaseUrl = r.html_url;
                    Available = IsNewer(r.tag_name, WiInfo.Version);
                    MenuStatus = Available ? "update " + r.tag_name : "up to date";
                    if (Available && !wasAvailable) OnScreenNotify.SendIT("new menu version " + r.tag_name + " is out, get it from github", 10f);
                }
            }
        }
        Busy = false;
    }

    private IEnumerator CheckNews()
    {
        Busy = true;
        string url = "https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=" + WiInfo.SteamApp
            + "&count=3&maxlength=1&feeds=steam_community_announcements&format=json";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            req.SetRequestHeader("User-Agent", "w-injecting/" + WiInfo.Version);
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                NewsRoot? root = JsonUtility.FromJson<NewsRoot>(req.downloadHandler.text);
                NewsItem[]? items = root?.appnews?.newsitems;
                if (items != null && items.Length > 0)
                {
                    NewsItem top = items[0];
                    NewsTitle = top.title;
                    NewsUrl = top.url;
                    string last = Cfg.LastNewsId.Value;
                    if (last != top.gid)
                    {
                        Cfg.LastNewsId.Value = top.gid;
                        Cfg.Save();
                        if (last.Length > 0) OnScreenNotify.SendIT("new gorilla tag post: " + top.title);
                    }
                }
            }
        }
        Busy = false;
    }

    private static bool IsNewer(string tag, string current) =>
        TryParse(tag, out Version a) && TryParse(current, out Version b) && a > b;

    private static bool TryParse(string raw, out Version v)
    {
        string s = raw.Trim().TrimStart('v', 'V');
        int end = 0;
        while (end < s.Length && (char.IsDigit(s[end]) || s[end] == '.')) end++;
        s = s.Substring(0, end).Trim('.');
        if (s.Length == 0)
        {
            v = new Version(0, 0);
            return false;
        }
        if (s.IndexOf('.') < 0) s += ".0";
        return Version.TryParse(s, out v);
    }
}
