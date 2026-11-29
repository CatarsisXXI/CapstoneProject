-- =====================================================================================
-- SBI-PE · 020 · Funciones auxiliares del esquema etl
-- =====================================================================================

-- Texto a decimal con las reglas del Sprint 1: se quitan espacios; si hay coma y punto, el último
-- es el separador decimal; si solo hay coma, es el separador decimal. NULL si no es un número.
CREATE OR ALTER FUNCTION etl.fn_a_decimal(@texto nvarchar(500))
RETURNS decimal(18, 4)
AS
BEGIN
    DECLARE @t nvarchar(500) = REPLACE(LTRIM(RTRIM(@texto)), N' ', N'');
    IF @t IS NULL OR @t = N'' RETURN NULL;

    DECLARE @coma int = LEN(@t) - CHARINDEX(N',', REVERSE(@t)) + 1;
    DECLARE @punto int = LEN(@t) - CHARINDEX(N'.', REVERSE(@t)) + 1;

    IF CHARINDEX(N',', @t) > 0 AND CHARINDEX(N'.', @t) > 0
        SET @t = CASE WHEN @coma > @punto THEN REPLACE(REPLACE(@t, N'.', N''), N',', N'.')
                      ELSE REPLACE(@t, N',', N'') END;
    ELSE
        SET @t = REPLACE(@t, N',', N'.');

    IF @t LIKE N'%[^0-9.+-]%' RETURN NULL;
    RETURN TRY_CAST(@t AS decimal(18, 4));
END
GO

-- Texto a fecha: AAAA-MM-DD, DD/MM/AAAA, DD-MM-AAAA, AAAA/MM/DD o número de serie de Excel.
CREATE OR ALTER FUNCTION etl.fn_a_fecha(@texto nvarchar(500))
RETURNS date
AS
BEGIN
    DECLARE @t nvarchar(500) = LTRIM(RTRIM(@texto));
    IF @t IS NULL OR @t = N'' RETURN NULL;

    IF @t NOT LIKE N'%[^0-9]%' AND LEN(@t) BETWEEN 1 AND 6
    BEGIN
        DECLARE @serie int = TRY_CAST(@t AS int);
        -- Fecha de Excel: 1 = 01/01/1900, con el 29/02/1900 inexistente que Excel cuenta.
        IF @serie BETWEEN 1 AND 2958465
            RETURN DATEADD(DAY, @serie - 2, CAST('1900-01-01' AS date));
        RETURN NULL;
    END

    SET @t = LEFT(@t, 10);
    RETURN COALESCE(
        CASE WHEN @t LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, @t, 23) END,
        CASE WHEN @t LIKE N'[0-9][0-9]/[0-9][0-9]/[0-9][0-9][0-9][0-9]' THEN TRY_CONVERT(date, @t, 103) END,
        CASE WHEN @t LIKE N'[0-9][0-9]-[0-9][0-9]-[0-9][0-9][0-9][0-9]' THEN TRY_CONVERT(date, @t, 105) END,
        CASE WHEN @t LIKE N'[0-9][0-9][0-9][0-9]/[0-9][0-9]/[0-9][0-9]' THEN TRY_CONVERT(date, @t, 111) END);
END
GO

-- RUC completo (REQUISITOS §7.5): 11 dígitos, prefijo 10, 15, 16, 17 o 20 y dígito verificador.
-- Idéntico a SBI.Dominio.Reglas.Ruc.EsValido.
CREATE OR ALTER FUNCTION etl.fn_ruc_valido(@ruc nvarchar(50))
RETURNS bit
AS
BEGIN
    IF @ruc IS NULL OR LEN(@ruc) <> 11 OR @ruc LIKE N'%[^0-9]%' RETURN 0;
    IF LEFT(@ruc, 2) NOT IN (N'10', N'15', N'16', N'17', N'20') RETURN 0;

    DECLARE @suma int =
          CAST(SUBSTRING(@ruc, 1, 1) AS int) * 5 + CAST(SUBSTRING(@ruc, 2, 1) AS int) * 4
        + CAST(SUBSTRING(@ruc, 3, 1) AS int) * 3 + CAST(SUBSTRING(@ruc, 4, 1) AS int) * 2
        + CAST(SUBSTRING(@ruc, 5, 1) AS int) * 7 + CAST(SUBSTRING(@ruc, 6, 1) AS int) * 6
        + CAST(SUBSTRING(@ruc, 7, 1) AS int) * 5 + CAST(SUBSTRING(@ruc, 8, 1) AS int) * 4
        + CAST(SUBSTRING(@ruc, 9, 1) AS int) * 3 + CAST(SUBSTRING(@ruc, 10, 1) AS int) * 2;
    DECLARE @digito int = 11 - @suma % 11;
    SET @digito = CASE @digito WHEN 10 THEN 0 WHEN 11 THEN 1 ELSE @digito END;
    RETURN CASE WHEN @digito = CAST(RIGHT(@ruc, 1) AS int) THEN 1 ELSE 0 END;
END
GO

-- Texto recortado y sin espacios dobles; NULL si queda vacío.
CREATE OR ALTER FUNCTION etl.fn_limpiar(@texto nvarchar(500))
RETURNS nvarchar(500)
AS
BEGIN
    DECLARE @t nvarchar(500) = LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(@texto, NCHAR(9), N' '), NCHAR(13), N' '), NCHAR(10), N' ')));
    WHILE CHARINDEX(N'  ', @t) > 0 SET @t = REPLACE(@t, N'  ', N' ');
    RETURN NULLIF(@t, N'');
END
GO
