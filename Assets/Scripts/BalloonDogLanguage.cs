using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class BalloonDogLanguage : ITextPreprocessor
{
    private const string Key = "BalloonDog.Language";
    private static readonly string[] Codes = { "en", "tr", "es", "de" };
    public static readonly string[] Names =
    {
        "English", "Türkçe", "Español", "Deutsch"
    };

    public static BalloonDogLanguage Instance { get; } = new BalloonDogLanguage();
    public int Current { get; private set; }
    public string CurrentCode => Codes[Current];

    public Sprite LoadArtwork(string name) =>
        Current == 0 ? null : Resources.Load<Sprite>("LocalizedUI/" + name + "-" + CurrentCode);

    private BalloonDogLanguage()
    {
        Current = Mathf.Max(0, System.Array.IndexOf(Codes, PlayerPrefs.GetString(Key, "en")));
    }

    public void Select(int index)
    {
        Current = index;
        PlayerPrefs.SetString(Key, Codes[index]);
        PlayerPrefs.Save();
    }

    // Columns follow Codes. Keep the original text for game logic and layout refreshes.
    private static readonly Dictionary<string, string[]> Labels = new Dictionary<string, string[]>
    {
        ["LANGUAGE"] = new[] { "LANGUAGE", "DIL", "IDIOMA", "SPRACHE" },
        ["SETTINGS"] = new[] { "SETTINGS", "AYARLAR", "AJUSTES", "EINSTELLUNGEN" },
        ["MUSIC"] = new[] { "MUSIC", "MÜZIK", "MÚSICA", "MUSIK" },
        ["SFX"] = new[] { "SFX", "SES EFEKTLERI", "EFECTOS", "SOUNDEFFEKTE" },
        ["VIBRATION"] = new[] { "VIBRATION", "TITREŞIM", "VIBRACIÓN", "VIBRATION" },
        ["ON"] = new[] { "ON", "AÇIK", "SÍ", "AN" },
        ["OFF"] = new[] { "OFF", "KAPALI", "NO", "AUS" },
        ["SAVE DATA"] = new[] { "SAVE DATA", "KAYIT VERISI", "DATOS", "SPIELSTAND" },
        ["LOCAL DEVICE"] = new[] { "LOCAL DEVICE", "BU CIHAZ", "ESTE EQUIPO", "DIESES GERÄT" },
        ["PRIVACY NOTICE"] = new[] { "PRIVACY NOTICE", "GIZLILIK BILDIRIMI", "AVISO DE PRIVACIDAD", "DATENSCHUTZ" },
        ["DONE"] = new[] { "DONE", "TAMAM", "LISTO", "FERTIG" },
        ["BACK"] = new[] { "BACK", "GERI", "VOLVER", "ZURÜCK" },
        ["PAUSED"] = new[] { "PAUSED", "DURAKLATILDI", "PAUSA", "PAUSE" },
        ["RESUME"] = new[] { "RESUME", "DEVAM ET", "REANUDAR", "WEITER" },
        ["RESTART"] = new[] { "RESTART", "YENIDEN BAŞLA", "REINICIAR", "NEUSTART" },
        ["MAIN MENU"] = new[] { "MAIN MENU", "ANA MENÜ", "MENÚ PRINCIPAL", "HAUPTMENÜ" },
        ["SCORE"] = new[] { "SCORE", "PUAN", "PUNTOS", "PUNKTE" },
        ["BEST"] = new[] { "BEST", "REKOR", "RÉCORD", "REKORD" },
        ["TOKENS"] = new[] { "TOKENS", "ALTIN", "FICHAS", "MARKEN" },
        ["PLAY"] = new[] { "PLAY", "OYNA", "JUGAR", "SPIELEN" },
        ["PLAY AGAIN"] = new[] { "PLAY AGAIN", "TEKRAR OYNA", "OTRA VEZ", "NOCH MAL" },
        ["GAME OVER"] = new[] { "GAME OVER", "OYUN BITTI", "FIN DEL JUEGO", "SPIELENDE" },
        ["CONTINUE"] = new[] { "CONTINUE", "DEVAM", "CONTINUAR", "WEITER" },
        ["NO THANKS"] = new[] { "NO THANKS", "HAYIR, SAĞ OL", "NO, GRACIAS", "NEIN DANKE" },
        ["PRIVACY"] = new[] { "PRIVACY", "GIZLILIK", "PRIVACIDAD", "DATENSCHUTZ" },
        ["GOT IT"] = new[] { "GOT IT", "ANLADIM", "ENTENDIDO", "VERSTANDEN" },
        ["MISSIONS"] = new[] { "MISSIONS", "GÖREVLER", "MISIONES", "MISSIONEN" },
        ["DAILY"] = new[] { "DAILY", "GÜNLÜK", "DIARIAS", "TÄGLICH" },
        ["COLLECTION"] = new[] { "COLLECTION", "KOLEKSIYON", "COLECCIÓN", "SAMMLUNG" },
        ["YOUR COLLECTION"] = new[] { "YOUR COLLECTION", "KOLEKSIYONUN", "TU COLECCIÓN", "DEINE SAMMLUNG" },
        ["MARKET"] = new[] { "MARKET", "MARKET", "TIENDA", "SHOP" },
        ["HOME"] = new[] { "HOME", "ANA MENÜ", "INICIO", "START" },
        ["SKINS"] = new[] { "SKINS", "KOSTÜMLER", "ASPECTOS", "SKINS" },
        ["EXTRAS"] = new[] { "EXTRAS", "EKSTRALAR", "EXTRAS", "EXTRAS" },
        ["COINS"] = new[] { "COINS", "ALTIN", "MONEDAS", "MÜNZEN" },
        ["GEMS"] = new[] { "GEMS", "ELMAS", "GEMAS", "JUWELEN" },
        ["NO ADS"] = new[] { "NO ADS", "REKLAMSIZ", "SIN ANUNCIOS", "WERBEFREI" },
        ["WATCH AD"] = new[] { "WATCH AD", "REKLAM IZLE", "VER ANUNCIO", "WERBUNG ANSEHEN" },
        ["EQUIP"] = new[] { "EQUIP", "KULLAN", "EQUIPAR", "ANLEGEN" },
        ["EQUIPPED"] = new[] { "EQUIPPED", "SEÇILI", "EQUIPADO", "ANGELEGT" },
        ["OWNED"] = new[] { "OWNED", "SENDE", "EN PROPIEDAD", "IM BESITZ" },
        ["LOCKED"] = new[] { "LOCKED", "KILITLI", "BLOQUEADO", "GESPERRT" },
        ["AIR"] = new[] { "AIR", "HAVA", "AIRE", "LUFT" },
        ["CURRENT LOOK"] = new[] { "CURRENT LOOK", "AKTIF KOSTÜM", "ASPECTO ACTUAL", "AKTUELLER LOOK" },
        ["COMMON"] = new[] { "COMMON", "YAYGIN", "COMÚN", "GEWÖHNLICH" },
        ["UNCOMMON"] = new[] { "UNCOMMON", "SIRA DIŞI", "POCO COMÚN", "UNGEWÖHNLICH" },
        ["RARE"] = new[] { "RARE", "NADIR", "RARO", "SELTEN" },
        ["EPIC"] = new[] { "EPIC", "DESTANSI", "ÉPICO", "EPISCH" },
        ["LEGENDARY"] = new[] { "LEGENDARY", "EFSANEVI", "LEGENDARIO", "LEGENDÄR" },
        ["CLASSIC"] = new[] { "CLASSIC", "KLASIK", "CLÁSICO", "KLASSIK" },
        ["CARAMEL"] = new[] { "CARAMEL", "KARAMEL", "CARAMELO", "KARAMELL" },
        ["RAINBOW"] = new[] { "RAINBOW", "GÖKKUŞAĞI", "ARCOÍRIS", "REGENBOGEN" },
        ["WATERMELON"] = new[] { "WATERMELON", "KARPUZ", "SANDÍA", "WASSERMELONE" },
        ["BAKER"] = new[] { "BAKER", "FIRINCI", "PANADERO", "BÄCKER" },
        ["FROST TRIM"] = new[] { "FROST TRIM", "BUZ DESENI", "BORDE HELADO", "EISRAND" },
        ["OCEAN PEARL"] = new[] { "OCEAN PEARL", "OKYANUS INCISI", "PERLA MARINA", "MEERESPERLE" },
        ["SAILOR"] = new[] { "SAILOR", "DENIZCI", "MARINERO", "MATROSE" },
        ["CONSTRUCTION WORKER"] = new[] { "CONSTRUCTION WORKER", "INŞAAT IŞÇISI", "ALBAÑIL", "BAUARBEITER" },
        ["GARDENER"] = new[] { "GARDENER", "BAHÇIVAN", "JARDINERO", "GÄRTNER" },
        ["EMBER STRIPE"] = new[] { "EMBER STRIPE", "KOR ÇIZGISI", "RAYA DE BRASA", "GLUTSTREIFEN" },
        ["FIREFIGHTER"] = new[] { "FIREFIGHTER", "ITFAIYECI", "BOMBERO", "FEUERWEHRMANN" },
        ["SAKURA BLOOM DOG"] = new[] { "SAKURA BLOOM DOG", "SAKURA KÖPEĞI", "PERRO SAKURA", "SAKURA-HUND" },
        ["MIDNIGHT STARS"] = new[] { "MIDNIGHT STARS", "GECE YILDIZLARI", "ESTRELLAS NOCTURNAS", "NACHTSTERNE" },
        ["POSTAL CARRIER"] = new[] { "POSTAL CARRIER", "POSTACI", "CARTERO", "POSTBOTE" },
        ["RAINY DAY"] = new[] { "RAINY DAY", "YAĞMURLU GÜN", "DÍA DE LLUVIA", "REGENTAG" },
        ["CLOWN"] = new[] { "CLOWN", "PALYAÇO", "PAYASO", "CLOWN" },
        ["DINO"] = new[] { "DINO", "DINOZOR", "DINO", "DINO" },
        ["HONEY"] = new[] { "HONEY", "BAL", "MIEL", "HONIG" },
        ["PIRATE"] = new[] { "PIRATE", "KORSAN", "PIRATA", "PIRAT" },
        ["SMALL EMERALD"] = new[] { "SMALL EMERALD", "MINIK ZÜMRÜT", "ESMERALDA MINI", "KLEINER SMARAGD" },
        ["SMALL STORM"] = new[] { "SMALL STORM", "MINIK FIRTINA", "MINITORMENTA", "KLEINER STURM" },
        ["WORKER"] = new[] { "WORKER", "IŞÇI", "OBRERO", "ARBEITER" },
        ["PEARL DOG"] = new[] { "PEARL DOG", "INCI KÖPEĞI", "PERRO PERLA", "PERLENHUND" },
        ["CYBER"] = new[] { "CYBER", "SIBER", "CÍBER", "CYBER" },
        ["DEVIL"] = new[] { "DEVIL", "ŞEYTAN", "DIABLO", "TEUFEL" },
        ["OBSIDIAN PHOENIX"] = new[] { "OBSIDIAN PHOENIX", "OBSIDYEN ANKA", "FÉNIX DE OBSIDIANA", "OBSIDIANPHÖNIX" },
        ["EMERALD DOG"] = new[] { "EMERALD DOG", "ZÜMRÜT KÖPEĞI", "PERRO ESMERALDA", "SMARAGDHUND" },
        ["STORM DOG"] = new[] { "STORM DOG", "FIRTINA KÖPEĞI", "PERRO TORMENTA", "STURMHUND" },
        ["CELESTIAL DOG"] = new[] { "CELESTIAL DOG", "GÖK KÖPEĞI", "PERRO CELESTIAL", "HIMMELSHUND" },
        ["CANDY"] = new[] { "CANDY", "ŞEKER", "DULCE", "BONBON" },
        ["ICE CRYSTAL"] = new[] { "ICE CRYSTAL", "BUZ KRISTALI", "CRISTAL DE HIELO", "EISKRISTALL" },
        ["CLAIM"] = new[] { "CLAIM", "AL", "COBRAR", "ABHOLEN" },
        ["CLAIMED"] = new[] { "CLAIMED", "ALINDI", "COBRADO", "ABGEHOLT" },
        ["IN PROGRESS"] = new[] { "IN PROGRESS", "SÜRÜYOR", "EN CURSO", "LÄUFT" },
        ["COMPLETED"] = new[] { "COMPLETED", "TAMAMLANDI", "COMPLETADO", "ERLEDIGT" },
        ["STAGE {0}"] = new[] { "STAGE {0}", "AŞAMA {0}", "ETAPA {0}", "STUFE {0}" },
        ["Complete all 3"] = new[] { "Complete all 3", "Üçünü de tamamla", "Completa las 3", "Schließe alle 3 ab" },
        ["Permanent progress"] = new[] { "Permanent progress", "KalIcI ilerleme", "Progreso permanente", "Dauerhafter Fortschritt" },
        ["Resets in {0}"] = new[] { "Resets in {0}", "Yenilenmesine {0}", "Se reinicia en {0}", "Neustart in {0}" },
        ["Stage 5 reward: {0} gems\nSwipe up for more missions"] = new[] { "Stage 5 reward: {0} gems\nSwipe up for more missions", "5. aşama ödülü: {0} elmas\nDiğer görevler için yukarI kaydIr", "Etapa 5: {0} gemas\nDesliza hacia arriba para ver más", "Stufe 5: {0} Juwelen\nFür mehr Missionen nach oben wischen" },
        ["Play {0} runs"] = new[] { "Play {0} runs", "{0} kez koş", "Juega {0} partidas", "Starte {0} Läufe" },
        ["Collect {0} coins"] = new[] { "Collect {0} coins", "{0} altIn topla", "Recoge {0} monedas", "Sammle {0} Münzen" },
        ["Collect {0} coins in one run"] = new[] { "Collect {0} coins in one run", "Tek koşuda {0} altIn topla", "Recoge {0} monedas en una carrera", "Sammle {0} Münzen in einem Lauf" },
        ["Survive {0} seconds in one run"] = new[] { "Survive {0} seconds in one run", "Tek koşuda {0} saniye dayan", "Aguanta {0} s en una carrera", "Halte in einem Lauf {0} Sek. durch" },
        ["Survive {0} seconds in total"] = new[] { "Survive {0} seconds in total", "Toplam {0} saniye dayan", "Aguanta {0} s en total", "Halte insgesamt {0} Sek. durch" },
        ["Collect {0} air balloons"] = new[] { "Collect {0} air balloons", "{0} hava balonu topla", "Recoge {0} globos de aire", "Sammle {0} Luftballons" },
        ["Collect {0} air balloons in one run"] = new[] { "Collect {0} air balloons in one run", "Tek koşuda {0} hava balonu topla", "Recoge {0} globos en una carrera", "Sammle {0} Luftballons in einem Lauf" },
        ["Run with {0} different skins"] = new[] { "Run with {0} different skins", "{0} farklI kostümle koş", "Corre con {0} aspectos distintos", "Laufe mit {0} verschiedenen Skins" },
        ["Open {0} case"] = new[] { "Open {0} case", "{0} kutu aç", "Abre {0} caja", "Öffne {0} Kiste" },
        ["Collect {0} coins in total"] = new[] { "Collect {0} coins in total", "Toplam {0} altIn topla", "Recoge {0} monedas en total", "Sammle insgesamt {0} Münzen" },
        ["Survive {0} minutes in total"] = new[] { "Survive {0} minutes in total", "Toplam {0} dakika dayan", "Aguanta {0} min en total", "Halte insgesamt {0} Min. durch" },
        ["Own {0} different skins"] = new[] { "Own {0} different skins", "{0} farklI kostüm edin", "Consigue {0} aspectos distintos", "Besitze {0} verschiedene Skins" },
        ["Open {0} cases"] = new[] { "Open {0} cases", "{0} kutu aç", "Abre {0} cajas", "Öffne {0} Kisten" },
        ["Complete {0} daily missions"] = new[] { "Complete {0} daily missions", "{0} günlük görev tamamla", "Completa {0} misiones diarias", "Erfülle {0} Tagesmissionen" },
        ["Complete all dailies on {0} days"] = new[] { "Complete all dailies on {0} days", "{0} gün tüm günlük görevleri bitir", "Haz todas las diarias durante {0} días", "Schaffe an {0} Tagen alle Tagesmissionen" },
        ["Finish {0} runs lasting 120 seconds"] = new[] { "Finish {0} runs lasting 120 seconds", "120 saniyelik {0} koşu bitir", "Completa {0} carreras de 120 s", "Schaffe {0} Läufe von je 120 Sek." },
        ["OPEN CASE"] = new[] { "OPEN CASE", "KUTU AÇ", "ABRIR CAJA", "KISTE ÖFFNEN" },
        ["COLLECTION COMPLETE"] = new[] { "COLLECTION COMPLETE", "KOLEKSIYON TAMAMLANDI", "COLECCIÓN COMPLETA", "SAMMLUNG KOMPLETT" },
        ["NEED {0} COINS"] = new[] { "NEED {0} COINS", "{0} ALTIN GEREKLI", "NECESITAS {0} MONEDAS", "{0} MÜNZEN BENÖTIGT" },
        ["NEW SKIN!"] = new[] { "NEW SKIN!", "YENI KOSTÜM!", "¡NUEVO ASPECTO!", "NEUER SKIN!" },
        ["LOOK WHO YOU UNLOCKED"] = new[] { "LOOK WHO YOU UNLOCKED", "BAK KIM GELDI!", "¡MIRA A QUIÉN DESBLOQUEASTE!", "SCHAU, WEN DU FREIGESCHALTET HAST!" },
        ["UNLOCKED + EQUIPPED"] = new[] { "UNLOCKED + EQUIPPED", "AÇILDI VE SEÇILDI", "DESBLOQUEADO Y EQUIPADO", "FREIGESCHALTET UND ANGELEGT" },
        ["UNLOCK A NEW LOOK!"] = new[] { "UNLOCK A NEW LOOK!", "YENI BIR KOSTÜM AÇ!", "¡DESBLOQUEA UN ASPECTO!", "SCHALTE EINEN SKIN FREI!" },
        ["OPENING..."] = new[] { "OPENING...", "AÇILIYOR...", "ABRIENDO...", "WIRD GEÖFFNET..." },
        ["ADDED TO YOUR COLLECTION"] = new[] { "ADDED TO YOUR COLLECTION", "KOLEKSIYONUNA EKLENDI", "AÑADIDO A TU COLECCIÓN", "ZUR SAMMLUNG HINZUGEFÜGT" },
        ["CASE CANCELLED - TRY AGAIN"] = new[] { "CASE CANCELLED - TRY AGAIN", "KUTU AÇILAMADI, TEKRAR DENE", "APERTURA CANCELADA, REINTENTA", "ABGEBROCHEN, ERNEUT VERSUCHEN" },
        ["UNLOCK IT IN THE MARKET"] = new[] { "UNLOCK IT IN THE MARKET", "MARKETTEN AÇABILIRSIN", "DESBLOQUÉALO EN LA TIENDA", "IM SHOP FREISCHALTEN" },
        ["PURCHASE COMING SOON"] = new[] { "PURCHASE COMING SOON", "YAKINDA SATIŞTA", "PRÓXIMAMENTE", "BALD ERHÄLTLICH" },
        ["—  GAME IS SAFE  —"] = new[] { "—  GAME IS SAFE  —", "—  OYUN DURAKLATILDI  —", "—  PARTIDA A SALVO  —", "—  SPIEL PAUSIERT  —" },
        ["LOW AIR"] = new[] { "LOW AIR", "HAVA AZ", "POCO AIRE", "WENIG LUFT" },
        ["ENDLESS"] = new[] { "ENDLESS", "SONSUZ", "INFINITO", "ENDLOS" },
        ["LOADING..."] = new[] { "LOADING...", "YÜKLENIYOR...", "CARGANDO...", "LADEN..." },
        ["COULDN'T LOAD"] = new[] { "COULDN'T LOAD", "YÜKLENEMEDI", "ERROR DE CARGA", "LADEFEHLER" },
        ["RETRY"] = new[] { "RETRY", "TEKRAR DENE", "REINTENTAR", "ERNEUT VERSUCHEN" },
        ["GO!"] = new[] { "GO!", "BAŞLA!", "¡VAMOS!", "LOS!" },
        ["DRAG LEFT to move"] = new[] { "DRAG LEFT to move", "Sola gitmek için SOLA KAYDIR", "DESLIZA A LA IZQUIERDA para moverte", "WISCHE NACH LINKS zum Bewegen" },
        ["DRAG RIGHT to move"] = new[] { "DRAG RIGHT to move", "Sağa gitmek için SAĞA KAYDIR", "DESLIZA A LA DERECHA para moverte", "WISCHE NACH RECHTS zum Bewegen" },
        ["TAP THE BLUE BUTTON to shrink"] = new[] { "TAP THE BLUE BUTTON to shrink", "Küçülmek için MAVI DÜĞMEYE DOKUN", "TOCA EL BOTÓN AZUL para encogerte", "TIPPE AUF DIE BLAUE TASTE zum Schrumpfen" },
        ["DOUBLE TAP to fly"] = new[] { "DOUBLE TAP to fly", "Uçmak için IKI KEZ DOKUN", "TOCA DOS VECES para volar", "ZWEIMAL TIPPEN zum Fliegen" },
        ["DOUBLE TAP again to land"] = new[] { "DOUBLE TAP again to land", "Yere inmek için tekrar IKI KEZ DOKUN", "TOCA DOS VECES de nuevo para aterrizar", "Zum Landen wieder ZWEIMAL TIPPEN" },
        ["PLEASE TRY AGAIN"] = new[] { "PLEASE TRY AGAIN", "TEKRAR DENE", "INTÉNTALO DE NUEVO", "ERNEUT VERSUCHEN" },
        ["AD NOT AVAILABLE"] = new[] { "AD NOT AVAILABLE", "REKLAM YOK", "ANUNCIO NO DISPONIBLE", "KEINE WERBUNG VERFÜGBAR" },
        ["LOADING AD..."] = new[] { "LOADING AD...", "REKLAM YÜKLENIYOR...", "CARGANDO ANUNCIO...", "WERBUNG LÄDT..." },
        ["AD NOT COMPLETED"] = new[] { "AD NOT COMPLETED", "REKLAM TAMAMLANMADI", "ANUNCIO INCOMPLETO", "WERBUNG ABGEBROCHEN" },
        ["2X REWARD CLAIMED"] = new[] { "2X REWARD CLAIMED", "2X ÖDÜL ALINDI", "PREMIO DOBLE RECIBIDO", "DOPPELTE BELOHNUNG ERHALTEN" },
        ["REWARD ALREADY CLAIMED"] = new[] { "REWARD ALREADY CLAIMED", "ÖDÜL ZATEN ALINDI", "PREMIO YA RECIBIDO", "BELOHNUNG BEREITS ERHALTEN" },
        ["RUN TO EARN REWARDS"] = new[] { "RUN TO EARN REWARDS", "ÖDÜL KAZANMAK IÇIN KOŞ", "CORRE PARA GANAR PREMIOS", "LAUFE FÜR BELOHNUNGEN" },
        ["Watch an ad to claim 2x reward"] = new[] { "Watch an ad to claim 2x reward", "Ödülü ikiye katlamak için reklam izle", "Mira un anuncio para duplicar el premio", "Sieh Werbung für die doppelte Belohnung" },
        ["KEEP GOING"] = new[] { "KEEP GOING", "KOŞMAYA DEVAM ET", "SIGUE CORRIENDO", "LAUF WEITER" },
        ["WATCH AN AD TO CONTINUE"] = new[] { "WATCH AN AD TO CONTINUE", "DEVAM ETMEK IÇIN REKLAM IZLE", "MIRA UN ANUNCIO PARA SEGUIR", "ZUM WEITERSPIELEN WERBUNG ANSEHEN" },
        ["YOUR DATA"] = new[] { "YOUR DATA", "VERİLERİN", "TUS DATOS", "DEINE DATEN" },
        ["Balloon Dog stores mission progress, high scores, coins, gems, owned skins, the selected skin and settings on this device."] = new[] { "Balloon Dog stores mission progress, high scores, coins, gems, owned skins, the selected skin and settings on this device.", "Balloon Dog görev ilerlemeni, rekorlarInI, altInlarInI, elmaslarInI, sahip olduğun kostümleri, seçili kostümünü ve ayarlarInI bu cihazda saklar.", "Balloon Dog guarda en este dispositivo tu progreso en misiones, récords, monedas, gemas, aspectos obtenidos, aspecto elegido y ajustes.", "Balloon Dog speichert Missionsfortschritt, Rekorde, Münzen, Juwelen, vorhandene Skins, den gewählten Skin und Einstellungen auf diesem Gerät." },
        ["Leaderboards use a Unity guest ID. Joining shares your nickname, score and skin publicly. Run time and distance are sent to validate scores."] = new[] { "Leaderboards use a Unity guest ID. Joining shares your nickname, score and skin publicly. Run time and distance are sent to validate scores.", "Sıralama Unity misafir kimliği kullanır. Katılırsan takma adın, skorun ve kostümün herkese görünür. Süre ve mesafe doğrulama için gönderilir.", "La clasificación usa un ID de invitado de Unity. Al unirte se publican tu alias, puntos y aspecto. Se envían tiempo y distancia para validar la partida.", "Die Rangliste nutzt eine Unity-Gast-ID. Bei Teilnahme sind Name, Punkte und Skin öffentlich. Zeit und Strecke werden zur Prüfung gesendet." },
        ["Deleting the app or clearing its local data may remove your saved progress."] = new[] { "Deleting the app or clearing its local data may remove your saved progress.", "UygulamayI silersen veya yerel verilerini temizlersen kayItlI ilerlemeni kaybedebilirsin.", "Si eliminas la aplicación o borras sus datos locales, puedes perder tu progreso.", "Wenn du die App oder ihre lokalen Daten löschst, kannst du deinen Spielstand verlieren." },
        ["Privacy notice • Updated December 15, 2026"] = new[] { "Privacy notice • Updated December 15, 2026", "Gizlilik bildirimi • Güncelleme 15 AralIk 2026", "Privacidad • Actualizado el 15 de diciembre de 2026", "Datenschutz • Aktualisiert am 15. Dezember 2026" },
        ["AVAILABLE"] = new[] { "AVAILABLE", "ALINABILIR", "DISPONIBLE", "VERFÜGBAR" },
        ["KEEP RUNNING"] = new[] { "KEEP RUNNING", "KOŞMAYA DEVAM", "SIGUE CORRIENDO", "LAUF WEITER" },
        ["ALL SKINS ARE OWNED"] = new[] { "ALL SKINS ARE OWNED", "TÜM KOSTÜMLER SENIN", "YA TIENES TODOS LOS ASPECTOS", "DU HAST ALLE SKINS" },
        ["NOT ENOUGH GEMS"] = new[] { "NOT ENOUGH GEMS", "YETERSIZ ELMAS", "FALTAN GEMAS", "ZU WENIG JUWELEN" },
        ["COIN LIMIT REACHED"] = new[] { "COIN LIMIT REACHED", "ALTIN LIMITINE ULASILDI", "LÍMITE DE MONEDAS", "MÜNZLIMIT ERREICHT" },
        ["NOT ENOUGH COINS"] = new[] { "NOT ENOUGH COINS", "YETERSIZ ALTIN", "FALTAN MONEDAS", "ZU WENIG MÜNZEN" },
        ["CASE COULD NOT BE OPENED"] = new[] { "CASE COULD NOT BE OPENED", "KUTU AÇILAMADI", "NO SE PUDO ABRIR LA CAJA", "KISTE NICHT GEÖFFNET" },
        ["USE THE MARKET REWARD WHEEL"] = new[] { "USE THE MARKET REWARD WHEEL", "MARKETTEKI ÇARKI ÇEVIR", "GIRA LA RULETA DE LA TIENDA", "DREH DAS RAD IM SHOP" },
        ["ONE OPENING"] = new[] { "ONE OPENING", "BIR KUTU", "UNA CAJA", "EINE KISTE" },
        ["BONUS"] = new[] { "BONUS", "BONUS", "EXTRA", "BONUS" },
    };

    public static bool HasTranslation(string key) =>
        !string.IsNullOrEmpty(key) && Labels.ContainsKey(key);

    public static string Translate(string key) =>
        Labels.TryGetValue(key, out string[] row) ? row[Instance.Current] : key;

    public static string Format(string key, object value) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, Translate(key), value);

    public string PreprocessText(string text)
    {
        if (string.IsNullOrEmpty(text) || Current == 0) return text;
        if (text == "AD NOT COMPLETED — TRY AGAIN") return Translate("AD NOT COMPLETED") + " — " + Translate("RETRY");
        if (text == "AD UNAVAILABLE — TRY AGAIN") return Translate("AD NOT AVAILABLE") + " — " + Translate("RETRY");
        if (Labels.TryGetValue(text, out string[] row)) return row[Current];
        if (text == "+5 GEMS") return "+5 " + Translate("GEMS");
        if (text.StartsWith("•  ", System.StringComparison.Ordinal) && text.EndsWith("  •", System.StringComparison.Ordinal) && text.Length > 6)
            return "•  " + Translate(text.Substring(3, text.Length - 6)) + "  •";
        if (text.StartsWith("BEST  ", System.StringComparison.Ordinal))
            return Translate("BEST") + text.Substring(4);
        if (text.StartsWith("EQUIPPED  •  ", System.StringComparison.Ordinal))
            return Translate("EQUIPPED") + "  •  " + Translate(text.Substring("EQUIPPED  •  ".Length));
        return CurrentCode == "tr" ? text.Replace('ı', 'I') : text;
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
            Vector2 position = new Vector2(i % 2 == 0 ? -235 : 235, firstRowY - rowSpacing * (i / 2));
            Button option = CreatePauseActionButton(panel, "Language" + i, BalloonDogLanguage.Names[i],
                null, "SettingsUI/Blue", position, optionSize, Cyan, MenuBlue,
                () => SelectLanguage(index), 46, 0);
            TMP_Text caption = option.GetComponentInChildren<TMP_Text>(true);
            caption.rectTransform.sizeDelta = new Vector2(408, 116);
            caption.fontSizeMin = 22;
            languageFaces.Add(option.GetComponent<Image>());
        }
        Button russian = CreatePauseActionButton(panel, "LanguageRussian", "Russian", null, "SettingsUI/Blue",
            new Vector2(0, firstRowY - 2 * rowSpacing), optionSize, Cyan, MenuBlue, null, 46, 0);
        russian.interactable = false;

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
        float available = label.rectTransform.rect.width;
        if (label.transform.parent.name == "MarketClose" || label.transform.parent.name == "MarketSkins")
            available = 308f;
        if (available > 0 && label.preferredWidth > available)
            label.fontSize = Mathf.Max(14, Mathf.FloorToInt(label.fontSize * available / label.preferredWidth));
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
        RefreshResultTitleArtwork();
        foreach (HoldShrinkButton shrink in Object.FindObjectsByType<HoldShrinkButton>(FindObjectsInactive.Include))
            shrink.RefreshArtwork();
        ShowLanguages(false);
    }
}

