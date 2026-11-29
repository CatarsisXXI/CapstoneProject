<#
.SYNOPSIS
    Registra en el Programador de tareas de Windows la sincronización diaria de SBI-PE con latgroup.

.DESCRIPTION
    Crea (o reemplaza) una tarea que ejecuta la consola publicada SBI.Migracion en modo incremental
    todos los días a la hora indicada (06:00 por defecto). La decisión de usarla es del autor:
    este script no se ejecuta automáticamente.

    Antes de ejecutarlo:
      1. Publica la consola:
           dotnet publish src/SBI.Migracion -c Release -o publish/SBI.Migracion
      2. Verifica que funcione a mano:
           publish\SBI.Migracion\SBI.Migracion.exe migrar --modo incremental --simular
    La tarea se ejecuta con tu usuario de Windows porque las cadenas de conexión están en tus
    user-secrets (perfil de usuario). Windows pedirá tu contraseña para registrarla.
    Resultado: código 0 correcta, 1 carga fallida, 2 error de configuración o conexión.
    La bitácora de cada ejecución queda en la carpeta logs/ del proyecto.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\programar-sincronizacion.ps1
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\programar-sincronizacion.ps1 -Hora 07:30
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\programar-sincronizacion.ps1 -Eliminar
#>
[CmdletBinding()]
param(
    [string]$RutaConsola = (Join-Path (Split-Path -Parent $PSScriptRoot) 'publish\SBI.Migracion\SBI.Migracion.exe'),
    [ValidatePattern('^\d{2}:\d{2}$')]
    [string]$Hora = '06:00',
    [string]$NombreTarea = 'SBI-PE Sincronizacion latgroup',
    [switch]$Eliminar
)

$ErrorActionPreference = 'Stop'

if ($Eliminar) {
    Unregister-ScheduledTask -TaskName $NombreTarea -Confirm:$false
    Write-Host "Tarea «$NombreTarea» eliminada."
    return
}

if (-not (Test-Path $RutaConsola)) {
    throw "No se encontró la consola publicada en $RutaConsola. Publícala con: dotnet publish src/SBI.Migracion -c Release -o publish/SBI.Migracion"
}

$carpeta = Split-Path -Parent $RutaConsola
$accion = New-ScheduledTaskAction -Execute $RutaConsola -Argument 'migrar --modo incremental' -WorkingDirectory $carpeta
$disparador = New-ScheduledTaskTrigger -Daily -At ([datetime]::ParseExact($Hora, 'HH:mm', $null))
$configuracion = New-ScheduledTaskSettingsSet -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Hours 1) -MultipleInstances IgnoreNew
$principal = New-ScheduledTaskPrincipal -UserId "$env:USERDOMAIN\$env:USERNAME" -LogonType Password

$credencial = Get-Credential -UserName "$env:USERDOMAIN\$env:USERNAME" -Message 'Contraseña de Windows para ejecutar la tarea aunque no hayas iniciado sesión'
Register-ScheduledTask -TaskName $NombreTarea -Action $accion -Trigger $disparador -Settings $configuracion `
    -User $credencial.UserName -Password $credencial.GetNetworkCredential().Password `
    -Description 'SBI-PE: sincronización incremental diaria desde latgroup (solo lectura) hacia PharmaElite_SBI.' -Force | Out-Null

Write-Host "Tarea «$NombreTarea» registrada: todos los días a las $Hora ejecuta '$RutaConsola migrar --modo incremental'."
Write-Host 'Para probarla ahora: Start-ScheduledTask -TaskName "' + $NombreTarea + '"'
