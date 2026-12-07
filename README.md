# ScadaMini

ScadaMini är ett Windowsbaserat labbprojekt för styrning, övervakning och diagnostik av en simulerad fläkt. Följ fläktens temperatur och larm live, kör ett komponenttest och öppna resultatet offline. När rapporttjänsten blir tillgänglig synkar WinUI sparade rapporter så att de även kan visas i en webbläsare.

[WinUI-demo (MP4)](docs/winui-demo.mp4) · [Hårdvarulabb](docs/hardware.md) · [Rapporttjänst och S3](docs/reports.md)

## Kör lokalt

Du behöver Windows x64 och .NET 8 SDK eller en senare SDK som stöder .NET 8. Kör kommandona från repots rot, vart och ett i ett eget PowerShell-fönster.

1. Starta FanApp. Den simulerar motor, temperatursensor och fläkt och lyssnar på port 5001.

   ```powershell
   dotnet run --project FanApp/FanApp.csproj
   ```

2. Starta WinUI och öppna **Översikt** för att se anslutningsstatus och livevärden. Välj **Diagnostik → Kör fläkttest** för att skapa en rapport. Sätt adressen nedan före start om du vill aktivera synk.

   ```powershell
   $env:Reports__BaseUrl = 'http://localhost:5090'
   dotnet run --project ScadaMini.WinUI/ScadaMini.WinUI.csproj
   ```

3. Starta rapporttjänsten och öppna [rapporthistoriken](http://localhost:5090). Om du startar tjänsten efter att ha kört fläkttestet visas rapporten efter nästa synkförsök och en uppdatering av webbsidan.

   ```powershell
   dotnet run --project ScadaMini.Reports/ScadaMini.Reports.csproj -- --urls http://localhost:5090
   ```

Det finns även ett WPF-HMI. Öppna **Home** och använd **Toggle Fan** och hastighetsreglaget för att styra FanApp.

```powershell
dotnet run --project HMI/HMI/HMI.csproj
```

Sätt `FanApp__BaseUrl` i klientens PowerShell-fönster om FanApp använder en annan port. WinUI sparar rapporter i `%LOCALAPPDATA%\ScadaMini\diagnostics.db`. Rapporttjänsten använder en egen SQLite-databas som standard och kan konfigureras för S3. [Konfiguration och demoflöde](docs/reports.md)

## Arkitektur

```mermaid
flowchart LR
    WPF["HMI · WPF"] --> Client["ScadaMini.Client · MVVM och REST-klient"]
    WinUI["WinUI 3"] --> Client
    Client -->|REST 5001| Fan["FanApp · simulering och diagnostik"]
    WinUI --> Local["SQLite · lokala rapporter"]
    Local -->|Synk via WinUI| Reports["ASP.NET Core · rapport-API"]
    Web["Webbhistorik"] --> Reports
    Reports --> Store["SQLite eller AWS S3"]
```

FanApp delar ett `IFanController` mellan det egna WPF-fönstret och REST-servern via dependency injection. HMI och WinUI återanvänder klientens statusmodell, REST-klient och `HomeViewModel`. Det äldre WPF-HMI:ts SignalR-larmvy använder en separat tjänst på port 5080.

Komponenttestet kör fläkten vid 30, 65 och 100 procent samt vid stopp och återställer sedan fläktens tidigare läge. FanApp registrerar `SIM-001` vid minst 85 °C och `SIM-002` om fläkten är påslagen men saknar rotation. WinUI kan visa tidigare sparade fläkttest även efter omstart och när FanApp är avstängd. Rapport-API:t använder rapportens nyckel för att undvika dubbletter vid nya synkförsök.

De ursprungliga projektskisserna finns här. [Övre delen](Project%20diagrams/Screenshot%202026-12-07%20012805.png) · [Nedre delen](Project%20diagrams/Screenshot%202026-12-07%20012824.png)

## API

| Tjänst | Metod | Sökväg | Funktion |
| --- | --- | --- | --- |
| FanApp | GET | `/status` | Fläktläge, hastighet, temperatur, aktiva larm och tidsstämpel |
| FanApp | POST | `/lamp` | Starta eller stoppa fläkten med `{"on":true}` eller `{"on":false}` |
| FanApp | POST | `/fan/speed` | Ställ in hastigheten med exempelvis `{"value":65}` |
| FanApp | GET | `/diagnostics` | Hämta larmhistorik och senaste testresultat |
| FanApp | POST | `/diagnostics/fan-test` | Kör ett nytt fläkttest |
| Rapporter | GET | `/api/reports` | Hämta sparade rapporter |
| Rapporter | PUT | `/api/reports/{key}` | Spara en rapport från WinUI |

## Tester och verifiering

```powershell
dotnet test ScadaMini.sln
```

Windows-workflowen bygger lösningen och kör testerna vid push och pull request. Den lokala verifieringen omfattar 20 tester samt en körning där ett nytt fläkttest sparades offline och synkades till webbhistoriken när rapporttjänsten startade. [Terminaldemo med CAN och rapport-API](docs/demo.cast)

Det fristående ESP32-labbet har firmware för DS18B20 och LED, ett USB-serietest och en isolerad J1939-temperatursimulering. CAN-simuleringen är verifierad lokalt. Test med fysisk ESP32 och test mot en riktig S3-bucket återstår. [Koppling och labbkommandon](docs/hardware.md) · [S3-konfiguration](docs/reports.md)
