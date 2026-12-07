# ScadaMini

ScadaMini är ett Windowsprojekt för övervakning och styrning av en simulerad fläkt. FanApp håller fläktens tillstånd och erbjuder ett lokalt REST-API. HMI visar status och skickar start-, stopp- och hastighetskommandon. Båda apparna använder WPF i fas 1.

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

Arkitekturen nedan beskriver fas 1-arbetet i utvecklingskopian.

```mermaid
flowchart LR
    HMI["HMI · WPF och MVVM"] --> API["DeviceApi · HTTP-klient"]
    API -->|REST på localhost| REST["FanApp · RestServer"]
    REST --> FAN["IFanController · FanController"]
    WINDOW["FanApp · WPF-fönster"] --> FAN
```

- **HMI** använder `HomeViewModel` för att läsa status regelbundet och hantera kommandon. `IDeviceApi` är gränssnittet till HTTP-klienten.
- **FanApp** registrerar en delad `IFanController` i sin DI-container. REST-servern och WPF-fönstret får samma instans via sina konstruktorer. Tjänsten hanterar start, stopp och hastighetsgränser.
- **Larmvyn** har en separat SignalR-klient som försöker ansluta till `http://localhost:5080/hmi`. FanApps REST-server på port 5001 tillhandahåller fläktstyrningen.

## REST-API

| Metod | Sökväg | JSON-body | Svar vid framgång |
|---|---|---|---|
| GET | `/status` | — | Aktuellt tillstånd |
| POST | `/lamp` | `{"on":true}` | Tillstånd efter start eller stopp |
| POST | `/fan/speed` | `{"value":65}` | Tillstånd efter hastighetsändring |

Tillståndet innehåller `LampOn`, `FanSpeed`, `CurrentTemp` och `LastUpdated`. Hastigheten anges i procent. Start från noll sätter hastigheten till 30 procent. Stopp bevarar den inställda hastigheten.

## Tester

```powershell
dotnet test ScadaMini.sln
```

`FanApp.Tests` innehåller sju xUnit-testfall för start från noll, hastigheter inom och utanför intervallet 0–100 samt stopp med bibehållen hastighet.

## Färdplan

1. **Befintlig kod** – REST, separerad fläktlogik, gränssnitt, DI, xUnit och arkitekturdokumentation.
2. **WinUI 3** – återanvänd modeller och MVVM, lägg till navigation, dashboard, live-data och anslutningsstatus.
3. **Fordonsdiagnostik** – simulera motor, temperatur och felkoder. Lägg till fläkttest och larmhistorik.
4. **Offline och testning** – spara rapporter i SQLite och testa avbrott, integrationer och Windows-build i GitHub Actions.
5. **Hårdvara** – utforska ECU, CAN och J1939. Anslut ESP32 via USB Serial och bygg en isolerad CAN-labbsimulering.
6. **AWS och webb** – bygg ett ASP.NET Core API, lagra rapporter i S3, synkronisera offlinearbete och visa rapporthistorik på webben. Dokumentera och spela in en demo.
