using Microsoft.Data.SqlClient;

namespace PrintCraft.infrastructure.data;

public static class LegacyTenantMigrator
{
    public static void MoveOperationalTables(string masterConnectionString, string tenantConnectionString)
    {
        var master = new SqlConnectionStringBuilder(masterConnectionString);
        var tenant = new SqlConnectionStringBuilder(tenantConnectionString);
        if (!string.Equals(master.DataSource, tenant.DataSource, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Legacy local data migration requires the master and tenant databases to be on the same SQL Server instance.");
        }

        var tenantName = "[" + tenant.InitialCatalog.Replace("]", "]]", StringComparison.Ordinal) + "]";
        var script = $@"
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.StaffUsers',N'U') IS NOT NULL
        INSERT {tenantName}.dbo.StaffUsers (Username,PasswordHash,FirstName,MiddleName,LastName,RoleName,IsActive,CreatedAt)
        SELECT s.Username,s.PasswordHash,
            CASE WHEN s.Username=N'frontdesk' THEN N'Jeffrey' ELSE LEFT(n.FullName,CHARINDEX(N' ',n.FullName+N' ')-1) END,
            CASE WHEN s.Username=N'frontdesk' THEN N'Acaba' ELSE NULL END,
            CASE WHEN s.Username=N'frontdesk' THEN N'Perolino' WHEN CHARINDEX(N' ',n.FullName)=0 THEN N'Customer' ELSE RIGHT(n.FullName,CHARINDEX(N' ',REVERSE(n.FullName))-1) END,
            CASE WHEN s.Username=N'frontdesk' THEN N'FrontDesk' ELSE s.Role END,1,SYSUTCDATETIME()
        FROM dbo.StaffUsers s CROSS APPLY (SELECT LTRIM(RTRIM(s.FullName)) AS FullName) n
        WHERE NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.StaffUsers t WHERE t.Username=s.Username);

    IF OBJECT_ID(N'dbo.Clients',N'U') IS NOT NULL
        INSERT {tenantName}.dbo.Clients (ClientCode,FirstName,MiddleName,LastName,CompanyName,ContactNumber,EmailAddress,Address,LoyaltyPoints,IsActive,CreatedAt)
        SELECT CONCAT(N'LEG-CLIENT-',c.ClientId),LEFT(n.FullName,CHARINDEX(N' ',n.FullName+N' ')-1),NULL,
            CASE WHEN CHARINDEX(N' ',n.FullName)=0 THEN N'Customer' ELSE RIGHT(n.FullName,CHARINDEX(N' ',REVERSE(n.FullName))-1) END,
            c.CompanyName,c.Phone,NULLIF(c.Email,N''),NULL,ISNULL(c.LoyaltyPoints,0),1,ISNULL(c.CreatedAt,SYSUTCDATETIME())
        FROM dbo.Clients c CROSS APPLY (SELECT LTRIM(RTRIM(c.FullName)) AS FullName) n
        WHERE NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.Clients t WHERE (NULLIF(c.Email,N'') IS NOT NULL AND t.EmailAddress=c.Email) OR (NULLIF(c.Phone,N'') IS NOT NULL AND t.ContactNumber=c.Phone));

    IF OBJECT_ID(N'dbo.Enquiries',N'U') IS NOT NULL
        INSERT {tenantName}.dbo.Enquiries (EnquiryCode,ClientId,ProductCategory,Specifications,EstimatedCost,Status,FollowUpDate,CreatedAt)
        SELECT CONCAT(N'LEG-ENQ-',e.EnquiryId),t.ClientId,e.ProductCategory,e.Specifications,e.EstimatedCost,
            CASE e.Status WHEN N'Open' THEN N'Quoted' WHEN N'FollowedUp' THEN N'Follow-Up' ELSE e.Status END,e.FollowUpDate,e.CreatedAt
        FROM dbo.Enquiries e
        CROSS APPLY (SELECT TOP (1) ClientId FROM {tenantName}.dbo.Clients c WHERE c.ContactNumber=(SELECT Phone FROM dbo.Clients WHERE ClientId=e.ClientId) OR c.EmailAddress=(SELECT Email FROM dbo.Clients WHERE ClientId=e.ClientId) ORDER BY ClientId) t
        WHERE NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.Enquiries x WHERE x.EnquiryCode=CONCAT(N'LEG-ENQ-',e.EnquiryId));

    IF OBJECT_ID(N'dbo.PrintOrders',N'U') IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.Materials WHERE MaterialCode=N'MAT-TARP13') INSERT {tenantName}.dbo.Materials (MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel,IsActive,LastUpdatedAt) VALUES (N'MAT-TARP13',N'Tarpaulin 13oz',N'Tarpaulin',N'Square foot',31,580,100,1,SYSUTCDATETIME());
        IF NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.Materials WHERE MaterialCode=N'MAT-FLEX') INSERT {tenantName}.dbo.Materials (MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel,IsActive,LastUpdatedAt) VALUES (N'MAT-FLEX',N'Flex Banner 440gsm',N'Banner',N'Square foot',28,360,75,1,SYSUTCDATETIME());
        IF NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.Materials WHERE MaterialCode=N'MAT-COTTON') INSERT {tenantName}.dbo.Materials (MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel,IsActive,LastUpdatedAt) VALUES (N'MAT-COTTON',N'Cotton Shirt 180gsm',N'T-Shirt',N'Piece',145,88,20,1,SYSUTCDATETIME());

        INSERT {tenantName}.dbo.PrintOrders (TicketNumber,ClientId,MaterialId,ProductCategory,Specifications,WidthInches,HeightInches,Quantity,ArtworkNotes,Status,Subtotal,DiscountAmount,TotalAmount,PaymentStatus,DueDate,CreatedAt)
        SELECT o.TicketNumber,c.ClientId,m.MaterialId,o.ProductCategory,
            CONCAT(CONVERT(NVARCHAR(30),o.WidthInches),N' x ',CONVERT(NVARCHAR(30),o.HeightInches),N' inch ',o.ProductCategory,N' print on ',o.MaterialType),
            o.WidthInches,o.HeightInches,o.Quantity,o.ArtworkNotes,o.Status,o.Subtotal,o.DiscountAmount,o.TotalAmount,o.PaymentStatus,DATEADD(day,7,o.CreatedAt),o.CreatedAt
        FROM dbo.PrintOrders o
        CROSS APPLY (SELECT TOP (1) ClientId FROM {tenantName}.dbo.Clients c0 WHERE c0.ContactNumber=(SELECT Phone FROM dbo.Clients WHERE ClientId=o.ClientId) OR c0.EmailAddress=(SELECT Email FROM dbo.Clients WHERE ClientId=o.ClientId) ORDER BY ClientId) c
        CROSS APPLY (SELECT TOP (1) MaterialId FROM {tenantName}.dbo.Materials m0 WHERE m0.Category=o.ProductCategory ORDER BY CASE WHEN m0.MaterialCode=CASE o.ProductCategory WHEN N'Tarpaulin' THEN N'MAT-TARP13' WHEN N'Banner' THEN N'MAT-FLEX' ELSE N'MAT-COTTON' END THEN 0 ELSE 1 END,MaterialId) m
        WHERE NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.PrintOrders x WHERE x.TicketNumber=o.TicketNumber);
    END;

    IF OBJECT_ID(N'dbo.PaymentTransactions',N'U') IS NOT NULL
        INSERT {tenantName}.dbo.PaymentTransactions (InvoiceNumber,PrintOrderId,PromoId,Subtotal,PromoDiscount,LoyaltyPointsRedeemed,NetTotal,AmountPaid,ChangeAmount,BalanceRemaining,PaymentMethod,PaidAt)
        SELECT CONCAT(N'LEG-INVOICE-',p.PaymentId),o.PrintOrderId,NULL,p.InvoiceTotal+p.DiscountApplied,p.DiscountApplied,p.LoyaltyPointsUsed,p.InvoiceTotal,p.AmountPaid,p.ChangeDue,p.BalanceRemaining,p.PaymentMethod,p.CreatedAt
        FROM dbo.PaymentTransactions p
        INNER JOIN {tenantName}.dbo.PrintOrders o ON o.TicketNumber=p.TicketNumber
        WHERE NOT EXISTS (SELECT 1 FROM {tenantName}.dbo.PaymentTransactions x WHERE x.InvoiceNumber=CONCAT(N'LEG-INVOICE-',p.PaymentId));

    IF OBJECT_ID(N'dbo.FeedbackComplaints',N'U') IS NOT NULL
        INSERT {tenantName}.dbo.FeedbackComplaints (TicketNumber,ClientId,PrintOrderId,Type,Subject,Message,ResolutionStatus,CreatedAt)
        SELECT f.TicketNumber,c.ClientId,o.PrintOrderId,f.Type,CONCAT(f.Type,N' recorded in legacy front desk'),f.Message,
            CASE WHEN f.ResolutionStatus=N'Open' THEN N'Pending' ELSE f.ResolutionStatus END,f.CreatedAt
        FROM dbo.FeedbackComplaints f
        CROSS APPLY (SELECT TOP (1) ClientId FROM {tenantName}.dbo.Clients c0 WHERE c0.ContactNumber=(SELECT Phone FROM dbo.Clients WHERE ClientId=f.ClientId) OR c0.EmailAddress=(SELECT Email FROM dbo.Clients WHERE ClientId=f.ClientId) ORDER BY ClientId) c
        OUTER APPLY (SELECT TOP (1) PrintOrderId FROM {tenantName}.dbo.PrintOrders o0 WHERE o0.TicketNumber=f.TicketNumber ORDER BY PrintOrderId) o;

    DECLARE @dropForeignKeys NVARCHAR(MAX);
    SELECT @dropForeignKeys = (SELECT N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(parent_object_id)) + N' DROP CONSTRAINT ' + QUOTENAME(name) + N';' FROM sys.foreign_keys WHERE parent_object_id IN (SELECT object_id FROM sys.tables WHERE name NOT IN (N'Companies',N'Devices',N'CompanyDatabases',N'MasterUsers')) FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)');
    IF @dropForeignKeys IS NOT NULL EXEC sp_executesql @dropForeignKeys;
    DECLARE @dropTables NVARCHAR(MAX);
    SELECT @dropTables = (SELECT N'DROP TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(object_id)) + N'.' + QUOTENAME(name) + N';' FROM sys.tables WHERE name NOT IN (N'Companies',N'Devices',N'CompanyDatabases',N'MasterUsers') FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)');
    IF @dropTables IS NOT NULL EXEC sp_executesql @dropTables;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;";

        using var connection = new SqlConnection(masterConnectionString);
        connection.Open();
        using var command = new SqlCommand(script, connection);
        command.CommandTimeout = 120;
        command.ExecuteNonQuery();
    }
}
