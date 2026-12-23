# Balloon Dog sıralamasını yayımlama

Oyun mevcut Unity Cloud projesinin production ortamını kullanır. Bağlantıyı değiştirmeden, bu projede yayımlama yetkisi olan bir hesapla Unity Hub üzerinden açın.

1. Unity Deployment penceresinde doğru proje ve ortamı doğrulayın. Assets/Leaderboards altındaki balloon_global.lb, balloon_weekly.lb ve BalloonScores.ccmr öğelerini seçin. Haftalık tablonun ilk sıfırlama tarihi geçmişse bir sonraki pazartesi 00.00 UTC olarak güncelleyin. Zamanlama her pazartesi devam eder.
2. İki tabloyu ve C# modülünü yayımlayın. Modül .NET 9 hedefler. Oyunun kullandığı çağrı BalloonScores / Submit şeklindedir.
3. CloudCode/BalloonScores.ac içindeki üç kuralı aynı ortamın mevcut Access Control kurallarına ekleyin. Diğer kuralları koruyun. İki kural mevcut tabloları hedefler. Genel kural, ileride eklenecek tablolar dahil tüm Leaderboards hizmetinde oyuncuların doğrudan yazmasını engeller. Modül servis kimliğiyle yazar.
4. İki ayrı misafir profiliyle takma ad seçin ve koşuları bitirin. İki tabloda da sıralamayı, düşük skorun rekoru değiştirmediğini ve istemciden doğrudan yazmanın reddedildiğini doğrulayın. Bağlantıyı kesip bir rekor kırın ve tekrar bağlanınca kuyruğun boşalmasını sınayın.

Sunucu süre, mesafe ve puan tutarlılığını denetler. Cihazdan gelen bir koşunun gerçekten oynandığını kanıtlamaz. Yeni skorlar katılım sonrasında eşitlenir. Güncellemeden önceki cihaz rekoru doğrulanabilir koşu bilgisi içermediğinden yalnızca cihazda gösterilir.

## Verilerimi Sil düğmesini etkinleştirme

1. Unity Dashboard'da bu projeye özel bir servis hesabı oluşturun. Aktif sıralama puanlarını silmek için `live_ops.leaderboards.scores.delete` yetkisini sağlayın. Anahtar kimliğini ve gizli değerini yalnızca Unity Secret Manager'a kaydedin. Oyuna veya Git'e koymayın.
2. Hedef ortamda `BALLOON_DELETE_KEY` anahtarına servis hesabının key ID değerini, `BALLOON_DELETE_SECRET` anahtarına secret değerini girin. Cloud Code'un bu iki değeri okuyabildiğini doğrulayın.
3. Unity Deployment penceresinde yalnızca `Assets/Leaderboards/BalloonScores.ccmr` modülünü seçin. Önce bir test ortamında yayımlayın. Test sürümünü de aynı ortama bağlayın. Mevcut sıralamaları veya erişim kurallarını sıfırlamayın.
4. İki geçici misafirle deneyin. İlk oyuncuyla iki onay ekranında da vazgeçmeyi deneyin. Ardından silmeyi tamamlayın. Eski kimliğin Authentication'dan, balloon_progress_v1 kaydının Cloud Save'den ve iki aktif tablodaki puanların sıralamadan kalktığını doğrulayın. Yeni kimlik ve başlangıç bakiyesini, ikinci oyuncunun değişmediğini kontrol edin. Sıralamaya hiç katılmamış bir misafirle de deneyin.
5. Testler geçince production ortamında da sırları ayarlayıp modülü yayımlayın. Güncel oyun sürümünü bundan sonra dağıtın.

İşlem yalnızca isteği yapan oyuncunun aktif sıralamalarını ve varsayılan Cloud Save verisini hedefler. Kimliği istemci Unity Authentication üzerinden siler. Cihazdaki oyun tercihleri de sıfırlanır. Haftalık arşivlere bu API erişmez. Silme sırasında bağlantı koparsa oyun eşitlemeyi durdurur ve tekrar dener. Eski kimlik doğrulanamazsa otomatik işlem beklemede kalır. Destek için Gizlilik ekranındaki e-posta adresini kullanın.

[Unity Leaderboards Admin API](https://docs.unity.com/en-us/oas-leaderboards-admin/1.0.0) · [Unity Cloud Code](https://docs.unity.com/en-us/cloud-code/modules/how-to-guides/unity-services-integration)
