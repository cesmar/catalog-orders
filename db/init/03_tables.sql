/* =============================================================================
   03_tables.sql
   Tablas del modelo. Convenciones: PK_, FK_<Tabla>_<Ref>, UQ_, IX_, CK_, DF_.
     - Tablas y columnas en singular; FK con NO ACTION.
     - Fechas en UTC (datetimeoffset); importes decimal(18,2).
     - Sale.[Order]: Order es palabra reservada, siempre entre corchetes.
   Idempotente: cada tabla e índice se crea solo si no existe.
============================================================================= */
USE [db_dev_catalogOrders];
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/* ---------- Sec.Role ---------- */
IF OBJECT_ID(N'[Sec].[Role]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[Role] (
        [Id]    int          NOT NULL,   -- fijo: 1 Admin, 2 Operador (sin IDENTITY)
        [Name]  nvarchar(50) NOT NULL,
        CONSTRAINT [PK_Role] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [UQ_Role_Name] UNIQUE ([Name])
    );
END
GO

/* ---------- Sec.AppUser ---------- */
IF OBJECT_ID(N'[Sec].[AppUser]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[AppUser] (
        [Id]            int               IDENTITY(1,1) NOT NULL,
        [UserName]      nvarchar(50)      NOT NULL,
        [PasswordHash]  nvarchar(200)     NOT NULL,
        [FullName]      nvarchar(150)     NOT NULL,
        [RoleId]        int               NOT NULL,
        [IsActive]      bit               NOT NULL CONSTRAINT [DF_AppUser_IsActive]  DEFAULT (1),
        [CreatedAt]     datetimeoffset(7) NOT NULL CONSTRAINT [DF_AppUser_CreatedAt] DEFAULT SYSUTCDATETIME(),
        [CreatedBy]     nvarchar(100)     NOT NULL CONSTRAINT [DF_AppUser_CreatedBy] DEFAULT N'system',
        [UpdatedAt]     datetimeoffset(7) NULL,
        [UpdatedBy]     nvarchar(100)     NULL,
        CONSTRAINT [PK_AppUser] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [UQ_AppUser_UserName] UNIQUE ([UserName]),
        CONSTRAINT [FK_AppUser_Role] FOREIGN KEY ([RoleId]) REFERENCES [Sec].[Role] ([Id])
    );
END
GO

/* ---------- Cat.Category ---------- */
IF OBJECT_ID(N'[Cat].[Category]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cat].[Category] (
        [Id]         int               IDENTITY(1,1) NOT NULL,
        [Name]       nvarchar(100)     NOT NULL,
        [IsActive]   bit               NOT NULL CONSTRAINT [DF_Category_IsActive]  DEFAULT (1),
        [CreatedAt]  datetimeoffset(7) NOT NULL CONSTRAINT [DF_Category_CreatedAt] DEFAULT SYSUTCDATETIME(),
        [CreatedBy]  nvarchar(100)     NOT NULL CONSTRAINT [DF_Category_CreatedBy] DEFAULT N'system',
        [UpdatedAt]  datetimeoffset(7) NULL,
        [UpdatedBy]  nvarchar(100)     NULL,
        CONSTRAINT [PK_Category] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [UQ_Category_Name] UNIQUE ([Name])
    );
END
GO

/* ---------- Cat.Product ---------- */
IF OBJECT_ID(N'[Cat].[Product]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cat].[Product] (
        [Id]           int               IDENTITY(1,1) NOT NULL,
        [Name]         nvarchar(150)     NOT NULL,
        [Description]  nvarchar(500)     NULL,
        [Price]        decimal(18,2)     NOT NULL,
        [Stock]        int               NOT NULL,
        [CategoryId]   int               NOT NULL,
        [IsActive]     bit               NOT NULL CONSTRAINT [DF_Product_IsActive]  DEFAULT (1),
        [CreatedAt]    datetimeoffset(7) NOT NULL CONSTRAINT [DF_Product_CreatedAt] DEFAULT SYSUTCDATETIME(),
        [CreatedBy]    nvarchar(100)     NOT NULL CONSTRAINT [DF_Product_CreatedBy] DEFAULT N'system',
        [UpdatedAt]    datetimeoffset(7) NULL,
        [UpdatedBy]    nvarchar(100)     NULL,
        CONSTRAINT [PK_Product] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_Product_Category] FOREIGN KEY ([CategoryId]) REFERENCES [Cat].[Category] ([Id]),
        CONSTRAINT [CK_Product_Price] CHECK ([Price] > 0),
        CONSTRAINT [CK_Product_Stock] CHECK ([Stock] >= 0)
    );
END
GO

/* ---------- Sale.Order ---------- */
IF OBJECT_ID(N'[Sale].[Order]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sale].[Order] (
        [Id]         int               IDENTITY(1,1) NOT NULL,
        [OrderDate]  datetimeoffset(7) NOT NULL CONSTRAINT [DF_Order_OrderDate] DEFAULT SYSUTCDATETIME(),
        [Status]     tinyint           NOT NULL CONSTRAINT [DF_Order_Status]    DEFAULT (1),  -- 1 Registrada, 2 Anulada
        [Total]      decimal(18,2)     NOT NULL,
        [CreatedAt]  datetimeoffset(7) NOT NULL CONSTRAINT [DF_Order_CreatedAt] DEFAULT SYSUTCDATETIME(),
        [CreatedBy]  nvarchar(100)     NOT NULL CONSTRAINT [DF_Order_CreatedBy] DEFAULT N'system',
        [UpdatedAt]  datetimeoffset(7) NULL,
        [UpdatedBy]  nvarchar(100)     NULL,
        CONSTRAINT [PK_Order] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [CK_Order_Status] CHECK ([Status] IN (1, 2)),
        CONSTRAINT [CK_Order_Total] CHECK ([Total] >= 0)
    );
END
GO

/* ---------- Sale.OrderDetail ---------- */
IF OBJECT_ID(N'[Sale].[OrderDetail]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sale].[OrderDetail] (
        [Id]           int           IDENTITY(1,1) NOT NULL,
        [OrderId]      int           NOT NULL,
        [ProductId]    int           NOT NULL,
        [ProductName]  nvarchar(150) NOT NULL,   -- nombre al momento de la orden (D8)
        [Quantity]     int           NOT NULL,
        [UnitPrice]    decimal(18,2) NOT NULL,   -- precio al momento de la orden (D8)
        [Subtotal]     decimal(18,2) NOT NULL,
        CONSTRAINT [PK_OrderDetail] PRIMARY KEY CLUSTERED ([Id]),
        CONSTRAINT [FK_OrderDetail_Order] FOREIGN KEY ([OrderId]) REFERENCES [Sale].[Order] ([Id]),
        CONSTRAINT [FK_OrderDetail_Product] FOREIGN KEY ([ProductId]) REFERENCES [Cat].[Product] ([Id]),
        CONSTRAINT [CK_OrderDetail_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [CK_OrderDetail_UnitPrice] CHECK ([UnitPrice] > 0),
        CONSTRAINT [CK_OrderDetail_Subtotal] CHECK ([Subtotal] > 0)
    );
END
GO

/* ---------- Índices ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Product_CategoryId_IsActive' AND [object_id] = OBJECT_ID(N'[Cat].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Product_CategoryId_IsActive] ON [Cat].[Product] ([CategoryId], [IsActive]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Order_OrderDate' AND [object_id] = OBJECT_ID(N'[Sale].[Order]'))
    CREATE NONCLUSTERED INDEX [IX_Order_OrderDate] ON [Sale].[Order] ([OrderDate]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_OrderDetail_OrderId' AND [object_id] = OBJECT_ID(N'[Sale].[OrderDetail]'))
    CREATE NONCLUSTERED INDEX [IX_OrderDetail_OrderId] ON [Sale].[OrderDetail] ([OrderId]);
GO

/* Un producto no se repite dentro de una orden (supuesto S3). */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UQ_OrderDetail_OrderId_ProductId' AND [object_id] = OBJECT_ID(N'[Sale].[OrderDetail]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UQ_OrderDetail_OrderId_ProductId] ON [Sale].[OrderDetail] ([OrderId], [ProductId]);
GO
