using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PrintCraft.infrastructure.data;

namespace PrintCraft.api.Controllers.SuperAdmin;

[ApiController]
[Route("api/superadmin")]
public sealed class SuperAdminController : SuperAdminControllerBase
{
    private readonly IConfiguration configuration;

    public SuperAdminController(IConfiguration configuration) : base(configuration)
    {
        this.configuration = configuration;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            var from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
            var overview = await GetOverviewAsync(context.Connection, cancellationToken);
            var revenue = await GetRevenueCollectionsAsync(context.Connection, from, 6, cancellationToken);
            var branches = await GetBranchComparisonAsync(context.Connection, from, cancellationToken);
            var branchHealth = await GetBranchHealthAsync(context.Connection, cancellationToken);
            var recentActions = await GetRecentActionsAsync(context.Connection, cancellationToken);
            var expiringSubscriptions = await GetExpiringSubscriptionsAsync(context.Connection, cancellationToken);
            var securityAlerts = await GetSecurityAlertCountAsync(context.Connection, cancellationToken);
            return Ok(new { overview, revenueCollections = revenue, branchComparison = branches, branchHealth, recentActions, expiringSubscriptions, securityAlerts });
        }
        catch (Exception exception) { return ServiceError(exception, "Platform dashboard service operation failed"); }
    }

    [HttpGet("sales-analytics")]
    public async Task<IActionResult> GetSalesAnalytics([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] int? branchId, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            var from = (fromDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5)).Date;
            var to = (toDate ?? DateTime.Today).Date;
            if (to < from) return BadRequest(new { error = "The end date must be on or after the start date." });
            var toExclusive = to.AddDays(1);
            var days = Math.Max(1, (toExclusive - from).Days);
            var previousFrom = from.AddDays(-days);
            var filterBranchId = branchId.GetValueOrDefault();
            var summary = await GetAnalyticsSummaryAsync(context.Connection, from, toExclusive, previousFrom, from, filterBranchId, cancellationToken);
            var monthlyRevenue = await GetAnalyticsMonthlyRevenueAsync(context.Connection, from, toExclusive, filterBranchId, cancellationToken);
            var categoryRevenue = await GetAnalyticsCategoryRevenueAsync(context.Connection, from, toExclusive, filterBranchId, cancellationToken);
            var branchRevenue = await GetAnalyticsBranchRevenueAsync(context.Connection, from, toExclusive, filterBranchId, cancellationToken);
            var orderPipeline = await GetAnalyticsOrderPipelineAsync(context.Connection, from, toExclusive, filterBranchId, cancellationToken);
            return Ok(new
            {
                summary,
                monthlyRevenue,
                categoryRevenue,
                branchRevenue,
                orderPipeline
            });
        }
        catch (Exception exception) { return ServiceError(exception, "Sales analytics service operation failed"); }
    }

    [HttpGet("credentials")]
    public async Task<IActionResult> GetCredentials(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            const string sql = @"SELECT u.UserId,u.Username,u.FullName,u.EmailAddress,u.Role,u.BranchId,b.BranchName,u.IsActive,ISNULL(u.RequireTwoFactor,0),u.CreatedAt
FROM dbo.Users u LEFT JOIN dbo.Branches b ON b.BranchId=u.BranchId
WHERE u.Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk') ORDER BY u.Role,u.FullName;";
            await using var command = new SqlCommand(sql, context.Connection);
            return Ok(await ReadListAsync(command, r => new CredentialRecord { UserId = Integer(r, 0), Username = Text(r, 1), FullName = Text(r, 2), EmailAddress = Text(r, 3), Role = DisplayCredentialRole(Text(r, 4)), BranchId = r.IsDBNull(5) ? null : Integer(r, 5), BranchName = Text(r, 6), IsActive = !r.IsDBNull(7) && r.GetBoolean(7), RequireTwoFactor = !r.IsDBNull(8) && r.GetBoolean(8), CreatedAt = NullableDate(r, 9) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Credential list service operation failed"); }
    }

    [HttpGet("branches")]
    public async Task<IActionResult> GetBranches(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT BranchId,BranchName,BranchCode FROM dbo.Branches WHERE Status=N'Active' ORDER BY BranchName;", context.Connection);
            return Ok(await ReadListAsync(command, r => new BranchRecord { BranchId = Integer(r, 0), BranchName = Text(r, 1), BranchCode = Text(r, 2) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Branch list service operation failed"); }
    }

    [HttpPost("credentials")]
    public async Task<IActionResult> CreateCredential([FromBody] CredentialRequest request, CancellationToken cancellationToken)
    {
        try
        {
            ValidateCredential(request, true);
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (request.Role != "Admin")
            {
                await using var branch = new SqlCommand("SELECT COUNT(1) FROM dbo.Branches WHERE BranchId=@BranchId AND Status=N'Active';", context.Connection, (SqlTransaction)transaction);
                Add(branch, "@BranchId", SqlDbType.Int, request.BranchId);
                if (Convert.ToInt32(await branch.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) != 1) throw new InvalidOperationException("Assign this account to an active branch.");
            }
            await ValidateCompanySeatAvailabilityAsync(context.Connection, (SqlTransaction)transaction, 0, cancellationToken);
            var first = FirstName(request.FullName);
            var last = LastName(request.FullName);
            const string sql = @"INSERT dbo.Users(Username,PasswordHash,FullName,EmailAddress,BranchId,Role,IsActive,RequireTwoFactor) VALUES(@Username,@Password,@FullName,@Email,@BranchId,@Role,1,@RequireTwoFactor);
INSERT dbo.StaffUsers(Username,PasswordHash,FirstName,MiddleName,LastName,RoleName,IsActive,CreatedAt) VALUES(@Username,@Password,@First,NULL,@Last,@StaffRole,1,SYSUTCDATETIME());";
            await using (var command = new SqlCommand(sql, context.Connection, (SqlTransaction)transaction))
            {
                Add(command, "@Username", SqlDbType.NVarChar, request.Username.Trim(), 80); Add(command, "@Password", SqlDbType.NVarChar, request.Password, 255);
                Add(command, "@FullName", SqlDbType.NVarChar, request.FullName.Trim(), 120); Add(command, "@Email", SqlDbType.NVarChar, request.EmailAddress.Trim(), 150);
                Add(command, "@BranchId", SqlDbType.Int, request.Role == "Admin" ? null : request.BranchId);
                Add(command, "@Role", SqlDbType.NVarChar, DatabaseCredentialRole(request.Role), 30); Add(command, "@StaffRole", SqlDbType.NVarChar, DatabaseStaffRole(request.Role), 50);
                Add(command, "@RequireTwoFactor", SqlDbType.Bit, request.RequireTwoFactor); Add(command, "@First", SqlDbType.NVarChar, first, 80); Add(command, "@Last", SqlDbType.NVarChar, last, 80);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Admin Credentials", "Account created", "Created " + request.Role + " account " + request.Username.Trim() + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Account created." });
        }
        catch (Exception exception) { return ServiceError(exception, "Account creation failed"); }
    }

    [HttpPut("credentials/{userId:int}")]
    public async Task<IActionResult> UpdateCredential(int userId, [FromBody] CredentialRequest request, CancellationToken cancellationToken)
    {
        try
        {
            ValidateCredential(request, false);
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (request.Role != "Admin")
            {
                await using var branch = new SqlCommand("SELECT COUNT(1) FROM dbo.Branches WHERE BranchId=@BranchId AND Status=N'Active';", context.Connection, (SqlTransaction)transaction);
                Add(branch, "@BranchId", SqlDbType.Int, request.BranchId);
                if (Convert.ToInt32(await branch.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) != 1) throw new InvalidOperationException("Assign this account to an active branch.");
            }
            string oldUsername; bool wasActive;
            await using (var find = new SqlCommand("SELECT Username,IsActive FROM dbo.Users WHERE UserId=@Id AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');", context.Connection, (SqlTransaction)transaction))
            {
                Add(find, "@Id", SqlDbType.Int, userId);
                await using var reader = await find.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("The selected account no longer exists.");
                oldUsername = Text(reader, 0); wasActive = !reader.IsDBNull(1) && reader.GetBoolean(1);
            }
            if (wasActive) await ValidateCompanySeatAvailabilityAsync(context.Connection, (SqlTransaction)transaction, userId, cancellationToken);
            const string sql = @"UPDATE dbo.Users SET Username=@Username,FullName=@FullName,EmailAddress=@Email,Role=@Role,BranchId=@BranchId,RequireTwoFactor=@RequireTwoFactor,PasswordHash=CASE WHEN @HasPassword=1 THEN @Password ELSE PasswordHash END WHERE UserId=@Id AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');
IF EXISTS(SELECT 1 FROM dbo.StaffUsers WHERE Username=@OldUsername)
 UPDATE dbo.StaffUsers SET Username=@Username,FirstName=@First,LastName=@Last,RoleName=@StaffRole,PasswordHash=CASE WHEN @HasPassword=1 THEN @Password ELSE PasswordHash END WHERE Username=@OldUsername;
ELSE IF @HasPassword=1
 INSERT dbo.StaffUsers(Username,PasswordHash,FirstName,MiddleName,LastName,RoleName,IsActive,CreatedAt) VALUES(@Username,@Password,@First,NULL,@Last,@StaffRole,1,SYSUTCDATETIME());";
            await using (var command = new SqlCommand(sql, context.Connection, (SqlTransaction)transaction))
            {
                Add(command, "@Username", SqlDbType.NVarChar, request.Username.Trim(), 80); Add(command, "@FullName", SqlDbType.NVarChar, request.FullName.Trim(), 120);
                Add(command, "@Email", SqlDbType.NVarChar, request.EmailAddress.Trim(), 150); Add(command, "@Role", SqlDbType.NVarChar, DatabaseCredentialRole(request.Role), 30);
                Add(command, "@BranchId", SqlDbType.Int, request.Role == "Admin" ? null : request.BranchId); Add(command, "@RequireTwoFactor", SqlDbType.Bit, request.RequireTwoFactor);
                Add(command, "@StaffRole", SqlDbType.NVarChar, DatabaseStaffRole(request.Role), 50);
                Add(command, "@Password", SqlDbType.NVarChar, request.Password ?? string.Empty, 255); Add(command, "@HasPassword", SqlDbType.Bit, !string.IsNullOrWhiteSpace(request.Password));
                Add(command, "@Id", SqlDbType.Int, userId); Add(command, "@OldUsername", SqlDbType.NVarChar, oldUsername, 80);
                Add(command, "@First", SqlDbType.NVarChar, firstName(request.FullName), 80); Add(command, "@Last", SqlDbType.NVarChar, LastName(request.FullName), 80);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Admin Credentials", "Account updated", "Updated " + request.Role + " account " + request.Username.Trim() + (string.IsNullOrWhiteSpace(request.Password) ? "." : " and reset its password."), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Account updated." });
        }
        catch (Exception exception) { return ServiceError(exception, "Account update failed"); }
    }

    [HttpPut("credentials/{userId:int}/active")]
    public async Task<IActionResult> SetCredentialActive(int userId, [FromBody] ActiveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            string target; bool wasActive;
            await using (var find = new SqlCommand("SELECT Username,IsActive FROM dbo.Users WHERE UserId=@Id AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');", context.Connection, (SqlTransaction)transaction))
            {
                Add(find, "@Id", SqlDbType.Int, userId);
                await using var reader = await find.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("The selected account no longer exists.");
                target = Text(reader, 0); wasActive = !reader.IsDBNull(1) && reader.GetBoolean(1);
            }
            if (request.IsActive && !wasActive) await ValidateCompanySeatAvailabilityAsync(context.Connection, (SqlTransaction)transaction, userId, cancellationToken);
            await using (var command = new SqlCommand("UPDATE dbo.Users SET IsActive=@Active WHERE UserId=@Id; UPDATE dbo.StaffUsers SET IsActive=@Active WHERE Username=@Username;", context.Connection, (SqlTransaction)transaction))
            {
                Add(command, "@Active", SqlDbType.Bit, request.IsActive); Add(command, "@Id", SqlDbType.Int, userId); Add(command, "@Username", SqlDbType.NVarChar, target, 80); await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Admin Credentials", request.IsActive ? "Account activated" : "Account suspended", (request.IsActive ? "Activated " : "Suspended ") + target + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Account status updated." });
        }
        catch (Exception exception) { return ServiceError(exception, "Account status update failed"); }
    }

    private static async Task ValidateCompanySeatAvailabilityAsync(SqlConnection connection, SqlTransaction transaction, int exceptUserId, CancellationToken cancellationToken)
    {
        int seatLimit;
        await using (var subscription = new SqlCommand("SELECT TOP(1) SeatLimit FROM dbo.Subscriptions WITH(UPDLOCK,HOLDLOCK) WHERE BillingStatus=N'Active' AND RenewalDate>=CONVERT(date,GETDATE()) ORDER BY RenewalDate DESC,SubscriptionId DESC;", connection, transaction))
        {
            var value = await subscription.ExecuteScalarAsync(cancellationToken);
            if (value == null || value == DBNull.Value) throw new InvalidOperationException("An active company subscription is required before assigning users.");
            seatLimit = Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }
        if (seatLimit < 0) return;
        await using var activeUsers = new SqlCommand("SELECT COUNT(1) FROM dbo.Users WITH(UPDLOCK,HOLDLOCK) WHERE IsActive=1 AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk') AND UserId<>@UserId;", connection, transaction);
        Add(activeUsers, "@UserId", SqlDbType.Int, exceptUserId);
        var activeCount = Convert.ToInt32(await activeUsers.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        if (activeCount >= seatLimit) throw new InvalidOperationException("The company subscription active-user seat limit has been reached.");
    }

    [HttpPut("credentials/{userId:int}/password")]
    public async Task<IActionResult> ResetCredentialPassword(int userId, [FromBody] CredentialPasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 || request.Password.Length > 255)
                throw new ArgumentException("Enter a temporary password between 8 and 255 characters.");
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(cancellationToken);
            string username;
            await using (var find = new SqlCommand("SELECT Username FROM dbo.Users WHERE UserId=@Id AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');", context.Connection, (SqlTransaction)transaction))
            {
                Add(find, "@Id", SqlDbType.Int, userId);
                username = Convert.ToString(await find.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) ?? string.Empty;
                if (username.Length == 0) throw new InvalidOperationException("The selected account no longer exists.");
            }
            await using (var update = new SqlCommand("UPDATE dbo.Users SET PasswordHash=@Password WHERE UserId=@Id; UPDATE dbo.StaffUsers SET PasswordHash=@Password WHERE Username=@Username;", context.Connection, (SqlTransaction)transaction))
            {
                Add(update, "@Password", SqlDbType.NVarChar, request.Password, 255); Add(update, "@Id", SqlDbType.Int, userId); Add(update, "@Username", SqlDbType.NVarChar, username, 80);
                await update.ExecuteNonQueryAsync(cancellationToken);
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Admin Credentials", "Password reset", "Reset password for " + username + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Password reset." });
        }
        catch (Exception exception) { return ServiceError(exception, "Password reset failed"); }
    }

    [HttpPut("credentials/{userId:int}/2fa")]
    public async Task<IActionResult> SetCredentialTwoFactor(int userId, [FromBody] CredentialTwoFactorRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(cancellationToken);
            await using (var update = new SqlCommand("UPDATE dbo.Users SET RequireTwoFactor=@Required WHERE UserId=@Id AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');", context.Connection, (SqlTransaction)transaction))
            {
                Add(update, "@Required", SqlDbType.Bit, request.RequireTwoFactor); Add(update, "@Id", SqlDbType.Int, userId);
                if (await update.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The selected account no longer exists.");
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Admin Credentials", request.RequireTwoFactor ? "2FA required" : "2FA requirement cleared", "Changed the 2FA requirement for account ID " + userId.ToString(CultureInfo.InvariantCulture) + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "The 2FA requirement was updated." });
        }
        catch (Exception exception) { return ServiceError(exception, "2FA policy update failed"); }
    }

    [HttpDelete("credentials/{userId:int}")]
    public async Task<IActionResult> DeleteCredential(int userId, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(cancellationToken);
            string target;
            await using (var find = new SqlCommand("SELECT Username FROM dbo.Users WHERE UserId=@Id AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');", context.Connection, (SqlTransaction)transaction))
            {
                Add(find, "@Id", SqlDbType.Int, userId); target = Convert.ToString(await find.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) ?? string.Empty;
                if (target.Length == 0) throw new InvalidOperationException("The selected account no longer exists.");
            }
            if (string.Equals(target, context.Username, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("You cannot delete the account currently signed in.");
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Admin Credentials", "Account deleted", "Deleted " + target + ".", cancellationToken);
            await using (var command = new SqlCommand("DELETE dbo.StaffUsers WHERE Username=@Username; DELETE dbo.Users WHERE UserId=@Id AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');", context.Connection, (SqlTransaction)transaction))
            {
                Add(command, "@Username", SqlDbType.NVarChar, target, 80); Add(command, "@Id", SqlDbType.Int, userId); await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Account deleted." });
        }
        catch (Exception exception) { return ServiceError(exception, "Account deletion failed"); }
    }

    [HttpGet("subscriptions")]
    public async Task<IActionResult> GetSubscriptions(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            const string sql = @"SELECT TOP(1) s.SubscriptionId,s.BranchId,
CASE @CompanyId WHEN 1 THEN N'Tenant A (PrintCraft Main)' WHEN 2 THEN N'Tenant B (ApexPrint Solutions)' WHEN 3 THEN N'Tenant C (MetroPress Print Group · Multi-Branch)' ELSE b.BranchName END AS CompanyName,
s.PlanTier,s.MonthlyFee,s.BillingCycle,s.SeatLimit,
(SELECT COUNT(1) FROM dbo.Users u WHERE u.IsActive=1 AND u.Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk')) AS AssignedSeats,
CASE WHEN s.BillingStatus IN(N'Paused',N'Cancelled') THEN s.BillingStatus WHEN s.RenewalDate<=DATEADD(day,14,CONVERT(date,GETDATE())) THEN N'Renewal due' ELSE N'Active' END AS DisplayStatus,s.RenewalDate
FROM dbo.Subscriptions s INNER JOIN dbo.Branches b ON b.BranchId=s.BranchId
ORDER BY CASE WHEN s.BranchId=(SELECT TOP(1) BranchId FROM dbo.Branches ORDER BY CASE WHEN BranchCode IN(N'MAIN',N'BR-B01',N'BR-C01') THEN 0 ELSE 1 END,CASE WHEN Status=N'Active' THEN 0 ELSE 1 END,BranchId) THEN 0 ELSE 1 END,CASE WHEN s.BillingStatus=N'Active' THEN 0 ELSE 1 END,s.RenewalDate DESC,s.SubscriptionId DESC;";
            await using var command = new SqlCommand(sql, context.Connection);
            Add(command, "@CompanyId", SqlDbType.Int, context.CompanyId);
            return Ok(await ReadListAsync(command, r => new SubscriptionRecord { SubscriptionId = Integer(r, 0), BranchId = Integer(r, 1), BranchName = Text(r, 2), PlanTier = Text(r, 3), MonthlyFee = Decimal(r, 4), BillingCycle = Text(r, 5), SeatLimit = Integer(r, 6), AssignedSeats = Integer(r, 7), BillingStatus = Text(r, 8), RenewalDate = NullableDate(r, 9) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Subscription list service operation failed"); }
    }

    [HttpGet("subscriptions/plans")]
    public async Task<IActionResult> GetSubscriptionPlans(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            const string sql = @"SELECT p.PlanId,p.PlanTier,p.MonthlyPrice,p.SeatLimit,p.Description,p.IsActive,
(SELECT COUNT(1) FROM dbo.Subscriptions s WHERE s.PlanTier=p.PlanTier AND s.BillingStatus IN(N'Active',N'Renewal due')) AS ActiveSubscriptions
FROM dbo.SubscriptionPlans p ORDER BY CASE p.PlanTier WHEN N'Starter' THEN 1 WHEN N'Growth' THEN 2 WHEN N'Enterprise' THEN 3 ELSE 4 END;";
            await using var command = new SqlCommand(sql, context.Connection);
            return Ok(await ReadListAsync(command, r => new SubscriptionPlanRecord { PlanId = Integer(r, 0), PlanTier = Text(r, 1), MonthlyPrice = Decimal(r, 2), SeatLimit = Integer(r, 3), Description = Text(r, 4), IsActive = !r.IsDBNull(5) && r.GetBoolean(5), ActiveSubscriptions = Integer(r, 6) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Subscription plans could not be loaded"); }
    }

    [HttpPut("subscriptions/plans/{planId:int}")]
    public async Task<IActionResult> UpdateSubscriptionPlan(int planId, [FromBody] SubscriptionPlanRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request.MonthlyPrice < 0m || request.MonthlyPrice > 100000000m) throw new ArgumentException("Enter a monthly price between 0 and PHP 100,000,000.");
            if (request.SeatLimit < -1 || request.SeatLimit > 10000) throw new ArgumentException("Seat limit must be -1 (unlimited) or between 1 and 10,000.");
            if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 250) throw new ArgumentException("Enter a plan description up to 250 characters.");
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            await using (var update = new SqlCommand("UPDATE dbo.SubscriptionPlans SET MonthlyPrice=@Price,SeatLimit=CASE PlanTier WHEN N'Starter' THEN 30 WHEN N'Growth' THEN 50 WHEN N'Enterprise' THEN -1 ELSE @Seats END,Description=@Description,IsActive=CASE WHEN PlanTier IN(N'Starter',N'Growth',N'Enterprise') THEN 1 ELSE @Active END WHERE PlanId=@Id;", context.Connection, (SqlTransaction)transaction))
            {
                Add(update, "@Price", SqlDbType.Decimal, request.MonthlyPrice); Add(update, "@Seats", SqlDbType.Int, request.SeatLimit);
                Add(update, "@Description", SqlDbType.NVarChar, request.Description.Trim(), 250); Add(update, "@Active", SqlDbType.Bit, request.IsActive); Add(update, "@Id", SqlDbType.Int, planId);
                if (await update.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The selected plan no longer exists.");
            }
            await using (var updateSubscriptions = new SqlCommand("UPDATE dbo.Subscriptions SET SeatLimit=(SELECT SeatLimit FROM dbo.SubscriptionPlans WHERE PlanId=@Id),MonthlyFee=@Price WHERE PlanTier=(SELECT PlanTier FROM dbo.SubscriptionPlans WHERE PlanId=@Id);", context.Connection, (SqlTransaction)transaction))
            {
                Add(updateSubscriptions, "@Price", SqlDbType.Decimal, request.MonthlyPrice); Add(updateSubscriptions, "@Id", SqlDbType.Int, planId);
                await updateSubscriptions.ExecuteNonQueryAsync(cancellationToken);
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "SaaS Subscriptions", "Plan updated", "Updated plan ID " + planId.ToString(CultureInfo.InvariantCulture) + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Plan updated." });
        }
        catch (Exception exception) { return ServiceError(exception, "Subscription plan update failed"); }
    }

    [HttpPost("subscriptions")]
    public async Task<IActionResult> SaveSubscription([FromBody] SubscriptionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request.PlanTier is not ("Starter" or "Growth" or "Enterprise")) throw new ArgumentException("Choose an active Starter, Growth, or Enterprise plan.");
            if (request.BillingStatus is not ("Active" or "Renewal due" or "Paused" or "Cancelled")) throw new ArgumentException("Choose Active, Renewal due, Paused, or Cancelled.");
            if (request.SeatLimit < -1 || request.SeatLimit > 10000) throw new ArgumentException("Seat limit must be -1 (unlimited) or between 1 and 10,000.");
            if (request.BranchId <= 0) throw new ArgumentException("Choose an existing branch.");
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            int primaryBranchId;
            await using (var primaryBranch = new SqlCommand("SELECT TOP(1) BranchId FROM dbo.Branches ORDER BY CASE WHEN BranchCode IN(N'MAIN',N'BR-B01',N'BR-C01') THEN 0 ELSE 1 END,CASE WHEN Status=N'Active' THEN 0 ELSE 1 END,BranchId;", context.Connection, (SqlTransaction)transaction))
            {
                var value = await primaryBranch.ExecuteScalarAsync(cancellationToken);
                if (value == null || value == DBNull.Value) throw new InvalidOperationException("The tenant has no primary branch account.");
                primaryBranchId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            if (request.BranchId != primaryBranchId) throw new InvalidOperationException("Company subscriptions must use the tenant's primary branch account.");
            decimal monthlyFee;
            int seatLimit;
            await using (var plan = new SqlCommand("SELECT MonthlyPrice FROM dbo.SubscriptionPlans WHERE PlanTier=@Plan AND IsActive=1;", context.Connection, (SqlTransaction)transaction))
            {
                Add(plan, "@Plan", SqlDbType.NVarChar, request.PlanTier, 40);
                var price = await plan.ExecuteScalarAsync(cancellationToken);
                if (price == null || price == DBNull.Value) throw new InvalidOperationException("The selected plan is not active.");
                monthlyFee = Convert.ToDecimal(price, CultureInfo.InvariantCulture);
            }
            await using (var planSeats = new SqlCommand("SELECT SeatLimit FROM dbo.SubscriptionPlans WHERE PlanTier=@Plan AND IsActive=1;", context.Connection, (SqlTransaction)transaction))
            {
                Add(planSeats, "@Plan", SqlDbType.NVarChar, request.PlanTier, 40);
                var value = await planSeats.ExecuteScalarAsync(cancellationToken);
                if (value == null || value == DBNull.Value) throw new InvalidOperationException("The selected plan is not active.");
                seatLimit = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            var insert = request.SubscriptionId == 0;
            var billingCycle = BillingCycleForPlan(request.PlanTier);
            var renewalDate = DateTime.Today.AddMonths(RenewalMonthsForPlan(request.PlanTier));
            string? previousPlan = null;
            if (!insert)
            {
                await using var previousSubscription = new SqlCommand("SELECT BranchId,PlanTier,RenewalDate FROM dbo.Subscriptions WHERE SubscriptionId=@Id;", context.Connection, (SqlTransaction)transaction);
                Add(previousSubscription, "@Id", SqlDbType.Int, request.SubscriptionId);
                DateTime previousRenewal;
                await using (var reader = await previousSubscription.ExecuteReaderAsync(cancellationToken))
                {
                    if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("The subscription no longer exists.");
                    if (Integer(reader, 0) != primaryBranchId) throw new InvalidOperationException("The selected subscription is not the company subscription record.");
                    previousPlan = Text(reader, 1);
                    previousRenewal = reader.GetDateTime(2);
                }
                if (string.Equals(previousPlan, request.PlanTier, StringComparison.OrdinalIgnoreCase)) renewalDate = request.RenewalDate.Date;
                else renewalDate = (previousRenewal.Date > DateTime.Today ? previousRenewal.Date : DateTime.Today).AddMonths(RenewalMonthsForPlan(request.PlanTier));
            }
            await using (var companySubscription = new SqlCommand("SELECT COUNT(1) FROM dbo.Subscriptions WHERE @Id=0 OR SubscriptionId<>@Id;", context.Connection, (SqlTransaction)transaction))
            {
                Add(companySubscription, "@Id", SqlDbType.Int, request.SubscriptionId);
                if (insert && Convert.ToInt32(await companySubscription.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0)
                    throw new InvalidOperationException("This tenant already has a company subscription. Edit its existing record instead.");
            }
            if (request.BillingStatus is "Active" or "Renewal due")
            {
                await using var activeBranches = new SqlCommand("SELECT COUNT(1) FROM dbo.Branches WHERE Status=N'Active';", context.Connection, (SqlTransaction)transaction);
                var activeBranchCount = Convert.ToInt32(await activeBranches.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
                if (activeBranchCount > 1 && !string.Equals(request.PlanTier, "Enterprise", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("An active multi-branch tenant must remain on Enterprise. Deactivate additional branches before changing to Starter or Growth.");
            }
            if ((request.BillingStatus is "Active" or "Renewal due") && seatLimit >= 0)
            {
                await using var activeUsers = new SqlCommand("SELECT COUNT(1) FROM dbo.Users WITH(UPDLOCK,HOLDLOCK) WHERE IsActive=1 AND Role IN(N'Admin',N'Manager',N'BranchManager',N'Branch Manager',N'Production',N'Front Desk',N'FrontDesk');", context.Connection, (SqlTransaction)transaction);
                if (Convert.ToInt32(await activeUsers.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > seatLimit)
                    throw new InvalidOperationException("The company seat limit cannot be lower than its active user count.");
            }
            var sql = insert
                ? "INSERT dbo.Subscriptions(BranchId,PlanTier,MonthlyFee,BillingStatus,RenewalDate,BillingCycle,SeatLimit) VALUES(@BranchId,@Plan,@Fee,@Status,@Renewal,@Cycle,@Seats);"
                : "UPDATE dbo.Subscriptions SET BranchId=@BranchId,PlanTier=@Plan,MonthlyFee=@Fee,BillingStatus=@Status,RenewalDate=@Renewal,BillingCycle=@Cycle,SeatLimit=@Seats WHERE SubscriptionId=@Id;";
            await using (var command = new SqlCommand(sql, context.Connection, (SqlTransaction)transaction))
            {
                Add(command, "@BranchId", SqlDbType.Int, primaryBranchId); Add(command, "@Plan", SqlDbType.NVarChar, request.PlanTier.Trim(), 40);
                Add(command, "@Fee", SqlDbType.Decimal, monthlyFee); Add(command, "@Status", SqlDbType.NVarChar, request.BillingStatus, 20);
                Add(command, "@Renewal", SqlDbType.DateTime2, renewalDate); Add(command, "@Cycle", SqlDbType.NVarChar, billingCycle, 20); Add(command, "@Seats", SqlDbType.Int, seatLimit);
                if (!insert) Add(command, "@Id", SqlDbType.Int, request.SubscriptionId);
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The subscription no longer exists.");
            }
            if (!insert)
            {
                await using var cancelDuplicates = new SqlCommand("UPDATE dbo.Subscriptions SET BillingStatus=N'Cancelled' WHERE SubscriptionId<>@Id AND BillingStatus<>N'Cancelled';", context.Connection, (SqlTransaction)transaction);
                Add(cancelDuplicates, "@Id", SqlDbType.Int, request.SubscriptionId);
                await cancelDuplicates.ExecuteNonQueryAsync(cancellationToken);
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "SaaS Subscriptions", insert ? "Subscription created" : "Subscription updated", "Company " + context.CompanyId.ToString(CultureInfo.InvariantCulture) + ": " + request.PlanTier.Trim() + ", " + billingCycle + ", " + request.BillingStatus + ", monthly fee PHP " + monthlyFee.ToString("0.00", CultureInfo.InvariantCulture) + ", company seat limit " + seatLimit.ToString(CultureInfo.InvariantCulture) + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Subscription saved." });
        }
        catch (Exception exception) { return ServiceError(exception, "Subscription save failed"); }
    }

    private static string BillingCycleForPlan(string planTier)
    {
        return planTier switch
        {
            "Starter" => "1 Month",
            "Growth" => "6 Months",
            "Enterprise" => "1 Year",
            _ => throw new ArgumentException("Choose an active Starter, Growth, or Enterprise plan.", nameof(planTier))
        };
    }

    private static int RenewalMonthsForPlan(string planTier)
    {
        return planTier switch
        {
            "Starter" => 1,
            "Growth" => 6,
            "Enterprise" => 12,
            _ => throw new ArgumentException("Choose an active Starter, Growth, or Enterprise plan.", nameof(planTier))
        };
    }

    [HttpPost("subscriptions/{subscriptionId:int}/renew")]
    public async Task<IActionResult> RenewSubscription(int subscriptionId, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(cancellationToken);
            await using (var renew = new SqlCommand(@"UPDATE s SET RenewalDate=DATEADD(month,CASE s.PlanTier WHEN N'Starter' THEN 1 WHEN N'Growth' THEN 6 WHEN N'Enterprise' THEN 12 ELSE 1 END,CASE WHEN s.RenewalDate<CONVERT(date,GETDATE()) THEN CONVERT(date,GETDATE()) ELSE s.RenewalDate END),BillingCycle=CASE s.PlanTier WHEN N'Starter' THEN N'1 Month' WHEN N'Growth' THEN N'6 Months' WHEN N'Enterprise' THEN N'1 Year' ELSE s.BillingCycle END,SeatLimit=p.SeatLimit,BillingStatus=N'Active' FROM dbo.Subscriptions s LEFT JOIN dbo.SubscriptionPlans p ON p.PlanTier=s.PlanTier WHERE s.SubscriptionId=@Id AND s.BillingStatus<>N'Cancelled';", context.Connection, (SqlTransaction)transaction))
            {
                Add(renew, "@Id", SqlDbType.Int, subscriptionId);
                if (await renew.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The subscription cannot be renewed because it is missing or cancelled.");
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "SaaS Subscriptions", "Subscription renewed", "Renewed subscription ID " + subscriptionId.ToString(CultureInfo.InvariantCulture) + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Subscription renewed." });
        }
        catch (Exception exception) { return ServiceError(exception, "Subscription renewal failed"); }
    }

    [HttpDelete("subscriptions/{subscriptionId:int}")]
    public async Task<IActionResult> CancelSubscription(int subscriptionId, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(cancellationToken);
            await using (var cancel = new SqlCommand("UPDATE dbo.Subscriptions SET BillingStatus=N'Cancelled' WHERE SubscriptionId=@Id AND BillingStatus<>N'Cancelled';", context.Connection, (SqlTransaction)transaction))
            {
                Add(cancel, "@Id", SqlDbType.Int, subscriptionId);
                if (await cancel.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The subscription is missing or already cancelled.");
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "SaaS Subscriptions", "Subscription cancelled", "Cancelled subscription ID " + subscriptionId.ToString(CultureInfo.InvariantCulture) + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Subscription cancelled." });
        }
        catch (Exception exception) { return ServiceError(exception, "Subscription cancellation failed"); }
    }

    [HttpGet("policies")]
    public async Task<IActionResult> GetPolicies(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            const string sql = @"SELECT PolicyId,PolicyType,Version,Content,ContentFormat,Status,UpdatedBy,UpdatedAt
FROM dbo.PlatformPolicies ORDER BY PolicyType,CASE WHEN Status=N'Draft' THEN 0 ELSE 1 END,UpdatedAt DESC,PolicyId DESC;";
            await using var command = new SqlCommand(sql, context.Connection);
            return Ok(await ReadListAsync(command, r => new PolicyRecord { PolicyId = Integer(r, 0), PolicyType = Text(r, 1), Version = Text(r, 2), Content = Text(r, 3), ContentFormat = Text(r, 4), Status = Text(r, 5), UpdatedBy = Text(r, 6), UpdatedAt = NullableDate(r, 7) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Policy list service operation failed"); }
    }

    [HttpPost("policies/draft")]
    public async Task<IActionResult> SavePolicyDraft([FromBody] PolicyRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var policyType = NormalizePolicyType(request.PolicyType);
            ValidatePolicyContent(request);
            var contentFormat = NormalizePolicyFormat(request.ContentFormat);
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var publishedVersion = await FindLatestPolicyVersionAsync(context.Connection, (SqlTransaction)transaction, policyType, "Published", cancellationToken);
            var version = await FindLatestPolicyVersionAsync(context.Connection, (SqlTransaction)transaction, policyType, "Draft", cancellationToken);
            if (string.IsNullOrEmpty(version)) version = NextPolicyVersion(publishedVersion);
            int draftId;
            await using (var find = new SqlCommand("SELECT TOP (1) PolicyId FROM dbo.PlatformPolicies WITH(UPDLOCK,HOLDLOCK) WHERE PolicyType=@Type AND Status=N'Draft' ORDER BY UpdatedAt DESC,PolicyId DESC;", context.Connection, (SqlTransaction)transaction))
            {
                Add(find, "@Type", SqlDbType.NVarChar, policyType, 60);
                var existing = await find.ExecuteScalarAsync(cancellationToken);
                draftId = existing == null || existing == DBNull.Value ? 0 : Convert.ToInt32(existing, CultureInfo.InvariantCulture);
            }
            if (draftId == 0)
            {
                const string insert = @"INSERT dbo.PlatformPolicies(PolicyType,Version,Content,ContentFormat,Status,UpdatedBy,UpdatedAt)
VALUES(@Type,@Version,@Content,@Format,N'Draft',@Actor,SYSUTCDATETIME());";
                await using var command = new SqlCommand(insert, context.Connection, (SqlTransaction)transaction);
                AddPolicyParameters(command, policyType, version, request.Content.Trim(), contentFormat, context.Username);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            else
            {
                const string update = @"UPDATE dbo.PlatformPolicies SET Content=@Content,ContentFormat=@Format,UpdatedBy=@Actor,UpdatedAt=SYSUTCDATETIME()
WHERE PolicyId=@Id AND Status=N'Draft';";
                await using var command = new SqlCommand(update, context.Connection, (SqlTransaction)transaction);
                Add(command, "@Content", SqlDbType.NVarChar, request.Content.Trim(), -1); Add(command, "@Format", SqlDbType.NVarChar, contentFormat, 20);
                Add(command, "@Actor", SqlDbType.NVarChar, context.Username, 80); Add(command, "@Id", SqlDbType.Int, draftId);
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The policy draft changed before it could be saved. Reload and retry.");
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Platform Policies", "Policy draft saved", policyType + " draft " + version + " saved.", cancellationToken, "Recorded");
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Policy draft saved.", version, status = "Draft" });
        }
        catch (Exception exception) { return ServiceError(exception, "Policy draft could not be saved"); }
    }

    [HttpPost("policies")]
    public async Task<IActionResult> PublishPolicy([FromBody] PolicyRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var policyType = NormalizePolicyType(request.PolicyType);
            ValidatePolicyContent(request);
            var contentFormat = NormalizePolicyFormat(request.ContentFormat);
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var transaction = await context.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var latestPublished = await FindLatestPolicyVersionAsync(context.Connection, (SqlTransaction)transaction, policyType, "Published", cancellationToken);
            var draftVersion = await FindLatestPolicyVersionAsync(context.Connection, (SqlTransaction)transaction, policyType, "Draft", cancellationToken);
            var version = string.IsNullOrEmpty(draftVersion) ? NextPolicyVersion(latestPublished) : draftVersion;
            int draftId;
            await using (var find = new SqlCommand("SELECT TOP (1) PolicyId FROM dbo.PlatformPolicies WITH(UPDLOCK,HOLDLOCK) WHERE PolicyType=@Type AND Status=N'Draft' ORDER BY UpdatedAt DESC,PolicyId DESC;", context.Connection, (SqlTransaction)transaction))
            {
                Add(find, "@Type", SqlDbType.NVarChar, policyType, 60);
                var existing = await find.ExecuteScalarAsync(cancellationToken);
                draftId = existing == null || existing == DBNull.Value ? 0 : Convert.ToInt32(existing, CultureInfo.InvariantCulture);
            }
            if (draftId > 0)
            {
                const string publishDraft = @"UPDATE dbo.PlatformPolicies SET Content=@Content,ContentFormat=@Format,Status=N'Published',UpdatedBy=@Actor,UpdatedAt=SYSUTCDATETIME()
WHERE PolicyId=@Id AND Status=N'Draft';";
                await using var command = new SqlCommand(publishDraft, context.Connection, (SqlTransaction)transaction);
                Add(command, "@Content", SqlDbType.NVarChar, request.Content.Trim(), -1); Add(command, "@Format", SqlDbType.NVarChar, contentFormat, 20);
                Add(command, "@Actor", SqlDbType.NVarChar, context.Username, 80); Add(command, "@Id", SqlDbType.Int, draftId);
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) throw new InvalidOperationException("The policy draft changed before it could be published. Reload and retry.");
            }
            else
            {
                const string insert = @"INSERT dbo.PlatformPolicies(PolicyType,Version,Content,ContentFormat,Status,UpdatedBy,UpdatedAt)
VALUES(@Type,@Version,@Content,@Format,N'Published',@Actor,SYSUTCDATETIME());";
                await using var command = new SqlCommand(insert, context.Connection, (SqlTransaction)transaction);
                AddPolicyParameters(command, policyType, version, request.Content.Trim(), contentFormat, context.Username);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await AddAuditAsync(context.Connection, (SqlTransaction)transaction, context, "Platform Policies", "Policy published", policyType + " published as version " + version + ".", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = "Policy published.", version });
        }
        catch (Exception exception) { return ServiceError(exception, "Policy publication failed"); }
    }

    [HttpGet("health")]
    public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            var overview = await GetOverviewAsync(context.Connection, cancellationToken);
            var files = new List<DatabaseFileRecord>();
            await using (var command = new SqlCommand("SELECT DB_NAME(),physical_name,CAST(size*8.0/1024 AS DECIMAL(12,2)) FROM sys.database_files WHERE type_desc=N'ROWS' ORDER BY file_id;", context.Connection))
                files = await ReadListAsync(command, r => new DatabaseFileRecord { DatabaseName = Text(r, 0), DatabaseFile = Text(r, 1), SizeMb = Decimal(r, 2) }, cancellationToken);
            await using var countsCommand = new SqlCommand("SELECT t.name,SUM(p.rows) FROM sys.tables t INNER JOIN sys.partitions p ON p.object_id=t.object_id WHERE p.index_id IN(0,1) GROUP BY t.name ORDER BY t.name;", context.Connection);
            var counts = await ReadListAsync(countsCommand, r => new TableCountRecord { TableName = Text(r, 0), RowCount = Convert.ToInt64(r.GetValue(1), CultureInfo.InvariantCulture) }, cancellationToken);
            var nodes = await GetDatabaseNodesAsync(context.Connection, overview.LastCloudSync, cancellationToken);
            var latencies = nodes.Where(node => node.LatencyMs.HasValue).Select(node => node.LatencyMs.GetValueOrDefault()).OrderBy(value => value).ToArray();
            var branchNodes = nodes.Where(node => node.Role == "Branch Endpoint").ToList();
            var peakBranch = branchNodes.Where(node => node.LatencyMs.HasValue).OrderByDescending(node => node.LatencyMs).FirstOrDefault();
            var medianLatency = Percentile(latencies, 0.50);
            var p95Latency = Percentile(latencies, 0.95);
            var databaseSizeMb = (long)Math.Ceiling(files.Sum(file => file.SizeMb));
            var backup = await GetLatestBackupAsync(context.Connection, cancellationToken);
            return Ok(new { overview, files, tableCounts = counts, nodes, medianLatencyMs = medianLatency, p95LatencyMs = p95Latency, peakBranchName = peakBranch?.Node ?? string.Empty, peakBranchLatencyMs = peakBranch?.LatencyMs ?? 0, databaseSizeMb, backup });
        }
        catch (Exception exception) { return ServiceError(exception, "Database health service operation failed"); }
    }

    [HttpGet("health/backup/export")]
    public async Task<IActionResult> ExportDatabaseSnapshot(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            var snapshot = await CreateDatabaseSnapshotAsync(context.Connection, cancellationToken);
            var fileName = "PrintCraft-Snapshot-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".json";
            Response.Headers["X-PrintCraft-Row-Count"] = snapshot.RowCount.ToString(CultureInfo.InvariantCulture);
            return File(snapshot.Content, "application/json; charset=utf-8", fileName);
        }
        catch (Exception exception) { return ServiceError(exception, "Database snapshot export failed"); }
    }

    [HttpPost("health/backup/record")]
    public async Task<IActionResult> RecordDatabaseSnapshot([FromBody] BackupExportRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.FileName) || request.FileName.Length > 150 || request.FileName.Contains(';'))
                throw new ArgumentException("A valid snapshot file name is required.");
            if (request.SizeBytes <= 0 || request.RowCount < 0 || request.Sha256 == null || request.Sha256.Length != 64 || request.Sha256.Any(character => !Uri.IsHexDigit(character)))
                throw new ArgumentException("The snapshot size, row count, or SHA-256 checksum is invalid.");
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            var details = "File=" + request.FileName + "; SizeBytes=" + request.SizeBytes.ToString(CultureInfo.InvariantCulture) + "; Rows=" + request.RowCount.ToString(CultureInfo.InvariantCulture) + "; SHA256=" + request.Sha256.ToUpperInvariant();
            await AddAuditAsync(context.Connection, null, context, "Cloud Sync", "Backup exported", details, cancellationToken);
            return Ok(new { message = "Snapshot export recorded.", createdAt = DateTime.UtcNow });
        }
        catch (Exception exception) { return ServiceError(exception, "Database snapshot record failed"); }
    }

    [HttpPost("health/integrity-check")]
    public async Task<IActionResult> RunIntegrityCheck(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using (var command = new SqlCommand("DBCC CHECKDB (" + QuoteIdentifier(context.Connection.Database) + ") WITH PHYSICAL_ONLY, NO_INFOMSGS;", context.Connection))
            {
                command.CommandTimeout = 120;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken)) { }
            }
            const string result = "Passed — DBCC CHECKDB physical-only completed.";
            await AddAuditAsync(context.Connection, null, context, "System", "Integrity check", result, cancellationToken);
            return Ok(new { result });
        }
        catch (Exception exception) { return ServiceError(exception, "Database integrity check failed"); }
    }

    [HttpGet("health/cloud-sync")]
    public async Task<IActionResult> GetCloudSyncStatus(CancellationToken cancellationToken)
    {
        try
        {
            await using (var context = await OpenSuperAdminContextAsync(cancellationToken)) { }
            var pairs = await GetCloudPairsAsync(cancellationToken);
            var probes = await Task.WhenAll(pairs.Select(pair => ProbeCloudSyncPairAsync(pair, cancellationToken)));
            return Ok(probes);
        }
        catch (Exception exception) { return ServiceError(exception, "Cloud synchronization status failed"); }
    }

    private static async Task<CloudSyncPairStatus> ProbeCloudSyncPairAsync(CloudSyncPair pair, CancellationToken cancellationToken)
    {
        var status = new CloudSyncPairStatus { Pair = pair.Name, LocalDatabase = pair.LocalDatabase, CloudDatabase = pair.CloudDatabase };
        var localProbe = TryCountAllowedRowsAsync(pair.LocalConnectionString, pair.Tables, cancellationToken);
        var cloudProbe = ProbeCloudRowsAsync(pair, cancellationToken);
        await Task.WhenAll(localProbe, cloudProbe);

        var local = await localProbe;
        var cloud = await cloudProbe;
        status.LocalRows = local.Rows;
        status.CloudRows = cloud.Rows;
        status.Health = cloud.Health;
        var diagnostics = new[]
        {
            string.IsNullOrWhiteSpace(local.Diagnostic) ? null : "Local: " + local.Diagnostic,
            cloud.Diagnostic
        }.Where(diagnostic => !string.IsNullOrWhiteSpace(diagnostic));
        status.Diagnostic = string.Join(Environment.NewLine, diagnostics);
        return status;
    }

    private static async Task<(long? Rows, string? Diagnostic)> TryCountAllowedRowsAsync(string connectionString, (string Table, string Key)[] tables, CancellationToken cancellationToken)
    {
        try
        {
            return (await CountAllowedRowsAsync(connectionString, tables, cancellationToken), null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is SqlException or InvalidOperationException or TimeoutException or ArgumentException or OperationCanceledException or System.IO.IOException or System.Net.Sockets.SocketException or System.Security.Authentication.AuthenticationException)
        {
            return (null, exception.Message);
        }
    }

    private static async Task<(long? Rows, string Health, string? Diagnostic)> ProbeCloudRowsAsync(CloudSyncPair pair, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pair.CloudConnectionString))
            return (null, "Not configured", "Configure CloudBackupConnections:" + pair.ConfigurationKey + " using an environment variable or development secret store.");

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        using var linkedToken = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            var builder = new SqlConnectionStringBuilder(pair.CloudConnectionString)
            {
                ConnectTimeout = 4,
                Encrypt = true,
                TrustServerCertificate = true,
                PersistSecurityInfo = false
            };
            var rows = await CountAllowedRowsAsync(builder.ConnectionString, pair.Tables, linkedToken.Token);
            return (rows, "Connected", null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is SqlException or InvalidOperationException or TimeoutException or ArgumentException or OperationCanceledException or System.IO.IOException or System.Net.Sockets.SocketException or System.Security.Authentication.AuthenticationException)
        {
            return (null, "Offline / Timeout", exception.Message);
        }
    }

    [HttpPost("health/sync")]
    public Task<IActionResult> PushToCloud(CancellationToken cancellationToken) => SynchronizeCloudPairsAsync(false, cancellationToken);

    [HttpPost("health/sync/pull")]
    public Task<IActionResult> PullFromCloud(CancellationToken cancellationToken) => SynchronizeCloudPairsAsync(true, cancellationToken);

    private async Task<IActionResult> SynchronizeCloudPairsAsync(bool pull, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            var pairs = await GetCloudPairsAsync(cancellationToken);
            var totalRows = 0;
            foreach (var pair in pairs)
            {
                if (string.IsNullOrWhiteSpace(pair.CloudConnectionString))
                    throw new InvalidOperationException("CloudBackupConnections:" + pair.ConfigurationKey + " is not configured.");
                var source = pull ? pair.CloudConnectionString : pair.LocalConnectionString;
                var destination = pull ? pair.LocalConnectionString : pair.CloudConnectionString;
                totalRows += await SynchronizeDatabaseAsync(source, destination, pair.Tables, deleteMissingRows: false, cancellationToken: cancellationToken);
            }
            var action = pull ? "Pull completed" : "Push completed";
            await AddAuditAsync(context.Connection, null, context, "Cloud Sync", action, "All configured database pairs processed. Rows processed: " + totalRows.ToString("N0", CultureInfo.InvariantCulture) + ".", cancellationToken);
            return Ok(new { rowsProcessed = totalRows, message = action + " for all configured database pairs." });
        }
        catch (Exception exception) { return ServiceError(exception, pull ? "Cloud pull failed" : "Cloud push failed"); }
    }

    private async Task<List<CloudSyncPair>> GetCloudPairsAsync(CancellationToken cancellationToken)
    {
        var master = DatabaseBootstrapper.BuildMasterConnectionString(configuration.GetConnectionString("PrintCraft_local"));
        var tenantTables = GetTenantSyncTables();
        var pairs = new List<CloudSyncPair>
        {
            CreateCloudPair("PrintCraft_Local <-> " + GetMasterCloudKey(), "PrintCraft_Local", GetMasterCloudKey(), GetMasterCloudKey(), master, GetMasterSyncTables())
        };
        for (var companyId = 1; companyId <= 3; companyId++)
        {
            var local = DatabaseBootstrapper.ResolveTenantConnectionString(master, companyId);
            var resolvedDatabase = new SqlConnectionStringBuilder(local).InitialCatalog;
            var localDatabase = GetExpectedTenantDatabaseName(companyId);
            if (!string.Equals(resolvedDatabase, localDatabase, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Company " + companyId.ToString(CultureInfo.InvariantCulture) + " is routed to unexpected local database '" + resolvedDatabase + "'; expected '" + localDatabase + "'. No cloud sync was started.");
            var cloudKey = companyId == 1 ? "TenantA_Cloud" : companyId == 2 ? "TenantB_Cloud" : "TenantC_Cloud";
            pairs.Add(CreateCloudPair(localDatabase + " <-> " + cloudKey, localDatabase, cloudKey, cloudKey, local, tenantTables));
        }
        cancellationToken.ThrowIfCancellationRequested();
        return pairs;
    }

    private string GetMasterCloudKey() => string.IsNullOrWhiteSpace(configuration["CloudBackupConnections:MasterCrm_Cloud"]) ? "Master_Cloud" : "MasterCrm_Cloud";

    private static string GetExpectedTenantDatabaseName(int companyId) => companyId switch
    {
        1 => "TenantA_Local",
        2 => "tenantB_local",
        3 => "tenantC_local",
        _ => throw new ArgumentOutOfRangeException(nameof(companyId))
    };

    private CloudSyncPair CreateCloudPair(string name, string localDatabase, string cloudDatabase, string configurationKey, string localConnectionString, (string Table, string Key)[] tables)
    {
        var cloudConnectionString = configuration["CloudBackupConnections:" + configurationKey];
        if (!string.IsNullOrWhiteSpace(cloudConnectionString))
        {
            var builder = new SqlConnectionStringBuilder(cloudConnectionString) { ConnectTimeout = 5, Encrypt = true, TrustServerCertificate = true, PersistSecurityInfo = false };
            cloudConnectionString = builder.ConnectionString;
            cloudDatabase = builder.InitialCatalog;
        }
        return new CloudSyncPair(name, localDatabase, cloudDatabase, configurationKey, localConnectionString, cloudConnectionString, tables);
    }

    internal static (string Table, string Key)[] GetMasterSyncTables() => new[]
    {
        ("Companies", "CompanyId"), ("Devices", "DeviceId"), ("CompanyDatabases", "CompanyDatabaseId")
    };

    internal static (string Table, string Key)[] GetTenantSyncTables() => new[]
    {
        ("Branches","BranchId"),("Suppliers","SupplierId"),("Users","UserId"),("StaffUsers","StaffUserId"),("Clients","ClientId"),("Materials","MaterialId"),("MaterialStockBatches","BatchId"),("Promos","PromoId"),("ServiceCatalog","ServiceId"),("ClientTiers","TierId"),("LoyaltyTiers","LoyaltyTierId"),("Enquiries","EnquiryId"),("PrintOrders","PrintOrderId"),("MaterialOrderConsumptions","PrintOrderId"),("PaymentTransactions","PaymentTransactionId"),("Payments","PaymentId"),("MaterialMovements","MaterialMovementId"),("LoyaltyTransactions","LoyaltyTransactionId"),("FeedbackComplaints","FeedbackId"),("Equipment","EquipmentId"),("VoidRefundRequests","RequestId"),("CustomerNotifications","NotificationId"),("BranchEquipmentStatus","EquipmentName"),("TransactionOverrideRequests","OverrideRequestId"),("BiRetentionActions","ActionId"),("Subscriptions","SubscriptionId"),("SubscriptionPlans","PlanId"),("PlatformPolicies","PolicyId"),("AuditLogs","LogId")
    };

    private static async Task<long> CountAllowedRowsAsync(string connectionString, (string Table, string Key)[] tables, CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = 4 };
        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        var allowedTables = string.Join(",", tables.Select(table => "N'" + table.Table.Replace("'", "''", StringComparison.Ordinal) + "'"));
        var sql = "SELECT COALESCE(SUM(CONVERT(bigint,stats.row_count)),0) FROM sys.dm_db_partition_stats AS stats INNER JOIN sys.tables AS tableInfo ON tableInfo.object_id=stats.object_id INNER JOIN sys.schemas AS schemaInfo ON schemaInfo.schema_id=tableInfo.schema_id WHERE schemaInfo.name=N'dbo' AND stats.index_id IN(0,1) AND tableInfo.name IN(" + allowedTables + ");";
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 4 };
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    [HttpGet("audit/filter-values")]
    public async Task<IActionResult> GetAuditFilterValues([FromQuery] string column, CancellationToken cancellationToken)
    {
        try
        {
            var field = column == "role" ? "UserRole" : column == "module" ? "Module" : throw new ArgumentException("Choose a supported audit filter.");
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT DISTINCT [" + field + "] FROM dbo.AuditLogs WHERE NULLIF([" + field + "],N'') IS NOT NULL ORDER BY [" + field + "];", context.Connection);
            return Ok(await ReadListAsync(command, r => Text(r, 0), cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Audit filter service operation failed"); }
    }

    [HttpGet("audit")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] string? role, [FromQuery] string? module, [FromQuery] string? period, [FromQuery] string? outcome, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 7, CancellationToken cancellationToken = default)
    {
        try
        {
            if (page < 1) throw new ArgumentException("Page must be greater than zero.");
            if (pageSize < 1 || pageSize > 2000) throw new ArgumentException("Page size must be from 1 to 2,000.");
            var selectedPeriod = string.IsNullOrWhiteSpace(period) ? "Last 7 days" : period.Trim();
            if (selectedPeriod is not ("Today" or "Last 7 days" or "Last 30 days" or "All time")) throw new ArgumentException("Choose Today, Last 7 days, Last 30 days, or All time.");
            var selectedOutcome = string.IsNullOrWhiteSpace(outcome) || outcome == "All outcomes" ? string.Empty : outcome.Trim();
            if (selectedOutcome.Length > 0 && selectedOutcome is not ("Success" or "Warning" or "Blocked" or "Recorded")) throw new ArgumentException("Choose a supported audit outcome.");
            var roleValues = AuditRoleValues(role);
            var moduleValues = AuditModuleValues(module);
            var pht = TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time");
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, pht);
            DateTime? fromUtc = selectedPeriod switch
            {
                "Today" => TimeZoneInfo.ConvertTimeToUtc(localNow.Date, pht),
                "Last 7 days" => TimeZoneInfo.ConvertTimeToUtc(localNow.Date.AddDays(-6), pht),
                "Last 30 days" => TimeZoneInfo.ConvertTimeToUtc(localNow.Date.AddDays(-29), pht),
                _ => null
            };
            DateTime? toUtcExclusive = selectedPeriod == "All time" ? null : TimeZoneInfo.ConvertTimeToUtc(localNow.Date.AddDays(1), pht);
            await using var context = await OpenSuperAdminContextAsync(cancellationToken);
            const string outcomeSql = @"CASE
WHEN Action LIKE N'%blocked%' OR Action LIKE N'%failed%' OR Action LIKE N'%denied%' OR Action LIKE N'%rejected%' THEN N'Blocked'
WHEN Action LIKE N'%warning%' OR Details LIKE N'%degraded%' OR Details LIKE N'%delayed%' THEN N'Warning'
WHEN Outcome IN(N'Success',N'Warning',N'Blocked',N'Recorded') THEN Outcome
ELSE N'Recorded' END";
            var where = "WHERE " + AuditFilterPredicate("UserRole", roleValues, "Role") + " AND " + AuditFilterPredicate("Module", moduleValues, "Module") + " AND (@FromUtc IS NULL OR CreatedAt>=@FromUtc) AND (@ToUtc IS NULL OR CreatedAt<@ToUtc) AND (@Search=N'' OR Username LIKE @Like OR Module LIKE @Like OR Action LIKE @Like OR Details LIKE @Like OR CONVERT(NVARCHAR(20),LogId) LIKE @Like) AND (@Outcome=N'' OR (" + outcomeSql + ")=@Outcome)";
            var totalSql = "SELECT COUNT(1) FROM dbo.AuditLogs " + where + ";";
            await using var countCommand = new SqlCommand(totalSql, context.Connection);
            AddAuditFilters(countCommand, roleValues, moduleValues, fromUtc, toUtcExclusive, selectedOutcome, search);
            var totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
            var offset = (int)Math.Min(int.MaxValue, (long)(page - 1) * pageSize);
            var sql = "SELECT LogId,UserRole,Username,Module,Action,Details," + outcomeSql + @" AS Outcome,CreatedAt FROM dbo.AuditLogs " + where + @" ORDER BY CreatedAt DESC,LogId DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            await using var command = new SqlCommand(sql, context.Connection);
            AddAuditFilters(command, roleValues, moduleValues, fromUtc, toUtcExclusive, selectedOutcome, search);
            Add(command, "@Offset", SqlDbType.Int, offset); Add(command, "@PageSize", SqlDbType.Int, pageSize);
            var rows = await ReadListAsync(command, r => new AuditRecord { LogId = Integer(r, 0), UserRole = Text(r, 1), Username = Text(r, 2), Module = Text(r, 3), Action = Text(r, 4), Details = Text(r, 5), Outcome = Text(r, 6), CreatedAt = NullableDate(r, 7) }, cancellationToken);
            return Ok(new AuditPageRecord { Rows = rows, TotalCount = totalCount, Page = page, PageSize = pageSize });
        }
        catch (Exception exception) { return ServiceError(exception, "Audit log service operation failed"); }
    }

    private static List<string> AuditRoleValues(string? role) => role switch
    {
        "SuperAdmin" => new List<string> { "Super Admin", "SuperAdmin" },
        "Branch Manager" => new List<string> { "Manager", "BranchManager", "Branch Manager" },
        "Front Desk" => new List<string> { "Front Desk", "FrontDesk" },
        "System" => new List<string> { "System", "Unknown" },
        "Admin" or "Production" => new List<string> { role },
        _ => new List<string>()
    };

    private static List<string> AuditModuleValues(string? module) => module switch
    {
        "Authentication" => new List<string> { "Authentication", "Security" },
        "Credentials" => new List<string> { "Admin Credentials", "Staff & Performance" },
        "Subscriptions" => new List<string> { "SaaS Subscriptions" },
        "Policies" => new List<string> { "Platform Policies" },
        "Cloud & DB" => new List<string> { "Cloud Sync", "System" },
        "Admin Catalog" => new List<string> { "Suppliers & Costs", "Promos & Discounts", "Service Catalog", "Client Tiers", "Loyalty Program" },
        "Voids & Refunds" => new List<string> { "Voids & Refunds" },
        _ => new List<string>()
    };

    private static string AuditFilterPredicate(string columnName, IReadOnlyList<string> values, string parameterPrefix)
    {
        if (values.Count == 0) return "1=1";
        return "(" + string.Join(" OR ", Enumerable.Range(0, values.Count).Select(index => columnName + "=@" + parameterPrefix + index.ToString(CultureInfo.InvariantCulture))) + ")";
    }

    private static void AddAuditFilters(SqlCommand command, IReadOnlyList<string> roles, IReadOnlyList<string> modules, DateTime? fromUtc, DateTime? toUtcExclusive, string outcome, string? search)
    {
        for (var index = 0; index < roles.Count; index++) Add(command, "@Role" + index.ToString(CultureInfo.InvariantCulture), SqlDbType.NVarChar, roles[index], 30);
        for (var index = 0; index < modules.Count; index++) Add(command, "@Module" + index.ToString(CultureInfo.InvariantCulture), SqlDbType.NVarChar, modules[index], 60);
        Add(command, "@FromUtc", SqlDbType.DateTime2, fromUtc); Add(command, "@ToUtc", SqlDbType.DateTime2, toUtcExclusive);
        var query = (search ?? string.Empty).Trim(); Add(command, "@Search", SqlDbType.NVarChar, query, 200); Add(command, "@Like", SqlDbType.NVarChar, query.Length == 0 ? string.Empty : "%" + query + "%", 402);
        Add(command, "@Outcome", SqlDbType.NVarChar, outcome, 20);
    }

    private async Task<List<DatabaseNodeRecord>> GetDatabaseNodesAsync(SqlConnection primaryConnection, DateTime? lastCloudSync, CancellationToken cancellationToken)
    {
        var nodes = new List<DatabaseNodeRecord>();
        var localProbe = await ProbeDatabaseAsync(primaryConnection, cancellationToken);
        nodes.Add(new DatabaseNodeRecord { Node = "Local tenant SQL", Region = "Primary", Role = "Primary", LastHeartbeat = localProbe.Heartbeat, Health = "Healthy", LatencyMs = localProbe.LatencyMs });

        const string branchSql = "SELECT BranchId,BranchName,City FROM dbo.Branches WHERE Status=N'Active' ORDER BY BranchName;";
        await using (var branchesCommand = new SqlCommand(branchSql, primaryConnection))
        {
            var branches = await ReadListAsync(branchesCommand, reader => new BranchEndpointRecord { BranchId = Integer(reader, 0), BranchName = Text(reader, 1), City = Text(reader, 2) }, cancellationToken);
            foreach (var branch in branches)
            {
                try
                {
                    var stopwatch = Stopwatch.StartNew();
                    await using var branchCommand = new SqlCommand("SELECT SYSUTCDATETIME() FROM dbo.Branches WHERE BranchId=@BranchId AND Status=N'Active';", primaryConnection) { CommandTimeout = 5 };
                    Add(branchCommand, "@BranchId", SqlDbType.Int, branch.BranchId);
                    var result = await branchCommand.ExecuteScalarAsync(cancellationToken);
                    stopwatch.Stop();
                    var heartbeat = result == null || result == DBNull.Value ? (DateTime?)null : DateTime.SpecifyKind(Convert.ToDateTime(result, CultureInfo.InvariantCulture), DateTimeKind.Utc);
                    var lag = lastCloudSync.HasValue ? (int?)Math.Max(0, Math.Min(int.MaxValue, (DateTime.UtcNow - DateTime.SpecifyKind(lastCloudSync.Value, DateTimeKind.Utc)).TotalMilliseconds)) : null;
                    var isHealthy = heartbeat.HasValue && lag.HasValue && lag.Value <= 300000;
                    nodes.Add(new DatabaseNodeRecord { BranchId = branch.BranchId, Node = branch.BranchName, Region = branch.City, Role = "Branch Endpoint", ReplicaLagMs = lag, LastHeartbeat = heartbeat, Health = isHealthy ? "Healthy" : "Degraded", LatencyMs = heartbeat.HasValue ? Math.Max(1, (int)Math.Min(int.MaxValue, stopwatch.ElapsedMilliseconds)) : null });
                }
                catch (Exception exception) when (exception is SqlException or TimeoutException or InvalidOperationException)
                {
                    nodes.Add(new DatabaseNodeRecord { BranchId = branch.BranchId, Node = branch.BranchName, Region = branch.City, Role = "Branch Endpoint", Health = "Degraded" });
                }
            }
        }

        var masterCloudConnection = configuration["CloudBackupConnections:MasterCrm_Cloud"];
        var masterCloudName = "MasterCrm_Cloud";
        if (string.IsNullOrWhiteSpace(masterCloudConnection))
        {
            masterCloudConnection = configuration["CloudBackupConnections:Master_Cloud"];
            masterCloudName = "Master_Cloud";
        }
        var cloudTargets = new[]
        {
            (Name: masterCloudName, Region: "Cloud control", Connection: masterCloudConnection),
            (Name: "TenantA_Cloud", Region: "Tenant A cloud", Connection: configuration["CloudBackupConnections:TenantA_Cloud"]),
            (Name: "TenantB_Cloud", Region: "Tenant B cloud", Connection: configuration["CloudBackupConnections:TenantB_Cloud"]),
            (Name: "TenantC_Cloud", Region: "Tenant C cloud", Connection: configuration["CloudBackupConnections:TenantC_Cloud"])
        };
        foreach (var target in cloudTargets)
        {
            if (string.IsNullOrWhiteSpace(target.Connection)) continue;
            try
            {
                var connectionBuilder = new SqlConnectionStringBuilder(target.Connection) { ConnectTimeout = 5 };
                await using var connection = new SqlConnection(connectionBuilder.ConnectionString);
                await connection.OpenAsync(cancellationToken);
                var probe = await ProbeDatabaseAsync(connection, cancellationToken);
                var lag = lastCloudSync.HasValue
                    ? (int?)Math.Max(0, Math.Min(int.MaxValue, (DateTime.UtcNow - DateTime.SpecifyKind(lastCloudSync.Value, DateTimeKind.Utc)).TotalMilliseconds))
                    : null;
                nodes.Add(new DatabaseNodeRecord
                {
                    Node = target.Name,
                    Region = target.Region,
                    Role = "Read replica",
                    ReplicaLagMs = lag,
                    LastHeartbeat = probe.Heartbeat,
                    Health = lag.HasValue && lag.Value <= 300000 ? "Healthy" : "Degraded",
                    LatencyMs = probe.LatencyMs
                });
            }
            catch (Exception exception) when (exception is SqlException or TimeoutException or InvalidOperationException or ArgumentException)
            {
                nodes.Add(new DatabaseNodeRecord { Node = target.Name, Region = target.Region, Role = "Read replica", ReplicaLagMs = lastCloudSync.HasValue ? (int?)Math.Max(0, Math.Min(int.MaxValue, (DateTime.UtcNow - DateTime.SpecifyKind(lastCloudSync.Value, DateTimeKind.Utc)).TotalMilliseconds)) : null, Health = "Degraded" });
            }
        }
        return nodes;
    }

    private static async Task<BackupRecordRecord?> GetLatestBackupAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = "SELECT TOP(1) CreatedAt,Details FROM dbo.AuditLogs WHERE Module=N'Cloud Sync' AND Action=N'Backup exported' AND Outcome=N'Success' ORDER BY CreatedAt DESC,LogId DESC;";
        await using var command = new SqlCommand(sql, connection);
        var records = await ReadListAsync(command, reader => new { CreatedAt = NullableDate(reader, 0), Details = Text(reader, 1) }, cancellationToken);
        if (records.Count == 0) return null;
        var values = records[0].Details.Split(';').Select(part => part.Split(new[] { '=' }, 2)).Where(part => part.Length == 2).ToDictionary(part => part[0].Trim(), part => part[1].Trim(), StringComparer.OrdinalIgnoreCase);
        if (!values.TryGetValue("File", out var fileName) || !values.TryGetValue("SHA256", out var checksum) || !values.TryGetValue("SizeBytes", out var sizeText) || !values.TryGetValue("Rows", out var rowsText) ||
            !long.TryParse(sizeText, NumberStyles.None, CultureInfo.InvariantCulture, out var sizeBytes) || !long.TryParse(rowsText, NumberStyles.None, CultureInfo.InvariantCulture, out var rowCount))
            return null;
        return new BackupRecordRecord { FileName = fileName, CreatedAt = records[0].CreatedAt, SizeBytes = sizeBytes, RowCount = rowCount, Sha256 = checksum };
    }

    private static async Task<DatabaseSnapshot> CreateDatabaseSnapshotAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string tableSql = @"SELECT s.name,t.name FROM sys.tables t INNER JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name;";
        await using var tableCommand = new SqlCommand(tableSql, connection);
        var tables = await ReadListAsync(tableCommand, reader => new BranchTableRecord { Schema = Text(reader, 0), Name = Text(reader, 1) }, cancellationToken);
        using var output = new MemoryStream();
        using (var writer = new Utf8JsonWriter(output))
        {
            writer.WriteStartObject();
            writer.WriteString("format", "PrintCraft SQL JSON Snapshot v1");
            writer.WriteString("database", connection.Database);
            writer.WriteString("generatedAtUtc", DateTime.UtcNow);
            writer.WritePropertyName("tables");
            writer.WriteStartObject();
            long rowCount = 0;
            foreach (var table in tables)
            {
                writer.WritePropertyName(table.Schema + "." + table.Name);
                writer.WriteStartArray();
                await using var dataCommand = new SqlCommand("SELECT * FROM " + QuoteSqlIdentifier(table.Schema) + "." + QuoteSqlIdentifier(table.Name) + ";", connection) { CommandTimeout = 60 };
                await using var reader = await dataCommand.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    writer.WriteStartObject();
                    for (var index = 0; index < reader.FieldCount; index++)
                    {
                        writer.WritePropertyName(reader.GetName(index));
                        if (reader.IsDBNull(index)) writer.WriteNullValue();
                        else WriteSnapshotValue(writer, reader.GetValue(index));
                    }
                    writer.WriteEndObject();
                    rowCount++;
                }
                writer.WriteEndArray();
            }
            writer.WriteEndObject();
            writer.WriteNumber("rowsExported", rowCount);
            writer.WriteEndObject();
            await writer.FlushAsync(cancellationToken);
            return new DatabaseSnapshot(output.ToArray(), rowCount);
        }
    }

    private static string QuoteSqlIdentifier(string value) => "[" + value.Replace("]", "]]", StringComparison.Ordinal) + "]";

    private static void WriteSnapshotValue(Utf8JsonWriter writer, object value)
    {
        if (value is DateTime dateTime) writer.WriteStringValue(dateTime.ToString("O", CultureInfo.InvariantCulture));
        else if (value is DateTimeOffset dateTimeOffset) writer.WriteStringValue(dateTimeOffset.ToString("O", CultureInfo.InvariantCulture));
        else if (value is TimeSpan timeSpan) writer.WriteStringValue(timeSpan.ToString("c", CultureInfo.InvariantCulture));
        else if (value is byte[] bytes) writer.WriteBase64StringValue(bytes);
        else JsonSerializer.Serialize(writer, value, value.GetType());
    }

    private static async Task<(DateTime Heartbeat, int LatencyMs)> ProbeDatabaseAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        await using var command = new SqlCommand("SELECT SYSUTCDATETIME();", connection) { CommandTimeout = 5 };
        var value = await command.ExecuteScalarAsync(cancellationToken);
        stopwatch.Stop();
        var heartbeat = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
        return (DateTime.SpecifyKind(heartbeat, DateTimeKind.Utc), Math.Max(1, (int)Math.Min(int.MaxValue, stopwatch.ElapsedMilliseconds)));
    }

    private static int Percentile(int[] sortedValues, double percentile)
    {
        if (sortedValues.Length == 0) return 0;
        var index = Math.Clamp((int)Math.Ceiling(sortedValues.Length * percentile) - 1, 0, sortedValues.Length - 1);
        return sortedValues[index];
    }

    private static async Task<OverviewRecord> GetOverviewAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = @"WITH LastSync AS(SELECT MAX(CreatedAt) AS SyncedAt FROM dbo.AuditLogs WHERE Module=N'Cloud Sync' AND Action=N'Sync completed')
SELECT (SELECT COUNT(1) FROM dbo.Branches WHERE Status=N'Active'),(SELECT COUNT(1) FROM dbo.Branches),(SELECT COUNT(1) FROM dbo.Subscriptions WHERE BillingStatus IN(N'Active',N'Trial')),
ISNULL((SELECT SUM(TotalAmount) FROM dbo.PrintOrders),0),LastSync.SyncedAt,
(SELECT COUNT(1) FROM dbo.Clients WHERE LastSync.SyncedAt IS NULL OR CreatedAt>LastSync.SyncedAt)+
(SELECT COUNT(1) FROM dbo.Enquiries WHERE LastSync.SyncedAt IS NULL OR CreatedAt>LastSync.SyncedAt)+
(SELECT COUNT(1) FROM dbo.PrintOrders WHERE LastSync.SyncedAt IS NULL OR CreatedAt>LastSync.SyncedAt)+
(SELECT COUNT(1) FROM dbo.PaymentTransactions WHERE LastSync.SyncedAt IS NULL OR PaidAt>LastSync.SyncedAt)+
(SELECT COUNT(1) FROM dbo.FeedbackComplaints WHERE LastSync.SyncedAt IS NULL OR CreatedAt>LastSync.SyncedAt)+
(SELECT COUNT(1) FROM dbo.Users WHERE LastSync.SyncedAt IS NULL OR CreatedAt>LastSync.SyncedAt)+
(SELECT COUNT(1) FROM dbo.Equipment WHERE LastSync.SyncedAt IS NULL OR UpdatedAt>LastSync.SyncedAt)+
(SELECT COUNT(1) FROM dbo.PlatformPolicies WHERE LastSync.SyncedAt IS NULL OR UpdatedAt>LastSync.SyncedAt) FROM LastSync;";
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return new OverviewRecord();
        return new OverviewRecord { TotalBranches = Integer(reader, 0), RegisteredBranches = Integer(reader, 1), ActiveSubscriptions = Integer(reader, 2), PlatformGrossVolume = Decimal(reader, 3), LastCloudSync = NullableDate(reader, 4), PendingSyncRecords = Integer(reader, 5) };
    }

    private static async Task<List<BranchHealthRecord>> GetBranchHealthAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = @"WITH LastSync AS(SELECT MAX(CreatedAt) SyncedAt FROM dbo.AuditLogs WHERE Module=N'Cloud Sync' AND Action=N'Sync completed')
SELECT b.BranchId,b.BranchCode,b.BranchName,b.City,LastSync.SyncedAt,
CASE WHEN LastSync.SyncedAt IS NOT NULL AND DATEDIFF(MINUTE,LastSync.SyncedAt,SYSUTCDATETIME())<=5 THEN N'Healthy' ELSE N'Delayed' END,
CASE WHEN LastSync.SyncedAt IS NULL THEN NULL WHEN DATEDIFF_BIG(MILLISECOND,LastSync.SyncedAt,SYSUTCDATETIME())>2147483647 THEN 2147483647 ELSE CONVERT(int,DATEDIFF_BIG(MILLISECOND,LastSync.SyncedAt,SYSUTCDATETIME())) END
FROM dbo.Branches b CROSS JOIN LastSync WHERE b.Status=N'Active' ORDER BY b.BranchName;";
        await using var command = new SqlCommand(sql, connection);
        return await ReadListAsync(command, r => new BranchHealthRecord { BranchId = Integer(r, 0), BranchCode = Text(r, 1), BranchName = Text(r, 2), City = Text(r, 3), LastSync = NullableDate(r, 4), Health = Text(r, 5), LatencyMs = r.IsDBNull(6) ? (int?)null : Integer(r, 6) }, cancellationToken);
    }

    private static async Task<List<AuditRecord>> GetRecentActionsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = "SELECT TOP(8) LogId,UserRole,Username,Module,Action,Details,CreatedAt FROM dbo.AuditLogs WHERE UserRole=N'SuperAdmin' OR Module IN(N'Admin Credentials',N'SaaS Subscriptions',N'Platform Policies',N'Cloud Sync',N'Security') ORDER BY CreatedAt DESC,LogId DESC;";
        await using var command = new SqlCommand(sql, connection);
        return await ReadListAsync(command, r => new AuditRecord { LogId = Integer(r, 0), UserRole = Text(r, 1), Username = Text(r, 2), Module = Text(r, 3), Action = Text(r, 4), Details = Text(r, 5), CreatedAt = NullableDate(r, 6) }, cancellationToken);
    }

    private static async Task<int> GetExpiringSubscriptionsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.Subscriptions WHERE BillingStatus IN(N'Active',N'Trial') AND RenewalDate>=CONVERT(date,SYSUTCDATETIME()) AND RenewalDate<DATEADD(day,15,CONVERT(date,SYSUTCDATETIME()));";
        await using var command = new SqlCommand(sql, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<int> GetSecurityAlertCountAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.AuditLogs WHERE (Module=N'Security' OR Module=N'Authentication') AND (Action LIKE N'%Failed%' OR Action LIKE N'%Alert%' OR Action LIKE N'%Denied%') AND CreatedAt>=DATEADD(day,-30,SYSUTCDATETIME());";
        await using var command = new SqlCommand(sql, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<AnalyticsSummaryRecord> GetAnalyticsSummaryAsync(SqlConnection connection, DateTime from, DateTime to, DateTime previousFrom, DateTime previousTo, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"WITH CurrentOrders AS
(
 SELECT o.PrintOrderId,o.ClientId,o.TotalAmount,o.Quantity*COALESCE(m.UnitCost,0) MaterialCost
 FROM dbo.PrintOrders o LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId
 WHERE o.CreatedAt>=@From AND o.CreatedAt<@To AND ISNULL(o.IsArchived,0)=0 AND (@BranchId=0 OR o.BranchId=@BranchId)
), PreviousOrders AS
(
 SELECT o.PrintOrderId,o.Quantity*COALESCE(m.UnitCost,0) MaterialCost FROM dbo.PrintOrders o LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId WHERE o.CreatedAt>=@PreviousFrom AND o.CreatedAt<@PreviousTo AND ISNULL(o.IsArchived,0)=0 AND (@BranchId=0 OR o.BranchId=@BranchId)
)
SELECT ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND (@BranchId=0 OR o.BranchId=@BranchId)),0),
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE p.PaidAt>=@PreviousFrom AND p.PaidAt<@PreviousTo AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND (@BranchId=0 OR o.BranchId=@BranchId)),0),
(SELECT COUNT(1) FROM CurrentOrders),(SELECT COUNT(1) FROM PreviousOrders),
(SELECT COUNT(DISTINCT currentOrder.ClientId) FROM CurrentOrders currentOrder INNER JOIN dbo.Clients c ON c.ClientId=currentOrder.ClientId WHERE c.IsActive=1),(SELECT COUNT(DISTINCT o.ClientId) FROM dbo.PrintOrders o INNER JOIN dbo.Clients c ON c.ClientId=o.ClientId AND c.IsActive=1 WHERE o.CreatedAt>=@PreviousFrom AND o.CreatedAt<@PreviousTo AND ISNULL(o.IsArchived,0)=0 AND (@BranchId=0 OR o.BranchId=@BranchId)),
ISNULL((SELECT SUM(MaterialCost) FROM CurrentOrders),0),ISNULL((SELECT SUM(MaterialCost) FROM PreviousOrders),0);";
        await using var command = new SqlCommand(sql, connection);
        Add(command, "@From", SqlDbType.DateTime2, from); Add(command, "@To", SqlDbType.DateTime2, to);
        Add(command, "@PreviousFrom", SqlDbType.DateTime2, previousFrom); Add(command, "@PreviousTo", SqlDbType.DateTime2, previousTo);
        Add(command, "@BranchId", SqlDbType.Int, branchId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return new AnalyticsSummaryRecord();
        var revenue = Decimal(reader, 0); var previousRevenue = Decimal(reader, 1); var materialCost = Decimal(reader, 6); var previousMaterialCost = Decimal(reader, 7);
        return new AnalyticsSummaryRecord { Revenue = revenue, PreviousRevenue = previousRevenue, Orders = Integer(reader, 2), PreviousOrders = Integer(reader, 3), ActiveClients = Integer(reader, 4), PreviousActiveClients = Integer(reader, 5), MaterialCost = materialCost, GrossMarginPercent = revenue == 0 ? 0 : (revenue - materialCost) / revenue * 100m, PreviousGrossMarginPercent = previousRevenue == 0 ? 0 : (previousRevenue - previousMaterialCost) / previousRevenue * 100m };
    }

    private static async Task<List<AnalyticsRowRecord>> GetAnalyticsMonthlyRevenueAsync(SqlConnection connection, DateTime from, DateTime to, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT CONVERT(nvarchar(7),DATEFROMPARTS(YEAR(p.PaidAt),MONTH(p.PaidAt),1),120),b.BranchName,SUM(p.AmountPaid),COUNT(DISTINCT o.PrintOrderId)
FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId INNER JOIN dbo.Branches b ON b.BranchId=o.BranchId
WHERE p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0 AND ISNULL(o.IsArchived,0)=0 AND (@BranchId=0 OR b.BranchId=@BranchId)
GROUP BY DATEFROMPARTS(YEAR(p.PaidAt),MONTH(p.PaidAt),1),b.BranchName ORDER BY DATEFROMPARTS(YEAR(p.PaidAt),MONTH(p.PaidAt),1),b.BranchName;";
        return await QueryAnalyticsRowsAsync(connection, sql, from, to, branchId, (r) => new AnalyticsRowRecord { Label = Text(r, 0), Branch = Text(r, 1), Value = Decimal(r, 2), Orders = Integer(r, 3) }, cancellationToken);
    }

    private static async Task<List<AnalyticsRowRecord>> GetAnalyticsCategoryRevenueAsync(SqlConnection connection, DateTime from, DateTime to, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"WITH OrderFinancials AS
(
 SELECT o.PrintOrderId,o.BranchId,o.ProductCategory,o.Quantity*COALESCE(m.UnitCost,0) MaterialCost,
 ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0),0) Revenue
 FROM dbo.PrintOrders o LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId WHERE ISNULL(o.IsArchived,0)=0
)
SELECT ISNULL(NULLIF(LTRIM(RTRIM(ProductCategory)),N''),N'Uncategorized'),SUM(Revenue),COUNT(1),SUM(MaterialCost)
FROM OrderFinancials WHERE (@BranchId=0 OR BranchId=@BranchId) AND Revenue>0
GROUP BY ISNULL(NULLIF(LTRIM(RTRIM(ProductCategory)),N''),N'Uncategorized') ORDER BY SUM(Revenue) DESC;";
        return await QueryAnalyticsRowsAsync(connection, sql, from, to, branchId, (r) => new AnalyticsRowRecord { Label = Text(r, 0), Value = Decimal(r, 1), Orders = Integer(r, 2), MaterialCost = Decimal(r, 3) }, cancellationToken);
    }

    private static async Task<List<AnalyticsRowRecord>> GetAnalyticsBranchRevenueAsync(SqlConnection connection, DateTime from, DateTime to, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"WITH OrderFinancials AS
(
 SELECT o.PrintOrderId,o.BranchId,o.ClientId,CASE WHEN o.CreatedAt>=@From AND o.CreatedAt<@To THEN 1 ELSE 0 END OrderInPeriod,CASE WHEN o.CreatedAt>=@From AND o.CreatedAt<@To THEN o.Quantity*COALESCE(m.UnitCost,0) ELSE 0 END MaterialCost,
 ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded') AND ISNULL(p.IsArchived,0)=0),0) Revenue
 FROM dbo.PrintOrders o LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId WHERE ISNULL(o.IsArchived,0)=0 AND (o.CreatedAt>=@From AND o.CreatedAt<@To OR EXISTS(SELECT 1 FROM dbo.PaymentTransactions p WHERE p.PrintOrderId=o.PrintOrderId AND p.PaidAt>=@From AND p.PaidAt<@To))
)
SELECT b.BranchName,ISNULL(SUM(o.Revenue),0),COUNT(DISTINCT CASE WHEN o.OrderInPeriod=1 THEN o.PrintOrderId END),COUNT(DISTINCT CASE WHEN o.OrderInPeriod=1 AND c.IsActive=1 THEN o.ClientId END),ISNULL(SUM(o.MaterialCost),0)
FROM dbo.Branches b LEFT JOIN OrderFinancials o ON o.BranchId=b.BranchId LEFT JOIN dbo.Clients c ON c.ClientId=o.ClientId WHERE (@BranchId=0 OR b.BranchId=@BranchId)
GROUP BY b.BranchId,b.BranchName ORDER BY ISNULL(SUM(o.Revenue),0) DESC,b.BranchName;";
        return await QueryAnalyticsRowsAsync(connection, sql, from, to, branchId, (r) => new AnalyticsRowRecord { Label = Text(r, 0), Value = Decimal(r, 1), Orders = Integer(r, 2), Clients = Integer(r, 3), MaterialCost = Decimal(r, 4) }, cancellationToken);
    }

    private static async Task<List<AnalyticsRowRecord>> GetAnalyticsOrderPipelineAsync(SqlConnection connection, DateTime from, DateTime to, int branchId, CancellationToken cancellationToken)
    {
        const string sql = @"WITH Stages AS
(
 SELECT CASE WHEN o.Status=N'Completed' OR o.ProductionStatus=N'Completed' THEN N'Completed'
 WHEN COALESCE(NULLIF(o.ProductionStatus,N''),o.Status) IN(N'Ready for Pickup',N'Ready') THEN N'Ready for pickup'
 WHEN COALESCE(NULLIF(o.ProductionStatus,N''),o.Status) IN(N'Printing',N'In Production',N'In Progress') THEN N'In production' ELSE N'Received' END Stage
 FROM dbo.PrintOrders o WHERE o.CreatedAt>=@From AND o.CreatedAt<@To AND ISNULL(o.IsArchived,0)=0 AND (@BranchId=0 OR o.BranchId=@BranchId)
), StageCounts AS(SELECT Stage,COUNT(1) Orders FROM Stages GROUP BY Stage), RequiredStages AS
(SELECT N'Received' Stage,1 Sort UNION ALL SELECT N'In production',2 UNION ALL SELECT N'Ready for pickup',3 UNION ALL SELECT N'Completed',4)
SELECT RequiredStages.Stage,ISNULL(StageCounts.Orders,0) FROM RequiredStages LEFT JOIN StageCounts ON StageCounts.Stage=RequiredStages.Stage ORDER BY RequiredStages.Sort;";
        return await QueryAnalyticsRowsAsync(connection, sql, from, to, branchId, (r) => new AnalyticsRowRecord { Label = Text(r, 0), Orders = Integer(r, 1) }, cancellationToken);
    }

    private static async Task<List<AnalyticsRowRecord>> QueryAnalyticsRowsAsync(SqlConnection connection, string sql, DateTime from, DateTime to, int branchId, Func<SqlDataReader, AnalyticsRowRecord> map, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection);
        Add(command, "@From", SqlDbType.DateTime2, from); Add(command, "@To", SqlDbType.DateTime2, to); Add(command, "@BranchId", SqlDbType.Int, branchId);
        return await ReadListAsync(command, map, cancellationToken);
    }

    private static async Task<List<RevenueRecord>> GetRevenueCollectionsAsync(SqlConnection connection, DateTime from, int months, CancellationToken cancellationToken)
    {
        const string sql = @"WITH Months AS(SELECT 0 AS MonthOffset UNION ALL SELECT MonthOffset+1 FROM Months WHERE MonthOffset<@MonthCount-1)
SELECT LEFT(DATENAME(month,DATEADD(month,m.MonthOffset,@FromDate)),3),
ISNULL((SELECT SUM(p.AmountPaid) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE p.PaidAt>=DATEADD(month,m.MonthOffset,@FromDate) AND p.PaidAt<DATEADD(month,m.MonthOffset+1,@FromDate) AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0),
ISNULL((SELECT SUM(p.BalanceRemaining) FROM dbo.PaymentTransactions p INNER JOIN dbo.PrintOrders o ON o.PrintOrderId=p.PrintOrderId WHERE p.PaidAt>=DATEADD(month,m.MonthOffset,@FromDate) AND p.PaidAt<DATEADD(month,m.MonthOffset+1,@FromDate) AND ISNULL(p.InvoiceStatus,N'') NOT IN(N'Voided',N'Refunded')),0)
FROM Months m ORDER BY m.MonthOffset OPTION(MAXRECURSION 12);";
        await using var command = new SqlCommand(sql, connection); Add(command, "@FromDate", SqlDbType.Date, from); Add(command, "@MonthCount", SqlDbType.Int, months);
        return await ReadListAsync(command, r => new RevenueRecord { Label = Text(r, 0), Paid = Decimal(r, 1), Unpaid = Decimal(r, 2) }, cancellationToken);
    }

    private static async Task<List<BranchComparisonRecord>> GetBranchComparisonAsync(SqlConnection connection, DateTime from, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT b.BranchName,ISNULL(SUM(o.TotalAmount),0),ISNULL(SUM(m.UnitCost*o.Quantity),0),ISNULL(SUM(o.TotalAmount-m.UnitCost*o.Quantity),0)
FROM dbo.Branches b LEFT JOIN dbo.PrintOrders o ON o.BranchId=b.BranchId AND o.CreatedAt>=@FromDate LEFT JOIN dbo.Materials m ON m.MaterialId=o.MaterialId
WHERE b.Status=N'Active' GROUP BY b.BranchId,b.BranchName ORDER BY SUM(ISNULL(o.TotalAmount,0)) DESC,b.BranchName;";
        await using var command = new SqlCommand(sql, connection); Add(command, "@FromDate", SqlDbType.DateTime2, from);
        return await ReadListAsync(command, r => new BranchComparisonRecord { Label = Text(r, 0), Revenue = Decimal(r, 1), MaterialCost = Decimal(r, 2), Margin = Decimal(r, 3) }, cancellationToken);
    }

    private static async Task<List<LabelValueRecord>> GetServiceVolumeAsync(SqlConnection connection, DateTime from, CancellationToken cancellationToken)
    {
        const string sql = @"WITH Categories AS(SELECT 1 SortOrder,N'Digital' Label UNION ALL SELECT 2,N'Large fmt.' UNION ALL SELECT 3,N'Offset' UNION ALL SELECT 4,N'Finishing'),
Volumes AS(SELECT CASE WHEN ProductCategory LIKE N'%Digital%' OR ProductCategory LIKE N'%Sticker%' OR ProductCategory LIKE N'%Photo%' THEN N'Digital' WHEN ProductCategory LIKE N'%Tarpaulin%' OR ProductCategory LIKE N'%Banner%' OR ProductCategory LIKE N'%Large%' THEN N'Large fmt.' WHEN ProductCategory LIKE N'%Offset%' OR ProductCategory LIKE N'%Brochure%' THEN N'Offset' ELSE N'Finishing' END Label,COUNT(1) Value FROM dbo.PrintOrders WHERE CreatedAt>=@FromDate GROUP BY CASE WHEN ProductCategory LIKE N'%Digital%' OR ProductCategory LIKE N'%Sticker%' OR ProductCategory LIKE N'%Photo%' THEN N'Digital' WHEN ProductCategory LIKE N'%Tarpaulin%' OR ProductCategory LIKE N'%Banner%' OR ProductCategory LIKE N'%Large%' THEN N'Large fmt.' WHEN ProductCategory LIKE N'%Offset%' OR ProductCategory LIKE N'%Brochure%' THEN N'Offset' ELSE N'Finishing' END)
SELECT c.Label,ISNULL(v.Value,0) FROM Categories c LEFT JOIN Volumes v ON v.Label=c.Label ORDER BY c.SortOrder;";
        await using var command = new SqlCommand(sql, connection); Add(command, "@FromDate", SqlDbType.DateTime2, from);
        return await ReadListAsync(command, r => new LabelValueRecord { Label = Text(r, 0), Value = Integer(r, 1) }, cancellationToken);
    }

    private static async Task<List<LabelValueRecord>> GetQuoteFunnelAsync(SqlConnection connection, DateTime from, CancellationToken cancellationToken)
    {
        const string sql = @"WITH Stages AS(SELECT 1 SortOrder,N'Issued' Label,1 Threshold UNION ALL SELECT 2,N'Qualified',2 UNION ALL SELECT 3,N'Accepted',3 UNION ALL SELECT 4,N'Won',4),
EnquiryStages AS(SELECT CASE WHEN Status=N'Converted' THEN 4 WHEN Status IN(N'Accepted',N'Approved') THEN 3 WHEN Status IN(N'Quoted',N'Quote Sent',N'Follow-Up',N'Follow Up') THEN 2 ELSE 1 END Stage FROM dbo.Enquiries WHERE IsArchived=0 AND CreatedAt>=@FromDate)
SELECT s.Label,COUNT(es.Stage) FROM Stages s LEFT JOIN EnquiryStages es ON es.Stage>=s.Threshold GROUP BY s.SortOrder,s.Label ORDER BY s.SortOrder;";
        await using var command = new SqlCommand(sql, connection); Add(command, "@FromDate", SqlDbType.DateTime2, from);
        return await ReadListAsync(command, r => new LabelValueRecord { Label = Text(r, 0), Value = Integer(r, 1) }, cancellationToken);
    }

    private static void ValidateCredential(CredentialRequest request, bool requirePassword)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length > 80) throw new ArgumentException("Username is required and must be 80 characters or fewer.");
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 120) throw new ArgumentException("Full name is required and must be 120 characters or fewer.");
        if (string.IsNullOrWhiteSpace(request.EmailAddress) || request.EmailAddress.Trim().Length > 150 || !request.EmailAddress.Contains('@')) throw new ArgumentException("Enter a valid work email address up to 150 characters.");
        if (request.Role is not ("Admin" or "Branch Manager" or "Production" or "Front Desk")) throw new ArgumentException("Choose Admin, Branch Manager, Production, or Front Desk.");
        if (requirePassword && (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)) throw new ArgumentException("A temporary password of at least 8 characters is required.");
        if ((request.Password ?? string.Empty).Length > 255) throw new ArgumentException("Password must be 255 characters or fewer.");
        if (request.Role != "Admin" && (!request.BranchId.HasValue || request.BranchId.Value <= 0)) throw new ArgumentException("Assign each branch account to a branch.");
    }

    private static string DatabaseCredentialRole(string role) => role == "Branch Manager" ? "Manager" : role;
    private static string DatabaseStaffRole(string role) => role == "Branch Manager" ? "Manager" : role;
    private static string DisplayCredentialRole(string role) => role is "Manager" or "BranchManager" or "Branch Manager" ? "Branch Manager" : role == "FrontDesk" ? "Front Desk" : role;

    private static string NormalizePolicyType(string policyType) => policyType switch
    {
        "Terms of Service" => "Terms of Service",
        "Data Privacy" or "Privacy Policy" => "Data Privacy",
        "Service Level Agreement" or "Data Sync SLA" => "Service Level Agreement",
        _ => throw new ArgumentException("Choose Terms of Service, Data Privacy, or Service Level Agreement.")
    };

    private static void ValidatePolicyContent(PolicyRequest request)
    {
        if (request == null) throw new ArgumentException("Policy content is required.");
        if (string.IsNullOrWhiteSpace(request.Content) || request.Content.Length > 120000)
            throw new ArgumentException("Policy content is required and must be 120,000 characters or fewer.");
    }

    private static string NormalizePolicyFormat(string format) => string.Equals(format, "RTF", StringComparison.OrdinalIgnoreCase) ? "RTF" : "Text";

    private static async Task<string> FindLatestPolicyVersionAsync(SqlConnection connection, SqlTransaction transaction, string policyType, string status, CancellationToken cancellationToken)
    {
        const string sql = "SELECT TOP (1) Version FROM dbo.PlatformPolicies WITH(UPDLOCK,HOLDLOCK) WHERE PolicyType=@Type AND Status=@Status ORDER BY UpdatedAt DESC,PolicyId DESC;";
        await using var command = new SqlCommand(sql, connection, transaction);
        Add(command, "@Type", SqlDbType.NVarChar, policyType, 60); Add(command, "@Status", SqlDbType.NVarChar, status, 20);
        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static void AddPolicyParameters(SqlCommand command, string policyType, string version, string content, string format, string actor)
    {
        Add(command, "@Type", SqlDbType.NVarChar, policyType, 60); Add(command, "@Version", SqlDbType.NVarChar, version, 20);
        Add(command, "@Content", SqlDbType.NVarChar, content, -1); Add(command, "@Format", SqlDbType.NVarChar, format, 20);
        Add(command, "@Actor", SqlDbType.NVarChar, actor, 80);
    }

    private static string FirstName(string fullName) => fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
    private static string firstName(string fullName) => FirstName(fullName);
    private static string LastName(string fullName) { var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries); return parts.Length < 2 ? "Account" : parts[^1]; }
    private static string NextPolicyVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version)) return "1.0";
        var parts = version.Split('.');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var major) || !int.TryParse(parts[1], out var minor)) return "1.0";
        return minor == 9 ? (major + 1).ToString(CultureInfo.InvariantCulture) + ".0" : major.ToString(CultureInfo.InvariantCulture) + "." + (minor + 1).ToString(CultureInfo.InvariantCulture);
    }
    private static string QuoteIdentifier(string value) => "[" + value.Replace("]", "]]", StringComparison.Ordinal) + "]";

    internal static async Task<int> SynchronizeDatabaseAsync(string sourceConnectionString, string destinationConnectionString, (string Table, string Key)[] specs, bool deleteMissingRows, CancellationToken cancellationToken)
    {
        await using var source = new SqlConnection(sourceConnectionString);
        await source.OpenAsync(cancellationToken);
        await using var destination = new SqlConnection(destinationConnectionString);
        await destination.OpenAsync(cancellationToken);
        await using (var marker = new SqlCommand("EXEC sys.sp_set_session_context @key=N'PrintCraftCloudSync',@value=1;", destination))
            await marker.ExecuteNonQueryAsync(cancellationToken);
        var total = 0;
        var sourceRowsByTable = new Dictionary<string, DataTable>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in specs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await EnsureDestinationSchemaAsync(source, destination, spec.Table, spec.Key, cancellationToken);
            var columns = await ReadSharedColumnsAsync(source, destination, spec.Table, cancellationToken);
            if (!columns.Contains(spec.Key, StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("The allowlisted table '" + spec.Table + "' or its key column '" + spec.Key + "' is missing from one side of the database pair.");
            var quotedColumns = string.Join(",", columns.Select(QuoteIdentifier));
            var key = QuoteIdentifier(spec.Key);
            await using var select = new SqlCommand("SELECT " + quotedColumns + " FROM dbo." + QuoteIdentifier(spec.Table) + ";", source) { CommandTimeout = 120 };
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            var rows = new DataTable(); rows.Load(reader);
            sourceRowsByTable[spec.Table] = rows;
            var updateColumns = columns.Where(c => !string.Equals(c, spec.Key, StringComparison.OrdinalIgnoreCase)).ToArray();
            // BulkCopy keeps each table transfer efficient and leaves transaction ownership with the destination.
            using var transaction = (SqlTransaction)await destination.BeginTransactionAsync(cancellationToken);
            try
            {
                using (var bulk = new SqlBulkCopy(destination, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.CheckConstraints, transaction) { DestinationTableName = "dbo." + QuoteIdentifier(spec.Table), BatchSize = 1000, BulkCopyTimeout = 120 })
                {
                    var existingRows = await ReadExistingKeysAsync(destination, transaction, spec.Table, spec.Key, rows, cancellationToken);
                    var newRows = rows.Clone();
                    foreach (DataRow row in rows.Rows) if (!existingRows.Contains(Convert.ToString(row[spec.Key], CultureInfo.InvariantCulture) ?? string.Empty)) newRows.ImportRow(row);
                    await ReconcileUsernameConflictsAsync(destination, transaction, spec.Table, spec.Key, newRows, cancellationToken);
                    if (newRows.Rows.Count > 0)
                    {
                        foreach (DataColumn column in newRows.Columns) bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                        await bulk.WriteToServerAsync(newRows, cancellationToken);
                        total += newRows.Rows.Count;
                    }
                }
                if (updateColumns.Length > 0 && rows.Rows.Count > 0)
                {
                    const string stagingTable = "#PrintCraftSyncRows";
                    var createSql = "IF OBJECT_ID(N'tempdb..#PrintCraftSyncRows') IS NOT NULL DROP TABLE " + stagingTable + "; SELECT TOP (0) " + quotedColumns + " INTO " + stagingTable + " FROM dbo." + QuoteIdentifier(spec.Table) + ";";
                    await using (var create = new SqlCommand(createSql, destination, transaction) { CommandTimeout = 120 })
                        await create.ExecuteNonQueryAsync(cancellationToken);
                    using (var stage = new SqlBulkCopy(destination, SqlBulkCopyOptions.KeepIdentity, transaction) { DestinationTableName = stagingTable, BatchSize = 1000, BulkCopyTimeout = 120 })
                    {
                        foreach (DataColumn column in rows.Columns) stage.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                        await stage.WriteToServerAsync(rows, cancellationToken);
                    }
                    var assignments = string.Join(",", updateColumns.Select(column => "target." + QuoteIdentifier(column) + "=source." + QuoteIdentifier(column)));
                    var updateSql = "UPDATE target SET " + assignments + " FROM dbo." + QuoteIdentifier(spec.Table) + " AS target INNER JOIN " + stagingTable + " AS source ON target." + key + "=source." + key + ";";
                    await using var update = new SqlCommand(updateSql, destination, transaction) { CommandTimeout = 120 };
                    total += await update.ExecuteNonQueryAsync(cancellationToken);
                }
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception synchronizationException)
            {
                try
                {
                    if (transaction.Connection != null) await transaction.RollbackAsync(CancellationToken.None);
                }
                catch (Exception rollbackException)
                {
                    throw new AggregateException("Cloud table synchronization failed and transaction rollback also failed.", synchronizationException, rollbackException);
                }
                throw;
            }
        }
        if (deleteMissingRows)
        {
            foreach (var spec in specs.Reverse())
            {
                if (!sourceRowsByTable.TryGetValue(spec.Table, out var sourceRows)) continue;
                using var transaction = (SqlTransaction)await destination.BeginTransactionAsync(cancellationToken);
                try
                {
                    total += await DeleteRowsMissingInSourceAsync(destination, transaction, spec.Table, spec.Key, sourceRows, cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }
                catch (Exception synchronizationException)
                {
                    try
                    {
                        if (transaction.Connection != null) await transaction.RollbackAsync(CancellationToken.None);
                    }
                    catch (Exception rollbackException)
                    {
                        throw new AggregateException("Cloud row deletion failed and transaction rollback also failed.", synchronizationException, rollbackException);
                    }
                    throw;
                }
            }
        }
        return total;
    }

    private static async Task ReconcileUsernameConflictsAsync(SqlConnection destination, SqlTransaction transaction, string table, string key, DataTable missingRows, CancellationToken cancellationToken)
    {
        if ((table != "Users" && table != "StaffUsers") || !missingRows.Columns.Contains("Username")) return;

        foreach (DataRow sourceRow in missingRows.Rows.Cast<DataRow>().ToArray())
        {
            var username = Convert.ToString(sourceRow["Username"], CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(username)) continue;

            object? conflictingKey;
            var conflictSql = "SELECT TOP (1) " + QuoteIdentifier(key) + " FROM dbo." + QuoteIdentifier(table) + " WHERE [Username]=@Username AND " + QuoteIdentifier(key) + "<>@SourceKey;";
            await using (var conflict = new SqlCommand(conflictSql, destination, transaction))
            {
                Add(conflict, "@Username", SqlDbType.NVarChar, username, 128);
                conflict.Parameters.AddWithValue("@SourceKey", sourceRow[key]);
                conflictingKey = await conflict.ExecuteScalarAsync(cancellationToken);
            }
            if (conflictingKey == null || conflictingKey == DBNull.Value) continue;

            var temporaryUsername = "__pcsync_" + Guid.NewGuid().ToString("N");
            var replacementRow = missingRows.Clone();
            replacementRow.ImportRow(sourceRow);
            replacementRow.Rows[0]["Username"] = temporaryUsername;
            using (var bulk = new SqlBulkCopy(destination, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.CheckConstraints, transaction)
            {
                DestinationTableName = "dbo." + QuoteIdentifier(table),
                BatchSize = 1,
                BulkCopyTimeout = 120
            })
            {
                foreach (DataColumn column in replacementRow.Columns)
                    bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                await bulk.WriteToServerAsync(replacementRow, cancellationToken);
            }

            await ReassignIdentityReferencesAsync(destination, transaction, table, key, conflictingKey, sourceRow[key], cancellationToken);

            var deleteSql = "DELETE dbo." + QuoteIdentifier(table) + " WHERE " + QuoteIdentifier(key) + "=@ConflictingKey;";
            await using (var delete = new SqlCommand(deleteSql, destination, transaction))
            {
                delete.Parameters.AddWithValue("@ConflictingKey", conflictingKey);
                if (await delete.ExecuteNonQueryAsync(cancellationToken) != 1)
                    throw new InvalidOperationException("A conflicting username row changed during cloud synchronization.");
            }

            var renameSql = "UPDATE dbo." + QuoteIdentifier(table) + " SET [Username]=@Username WHERE " + QuoteIdentifier(key) + "=@SourceKey;";
            await using (var rename = new SqlCommand(renameSql, destination, transaction))
            {
                Add(rename, "@Username", SqlDbType.NVarChar, username, 128);
                rename.Parameters.AddWithValue("@SourceKey", sourceRow[key]);
                await rename.ExecuteNonQueryAsync(cancellationToken);
            }
            missingRows.Rows.Remove(sourceRow);
        }
    }

    private static async Task ReassignIdentityReferencesAsync(SqlConnection destination, SqlTransaction transaction, string table, string key, object oldKey, object newKey, CancellationToken cancellationToken)
    {
        const string referenceSql = @"SELECT DISTINCT t.name,c.name
FROM sys.tables t INNER JOIN sys.columns c ON c.object_id=t.object_id
WHERE SCHEMA_NAME(t.schema_id)=N'dbo' AND c.name=@Key AND t.name<>@Table
UNION
SELECT DISTINCT parentTable.name,parentColumn.name
FROM sys.foreign_key_columns fkc
INNER JOIN sys.tables parentTable ON parentTable.object_id=fkc.parent_object_id
INNER JOIN sys.columns parentColumn ON parentColumn.object_id=fkc.parent_object_id AND parentColumn.column_id=fkc.parent_column_id
WHERE fkc.referenced_object_id=OBJECT_ID(@QualifiedTable)
  AND fkc.referenced_column_id=(SELECT column_id FROM sys.columns WHERE object_id=OBJECT_ID(@QualifiedTable) AND name=@Key);";
        var references = new List<(string Table, string Column)>();
        await using (var command = new SqlCommand(referenceSql, destination, transaction))
        {
            Add(command, "@Key", SqlDbType.NVarChar, key, 128);
            Add(command, "@Table", SqlDbType.NVarChar, table, 128);
            Add(command, "@QualifiedTable", SqlDbType.NVarChar, "dbo." + table, 258);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                references.Add((reader.GetString(0), reader.GetString(1)));
        }

        foreach (var reference in references)
        {
            var sql = "UPDATE dbo." + QuoteIdentifier(reference.Table) + " SET " + QuoteIdentifier(reference.Column) + "=@NewKey WHERE " + QuoteIdentifier(reference.Column) + "=@OldKey;";
            await using var update = new SqlCommand(sql, destination, transaction);
            update.Parameters.AddWithValue("@NewKey", newKey);
            update.Parameters.AddWithValue("@OldKey", oldKey);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task<int> DeleteRowsMissingInSourceAsync(SqlConnection destination, SqlTransaction transaction, string table, string key, DataTable rows, CancellationToken cancellationToken)
    {
        const string stagingTable = "#PrintCraftSyncKeys";
        var quotedKey = QuoteIdentifier(key);
        var sourceKeyColumn = rows.Columns[key] ?? throw new InvalidOperationException("The source table is missing key column '" + key + "'.");
        var createSql = "IF OBJECT_ID(N'tempdb..#PrintCraftSyncKeys') IS NOT NULL DROP TABLE " + stagingTable + "; SELECT TOP (0) " + quotedKey + " INTO " + stagingTable + " FROM dbo." + QuoteIdentifier(table) + ";";
        await using (var create = new SqlCommand(createSql, destination, transaction)) await create.ExecuteNonQueryAsync(cancellationToken);
        var keys = new DataTable();
        keys.Columns.Add(key, sourceKeyColumn.DataType);
        foreach (DataRow row in rows.Rows) keys.Rows.Add(row[key]);
        if (keys.Rows.Count > 0)
        {
            using var bulk = new SqlBulkCopy(destination, SqlBulkCopyOptions.KeepIdentity, transaction) { DestinationTableName = stagingTable, BulkCopyTimeout = 120 };
            bulk.ColumnMappings.Add(key, key);
            await bulk.WriteToServerAsync(keys, cancellationToken);
        }
        var delete = "DELETE target FROM dbo." + QuoteIdentifier(table) + " AS target WHERE NOT EXISTS (SELECT 1 FROM " + stagingTable + " AS source WHERE source." + quotedKey + "=target." + quotedKey + ");";
        await using var command = new SqlCommand(delete, destination, transaction);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<List<string>> ReadSharedColumnsAsync(SqlConnection source, SqlConnection destination, string table, CancellationToken cancellationToken)
    {
        const string sql = "SELECT c.name FROM sys.columns c INNER JOIN sys.tables t ON t.object_id=c.object_id INNER JOIN sys.types ty ON ty.user_type_id=c.user_type_id WHERE t.name=@Table AND ty.name NOT IN(N'timestamp',N'rowversion') ORDER BY c.column_id;";
        async Task<HashSet<string>> Load(SqlConnection connection)
        {
            await using var command = new SqlCommand(sql, connection); Add(command, "@Table", SqlDbType.NVarChar, table, 128);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); while (await reader.ReadAsync(cancellationToken)) names.Add(reader.GetString(0)); return names;
        }
        var local = await Load(source); var cloud = await Load(destination);
        var missing = local.Where(column => !cloud.Contains(column)).ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException("The destination table '" + table + "' is missing columns: " + string.Join(", ", missing) + ".");
        return local.Where(cloud.Contains).ToList();
    }

    private static async Task EnsureDestinationSchemaAsync(SqlConnection source, SqlConnection destination, string table, string key, CancellationToken cancellationToken)
    {
        const string metadataSql = @"SELECT c.name,ty.name,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.is_computed,ic.seed_value,ic.increment_value
FROM sys.columns c INNER JOIN sys.tables t ON t.object_id=c.object_id INNER JOIN sys.types ty ON ty.user_type_id=c.user_type_id
LEFT JOIN sys.identity_columns ic ON ic.object_id=c.object_id AND ic.column_id=c.column_id
WHERE t.name=@Table AND SCHEMA_NAME(t.schema_id)=N'dbo' ORDER BY c.column_id;";
        var columns = new List<CloudColumnSchema>();
        await using (var command = new SqlCommand(metadataSql, source))
        {
            Add(command, "@Table", SqlDbType.NVarChar, table, 128);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var name = reader.GetString(0);
                var type = reader.GetString(1);
                if (string.Equals(type, "timestamp", StringComparison.OrdinalIgnoreCase) || string.Equals(type, "rowversion", StringComparison.OrdinalIgnoreCase)) continue;
                if (reader.GetBoolean(7)) throw new InvalidOperationException("Schema replication does not support computed column '" + table + "." + name + "'.");
                columns.Add(new CloudColumnSchema(name, type, reader.GetInt16(2), reader.GetByte(3), reader.GetByte(4), reader.GetBoolean(5), reader.GetBoolean(6), reader.IsDBNull(8) ? 1m : Convert.ToDecimal(reader.GetValue(8), CultureInfo.InvariantCulture), reader.IsDBNull(9) ? 1m : Convert.ToDecimal(reader.GetValue(9), CultureInfo.InvariantCulture)));
            }
        }
        if (columns.Count == 0 || !columns.Any(column => string.Equals(column.Name, key, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("The local allowlisted table '" + table + "' or key column '" + key + "' is missing.");

        var destinationColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var command = new SqlCommand("SELECT c.name FROM sys.columns c INNER JOIN sys.tables t ON t.object_id=c.object_id WHERE t.name=@Table AND SCHEMA_NAME(t.schema_id)=N'dbo';", destination))
        {
            Add(command, "@Table", SqlDbType.NVarChar, table, 128);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) destinationColumns.Add(reader.GetString(0));
        }

        if (destinationColumns.Count == 0)
        {
            var definitions = columns.Select(column => QuoteIdentifier(column.Name) + " " + GetSqlTypeDeclaration(column) + (column.IsIdentity ? " IDENTITY(" + column.IdentitySeed.ToString(CultureInfo.InvariantCulture) + "," + column.IdentityIncrement.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty) + (column.IsNullable ? " NULL" : " NOT NULL")).ToList();
            definitions.Add("CONSTRAINT " + QuoteIdentifier("PK_PrintCraftCloud_" + table) + " PRIMARY KEY (" + QuoteIdentifier(key) + ")");
            var create = "CREATE TABLE dbo." + QuoteIdentifier(table) + " (" + string.Join(",", definitions) + ");";
            await using var command = new SqlCommand(create, destination);
            await command.ExecuteNonQueryAsync(cancellationToken);
            return;
        }

        if (!destinationColumns.Contains(key))
            throw new InvalidOperationException("The destination table '" + table + "' is missing its key column '" + key + "'.");
        foreach (var column in columns.Where(column => !destinationColumns.Contains(column.Name)))
        {
            if (column.IsIdentity) throw new InvalidOperationException("The destination table '" + table + "' is missing identity column '" + column.Name + "'.");
            var alter = "ALTER TABLE dbo." + QuoteIdentifier(table) + " ADD " + QuoteIdentifier(column.Name) + " " + GetSqlTypeDeclaration(column) + " NULL;";
            await using var command = new SqlCommand(alter, destination);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static string GetSqlTypeDeclaration(CloudColumnSchema column)
    {
        var type = column.TypeName.ToLowerInvariant();
        if (type is "nvarchar" or "nchar") return type + "(" + (column.MaxLength == -1 ? "max" : (column.MaxLength / 2).ToString(CultureInfo.InvariantCulture)) + ")";
        if (type is "varchar" or "char" or "varbinary" or "binary") return type + "(" + (column.MaxLength == -1 ? "max" : column.MaxLength.ToString(CultureInfo.InvariantCulture)) + ")";
        if (type is "decimal" or "numeric") return type + "(" + column.Precision.ToString(CultureInfo.InvariantCulture) + "," + column.Scale.ToString(CultureInfo.InvariantCulture) + ")";
        if (type is "datetime2" or "datetimeoffset" or "time") return type + "(" + column.Scale.ToString(CultureInfo.InvariantCulture) + ")";
        if (type == "float") return type + "(" + column.Precision.ToString(CultureInfo.InvariantCulture) + ")";
        return type;
    }

    private static async Task<HashSet<string>> ReadExistingKeysAsync(SqlConnection destination, SqlTransaction transaction, string table, string key, DataTable rows, CancellationToken cancellationToken)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        const int batchSize = 500;
        for (var start = 0; start < rows.Rows.Count; start += batchSize)
        {
            var take = Math.Min(batchSize, rows.Rows.Count - start);
            var parameters = Enumerable.Range(0, take).Select(i => "@K" + i.ToString(CultureInfo.InvariantCulture)).ToArray();
            var sql = "SELECT " + QuoteIdentifier(key) + " FROM dbo." + QuoteIdentifier(table) + " WHERE " + QuoteIdentifier(key) + " IN(" + string.Join(",", parameters) + ");";
            await using var command = new SqlCommand(sql, destination, transaction);
            for (var i = 0; i < take; i++) command.Parameters.AddWithValue(parameters[i], rows.Rows[start + i][key]);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) keys.Add(Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? string.Empty);
        }
        return keys;
    }
}

internal sealed record CloudColumnSchema(string Name, string TypeName, int MaxLength, byte Precision, byte Scale, bool IsNullable, bool IsIdentity, decimal IdentitySeed, decimal IdentityIncrement);
internal sealed record CloudSyncPair(string Name, string LocalDatabase, string CloudDatabase, string ConfigurationKey, string LocalConnectionString, string? CloudConnectionString, (string Table, string Key)[] Tables);
    public sealed class CloudSyncPairStatus { public string Pair { get; set; } = string.Empty; public string LocalDatabase { get; set; } = string.Empty; public string CloudDatabase { get; set; } = string.Empty; public string Health { get; set; } = string.Empty; public long? LocalRows { get; set; } public long? CloudRows { get; set; } public string? Diagnostic { get; set; } }
public sealed class CredentialRequest { public string Username { get; set; } = string.Empty; public string FullName { get; set; } = string.Empty; public string EmailAddress { get; set; } = string.Empty; public string Role { get; set; } = string.Empty; public int? BranchId { get; set; } public string? Password { get; set; } public bool RequireTwoFactor { get; set; } }
public sealed class ActiveRequest { public bool IsActive { get; set; } }
public sealed class CredentialPasswordRequest { public string Password { get; set; } = string.Empty; }
public sealed class CredentialTwoFactorRequest { public bool RequireTwoFactor { get; set; } }
public sealed class BackupExportRequest { public string FileName { get; set; } = string.Empty; public long SizeBytes { get; set; } public long RowCount { get; set; } public string Sha256 { get; set; } = string.Empty; }
public sealed class SubscriptionRequest { public int SubscriptionId { get; set; } public int BranchId { get; set; } public string PlanTier { get; set; } = string.Empty; public string BillingCycle { get; set; } = "Monthly"; public int SeatLimit { get; set; } public string BillingStatus { get; set; } = string.Empty; public DateTime RenewalDate { get; set; } }
public sealed class SubscriptionPlanRequest { public decimal MonthlyPrice { get; set; } public int SeatLimit { get; set; } public string Description { get; set; } = string.Empty; public bool IsActive { get; set; } }
public sealed class PolicyRequest { public string PolicyType { get; set; } = string.Empty; public string Content { get; set; } = string.Empty; public string ContentFormat { get; set; } = "Text"; }
public sealed class CredentialRecord { public int UserId { get; set; } public string Username { get; set; } = string.Empty; public string FullName { get; set; } = string.Empty; public string EmailAddress { get; set; } = string.Empty; public string Role { get; set; } = string.Empty; public int? BranchId { get; set; } public string BranchName { get; set; } = string.Empty; public bool IsActive { get; set; } public bool RequireTwoFactor { get; set; } public DateTime? CreatedAt { get; set; } }
public sealed class BranchRecord { public int BranchId { get; set; } public string BranchName { get; set; } = string.Empty; public string BranchCode { get; set; } = string.Empty; }
public sealed class SubscriptionRecord { public int SubscriptionId { get; set; } public int BranchId { get; set; } public string BranchName { get; set; } = string.Empty; public string PlanTier { get; set; } = string.Empty; public decimal MonthlyFee { get; set; } public string BillingCycle { get; set; } = "Monthly"; public int SeatLimit { get; set; } public int AssignedSeats { get; set; } public string BillingStatus { get; set; } = string.Empty; public DateTime? RenewalDate { get; set; } }
public sealed class SubscriptionPlanRecord { public int PlanId { get; set; } public string PlanTier { get; set; } = string.Empty; public decimal MonthlyPrice { get; set; } public int SeatLimit { get; set; } public string Description { get; set; } = string.Empty; public bool IsActive { get; set; } public int ActiveSubscriptions { get; set; } }
public sealed class PolicyRecord { public int PolicyId { get; set; } public string PolicyType { get; set; } = string.Empty; public string Version { get; set; } = string.Empty; public string Content { get; set; } = string.Empty; public string ContentFormat { get; set; } = "Text"; public string Status { get; set; } = "Published"; public string UpdatedBy { get; set; } = string.Empty; public DateTime? UpdatedAt { get; set; } }
public sealed class AuditPageRecord { public List<AuditRecord> Rows { get; set; } = new(); public int TotalCount { get; set; } public int Page { get; set; } public int PageSize { get; set; } }
public sealed class DatabaseNodeRecord { public int? BranchId { get; set; } public string Node { get; set; } = string.Empty; public string Region { get; set; } = string.Empty; public string Role { get; set; } = string.Empty; public int? ReplicaLagMs { get; set; } public DateTime? LastHeartbeat { get; set; } public string Health { get; set; } = string.Empty; public int? LatencyMs { get; set; } }
public sealed class BackupRecordRecord { public string FileName { get; set; } = string.Empty; public DateTime? CreatedAt { get; set; } public long SizeBytes { get; set; } public long RowCount { get; set; } public string Sha256 { get; set; } = string.Empty; }
public sealed class BranchEndpointRecord { public int BranchId { get; set; } public string BranchName { get; set; } = string.Empty; public string City { get; set; } = string.Empty; }
public sealed class BranchTableRecord { public string Schema { get; set; } = string.Empty; public string Name { get; set; } = string.Empty; }
public sealed class DatabaseSnapshot { public byte[] Content { get; set; } = Array.Empty<byte>(); public long RowCount { get; set; } public DatabaseSnapshot(byte[] content, long rowCount) { Content = content; RowCount = rowCount; } }
public sealed class OverviewRecord { public int TotalBranches { get; set; } public int RegisteredBranches { get; set; } public int ActiveSubscriptions { get; set; } public decimal PlatformGrossVolume { get; set; } public DateTime? LastCloudSync { get; set; } public int PendingSyncRecords { get; set; } }
public sealed class RevenueRecord { public string Label { get; set; } = string.Empty; public decimal Paid { get; set; } public decimal Unpaid { get; set; } }
public sealed class BranchComparisonRecord { public string Label { get; set; } = string.Empty; public decimal Revenue { get; set; } public decimal MaterialCost { get; set; } public decimal Margin { get; set; } }
public sealed class LabelValueRecord { public string Label { get; set; } = string.Empty; public int Value { get; set; } }
public sealed class BranchHealthRecord { public int BranchId { get; set; } public string BranchCode { get; set; } = string.Empty; public string BranchName { get; set; } = string.Empty; public string City { get; set; } = string.Empty; public DateTime? LastSync { get; set; } public string Health { get; set; } = string.Empty; public int? LatencyMs { get; set; } }
public sealed class AnalyticsSummaryRecord { public decimal Revenue { get; set; } public decimal PreviousRevenue { get; set; } public int Orders { get; set; } public int PreviousOrders { get; set; } public int ActiveClients { get; set; } public int PreviousActiveClients { get; set; } public decimal MaterialCost { get; set; } public decimal GrossMarginPercent { get; set; } public decimal PreviousGrossMarginPercent { get; set; } }
public sealed class AnalyticsRowRecord { public string Label { get; set; } = string.Empty; public string Branch { get; set; } = string.Empty; public decimal Value { get; set; } public int Orders { get; set; } public int Clients { get; set; } public decimal MaterialCost { get; set; } }
public sealed class DatabaseFileRecord { public string DatabaseName { get; set; } = string.Empty; public string DatabaseFile { get; set; } = string.Empty; public decimal SizeMb { get; set; } }
public sealed class TableCountRecord { public string TableName { get; set; } = string.Empty; public long RowCount { get; set; } }
public sealed class AuditRecord { public int LogId { get; set; } public string UserRole { get; set; } = string.Empty; public string Username { get; set; } = string.Empty; public string Module { get; set; } = string.Empty; public string Action { get; set; } = string.Empty; public string Details { get; set; } = string.Empty; public string Outcome { get; set; } = "Recorded"; public DateTime? CreatedAt { get; set; } }
