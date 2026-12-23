using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class BalloonDogLanguage : ITextPreprocessor
{
    private const string Key = "BalloonDog.Language";
    private static readonly string[] Codes = { "en", "tr", "es", "de", "ru" };
    public static readonly string[] Names =
    {
        "English", "Türkçe", "Español", "Deutsch", "Русский"
    };

    public static BalloonDogLanguage Instance { get; } = new BalloonDogLanguage();
    public int Current { get; private set; }
    public string CurrentCode => Codes[Current];

    public Sprite LoadArtwork(string name) =>
        Current == 0 ? null : Resources.Load<Sprite>("LocalizedUI/" + name + "-" + CurrentCode);

    private BalloonDogLanguage()
    {
        string saved = PlayerPrefs.GetString(Key, string.Empty);
        Current = ResolveLanguage(saved, ReadDeviceLanguages, ReadRegion);
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        // Remember the initial choice even when the first launch is offline.
        if (saved != CurrentCode) Select(Current);
#endif
    }

    private static int ResolveLanguage(string saved, System.Func<string> readLanguages, System.Func<string> readRegion)
    {
        int selected = System.Array.IndexOf(Codes, saved);
        if (selected >= 0) return selected;

        bool first = true, skipTurkish = false;
        bool? allowedRegion = null;
        foreach (string tag in (readLanguages() ?? string.Empty).Split(','))
        {
            string code = tag.Trim().Split('-', '_')[0].ToLowerInvariant();
            if (code.Length == 0) continue;
            if (first) skipTurkish = code == "bg";
            first = false;
            if (code == "tr")
            {
                if (skipTurkish) continue;
                // Only inspect the region when Turkish is actually a candidate.
                // CY covers the island. This branch already requires a Turkish preference.
                allowedRegion ??= (readRegion() ?? string.Empty).ToUpperInvariant() is "TR" or "AZ" or "CY";
                if (!allowedRegion.Value) continue;
            }
            int index = System.Array.IndexOf(Codes, code);
            if (index >= 0) return index;
        }
        return 0;
    }

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern string BalloonDogPreferredLanguages();
#endif


#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern string BalloonDogRegionCode();
#endif

    private static string ReadRegion()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var phone = activity?.Call<AndroidJavaObject>("getSystemService", "phone");
            string network = phone?.Call<string>("getNetworkCountryIso");
            if (!string.IsNullOrEmpty(network)) return network;
        }
        catch (AndroidJavaException) { /* Wi-Fi tablets may lack telephony. */ }
        try
        {
            using var resources = new AndroidJavaClass("android.content.res.Resources");
            using var system = resources.CallStatic<AndroidJavaObject>("getSystem");
            using var config = system.Call<AndroidJavaObject>("getConfiguration");
            using var locales = config.Call<AndroidJavaObject>("getLocales");
            using var primary = locales.Call<AndroidJavaObject>("get", 0);
            return primary?.Call<string>("getCountry");
        }
        catch (AndroidJavaException) { return string.Empty; }
#elif UNITY_IOS && !UNITY_EDITOR
        return BalloonDogRegionCode();
#else
        return System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName;
#endif
    }

    private static string ReadDeviceLanguages()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            // System resources preserve the phone order independently of app translations.
            using var resourcesClass = new AndroidJavaClass("android.content.res.Resources");
            using var system = resourcesClass.CallStatic<AndroidJavaObject>("getSystem");
            using var configuration = system.Call<AndroidJavaObject>("getConfiguration");
            using var locales = configuration.Call<AndroidJavaObject>("getLocales");
            return locales.Call<string>("toLanguageTags");
        }
        catch (AndroidJavaException e)
        {
            Debug.LogWarning("Language preferences unavailable: " + e.Message);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        return BalloonDogPreferredLanguages();
#endif
#if !UNITY_IOS || UNITY_EDITOR
        return string.Empty;
#endif
    }

    public void Select(int index)
    {
        if ((uint)index >= Codes.Length) return;
        Current = index;
        PlayerPrefs.SetString(Key, Codes[index]);
        PlayerPrefs.Save();
    }

    // Columns follow Codes. Keep the original text for game logic and layout refreshes.
    private static readonly Dictionary<string, string[]> Labels = new Dictionary<string, string[]>
    {
        ["LANGUAGE"] = new[] { "LANGUAGE", "DİL", "IDIOMA", "SPRACHE", "ЯЗЫК" },
        ["SETTINGS"] = new[] { "SETTINGS", "AYARLAR", "AJUSTES", "EINSTELLUNGEN", "НАСТРОЙКИ" },
        ["MUSIC"] = new[] { "MUSIC", "MÜZİK", "MÚSICA", "MUSIK", "МУЗЫКА" },
        ["SFX"] = new[] { "SFX", "EFEKT", "EFECTOS", "EFFEKTE", "ЗВУКИ" },
        ["VIBRATION"] = new[] { "VIBRATION", "TİTREŞİM", "VIBRACIÓN", "VIBRATION", "ВИБРАЦИЯ" },
        ["ON"] = new[] { "ON", "AÇIK", "SÍ", "AN", "ВКЛ" },
        ["OFF"] = new[] { "OFF", "KAPALI", "NO", "AUS", "ВЫКЛ" },
        ["SAVE DATA"] = new[] { "SAVE DATA", "KAYIT VERİSİ", "DATOS GUARDADOS", "SPIELSTAND", "СОХРАНЕНИЕ" },
        ["DEVICE + CLOUD"] = new[] { "DEVICE + CLOUD", "CİHAZ + BULUT", "DISPOSITIVO + NUBE", "GERÄT + CLOUD", "УСТРОЙСТВО + ОБЛАКО" },
        ["PRIVACY NOTICE"] = new[] { "PRIVACY NOTICE", "GİZLİLİK BİLDİRİMİ", "AVISO DE PRIVACIDAD", "DATENSCHUTZ", "КОНФИДЕНЦИАЛЬНОСТЬ" },
        ["DONE"] = new[] { "DONE", "TAMAM", "LISTO", "FERTIG", "ГОТОВО" },
        ["BACK"] = new[] { "BACK", "GERİ", "VOLVER", "ZURÜCK", "НАЗАД" },
        ["PAUSED"] = new[] { "PAUSED", "DURAKLATILDI", "PAUSA", "PAUSE", "ПАУЗА" },
        ["RESUME"] = new[] { "RESUME", "DEVAM ET", "REANUDAR", "WEITER", "ПРОДОЛЖИТЬ" },
        ["RESTART"] = new[] { "RESTART", "YENİDEN BAŞLA", "REINICIAR", "NEUSTART", "ЗАНОВО" },
        ["MAIN MENU"] = new[] { "MAIN MENU", "ANA MENÜ", "MENÚ PRINCIPAL", "HAUPTMENÜ", "ГЛАВНОЕ МЕНЮ" },
        ["SCORE"] = new[] { "SCORE", "PUAN", "PUNTOS", "PUNKTE", "СЧЁТ" },
        ["BEST"] = new[] { "BEST", "REKOR", "RÉCORD", "REKORD", "РЕКОРД" },
        ["TOKENS"] = new[] { "TOKENS", "ALTIN", "FICHAS", "MARKEN", "ЖЕТОНЫ" },
        ["PLAY"] = new[] { "PLAY", "OYNA", "JUGAR", "SPIELEN", "ИГРАТЬ" },
        ["PLAY AGAIN"] = new[] { "PLAY AGAIN", "TEKRAR OYNA", "OTRA VEZ", "NOCH MAL", "ЕЩЁ РАЗ" },
        ["GAME OVER"] = new[] { "GAME OVER", "OYUN BİTTİ", "FIN DE PARTIDA", "SPIEL VORBEI", "КОНЕЦ ИГРЫ" },
        ["CONTINUE"] = new[] { "CONTINUE", "DEVAM", "CONTINUAR", "WEITER", "ПРОДОЛЖИТЬ" },
        ["NO, THANKS"] = new[] { "NO, THANKS", "HAYIR, SAĞ OL", "NO, GRACIAS", "NEIN, DANKE", "НЕТ, СПАСИБО" },
        ["PRIVACY"] = new[] { "PRIVACY", "GİZLİLİK", "PRIVACIDAD", "DATENSCHUTZ", "ПРИВАТНОСТЬ" },
        ["GOT IT"] = new[] { "GOT IT", "ANLADIM", "ENTENDIDO", "VERSTANDEN", "ПОНЯТНО" },
        ["MISSIONS"] = new[] { "MISSIONS", "GÖREVLER", "MISIONES", "MISSIONEN", "ЗАДАНИЯ" },
        ["DAILY"] = new[] { "DAILY", "GÜNLÜK", "DIARIAS", "TÄGLICH", "НА ДЕНЬ" },
        ["COLLECTION"] = new[] { "COLLECTION", "KOLEKSİYON", "COLECCIÓN", "SAMMLUNG", "КОЛЛЕКЦИЯ" },
        ["YOUR COLLECTION"] = new[] { "YOUR COLLECTION", "KOLEKSİYONUN", "TU COLECCIÓN", "DEINE SAMMLUNG", "ТВОЯ КОЛЛЕКЦИЯ" },
        ["MARKET"] = new[] { "MARKET", "MARKET", "TIENDA", "SHOP", "МАГАЗИН" },
        ["HOME"] = new[] { "HOME", "ANA MENÜ", "INICIO", "START", "МЕНЮ" },
        ["SKINS"] = new[] { "SKINS", "KOSTÜMLER", "ASPECTOS", "SKINS", "СКИНЫ" },
        ["EXTRAS"] = new[] { "EXTRAS", "EKSTRALAR", "EXTRAS", "EXTRAS", "ПРОЧЕЕ" },
        ["COINS"] = new[] { "COINS", "ALTIN", "MONEDAS", "MÜNZEN", "МОНЕТЫ" },
        ["GEMS"] = new[] { "GEMS", "ELMAS", "GEMAS", "JUWELEN", "КРИСТАЛЛЫ" },
        ["NO ADS"] = new[] { "NO ADS", "REKLAMSIZ", "SIN ANUNCIOS", "WERBEFREI", "БЕЗ РЕКЛАМЫ" },
        ["WATCH AD"] = new[] { "WATCH AD", "REKLAM İZLE", "VER ANUNCIO", "WERBUNG ANSEHEN", "СМОТРЕТЬ РЕКЛАМУ" },
        ["EQUIP"] = new[] { "EQUIP", "KULLAN", "EQUIPAR", "ANLEGEN", "ВЫБРАТЬ" },
        ["EQUIPPED"] = new[] { "EQUIPPED", "SEÇİLİ", "EQUIPADO", "ANGELEGT", "ВЫБРАН" },
        ["OWNED"] = new[] { "OWNED", "SENDE", "EN PROPIEDAD", "IM BESITZ", "ЕСТЬ" },
        ["LOCKED"] = new[] { "LOCKED", "KİLİTLİ", "BLOQUEADO", "GESPERRT", "ЗАБЛОКИРОВАН" },
        ["AIR"] = new[] { "AIR", "HAVA", "AIRE", "LUFT", "ВОЗДУХ" },
        ["CURRENT LOOK"] = new[] { "CURRENT LOOK", "AKTİF KOSTÜM", "ASPECTO ACTUAL", "AKTUELLER LOOK", "ТВОЙ ОБРАЗ" },
        ["COMMON"] = new[] { "COMMON", "YAYGIN", "COMÚN", "GEWÖHNLICH", "ОБЫЧНЫЙ" },
        ["UNCOMMON"] = new[] { "UNCOMMON", "SIRA DIŞI", "POCO COMÚN", "UNGEWÖHNLICH", "НЕОБЫЧНЫЙ" },
        ["RARE"] = new[] { "RARE", "NADİR", "RARO", "SELTEN", "РЕДКИЙ" },
        ["EPIC"] = new[] { "EPIC", "DESTANSI", "ÉPICO", "EPISCH", "ЭПИЧЕСКИЙ" },
        ["LEGENDARY"] = new[] { "LEGENDARY", "EFSANEVİ", "LEGENDARIO", "LEGENDÄR", "ЛЕГЕНДАРНЫЙ" },
        ["CLASSIC"] = new[] { "CLASSIC", "KLASİK", "CLÁSICO", "KLASSIK", "КЛАССИКА" },
        ["CARAMEL"] = new[] { "CARAMEL", "KARAMEL", "CARAMELO", "KARAMELL", "КАРАМЕЛЬ" },
        ["RAINBOW"] = new[] { "RAINBOW", "GÖKKUŞAĞI", "ARCOÍRIS", "REGENBOGEN", "РАДУГА" },
        ["WATERMELON"] = new[] { "WATERMELON", "KARPUZ", "SANDÍA", "WASSERMELONE", "АРБУЗ" },
        ["BAKER"] = new[] { "BAKER", "FIRINCI", "PANADERO", "BÄCKER", "ПЕКАРЬ" },
        ["FROST TRIM"] = new[] { "FROST TRIM", "BUZ DESENİ", "BORDE HELADO", "EISRAND", "ИНЕЙ" },
        ["OCEAN PEARL"] = new[] { "OCEAN PEARL", "OKYANUS İNCİSİ", "PERLA MARINA", "MEERESPERLE", "ЖЕМЧУЖИНА ОКЕАНА" },
        ["SAILOR"] = new[] { "SAILOR", "DENİZCİ", "MARINERO", "MATROSE", "МАТРОС" },
        ["CONSTRUCTION WORKER"] = new[] { "CONSTRUCTION WORKER", "İNŞAAT İŞÇİSİ", "ALBAÑIL", "BAUARBEITER", "СТРОИТЕЛЬ" },
        ["GARDENER"] = new[] { "GARDENER", "BAHÇIVAN", "JARDINERO", "GÄRTNER", "САДОВНИК" },
        ["EMBER STRIPE"] = new[] { "EMBER STRIPE", "KOR ÇİZGİSİ", "RAYA DE BRASA", "GLUTSTREIFEN", "ОГНЕННАЯ ПОЛОСА" },
        ["FIREFIGHTER"] = new[] { "FIREFIGHTER", "İTFAİYECİ", "BOMBERO", "FEUERWEHRMANN", "ПОЖАРНЫЙ" },
        ["SAKURA BLOOM DOG"] = new[] { "SAKURA BLOOM DOG", "SAKURA KÖPEĞİ", "PERRO SAKURA", "SAKURA-HUND", "ПЁС САКУРА" },
        ["MIDNIGHT STARS"] = new[] { "MIDNIGHT STARS", "GECE YILDIZLARI", "ESTRELLAS NOCTURNAS", "NACHTSTERNE", "ПОЛНОЧНЫЕ ЗВЁЗДЫ" },
        ["POSTAL CARRIER"] = new[] { "POSTAL CARRIER", "POSTACI", "CARTERO", "POSTBOTE", "ПОЧТАЛЬОН" },
        ["RAINY DAY"] = new[] { "RAINY DAY", "YAĞMURLU GÜN", "DÍA DE LLUVIA", "REGENTAG", "ДОЖДЛИВЫЙ ДЕНЬ" },
        ["CLOWN"] = new[] { "CLOWN", "PALYAÇO", "PAYASO", "CLOWN", "КЛОУН" },
        ["DINO"] = new[] { "DINO", "DİNOZOR", "DINO", "DINO", "ДИНО" },
        ["HONEY"] = new[] { "HONEY", "BAL", "MIEL", "HONIG", "МЁД" },
        ["PIRATE"] = new[] { "PIRATE", "KORSAN", "PIRATA", "PIRAT", "ПИРАТ" },
        ["SMALL EMERALD"] = new[] { "SMALL EMERALD", "MİNİK ZÜMRÜT", "ESMERALDA MINI", "KLEINER SMARAGD", "МАЛЫЙ ИЗУМРУД" },
        ["SMALL STORM"] = new[] { "SMALL STORM", "MİNİK FIRTINA", "MINITORMENTA", "KLEINER STURM", "МАЛЫЙ ШТОРМ" },
        ["WORKER"] = new[] { "WORKER", "İŞÇİ", "OBRERO", "ARBEITER", "РАБОЧИЙ" },
        ["PEARL DOG"] = new[] { "PEARL DOG", "İNCİ KÖPEĞİ", "PERRO PERLA", "PERLENHUND", "ЖЕМЧУЖНЫЙ ПЁС" },
        ["CYBER"] = new[] { "CYBER", "SİBER", "CÍBER", "CYBER", "КИБЕРПЁС" },
        ["DEVIL"] = new[] { "DEVIL", "ŞEYTAN", "DIABLO", "TEUFEL", "ЧЕРТЁНОК" },
        ["OBSIDIAN PHOENIX"] = new[] { "OBSIDIAN PHOENIX", "OBSİDYEN ANKA", "FÉNIX DE OBSIDIANA", "OBSIDIANPHÖNIX", "ОБСИДИАНОВЫЙ ФЕНИКС" },
        ["EMERALD DOG"] = new[] { "EMERALD DOG", "ZÜMRÜT KÖPEĞİ", "PERRO ESMERALDA", "SMARAGDHUND", "ИЗУМРУДНЫЙ ПЁС" },
        ["STORM DOG"] = new[] { "STORM DOG", "FIRTINA KÖPEĞİ", "PERRO TORMENTA", "STURMHUND", "ПЁС БУРИ" },
        ["CELESTIAL DOG"] = new[] { "CELESTIAL DOG", "GÖK KÖPEĞİ", "PERRO CELESTIAL", "HIMMELSHUND", "НЕБЕСНЫЙ ПЁС" },
        ["CANDY"] = new[] { "CANDY", "ŞEKER", "DULCE", "BONBON", "КОНФЕТА" },
        ["ICE CRYSTAL"] = new[] { "ICE CRYSTAL", "BUZ KRİSTALİ", "CRISTAL DE HIELO", "EISKRISTALL", "ЛЕДЯНОЙ КРИСТАЛЛ" },
        ["CLAIM"] = new[] { "CLAIM", "AL", "COBRAR", "ABHOLEN", "ЗАБРАТЬ" },
        ["CLAIMED"] = new[] { "CLAIMED", "ALINDI", "COBRADO", "ABGEHOLT", "ПОЛУЧЕНО" },
        ["IN PROGRESS"] = new[] { "IN PROGRESS", "SÜRÜYOR", "EN CURSO", "LÄUFT", "В ПРОЦЕССЕ" },
        ["COMPLETED"] = new[] { "COMPLETED", "TAMAMLANDI", "COMPLETADO", "ERLEDIGT", "ВЫПОЛНЕНО" },
        ["STAGE {0}"] = new[] { "STAGE {0}", "AŞAMA {0}", "ETAPA {0}", "STUFE {0}", "ЭТАП {0}" },
        ["Complete all 3"] = new[] { "Complete all 3", "Üçünü de tamamla", "Completa las 3", "Schließe alle 3 ab", "Выполни все 3 задания" },
        ["Permanent progress"] = new[] { "Permanent progress", "Kalıcı ilerleme", "Progreso permanente", "Dauerhafter Fortschritt", "Прогресс сохраняется" },
        ["Resets in {0}"] = new[] { "Resets in {0}", "{0} sonra yenilenir", "Se reinicia en {0}", "Zurücksetzung in {0}", "Обновление через {0}" },
        ["Stage 5 reward: {0} gems\nSwipe up for more missions"] = new[] { "Stage 5 reward: {0} gems\nSwipe up for more missions", "5. aşama ödülü: {0} elmas\nDiğer görevler için yukarı kaydır", "Etapa 5: {0} gemas de recompensa\nDesliza hacia arriba para ver más misiones", "Stufe 5: {0} Juwelen als Belohnung\nFür mehr Missionen nach oben wischen", "Награда за этап 5 — {0} кристаллов\nСмахни вверх, чтобы увидеть другие задания" },
        ["Play {0} runs"] = new[] { "Play {0} runs", "{0} kez koş", "Juega {0} partidas", "Starte {0} Läufe", "Начни забеги ({0})" },
        ["Collect {0} coins"] = new[] { "Collect {0} coins", "{0} altın topla", "Recoge {0} monedas", "Sammle {0} Münzen", "Собери монеты ({0})" },
        ["Collect {0} coins in one run"] = new[] { "Collect {0} coins in one run", "Tek koşuda {0} altın topla", "Recoge {0} monedas en una carrera", "Sammle {0} Münzen in einem Lauf", "Собери монеты за один забег ({0})" },
        ["Survive {0} seconds in one run"] = new[] { "Survive {0} seconds in one run", "Tek koşuda {0} saniye dayan", "Aguanta {0} s en una carrera", "Halte in einem Lauf {0} Sek. durch", "Продержись {0} сек. за один забег" },
        ["Survive {0} seconds in total"] = new[] { "Survive {0} seconds in total", "Toplam {0} saniye dayan", "Aguanta {0} s en total", "Halte insgesamt {0} Sek. durch", "Продержись в сумме {0} сек." },
        ["Collect {0} air balloons"] = new[] { "Collect {0} air balloons", "{0} hava balonu topla", "Recoge {0} globos", "Sammle {0} Luftballons", "Собери воздушные шары ({0})" },
        ["Collect {0} air balloons in one run"] = new[] { "Collect {0} air balloons in one run", "Tek koşuda {0} hava balonu topla", "Recoge {0} globos en una carrera", "Sammle {0} Luftballons in einem Lauf", "Собери шары за один забег ({0})" },
        ["Run with {0} different skins"] = new[] { "Run with {0} different skins", "{0} farklı kostümle koş", "Corre con {0} aspectos distintos", "Laufe mit {0} verschiedenen Skins", "Используй разные скины ({0})" },
        ["Open {0} case"] = new[] { "Open {0} case", "{0} kutu aç", "Abre {0} caja", "Öffne {0} Kiste", "Открой кейс ({0})" },
        ["Collect {0} coins in total"] = new[] { "Collect {0} coins in total", "Toplam {0} altın topla", "Recoge {0} monedas en total", "Sammle insgesamt {0} Münzen", "Собери монеты за всё время ({0})" },
        ["Survive {0} minutes in total"] = new[] { "Survive {0} minutes in total", "Toplam {0} dakika dayan", "Aguanta {0} min en total", "Halte insgesamt {0} Min. durch", "Продержись в сумме {0} мин." },
        ["Own {0} different skins"] = new[] { "Own {0} different skins", "{0} farklı kostüm edin", "Consigue {0} aspectos distintos", "Besitze {0} verschiedene Skins", "Собери разные скины ({0})" },
        ["Open {0} cases"] = new[] { "Open {0} cases", "{0} kutu aç", "Abre {0} cajas", "Öffne {0} Kisten", "Открой кейсы ({0})" },
        ["Complete {0} daily missions"] = new[] { "Complete {0} daily missions", "{0} günlük görev tamamla", "Completa {0} misiones diarias", "Erfülle {0} Tagesmissionen", "Выполни ежедневные задания ({0})" },
        ["Complete all daily missions on {0} days"] = new[] { "Complete all daily missions on {0} days", "{0} farklı günde tüm günlük görevleri tamamla", "Completa todas las misiones diarias en {0} días distintos", "Schließe an {0} Tagen alle Tagesmissionen ab", "Выполни все задания дня (дней: {0})" },
        ["Survive at least 120 seconds in {0} runs"] = new[] { "Survive at least 120 seconds in {0} runs", "{0} farklı koşuda en az 120 saniye dayan", "Aguanta al menos 120 s en {0} carreras", "Halte in {0} Läufen je mindestens 120 Sek. durch", "Продержись не менее 120 сек. в каждом забеге ({0})" },
        ["OPEN CASE"] = new[] { "OPEN CASE", "KUTU AÇ", "ABRIR CAJA", "KISTE ÖFFNEN", "ОТКРЫТЬ КЕЙС" },
        ["COLLECTION COMPLETE"] = new[] { "COLLECTION COMPLETE", "KOLEKSİYON TAMAMLANDI", "COLECCIÓN COMPLETA", "SAMMLUNG KOMPLETT", "КОЛЛЕКЦИЯ СОБРАНА" },
        ["NEED {0} COINS"] = new[] { "NEED {0} COINS", "{0} ALTIN GEREKLİ", "NECESITAS {0} MONEDAS", "{0} MÜNZEN BENÖTIGT", "НУЖНО {0} МОНЕТ" },
        ["NEW SKIN!"] = new[] { "NEW SKIN!", "YENİ KOSTÜM!", "¡NUEVO ASPECTO!", "NEUER SKIN!", "НОВЫЙ СКИН!" },
        ["LOOK WHO YOU UNLOCKED!"] = new[] { "LOOK WHO YOU UNLOCKED!", "BAK KİM GELDİ!", "¡MIRA A QUIÉN DESBLOQUEASTE!", "SCHAU, WEN DU FREIGESCHALTET HAST!", "ВОТ КОГО ТЫ ОТКРЫЛ!" },
        ["UNLOCKED + EQUIPPED"] = new[] { "UNLOCKED + EQUIPPED", "AÇILDI VE SEÇİLDİ", "DESBLOQUEADO Y EQUIPADO", "FREIGESCHALTET UND ANGELEGT", "ОТКРЫТ И ВЫБРАН" },
        ["UNLOCK A NEW LOOK!"] = new[] { "UNLOCK A NEW LOOK!", "YENİ BİR KOSTÜM AÇ!", "¡DESBLOQUEA UN ASPECTO!", "SCHALTE EINEN SKIN FREI!", "ОТКРОЙ НОВЫЙ ОБРАЗ!" },
        ["OPENING..."] = new[] { "OPENING...", "AÇILIYOR...", "ABRIENDO...", "WIRD GEÖFFNET...", "ОТКРЫВАЕМ..." },
        ["ADDED TO YOUR COLLECTION"] = new[] { "ADDED TO YOUR COLLECTION", "KOLEKSİYONUNA EKLENDİ", "AÑADIDO A TU COLECCIÓN", "ZUR SAMMLUNG HINZUGEFÜGT", "ДОБАВЛЕНО В КОЛЛЕКЦИЮ" },
        ["CASE CANCELLED - TRY AGAIN"] = new[] { "CASE CANCELLED - TRY AGAIN", "KUTU AÇMA İPTAL EDİLDİ. TEKRAR DENE.", "APERTURA CANCELADA, REINTENTA", "ABGEBROCHEN, ERNEUT VERSUCHEN", "ОТМЕНЕНО — ПОВТОРИ" },
        ["UNLOCK IT IN THE MARKET"] = new[] { "UNLOCK IT IN THE MARKET", "MARKETTEN AÇABİLİRSİN", "DESBLOQUÉALO EN LA TIENDA", "IM SHOP FREISCHALTEN", "ОТКРОЙ В МАГАЗИНЕ" },
        ["PURCHASE COMING SOON"] = new[] { "PURCHASE COMING SOON", "YAKINDA SATIŞTA", "PRÓXIMAMENTE", "BALD ERHÄLTLICH", "СКОРО В ПРОДАЖЕ" },
        ["—  GAME PAUSED  —"] = new[] { "—  GAME PAUSED  —", "—  OYUN DURAKLATILDI  —", "—  PARTIDA EN PAUSA  —", "—  SPIEL PAUSIERT  —", "—  ИГРА НА ПАУЗЕ  —" },
        ["LOW AIR"] = new[] { "LOW AIR", "HAVA AZ", "POCO AIRE", "WENIG LUFT", "МАЛО ВОЗДУХА" },
        ["ENDLESS"] = new[] { "ENDLESS", "SONSUZ", "INFINITO", "ENDLOS", "БЕСКОНЕЧНЫЙ РЕЖИМ" },
        ["LOADING..."] = new[] { "LOADING...", "YÜKLENİYOR...", "CARGANDO...", "LADEN...", "ЗАГРУЗКА..." },
        ["COULDN'T LOAD"] = new[] { "COULDN'T LOAD", "YÜKLENEMEDİ", "ERROR DE CARGA", "LADEFEHLER", "ОШИБКА ЗАГРУЗКИ" },
        ["RETRY"] = new[] { "RETRY", "TEKRAR DENE", "REINTENTAR", "ERNEUT VERSUCHEN", "ПОВТОРИТЬ" },
        ["GO!"] = new[] { "GO!", "BAŞLA!", "¡VAMOS!", "LOS!", "ВПЕРЁД!" },
        ["DRAG LEFT to move"] = new[] { "DRAG LEFT to move", "Hareket etmek için SOLA SÜRÜKLE", "ARRASTRA A LA IZQUIERDA para moverte", "Zum Bewegen NACH LINKS ZIEHEN", "Веди пальцем ВЛЕВО" },
        ["DRAG RIGHT to move"] = new[] { "DRAG RIGHT to move", "Hareket etmek için SAĞA SÜRÜKLE", "ARRASTRA A LA DERECHA para moverte", "Zum Bewegen NACH RECHTS ZIEHEN", "Веди пальцем ВПРАВО" },
        ["TAP THE BLUE BUTTON to shrink"] = new[] { "TAP THE BLUE BUTTON to shrink", "Küçülmek için MAVİ DÜĞMEYE DOKUN", "TOCA EL BOTÓN AZUL para encogerte", "Zum Schrumpfen auf die BLAUE TASTE TIPPEN", "Нажми СИНЮЮ КНОПКУ, чтобы уменьшиться" },
        ["DOUBLE-TAP to fly"] = new[] { "DOUBLE-TAP to fly", "Uçmak için İKİ KEZ DOKUN", "TOCA DOS VECES para volar", "Zum Fliegen ZWEIMAL TIPPEN", "Нажми ДВАЖДЫ, чтобы взлететь" },
        ["DOUBLE-TAP again to land"] = new[] { "DOUBLE-TAP again to land", "Yere inmek için tekrar İKİ KEZ DOKUN", "TOCA DOS VECES de nuevo para aterrizar", "Zum Landen wieder ZWEIMAL TIPPEN", "Снова нажми ДВАЖДЫ, чтобы приземлиться" },
        ["PLEASE TRY AGAIN"] = new[] { "PLEASE TRY AGAIN", "TEKRAR DENE", "INTÉNTALO DE NUEVO", "ERNEUT VERSUCHEN", "ПОПРОБУЙ ЕЩЁ РАЗ" },
        ["AD NOT AVAILABLE"] = new[] { "AD NOT AVAILABLE", "REKLAM YOK", "ANUNCIO NO DISPONIBLE", "KEINE WERBUNG VERFÜGBAR", "РЕКЛАМА НЕДОСТУПНА" },
        ["LOADING AD..."] = new[] { "LOADING AD...", "REKLAM YÜKLENİYOR...", "CARGANDO ANUNCIO...", "WERBUNG LÄDT...", "ЗАГРУЗКА РЕКЛАМЫ..." },
        ["AD NOT COMPLETED"] = new[] { "AD NOT COMPLETED", "REKLAM TAMAMLANMADI", "ANUNCIO INCOMPLETO", "WERBUNG ABGEBROCHEN", "ПРОСМОТР ПРЕРВАН" },
        ["2X REWARD CLAIMED"] = new[] { "2X REWARD CLAIMED", "2X ÖDÜL ALINDI", "PREMIO DOBLE RECIBIDO", "DOPPELTE BELOHNUNG ERHALTEN", "ДВОЙНАЯ НАГРАДА ПОЛУЧЕНА" },
        ["REWARD ALREADY CLAIMED"] = new[] { "REWARD ALREADY CLAIMED", "ÖDÜL ZATEN ALINDI", "PREMIO YA RECIBIDO", "BELOHNUNG BEREITS ERHALTEN", "НАГРАДА УЖЕ ПОЛУЧЕНА" },
        ["RUN TO EARN REWARDS"] = new[] { "RUN TO EARN REWARDS", "ÖDÜL KAZANMAK İÇİN KOŞ", "CORRE PARA GANAR PREMIOS", "LAUFE FÜR BELOHNUNGEN", "БЕГИ И ПОЛУЧАЙ НАГРАДЫ" },
        ["Watch an ad to double your reward"] = new[] { "Watch an ad to double your reward", "Ödülü ikiye katlamak için reklam izle", "Mira un anuncio para duplicar el premio", "Sieh dir Werbung an, um deine Belohnung zu verdoppeln", "Посмотри рекламу, чтобы удвоить награду" },
        ["KEEP GOING"] = new[] { "KEEP GOING", "KOŞMAYA DEVAM ET", "SIGUE CORRIENDO", "LAUF WEITER", "ПРОДОЛЖАЙ БЕГ" },
        ["WATCH AN AD TO CONTINUE"] = new[] { "WATCH AN AD TO CONTINUE", "DEVAM ETMEK İÇİN REKLAM İZLE", "MIRA UN ANUNCIO PARA SEGUIR", "ZUM WEITERSPIELEN WERBUNG ANSEHEN", "ПОСМОТРИ РЕКЛАМУ, ЧТОБЫ ПРОДОЛЖИТЬ" },
        ["YOUR DATA"] = new[] { "YOUR DATA", "VERİLERİN", "TUS DATOS", "DEINE DATEN", "ТВОИ ДАННЫЕ" },
        ["Progress, scores, coins, gems and skins are saved here and in Unity Cloud Save under a guest ID. Settings stay here."] = new[] { "Progress, scores, coins, gems and skins are saved here and in Unity Cloud Save under a guest ID. Settings stay here.", "İlerlemen, puanların, altınların, elmasların ve kostümlerin cihazda ve misafir kimliğinle Unity Cloud Save’de saklanır. Ayarların cihazda kalır.", "Tu progreso, puntos, monedas, gemas y aspectos se guardan aquí y en Unity Cloud Save con un ID de invitado. Los ajustes quedan aquí.", "Fortschritt, Punkte, Münzen, Juwelen und Skins werden lokal und mit Gast-ID in Unity Cloud Save gespeichert. Einstellungen bleiben lokal.", "Прогресс, очки, монеты, кристаллы и скины хранятся на устройстве и в Unity Cloud Save по гостевому ID. Настройки остаются на устройстве." },
        ["Even without joining, your weekly and all-time best runs are saved in the cloud with duration, distance and finish time. These details also help validate submitted scores."] = new[] { "Even without joining, your weekly and all-time best runs are saved in the cloud with duration, distance and finish time. These details also help validate submitted scores.", "Katılmasan da haftalık ve tüm zamanların en iyi koşuları süre, mesafe ve bitiş zamanı ile buluta kaydedilir. Bu bilgiler gönderilen puanları doğrulamak için de kullanılır.", "Participes o no, se guardan en la nube la duración, distancia y hora de fin de tus récords semanal e histórico. Estos datos también sirven para validar tus puntos.", "Auch ohne Teilnahme werden Dauer, Strecke und Endzeit deiner Wochen- und Gesamtrekorde in der Cloud gespeichert. Diese Daten dienen auch zur Prüfung gemeldeter Punkte.", "Даже без участия в рейтинге в облаке хранятся длительность, дистанция и время финиша лучших забегов за неделю и за всё время. Эти данные также нужны для проверки очков." },
        ["Joining the leaderboard makes your nickname, score and skin public. Removing the app or its data can cut off access without deleting cloud data. Request deletion by email."] = new[] { "Joining the leaderboard makes your nickname, score and skin public. Removing the app or its data can cut off access without deleting cloud data. Request deletion by email.", "Sıralamaya katılırsan takma adın, puanın ve kostümün herkese görünür. Oyunu veya verilerini silersen bulut kaydın kalabilir ve erişimini kaybedebilirsin. Silme talebini e-postayla ilet.", "Al participar se publican tu alias, puntos y aspecto. Al borrar la app o sus datos puedes perder el acceso sin borrar la copia en la nube. Solicita el borrado por correo.", "Bei Teilnahme sind Spitzname, Punkte und Skin öffentlich. Löschst du App oder Daten, kannst du den Zugriff verlieren. Cloud-Daten können bleiben. Löschung per E-Mail anfragen.", "В рейтинге видны твой ник, очки и скин. Удалив игру или её данные, можно потерять доступ к сохранению. Данные в облаке могут остаться. Запроси удаление по почте." },
        ["DELETE MY DATA"] = new[] { "DELETE MY DATA", "VERİLERİMİ SİL", "BORRAR MIS DATOS", "DATEN LÖSCHEN", "УДАЛИТЬ ДАННЫЕ" },
        ["CANCEL"] = new[] { "CANCEL", "VAZGEÇ", "CANCELAR", "ABBRECHEN", "ОТМЕНА" },
        ["CONTINUE DELETION"] = new[] { "CONTINUE DELETION", "SİLMEYE DEVAM ET", "SEGUIR CON EL BORRADO", "WEITER ZUM LÖSCHEN", "ПРОДОЛЖИТЬ УДАЛЕНИЕ" },
        ["DELETE FOREVER"] = new[] { "DELETE FOREVER", "KALICI OLARAK SİL", "BORRAR PARA SIEMPRE", "ENDGÜLTIG LÖSCHEN", "УДАЛИТЬ НАВСЕГДА" },
        ["Delete your guest account, cloud save, active scores and local data? Archived scores may remain."] = new[] { "Delete your guest account, cloud save, active scores and local data? Archived scores may remain.", "Misafir hesabın, bulut kaydın, aktif sıralama puanların ve cihazdaki oyun verilerin silinsin mi? Arşivlenmiş puanlar kalabilir.", "¿Borrar tu cuenta, partida en la nube, puntuaciones activas y datos locales? Los récords archivados pueden permanecer.", "Gastkonto, Cloud-Spielstand, aktive Punkte und lokale Daten löschen? Archivierte Punkte können bleiben.", "Удалить гостевой аккаунт, облачные и местные данные и очки в активных рейтингах? Архивные очки могут остаться." },
        ["This cannot be undone. You will start over with a new guest account."] = new[] { "This cannot be undone. You will start over with a new guest account.", "Bu işlem geri alınamaz. Yeni misafir hesabıyla sıfırdan başlayacaksın.", "No se puede deshacer. Empezarás con una cuenta nueva.", "Unwiderruflich. Du beginnst mit einem neuen Gastkonto von vorn.", "Это необратимо. Игра начнётся заново с новым аккаунтом." },
        ["Deletion unavailable. Try online later or email us."] = new[] { "Deletion unavailable. Try online later or email us.", "Silme başlatılamadı. İnternete bağlıyken tekrar dene veya e-posta gönder.", "No disponible. Reintenta en línea o envía un correo.", "Später online erneut versuchen oder E-Mail senden.", "Попробуй позже с интернетом или напиши нам." },
        ["DELETING DATA…"] = new[] { "DELETING DATA…", "VERİLER SİLİNİYOR…", "BORRANDO DATOS…", "DATEN WERDEN GELÖSCHT…", "УДАЛЕНИЕ ДАННЫХ…" },
        ["Deletion pending. Retrying automatically."] = new[] { "Deletion pending. Retrying automatically.", "Silme bekliyor. Otomatik olarak tekrar denenecek.", "Borrado pendiente. Se reintentará.", "Löschen ausstehend. Automatischer Neuversuch.", "Удаление ожидает повтора. Повторим автоматически." },
        ["REQUEST DELETION"] = new[] { "REQUEST DELETION", "SİLME TALEBİ", "PEDIR BORRADO", "LÖSCHUNG ANFRAGEN", "ЗАПРОС УДАЛЕНИЯ" },
        ["Please delete my game data, including cloud saves and leaderboard entries."] = new[] { "Please delete my game data, including cloud saves and leaderboard entries.", "Lütfen bulut kayıtlarım ve sıralama bilgilerim dahil oyun verilerimi silin.", "Solicito que se borren mis datos del juego, incluidas las partidas en la nube y la clasificación.", "Bitte löscht meine Spieldaten einschließlich Cloud-Speicherständen und Ranglisteneinträgen.", "Прошу удалить мои игровые данные, включая облачные сохранения и записи в рейтинге." },
        ["Privacy notice • Updated December 23, 2026"] = new[] { "Privacy notice • Updated December 23, 2026", "Gizlilik bildirimi • Son güncelleme 23 Aralık 2026", "Aviso de privacidad • Actualizado el 23 de diciembre de 2026", "Datenschutz • Aktualisiert am 23. Dezember 2026", "Конфиденциальность • Обновлено 23 декабря 2026 г." },
        ["AVAILABLE"] = new[] { "AVAILABLE", "ALINABİLİR", "DISPONIBLE", "VERFÜGBAR", "ДОСТУПНО" },
        ["KEEP RUNNING"] = new[] { "KEEP RUNNING", "KOŞMAYA DEVAM", "SIGUE CORRIENDO", "LAUF WEITER", "БЕГИ ДАЛЬШЕ" },
        ["ALL SKINS ARE OWNED"] = new[] { "ALL SKINS ARE OWNED", "TÜM KOSTÜMLER SENİN", "YA TIENES TODOS LOS ASPECTOS", "DU HAST ALLE SKINS", "ВСЕ СКИНЫ СОБРАНЫ" },
        ["BUY & EQUIP"] = new[] { "BUY & EQUIP", "SATIN AL VE KULLAN", "COMPRAR Y EQUIPAR", "KAUFEN UND ANLEGEN", "КУПИТЬ И НАДЕТЬ" },
        ["GEM SHOP"] = new[] { "GEM SHOP", "ELMAS MAĞAZASI", "TIENDA DE GEMAS", "JUWELENSHOP", "МАГАЗИН КРИСТАЛЛОВ" },
        ["BALANCE"] = new[] { "BALANCE", "BAKİYE", "SALDO", "GUTHABEN", "БАЛАНС" },
        ["NOT ENOUGH GEMS"] = new[] { "NOT ENOUGH GEMS", "YETERSİZ ELMAS", "FALTAN GEMAS", "ZU WENIG JUWELEN", "МАЛО КРИСТАЛЛОВ" },
        ["COIN LIMIT REACHED"] = new[] { "COIN LIMIT REACHED", "ALTIN LİMİTİNE ULAŞILDI", "LÍMITE DE MONEDAS ALCANZADO", "MÜNZLIMIT ERREICHT", "ДОСТИГНУТ ЛИМИТ МОНЕТ" },
        ["NOT ENOUGH COINS"] = new[] { "NOT ENOUGH COINS", "YETERSİZ ALTIN", "FALTAN MONEDAS", "ZU WENIG MÜNZEN", "МАЛО МОНЕТ" },
        ["CASE COULD NOT BE OPENED"] = new[] { "CASE COULD NOT BE OPENED", "KUTU AÇILAMADI", "NO SE PUDO ABRIR LA CAJA", "KISTE KONNTE NICHT GEÖFFNET WERDEN", "НЕ УДАЛОСЬ ОТКРЫТЬ КЕЙС" },
        ["USE THE MARKET REWARD WHEEL"] = new[] { "USE THE MARKET REWARD WHEEL", "MARKETTEKİ ÇARKI ÇEVİR", "GIRA LA RULETA DE LA TIENDA", "DREH DAS RAD IM SHOP", "КРУТИ КОЛЕСО НАГРАД В МАГАЗИНЕ" },
        ["ONE OPENING"] = new[] { "ONE OPENING", "1 KUTU AÇ", "1 CAJA", "1 KISTE", "ОДНО ОТКРЫТИЕ" },
        ["BONUS"] = new[] { "BONUS", "BONUS", "EXTRA", "BONUS", "БОНУС" },
        ["Complete all daily missions in one day"] = new[] { "Complete all daily missions in one day", "Bir günde tüm günlük görevleri tamamla", "Completa todas las misiones diarias en un día", "Schließe an einem Tag alle Tagesmissionen ab", "Выполни все ежедневные задания за день" },
        ["COMING SOON"] = new[] { "COMING SOON", "YAKINDA", "PRÓXIMAMENTE", "DEMNÄCHST", "СКОРО" },
        ["COMBO"] = new[] { "COMBO", "KOMBO", "COMBO", "KOMBO", "КОМБО" },
        ["OUT OF AIR"] = new[] { "OUT OF AIR", "HAVA BİTTİ", "SIN AIRE", "KEINE LUFT MEHR", "ВОЗДУХ ЗАКОНЧИЛСЯ" },
        ["BALLOON POPPED"] = new[] { "BALLOON POPPED", "BALON PATLADI", "EL GLOBO HA EXPLOTADO", "BALLON GEPLATZT", "ШАРИК ЛОПНУЛ" },
        ["BURNED"] = new[] { "BURNED", "ALEVDE YANDIN", "TE HAS QUEMADO", "VERBRANNT", "ТЫ СГОРЕЛ" },
        ["HIT THE SPIKES"] = new[] { "HIT THE SPIKES", "BALON DİKENLERE ÇARPTI", "EL GLOBO CHOCÓ CON LOS PINCHOS", "BALLON IN STACHELN GERATEN", "ШАРИК НАЛЕТЕЛ НА ШИПЫ" },
    };

    public static bool HasTranslation(string key) =>
        !string.IsNullOrEmpty(key) && Labels.ContainsKey(key);

    private static string LocalizedValue(string[] row) =>
        row[Instance.Current < row.Length ? Instance.Current : 0];

    public static string Translate(string key) =>
        Labels.TryGetValue(key, out string[] row) ? LocalizedValue(row) : key;

    public static string Format(string key, object value) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, Translate(key), value);

    public static string CurrencyAmount(int amount, string key)
    {
        if (Instance.CurrentCode != "ru") return amount + " " + Translate(key);
        int last = amount % 10;
        bool teens = amount % 100 >= 11 && amount % 100 <= 14;
        bool one = !teens && last == 1;
        bool few = !teens && last >= 2 && last <= 4;
        string unit = key == "GEMS"
            ? (one ? "КРИСТАЛЛ" : few ? "КРИСТАЛЛА" : "КРИСТАЛЛОВ")
            : (one ? "МОНЕТА" : few ? "МОНЕТЫ" : "МОНЕТ");
        return amount + " " + unit;
    }

    public string PreprocessText(string text)
    {
        if (string.IsNullOrEmpty(text) || Current == 0) return text;
        // Shop artwork uses US dollar placeholders until store prices are available.
        if (text[0] == '$' && decimal.TryParse(text.Substring(1), System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out decimal usd))
        {
            string price = usd.ToString("F2", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            return CurrentCode == "tr" ? "$" + price : price + " $";
        }
        if (text[0] >= '0' && text[0] <= '9' && text.Contains(",") &&
            int.TryParse(text, System.Globalization.NumberStyles.AllowThousands, System.Globalization.CultureInfo.InvariantCulture, out int amount)
            && amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) == text)
            return text.Replace(',', CurrentCode == "ru" ? ' ' : '.');
        if (text == "AD NOT COMPLETED — TRY AGAIN") return Translate("AD NOT COMPLETED") + " — " + Translate("RETRY");
        if (text == "AD UNAVAILABLE — TRY AGAIN") return Translate("AD NOT AVAILABLE") + " — " + Translate("RETRY");
        if (Labels.TryGetValue(text, out string[] row)) return LocalizedValue(row);
        if (text == "+5 GEMS") return "+" + CurrencyAmount(5, "GEMS");
        if (text.StartsWith("•  ", System.StringComparison.Ordinal) && text.EndsWith("  •", System.StringComparison.Ordinal) && text.Length > 6)
            return "•  " + Translate(text.Substring(3, text.Length - 6)) + "  •";
        if (text.StartsWith("BEST  ", System.StringComparison.Ordinal))
            return Translate("BEST") + text.Substring(4);
        if (text.StartsWith("EQUIPPED  •  ", System.StringComparison.Ordinal))
            return Translate("EQUIPPED") + "  •  " + Translate(text.Substring("EQUIPPED  •  ".Length));
        return text;
    }
}

public sealed partial class BalloonDogModernUI
{
    private GameObject settingsContent;
    private GameObject languageContent;
    private TMP_Text languageValue;
    private readonly List<Image> languageFaces = new List<Image>();
    private readonly Dictionary<Text, string> marketTranslations = new Dictionary<Text, string>();

    private static void FitLanguageText(TMP_Text label)
    {
        label.fontSizeMax = label.fontSize;
        label.fontSizeMin = label.fontSize * .48f;
        label.enableAutoSizing = true;
    }

    private void BuildLanguagePicker(RectTransform content)
    {
        settingsContent = content.gameObject;
        Button row = CreatePauseActionButton(content, "LanguageButton", "", null, "SettingsUI/Blue",
            new Vector2(0, -100), new Vector2(900, 180), Cyan, MenuBlue,
            () => ShowLanguages(true), 48, 0);
        CreatePauseText(row.transform, "LanguageIcon", "Aa", new Vector2(-340, 0),
            new Vector2(100, 90), 52, Color.white, TextAlignmentOptions.Center);
        FitLanguageText(CreatePauseText(row.transform, "LanguageLabel", "LANGUAGE", new Vector2(-91, 0),
            new Vector2(348, 108), 46, Color.white, TextAlignmentOptions.Left));
        languageValue = CreatePauseText(row.transform, "LanguageValue", "", new Vector2(252, 0),
            new Vector2(290, 108), 38, Color.white, TextAlignmentOptions.Right);
        FitLanguageText(languageValue);

        RectTransform panel = CreateRect("LanguageContent", settingsScreen.transform);
        SetRect(panel, Vector2.zero, new Vector2(1080, 1920));
        languageContent = panel.gameObject;
        languageContent.AddComponent<BalloonDogSettingsFit>();
        FitLanguageText(CreatePauseText(panel, "LanguageTitle", "LANGUAGE", new Vector2(0, 750),
            new Vector2(746, 160), 106, Color.white, TextAlignmentOptions.Center));
        CreatePauseTitleAccents(panel, 750);
        const float firstRowY = 460f;
        const float rowSpacing = 260f;
        Vector2 optionSize = new Vector2(448, 156);
        languageFaces.Clear();
        for (int i = 0; i < BalloonDogLanguage.Names.Length; i++)
        {
            int index = i;
            bool single = i % 2 == 0 && i == BalloonDogLanguage.Names.Length - 1;
            Vector2 position = new Vector2(single ? 0 : (i % 2 == 0 ? -235 : 235), firstRowY - rowSpacing * (i / 2));
            Button option = CreatePauseActionButton(panel, "Language" + i, BalloonDogLanguage.Names[i],
                null, "SettingsUI/Blue", position, optionSize, Cyan, MenuBlue,
                () => SelectLanguage(index), 46, 0);
            TMP_Text caption = option.GetComponentInChildren<TMP_Text>(true);
            caption.rectTransform.sizeDelta = new Vector2(408, 116);
            caption.fontSizeMin = 22;
            languageFaces.Add(option.GetComponent<Image>());
        }
        CreatePauseActionButton(panel, "LanguageBack", "BACK", null, "SettingsUI/Blue",
            new Vector2(0, -455), new Vector2(900, 180), Cyan, MenuBlue,
            () => ShowLanguages(false), 52, 0);
        ShowLanguages(false);
    }

    private void ShowLanguages(bool open)
    {
        int current = BalloonDogLanguage.Instance.Current;
        languageValue.text = BalloonDogLanguage.Names[current];
        for (int i = 0; i < languageFaces.Count; i++)
            BalloonDogMenuArtwork.ApplyButtonBackground(languageFaces[i], i == current);
        settingsContent.SetActive(!open);
        languageContent.SetActive(open);
    }

    private static void SetMarketText(Text label, string original)
    {
        label.text = BalloonDogLanguage.Instance.PreprocessText(original);
        // Keep the authored font size when it fits. Constrain only the text beside the icons.
        label.fontSize = label.resizeTextMaxSize;
        // Font hinting rounds glyph advances differently at each canvas scale.
        float available = label.rectTransform.rect.width - 8f;
        if (label.transform.parent.name == "MarketClose" || label.transform.parent.name == "MarketSkins")
            available = 308f;
        if (available > 0 && label.preferredWidth > available)
        {
            label.fontSize = Mathf.Max(14, Mathf.FloorToInt(label.fontSize * available / label.preferredWidth));
            while (label.fontSize > 14 && label.preferredWidth > available)
                label.fontSize--;
        }
    }

    private void RefreshResultTitleArtwork()
    {
        BalloonDogLanguage language = BalloonDogLanguage.Instance;
        resultTitleArtwork.sprite = language.LoadArtwork("ResultTitle") ?? GetResourceSprite("GameOver/Title");
    }

    private void SelectLanguage(int index)
    {
        BalloonDogLanguage.Instance.Select(index);
        // Pause and reward panels use separate root canvases.
        foreach (TMP_Text label in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            if (label.textPreprocessor == BalloonDogLanguage.Instance)
                label.havePropertiesChanged = true;
        }
        foreach (var entry in marketTranslations)
        {
            if (entry.Key != null) SetMarketText(entry.Key, entry.Value);
        }
        if (mainBestText != null)
            mainBestText.text = BalloonDogLanguage.Translate("BEST") + "  " + GameManager.BestScore.ToString("N0");
        RefreshResultTitleArtwork();
        foreach (HoldShrinkButton shrink in Object.FindObjectsByType<HoldShrinkButton>(FindObjectsInactive.Include))
            shrink.RefreshArtwork();
        ShowLanguages(false);
    }
}

