using System;
using System.Collections.Generic;
using UnityEngine;

// Only game progress travels with the player. Device options and SDK credentials stay local.
[Serializable]
internal sealed class BalloonDogProfile
{
    public int version;
    public List<string> keys;
    public List<int> numbers;
    public List<string> strings;

    private static readonly string[] TextKeys = {
        "BalloonDog.Skin.Equipped", BalloonDogMissions.SaveKey, "BalloonDog.StarterPack.ExpiresUtc",
        "BalloonDog.Rank.Alias", "BalloonDog.Rank.Global", "BalloonDog.Rank.Weekly"
    };
    private static IEnumerable<string> NumberKeys()
    {
        yield return "BalloonDog.Economy.Initialized";
        yield return "BalloonDog.Coins";
        yield return "BalloonDog.Gems";
        yield return "BalloonDog.Coins.Scale10.v1";
        yield return "BalloonDog.Skins.CaseEconomy.v1";
        yield return "BalloonDog.Cases.Opened.v1";
        yield return "BalloonDog.Cases.LegendaryMisses.v1";
        yield return GameManager.BestScorePreferenceKey;
        yield return "BalloonDog.BestScore.EndlessEconomy.v1";
        yield return BalloonDogEndlessRunner.TutorialKey;
        yield return "BalloonDog.Campaign.SelectedLevel";
        yield return "BalloonDog.Campaign.UnlockedLevel";
        yield return "BalloonDog.Campaign.CompletedLevel";
        foreach (var skin in BalloonDogEconomy.Skins) yield return "BalloonDog.Skin.Owned." + skin.Id;
    }

    internal static string Capture()
    {
        var profile = new BalloonDogProfile { version = 1, keys = new(), numbers = new(), strings = new() };
        foreach (string key in NumberKeys())
        {
            if (!PlayerPrefs.HasKey(key)) continue;
            profile.keys.Add(key);
            profile.numbers.Add(PlayerPrefs.GetInt(key));
        }
        foreach (string key in TextKeys) profile.strings.Add(PlayerPrefs.GetString(key, ""));
        return JsonUtility.ToJson(profile);
    }

    internal static BalloonDogProfile Decode(string json)
    {
        var p = JsonUtility.FromJson<BalloonDogProfile>(json);
        if (p == null || p.version != 1 || p.keys == null || p.numbers == null ||
            p.strings == null || p.keys.Count != p.numbers.Count || p.strings.Count != TextKeys.Length ||
            !p.keys.Contains("BalloonDog.Economy.Initialized") || !p.keys.Contains("BalloonDog.Coins") ||
            !p.keys.Contains("BalloonDog.Gems") || new HashSet<string>(p.keys).Count != p.keys.Count)
            throw new FormatException("Invalid progress data");
        return p;
    }

    internal void Restore()
    {
        // Never accept arbitrary preference keys from a remote payload.
        foreach (string key in NumberKeys())
        {
            int index = keys.IndexOf(key);
            if (index < 0) PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetInt(key, numbers[index]);
        }
        for (int i = 0; i < TextKeys.Length; i++)
        {
            if (string.IsNullOrEmpty(strings[i])) PlayerPrefs.DeleteKey(TextKeys[i]);
            else PlayerPrefs.SetString(TextKeys[i], strings[i]);
        }
        BalloonDogMissions.ResetRuntime();
    }
}
