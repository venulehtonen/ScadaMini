#include <OneWire.h>
#include <DallasTemperature.h>

constexpr int SensorPin = 4;
constexpr int LedPin = 18;
OneWire wire(SensorPin);
DallasTemperature sensor(&wire);

void setup() {
  Serial.begin(115200);
  Serial.setTimeout(150);
  sensor.begin();
  pinMode(LedPin, OUTPUT);
  analogWrite(LedPin, 0);
}

void loop() {
  if (!Serial.available()) return;
  String command = Serial.readStringUntil('\n');
  command.trim();

  if (command == "TEMP") {
    sensor.requestTemperatures();
    float temperature = sensor.getTempCByIndex(0);
    if (temperature == DEVICE_DISCONNECTED_C) {
      Serial.println("{\"error\":\"sensor_disconnected\"}");
    } else {
      Serial.printf("{\"temperatureC\":%.2f}\n", temperature);
    }
    return;
  }

  if (command.startsWith("LED ")) {
    String value = command.substring(4);
    if (value.length() >= 1 && value.length() <= 3 &&
        value.indexOf(' ') == -1) {
      char* end;
      long percent = strtol(value.c_str(), &end, 10);
      if (*end == '\0' && percent >= 0 && percent <= 100) {
        analogWrite(LedPin, percent * 255 / 100);
        Serial.printf("{\"ledPercent\":%ld}\n", percent);
        return;
      }
    }
  }

  Serial.println("{\"error\":\"invalid_command\"}");
}
