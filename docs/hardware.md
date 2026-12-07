# Fas 5 – Hårdvarulabb

En ECU är en elektronisk styrenhet. CAN är bussen som styrenheter använder för att utbyta ramar. J1939 anger bland annat hur det utökade 29-bitars-ID:t identifierar en parametergrupp (PGN) och hur mottagaren tolkar signalerna (SPN).

## ESP32 och USB Serial

Labbet använder en klassisk ESP32 Dev Module, en DS18B20 i treledarläge och en extern LED. Kontrollera stiften på just din sensor och ditt kort innan du matar kretsen.

| Del | Anslutning |
|---|---|
| DS18B20 VDD och GND | ESP32 3,3 V och GND |
| DS18B20 DQ | GPIO 4, med 4,7 kΩ mellan DQ och 3,3 V |
| LED | GPIO 18 via 330 Ω till anoden, katoden till GND |

1. Installera Arduino ESP32-kortstödet och biblioteken OneWire och DallasTemperature i Arduino IDE.
2. Öppna [ScadaMiniLab.ino](../hardware/ScadaMiniLab/ScadaMiniLab.ino), välj ditt kort och dess USB-port och ladda upp sketchen. Stäng seriemonitorn innan du kör labbtestet.
3. Lista portar med `[System.IO.Ports.SerialPort]::GetPortNames()` i Windows PowerShell. Byt `COM3` till ESP32-porten och kör:

   ```powershell
   .\hardware\Test-Serial.ps1 -Port COM3 -LedPercent 65
   ```

ESP32 svarar med en JSON-rad per kommando vid 115200 baud. `LED 65` ger den inställda ljusstyrkan och `TEMP` ger sensorns temperatur i Celsius. Testskriptet stänger av LED:n efter mätningen. Dra ur sensorn med matningen avstängd och upprepa testet för att kontrollera svaret `sensor_disconnected`. USB-labbet körs fristående från FanApps simulerade motor.

[Espressifs PWM-dokumentation](https://docs.espressif.com/projects/arduino-esp32/en/latest/api/ledc.html)

## Isolerad CAN-simulering

```powershell
.\hardware\Invoke-CanLab.ps1 -TemperatureC 35,85,95
```

Skriptet skapar syntetiska 8-bytesramar i minnet och läser tillbaka kylvätsketemperaturen. Det använder ingen CAN-adapter eller fysisk buss. Ramen `18FEEE00#7DFFFFFFFFFFFFFF` har PGN 65262 (ET1). Byte 1 är SPN 110. Råvärdet `0x7D` är 125 och motsvarar 85 °C efter offset på −40 °C. Övriga byte är markerade som ej tillgängliga.

[Vector J1939-exempel](https://certification.vector.com/mod/page/view.php?id=269)
