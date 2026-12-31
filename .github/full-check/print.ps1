# Writes pictures into the log, because the log is all I can read from here.
param([string[]]$Files)
foreach ($file in $Files) {
  if (-not (Test-Path "shots\$file.png")) { Write-Output "no picture $file"; continue }
  $text = [Convert]::ToBase64String([IO.File]::ReadAllBytes("$pwd\shots\$file.png"))
  Write-Output "PICTURE $file"
  for ($i = 0; $i -lt $text.Length; $i += 8000) { Write-Output ('B64 ' + $text.Substring($i, [Math]::Min(8000, $text.Length - $i))) }
  Write-Output 'PICTURE END'
}
