-- =====================================================================================
-- SBI-PE · Usuario de SOLO LECTURA para la copia local de la base latgroup (MySQL 8)
-- =====================================================================================
-- Qué hace: crea la cuenta sbi_lectura, que solo puede consultar (SELECT) la base latgroup.
--           La consola SBI.Migracion verifica estos privilegios y se detiene si la cuenta
--           puede escribir (decisión DD15).
--
-- Cómo usarlo:
--   1. Ábrelo en MySQL Workbench conectado con un usuario administrador (por ejemplo, root).
--   2. Reemplaza CAMBIA_ESTA_CLAVE por una clave segura (12 caracteres o más).
--   3. Ejecuta todo el script y revisa el resultado de SHOW GRANTS.
--   4. Cierra el archivo SIN guardar la clave. No lo subas a Git con la clave real.
--
-- Si MySQL está en otra máquina distinta de donde corre el proyecto, reemplaza 'localhost'
-- por la dirección IP de la máquina desde la que te conectas.
-- =====================================================================================

CREATE USER IF NOT EXISTS 'sbi_lectura'@'localhost' IDENTIFIED BY 'CAMBIA_ESTA_CLAVE';

GRANT SELECT, SHOW VIEW ON latgroup.* TO 'sbi_lectura'@'localhost';

SHOW GRANTS FOR 'sbi_lectura'@'localhost';
-- Resultado esperado (solo estas dos líneas):
--   GRANT USAGE ON *.* TO `sbi_lectura`@`localhost`
--   GRANT SELECT, SHOW VIEW ON `latgroup`.* TO `sbi_lectura`@`localhost`
