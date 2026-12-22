# Balloon Dog sıralamasını yayımlama

Oyun mevcut Unity Cloud projesinin production ortamını kullanır. Bağlantıyı değiştirmeden, bu projede yayımlama yetkisi olan bir hesapla Unity Hub üzerinden açın.

1. Unity Deployment penceresinde doğru proje ve ortamı doğrulayın. Assets/Leaderboards altındaki balloon_global.lb, balloon_weekly.lb ve BalloonScores.ccmr öğelerini seçin. Haftalık tablonun ilk sıfırlama tarihi geçmişse bir sonraki pazartesi 00.00 UTC olarak güncelleyin. Zamanlama her pazartesi devam eder.
2. İki tabloyu ve C# modülünü yayımlayın. Modül .NET 9 hedefler. Oyunun kullandığı çağrı BalloonScores / Submit şeklindedir.
3. CloudCode/BalloonScores.ac içindeki üç kuralı aynı ortamın mevcut Access Control kurallarına ekleyin. Diğer kuralları koruyun. İki kural mevcut tabloları hedefler. Genel kural, ileride eklenecek tablolar dahil tüm Leaderboards hizmetinde oyuncuların doğrudan yazmasını engeller. Modül servis kimliğiyle yazar.
4. İki ayrı misafir profiliyle takma ad seçin ve koşuları bitirin. İki tabloda da sıralamayı, düşük skorun rekoru değiştirmediğini ve istemciden doğrudan yazmanın reddedildiğini doğrulayın. Bağlantıyı kesip bir rekor kırın ve tekrar bağlanınca kuyruğun boşalmasını sınayın.

Sunucu süre, mesafe ve puan tutarlılığını denetler. Cihazdan gelen bir koşunun gerçekten oynandığını kanıtlamaz. Yeni skorlar katılım sonrasında eşitlenir. Güncellemeden önceki cihaz rekoru doğrulanabilir koşu bilgisi içermediğinden yalnızca cihazda gösterilir.
