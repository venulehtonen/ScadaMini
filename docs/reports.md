# Fas 6 – Rapporthistorik och synk

WinUI sparar fläkttestet i sin lokala SQLite-databas. Om `Reports__BaseUrl` är satt skickar WinUI sparade rapporter till rapport-API:t ungefär var tionde sekund när appen körs. Rapporten stannar kvar lokalt och skickas om vid fel. Efter en omstart kan klienten skicka äldre rapporter igen. API:t sparar varje rapportnyckel en gång i både SQLite och S3.

## Lokal körning

Starta rapporttjänsten i ett eget terminalfönster.

```powershell
dotnet run --project ScadaMini.Reports -- --urls http://localhost:5090
```

Startsidan på `http://localhost:5090` visar rapporter från tjänsten. Tjänsten använder som standard `%LOCALAPPDATA%\ScadaMini\web-reports.db`. WinUI använder sedan tidigare `diagnostics.db`. Sätt `Reports__Database` om du vill köra rapporttjänsten med en separat testdatabas på en annan plats.

Starta FanApp enligt README. Starta sedan WinUI från en terminal där du satt adressen till rapporttjänsten.

```powershell
$env:Reports__BaseUrl = 'http://localhost:5090'
dotnet run --project ScadaMini.WinUI/ScadaMini.WinUI.csproj
```

## S3

Använd en befintlig privat bucket. Sätt bucket och region i terminalen där du startar rapporttjänsten.

```powershell
$env:Reports__Bucket = 'din-privata-bucket'
$env:Reports__Region = 'eu-north-1'
dotnet run --project ScadaMini.Reports -- --urls http://localhost:5090
```

AWS SDK använder tjänstens AWS-identitet. Identiteten behöver `s3:ListBucket` för bucketen och `s3:GetObject` samt `s3:PutObject` under `diagnostics/*`. Klienten ansluter till rapporttjänsten och behöver inga AWS-nycklar. API:t är avsett för den lokala demon och körs på loopback enligt kommandot ovan. För extern drift behöver det autentisering och HTTPS.

[S3-villkor för unika objekt](https://docs.aws.amazon.com/AmazonS3/latest/userguide/conditional-writes.html)

## Projektets demoflöde

1. Börja med rapporttjänsten avstängd. Kör fläkttestet i WinUI och öppna det sparade resultatet.
2. Starta om WinUI medan rapporttjänsten fortfarande är avstängd. Öppna samma sparade rapport.
3. Starta rapporttjänsten och uppdatera webbsidan efter nästa synkförsök. Expandera rapporten så att de fyra mätstegen visas.
4. Starta om WinUI igen och uppdatera sidan. Samma rapport ska fortfarande visas en gång.
5. Kör CAN-simuleringen och visa hur ramens temperaturbyte avkodas. Visa ESP32-serietestet om labbkretsen är ansluten.

Den [inspelade terminaldemon](demo.cast) visar CAN-simuleringen och ett lokalt API-test där samma testrapport skickas två gånger och sparas en gång. Spela upp den med `asciinema play docs/demo.cast`.

[WinUI-demon (MP4)](winui-demo.mp4) använder skärmbilder från en verifierad lokal körning. Den visar livevärden, sparat fläkttest, rapporten efter omstart utan FanApp och webbhistoriken efter automatisk synk. Sätt `ScadaMini__DataDirectory` före start om du vill köra WinUI med en separat lokal datamapp under demon.
