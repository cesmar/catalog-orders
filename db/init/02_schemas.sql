/* =============================================================================
   02_schemas.sql
   Esquemas Sec (seguridad), Cat (categorías y productos) y Sale (órdenes).
   Permiso de solo lectura del servicio interno: SELECT sobre el esquema Cat.
   Idempotente.
============================================================================= */
USE [db_dev_catalogOrders];
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF SCHEMA_ID(N'Sec') IS NULL
    EXEC (N'CREATE SCHEMA [Sec]');
GO

IF SCHEMA_ID(N'Cat') IS NULL
    EXEC (N'CREATE SCHEMA [Cat]');
GO

IF SCHEMA_ID(N'Sale') IS NULL
    EXEC (N'CREATE SCHEMA [Sale]');
GO

/* El servicio interno lee precios y stock; no puede escribir ni leer otros esquemas. */
GRANT SELECT ON SCHEMA::[Cat] TO [order_reader];
GO
