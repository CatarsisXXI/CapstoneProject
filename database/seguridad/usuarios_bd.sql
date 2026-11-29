-- =====================================================================================
-- SBI-PE · Usuarios de base de datos (plan de seguridad SD01) · opcional
-- =====================================================================================
-- sbi_app      lectura, escritura y EXECUTE sobre etl y dw. Lo usa la aplicación cuando se
--              instala en un equipo de la empresa (en desarrollo se usa autenticación de Windows).
-- sbi_powerbi  solo SELECT sobre el esquema dw (informe de Power BI).
--
-- Las contraseñas NO se escriben en este archivo: son variables SQLCMD.
--   * SSMS: menú Consulta › Modo SQLCMD, y antes de ejecutar define las variables con
--       :setvar ClaveSbiApp "<clave>"
--       :setvar ClavePowerBi "<clave>"
--     en una pestaña que cierras sin guardar.
--   * Consola:
--       sqlcmd -S "DESKTOP-F1JOSS0\SQLEXPRESS" -E -C -I -i database/seguridad/usuarios_bd.sql
--              -v ClaveSbiApp="<clave>" ClavePowerBi="<clave>"
-- La instancia debe admitir autenticación de SQL Server (modo mixto) para usar estos inicios de sesión.
-- =====================================================================================
USE master;
GO

IF SUSER_ID(N'sbi_app') IS NULL
    CREATE LOGIN sbi_app WITH PASSWORD = N'$(ClaveSbiApp)', CHECK_POLICY = ON, DEFAULT_DATABASE = PharmaElite_SBI;
GO
IF SUSER_ID(N'sbi_powerbi') IS NULL
    CREATE LOGIN sbi_powerbi WITH PASSWORD = N'$(ClavePowerBi)', CHECK_POLICY = ON, DEFAULT_DATABASE = PharmaElite_SBI;
GO

USE PharmaElite_SBI;
GO

IF USER_ID(N'sbi_app') IS NULL CREATE USER sbi_app FOR LOGIN sbi_app;
IF USER_ID(N'sbi_powerbi') IS NULL CREATE USER sbi_powerbi FOR LOGIN sbi_powerbi;
GO

ALTER ROLE db_datareader ADD MEMBER sbi_app;
ALTER ROLE db_datawriter ADD MEMBER sbi_app;
GRANT EXECUTE ON SCHEMA::etl TO sbi_app;
GRANT EXECUTE ON SCHEMA::dw TO sbi_app;
GRANT SELECT ON SCHEMA::inv TO sbi_app;
GO

GRANT SELECT ON SCHEMA::dw TO sbi_powerbi;
GO

SELECT dp.name AS usuario, p.permission_name AS permiso, p.class_desc AS ambito, SCHEMA_NAME(p.major_id) AS esquema
FROM sys.database_permissions p
JOIN sys.database_principals dp ON dp.principal_id = p.grantee_principal_id
WHERE dp.name IN (N'sbi_app', N'sbi_powerbi')
ORDER BY dp.name, p.permission_name;
GO
