using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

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
            await using var transaction = (SqlTransaction)await actor.Connection.BeginTransactionAsync(cancellationToken);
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

            const string insert = "INSERT dbo.Branches(BranchCode,BranchName,Address,City,ManagerName,ContactNumber,OperatingHours,Status) OUTPUT INSERTED.BranchId VALUES(@Code,@Name,@Address,@City,@Manager,@Contact,@Hours,@Status)";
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

            if (branchStatus != "Active")
            {
                await ExecuteAsync(actor.Connection, transaction, "UPDATE dbo.Subscriptions SET BillingStatus=N'Paused' WHERE BranchId=@BranchId AND BillingStatus=N'Active'", cancellationToken, ("@BranchId", branchId));
            }
            else
            {
                await using var ensureSubscription = new SqlCommand(@"INSERT dbo.Subscriptions(BranchId,PlanTier,MonthlyFee,BillingStatus,RenewalDate,BillingCycle,SeatLimit)
SELECT @BranchId,p.PlanTier,p.MonthlyPrice,N'Active',DATEADD(day,30,SYSUTCDATETIME()),N'Monthly',p.SeatLimit
FROM dbo.SubscriptionPlans p
WHERE p.PlanTier=N'Starter' AND p.IsActive=1
AND NOT EXISTS(SELECT 1 FROM dbo.Subscriptions s WITH(UPDLOCK,HOLDLOCK) WHERE s.BranchId=@BranchId);", actor.Connection, transaction);
                ensureSubscription.Parameters.AddWithValue("@BranchId", branchId);
                var subscriptionCreated = await ensureSubscription.ExecuteNonQueryAsync(cancellationToken);
                if (subscriptionCreated == 0)
                {
                    await using var hasSubscription = new SqlCommand("SELECT COUNT(1) FROM dbo.Subscriptions WHERE BranchId=@BranchId;", actor.Connection, transaction);
                    hasSubscription.Parameters.AddWithValue("@BranchId", branchId);
                    if (Convert.ToInt32(await hasSubscription.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) == 0)
                        return BadRequest(new { error = "The active Starter subscription plan is unavailable for this new branch." });
                }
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
            if (branchStatus == "Active" && previousManagerId != managerId)
            {
                await using var seatCheck = new SqlCommand(@"SELECT s.SeatLimit,
 (SELECT COUNT(1) FROM dbo.Users u WHERE u.BranchId=@BranchId AND u.IsActive=1 AND u.UserId<>@ManagerId) ActiveUsers
FROM dbo.Subscriptions s WITH(UPDLOCK,HOLDLOCK)
WHERE s.BranchId=@BranchId AND s.BillingStatus=N'Active' AND s.RenewalDate>=CONVERT(date,SYSUTCDATETIME());", actor.Connection, transaction);
                seatCheck.Parameters.AddWithValue("@BranchId", branchId);
                seatCheck.Parameters.AddWithValue("@ManagerId", managerId);
                using (var seatReader = await seatCheck.ExecuteReaderAsync(cancellationToken))
                {
                    if (!await seatReader.ReadAsync(cancellationToken)) return BadRequest(new { error = "The branch needs an active subscription before a manager can be assigned." });
                    if (seatReader.GetInt32(1) >= seatReader.GetInt32(0)) return BadRequest(new { error = "The branch subscription seat limit has been reached." });
                }
            }
            if (await assignManager.ExecuteNonQueryAsync(cancellationToken) != 1) return BadRequest(new { error = "The selected Branch Manager account is no longer active." });
            await AuditAsync(actor.Connection, transaction, actor, "Manage Branches", request.Id == 0 ? "Branch created" : "Branch updated", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { saved = true, id = branchId });
        }
        catch (Exception exception) { return ServiceError(exception, "Branch could not be saved"); }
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
