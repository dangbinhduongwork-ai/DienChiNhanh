IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [BillingPeriods] (
        [Id] int NOT NULL IDENTITY,
        [Year] int NOT NULL,
        [Month] int NOT NULL,
        CONSTRAINT [PK_BillingPeriods] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [Customers] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(32) NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [Address] nvarchar(250) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Customers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [TariffVersions] (
        [Id] int NOT NULL IDENTITY,
        [EffectiveFrom] date NOT NULL,
        [SourceLabel] nvarchar(150) NOT NULL,
        [VatBasisPoints] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TariffVersions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [Meters] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [SerialNumber] nvarchar(50) NOT NULL,
        [StartYear] int NOT NULL,
        [StartMonth] int NOT NULL,
        [InitialIndex] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Meters] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Meters_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [TariffTiers] (
        [Id] int NOT NULL IDENTITY,
        [TariffVersionId] int NOT NULL,
        [TierOrder] int NOT NULL,
        [UpperBoundKwh] int NULL,
        [UnitPriceVnd] bigint NOT NULL,
        CONSTRAINT [PK_TariffTiers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TariffTiers_TariffVersions_TariffVersionId] FOREIGN KEY ([TariffVersionId]) REFERENCES [TariffVersions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [MeterReadings] (
        [Id] int NOT NULL IDENTITY,
        [MeterId] int NOT NULL,
        [BillingPeriodId] int NOT NULL,
        [OldIndex] int NOT NULL,
        [NewIndex] int NOT NULL,
        [ConsumptionKwh] int NOT NULL,
        [Status] int NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [IssuedAt] datetime2 NULL,
        CONSTRAINT [PK_MeterReadings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MeterReadings_BillingPeriods_BillingPeriodId] FOREIGN KEY ([BillingPeriodId]) REFERENCES [BillingPeriods] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MeterReadings_Meters_MeterId] FOREIGN KEY ([MeterId]) REFERENCES [Meters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [Invoices] (
        [Id] int NOT NULL IDENTITY,
        [InvoiceNumber] nvarchar(40) NOT NULL,
        [MeterReadingId] int NOT NULL,
        [MeterId] int NOT NULL,
        [BillingPeriodId] int NOT NULL,
        [TariffVersionId] int NOT NULL,
        [CustomerCodeSnapshot] nvarchar(32) NOT NULL,
        [CustomerNameSnapshot] nvarchar(120) NOT NULL,
        [CustomerAddressSnapshot] nvarchar(250) NOT NULL,
        [MeterSerialSnapshot] nvarchar(50) NOT NULL,
        [TariffSourceSnapshot] nvarchar(150) NOT NULL,
        [PeriodYear] int NOT NULL,
        [PeriodMonth] int NOT NULL,
        [OldIndex] int NOT NULL,
        [NewIndex] int NOT NULL,
        [ConsumptionKwh] int NOT NULL,
        [SubtotalVnd] bigint NOT NULL,
        [VatBasisPoints] int NOT NULL,
        [VatAmountVnd] bigint NOT NULL,
        [TotalVnd] bigint NOT NULL,
        [IssuedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Invoices_BillingPeriods_BillingPeriodId] FOREIGN KEY ([BillingPeriodId]) REFERENCES [BillingPeriods] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_MeterReadings_MeterReadingId] FOREIGN KEY ([MeterReadingId]) REFERENCES [MeterReadings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_Meters_MeterId] FOREIGN KEY ([MeterId]) REFERENCES [Meters] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_TariffVersions_TariffVersionId] FOREIGN KEY ([TariffVersionId]) REFERENCES [TariffVersions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [InvoiceLines] (
        [Id] int NOT NULL IDENTITY,
        [InvoiceId] int NOT NULL,
        [TierOrder] int NOT NULL,
        [TierDescription] nvarchar(120) NOT NULL,
        [FromKwh] int NOT NULL,
        [ToKwh] int NULL,
        [Kwh] int NOT NULL,
        [UnitPriceVnd] bigint NOT NULL,
        [LineAmountVnd] bigint NOT NULL,
        CONSTRAINT [PK_InvoiceLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InvoiceLines_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE TABLE [Payments] (
        [Id] int NOT NULL IDENTITY,
        [InvoiceId] int NOT NULL,
        [AmountVnd] bigint NOT NULL,
        [PaidAt] datetime2 NOT NULL,
        [Note] nvarchar(250) NOT NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payments_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BillingPeriods_Year_Month] ON [BillingPeriods] ([Year], [Month]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Customers_Code] ON [Customers] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InvoiceLines_InvoiceId_TierOrder] ON [InvoiceLines] ([InvoiceId], [TierOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invoices_BillingPeriodId] ON [Invoices] ([BillingPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Invoices_InvoiceNumber] ON [Invoices] ([InvoiceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Invoices_MeterId_BillingPeriodId] ON [Invoices] ([MeterId], [BillingPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Invoices_MeterReadingId] ON [Invoices] ([MeterReadingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invoices_TariffVersionId] ON [Invoices] ([TariffVersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MeterReadings_BillingPeriodId] ON [MeterReadings] ([BillingPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MeterReadings_MeterId_BillingPeriodId] ON [MeterReadings] ([MeterId], [BillingPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Meters_CustomerId] ON [Meters] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Meters_SerialNumber] ON [Meters] ([SerialNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payments_InvoiceId] ON [Payments] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TariffTiers_TariffVersionId_TierOrder] ON [TariffTiers] ([TariffVersionId], [TierOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TariffVersions_EffectiveFrom] ON [TariffVersions] ([EffectiveFrom]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202014200_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202014200_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    DROP INDEX [IX_TariffVersions_EffectiveFrom] ON [TariffVersions];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    ALTER TABLE [TariffVersions] ADD [CustomerType] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    ALTER TABLE [Payments] ADD [PaymentMethod] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    ALTER TABLE [MeterReadings] ADD [CarryoverKwh] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    ALTER TABLE [Invoices] ADD [CarryoverKwh] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    ALTER TABLE [Invoices] ADD [CustomerTypeSnapshot] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    ALTER TABLE [Customers] ADD [CustomerType] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE TABLE [AppUsers] (
        [Id] int NOT NULL IDENTITY,
        [Username] nvarchar(50) NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [PasswordHash] nvarchar(200) NOT NULL,
        [Role] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AppUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] int NOT NULL IDENTITY,
        [Timestamp] datetime2 NOT NULL,
        [Username] nvarchar(50) NOT NULL,
        [ActorFullName] nvarchar(120) NOT NULL,
        [ActorRole] nvarchar(40) NOT NULL,
        [Action] nvarchar(80) NOT NULL,
        [EntityType] nvarchar(50) NOT NULL,
        [EntityKey] nvarchar(80) NOT NULL,
        [Summary] nvarchar(400) NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE TABLE [MeterReplacements] (
        [Id] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [OldMeterId] int NOT NULL,
        [NewMeterId] int NOT NULL,
        [PeriodYear] int NOT NULL,
        [PeriodMonth] int NOT NULL,
        [OldMeterStartIndex] int NOT NULL,
        [OldMeterFinalIndex] int NOT NULL,
        [OldMeterKwh] int NOT NULL,
        [NewMeterInitialIndex] int NOT NULL,
        [Reason] nvarchar(250) NOT NULL,
        [ReplacedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MeterReplacements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MeterReplacements_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MeterReplacements_Meters_NewMeterId] FOREIGN KEY ([NewMeterId]) REFERENCES [Meters] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MeterReplacements_Meters_OldMeterId] FOREIGN KEY ([OldMeterId]) REFERENCES [Meters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TariffVersions_CustomerType_EffectiveFrom] ON [TariffVersions] ([CustomerType], [EffectiveFrom]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AppUsers_Username] ON [AppUsers] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Timestamp] ON [AuditLogs] ([Timestamp]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE INDEX [IX_MeterReplacements_CustomerId_ReplacedAt] ON [MeterReplacements] ([CustomerId], [ReplacedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MeterReplacements_NewMeterId] ON [MeterReplacements] ([NewMeterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    CREATE INDEX [IX_MeterReplacements_OldMeterId] ON [MeterReplacements] ([OldMeterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202053036_AddStage2EnterpriseFeatures'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202053036_AddStage2EnterpriseFeatures', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202054702_AddStage3ConcurrencyRowVersion'
)
BEGIN
    ALTER TABLE [TariffVersions] ADD [RowVersion] rowversion NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202054702_AddStage3ConcurrencyRowVersion'
)
BEGIN
    ALTER TABLE [MeterReadings] ADD [RowVersion] rowversion NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202054702_AddStage3ConcurrencyRowVersion'
)
BEGIN
    ALTER TABLE [Customers] ADD [RowVersion] rowversion NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202054702_AddStage3ConcurrencyRowVersion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202054702_AddStage3ConcurrencyRowVersion', N'10.0.15');
END;

COMMIT;
GO

