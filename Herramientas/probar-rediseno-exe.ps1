# Prueba del rediseño «Torneo de magos» en el ejecutable, a 1280x720 y a 800x600: teclado y mandos virtuales (dentro del juego)
# y ratón con clics reales. Los clics se envían como mensajes de Windows a la ventana del juego: el cursor real no se mueve.
# Uso (PowerShell):  .\Herramientas\probar-rediseno-exe.ps1
param(
    [string]$Exe = (Join-Path $PSScriptRoot "..\Builds\Windows\MagicWars.exe"),
    [string]$Out = (Join-Path $PSScriptRoot "..\PrototypeChecks\ejecutable")
)
$ErrorActionPreference = "Stop"
Add-Type -Namespace MagicWarsRediseno -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
'@
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path

foreach ($res in @(@(1280, 720), @(800, 600))) {
    $w = $res[0]; $h = $res[1]
    $carpeta = Join-Path $Out "rediseno-$($w)x$($h)"
    if (Test-Path $carpeta) { Remove-Item $carpeta -Recurse -Force }
    New-Item -ItemType Directory -Force $carpeta | Out-Null
    $argumentos = @("-screen-fullscreen", "0", "-screen-width", "$w", "-screen-height", "$h", "-popupwindow",
        "-magicwars-playtest", "-magicwars-play-out", "`"$carpeta`"", "-magicwars-mouse",
        "-logFile", "`"$(Join-Path $carpeta "player.log")`"")
    $proceso = Start-Process -FilePath $Exe -ArgumentList $argumentos -PassThru
    $pedido = Join-Path $carpeta "clic-pedido.txt"
    $limite = (Get-Date).AddSeconds(420)
    while (-not $proceso.HasExited -and (Get-Date) -lt $limite) {
        if (Test-Path $pedido -ErrorAction SilentlyContinue) {
            try { $partes = (Get-Content $pedido -Raw -ErrorAction Stop).Trim().Split(" ") } catch { Start-Sleep -Milliseconds 50; continue }
            $x = [int]$partes[0]; $y = [int]$partes[1]
            $proceso.Refresh()
            $ventana = $proceso.MainWindowHandle
            $pos = [IntPtr](($y -shl 16) -bor ($x -band 0xFFFF))
            [void][MagicWarsRediseno.Win]::PostMessage($ventana, 0x0200, [IntPtr]::Zero, $pos)   # WM_MOUSEMOVE
            Start-Sleep -Milliseconds 120
            [void][MagicWarsRediseno.Win]::PostMessage($ventana, 0x0201, [IntPtr]1, $pos)        # WM_LBUTTONDOWN
            Start-Sleep -Milliseconds 120
            [void][MagicWarsRediseno.Win]::PostMessage($ventana, 0x0202, [IntPtr]::Zero, $pos)   # WM_LBUTTONUP
            "clic en $($partes[2]) ($x, $y)" | Add-Content (Join-Path $carpeta "clics.txt")
            while ((Test-Path $pedido -ErrorAction SilentlyContinue) -and -not $proceso.HasExited) { Start-Sleep -Milliseconds 100 }
        }
        Start-Sleep -Milliseconds 100
    }
    if (-not $proceso.HasExited) { $proceso.Kill(); "$($w)x$($h): TIEMPO AGOTADO, se cerró a la fuerza" }
    else { "$($w)x$($h): el juego se cerró solo (código $($proceso.ExitCode))" }
    $informe = Join-Path $carpeta "informe.txt"
    if (Test-Path $informe) { Get-Content $informe | Select-String "FAIL|RESULT|Comprobaciones" | ForEach-Object { "    $_" } }
    else { "    (sin informe)" }
}
