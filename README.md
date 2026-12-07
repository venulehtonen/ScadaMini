# ScadaMini

ScadaMini är ett Windowsprojekt för övervakning och styrning av en simulerad fläkt. FanApp håller fläktens tillstånd och erbjuder ett lokalt REST-API. HMI i WPF visar status och skickar kommandon. HMI:t i WinUI 3 visar livevärden och anslutningsstatus.

## Kör lokalt

Du behöver Windows och en .NET 8 SDK eller en senare SDK som kan bygga projekt med målet `net8.0-windows`.

1. Öppna en terminal i repots rot och starta FanApp.

   ```powershell
   dotnet run --project FanApp/FanApp.csproj
   ```

2. Öppna en andra terminal i samma katalog och starta HMI.

   ```powershell
   dotnet run --project HMI/HMI/HMI.csproj
   ```

3. Öppna **Home** i HMI och kontrollera att **Connected** visar `True`. Prova **Toggle Fan** och hastighetsreglaget.

FanApp lyssnar som standard på `http://localhost:5001`. Om FanApps `settings.json` anger en annan port, sätt motsvarande adress med `$env:FanApp__BaseUrl = "http://localhost:5002"` i HMI-terminalen innan du startar HMI.

## Arkitektur i fas 1

```mermaid
flowchart LR
    HMI["HMI · WPF"] --> API["ScadaMini.Client · MVVM och REST-klient"]
    WINUI["ScadaMini.WinUI · WinUI 3"] --> API
    API -->|REST på localhost| REST["FanApp · RestServer"]
    REST --> FAN["IFanController · FanController"]
    WINDOW["FanApp · WPF-fönster"] --> FAN
```

- **ScadaMini.Client** delar `HomeViewModel`, `DeviceStatus` och REST-klienten mellan WPF och WinUI 3. `IDeviceApi` är gränssnittet till HTTP-klienten.
- **FanApp** registrerar en delad `IFanController` i sin DI-container. REST-servern och WPF-fönstret får samma instans via sina konstruktorer. Tjänsten hanterar start, stopp och hastighetsgränser.
- **Larmvyn** har en separat SignalR-klient som försöker ansluta till `http://localhost:5080/hmi`. FanApps REST-server på port 5001 tillhandahåller fläktstyrningen.

## REST-API

| Metod | Sökväg | JSON-body | Svar vid framgång |
|---|---|---|---|
| GET | `/status` | — | Aktuellt tillstånd |
| POST | `/lamp` | `{"on":true}` | Tillstånd efter start eller stopp |
| POST | `/fan/speed` | `{"value":65}` | Tillstånd efter hastighetsändring |
| GET | `/diagnostics` | — | Larmhistorik och senaste fläkttest |
| POST | `/diagnostics/fan-test` | — | Resultat från ett nytt fläkttest |

Tillståndet innehåller `LampOn`, `FanSpeed`, `CurrentTemp` och `LastUpdated`. Hastigheten anges i procent. Start från noll sätter hastigheten till 30 procent. Stopp bevarar den inställda hastigheten.

FanApp uppdaterar den simulerade motortemperaturen ungefär en gång per sekund. Temperaturen närmar sig 95 °C utan kylning och 35 °C när fläkten kör på full hastighet. Mellanvärden beror på fläkthastigheten.

REST-svaret innehåller även `ActiveFaultCodes`, en lista över aktiva simulerade fel. `SIM-001` visas vid 85 °C eller högre. `SIM-002` visas när fläkten är påslagen med hastigheten 0 %. En kod försvinner ur listan när dess villkor upphör.

Öppna **Diagnostik** i WinUI och välj **Kör fläkttest** för att kontrollera simulerad rotation vid 30, 65 och 100 procent samt vid stopp. FanApp återställer fläktens tidigare läge efter testet. Välj **Uppdatera** för att hämta de senaste larmövergångarna. FanApp håller de senaste 100 larmhändelserna och det senaste testresultatet i minnet under körningen.

WinUI sparar hämtade fläkttest som diagnostikrapporter i SQLite under `%LOCALAPPDATA%\ScadaMini\diagnostics.db`. Välj en rapport under **Sparade fläkttest** för att se mätningarna, även om FanApp är avstängd eller WinUI har startats om. Ett nytt fläkttest kräver anslutning till FanApp.

## Starta WinUI 3

Starta FanApp enligt instruktionerna ovan. Kör sedan `dotnet run --project ScadaMini.WinUI/ScadaMini.WinUI.csproj` på en x64-maskin. Projektet körs utan MSIX och inkluderar Windows App SDK-runtime i byggutdata.

**Översikt** visar fläktläge, hastighet, temperatur, tillståndets tidsstämpel och anslutningsstatus. **Anslutning** visar aktiv adress och eventuella anslutningsfel. WinUI använder också miljövariabeln `FanApp__BaseUrl`. Vid ett avbrott fortsätter appen att försöka läsa status och visar den senast mottagna avläsningen tillsammans med frånkopplingsstatus.

## Tester

```powershell
dotnet test ScadaMini.sln
```

`FanApp.Tests` täcker fläktlogik, simulering och felkoder. Integrationstesterna kör en lokal FanApp REST-server och en tillfällig SQLite-databas för att verifiera sparade rapporter, anslutningsavbrott och återanslutning. GitHub Actions bygger lösningen och kör testerna på Windows vid push och pull request.

## Färdplan

1. **Befintlig kod** – REST, separerad fläktlogik, gränssnitt, DI, xUnit och arkitekturdokumentation.
2. **WinUI 3** – återanvänd modeller och MVVM, lägg till navigation, dashboard, live-data och anslutningsstatus.
3. **Fordonsdiagnostik** – simulera motor, temperatur och felkoder. Lägg till fläkttest och larmhistorik.
4. **Offline och testning** – spara rapporter i SQLite och testa avbrott, integrationer och Windows-build i GitHub Actions.
5. **Hårdvara** – utforska ECU, CAN och J1939. Anslut ESP32 via USB Serial och bygg en isolerad CAN-labbsimulering.
6. **AWS och webb** – bygg ett ASP.NET Core API, lagra rapporter i S3, synkronisera offlinearbete och visa rapporthistorik på webben. Dokumentera och spela in en demo.
