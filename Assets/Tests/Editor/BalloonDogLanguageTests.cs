using System;
using System.Reflection;
using NUnit.Framework;

public sealed class BalloonDogLanguageTests
{
    private static int Resolve(string saved, Func<string> languages, string region = "TR")
    {
        var type = Type.GetType("BalloonDogLanguage, Assembly-CSharp", true);
        var method = type.GetMethod("ResolveLanguage", BindingFlags.NonPublic | BindingFlags.Static);
        return (int)method.Invoke(null, new object[] { saved, languages, new Func<string>(() => region) });
    }

    [TestCase("tr-TR,en-US", 1)]
    [TestCase("fr-FR,es-419,de-DE", 2)]
    [TestCase("fr,DE_at,es", 3)]
    [TestCase("kk-KZ,ru-RU", 4)]
    [TestCase("en-GB,tr", 0)]
    [TestCase("bg-BG,tr-TR", 0)]
    [TestCase("bg,tr,de", 3)]
    [TestCase("bg,fr,tr,ru", 4)]
    [TestCase("fr,tr-TR", 1)]
    [TestCase("ja,zh-Hant", 0)]
    [TestCase("", 0)]
    [TestCase(null, 0)]
    public void FirstLaunchUsesSupportedPreferences(string languages, int expected)
    {
        Assert.That(Resolve("", () => languages), Is.EqualTo(expected));
    }

    [TestCase("tr", 1)]
    [TestCase("en", 0)]
    [TestCase("ru", 4)]
    public void SavedChoiceSkipsDeviceLookup(string saved, int expected)
    {
        Assert.That(Resolve(saved, () => throw new InvalidOperationException()), Is.EqualTo(expected));
    }

    [Test]
    public void InvalidSavedChoiceUsesPhoneOrder()
    {
        Assert.That(Resolve("unknown", () => "fr,es"), Is.EqualTo(2));
    }

    [TestCase("TR", "tr-TR,de", 1)]
    [TestCase("az", "az-AZ,tr,ru", 1)]
    [TestCase("CY", "el-CY,tr-TR,en", 1)]
    [TestCase("CY", "el-CY,de", 3)]
    [TestCase("CY", "en,tr", 0)]
    [TestCase("DE", "tr-TR,de-DE", 3)]
    [TestCase("US", "tr,es", 2)]
    [TestCase("BG", "tr,ru", 4)]
    [TestCase("GB", "tr", 0)]
    [TestCase("", "tr", 0)]
    [TestCase(null, "tr,ru", 4)]
    [TestCase("TR", "bg,tr,de", 3)]
    [TestCase("AZ", "az,ru,tr", 4)]
    public void RegionOnlyFiltersAutomaticTurkish(string region, string languages, int expected)
    {
        Assert.That(Resolve("", () => languages, region), Is.EqualTo(expected));
    }

    [Test]
    public void ManualTurkishRemainsAvailableOutsideAutomaticRegions()
    {
        Assert.That(Resolve("tr", () => "en", "US"), Is.EqualTo(1));
    }
}
