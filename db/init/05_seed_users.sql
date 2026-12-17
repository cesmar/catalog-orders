/* =============================================================================
   05_seed_users.sql
   Usuarios de prueba (supuesto S8): admin (rol 1 Admin) y operador (rol 2 Operador).
   Las contraseñas de prueba se documentan en el README; aquí solo va el hash BCrypt (work factor 11).
   Idempotente: cada usuario se inserta solo si su UserName no existe.
============================================================================= */
USE [db_dev_catalogOrders];
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM [Sec].[AppUser] WHERE [UserName] = N'admin')
BEGIN
    INSERT INTO [Sec].[AppUser] ([UserName], [PasswordHash], [FullName], [RoleId], [CreatedBy])
    VALUES (N'admin', N'$2a$11$ujF7HT7EgEGbOLvB./fBRuJX8rsb59nEGi0PlOluoPaNHgnwV2WRO',
            N'Administrador de prueba', 1, N'system');
END

IF NOT EXISTS (SELECT 1 FROM [Sec].[AppUser] WHERE [UserName] = N'operador')
BEGIN
    INSERT INTO [Sec].[AppUser] ([UserName], [PasswordHash], [FullName], [RoleId], [CreatedBy])
    VALUES (N'operador', N'$2a$11$Wz3rSKEz0G7cP5BVgFbEMOypU/fRD1KdmyG24sXFawHlpN6RpIk.C',
            N'Operador de prueba', 2, N'system');
END

COMMIT TRANSACTION;
GO
