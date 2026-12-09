# EXPERIMENTAL. Ejecutar como Administrador (clic derecho > Ejecutar con PowerShell como administrador).
# Crea una impresora "Captura Impresion" que guarda lo impreso como PDF en una carpeta,
# sin pedir nombre de archivo, para que el programa lo analice.

$carpeta = "C:\CapturaImpresion\entrada"
$nombre  = "Captura Impresion"
$puerto  = Join-Path $carpeta "trabajo.pdf"

New-Item -ItemType Directory -Force -Path $carpeta | Out-Null
New-Item -ItemType Directory -Force -Path "C:\CapturaImpresion\procesados" | Out-Null

if (-not (Get-PrinterPort -Name $puerto -ErrorAction SilentlyContinue)) {
    Add-PrinterPort -Name $puerto
}

if (-not (Get-Printer -Name $nombre -ErrorAction SilentlyContinue)) {
    Add-Printer -Name $nombre -DriverName "Microsoft Print To PDF" -PortName $puerto
}

Write-Host "Listo. Impresora creada: $nombre"
Write-Host "Los PDF caeran en: $carpeta"
Write-Host "Para quitarla: Remove-Printer -Name '$nombre'; Remove-PrinterPort -Name '$puerto'"
