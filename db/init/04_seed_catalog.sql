/* =============================================================================
   04_seed_catalog.sql
   Datos semilla: roles, categorías y productos.
     - Roles: 1 Admin, 2 Operador (ids fijos).
     - 4 categorías: 3 activas y "Descontinuados" (inactiva, sin productos).
     - 12 productos. Casos de prueba:
         * Webcam Logitech C920     -> stock 0
         * Laptop Gamer ASUS TUF    -> stock 2 (probar 409 por stock insuficiente)
         * Impresora Epson L3250    -> producto inactivo
   Idempotente: cada bloque inserta solo si su tabla está vacía. Una transacción por script.
   Si se ejecuta con sqlcmd en Windows, usar -f 65001 (el archivo es UTF-8).
============================================================================= */
USE [db_dev_catalogOrders];
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

/* ---------- Roles ---------- */
IF NOT EXISTS (SELECT 1 FROM [Sec].[Role])
BEGIN
    INSERT INTO [Sec].[Role] ([Id], [Name])
    VALUES (1, N'Admin'),
           (2, N'Operador');
END

/* ---------- Categorías ---------- */
IF NOT EXISTS (SELECT 1 FROM [Cat].[Category])
BEGIN
    INSERT INTO [Cat].[Category] ([Name], [IsActive])
    VALUES (N'Computadoras',   1),
           (N'Periféricos',    1),
           (N'Audio',          1),
           (N'Descontinuados', 0);
END

/* ---------- Productos (el CategoryId se busca por nombre) ---------- */
IF NOT EXISTS (SELECT 1 FROM [Cat].[Product])
BEGIN
    INSERT INTO [Cat].[Product] ([Name], [Description], [Price], [Stock], [CategoryId], [IsActive])
    SELECT v.[Name], v.[Description], v.[Price], v.[Stock], c.[Id], v.[IsActive]
    FROM (VALUES
        (N'Laptop Lenovo IdeaPad 15',      N'Laptop 15.6" Ryzen 5, 8 GB RAM, 512 GB SSD',         2499.00, 12,  N'Computadoras', 1),
        (N'Laptop HP Pavilion 14',         N'Laptop 14" Core i5, 16 GB RAM, 512 GB SSD',          2899.00,  8,  N'Computadoras', 1),
        (N'PC de escritorio Dell Vostro',  N'Torre Core i3, 8 GB RAM, 1 TB HDD',                  2199.00,  5,  N'Computadoras', 1),
        (N'Monitor LG 24" Full HD',        N'Monitor IPS 24", 75 Hz, HDMI',                        649.00, 20,  N'Computadoras', 1),
        (N'Laptop Gamer ASUS TUF',         N'Laptop 15.6" Core i7, RTX 4050, 16 GB RAM',          4599.00,  2,  N'Computadoras', 1),
        (N'Mouse inalámbrico Logitech M170', N'Mouse óptico inalámbrico 2.4 GHz',                   59.90, 150, N'Periféricos',  1),
        (N'Teclado mecánico Redragon Kumara', N'Teclado mecánico 87 teclas, switch rojo',          189.00, 40,  N'Periféricos',  1),
        (N'Webcam Logitech C920',          N'Cámara web Full HD 1080p con micrófono',              329.00,  0,  N'Periféricos',  1),
        (N'Impresora Epson L3250',         N'Multifuncional con sistema de tinta continua',        899.00,  4,  N'Periféricos',  0),
        (N'Audífonos Sony WH-CH520',       N'Audífonos Bluetooth on-ear, 50 h de batería',         229.00, 25,  N'Audio',        1),
        (N'Parlante JBL Flip 6',           N'Parlante Bluetooth portátil resistente al agua',      549.00, 18,  N'Audio',        1),
        (N'Micrófono Blue Yeti',           N'Micrófono USB de condensador para streaming',         599.00,  7,  N'Audio',        1)
    ) AS v([Name], [Description], [Price], [Stock], [CategoryName], [IsActive])
    INNER JOIN [Cat].[Category] AS c ON c.[Name] = v.[CategoryName];
END

COMMIT TRANSACTION;
GO
