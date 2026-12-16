using System.Collections.Generic;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.api.Services;

namespace PrintCraft.api.Controllers.Admin;

[ApiController]
[Route("api/admin/branches")]
public sealed class AdminBranchesController : AdminControllerBase
{
    public AdminBranchesController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetBranches([FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            const string sql = "SELECT b.BranchId,b.BranchCode,b.BranchName,CONCAT(b.BranchName,NCHAR(10),b.BranchCode) BranchDisplay,b.Address,b.City,b.ManagerName,b.ContactNumber,b.BranchEmail,b.OperatingHours,b.Status,b.CreatedAt,(SELECT COUNT(1) FROM dbo.Users u WHERE u.BranchId=b.BranchId AND u.IsActive=1) StaffCount FROM dbo.Branches b ORDER BY b.BranchName";
            return Ok(await QueryAsync(actor.Connection, sql, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Branches could not be loaded"); }
    }

    [HttpGet("managers")]
    public async Task<IActionResult> GetActiveManagers([FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            const string sql = "SELECT DISTINCT u.FullName FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username WHERE u.Role=N'BranchManager' AND u.IsActive=1 AND s.RoleName=N'Manager' AND s.IsActive=1 ORDER BY u.FullName";
            return Ok(await QueryAsync(actor.Connection, sql, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Active branch managers could not be loaded"); }
    }

    [HttpPut]
    public async Task<IActionResult> SaveBranch([FromBody] AdminModuleSaveRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return BadRequest(new { error = "Branch details are required." });
        var branchCode = Text(request, "BranchCode").Trim();
        var branchName = Text(request, "BranchName").Trim();
        var address = Text(request, "Address").Trim();
        var city = Text(request, "City").Trim();
        var managerName = Text(request, "ManagerName").Trim();
        var contactNumber = Text(request, "ContactNumber").Trim();
        var operatingHours = Text(request, "OperatingHours").Trim();
        if (string.IsNullOrWhiteSpace(branchName) || string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(managerName) || string.IsNullOrWhiteSpace(contactNumber) || string.IsNullOrWhiteSpace(operatingHours) || request.Id != 0 && string.IsNullOrWhiteSpace(branchCode))
            return BadRequest(new { error = "Branch name, address, city, active Branch Manager, contact number, and operating hours are required." });
        if (branchName.Length > 100 || address.Length > 250 || city.Length > 100 || managerName.Length > 100 || contactNumber.Length > 30 || operatingHours.Length > 120 || branchCode.Length > 20)
            return BadRequest(new { error = "One or more branch fields exceed their allowed length." });
        try
        {
            await using var actor = await OpenAdminContextAsync(request.AdminUserId, cancellationToken);
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            if (request.Id == 0 || Text(request, "Status") == "Active")
            {
                await using var activeCount = new SqlCommand("SELECT COUNT(1) FROM dbo.Branches WHERE Status=N'Active' AND BranchId<>@Id;", actor.Connection, transaction);
                activeCount.Parameters.AddWithValue("@Id", request.Id);
                if (request.Id == 0 || Convert.ToInt32(await activeCount.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0)
                {
                    await using var planCommand = new SqlCommand("SELECT TOP(1) PlanTier FROM dbo.Subscriptions WHERE BillingStatus=N'Active' AND RenewalDate>=CONVERT(date,GETDATE()) ORDER BY RenewalDate DESC,SubscriptionId DESC;", actor.Connection, transaction);
                    var planTier = Convert.ToString(await planCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
                    if (!string.Equals(planTier, "Enterprise", StringComparison.OrdinalIgnoreCase))
                        return BadRequest(new { error = "The active subscription allows one branch. Upgrade to Enterprise to activate additional branches." });
                }
            }
            await using var managerCommand = new SqlCommand("SELECT TOP(1) u.UserId FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username WHERE u.FullName=@Manager AND u.Role=N'BranchManager' AND u.IsActive=1 AND s.RoleName=N'Manager' AND s.IsActive=1", actor.Connection, transaction);
            managerCommand.Parameters.AddWithValue("@Manager", managerName);
            var managerValue = await managerCommand.ExecuteScalarAsync(cancellationToken);
            if (managerValue == null || managerValue == DBNull.Value) return BadRequest(new { error = "Select an active Branch Manager account." });
            var managerId = Convert.ToInt32(managerValue, CultureInfo.InvariantCulture);

            await using (var duplicateCommand = new SqlCommand("SELECT COUNT(1) FROM dbo.Branches WHERE ManagerName=@Manager AND BranchId<>@Id AND Status=N'Active'", actor.Connection, transaction))
            {
                duplicateCommand.Parameters.AddWithValue("@Manager", managerName);
                duplicateCommand.Parameters.AddWithValue("@Id", request.Id);
                if (Convert.ToInt32(await duplicateCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0)
                    return BadRequest(new { error = "Each active branch must have its own Branch Manager account." });
            }

            if (request.Id == 0 && string.IsNullOrWhiteSpace(branchCode))
            {
                await using var codeCommand = new SqlCommand("SELECT ISNULL(MAX(TRY_CONVERT(int,SUBSTRING(BranchCode,4,17))),0)+1 FROM dbo.Branches WITH(UPDLOCK,HOLDLOCK) WHERE BranchCode LIKE N'BR-%'", actor.Connection, transaction);
                branchCode = "BR-" + Convert.ToInt32(await codeCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture).ToString("D3", CultureInfo.InvariantCulture);
            }
            await using (var duplicateCode = new SqlCommand("SELECT COUNT(1) FROM dbo.Branches WHERE BranchCode=@Code AND BranchId<>@Id", actor.Connection, transaction))
            {
                duplicateCode.Parameters.AddWithValue("@Code", branchCode);
                duplicateCode.Parameters.AddWithValue("@Id", request.Id);
                if (Convert.ToInt32(await duplicateCode.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0)
                    return BadRequest(new { error = "That branch code is already in use." });
            }

            var previousManagerId = 0;
            if (request.Id > 0)
            {
                await using var oldManager = new SqlCommand("SELECT TOP(1) u.UserId FROM dbo.Branches b INNER JOIN dbo.Users u ON u.FullName=b.ManagerName AND u.Role=N'BranchManager' WHERE b.BranchId=@Id", actor.Connection, transaction);
                oldManager.Parameters.AddWithValue("@Id", request.Id);
                var previous = await oldManager.ExecuteScalarAsync(cancellationToken);
                if (previous != null && previous != DBNull.Value) previousManagerId = Convert.ToInt32(previous, CultureInfo.InvariantCulture);
            }

            const string insert = "INSERT dbo.Branches(BranchCode,BranchName,Address,City,ManagerName,ContactNumber,OperatingHours,Status) VALUES(@Code,@Name,@Address,@City,@Manager,@Contact,@Hours,@Status); SELECT CONVERT(int,SCOPE_IDENTITY());";
            const string update = "UPDATE dbo.Branches SET BranchCode=@Code,BranchName=@Name,Address=@Address,City=@City,ManagerName=@Manager,ContactNumber=@Contact,OperatingHours=@Hours,Status=@Status WHERE BranchId=@Id; SELECT CASE WHEN @@ROWCOUNT=1 THEN @Id ELSE NULL END";
            await using var branchCommand = new SqlCommand(request.Id == 0 ? insert : update, actor.Connection, transaction);
            branchCommand.Parameters.AddWithValue("@Code", branchCode);
            branchCommand.Parameters.AddWithValue("@Name", branchName);
            branchCommand.Parameters.AddWithValue("@Address", address);
            branchCommand.Parameters.AddWithValue("@City", city);
            branchCommand.Parameters.AddWithValue("@Manager", managerName);
            branchCommand.Parameters.AddWithValue("@Contact", contactNumber);
            branchCommand.Parameters.AddWithValue("@Hours", operatingHours);
            var branchStatus = Text(request, "Status");
            branchCommand.Parameters.AddWithValue("@Status", branchStatus == "Active" ? "Active" : "Inactive");
            branchCommand.Parameters.AddWithValue("@Id", request.Id);
            var result = await branchCommand.ExecuteScalarAsync(cancellationToken);
            if (result == null || result == DBNull.Value) return NotFound(new { error = "The selected branch no longer exists." });
            var branchId = Convert.ToInt32(result, CultureInfo.InvariantCulture);

            if (request.Id == 0)
            {
                await using var sourceBranch = new SqlCommand("SELECT TOP(1) BranchId FROM dbo.Branches WHERE BranchCode IN(N'MAIN',N'BR-B01',N'BR-C01') ORDER BY CASE WHEN BranchCode=N'MAIN' THEN 0 WHEN BranchCode=N'BR-B01' THEN 1 ELSE 2 END,BranchId;", actor.Connection, transaction);
                var sourceBranchValue = await sourceBranch.ExecuteScalarAsync(cancellationToken);
                if (sourceBranchValue == null || sourceBranchValue == DBNull.Value) throw new InvalidOperationException("The tenant primary branch is unavailable for stock initialization.");
                await InitializeNewBranchInventoryAsync(actor.Connection, transaction, branchId, Convert.ToInt32(sourceBranchValue, CultureInfo.InvariantCulture), actor.Username, cancellationToken);
            }

            if (previousManagerId > 0 && previousManagerId != managerId)
            {
                await using var clearOldManager = new SqlCommand("UPDATE dbo.Users SET BranchId=NULL WHERE UserId=@UserId AND BranchId=@BranchId", actor.Connection, transaction);
                clearOldManager.Parameters.AddWithValue("@UserId", previousManagerId);
                clearOldManager.Parameters.AddWithValue("@BranchId", branchId);
                await clearOldManager.ExecuteNonQueryAsync(cancellationToken);
            }
            await using var assignManager = new SqlCommand("UPDATE dbo.Users SET BranchId=@BranchId WHERE UserId=@UserId AND Role=N'BranchManager' AND IsActive=1", actor.Connection, transaction);
            assignManager.Parameters.AddWithValue("@BranchId", branchId);
            assignManager.Parameters.AddWithValue("@UserId", managerId);
            if (await assignManager.ExecuteNonQueryAsync(cancellationToken) != 1) return BadRequest(new { error = "The selected Branch Manager account is no longer active." });
            await using (var assignStaffBranch = new SqlCommand("UPDATE s SET BranchId=@BranchId FROM dbo.StaffUsers s INNER JOIN dbo.Users u ON u.Username=s.Username WHERE u.UserId=@UserId AND u.Role=N'BranchManager' AND u.IsActive=1;", actor.Connection, transaction))
            {
                assignStaffBranch.Parameters.AddWithValue("@BranchId", branchId);
                assignStaffBranch.Parameters.AddWithValue("@UserId", managerId);
                await assignStaffBranch.ExecuteNonQueryAsync(cancellationToken);
            }
            await AuditAsync(actor.Connection, transaction, actor, "Manage Branches", request.Id == 0 ? "Branch created" : "Branch updated", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { saved = true, id = branchId });
        }
        catch (Exception exception) { return ServiceError(exception, "Branch could not be saved"); }
    }

    private static async Task InitializeNewBranchInventoryAsync(SqlConnection connection, SqlTransaction transaction, int branchId, int sourceBranchId, string username, CancellationToken cancellationToken)
    {
        var materials = new List<BranchMaterialSeed>();
        const string selectSql = @"SELECT MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel,CurrentStock,
COALESCE(NULLIF(Unit,N''),UnitOfMeasure),SupplierId
FROM dbo.Materials WHERE BranchId=@BranchId AND IsActive=1 AND ISNULL(IsArchived,0)=0 ORDER BY MaterialId;";
        await using (var select = new SqlCommand(selectSql, connection, transaction))
        {
            select.Parameters.AddWithValue("@BranchId", sourceBranchId);
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                materials.Add(new BranchMaterialSeed
                {
                    Code = reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
                    Name = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    Category = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    UnitOfMeasure = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    UnitCost = reader.IsDBNull(4) ? 0m : reader.GetDecimal(4),
                    QuantityOnHand = reader.IsDBNull(5) ? 0m : reader.GetDecimal(5),
                    ReorderLevel = reader.IsDBNull(6) ? 0m : reader.GetDecimal(6),
                    CurrentStock = reader.IsDBNull(7) ? 0m : reader.GetDecimal(7),
                    Unit = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                    SupplierId = reader.IsDBNull(9) ? null : reader.GetInt32(9)
                });
            }
        }
        if (materials.Count == 0) throw new InvalidOperationException("The primary branch has no active materials to initialize stock for the new branch.");

        foreach (var material in materials)
        {
            var suffix = "-B" + branchId.ToString(CultureInfo.InvariantCulture);
            var sourceCode = string.IsNullOrWhiteSpace(material.Code) ? "MATERIAL" : material.Code;
            var materialCode = (sourceCode.Length + suffix.Length <= 50 ? sourceCode : sourceCode[..(50 - suffix.Length)]) + suffix;
            var openingQuantity = material.CurrentStock > 0m ? material.CurrentStock
                : material.QuantityOnHand > 0m ? material.QuantityOnHand
                : material.ReorderLevel > 0m ? material.ReorderLevel : 1m;

            int materialId;
            const string insertMaterialSql = @"INSERT dbo.Materials
(MaterialCode,MaterialName,Category,UnitOfMeasure,UnitCost,QuantityOnHand,ReorderLevel,IsActive,LastUpdatedAt,BranchId,CurrentStock,Unit,SupplierId)
VALUES(@Code,@Name,@Category,@UnitOfMeasure,@UnitCost,0,@ReorderLevel,1,SYSUTCDATETIME(),@BranchId,0,@Unit,@SupplierId);
SELECT CONVERT(int,SCOPE_IDENTITY());";
            await using (var insertMaterial = new SqlCommand(insertMaterialSql, connection, transaction))
            {
                insertMaterial.Parameters.AddWithValue("@Code", materialCode);
                insertMaterial.Parameters.AddWithValue("@Name", material.Name);
                insertMaterial.Parameters.AddWithValue("@Category", material.Category);
                insertMaterial.Parameters.AddWithValue("@UnitOfMeasure", material.UnitOfMeasure);
                insertMaterial.Parameters.Add("@UnitCost", System.Data.SqlDbType.Decimal).Value = material.UnitCost;
                insertMaterial.Parameters.Add("@ReorderLevel", System.Data.SqlDbType.Decimal).Value = material.ReorderLevel;
                insertMaterial.Parameters.AddWithValue("@BranchId", branchId);
                insertMaterial.Parameters.AddWithValue("@Unit", material.Unit);
                insertMaterial.Parameters.Add("@SupplierId", System.Data.SqlDbType.Int).Value = material.SupplierId.HasValue ? (object)material.SupplierId.Value : DBNull.Value;
                materialId = Convert.ToInt32(await insertMaterial.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            }

            await MaterialStockLedger.ReceiveAsync(connection, transaction, branchId, materialId, openingQuantity,
                material.UnitCost, "OPEN-BR-" + branchId.ToString(CultureInfo.InvariantCulture) + "-" + materialId.ToString(CultureInfo.InvariantCulture),
                "Primary branch opening balance", null, username, "BRANCH-SETUP", "Opening FIFO stock initialized from the primary branch.", cancellationToken);
        }
    }

    private sealed class BranchMaterialSeed
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal UnitCost { get; set; }
        public decimal QuantityOnHand { get; set; }
        public decimal ReorderLevel { get; set; }
        public decimal CurrentStock { get; set; }
        public string Unit { get; set; } = string.Empty;
        public int? SupplierId { get; set; }
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> ArchiveBranch(int id, [FromQuery] int adminUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var actor = await OpenAdminContextAsync(adminUserId, cancellationToken);
            if (id <= 0) return BadRequest(new { error = "A valid branch ID is required." });
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
            var affected = await ExecuteAsync(actor.Connection, transaction, "UPDATE dbo.Branches SET Status=N'Archived' WHERE BranchId=@Id", cancellationToken, ("@Id", id));
            if (affected != 1) return NotFound(new { error = "The selected branch no longer exists." });
            await AuditAsync(actor.Connection, transaction, actor, "Manage Branches", "Branch archived", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { archived = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Branch could not be archived"); }
    }
}
