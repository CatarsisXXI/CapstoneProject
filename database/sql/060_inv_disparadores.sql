-- =====================================================================================
-- SBI-PE · 060 · Un conteo cerrado es inmutable (REQUISITOS §7.7, DD27)
-- =====================================================================================
-- La aplicación ya lo impide; los disparadores lo garantizan también desde SSMS.

CREATE OR ALTER TRIGGER inv.tr_conteo_inmutable
ON inv.conteo
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted WHERE estado = 'Cerrado')
        THROW 50020, N'Un conteo cerrado no se puede modificar ni eliminar.', 1;
END
GO

CREATE OR ALTER TRIGGER inv.tr_conteo_detalle_inmutable
ON inv.conteo_detalle
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1
               FROM (SELECT id_conteo FROM inserted UNION SELECT id_conteo FROM deleted) x
               JOIN inv.conteo c ON c.id = x.id_conteo
               WHERE c.estado = 'Cerrado')
        THROW 50021, N'El detalle de un conteo cerrado no se puede modificar.', 1;
END
GO
