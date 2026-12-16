using System.Data;
using Microsoft.Data.SqlClient;

namespace PrintCraft.infrastructure.data;

public static class DatabaseBootstrapper
{
    public const string MasterDatabaseName = "PrintCraft_Local";
    public const string DefaultTenantDatabaseName = "tenantA_local";
    public const int DefaultCompanyId = 1;

    private const string DefaultServerName = @"(localdb)\MSSQLLocalDB";
    private const string MasterConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

    private static readonly string[] MasterSchema =
    {
        "IF OBJECT_ID(N'dbo.Companies', N'U') IS NULL CREATE TABLE dbo.Companies (CompanyId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Companies PRIMARY KEY, CompanyCode NVARCHAR(50) NOT NULL, CompanyName NVARCHAR(150) NOT NULL, IsActive BIT NOT NULL, CreatedAt DATETIME2 NOT NULL);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Companies_CompanyCode' AND object_id=OBJECT_ID(N'dbo.Companies')) CREATE UNIQUE INDEX UX_Companies_CompanyCode ON dbo.Companies(CompanyCode);",
        "IF OBJECT_ID(N'dbo.Devices', N'U') IS NULL CREATE TABLE dbo.Devices (DeviceId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Devices PRIMARY KEY, CompanyId INT NOT NULL, DeviceCode NVARCHAR(50) NOT NULL, DeviceName NVARCHAR(100) NOT NULL, IsActive BIT NOT NULL, CreatedAt DATETIME2 NOT NULL, CONSTRAINT FK_Devices_Companies FOREIGN KEY (CompanyId) REFERENCES dbo.Companies(CompanyId));",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Devices_DeviceCode' AND object_id=OBJECT_ID(N'dbo.Devices')) CREATE UNIQUE INDEX UX_Devices_DeviceCode ON dbo.Devices(DeviceCode);",
        "IF OBJECT_ID(N'dbo.CompanyDatabases', N'U') IS NULL CREATE TABLE dbo.CompanyDatabases (CompanyDatabaseId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CompanyDatabases PRIMARY KEY, CompanyId INT NOT NULL, ServerName NVARCHAR(150) NOT NULL, DatabaseName NVARCHAR(100) NOT NULL, CredentialKey NVARCHAR(50) NOT NULL, IsActive BIT NOT NULL, CONSTRAINT FK_CompanyDatabases_Companies FOREIGN KEY (CompanyId) REFERENCES dbo.Companies(CompanyId));",
        "IF COL_LENGTH(N'dbo.CompanyDatabases',N'CredentialKey') IS NULL ALTER TABLE dbo.CompanyDatabases ADD CredentialKey NVARCHAR(50) NOT NULL CONSTRAINT DF_CompanyDatabases_CredentialKey DEFAULT N'LocalTenantA';"
    };

    private static readonly string[] TenantSchema =
    {
        "IF OBJECT_ID(N'dbo.StaffUsers', N'U') IS NULL CREATE TABLE dbo.StaffUsers (StaffUserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StaffUsers PRIMARY KEY, Username NVARCHAR(50) NOT NULL, PasswordHash NVARCHAR(255) NOT NULL, FirstName NVARCHAR(80) NOT NULL, MiddleName NVARCHAR(80) NULL, LastName NVARCHAR(80) NOT NULL, RoleName NVARCHAR(50) NOT NULL, IsActive BIT NOT NULL, CreatedAt DATETIME2 NOT NULL);",
        "IF COL_LENGTH(N'dbo.StaffUsers',N'IsArchived') IS NULL ALTER TABLE dbo.StaffUsers ADD IsArchived BIT NOT NULL CONSTRAINT DF_StaffUsers_IsArchived DEFAULT (0) WITH VALUES;",
        "IF COL_LENGTH(N'dbo.StaffUsers',N'IsOnShift') IS NULL ALTER TABLE dbo.StaffUsers ADD IsOnShift BIT NOT NULL CONSTRAINT DF_StaffUsers_IsOnShift DEFAULT (0) WITH VALUES;",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_StaffUsers_Username' AND object_id=OBJECT_ID(N'dbo.StaffUsers')) CREATE UNIQUE INDEX UX_StaffUsers_Username ON dbo.StaffUsers(Username);",
        "IF OBJECT_ID(N'dbo.Clients', N'U') IS NULL CREATE TABLE dbo.Clients (ClientId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clients PRIMARY KEY, ClientCode NVARCHAR(50) NOT NULL, FirstName NVARCHAR(80) NOT NULL, MiddleName NVARCHAR(80) NULL, LastName NVARCHAR(80) NOT NULL, CompanyName NVARCHAR(150) NULL, ContactNumber NVARCHAR(50) NULL, EmailAddress NVARCHAR(150) NULL, Address NVARCHAR(300) NULL, LoyaltyPoints INT NOT NULL, IsActive BIT NOT NULL, CreatedAt DATETIME2 NOT NULL);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Clients_ClientCode' AND object_id=OBJECT_ID(N'dbo.Clients')) CREATE UNIQUE INDEX UX_Clients_ClientCode ON dbo.Clients(ClientCode);",
        "IF OBJECT_ID(N'dbo.Materials', N'U') IS NULL CREATE TABLE dbo.Materials (MaterialId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Materials PRIMARY KEY, MaterialCode NVARCHAR(50) NOT NULL, MaterialName NVARCHAR(120) NOT NULL, Category NVARCHAR(80) NOT NULL, UnitOfMeasure NVARCHAR(30) NOT NULL, UnitCost DECIMAL(18,2) NOT NULL, QuantityOnHand DECIMAL(18,2) NOT NULL, ReorderLevel DECIMAL(18,2) NOT NULL, IsActive BIT NOT NULL, LastUpdatedAt DATETIME2 NOT NULL);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Materials_MaterialCode' AND object_id=OBJECT_ID(N'dbo.Materials')) CREATE UNIQUE INDEX UX_Materials_MaterialCode ON dbo.Materials(MaterialCode);",
        "IF COL_LENGTH(N'dbo.Materials',N'BranchId') IS NULL ALTER TABLE dbo.Materials ADD BranchId INT NOT NULL CONSTRAINT DF_Materials_BranchId DEFAULT (1) WITH VALUES; IF COL_LENGTH(N'dbo.Materials',N'CurrentStock') IS NULL ALTER TABLE dbo.Materials ADD CurrentStock DECIMAL(18,3) NOT NULL CONSTRAINT DF_Materials_CurrentStock DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.Materials',N'Unit') IS NULL ALTER TABLE dbo.Materials ADD Unit NVARCHAR(30) NOT NULL CONSTRAINT DF_Materials_Unit DEFAULT (N'') WITH VALUES; IF COL_LENGTH(N'dbo.Materials',N'SupplierId') IS NULL ALTER TABLE dbo.Materials ADD SupplierId INT NULL; IF COL_LENGTH(N'dbo.Materials',N'IsArchived') IS NULL ALTER TABLE dbo.Materials ADD IsArchived BIT NOT NULL CONSTRAINT DF_Materials_IsArchived DEFAULT (0) WITH VALUES; UPDATE dbo.Materials SET BranchId=1 WHERE BranchId IS NULL; UPDATE dbo.Materials SET CurrentStock=QuantityOnHand WHERE CurrentStock IS NULL OR (CurrentStock=0 AND QuantityOnHand>0); UPDATE dbo.Materials SET Unit=UnitOfMeasure WHERE NULLIF(Unit,N'') IS NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Materials') AND name=N'QuantityOnHand' AND scale<3) ALTER TABLE dbo.Materials ALTER COLUMN QuantityOnHand DECIMAL(18,3) NOT NULL; IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Materials') AND name=N'CurrentStock' AND scale<3) ALTER TABLE dbo.Materials ALTER COLUMN CurrentStock DECIMAL(18,3) NOT NULL;",
        "IF OBJECT_ID(N'dbo.MaterialStockBatches',N'U') IS NULL CREATE TABLE dbo.MaterialStockBatches (BatchId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MaterialStockBatches PRIMARY KEY,BranchId INT NOT NULL,MaterialId INT NOT NULL,BatchCode NVARCHAR(100) NULL,SupplierReference NVARCHAR(150) NULL,ReceivedDate DATETIME2 NOT NULL,ExpiryDate DATE NULL,InitialQty DECIMAL(18,3) NOT NULL,RemainingQty DECIMAL(18,3) NOT NULL,UnitCost DECIMAL(18,4) NOT NULL,CreatedBy NVARCHAR(80) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_MaterialStockBatches_CreatedAt DEFAULT SYSUTCDATETIME()); IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_MaterialStockBatches_FIFO' AND object_id=OBJECT_ID(N'dbo.MaterialStockBatches')) CREATE INDEX IX_MaterialStockBatches_FIFO ON dbo.MaterialStockBatches(BranchId,MaterialId,ReceivedDate,BatchId) INCLUDE(ExpiryDate,RemainingQty,UnitCost,BatchCode); INSERT dbo.MaterialStockBatches(BranchId,MaterialId,BatchCode,ReceivedDate,ExpiryDate,InitialQty,RemainingQty,UnitCost,CreatedBy,CreatedAt) SELECT COALESCE(m.BranchId,1),m.MaterialId,CONCAT(N'OPENING-',m.MaterialId),COALESCE(m.LastUpdatedAt,SYSUTCDATETIME()),NULL,m.CurrentStock,m.CurrentStock,m.UnitCost,N'System migration',SYSUTCDATETIME() FROM dbo.Materials m WHERE m.CurrentStock>0 AND NOT EXISTS(SELECT 1 FROM dbo.MaterialStockBatches b WHERE b.MaterialId=m.MaterialId);",
        "IF OBJECT_ID(N'dbo.Promos', N'U') IS NULL CREATE TABLE dbo.Promos (PromoId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Promos PRIMARY KEY, PromoCode NVARCHAR(50) NOT NULL, Description NVARCHAR(250) NOT NULL, DiscountPercent DECIMAL(5,2) NOT NULL, IsActive BIT NOT NULL, CreatedAt DATETIME2 NOT NULL);",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Promos_PromoCode' AND object_id=OBJECT_ID(N'dbo.Promos')) CREATE UNIQUE INDEX UX_Promos_PromoCode ON dbo.Promos(PromoCode);",
        "IF OBJECT_ID(N'dbo.Enquiries', N'U') IS NULL CREATE TABLE dbo.Enquiries (EnquiryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Enquiries PRIMARY KEY, EnquiryCode NVARCHAR(50) NOT NULL, ClientId INT NOT NULL, ProductCategory NVARCHAR(80) NOT NULL, Specifications NVARCHAR(1000) NOT NULL, EstimatedCost DECIMAL(18,2) NOT NULL, Status NVARCHAR(30) NOT NULL, FollowUpDate DATETIME2 NULL, CreatedAt DATETIME2 NOT NULL, CONSTRAINT FK_Enquiries_Clients FOREIGN KEY (ClientId) REFERENCES dbo.Clients(ClientId));",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Enquiries_EnquiryCode' AND object_id=OBJECT_ID(N'dbo.Enquiries')) CREATE UNIQUE INDEX UX_Enquiries_EnquiryCode ON dbo.Enquiries(EnquiryCode);",
        "IF COL_LENGTH(N'dbo.Enquiries',N'IsArchived') IS NULL ALTER TABLE dbo.Enquiries ADD IsArchived BIT NOT NULL CONSTRAINT DF_Enquiries_IsArchived_Migration DEFAULT (0) WITH VALUES;", 
        "IF OBJECT_ID(N'dbo.PrintOrders', N'U') IS NULL CREATE TABLE dbo.PrintOrders (PrintOrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PrintOrders PRIMARY KEY, TicketNumber NVARCHAR(50) NOT NULL, ClientId INT NOT NULL, MaterialId INT NOT NULL, ProductCategory NVARCHAR(80) NOT NULL, Specifications NVARCHAR(1000) NOT NULL, WidthInches DECIMAL(10,2) NOT NULL, HeightInches DECIMAL(10,2) NOT NULL, Quantity INT NOT NULL, ArtworkNotes NVARCHAR(500) NOT NULL, Status NVARCHAR(30) NOT NULL, Subtotal DECIMAL(18,2) NOT NULL, DiscountAmount DECIMAL(18,2) NOT NULL, TotalAmount DECIMAL(18,2) NOT NULL, PaymentStatus NVARCHAR(20) NOT NULL, DueDate DATETIME2 NULL, CreatedAt DATETIME2 NOT NULL, CONSTRAINT FK_PrintOrders_Clients FOREIGN KEY (ClientId) REFERENCES dbo.Clients(ClientId), CONSTRAINT FK_PrintOrders_Materials FOREIGN KEY (MaterialId) REFERENCES dbo.Materials(MaterialId));",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_PrintOrders_TicketNumber' AND object_id=OBJECT_ID(N'dbo.PrintOrders')) CREATE UNIQUE INDEX UX_PrintOrders_TicketNumber ON dbo.PrintOrders(TicketNumber);",
        "IF OBJECT_ID(N'dbo.MaterialOrderConsumptions',N'U') IS NULL CREATE TABLE dbo.MaterialOrderConsumptions (PrintOrderId INT NOT NULL CONSTRAINT PK_MaterialOrderConsumptions PRIMARY KEY,BranchId INT NOT NULL,MaterialId INT NOT NULL,Quantity DECIMAL(18,3) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_MaterialOrderConsumptions_CreatedAt DEFAULT SYSUTCDATETIME());",
        "IF OBJECT_ID(N'dbo.MaterialMovements',N'U') IS NULL CREATE TABLE dbo.MaterialMovements (MaterialMovementId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MaterialMovements PRIMARY KEY,MaterialId INT NOT NULL,BranchId INT NOT NULL,BatchId INT NULL,MovementType NVARCHAR(40) NOT NULL,Quantity DECIMAL(18,3) NOT NULL,ReferenceCode NVARCHAR(100) NULL,Notes NVARCHAR(500) NULL,CreatedBy NVARCHAR(80) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_MaterialMovements_CreatedAt DEFAULT SYSUTCDATETIME()); IF COL_LENGTH(N'dbo.MaterialMovements',N'BatchId') IS NULL ALTER TABLE dbo.MaterialMovements ADD BatchId INT NULL; IF COL_LENGTH(N'dbo.MaterialMovements',N'ReferenceCode') IS NOT NULL AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.MaterialMovements') AND name=N'ReferenceCode' AND max_length<200) ALTER TABLE dbo.MaterialMovements ALTER COLUMN ReferenceCode NVARCHAR(100) NULL; IF COL_LENGTH(N'dbo.MaterialMovements',N'Notes') IS NOT NULL AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.MaterialMovements') AND name=N'Notes' AND max_length<1000) ALTER TABLE dbo.MaterialMovements ALTER COLUMN Notes NVARCHAR(500) NULL;",
        "IF OBJECT_ID(N'dbo.PaymentTransactions', N'U') IS NULL CREATE TABLE dbo.PaymentTransactions (PaymentTransactionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY, InvoiceNumber NVARCHAR(50) NOT NULL, PrintOrderId INT NOT NULL, PromoId INT NULL, Subtotal DECIMAL(18,2) NOT NULL, PromoDiscount DECIMAL(18,2) NOT NULL, LoyaltyPointsRedeemed INT NOT NULL, NetTotal DECIMAL(18,2) NOT NULL, AmountPaid DECIMAL(18,2) NOT NULL, ChangeAmount DECIMAL(18,2) NOT NULL, BalanceRemaining DECIMAL(18,2) NOT NULL, PaymentMethod NVARCHAR(30) NOT NULL, PaidAt DATETIME2 NOT NULL, CONSTRAINT FK_PaymentTransactions_PrintOrders FOREIGN KEY (PrintOrderId) REFERENCES dbo.PrintOrders(PrintOrderId), CONSTRAINT FK_PaymentTransactions_Promos FOREIGN KEY (PromoId) REFERENCES dbo.Promos(PromoId));",
        "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_PaymentTransactions_InvoiceNumber' AND object_id=OBJECT_ID(N'dbo.PaymentTransactions')) CREATE UNIQUE INDEX UX_PaymentTransactions_InvoiceNumber ON dbo.PaymentTransactions(InvoiceNumber);",
        "IF OBJECT_ID(N'dbo.FeedbackComplaints', N'U') IS NULL CREATE TABLE dbo.FeedbackComplaints (FeedbackId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FeedbackComplaints PRIMARY KEY, TicketNumber NVARCHAR(50) NOT NULL, ClientId INT NOT NULL, PrintOrderId INT NULL, Type NVARCHAR(30) NOT NULL, Subject NVARCHAR(150) NOT NULL, Message NVARCHAR(1000) NOT NULL, ResolutionStatus NVARCHAR(30) NOT NULL, CreatedAt DATETIME2 NOT NULL, CONSTRAINT FK_FeedbackComplaints_Clients FOREIGN KEY (ClientId) REFERENCES dbo.Clients(ClientId), CONSTRAINT FK_FeedbackComplaints_PrintOrders FOREIGN KEY (PrintOrderId) REFERENCES dbo.PrintOrders(PrintOrderId));",
        "IF OBJECT_ID(N'dbo.CustomerNotifications', N'U') IS NULL CREATE TABLE dbo.CustomerNotifications (NotificationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomerNotifications PRIMARY KEY, ClientId INT NOT NULL, ReferenceCode NVARCHAR(50) NOT NULL, Channel NVARCHAR(30) NOT NULL, Message NVARCHAR(1000) NOT NULL, SentAt DATETIME2 NOT NULL, CONSTRAINT FK_CustomerNotifications_Clients FOREIGN KEY (ClientId) REFERENCES dbo.Clients(ClientId));"
    };

    public static string BuildMasterConnectionString(string? configuredConnectionString = null)
    {
        var builder = string.IsNullOrWhiteSpace(configuredConnectionString)
            ? new SqlConnectionStringBuilder(MasterConnectionString)
            : new SqlConnectionStringBuilder(configuredConnectionString);
        if (string.IsNullOrWhiteSpace(builder.DataSource))
        {
            builder.DataSource = DefaultServerName;
        }
        builder.InitialCatalog = MasterDatabaseName;
        builder.IntegratedSecurity = true;
        builder.TrustServerCertificate = true;
        return builder.ConnectionString;
    }

    public static void EnsureDatabaseAndSeed(string? configuredMasterConnectionString = null)
    {
        var masterConnectionString = BuildMasterConnectionString(configuredMasterConnectionString);
        var serverConnection = new SqlConnectionStringBuilder(masterConnectionString)
        {
            InitialCatalog = "master"
        };

        using (var connection = new SqlConnection(serverConnection.ConnectionString))
        {
            connection.Open();
            using var command = new SqlCommand("IF DB_ID(@DatabaseName) IS NULL CREATE DATABASE [PrintCraft_Local];", connection);
            command.Parameters.Add("@DatabaseName", SqlDbType.NVarChar, 128).Value = MasterDatabaseName;
            command.ExecuteNonQuery();
        }

        using (var connection = new SqlConnection(masterConnectionString))
        {
            connection.Open();
            EnsurePendingCloudSyncTable(connection);
            ExecuteStatements(connection, null, MasterSchema);
            SeedRouting(connection);
        }

        var tenantConnectionString = ResolveTenantConnectionString(masterConnectionString, DefaultCompanyId);
        var tenantBuilder = new SqlConnectionStringBuilder(tenantConnectionString);
        var tenantServerConnection = new SqlConnectionStringBuilder(tenantConnectionString)
        {
            InitialCatalog = "master"
        };
        using (var connection = new SqlConnection(tenantServerConnection.ConnectionString))
        {
            connection.Open();
            using var command = new SqlCommand("IF DB_ID(@DatabaseName) IS NULL CREATE DATABASE " + QuoteIdentifier(tenantBuilder.InitialCatalog) + ";", connection);
            command.Parameters.Add("@DatabaseName", SqlDbType.NVarChar, 128).Value = tenantBuilder.InitialCatalog;
            command.ExecuteNonQuery();
        }

        using (var connection = new SqlConnection(tenantConnectionString))
        {
            connection.Open();
            EnsurePendingCloudSyncTable(connection);
            ExecuteStatements(connection, null, TenantSchema);
            ExecuteStatements(connection, null, new[]
            {
                "IF OBJECT_ID(N'dbo.Materials',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Materials',N'IsArchived') IS NULL ALTER TABLE dbo.Materials ADD IsArchived BIT NOT NULL CONSTRAINT DF_Materials_IsArchived DEFAULT (0) WITH VALUES; IF OBJECT_ID(N'dbo.MaterialStockBatches',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.MaterialStockBatches',N'IsArchived') IS NULL ALTER TABLE dbo.MaterialStockBatches ADD IsArchived BIT NOT NULL CONSTRAINT DF_MaterialStockBatches_IsArchived DEFAULT (0) WITH VALUES; IF OBJECT_ID(N'dbo.MaterialBatches',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.MaterialBatches',N'IsArchived') IS NULL ALTER TABLE dbo.MaterialBatches ADD IsArchived BIT NOT NULL CONSTRAINT DF_MaterialBatches_IsArchived DEFAULT (0) WITH VALUES; IF OBJECT_ID(N'dbo.MaterialStock',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.MaterialStock',N'IsArchived') IS NULL ALTER TABLE dbo.MaterialStock ADD IsArchived BIT NOT NULL CONSTRAINT DF_MaterialStock_IsArchived DEFAULT (0) WITH VALUES;"
            });
        }

        LegacyTenantMigrator.MoveOperationalTables(masterConnectionString, tenantConnectionString);

        using (var connection = new SqlConnection(tenantConnectionString))
        {
            connection.Open();
            ExecuteStatements(connection, null, new[]
            {
                "IF COL_LENGTH(N'dbo.Subscriptions',N'SeatLimit') IS NULL ALTER TABLE dbo.Subscriptions ADD SeatLimit INT NOT NULL CONSTRAINT DF_Subscriptions_SeatLimit DEFAULT (1) WITH VALUES;"
            });
            ExecuteStatements(connection, null, new[]
            {
                "IF OBJECT_ID(N'dbo.PlatformPolicies',N'U') IS NULL CREATE TABLE dbo.PlatformPolicies(PolicyId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlatformPolicies PRIMARY KEY,PolicyType NVARCHAR(60) NOT NULL,Version NVARCHAR(20) NOT NULL,Content NVARCHAR(MAX) NOT NULL,ContentFormat NVARCHAR(20) NOT NULL CONSTRAINT DF_PlatformPolicies_ContentFormat DEFAULT N'Text',Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PlatformPolicies_Status DEFAULT N'Published',UpdatedBy NVARCHAR(80) NOT NULL,UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_PlatformPolicies_UpdatedAt DEFAULT SYSUTCDATETIME()); IF OBJECT_ID(N'dbo.PlatformPolicies',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.PlatformPolicies',N'Status') IS NULL ALTER TABLE dbo.PlatformPolicies ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PlatformPolicies_Status_Migration DEFAULT N'Published' WITH VALUES;"
            });
            ExecuteStatements(connection, null, new[]
            {
                "IF COL_LENGTH(N'dbo.Promos',N'RetentionReason') IS NULL ALTER TABLE dbo.Promos ADD RetentionReason NVARCHAR(500) NULL; IF OBJECT_ID(N'dbo.LoyaltyTiers',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.LoyaltyTiers',N'RetentionReason') IS NULL ALTER TABLE dbo.LoyaltyTiers ADD RetentionReason NVARCHAR(500) NULL;",
                "IF COL_LENGTH(N'dbo.Users',N'RequireTwoFactor') IS NULL ALTER TABLE dbo.Users ADD RequireTwoFactor BIT NOT NULL CONSTRAINT DF_Users_RequireTwoFactor DEFAULT (0) WITH VALUES; IF COL_LENGTH(N'dbo.Subscriptions',N'BillingCycle') IS NULL ALTER TABLE dbo.Subscriptions ADD BillingCycle NVARCHAR(20) NOT NULL CONSTRAINT DF_Subscriptions_BillingCycle DEFAULT N'Monthly' WITH VALUES; IF COL_LENGTH(N'dbo.Subscriptions',N'SeatLimit') IS NULL ALTER TABLE dbo.Subscriptions ADD SeatLimit INT NOT NULL CONSTRAINT DF_Subscriptions_SeatLimit DEFAULT (1) WITH VALUES; IF OBJECT_ID(N'dbo.SubscriptionPlans',N'U') IS NULL CREATE TABLE dbo.SubscriptionPlans(PlanId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionPlans PRIMARY KEY,PlanTier NVARCHAR(40) NOT NULL,MonthlyPrice DECIMAL(12,2) NOT NULL,SeatLimit INT NOT NULL,Description NVARCHAR(250) NOT NULL,IsActive BIT NOT NULL CONSTRAINT DF_SubscriptionPlans_IsActive DEFAULT (1)); IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_SubscriptionPlans_PlanTier' AND object_id=OBJECT_ID(N'dbo.SubscriptionPlans')) CREATE UNIQUE INDEX UX_SubscriptionPlans_PlanTier ON dbo.SubscriptionPlans(PlanTier); IF NOT EXISTS(SELECT 1 FROM dbo.SubscriptionPlans WHERE PlanTier=N'Starter') INSERT dbo.SubscriptionPlans(PlanTier,MonthlyPrice,SeatLimit,Description,IsActive) VALUES(N'Starter',4900,30,N'Core POS and production; 1 month; 30 company seats',1); IF NOT EXISTS(SELECT 1 FROM dbo.SubscriptionPlans WHERE PlanTier=N'Growth') INSERT dbo.SubscriptionPlans(PlanTier,MonthlyPrice,SeatLimit,Description,IsActive) VALUES(N'Growth',12900,50,N'Actions and business intelligence; 6 months; 50 company seats',1); IF NOT EXISTS(SELECT 1 FROM dbo.SubscriptionPlans WHERE PlanTier=N'Enterprise') INSERT dbo.SubscriptionPlans(PlanTier,MonthlyPrice,SeatLimit,Description,IsActive) VALUES(N'Enterprise',24900,-1,N'All features, unlimited seats and multiple branches; 1 year',1); UPDATE dbo.Subscriptions SET PlanTier=N'Starter',MonthlyFee=4900,SeatLimit=30 WHERE PlanTier=N'Professional';"
            });
            ExecuteStatements(connection, null, new[]
            {
                "IF OBJECT_ID(N'dbo.PlatformPolicies',N'U') IS NULL CREATE TABLE dbo.PlatformPolicies(PolicyId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlatformPolicies PRIMARY KEY,PolicyType NVARCHAR(60) NOT NULL,Version NVARCHAR(20) NOT NULL,Content NVARCHAR(MAX) NOT NULL,ContentFormat NVARCHAR(20) NOT NULL CONSTRAINT DF_PlatformPolicies_ContentFormat DEFAULT N'Text',Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PlatformPolicies_Status DEFAULT N'Published',UpdatedBy NVARCHAR(80) NOT NULL,UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_PlatformPolicies_UpdatedAt DEFAULT SYSUTCDATETIME()); IF COL_LENGTH(N'dbo.PlatformPolicies',N'ContentFormat') IS NULL ALTER TABLE dbo.PlatformPolicies ADD ContentFormat NVARCHAR(20) NOT NULL CONSTRAINT DF_PlatformPolicies_ContentFormat_Migration DEFAULT N'Text' WITH VALUES; IF COL_LENGTH(N'dbo.PlatformPolicies',N'Status') IS NULL ALTER TABLE dbo.PlatformPolicies ADD Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PlatformPolicies_Status_Migration DEFAULT N'Published' WITH VALUES; UPDATE dbo.PlatformPolicies SET PolicyType=N'Data Privacy' WHERE PolicyType=N'Privacy Policy'; UPDATE dbo.PlatformPolicies SET PolicyType=N'Service Level Agreement' WHERE PolicyType=N'Data Sync SLA'; IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'UX_PlatformPolicies_OneDraft' AND object_id=OBJECT_ID(N'dbo.PlatformPolicies')) CREATE UNIQUE INDEX UX_PlatformPolicies_OneDraft ON dbo.PlatformPolicies(PolicyType) WHERE Status=N'Draft';",
                "IF OBJECT_ID(N'dbo.AuditLogs',N'U') IS NULL CREATE TABLE dbo.AuditLogs(LogId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,UserRole NVARCHAR(30) NOT NULL,Username NVARCHAR(80) NOT NULL,Module NVARCHAR(60) NOT NULL,Action NVARCHAR(80) NOT NULL,Details NVARCHAR(500) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT SYSUTCDATETIME(),UserId INT NULL,BranchId INT NULL,Outcome NVARCHAR(20) NOT NULL CONSTRAINT DF_AuditLogs_Outcome DEFAULT N'Recorded'); IF COL_LENGTH(N'dbo.AuditLogs',N'UserId') IS NULL ALTER TABLE dbo.AuditLogs ADD UserId INT NULL; IF COL_LENGTH(N'dbo.AuditLogs',N'BranchId') IS NULL ALTER TABLE dbo.AuditLogs ADD BranchId INT NULL; IF COL_LENGTH(N'dbo.AuditLogs',N'Outcome') IS NULL ALTER TABLE dbo.AuditLogs ADD Outcome NVARCHAR(20) NOT NULL CONSTRAINT DF_AuditLogs_Outcome_Migration DEFAULT N'Recorded' WITH VALUES;"
            });
            SeedTenant(connection);
            ExecuteStatements(connection, null, new[]
            {
                "UPDATE dbo.SubscriptionPlans SET IsActive=1,SeatLimit=CASE PlanTier WHEN N'Starter' THEN 30 WHEN N'Growth' THEN 50 WHEN N'Enterprise' THEN -1 ELSE SeatLimit END,Description=CASE PlanTier WHEN N'Starter' THEN N'Core POS & production · 1 Month / 30 days · 30 company seats' WHEN N'Growth' THEN N'Actions and business intelligence · 6 Months / 180 days · 50 company seats' WHEN N'Enterprise' THEN N'All features, unlimited seats and multiple branches · 1 Year / 365 days' ELSE Description END WHERE PlanTier IN(N'Starter',N'Growth',N'Enterprise');",
                "UPDATE s SET MonthlyFee=p.MonthlyPrice,SeatLimit=p.SeatLimit,RenewalDate=CASE WHEN s.BillingCycle IS NULL OR s.BillingCycle NOT IN(N'1 Month',N'6 Months',N'1 Year') THEN DATEADD(day,CASE s.PlanTier WHEN N'Starter' THEN 30 WHEN N'Growth' THEN 180 WHEN N'Enterprise' THEN 365 ELSE 30 END,CONVERT(date,SYSUTCDATETIME())) ELSE s.RenewalDate END,BillingCycle=CASE s.PlanTier WHEN N'Starter' THEN N'1 Month' WHEN N'Growth' THEN N'6 Months' WHEN N'Enterprise' THEN N'1 Year' ELSE s.BillingCycle END FROM dbo.Subscriptions s INNER JOIN dbo.SubscriptionPlans p ON p.PlanTier=s.PlanTier; DECLARE @PrimaryBranchId INT; SELECT TOP(1) @PrimaryBranchId=BranchId FROM dbo.Branches ORDER BY CASE WHEN BranchCode IN(N'MAIN',N'BR-B01',N'BR-C01') THEN 0 ELSE 1 END,CASE WHEN Status=N'Active' THEN 0 ELSE 1 END,BranchId; IF @PrimaryBranchId IS NOT NULL BEGIN DECLARE @KeepSubscriptionId INT; SELECT TOP(1) @KeepSubscriptionId=SubscriptionId FROM dbo.Subscriptions ORDER BY CASE WHEN BillingStatus=N'Active' AND RenewalDate>=CONVERT(date,SYSUTCDATETIME()) THEN 0 WHEN BillingStatus=N'Renewal due' THEN 1 WHEN BillingStatus=N'Paused' THEN 2 ELSE 3 END,CASE WHEN BranchId=@PrimaryBranchId THEN 0 ELSE 1 END,RenewalDate DESC,SubscriptionId DESC; IF @KeepSubscriptionId IS NULL BEGIN INSERT dbo.Subscriptions(BranchId,PlanTier,MonthlyFee,BillingStatus,RenewalDate,BillingCycle,SeatLimit) SELECT @PrimaryBranchId,N'Starter',MonthlyPrice,N'Active',DATEADD(day,30,CONVERT(date,SYSUTCDATETIME())),N'1 Month',SeatLimit FROM dbo.SubscriptionPlans WHERE PlanTier=N'Starter'; SET @KeepSubscriptionId=CONVERT(INT,SCOPE_IDENTITY()); END; UPDATE s SET BranchId=@PrimaryBranchId,MonthlyFee=p.MonthlyPrice,BillingCycle=CASE s.PlanTier WHEN N'Starter' THEN N'1 Month' WHEN N'Growth' THEN N'6 Months' WHEN N'Enterprise' THEN N'1 Year' ELSE s.BillingCycle END,SeatLimit=p.SeatLimit FROM dbo.Subscriptions s INNER JOIN dbo.SubscriptionPlans p ON p.PlanTier=s.PlanTier WHERE s.SubscriptionId=@KeepSubscriptionId; UPDATE dbo.Subscriptions SET BillingStatus=N'Cancelled' WHERE SubscriptionId<>@KeepSubscriptionId AND BillingStatus<>N'Cancelled'; END;"
            });
        }
    }

    public static string ResolveTenantConnectionString(string configuredMasterConnectionString, int companyId)
    {
        if (companyId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(companyId), "Company ID must be positive.");
        }

        using var master = new SqlConnection(BuildMasterConnectionString(configuredMasterConnectionString));
        master.Open();
        using var command = new SqlCommand("SELECT TOP (1) ServerName, DatabaseName FROM dbo.CompanyDatabases WHERE CompanyId=@CompanyId AND IsActive=1 ORDER BY CompanyDatabaseId;", master);
        command.Parameters.Add("@CompanyId", SqlDbType.Int).Value = companyId;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException($"No active tenant database is configured for company {companyId}.");
        }

        var serverName = reader.GetString(0);
        var databaseName = reader.GetString(1);
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = serverName,
            InitialCatalog = databaseName,
            IntegratedSecurity = true,
            TrustServerCertificate = true
        };
        return builder.ConnectionString;
    }

    private static void SeedRouting(SqlConnection connection)
    {
        Execute(connection, null, "IF NOT EXISTS (SELECT 1 FROM dbo.Companies WHERE CompanyId=1) BEGIN SET IDENTITY_INSERT dbo.Companies ON; INSERT dbo.Companies (CompanyId,CompanyCode,CompanyName,IsActive,CreatedAt) VALUES (1,N'COMP001',N'PrintCraft - Main Branch',1,SYSUTCDATETIME()); SET IDENTITY_INSERT dbo.Companies OFF; END; UPDATE dbo.Companies SET CompanyCode=N'COMP001',CompanyName=N'PrintCraft - Main Branch',IsActive=1 WHERE CompanyId=1;", Array.Empty<SqlParameter>());
        Execute(connection, null, "IF NOT EXISTS (SELECT 1 FROM dbo.Devices WHERE DeviceId=1) BEGIN SET IDENTITY_INSERT dbo.Devices ON; INSERT dbo.Devices (DeviceId,CompanyId,DeviceCode,DeviceName,IsActive,CreatedAt) VALUES (1,1,N'DEV001',N'Front Desk Terminal 1',1,SYSUTCDATETIME()); SET IDENTITY_INSERT dbo.Devices OFF; END; UPDATE dbo.Devices SET CompanyId=1,DeviceCode=N'DEV001',DeviceName=N'Front Desk Terminal 1',IsActive=1 WHERE DeviceId=1;", Array.Empty<SqlParameter>());
        Execute(connection, null, "IF NOT EXISTS (SELECT 1 FROM dbo.CompanyDatabases WHERE CompanyDatabaseId=1) BEGIN SET IDENTITY_INSERT dbo.CompanyDatabases ON; INSERT dbo.CompanyDatabases (CompanyDatabaseId,CompanyId,ServerName,DatabaseName,CredentialKey,IsActive) VALUES (1,1,N'(localdb)\\MSSQLLocalDB',N'tenantA_local',N'LocalTenantA',1); SET IDENTITY_INSERT dbo.CompanyDatabases OFF; END; UPDATE dbo.CompanyDatabases SET CompanyId=1,ServerName=N'(localdb)\\MSSQLLocalDB',DatabaseName=N'tenantA_local',CredentialKey=N'LocalTenantA',IsActive=1 WHERE CompanyDatabaseId=1;", Array.Empty<SqlParameter>());
        SeedAdditionalTenantRouting(connection, 2, "TENANTB", "Tenant B", "tenantB_local", "DEV002");
        SeedAdditionalTenantRouting(connection, 3, "TENANTC", "Tenant C", "tenantC_local", "DEV003");
    }

    private static void EnsurePendingCloudSyncTable(SqlConnection connection)
    {
        const string sql = "IF OBJECT_ID(N'dbo.PendingCloudSync',N'U') IS NULL CREATE TABLE dbo.PendingCloudSync (EventId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PendingCloudSync PRIMARY KEY,TableName SYSNAME NOT NULL,Operation VARCHAR(10) NOT NULL,KeyColumn SYSNAME NOT NULL,KeyValue NVARCHAR(450) NOT NULL,CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_PendingCloudSync_CreatedAt DEFAULT SYSUTCDATETIME());";
        using var command = new SqlCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    private static void SeedAdditionalTenantRouting(SqlConnection connection, int companyId, string companyCode, string companyName, string databaseName, string deviceCode)
    {
        var parameters = new[]
        {
            new SqlParameter("@CompanyId", companyId),
            new SqlParameter("@CompanyCode", companyCode),
            new SqlParameter("@CompanyName", companyName),
            new SqlParameter("@DatabaseName", databaseName),
            new SqlParameter("@DeviceCode", deviceCode)
        };
        Execute(connection, null, "IF NOT EXISTS(SELECT 1 FROM dbo.Companies WHERE CompanyId=@CompanyId) BEGIN SET IDENTITY_INSERT dbo.Companies ON; INSERT dbo.Companies(CompanyId,CompanyCode,CompanyName,IsActive,CreatedAt) VALUES(@CompanyId,@CompanyCode,@CompanyName,1,SYSUTCDATETIME()); SET IDENTITY_INSERT dbo.Companies OFF; END; UPDATE dbo.Companies SET CompanyCode=@CompanyCode,CompanyName=@CompanyName,IsActive=1 WHERE CompanyId=@CompanyId; IF NOT EXISTS(SELECT 1 FROM dbo.Devices WHERE DeviceCode=@DeviceCode) INSERT dbo.Devices(CompanyId,DeviceCode,DeviceName,IsActive,CreatedAt) VALUES(@CompanyId,@DeviceCode,@CompanyName+N' Front Desk Terminal',1,SYSUTCDATETIME()); IF NOT EXISTS(SELECT 1 FROM dbo.CompanyDatabases WHERE CompanyId=@CompanyId) INSERT dbo.CompanyDatabases(CompanyId,ServerName,DatabaseName,CredentialKey,IsActive) VALUES(@CompanyId,N'(localdb)\\MSSQLLocalDB',@DatabaseName,N'LocalTenant',1); UPDATE dbo.CompanyDatabases SET ServerName=N'(localdb)\\MSSQLLocalDB',DatabaseName=@DatabaseName,CredentialKey=N'LocalTenant',IsActive=1 WHERE CompanyId=@CompanyId;", parameters);
    }

    private static void SeedTenant(SqlConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        try
        {
            if (ScalarInt(connection, transaction, "SELECT COUNT(1) FROM dbo.StaffUsers WHERE Username=N'frontdesk';") == 0)
            {
                Execute(connection, transaction, "INSERT dbo.StaffUsers (Username,PasswordHash,FirstName,MiddleName,LastName,RoleName,IsActive,CreatedAt) VALUES (N'frontdesk',N'1234',N'Mark',N'Kevin',N'Tac-an',N'FrontDesk',1,SYSUTCDATETIME());", Array.Empty<SqlParameter>());
            }

            {
                var materials = new[]
                {
                    new MaterialSeed("MAT-TARP10", "Tarpaulin 10oz", "Tarpaulin", "Square foot", 24m, 420m, 80m),
                    new MaterialSeed("MAT-TARP13", "Tarpaulin 13oz", "Tarpaulin", "Square foot", 31m, 580m, 100m),
                    new MaterialSeed("MAT-VINYL", "Vinyl Sticker", "Sticker", "Square foot", 42m, 245m, 60m),
                    new MaterialSeed("MAT-COTTON", "Cotton Shirt 180gsm", "T-Shirt", "Piece", 145m, 88m, 20m),
                    new MaterialSeed("MAT-DRIFIT", "Dri-Fit Shirt", "T-Shirt", "Piece", 185m, 54m, 18m),
                    new MaterialSeed("MAT-SUBINK", "Sublimation Ink Set", "Ink", "Millilitre", 3.5m, 720m, 150m),
                    new MaterialSeed("MAT-FLEX", "Flex Banner 440gsm", "Banner", "Square foot", 28m, 360m, 75m),
                    new MaterialSeed("MAT-PHOTO", "Photo Paper Glossy", "Paper", "Sheet", 8m, 490m, 100m),
                    new MaterialSeed("MAT-ADHESIVE", "Adhesive Vinyl Matte", "Sticker", "Square foot", 38m, 190m, 50m),
                    new MaterialSeed("MAT-CANVAS", "Canvas Fabric", "Fabric", "Square foot", 52m, 115m, 30m),
                    new MaterialSeed("MAT-MUG", "Sublimation Mug", "Sublimation", "Piece", 68m, 62m, 15m),
                    new MaterialSeed("MAT-TRANSFER", "Heat Transfer Film", "Transfer", "Square foot", 34m, 205m, 50m)
                };
                foreach (var material in materials)
                {
                    Execute(connection, transaction, "IF NOT EXISTS (SELECT 1 FROM dbo.Materials WHERE MaterialCode=@Code) INSERT dbo.Materials (MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel,IsActive,LastUpdatedAt) VALUES (@Code,@Name,@Category,@Unit,@Cost,@Quantity,@Reorder,1,SYSUTCDATETIME());", material.Parameters());
                }
            }

            if (ScalarInt(connection, transaction, "SELECT COUNT(1) FROM dbo.Promos;") == 0)
            {
                var promos = new[]
                {
                    new PromoSeed("WELCOME10", "Welcome offer for first-time customers", 10m),
                    new PromoSeed("BULK15", "Bulk print order discount", 15m),
                    new PromoSeed("VIP20", "Preferred customer loyalty promotion", 20m),
                    new PromoSeed("PRINT5", "Seasonal print services discount", 5m),
                    new PromoSeed("SCHOOL12", "Education and school printing offer", 12m)
                };
                foreach (var promo in promos)
                {
                    Execute(connection, transaction, "INSERT dbo.Promos (PromoCode,Description,DiscountPercent,IsActive,CreatedAt) VALUES (@Code,@Description,@Percent,1,SYSUTCDATETIME());", promo.Parameters());
                }
            }

            if (ScalarInt(connection, transaction, "SELECT COUNT(1) FROM dbo.Clients;") == 0)
            {
                var clients = new[]
                {
                    new ClientSeed("Alicia", "Mae", "Santos", "Santos Cafe", "09171234567", "alicia@santoscafe.test"),
                    new ClientSeed("Miguel", null, "Reyes", "Reyes Construction", "09181234568", "miguel@reyes.test"),
                    new ClientSeed("Bea", "Anne", "Cruz", "Cruz Events", "09191234569", "bea@cruzevents.test"),
                    new ClientSeed("Carlo", null, "Mendoza", "Mendoza Realty", "09201234570", "carlo@mendoza.test"),
                    new ClientSeed("Diana", "Rose", "Flores", "Flores Boutique", "09211234571", "diana@flores.test"),
                    new ClientSeed("Ethan", null, "Garcia", "Garcia School", "09221234572", "ethan@garcia.test"),
                    new ClientSeed("Faith", "Marie", "Navarro", "Navarro Church", "09231234573", "faith@navarro.test"),
                    new ClientSeed("Gino", null, "Ramos", "Ramos Sports", "09241234574", "gino@ramos.test"),
                    new ClientSeed("Hana", "Lou", "Lim", "Lim Marketing", "09251234575", "hana@lim.test"),
                    new ClientSeed("Ivan", null, "Torres", "Torres Hardware", "09261234576", "ivan@torres.test"),
                    new ClientSeed("Jessa", "May", "Aquino", "Aquino Bakery", "09271234577", "jessa@aquino.test"),
                    new ClientSeed("Ken", null, "Bautista", "Bautista Auto", "09281234578", "ken@bautista.test"),
                    new ClientSeed("Lara", "Grace", "Villanueva", "Villanueva Dental", "09291234579", "lara@villanueva.test"),
                    new ClientSeed("Marco", null, "Dela Cruz", "Dela Cruz Printing", "09301234580", "marco@delacruz.test"),
                    new ClientSeed("Nina", "Lei", "Tan", "Tan Travel", "09311234581", "nina@tan.test"),
                    new ClientSeed("Owen", null, "Castillo", "Castillo Fitness", "09321234582", "owen@castillo.test"),
                    new ClientSeed("Paolo", "Luis", "Rivera", "Rivera Music", "09331234583", "paolo@rivera.test"),
                    new ClientSeed("Quinn", null, "Mercado", "Mercado Pharmacy", "09341234584", "quinn@mercado.test"),
                    new ClientSeed("Ria", "Mae", "Salazar", "Salazar Law", "09351234585", "ria@salazar.test"),
                    new ClientSeed("Sam", null, "Chua", "Chua Trading", "09361234586", "sam@chua.test"),
                    new ClientSeed("Tina", "Joy", "Valdez", "Valdez Florist", "09371234587", "tina@valdez.test"),
                    new ClientSeed("Uri", null, "Velasco", "Velasco Media", "09381234588", "uri@velasco.test"),
                    new ClientSeed("Vina", "Belle", "Ong", "Ong Interiors", "09391234589", "vina@ong.test"),
                    new ClientSeed("Will", null, "Santos", "Santos Basketball", "09401234590", "will@santos.test"),
                    new ClientSeed("Zara", "Faye", "Gomez", "Gomez Apparel", "09411234591", "zara@gomez.test")
                };
                for (var index = 0; index < clients.Length; index++)
                {
                    var parameters = new List<SqlParameter>(clients[index].Parameters())
                    {
                        new SqlParameter("@Code", "CL-DEMO-" + (index + 1).ToString("D3")),
                        new SqlParameter("@Points", (index + 1) * 12),
                        new SqlParameter("@Created", DateTime.UtcNow.AddDays(-index))
                    };
                    Execute(connection, transaction, "INSERT dbo.Clients (ClientCode,FirstName,MiddleName,LastName,CompanyName,ContactNumber,EmailAddress,Address,LoyaltyPoints,IsActive,CreatedAt) VALUES (@Code,@First,@Middle,@Last,@Company,@Phone,@Email,@Address,@Points,1,@Created);", parameters.ToArray());
                }
            }

            var clientIds = GetIntIds(connection, transaction, "SELECT ClientId FROM dbo.Clients WHERE IsActive=1 ORDER BY ClientId;");
            if (clientIds.Count == 0)
            {
                throw new InvalidOperationException("Tenant seed data requires at least one active client.");
            }

            if (ScalarInt(connection, transaction, "SELECT COUNT(1) FROM dbo.Enquiries;") == 0)
            {
                var statuses = new[] { "Quoted", "Follow-Up", "Converted" };
                for (var index = 1; index <= 30; index++)
                {
                    var category = Category(index);
                    Execute(connection, transaction, "INSERT dbo.Enquiries (EnquiryCode,ClientId,ProductCategory,Specifications,EstimatedCost,Status,FollowUpDate,CreatedAt) VALUES (@Code,@Client,@Category,@Specifications,@Cost,@Status,@FollowUp,@Created);", new SqlParameter("@Code", "ENQ-DEMO-" + index.ToString("D3")), new SqlParameter("@Client", clientIds[(index - 1) % clientIds.Count]), new SqlParameter("@Category", category), new SqlParameter("@Specifications", "Customer quote request for " + category + " printing; confirm artwork, finish, and delivery schedule."), new SqlParameter("@Cost", 450m + index * 27.5m), new SqlParameter("@Status", statuses[index % statuses.Length]), new SqlParameter("@FollowUp", DateTime.UtcNow.AddDays(index % 7)), new SqlParameter("@Created", DateTime.UtcNow.AddDays(-index)));
                }
            }

            if (ScalarInt(connection, transaction, "SELECT COUNT(1) FROM dbo.PrintOrders;") == 0)
            {
                var materialIds = GetIntIds(connection, transaction, "SELECT MaterialId FROM dbo.Materials WHERE IsActive=1 ORDER BY MaterialId;");
                var random = new Random(41);
                var statuses = new[] { "Queued", "PrePress", "Printing", "ReadyForPickup", "Completed", "OnHoldFileIssue" };
                var promos = GetIntIds(connection, transaction, "SELECT PromoId FROM dbo.Promos WHERE IsActive=1 ORDER BY PromoId;");
                for (var index = 1; index <= 200; index++)
                {
                    var category = Category(index);
                    var width = category == "T-Shirt" ? 12m + index % 5 : 24m + index % 12;
                    var height = category == "T-Shirt" ? 14m + index % 6 : 18m + index % 15;
                    var quantity = 1 + index % 30;
                    var unitPrice = category == "T-Shirt" ? 180m : category == "Tarpaulin" ? 75m : 65m;
                    var subtotal = Math.Round(width * height * unitPrice / (category == "T-Shirt" ? 100m : 144m) * quantity, 2);
                    var discount = index % 10 == 0 ? Math.Round(subtotal * .10m, 2) : 0m;
                    var total = subtotal - discount;
                    var status = statuses[(index - 1) % statuses.Length];
                    var paymentStatus = index % 8 == 0 ? "Partial" : index % 13 == 0 ? "Unpaid" : "Paid";
                    var materialIndex = index % materialIds.Count;
                    var materialId = materialIds[materialIndex];
                    var orderId = ScalarInt(connection, transaction, "INSERT dbo.PrintOrders (TicketNumber,ClientId,MaterialId,ProductCategory,Specifications,WidthInches,HeightInches,Quantity,ArtworkNotes,Status,Subtotal,DiscountAmount,TotalAmount,PaymentStatus,DueDate,CreatedAt) VALUES (@Ticket,@Client,@Material,@Category,@Specifications,@Width,@Height,@Quantity,@Notes,@Status,@Subtotal,@Discount,@Total,@PaymentStatus,@Due,@Created); SELECT CONVERT(int,SCOPE_IDENTITY());", new SqlParameter("@Ticket", "PC-2026-" + index.ToString("D4")), new SqlParameter("@Client", clientIds[(index - 1) % clientIds.Count]), new SqlParameter("@Material", materialId), new SqlParameter("@Category", category), new SqlParameter("@Specifications", width.ToString("0.##") + " x " + height.ToString("0.##") + " inch custom " + category.ToLowerInvariant() + " print"), new SqlParameter("@Width", width), new SqlParameter("@Height", height), new SqlParameter("@Quantity", quantity), new SqlParameter("@Notes", "Customer artwork approved; production batch " + index.ToString("D3") + "."), new SqlParameter("@Status", status), new SqlParameter("@Subtotal", subtotal), new SqlParameter("@Discount", discount), new SqlParameter("@Total", total), new SqlParameter("@PaymentStatus", paymentStatus), new SqlParameter("@Due", DateTime.UtcNow.AddDays(7 + index % 14)), new SqlParameter("@Created", DateTime.UtcNow.AddDays(-(index % 90))));
                    var amountPaid = paymentStatus == "Paid" ? total : paymentStatus == "Partial" ? Math.Round(total / 2m, 2) : 0m;
                    var promoId = discount > 0 && promos.Count > 0 ? promos[index % promos.Count] : (int?)null;
                    var method = new[] { "Cash", "GCash", "BankTransfer", "B2BCredit" }[random.Next(4)];
                    Execute(connection, transaction, "INSERT dbo.PaymentTransactions (InvoiceNumber,PrintOrderId,PromoId,Subtotal,PromoDiscount,LoyaltyPointsRedeemed,NetTotal,AmountPaid,ChangeAmount,BalanceRemaining,PaymentMethod,PaidAt) VALUES (@Invoice,@Order,@Promo,@Subtotal,@Discount,@Points,@Net,@Paid,0,@Balance,@Method,@PaidAt);", new SqlParameter("@Invoice", "INV-2026-" + index.ToString("D4")), new SqlParameter("@Order", orderId), new SqlParameter("@Promo", promoId.HasValue ? (object)promoId.Value : DBNull.Value), new SqlParameter("@Subtotal", subtotal), new SqlParameter("@Discount", discount), new SqlParameter("@Points", index % 10), new SqlParameter("@Net", total), new SqlParameter("@Paid", amountPaid), new SqlParameter("@Balance", total - amountPaid), new SqlParameter("@Method", method), new SqlParameter("@PaidAt", DateTime.UtcNow.AddDays(-(index % 90))));
                }
            }

            if (ScalarInt(connection, transaction, "SELECT COUNT(1) FROM dbo.FeedbackComplaints;") == 0)
            {
                var orderIds = GetIntIds(connection, transaction, "SELECT PrintOrderId FROM dbo.PrintOrders ORDER BY PrintOrderId;");
                for (var index = 1; index <= 20; index++)
                {
                    var isComplaint = index % 3 == 0;
                    Execute(connection, transaction, "INSERT dbo.FeedbackComplaints (TicketNumber,ClientId,PrintOrderId,Type,Subject,Message,ResolutionStatus,CreatedAt) VALUES (@Ticket,@Client,@Order,@Type,@Subject,@Message,@Resolution,@Created);", new SqlParameter("@Ticket", "PC-2026-" + index.ToString("D4")), new SqlParameter("@Client", clientIds[(index - 1) % clientIds.Count]), new SqlParameter("@Order", orderIds.Count == 0 ? (object)DBNull.Value : orderIds[(index - 1) % orderIds.Count]), new SqlParameter("@Type", isComplaint ? "Complaint" : "Feedback"), new SqlParameter("@Subject", isComplaint ? "Production schedule follow-up" : "Print quality feedback"), new SqlParameter("@Message", isComplaint ? "Customer requested an update and resolution for the production schedule." : "Customer appreciated the print quality and helpful front desk service."), new SqlParameter("@Resolution", index % 4 == 0 ? "Resolved" : "Pending"), new SqlParameter("@Created", DateTime.UtcNow.AddDays(-index)));
                }
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static string Category(int index) => new[] { "T-Shirt", "Tarpaulin", "Banner" }[(index - 1) % 3];

    private static List<int> GetIntIds(SqlConnection connection, SqlTransaction transaction, string sql)
    {
        var ids = new List<int>();
        using var command = new SqlCommand(sql, connection, transaction);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            ids.Add(reader.GetInt32(0));
        }
        return ids;
    }

    private static int ScalarInt(SqlConnection connection, SqlTransaction transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(parameters);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void ExecuteStatements(SqlConnection connection, SqlTransaction? transaction, IEnumerable<string> statements)
    {
        foreach (var statement in statements)
        {
            using var command = new SqlCommand(statement, connection, transaction);
            command.ExecuteNonQuery();
        }
    }

    private static void Execute(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(parameters);
        command.ExecuteNonQuery();
    }

    private static string QuoteIdentifier(string value) => "[" + value.Replace("]", "]]", StringComparison.Ordinal) + "]";

    private sealed record MaterialSeed(string Code, string Name, string Category, string Unit, decimal Cost, decimal Quantity, decimal Reorder)
    {
        public SqlParameter[] Parameters() => new[]
        {
            new SqlParameter("@Code", Code), new SqlParameter("@Name", Name), new SqlParameter("@Category", Category),
            new SqlParameter("@Unit", Unit), new SqlParameter("@Cost", Cost), new SqlParameter("@Quantity", Quantity),
            new SqlParameter("@Reorder", Reorder)
        };
    }

    private sealed record PromoSeed(string Code, string Description, decimal Percent)
    {
        public SqlParameter[] Parameters() => new[]
        {
            new SqlParameter("@Code", Code), new SqlParameter("@Description", Description), new SqlParameter("@Percent", Percent)
        };
    }

    private sealed record ClientSeed(string First, string? Middle, string Last, string Company, string Phone, string Email)
    {
        public SqlParameter[] Parameters() => new[]
        {
            new SqlParameter("@First", First), new SqlParameter("@Middle", (object?)Middle ?? DBNull.Value), new SqlParameter("@Last", Last),
            new SqlParameter("@Company", Company), new SqlParameter("@Phone", Phone), new SqlParameter("@Email", Email),
            new SqlParameter("@Address", "Metro Manila, Philippines")
        };
    }
}
