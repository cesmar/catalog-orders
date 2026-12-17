/* =============================================================================
   01_database_and_logins.sql
   Crea la base de datos db_dev_catalogOrders y los logins/usuarios de la aplicación.
     - catalog_app : usado por la API principal (lectura y escritura).
     - order_reader: usado por el servicio interno (solo lectura sobre el esquema Cat;
                     el GRANT se hace en 02_schemas.sql, cuando el esquema ya existe).
   Variables de sqlcmd (no se escriben en el script): $(AppPassword) y $(ReaderPassword).
   Idempotente: se puede ejecutar varias veces. Las contraseñas se sincronizan con las variables.
============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/* Falla si falta una variable: sqlcmd dejaría el texto "$(Nombre)" y se usaría como contraseña. */
IF LEN(N'$(AppPassword)') = 0 OR LEFT(N'$(AppPassword)', 2) = N'$' + N'('
    OR LEN(N'$(ReaderPassword)') = 0 OR LEFT(N'$(ReaderPassword)', 2) = N'$' + N'('
    THROW 50000, N'Faltan las variables de sqlcmd AppPassword y/o ReaderPassword (use -v).', 1;
GO

IF DB_ID(N'db_dev_catalogOrders') IS NULL
    CREATE DATABASE [db_dev_catalogOrders];
GO

/* ---------- Logins (nivel servidor) ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE [name] = N'catalog_app')
    CREATE LOGIN [catalog_app] WITH PASSWORD = N'$(AppPassword)', DEFAULT_DATABASE = [db_dev_catalogOrders];
ELSE
    ALTER LOGIN [catalog_app] WITH PASSWORD = N'$(AppPassword)';
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE [name] = N'order_reader')
    CREATE LOGIN [order_reader] WITH PASSWORD = N'$(ReaderPassword)', DEFAULT_DATABASE = [db_dev_catalogOrders];
ELSE
    ALTER LOGIN [order_reader] WITH PASSWORD = N'$(ReaderPassword)';
GO

/* ---------- Usuarios (nivel base de datos) ---------- */
USE [db_dev_catalogOrders];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE [name] = N'catalog_app')
    CREATE USER [catalog_app] FOR LOGIN [catalog_app];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE [name] = N'order_reader')
    CREATE USER [order_reader] FOR LOGIN [order_reader];
GO

IF IS_ROLEMEMBER(N'db_datareader', N'catalog_app') = 0
    ALTER ROLE [db_datareader] ADD MEMBER [catalog_app];
GO

IF IS_ROLEMEMBER(N'db_datawriter', N'catalog_app') = 0
    ALTER ROLE [db_datawriter] ADD MEMBER [catalog_app];
GO
