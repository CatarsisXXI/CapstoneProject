-- =====================================================================================
-- SBI-PE · Crea la base PharmaElite_SBI con su collation, si no existe
-- =====================================================================================
-- Ejecútalo en SSMS conectado a DESKTOP-F1JOSS0\SQLEXPRESS (base master). Después ejecuta
-- database/PharmaElite_SBI.sql sobre la base PharmaElite_SBI (ver database/LEEME.md).
-- Collation Modern_Spanish_CI_AI: búsquedas sin distinguir mayúsculas ni tildes.
-- No elimina ni modifica una base existente.
-- =====================================================================================
USE master;
GO

IF DB_ID(N'PharmaElite_SBI') IS NULL
BEGIN
    CREATE DATABASE PharmaElite_SBI COLLATE Modern_Spanish_CI_AI;
    PRINT N'Base PharmaElite_SBI creada.';
END
ELSE
    PRINT N'La base PharmaElite_SBI ya existe; no se modificó.';
GO

SELECT name AS base, DATABASEPROPERTYEX(name, 'Collation') AS collation
FROM sys.databases WHERE name = N'PharmaElite_SBI';
GO
