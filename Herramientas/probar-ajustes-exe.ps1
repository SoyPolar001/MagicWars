# Prueba de los ajustes en el ejecutable: abre el juego tres veces seguidas con un perfil de ajustes
# de prueba (no toca tus ajustes) y comprueba que lo cambiado se conserva al cerrar y volver a abrir.
#   1) cambiar    -> teclado, mando virtual y un clic de ratón cambian volumen, temblor y dificultad; sale por el menú
#   2) comprobar  -> al reabrir siguen igual y se aplican; un clic en «Restaurar valores originales»
#   3) restaurado -> al reabrir están los originales; borra el perfil de prueba
# Los clics se envían como mensajes de Windows a la ventana del juego: el cursor real no se mueve.
# Uso (PowerShell):  .\Herramientas\probar-ajustes-exe.ps1
param(
    [string]$Exe = (Join-Path $PSScriptRoot "..\Builds\Windows\MagicWars.exe"),
    [string]$Out = (Join-Path $PSScriptRoot "..\PrototypeChecks\ejecutable\ajustes")
)
$ErrorActionPreference = "Stop"
Add-Type -Namespace MagicWarsPrueba -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
'@
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$perfil = "PruebaExe"
$clave = "HKCU:\Software\DefaultCompany\Magic Wars"
Remove-Item (Join-Path $Out "clics.txt") -ErrorAction SilentlyContinue

function Registro([string]$titulo) {
    # Unity guarda los decimales con un tipo que Get-ItemProperty no sabe leer; reg.exe los muestra en bruto
    # (para un decimal, la mitad baja de un double: 0x0 = 1,0 o 0,0 · 0x40000000 = 0,3 · 0xA0000000 = 0,2).
    $lineas = @("$titulo")
    $salida = & reg.exe query "HKCU\Software\DefaultCompany\Magic Wars" 2>$null
    foreach ($l in $salida) { if ($l -match "MagicWars\.$perfil\.") { $lineas += "    " + $l.Trim() } }
    if ($lineas.Count -eq 1) { $lineas += "    (ninguna clave del perfil de prueba)" }
    $lineas | Add-Content (Join-Path $Out "registro.txt")
    $lineas
}

function Fase([string]$fase) {
    $argumentos = @("-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720", "-popupwindow",
        "-magicwars-settingstest", $fase, "-magicwars-prefs", $perfil, "-magicwars-out", "`"$Out`"",
        "-logFile", "`"$(Join-Path $Out "player-$fase.log")`"")
    $proceso = Start-Process -FilePath $Exe -ArgumentList $argumentos -PassThru
    $pedido = Join-Path $Out "clic-pedido.txt"
    $limite = (Get-Date).AddSeconds(150)
    while (-not $proceso.HasExited -and (Get-Date) -lt $limite) {
        if (Test-Path $pedido) {
            $partes = (Get-Content $pedido -Raw).Trim().Split(" ")
            $x = [int]$partes[0]; $y = [int]$partes[1]
            $proceso.Refresh()
            $ventana = $proceso.MainWindowHandle
            $pos = [IntPtr](($y -shl 16) -bor ($x -band 0xFFFF))
            [void][MagicWarsPrueba.Win]::PostMessage($ventana, 0x0200, [IntPtr]::Zero, $pos)   # WM_MOUSEMOVE
            Start-Sleep -Milliseconds 120
            [void][MagicWarsPrueba.Win]::PostMessage($ventana, 0x0201, [IntPtr]1, $pos)        # WM_LBUTTONDOWN
            Start-Sleep -Milliseconds 120
            [void][MagicWarsPrueba.Win]::PostMessage($ventana, 0x0202, [IntPtr]::Zero, $pos)   # WM_LBUTTONUP
            "fase $($fase): clic en $($partes[2]) ($x, $y)" | Add-Content (Join-Path $Out "clics.txt")
            while ((Test-Path $pedido) -and -not $proceso.HasExited) { Start-Sleep -Milliseconds 100 }
        }
        Start-Sleep -Milliseconds 100
    }
    if (-not $proceso.HasExited) { $proceso.Kill(); "fase $($fase): TIEMPO AGOTADO, se cerró a la fuerza" }
    else { "fase $($fase): el juego se cerró solo (código $($proceso.ExitCode))" }
    Registro "Registro de Windows tras la fase «$fase»:"
    $informe = Join-Path $Out "ajustes-$fase.txt"
    if (Test-Path $informe) { Get-Content $informe | Select-String "RESULT" | ForEach-Object { "    $_" } }
    else { "    (sin informe)" }
}

Remove-Item (Join-Path $Out "registro.txt") -ErrorAction SilentlyContinue
foreach ($fase in "cambiar", "comprobar", "restaurado") { Fase $fase }
