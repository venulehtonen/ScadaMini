param(
    [Parameter(Mandatory)][string]$Port,
    [ValidateRange(0, 100)][int]$LedPercent = 30
)
$ErrorActionPreference = 'Stop'
$serial = [System.IO.Ports.SerialPort]::new($Port, 115200)
$serial.ReadTimeout = 3000
$serial.WriteTimeout = 1000

function Read-Response([string]$Command) {
    $serial.WriteLine($Command)
    $response = $serial.ReadLine() | ConvertFrom-Json
    if ($response.error) { throw $response.error }
    $response
}

try {
    $serial.Open()
    Start-Sleep -Seconds 2
    $serial.DiscardInBuffer()
    try {
        Read-Response "LED $LedPercent"
        Read-Response 'TEMP'
    } finally {
        $serial.WriteLine('LED 0')
    }
} finally {
    $serial.Dispose()
}
