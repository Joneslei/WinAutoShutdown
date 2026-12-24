$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Definition

$html = [System.IO.File]::ReadAllText((Join-Path $dir '_src.html'), [System.Text.Encoding]::UTF8)
$b64  = [System.Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($html))
$code = [System.IO.File]::ReadAllText((Join-Path $dir 'AutoShutdown.cs'), [System.Text.Encoding]::UTF8)
if (-not $code.Contains('__HTML_B64__')) { throw 'Placeholder not found in AutoShutdown.cs' }
$code = $code.Replace('__HTML_B64__', $b64)

[System.IO.File]::WriteAllText((Join-Path $dir '_generated.cs'), $code, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'EMBED_OK'
