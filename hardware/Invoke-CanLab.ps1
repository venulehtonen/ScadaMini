param([ValidateRange(-40, 210)][int[]]$TemperatureC = @(35, 85, 95))
$canId = 0x18FEEE00
foreach ($temperature in $TemperatureC) {
    $payload = [byte[]]@(($temperature + 40), 255, 255, 255, 255, 255, 255, 255)
    $pgn = ($canId -shr 8) -band 0x3FFFF
    $decoded = [int]$payload[0] - 40
    '{0:X8}#{1} PGN={2} SPN=110 temperatureC={3}' -f $canId, (
        [BitConverter]::ToString($payload).Replace('-', '')), $pgn, $decoded
}
