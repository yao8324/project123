$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root 'voice_raw'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$json = [System.IO.File]::ReadAllText((Join-Path $root 'voice_lines.json'), [System.Text.Encoding]::UTF8)
$lines = $json | ConvertFrom-Json

$format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(44100, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
foreach ($line in $lines) {
  $s = New-Object System.Speech.Synthesis.SpeechSynthesizer
  try {
    $s.SelectVoice($line.voice)
    $s.Rate = [int]$line.rate
    $file = Join-Path $out ($line.id + '.wav')
    $s.SetOutputToWaveFile($file, $format)
    $s.Speak($line.text)
    $s.SetOutputToNull()
    Write-Output ("OK " + $line.id + " " + (Get-Item $file).Length)
  } finally {
    $s.Dispose()
  }
}
