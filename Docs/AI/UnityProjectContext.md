# BalloonDogComeBack2

Unity 6000.5.5f1 builds Boot then Game. The project uses URP, Input System, uGUI and TextMeshPro. Runtime scripts compile in Assembly-CSharp. Unity Services handles authentication, cloud saves and leaderboards. Unity Test Framework is installed. The Coplay Unity MCP package is listed in the manifest, but no Unity connector was exposed during verification.

## Localization

BalloonDogLanguage stores the selected code in PlayerPrefs and preprocesses TMP labels. Keep Codes, Names and each Labels row aligned in en, tr, es, de, ru order. Check Lb in the leaderboard and starter pack and Local in BalloonDogOnline for additional strings. Keep nickname inputs independent of translation.

BalloonDogTitanFont loads Tundra One for legacy text and a dynamic TMP atlas. The Latin design comes from Titan One and its OFL is in Assets/Resources/Fonts/TitanOne. LocalizedUI holds the cards and button sprites. Tap-ru uses a blank face with a live caption from MainMenuController.

Test in Play Mode via Settings and Language. Switch languages twice, reopen the shop, check mission counts and restart to verify persistence. The cloud connection overlay can block navigation while offline. The authored edit-time menu is a separate preview.
