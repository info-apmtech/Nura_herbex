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
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [coupons] (
        [Code] nvarchar(64) NOT NULL,
        [DiscountType] nvarchar(max) NOT NULL,
        [DiscountValue] decimal(18,2) NOT NULL,
        [MinOrderAmount] decimal(18,2) NOT NULL,
        [MaxDiscountCap] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [ExpiresAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_coupons] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [customers] (
        [Id] nvarchar(32) NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Phone] nvarchar(32) NOT NULL,
        [PasswordHash] nvarchar(max) NOT NULL,
        [ShippingAddress] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_customers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [orders] (
        [Id] nvarchar(32) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [CustomerName] nvarchar(200) NOT NULL,
        [CustomerEmail] nvarchar(256) NOT NULL,
        [CustomerPhone] nvarchar(32) NOT NULL,
        [CustomerId] nvarchar(32) NULL,
        [ShippingAddress] nvarchar(max) NOT NULL,
        [Items] nvarchar(max) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [ShippingFee] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [CouponCode] nvarchar(max) NULL,
        [PaymentMethod] nvarchar(16) NOT NULL,
        [PaymentStatus] nvarchar(32) NOT NULL,
        [PaymentRef] nvarchar(max) NULL,
        [PayuTxnId] nvarchar(max) NULL,
        [FulfillmentStatus] nvarchar(32) NOT NULL,
        [ShiprocketOrderId] nvarchar(max) NULL,
        [ShiprocketShipmentId] nvarchar(max) NULL,
        [ShiprocketAwb] nvarchar(64) NULL,
        [ShiprocketCourier] nvarchar(max) NULL,
        [ShippingLabelUrl] nvarchar(max) NULL,
        [DeliveryStatus] nvarchar(max) NOT NULL,
        [DeliveryTrackingEvents] nvarchar(max) NOT NULL,
        [Notes] nvarchar(max) NULL,
        CONSTRAINT [PK_orders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [payments] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] nvarchar(32) NOT NULL,
        [Provider] nvarchar(max) NOT NULL,
        [GatewayOrderId] nvarchar(max) NULL,
        [GatewayPaymentId] nvarchar(450) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(max) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [GatewayResponse] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_payments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [products] (
        [Id] nvarchar(64) NOT NULL,
        [Sku] nvarchar(64) NOT NULL,
        [Name] nvarchar(300) NOT NULL,
        [Subtitle] nvarchar(max) NULL,
        [Description] nvarchar(max) NULL,
        [Price] decimal(18,2) NOT NULL,
        [CompareAtPrice] decimal(18,2) NULL,
        [CostPrice] decimal(18,2) NOT NULL,
        [StockQuantity] int NOT NULL,
        [WeightKg] decimal(9,3) NOT NULL,
        [LengthCm] decimal(9,2) NOT NULL,
        [BreadthCm] decimal(9,2) NOT NULL,
        [HeightCm] decimal(9,2) NOT NULL,
        [HsnCode] nvarchar(max) NOT NULL,
        [FssaiLicense] nvarchar(max) NULL,
        [Category] nvarchar(max) NULL,
        [ImageUrl] nvarchar(max) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_products] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [reviews] (
        [Id] nvarchar(32) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [City] nvarchar(max) NULL,
        [Rating] int NOT NULL,
        [Title] nvarchar(max) NULL,
        [Body] nvarchar(max) NOT NULL,
        [Verified] bit NOT NULL,
        [Approved] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_reviews] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [site_settings] (
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_site_settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [trust_batches] (
        [Id] nvarchar(64) NOT NULL,
        [BatchNo] nvarchar(64) NOT NULL,
        [ProductName] nvarchar(max) NOT NULL,
        [PackSize] nvarchar(max) NOT NULL,
        [MfgDate] nvarchar(max) NOT NULL,
        [ExpDate] nvarchar(max) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [DocumentName] nvarchar(max) NULL,
        [DocumentUrl] nvarchar(max) NULL,
        [DocumentType] nvarchar(max) NULL,
        [FileSize] nvarchar(max) NULL,
        [LabName] nvarchar(max) NULL,
        [Notes] nvarchar(max) NULL,
        [QualityChecks] nvarchar(max) NOT NULL,
        [Documents] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_trust_batches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE TABLE [whatsapp_messages] (
        [Id] bigint NOT NULL IDENTITY,
        [Direction] nvarchar(max) NOT NULL,
        [WaMessageId] nvarchar(200) NOT NULL,
        [Phone] nvarchar(32) NOT NULL,
        [ProfileName] nvarchar(max) NULL,
        [Type] nvarchar(max) NOT NULL,
        [Body] nvarchar(max) NULL,
        [Status] nvarchar(max) NOT NULL,
        [OrderId] nvarchar(max) NULL,
        [RawPayload] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_whatsapp_messages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_customers_Email] ON [customers] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_customers_Phone] ON [customers] ([Phone]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_orders_CreatedAt] ON [orders] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_orders_CustomerPhone] ON [orders] ([CustomerPhone]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_orders_ShiprocketAwb] ON [orders] ([ShiprocketAwb]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_payments_GatewayPaymentId] ON [payments] ([GatewayPaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_payments_OrderId] ON [payments] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_products_Sku] ON [products] ([Sku]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_trust_batches_BatchNo] ON [trust_batches] ([BatchNo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_whatsapp_messages_CreatedAt] ON [whatsapp_messages] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_whatsapp_messages_WaMessageId] ON [whatsapp_messages] ([WaMessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005073351_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261005073351_InitialCreate', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005100207_AddPaymentAttempts'
)
BEGIN
    CREATE TABLE [payment_attempts] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] nvarchar(32) NOT NULL,
        [TxnId] nvarchar(128) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [FailureReason] nvarchar(500) NULL,
        [GatewayStatus] nvarchar(64) NULL,
        [PayuPaymentId] nvarchar(64) NULL,
        [PaymentMode] nvarchar(32) NULL,
        [CustomerName] nvarchar(200) NOT NULL,
        [CustomerEmail] nvarchar(256) NOT NULL,
        [CustomerPhone] nvarchar(32) NOT NULL,
        [OrderSnapshotJson] nvarchar(max) NOT NULL,
        [GatewayResponse] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_payment_attempts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005100207_AddPaymentAttempts'
)
BEGIN
    CREATE INDEX [IX_payment_attempts_CreatedAt] ON [payment_attempts] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005100207_AddPaymentAttempts'
)
BEGIN
    CREATE INDEX [IX_payment_attempts_OrderId] ON [payment_attempts] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005100207_AddPaymentAttempts'
)
BEGIN
    CREATE INDEX [IX_payment_attempts_TxnId] ON [payment_attempts] ([TxnId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005100207_AddPaymentAttempts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261005100207_AddPaymentAttempts', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261007040005_AddOrderCourier'
)
BEGIN
    ALTER TABLE [orders] ADD [Courier] nvarchar(16) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261007040005_AddOrderCourier'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261007040005_AddOrderCourier', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009035517_AddCustomerProfileImage'
)
BEGIN
    ALTER TABLE [customers] ADD [ProfileImageData] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009035517_AddCustomerProfileImage'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261009035517_AddCustomerProfileImage', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009045700_AddReviewCustomerLink'
)
BEGIN
    ALTER TABLE [reviews] ADD [CustomerId] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009045700_AddReviewCustomerLink'
)
BEGIN
    CREATE INDEX [IX_reviews_CustomerId] ON [reviews] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009045700_AddReviewCustomerLink'
)
BEGIN
    ALTER TABLE [reviews] ADD CONSTRAINT [FK_reviews_customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [customers] ([Id]) ON DELETE SET NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009045700_AddReviewCustomerLink'
)
BEGIN
    ;WITH UniqueMatches AS
    (
        SELECT r.[Id], MIN(c.[Id]) AS [CustomerId]
        FROM [reviews] AS r
        INNER JOIN [customers] AS c
            ON LOWER(LTRIM(RTRIM(c.[FullName]))) = LOWER(LTRIM(RTRIM(r.[Name])))
        WHERE NULLIF(LTRIM(RTRIM(r.[Name])), N'') IS NOT NULL
        GROUP BY r.[Id]
        HAVING COUNT_BIG(*) = 1
    )
    UPDATE r
    SET [CustomerId] = m.[CustomerId]
    FROM [reviews] AS r
    INNER JOIN UniqueMatches AS m ON m.[Id] = r.[Id]
    WHERE r.[CustomerId] IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009045700_AddReviewCustomerLink'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261009045700_AddReviewCustomerLink', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [DeliveredAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [FulfillmentReadyAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [LastShippingEventAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [LastTrackingCheckedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [ParcelBreadthCm] decimal(9,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [ParcelHeightCm] decimal(9,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [ParcelLengthCm] decimal(9,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [ParcelWeightKg] decimal(9,3) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [PickedUpAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [ShipmentBookedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    ALTER TABLE [orders] ADD [ShipmentClientOrderId] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_orders_Courier_ShiprocketAwb] ON [orders] ([Courier], [ShiprocketAwb]) WHERE [Courier] = ''Shadowfax'' AND [ShiprocketAwb] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_orders_ShipmentClientOrderId] ON [orders] ([ShipmentClientOrderId]) WHERE [ShipmentClientOrderId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261009103123_AddShadowfaxFulfillment'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261009103123_AddShadowfaxFulfillment', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    ALTER TABLE [whatsapp_messages] ADD [LeadId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE TABLE [conversations] (
        [Id] bigint NOT NULL IDENTITY,
        [LeadId] bigint NOT NULL,
        [LastInboundAt] datetime2 NULL,
        [LastOutboundAt] datetime2 NULL,
        [UnreadCount] int NOT NULL,
        [ServiceWindowExpiresAt] datetime2 NULL,
        CONSTRAINT [PK_conversations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE TABLE [lead_source_events] (
        [Id] bigint NOT NULL IDENTITY,
        [LeadId] bigint NOT NULL,
        [Source] nvarchar(32) NOT NULL,
        [Detail] nvarchar(max) NULL,
        [ReferralJson] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_lead_source_events] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE TABLE [lead_status_history] (
        [Id] bigint NOT NULL IDENTITY,
        [LeadId] bigint NOT NULL,
        [FromStatus] nvarchar(32) NULL,
        [ToStatus] nvarchar(32) NOT NULL,
        [Note] nvarchar(max) NULL,
        [ChangedBy] nvarchar(200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_lead_status_history] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE TABLE [leads] (
        [Id] bigint NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        [Phone] nvarchar(32) NOT NULL,
        [Email] nvarchar(200) NULL,
        [Source] nvarchar(32) NOT NULL,
        [SourceDetail] nvarchar(500) NULL,
        [Status] nvarchar(32) NOT NULL,
        [ConsentStatus] nvarchar(32) NOT NULL,
        [ConsentAt] datetime2 NULL,
        [ConsentSource] nvarchar(64) NULL,
        [FirstMessage] nvarchar(max) NULL,
        [Notes] nvarchar(max) NULL,
        [CustomerId] nvarchar(64) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [LastContactAt] datetime2 NOT NULL,
        [ConvertedAt] datetime2 NULL,
        CONSTRAINT [PK_leads] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE INDEX [IX_whatsapp_messages_LeadId] ON [whatsapp_messages] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_conversations_LeadId] ON [conversations] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE INDEX [IX_lead_source_events_LeadId] ON [lead_source_events] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE INDEX [IX_lead_status_history_LeadId] ON [lead_status_history] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_leads_Phone] ON [leads] ([Phone]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    CREATE INDEX [IX_leads_Status_LastContactAt] ON [leads] ([Status], [LastContactAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015082529_AddLeadCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261015082529_AddLeadCrm', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    ALTER TABLE [leads] ADD [AssignedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    ALTER TABLE [leads] ADD [AssignedToEmployeeId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    CREATE TABLE [employees] (
        [Id] bigint NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [Phone] nvarchar(32) NOT NULL,
        [PasswordHash] nvarchar(400) NOT NULL,
        [Role] nvarchar(16) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [LastLoginAt] datetime2 NULL,
        [LastAssignedAt] datetime2 NULL,
        CONSTRAINT [PK_employees] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    CREATE TABLE [lead_assignment_history] (
        [Id] bigint NOT NULL IDENTITY,
        [LeadId] bigint NOT NULL,
        [FromEmployeeId] bigint NULL,
        [ToEmployeeId] bigint NULL,
        [Reason] nvarchar(500) NULL,
        [ChangedBy] nvarchar(200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_lead_assignment_history] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    CREATE INDEX [IX_leads_AssignedToEmployeeId] ON [leads] ([AssignedToEmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    CREATE UNIQUE INDEX [IX_employees_Email] ON [employees] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    CREATE INDEX [IX_lead_assignment_history_LeadId] ON [lead_assignment_history] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261015123223_AddEmployeesAndAssignment'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261015123223_AddEmployeesAndAssignment', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE TABLE [follow_ups] (
        [Id] bigint NOT NULL IDENTITY,
        [LeadId] bigint NOT NULL,
        [OrderId] nvarchar(64) NULL,
        [AssignedToEmployeeId] bigint NULL,
        [Type] nvarchar(16) NOT NULL,
        [Title] nvarchar(300) NOT NULL,
        [Notes] nvarchar(max) NULL,
        [SuggestedMessage] nvarchar(max) NULL,
        [DueAt] datetime2 NOT NULL,
        [RemindAt] datetime2 NULL,
        [ReminderSentAt] datetime2 NULL,
        [DueNotifiedAt] datetime2 NULL,
        [EscalatedAt] datetime2 NULL,
        [Status] nvarchar(16) NOT NULL,
        [Outcome] nvarchar(500) NULL,
        [CompletedAt] datetime2 NULL,
        [CompletedBy] nvarchar(200) NULL,
        [Source] nvarchar(16) NOT NULL,
        [EnrollmentId] bigint NULL,
        [StepKey] nvarchar(64) NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_follow_ups] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE TABLE [journey_enrollments] (
        [Id] bigint NOT NULL IDENTITY,
        [LeadId] bigint NOT NULL,
        [OrderId] nvarchar(64) NOT NULL,
        [AnchorAt] datetime2 NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [StoppedReason] nvarchar(300) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_journey_enrollments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE TABLE [notifications] (
        [Id] bigint NOT NULL IDENTITY,
        [EmployeeId] bigint NULL,
        [Kind] nvarchar(16) NOT NULL,
        [Title] nvarchar(300) NOT NULL,
        [Body] nvarchar(max) NULL,
        [Link] nvarchar(200) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ReadAt] datetime2 NULL,
        CONSTRAINT [PK_notifications] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE INDEX [IX_follow_ups_AssignedToEmployeeId_Status_DueAt] ON [follow_ups] ([AssignedToEmployeeId], [Status], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE INDEX [IX_follow_ups_LeadId] ON [follow_ups] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_follow_ups_OrderId_StepKey] ON [follow_ups] ([OrderId], [StepKey]) WHERE [OrderId] IS NOT NULL AND [StepKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE INDEX [IX_journey_enrollments_LeadId] ON [journey_enrollments] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE UNIQUE INDEX [IX_journey_enrollments_OrderId] ON [journey_enrollments] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    CREATE INDEX [IX_notifications_EmployeeId_ReadAt_CreatedAt] ON [notifications] ([EmployeeId], [ReadAt], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016035718_AddFollowUps'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261016035718_AddFollowUps', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016041532_AddMessageSender'
)
BEGIN
    ALTER TABLE [whatsapp_messages] ADD [SentBy] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016041532_AddMessageSender'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261016041532_AddMessageSender', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016044109_AddWhatsAppMediaAndReactions'
)
BEGIN
    ALTER TABLE [whatsapp_messages] ADD [MediaFile] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016044109_AddWhatsAppMediaAndReactions'
)
BEGIN
    ALTER TABLE [whatsapp_messages] ADD [MediaId] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016044109_AddWhatsAppMediaAndReactions'
)
BEGIN
    ALTER TABLE [whatsapp_messages] ADD [MediaMime] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016044109_AddWhatsAppMediaAndReactions'
)
BEGIN
    ALTER TABLE [whatsapp_messages] ADD [MediaName] nvarchar(260) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016044109_AddWhatsAppMediaAndReactions'
)
BEGIN
    ALTER TABLE [whatsapp_messages] ADD [Reaction] nvarchar(16) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016044109_AddWhatsAppMediaAndReactions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261016044109_AddWhatsAppMediaAndReactions', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    ALTER TABLE [employees] ADD [DepartmentId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    ALTER TABLE [employees] ADD [DesignationId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE TABLE [departments] (
        [Id] bigint NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        [Description] nvarchar(500) NULL,
        [HeadEmployeeId] bigint NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_departments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE TABLE [designations] (
        [Id] bigint NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        [Description] nvarchar(500) NULL,
        [DepartmentId] bigint NULL,
        [Level] int NOT NULL,
        [IsActive] bit NOT NULL,
        [RightsJson] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_designations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE TABLE [task_activity] (
        [Id] bigint NOT NULL IDENTITY,
        [TaskId] bigint NOT NULL,
        [Actor] nvarchar(200) NOT NULL,
        [Text] nvarchar(500) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_task_activity] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE TABLE [task_checklist] (
        [Id] bigint NOT NULL IDENTITY,
        [TaskId] bigint NOT NULL,
        [Text] nvarchar(300) NOT NULL,
        [Done] bit NOT NULL,
        [Position] int NOT NULL,
        CONSTRAINT [PK_task_checklist] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE TABLE [task_comments] (
        [Id] bigint NOT NULL IDENTITY,
        [TaskId] bigint NOT NULL,
        [AuthorEmployeeId] bigint NULL,
        [Author] nvarchar(200) NOT NULL,
        [Body] nvarchar(4000) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_task_comments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE TABLE [work_tasks] (
        [Id] bigint NOT NULL IDENTITY,
        [Title] nvarchar(300) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Status] nvarchar(16) NOT NULL,
        [Priority] nvarchar(16) NOT NULL,
        [DueAt] datetime2 NULL,
        [AssignedToEmployeeId] bigint NULL,
        [CreatedByEmployeeId] bigint NULL,
        [CreatedByName] nvarchar(200) NOT NULL,
        [DepartmentId] bigint NULL,
        [LeadId] bigint NULL,
        [OrderId] nvarchar(64) NULL,
        [Tags] nvarchar(300) NULL,
        [Repeat] nvarchar(16) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [ReminderSentAt] datetime2 NULL,
        [OverdueNotifiedAt] datetime2 NULL,
        CONSTRAINT [PK_work_tasks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE INDEX [IX_employees_DesignationId] ON [employees] ([DesignationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE UNIQUE INDEX [IX_departments_Name] ON [departments] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE UNIQUE INDEX [IX_designations_Name] ON [designations] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE INDEX [IX_task_activity_TaskId] ON [task_activity] ([TaskId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE INDEX [IX_task_checklist_TaskId] ON [task_checklist] ([TaskId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE INDEX [IX_task_comments_TaskId] ON [task_comments] ([TaskId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE INDEX [IX_work_tasks_AssignedToEmployeeId_Status_DueAt] ON [work_tasks] ([AssignedToEmployeeId], [Status], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE INDEX [IX_work_tasks_DepartmentId] ON [work_tasks] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    CREATE INDEX [IX_work_tasks_LeadId] ON [work_tasks] ([LeadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016053102_AddOrganizationAndTasks'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261016053102_AddOrganizationAndTasks', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024044723_AddProductInfoFields'
)
BEGIN
    ALTER TABLE [products] ADD [Badge] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024044723_AddProductInfoFields'
)
BEGIN
    ALTER TABLE [products] ADD [Directions] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024044723_AddProductInfoFields'
)
BEGIN
    ALTER TABLE [products] ADD [Highlights] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024044723_AddProductInfoFields'
)
BEGIN
    ALTER TABLE [products] ADD [Ingredients] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024044723_AddProductInfoFields'
)
BEGIN
    ALTER TABLE [products] ADD [ServingInfo] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024044723_AddProductInfoFields'
)
BEGIN
    ALTER TABLE [products] ADD [ShortName] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024044723_AddProductInfoFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261024044723_AddProductInfoFields', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261025054818_AddEmployeePresence'
)
BEGIN
    ALTER TABLE [employees] ADD [LastSeenAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261025054818_AddEmployeePresence'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261025054818_AddEmployeePresence', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026101645_AddEmployeeWhatsAppActive'
)
BEGIN
    ALTER TABLE [employees] ADD [WhatsAppActive] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026101645_AddEmployeeWhatsAppActive'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261026101645_AddEmployeeWhatsAppActive', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    IF COL_LENGTH('work_tasks', 'StartAt') IS NULL ALTER TABLE [work_tasks] ADD [StartAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    IF COL_LENGTH('work_tasks', 'StartSoonNotifiedAt') IS NULL ALTER TABLE [work_tasks] ADD [StartSoonNotifiedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    IF COL_LENGTH('work_tasks', 'StartedNotifiedAt') IS NULL ALTER TABLE [work_tasks] ADD [StartedNotifiedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    IF COL_LENGTH('task_checklist', 'AddedAt') IS NULL ALTER TABLE [task_checklist] ADD [AddedAt] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    IF COL_LENGTH('task_checklist', 'AddedByName') IS NULL ALTER TABLE [task_checklist] ADD [AddedByName] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    IF COL_LENGTH('task_checklist', 'DoneAt') IS NULL ALTER TABLE [task_checklist] ADD [DoneAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    IF COL_LENGTH('task_checklist', 'DoneByName') IS NULL ALTER TABLE [task_checklist] ADD [DoneByName] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261028131322_AddTaskStartDateAndChecklistAudit'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261028131322_AddTaskStartDateAndChecklistAudit', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104000000_RenumberOrdersTo14Digits'
)
BEGIN

    IF OBJECT_ID('tempdb..#order_map') IS NOT NULL DROP TABLE #order_map;

    SELECT o.Id AS OldId,
           CONVERT(varchar(6), o.CreatedAt, 12)
             + RIGHT('00000000' + CAST(10000000 + ROW_NUMBER() OVER (PARTITION BY CONVERT(varchar(6), o.CreatedAt, 12) ORDER BY o.CreatedAt, o.Id) AS varchar(12)), 8) AS NewId
    INTO #order_map
    FROM orders o
    WHERE o.Id LIKE '%[^0-9]%' OR LEN(o.Id) NOT BETWEEN 12 AND 15;

    -- Keep the courier reference of Shadowfax shipments that were booked under the old number.
    UPDATE o SET ShipmentClientOrderId = o.Id
    FROM orders o JOIN #order_map m ON m.OldId = o.Id
    WHERE o.ShipmentClientOrderId IS NULL AND o.Courier = 'Shadowfax' AND o.ShiprocketAwb IS NOT NULL;

    UPDATE t SET OrderId = m.NewId FROM payments t JOIN #order_map m ON m.OldId = t.OrderId;
    UPDATE t SET OrderId = m.NewId FROM payment_attempts t JOIN #order_map m ON m.OldId = t.OrderId;
    UPDATE t SET OrderId = m.NewId FROM whatsapp_messages t JOIN #order_map m ON m.OldId = t.OrderId;
    UPDATE t SET OrderId = m.NewId FROM follow_ups t JOIN #order_map m ON m.OldId = t.OrderId;
    UPDATE t SET OrderId = m.NewId FROM journey_enrollments t JOIN #order_map m ON m.OldId = t.OrderId;
    UPDATE t SET OrderId = m.NewId FROM work_tasks t JOIN #order_map m ON m.OldId = t.OrderId;

    UPDATE o SET Id = m.NewId FROM orders o JOIN #order_map m ON m.OldId = o.Id;

    DROP TABLE #order_map;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104000000_RenumberOrdersTo14Digits'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261104000000_RenumberOrdersTo14Digits', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106045338_AddCustomerCare'
)
BEGIN
    ALTER TABLE [leads] ADD [ConvertedByEmployeeId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106045338_AddCustomerCare'
)
BEGIN
    ALTER TABLE [leads] ADD [CustomerSince] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106045338_AddCustomerCare'
)
BEGIN
    ALTER TABLE [leads] ADD [WelcomeSentAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106045338_AddCustomerCare'
)
BEGIN
    UPDATE leads
    SET CustomerSince = COALESCE(ConvertedAt, CreatedAt),
        ConvertedByEmployeeId = AssignedToEmployeeId,
        WelcomeSentAt = SYSUTCDATETIME()
    WHERE Status = 'converted' AND CustomerSince IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106045338_AddCustomerCare'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106045338_AddCustomerCare', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106055411_AddAdInsights'
)
BEGIN
    CREATE TABLE [ad_insights_daily] (
        [Id] bigint NOT NULL IDENTITY,
        [Date] date NOT NULL,
        [AdId] nvarchar(40) NOT NULL,
        [AdName] nvarchar(300) NOT NULL,
        [AdSetId] nvarchar(40) NOT NULL,
        [AdSetName] nvarchar(300) NOT NULL,
        [CampaignId] nvarchar(40) NOT NULL,
        [CampaignName] nvarchar(300) NOT NULL,
        [Spend] decimal(18,2) NOT NULL,
        [Impressions] bigint NOT NULL,
        [Clicks] bigint NOT NULL,
        [Conversations] bigint NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ad_insights_daily] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106055411_AddAdInsights'
)
BEGIN
    CREATE INDEX [IX_ad_insights_daily_CampaignId] ON [ad_insights_daily] ([CampaignId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106055411_AddAdInsights'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ad_insights_daily_Date_AdId] ON [ad_insights_daily] ([Date], [AdId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106055411_AddAdInsights'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106055411_AddAdInsights', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109063500_BackfillChangedByEmployeeId'
)
BEGIN

    UPDATE h
    SET h.ChangedBy = CAST(e.Id AS nvarchar(200))
    FROM lead_assignment_history h
    JOIN employees e ON LOWER(LTRIM(RTRIM(h.ChangedBy))) = LOWER(LTRIM(RTRIM(e.Email)))
    WHERE LOWER(LTRIM(RTRIM(h.ChangedBy))) NOT IN ('auto', 'system', 'journey')
      AND TRY_CAST(h.ChangedBy AS bigint) IS NULL;

    UPDATE h
    SET h.ChangedBy = CAST(e.Id AS nvarchar(200))
    FROM lead_assignment_history h
    JOIN employees e ON LOWER(LTRIM(RTRIM(h.ChangedBy))) = LOWER(LTRIM(RTRIM(e.Name)))
    WHERE LOWER(LTRIM(RTRIM(h.ChangedBy))) NOT IN ('auto', 'system', 'journey')
      AND TRY_CAST(h.ChangedBy AS bigint) IS NULL
      AND (SELECT COUNT(*) FROM employees e2 WHERE LOWER(LTRIM(RTRIM(e2.Name))) = LOWER(LTRIM(RTRIM(e.Name)))) = 1;

    UPDATE h
    SET h.ChangedBy = CAST(e.Id AS nvarchar(200))
    FROM lead_status_history h
    JOIN employees e ON LOWER(LTRIM(RTRIM(h.ChangedBy))) = LOWER(LTRIM(RTRIM(e.Email)))
    WHERE LOWER(LTRIM(RTRIM(h.ChangedBy))) NOT IN ('auto', 'system', 'journey')
      AND TRY_CAST(h.ChangedBy AS bigint) IS NULL;

    UPDATE h
    SET h.ChangedBy = CAST(e.Id AS nvarchar(200))
    FROM lead_status_history h
    JOIN employees e ON LOWER(LTRIM(RTRIM(h.ChangedBy))) = LOWER(LTRIM(RTRIM(e.Name)))
    WHERE LOWER(LTRIM(RTRIM(h.ChangedBy))) NOT IN ('auto', 'system', 'journey')
      AND TRY_CAST(h.ChangedBy AS bigint) IS NULL
      AND (SELECT COUNT(*) FROM employees e2 WHERE LOWER(LTRIM(RTRIM(e2.Name))) = LOWER(LTRIM(RTRIM(e.Name)))) = 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109063500_BackfillChangedByEmployeeId'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109063500_BackfillChangedByEmployeeId', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109071545_ConvertEmployeeRoleAndCouponDiscountTypeToEnum'
)
BEGIN

    DECLARE @empDc nvarchar(max);
    SELECT @empDc = N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
    FROM sys.default_constraints dc
    JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    JOIN sys.tables t ON t.object_id = dc.parent_object_id
    JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE dc.parent_object_id = OBJECT_ID(N'employees') AND c.name = N'Role';
    IF @empDc IS NOT NULL EXEC sp_executesql @empDc;

    UPDATE [employees]
    SET [Role] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Role] AS nvarchar(32))))) IN (N'admin', N'1') THEN N'1'
        ELSE N'2'
    END;

    DECLARE @couponDc nvarchar(max);
    SELECT @couponDc = N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
    FROM sys.default_constraints dc
    JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    JOIN sys.tables t ON t.object_id = dc.parent_object_id
    JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE dc.parent_object_id = OBJECT_ID(N'coupons') AND c.name = N'DiscountType';
    IF @couponDc IS NOT NULL EXEC sp_executesql @couponDc;

    UPDATE [coupons]
    SET [DiscountType] = CASE
        WHEN UPPER(LTRIM(RTRIM(CAST([DiscountType] AS nvarchar(32))))) IN (N'FIXED', N'2') THEN N'2'
        ELSE N'1'
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109071545_ConvertEmployeeRoleAndCouponDiscountTypeToEnum'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[employees]') AND [c].[name] = N'Role');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [employees] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [employees] ALTER COLUMN [Role] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109071545_ConvertEmployeeRoleAndCouponDiscountTypeToEnum'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[coupons]') AND [c].[name] = N'DiscountType');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [coupons] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [coupons] ALTER COLUMN [DiscountType] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109071545_ConvertEmployeeRoleAndCouponDiscountTypeToEnum'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109071545_ConvertEmployeeRoleAndCouponDiscountTypeToEnum', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    DROP INDEX [IX_follow_ups_AssignedToEmployeeId_Status_DueAt] ON [follow_ups];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN

    DECLARE @dropDc nvarchar(max);
    WHILE 1 = 1
    BEGIN
        SET @dropDc = NULL;
        SELECT TOP (1) @dropDc = N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
        FROM sys.default_constraints dc
        JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
        JOIN sys.tables t ON t.object_id = dc.parent_object_id
        JOIN sys.schemas s ON s.schema_id = t.schema_id
        WHERE (dc.parent_object_id = OBJECT_ID(N'follow_ups') AND c.name IN (N'Status', N'Source'))
           OR (dc.parent_object_id = OBJECT_ID(N'lead_source_events') AND c.name = N'Source')
           OR (dc.parent_object_id = OBJECT_ID(N'lead_status_history') AND c.name IN (N'FromStatus', N'ToStatus'));
        IF @dropDc IS NULL BREAK;
        EXEC sp_executesql @dropDc;
    END;

    UPDATE [follow_ups]
    SET [Status] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'done', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'skipped', N'3') THEN N'3'
        ELSE N'1'
    END,
        [Source] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'journey', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'system', N'3') THEN N'3'
        ELSE N'1'
    END;

    UPDATE f
    SET f.CreatedBy = CAST(e.Id AS nvarchar(200))
    FROM follow_ups f
    JOIN employees e ON LOWER(LTRIM(RTRIM(f.CreatedBy))) = LOWER(LTRIM(RTRIM(e.Email)))
    WHERE f.CreatedBy IS NOT NULL
      AND LTRIM(RTRIM(f.CreatedBy)) <> N''
      AND LOWER(LTRIM(RTRIM(f.CreatedBy))) NOT IN (N'auto', N'system', N'journey')
      AND TRY_CAST(f.CreatedBy AS bigint) IS NULL;

    UPDATE f
    SET f.CreatedBy = CAST(e.Id AS nvarchar(200))
    FROM follow_ups f
    JOIN employees e ON LOWER(LTRIM(RTRIM(f.CreatedBy))) = LOWER(LTRIM(RTRIM(e.Name)))
    WHERE f.CreatedBy IS NOT NULL
      AND LTRIM(RTRIM(f.CreatedBy)) <> N''
      AND LOWER(LTRIM(RTRIM(f.CreatedBy))) NOT IN (N'auto', N'system', N'journey')
      AND TRY_CAST(f.CreatedBy AS bigint) IS NULL
      AND (SELECT COUNT(*) FROM employees e2 WHERE LOWER(LTRIM(RTRIM(e2.Name))) = LOWER(LTRIM(RTRIM(e.Name)))) = 1;

    UPDATE f
    SET f.CompletedBy = CAST(e.Id AS nvarchar(200))
    FROM follow_ups f
    JOIN employees e ON LOWER(LTRIM(RTRIM(f.CompletedBy))) = LOWER(LTRIM(RTRIM(e.Email)))
    WHERE f.CompletedBy IS NOT NULL
      AND LTRIM(RTRIM(f.CompletedBy)) <> N''
      AND LOWER(LTRIM(RTRIM(f.CompletedBy))) NOT IN (N'auto', N'system', N'journey')
      AND TRY_CAST(f.CompletedBy AS bigint) IS NULL;

    UPDATE f
    SET f.CompletedBy = CAST(e.Id AS nvarchar(200))
    FROM follow_ups f
    JOIN employees e ON LOWER(LTRIM(RTRIM(f.CompletedBy))) = LOWER(LTRIM(RTRIM(e.Name)))
    WHERE f.CompletedBy IS NOT NULL
      AND LTRIM(RTRIM(f.CompletedBy)) <> N''
      AND LOWER(LTRIM(RTRIM(f.CompletedBy))) NOT IN (N'auto', N'system', N'journey')
      AND TRY_CAST(f.CompletedBy AS bigint) IS NULL
      AND (SELECT COUNT(*) FROM employees e2 WHERE LOWER(LTRIM(RTRIM(e2.Name))) = LOWER(LTRIM(RTRIM(e.Name)))) = 1;

    UPDATE [lead_source_events]
    SET [Source] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'instagram', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'facebook', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'website', N'4') THEN N'4'
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'manual', N'5') THEN N'5'
        ELSE N'1'
    END;

    UPDATE [lead_status_history]
    SET [FromStatus] = CASE
        WHEN [FromStatus] IS NULL OR LTRIM(RTRIM(CAST([FromStatus] AS nvarchar(32)))) = N'' THEN NULL
        WHEN LOWER(LTRIM(RTRIM(CAST([FromStatus] AS nvarchar(32))))) IN (N'new', N'1') THEN N'1'
        WHEN LOWER(LTRIM(RTRIM(CAST([FromStatus] AS nvarchar(32))))) IN (N'interested', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([FromStatus] AS nvarchar(32))))) IN (N'follow-up', N'follow_up', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([FromStatus] AS nvarchar(32))))) IN (N'converted', N'4') THEN N'4'
        WHEN LOWER(LTRIM(RTRIM(CAST([FromStatus] AS nvarchar(32))))) IN (N'not-interested', N'not_interested', N'5') THEN N'5'
        ELSE NULL
    END,
        [ToStatus] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([ToStatus] AS nvarchar(32))))) IN (N'interested', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([ToStatus] AS nvarchar(32))))) IN (N'follow-up', N'follow_up', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([ToStatus] AS nvarchar(32))))) IN (N'converted', N'4') THEN N'4'
        WHEN LOWER(LTRIM(RTRIM(CAST([ToStatus] AS nvarchar(32))))) IN (N'not-interested', N'not_interested', N'5') THEN N'5'
        ELSE N'1'
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[lead_status_history]') AND [c].[name] = N'ToStatus');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [lead_status_history] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [lead_status_history] ALTER COLUMN [ToStatus] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[lead_status_history]') AND [c].[name] = N'FromStatus');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [lead_status_history] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [lead_status_history] ALTER COLUMN [FromStatus] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[lead_source_events]') AND [c].[name] = N'Source');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [lead_source_events] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [lead_source_events] ALTER COLUMN [Source] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[follow_ups]') AND [c].[name] = N'Status');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [follow_ups] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [follow_ups] ALTER COLUMN [Status] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[follow_ups]') AND [c].[name] = N'Source');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [follow_ups] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [follow_ups] ALTER COLUMN [Source] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    CREATE INDEX [IX_follow_ups_AssignedToEmployeeId_Status_DueAt] ON [follow_ups] ([AssignedToEmployeeId], [Status], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109074625_ConvertFollowUpAndLeadHistoryEnumsAndFollowUpActorIds', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    DROP INDEX [IX_leads_Status_LastContactAt] ON [leads];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN

    DECLARE @dropDc nvarchar(max);
    WHILE 1 = 1
    BEGIN
        SET @dropDc = NULL;
        SELECT TOP (1) @dropDc = N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
        FROM sys.default_constraints dc
        JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
        JOIN sys.tables t ON t.object_id = dc.parent_object_id
        JOIN sys.schemas s ON s.schema_id = t.schema_id
        WHERE (dc.parent_object_id = OBJECT_ID(N'products') AND c.name = N'Status')
           OR (dc.parent_object_id = OBJECT_ID(N'orders') AND c.name IN (N'PaymentMethod', N'PaymentStatus'))
           OR (dc.parent_object_id = OBJECT_ID(N'leads') AND c.name IN (N'Source', N'Status'));
        IF @dropDc IS NULL BREAK;
        EXEC sp_executesql @dropDc;
    END;

    UPDATE [products]
    SET [Status] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'draft', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'archived', N'3') THEN N'3'
        ELSE N'1'
    END;

    UPDATE [orders]
    SET [PaymentMethod] = CASE
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentMethod] AS nvarchar(16))))) IN (N'ONLINE', N'2') THEN N'2'
        ELSE N'1'
    END,
        [PaymentStatus] = CASE
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentStatus] AS nvarchar(32))))) IN (N'PAID', N'2') THEN N'2'
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentStatus] AS nvarchar(32))))) IN (N'FAILED', N'3') THEN N'3'
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentStatus] AS nvarchar(32))))) IN (N'REFUNDED', N'4') THEN N'4'
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentStatus] AS nvarchar(32))))) IN (N'COD_PENDING', N'COD-PENDING', N'CODPENDING', N'5') THEN N'5'
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentStatus] AS nvarchar(32))))) IN (N'COD_COLLECTED', N'COD-COLLECTED', N'CODCOLLECTED', N'6') THEN N'6'
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentStatus] AS nvarchar(32))))) IN (N'REFUND_PENDING', N'REFUND-PENDING', N'REFUNDPENDING', N'7') THEN N'7'
        WHEN UPPER(LTRIM(RTRIM(CAST([PaymentStatus] AS nvarchar(32))))) IN (N'CANCELLED', N'CANCELED', N'8') THEN N'8'
        ELSE N'1'
    END;

    UPDATE [leads]
    SET [Source] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'instagram', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'facebook', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'website', N'4') THEN N'4'
        WHEN LOWER(LTRIM(RTRIM(CAST([Source] AS nvarchar(32))))) IN (N'manual', N'5') THEN N'5'
        ELSE N'1'
    END,
        [Status] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'interested', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'follow-up', N'follow_up', N'followup', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'converted', N'4') THEN N'4'
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(32))))) IN (N'not-interested', N'not_interested', N'notinterested', N'5') THEN N'5'
        ELSE N'1'
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[products]') AND [c].[name] = N'Status');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [products] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [products] ALTER COLUMN [Status] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    DECLARE @var8 nvarchar(max);
    SELECT @var8 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[orders]') AND [c].[name] = N'PaymentStatus');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [orders] DROP CONSTRAINT ' + @var8 + ';');
    ALTER TABLE [orders] ALTER COLUMN [PaymentStatus] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    DECLARE @var9 nvarchar(max);
    SELECT @var9 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[orders]') AND [c].[name] = N'PaymentMethod');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [orders] DROP CONSTRAINT ' + @var9 + ';');
    ALTER TABLE [orders] ALTER COLUMN [PaymentMethod] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    DECLARE @var10 nvarchar(max);
    SELECT @var10 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[leads]') AND [c].[name] = N'Status');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [leads] DROP CONSTRAINT ' + @var10 + ';');
    ALTER TABLE [leads] ALTER COLUMN [Status] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    DECLARE @var11 nvarchar(max);
    SELECT @var11 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[leads]') AND [c].[name] = N'Source');
    IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [leads] DROP CONSTRAINT ' + @var11 + ';');
    ALTER TABLE [leads] ALTER COLUMN [Source] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    CREATE INDEX [IX_leads_Status_LastContactAt] ON [leads] ([Status], [LastContactAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109092050_ConvertLeadOrderProductStatusesToEnum'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109092050_ConvertLeadOrderProductStatusesToEnum', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109093841_ConvertWorkTaskEnumsToInt'
)
BEGIN
    DROP INDEX [IX_work_tasks_AssignedToEmployeeId_Status_DueAt] ON [work_tasks];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109093841_ConvertWorkTaskEnumsToInt'
)
BEGIN

    DECLARE @dropDc nvarchar(max);
    WHILE 1 = 1
    BEGIN
        SET @dropDc = NULL;
        SELECT TOP (1) @dropDc = N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
        FROM sys.default_constraints dc
        JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
        JOIN sys.tables t ON t.object_id = dc.parent_object_id
        JOIN sys.schemas s ON s.schema_id = t.schema_id
        WHERE dc.parent_object_id = OBJECT_ID(N'work_tasks')
          AND c.name IN (N'Status', N'Priority', N'Repeat');
        IF @dropDc IS NULL BREAK;
        EXEC sp_executesql @dropDc;
    END;

    UPDATE [work_tasks]
    SET [Status] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(16))))) IN (N'in_progress', N'in-progress', N'in progress', N'inprogress', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(16))))) IN (N'blocked', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([Status] AS nvarchar(16))))) IN (N'done', N'4') THEN N'4'
        ELSE N'1'
    END,
        [Priority] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Priority] AS nvarchar(16))))) IN (N'low', N'1') THEN N'1'
        WHEN LOWER(LTRIM(RTRIM(CAST([Priority] AS nvarchar(16))))) IN (N'high', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([Priority] AS nvarchar(16))))) IN (N'urgent', N'4') THEN N'4'
        ELSE N'2'
    END,
        [Repeat] = CASE
        WHEN LOWER(LTRIM(RTRIM(CAST([Repeat] AS nvarchar(16))))) IN (N'daily', N'2') THEN N'2'
        WHEN LOWER(LTRIM(RTRIM(CAST([Repeat] AS nvarchar(16))))) IN (N'weekly', N'3') THEN N'3'
        WHEN LOWER(LTRIM(RTRIM(CAST([Repeat] AS nvarchar(16))))) IN (N'monthly', N'4') THEN N'4'
        ELSE N'1'
    END;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109093841_ConvertWorkTaskEnumsToInt'
)
BEGIN
    DECLARE @var12 nvarchar(max);
    SELECT @var12 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[work_tasks]') AND [c].[name] = N'Status');
    IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [work_tasks] DROP CONSTRAINT ' + @var12 + ';');
    ALTER TABLE [work_tasks] ALTER COLUMN [Status] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109093841_ConvertWorkTaskEnumsToInt'
)
BEGIN
    DECLARE @var13 nvarchar(max);
    SELECT @var13 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[work_tasks]') AND [c].[name] = N'Repeat');
    IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [work_tasks] DROP CONSTRAINT ' + @var13 + ';');
    ALTER TABLE [work_tasks] ALTER COLUMN [Repeat] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109093841_ConvertWorkTaskEnumsToInt'
)
BEGIN
    DECLARE @var14 nvarchar(max);
    SELECT @var14 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[work_tasks]') AND [c].[name] = N'Priority');
    IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [work_tasks] DROP CONSTRAINT ' + @var14 + ';');
    ALTER TABLE [work_tasks] ALTER COLUMN [Priority] int NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109093841_ConvertWorkTaskEnumsToInt'
)
BEGIN
    CREATE INDEX [IX_work_tasks_AssignedToEmployeeId_Status_DueAt] ON [work_tasks] ([AssignedToEmployeeId], [Status], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109093841_ConvertWorkTaskEnumsToInt'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109093841_ConvertWorkTaskEnumsToInt', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [orders] ADD [OfflineDispatchNote] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [orders] ADD [ShippingMode] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [Age] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [AssessmentUpdatedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [Gender] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [HasAssessment] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [HealthConcerns] nvarchar(max) NOT NULL DEFAULT N'[]';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [IsDrinking] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [IsSmoking] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [LastNoAnswerAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [MaritalStatus] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [NoAnswerAttempts] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [NoAnswerStartedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [OtherHealthConcern] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [Priority] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [WorkType] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [ProblemDuration] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [PreviousSupplements] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [AssessmentNotes] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [PrimaryConcerns] nvarchar(max) NOT NULL DEFAULT N'[]';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    ALTER TABLE [leads] ADD [HealthConditions] nvarchar(max) NOT NULL DEFAULT N'[]';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    CREATE TABLE [bulk_campaign_recipients] (
        [Id] bigint NOT NULL IDENTITY,
        [CampaignId] bigint NOT NULL,
        [LeadId] bigint NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Phone] nvarchar(32) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [Mode] nvarchar(16) NOT NULL,
        [Error] nvarchar(500) NULL,
        [SentAt] datetime2 NULL,
        CONSTRAINT [PK_bulk_campaign_recipients] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    CREATE TABLE [bulk_campaigns] (
        [Id] bigint NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(32) NOT NULL,
        [TemplateName] nvarchar(120) NULL,
        [TemplateParams] nvarchar(max) NOT NULL,
        [CustomMessage] nvarchar(max) NULL,
        [DriveFileUrl] nvarchar(1000) NULL,
        [DriveFileName] nvarchar(300) NULL,
        [Status] nvarchar(32) NOT NULL,
        [TotalTarget] int NOT NULL,
        [SentCount] int NOT NULL,
        [FailedCount] int NOT NULL,
        [SkippedCount] int NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        CONSTRAINT [PK_bulk_campaigns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    CREATE INDEX [IX_bulk_campaign_recipients_CampaignId_Status] ON [bulk_campaign_recipients] ([CampaignId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    CREATE INDEX [IX_bulk_campaigns_CreatedAt] ON [bulk_campaigns] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN

                    UPDATE l
                    SET Status = 6,
                        NoAnswerAttempts = CASE WHEN NoAnswerAttempts < 1 THEN 1 ELSE NoAnswerAttempts END,
                        NoAnswerStartedAt = COALESCE(NoAnswerStartedAt, UpdatedAt),
                        LastNoAnswerAt = COALESCE(LastNoAnswerAt, UpdatedAt)
                    FROM leads l
                    WHERE l.Status IN (1, 3)
                      AND EXISTS (
                          SELECT 1
                          FROM follow_ups f
                          WHERE f.LeadId = l.Id
                            AND f.Status = 2
                            AND f.Outcome LIKE 'no-answer%'
                            AND f.Id = (
                                SELECT TOP 1 f2.Id
                                FROM follow_ups f2
                                WHERE f2.LeadId = l.Id AND f2.Status = 2 AND f2.Outcome IS NOT NULL
                                ORDER BY f2.CompletedAt DESC, f2.Id DESC
                            )
                      );
                
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112121849_CrmOverhaul'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112121849_CrmOverhaul', N'10.0.12');
END;

COMMIT;
GO

