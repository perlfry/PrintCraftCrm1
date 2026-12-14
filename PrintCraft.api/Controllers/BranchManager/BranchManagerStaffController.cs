using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/staff")]
public sealed class BranchManagerStaffController : BranchManagerControllerBase
{
    public BranchManagerStaffController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetStaff([FromQuery] string? search, [FromQuery] string? period, [FromQuery] string? status, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, CancellationToken cancellationToken)
    {
        try
        {
            DateTime? rangeStart, rangeEnd;
            if (fromDate.HasValue || toDate.HasValue)
            {
                if (!fromDate.HasValue || !toDate.HasValue || toDate.Value.Date < fromDate.Value.Date || toDate.Value.Date == DateTime.MaxValue.Date)
                    return BadRequest(new { error = "Choose a valid start and end date." });
                rangeStart = fromDate.Value.Date;
                rangeEnd = toDate.Value.Date.AddDays(1);
            }
            else if (!TryResolvePeriod(string.IsNullOrWhiteSpace(period) ? "This week" : period.Trim(), out rangeStart, out rangeEnd))
                return BadRequest(new { error = "Choose a valid staff performance date range." });
            if (!rangeStart.HasValue) rangeStart = new DateTime(1753, 1, 1);
            if (!rangeEnd.HasValue) rangeEnd = DateTime.Today.AddDays(1);
            var selectedStatus = string.IsNullOrWhiteSpace(status) ? "All statuses" : status.Trim();
            if (selectedStatus is not ("All statuses" or "Active" or "On shift" or "Archived"))
                return BadRequest(new { error = "Select a supported staff status filter." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"SELECT s.StaffUserId,s.Username,u.EmailAddress,s.FirstName,s.LastName,
LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))) AS FullName,u.Role AS RoleName,u.IsActive,ISNULL(s.IsOnShift,0) AS IsOnShift,ISNULL(s.IsArchived,0) AS IsArchived,
ISNULL(metrics.OrdersHandled,0) AS OrdersHandled,ISNULL(metrics.CompletedJobs,0) AS CompletedJobs,ISNULL(metrics.TurnaroundRate,0) AS TurnaroundRate,ISNULL(metrics.ReworkCount,0) AS ReworkCount,ISNULL(metrics.AverageTurnaroundMinutes,0) AS AverageTurnaroundMinutes,ISNULL(metrics.FastestTurnaroundMinutes,0) AS FastestTurnaroundMinutes,ISNULL(metrics.ReworkRate,0) AS ReworkRate
 FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username
OUTER APPLY (
    SELECT COUNT(DISTINCT CASE WHEN activity.IsHandled=1 THEN o.PrintOrderId END) AS OrdersHandled,
        COUNT(DISTINCT CASE WHEN activity.IsHandled=1 AND activity.CompletedAt>=@FromDate AND activity.CompletedAt<@ToDate AND activity.CompletedAt>=o.CreatedAt THEN o.PrintOrderId END) AS CompletedJobs,
        CAST(100.0*SUM(CASE WHEN activity.IsHandled=1 AND activity.CompletedAt>=@FromDate AND activity.CompletedAt<@ToDate AND (o.DueDate IS NULL OR CONVERT(date,activity.CompletedAt)<=CONVERT(date,o.DueDate)) THEN 1 ELSE 0 END)/NULLIF(SUM(CASE WHEN activity.IsHandled=1 AND activity.CompletedAt>=@FromDate AND activity.CompletedAt<@ToDate THEN 1 ELSE 0 END),0) AS DECIMAL(5,1)) AS TurnaroundRate,
        SUM(CASE WHEN activity.IsHandled=1 THEN ISNULL(o.ReworkCount,0)+CASE WHEN o.ProductionStatus=N'Flagged - File Issue' THEN 1 ELSE 0 END ELSE 0 END) AS ReworkCount,
        AVG(CASE WHEN activity.IsHandled=1 AND activity.CompletedAt>=@FromDate AND activity.CompletedAt<@ToDate AND activity.CompletedAt>=o.CreatedAt THEN CAST(DATEDIFF(minute,o.CreatedAt,activity.CompletedAt) AS DECIMAL(10,2)) END) AS AverageTurnaroundMinutes,
        MIN(CASE WHEN activity.IsHandled=1 AND activity.CompletedAt>=@FromDate AND activity.CompletedAt<@ToDate AND activity.CompletedAt>=o.CreatedAt THEN DATEDIFF(minute,o.CreatedAt,activity.CompletedAt) END) AS FastestTurnaroundMinutes,
        CAST(100.0*COUNT(DISTINCT CASE WHEN activity.IsHandled=1 AND (ISNULL(o.ReworkCount,0)>0 OR o.ProductionStatus=N'Flagged - File Issue') THEN o.PrintOrderId END)/NULLIF(COUNT(DISTINCT CASE WHEN activity.IsHandled=1 THEN o.PrintOrderId END),0) AS DECIMAL(5,1)) AS ReworkRate
    FROM dbo.PrintOrders o
    OUTER APPLY (
        SELECT TOP (1) a.CreatedAt AS ReleasedAt FROM dbo.AuditLogs a
        WHERE a.Username=s.Username AND a.Module=N'Print Orders' AND a.Action=N'Print order updated'
            AND (a.Details LIKE N'PrintOrderId='+CONVERT(NVARCHAR(20),o.PrintOrderId)+N'; Status=Completed%' OR a.Details LIKE N'PrintOrderId='+CONVERT(NVARCHAR(20),o.PrintOrderId)+N'; Status=Archived|Completed%')
        ORDER BY a.CreatedAt DESC
    ) releaseEvent
    CROSS APPLY (
        SELECT CASE WHEN o.Status=N'Completed' OR o.ProductionStatus IN(N'Ready for Pickup',N'Completed',N'Delivered') THEN COALESCE(releaseEvent.ReleasedAt,o.ProductionCompletedAt,o.UpdatedAt) END AS CompletedAt,
            CASE WHEN (o.CreatedByStaffUserId=s.StaffUserId AND o.CreatedAt>=@FromDate AND o.CreatedAt<@ToDate)
                OR (o.ProductionStaffUserId=s.StaffUserId AND ((o.ProductionStartedAt>=@FromDate AND o.ProductionStartedAt<@ToDate) OR (o.ProductionCompletedAt>=@FromDate AND o.ProductionCompletedAt<@ToDate)))
                OR (o.AssignedStaffId=u.UserId AND ((o.ProductionStartedAt>=@FromDate AND o.ProductionStartedAt<@ToDate) OR (o.ProductionCompletedAt>=@FromDate AND o.ProductionCompletedAt<@ToDate)))
                OR EXISTS(SELECT 1 FROM dbo.AuditLogs a WHERE a.Username=s.Username AND a.Module=N'Print Orders' AND a.Action=N'Print order updated' AND a.CreatedAt>=@FromDate AND a.CreatedAt<@ToDate AND a.Details LIKE N'PrintOrderId='+CONVERT(NVARCHAR(20),o.PrintOrderId)+N';%')
                THEN 1 ELSE 0 END AS IsHandled
    ) activity
    WHERE o.BranchId=@BranchId AND ISNULL(o.IsArchived,0)=0
) metrics
WHERE u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND s.RoleName IN(N'Front Desk',N'FrontDesk',N'Production')
 AND (@Search=N'' OR s.Username LIKE @Like OR s.FirstName LIKE @Like OR s.LastName LIKE @Like OR u.Role LIKE @Like)
 AND ((@Status=N'All statuses' AND ISNULL(s.IsArchived,0)=0) OR (@Status=N'Active' AND ISNULL(s.IsArchived,0)=0 AND u.IsActive=1 AND ISNULL(s.IsOnShift,0)=0) OR (@Status=N'On shift' AND ISNULL(s.IsArchived,0)=0 AND u.IsActive=1 AND ISNULL(s.IsOnShift,0)=1) OR (@Status=N'Archived' AND ISNULL(s.IsArchived,0)=1))
ORDER BY u.Role,s.FirstName,s.LastName;";
            await using var command = new SqlCommand(sql, manager.Connection);
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@FromDate", SqlDbType.DateTime2, rangeStart); Add(command, "@ToDate", SqlDbType.DateTime2, rangeEnd); Add(command, "@Status", SqlDbType.NVarChar, selectedStatus, 20);
            var term = search?.Trim() ?? string.Empty; Add(command, "@Search", SqlDbType.NVarChar, term, 200); Add(command, "@Like", SqlDbType.NVarChar, string.IsNullOrEmpty(term) ? string.Empty : "%" + term + "%", 202);
            var rows = await ReadListAsync(command, reader => new BranchStaffRecord { StaffUserId = Integer(reader, 0), Username = Text(reader, 1), EmailAddress = Text(reader, 2), FirstName = Text(reader, 3), LastName = Text(reader, 4), FullName = Text(reader, 5), RoleName = Text(reader, 6), IsActive = !reader.IsDBNull(7) && reader.GetBoolean(7), IsOnShift = !reader.IsDBNull(8) && reader.GetBoolean(8), IsArchived = !reader.IsDBNull(9) && reader.GetBoolean(9), OrdersHandled = Integer(reader, 10), CompletedJobs = Integer(reader, 11), TurnaroundRate = Decimal(reader, 12), ReworkCount = Integer(reader, 13), AverageTurnaroundMinutes = Decimal(reader, 14), FastestTurnaroundMinutes = Integer(reader, 15), ReworkRate = Decimal(reader, 16) }, cancellationToken);
            return Ok(rows);
        }
        catch (Exception exception) { return ServiceError(exception, "Branch staff could not be loaded"); }
    }

    [HttpPost]
    public async Task<IActionResult> AddStaff([FromBody] SaveBranchStaffRequest request, CancellationToken cancellationToken)
    {
        try
        {
            ValidateStaff(request, true);
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (request.IsActive)
            {
                var seatLimitError = await ReadSeatLimitErrorAsync(manager.Connection, transaction, manager.BranchId, cancellationToken);
                if (seatLimitError != null) return Conflict(new { error = seatLimitError });
            }
            await using (var command = new SqlCommand("INSERT dbo.Users(Username,PasswordHash,FullName,BranchId,Role,IsActive,EmailAddress) VALUES(@Username,@Password,@FullName,@BranchId,@Role,@Active,@Email); INSERT dbo.StaffUsers(Username,PasswordHash,FirstName,MiddleName,LastName,RoleName,IsActive,IsArchived,IsOnShift,CreatedAt) VALUES(@Username,@Password,@First,NULL,@Last,@Role,@Active,0,@OnShift,SYSUTCDATETIME());", manager.Connection, transaction))
            {
                AddStaffParameters(command, request); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Active", SqlDbType.Bit, request.IsActive); Add(command, "@OnShift", SqlDbType.Bit, request.IsActive && request.IsOnShift); await command.ExecuteNonQueryAsync(cancellationToken);
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Staff & Performance", "Staff account added", request.Username.Trim() + "; role=" + request.RoleName);
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true });
        }
        catch (ArgumentException exception) { return BadRequest(new { error = exception.Message }); }
        catch (Exception exception) { return ServiceError(exception, "Branch staff account could not be created"); }
    }

    [HttpPut("{staffUserId:int}")]
    public async Task<IActionResult> UpdateStaff(int staffUserId, [FromBody] SaveBranchStaffRequest request, CancellationToken cancellationToken)
    {
        try
        {
            ValidateStaff(request, false);
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            string oldUsername; bool wasActive;
            await using (var find = new SqlCommand("SELECT s.Username,u.IsActive FROM dbo.StaffUsers s INNER JOIN dbo.Users u ON u.Username=s.Username WHERE s.StaffUserId=@Id AND u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production')", manager.Connection, transaction))
            {
                Add(find, "@Id", SqlDbType.Int, staffUserId); Add(find, "@BranchId", SqlDbType.Int, manager.BranchId);
                await using var reader = await find.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return NotFound(new { error = "The selected branch staff account no longer exists." });
                oldUsername = reader.GetString(0); wasActive = reader.GetBoolean(1);
            }
            if (request.IsActive && !wasActive)
            {
                var seatLimitError = await ReadSeatLimitErrorAsync(manager.Connection, transaction, manager.BranchId, cancellationToken);
                if (seatLimitError != null) return Conflict(new { error = seatLimitError });
            }
            await using (var update = new SqlCommand("UPDATE u SET Username=@Username,FullName=LTRIM(RTRIM(CONCAT(@First,N' ',NULLIF(s.MiddleName,N''),N' ',@Last))),Role=@Role,IsActive=@Active,EmailAddress=@Email,PasswordHash=CASE WHEN @HasPassword=1 THEN @Password ELSE u.PasswordHash END FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username WHERE u.Username=@OldUsername AND u.BranchId=@BranchId; UPDATE dbo.StaffUsers SET Username=@Username,FirstName=@First,LastName=@Last,RoleName=@Role,IsActive=@Active,IsOnShift=CASE WHEN @Active=1 AND @OnShift=1 THEN 1 ELSE 0 END,PasswordHash=CASE WHEN @HasPassword=1 THEN @Password ELSE PasswordHash END WHERE StaffUserId=@Id;", manager.Connection, transaction))
            {
                AddStaffParameters(update, request); Add(update, "@Active", SqlDbType.Bit, request.IsActive); Add(update, "@OnShift", SqlDbType.Bit, request.IsOnShift); Add(update, "@HasPassword", SqlDbType.Bit, !string.IsNullOrWhiteSpace(request.Password)); Add(update, "@OldUsername", SqlDbType.NVarChar, oldUsername, 50); Add(update, "@BranchId", SqlDbType.Int, manager.BranchId); Add(update, "@Id", SqlDbType.Int, staffUserId); await update.ExecuteNonQueryAsync(cancellationToken);
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Staff & Performance", "Staff account updated", request.Username.Trim() + "; role=" + request.RoleName);
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true });
        }
        catch (ArgumentException exception) { return BadRequest(new { error = exception.Message }); }
        catch (Exception exception) { return ServiceError(exception, "Branch staff account could not be updated"); }
    }

    [HttpPut("{staffUserId:int}/active")]
    public async Task<IActionResult> SetActive(int staffUserId, [FromBody] BranchStaffActiveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            string username; bool wasActive;
            await using (var find = new SqlCommand("SELECT s.Username,u.IsActive FROM dbo.StaffUsers s INNER JOIN dbo.Users u ON u.Username=s.Username WHERE s.StaffUserId=@Id AND u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND ISNULL(s.IsArchived,0)=0", manager.Connection, transaction))
            {
                Add(find, "@Id", SqlDbType.Int, staffUserId); Add(find, "@BranchId", SqlDbType.Int, manager.BranchId);
                await using var reader = await find.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return NotFound(new { error = "The selected branch staff account no longer exists." });
                username = reader.GetString(0); wasActive = reader.GetBoolean(1);
            }
            if (request.IsActive && !wasActive)
            {
                var seatLimitError = await ReadSeatLimitErrorAsync(manager.Connection, transaction, manager.BranchId, cancellationToken);
                if (seatLimitError != null) return Conflict(new { error = seatLimitError });
            }
            await using (var command = new SqlCommand("UPDATE dbo.Users SET IsActive=@Active WHERE Username=@Username AND BranchId=@BranchId; UPDATE dbo.StaffUsers SET IsActive=@Active,IsOnShift=CASE WHEN @Active=1 THEN IsOnShift ELSE 0 END WHERE StaffUserId=@Id;", manager.Connection, transaction))
            {
                Add(command, "@Active", SqlDbType.Bit, request.IsActive); Add(command, "@Username", SqlDbType.NVarChar, username, 50); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Id", SqlDbType.Int, staffUserId); await command.ExecuteNonQueryAsync(cancellationToken);
            }

            AddCommonAudit(manager.Connection, transaction, manager, "Staff & Performance", request.IsActive ? "Staff activated" : "Staff deactivated", username);
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Branch staff status could not be changed"); }
    }

    private static async Task<string?> ReadSeatLimitErrorAsync(SqlConnection connection, SqlTransaction transaction, int branchId, CancellationToken cancellationToken)
    {
        int seatLimit;
        await using (var subscription = new SqlCommand("SELECT TOP(1) SeatLimit FROM dbo.Subscriptions WITH(UPDLOCK,HOLDLOCK) WHERE BranchId=@BranchId AND BillingStatus=N'Active' AND RenewalDate>=CONVERT(date,GETDATE()) ORDER BY RenewalDate DESC,SubscriptionId DESC;", connection, transaction))
        {
            Add(subscription, "@BranchId", SqlDbType.Int, branchId);
            var value = await subscription.ExecuteScalarAsync(cancellationToken);
            if (value == null || value == DBNull.Value) return "An active, unexpired branch subscription is required before staff seats can be assigned.";
            seatLimit = Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        await using var count = new SqlCommand("SELECT COUNT(1) FROM dbo.Users WITH(UPDLOCK,HOLDLOCK) WHERE BranchId=@BranchId AND IsActive=1;", connection, transaction);
        Add(count, "@BranchId", SqlDbType.Int, branchId);
        var activeSeats = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture);
        return activeSeats < seatLimit ? null : "The active subscription seat limit has been reached. Increase the branch seat limit or deactivate an account before adding or reactivating staff.";
    }

    [HttpPut("{staffUserId:int}/archive")]
    public async Task<IActionResult> SetArchived(int staffUserId, [FromBody] BranchStaffArchiveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null) return BadRequest(new { error = "An archive action is required." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            string username;
            await using (var find = new SqlCommand("SELECT s.Username FROM dbo.StaffUsers s WITH(UPDLOCK,HOLDLOCK) INNER JOIN dbo.Users u ON u.Username=s.Username WHERE s.StaffUserId=@Id AND u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production')", manager.Connection, transaction))
            {
                Add(find, "@Id", SqlDbType.Int, staffUserId); Add(find, "@BranchId", SqlDbType.Int, manager.BranchId);
                var value = await find.ExecuteScalarAsync(cancellationToken);
                if (value == null || value == DBNull.Value) return NotFound(new { error = "The selected branch staff account no longer exists." });
                username = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
            }
            await using (var update = new SqlCommand("UPDATE dbo.StaffUsers SET IsArchived=@Archived,IsActive=CASE WHEN @Archived=1 THEN 0 ELSE IsActive END,IsOnShift=CASE WHEN @Archived=1 THEN 0 ELSE IsOnShift END WHERE StaffUserId=@Id; UPDATE dbo.Users SET IsActive=CASE WHEN @Archived=1 THEN 0 ELSE IsActive END WHERE Username=@Username AND BranchId=@BranchId;", manager.Connection, transaction))
            {
                Add(update, "@Archived", SqlDbType.Bit, request.Archived); Add(update, "@Id", SqlDbType.Int, staffUserId); Add(update, "@Username", SqlDbType.NVarChar, username, 50); Add(update, "@BranchId", SqlDbType.Int, manager.BranchId);
                await update.ExecuteNonQueryAsync(cancellationToken);
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Staff & Performance", request.Archived ? "Staff archived" : "Staff restored", username);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true, archived = request.Archived });
        }
        catch (Exception exception) { return ServiceError(exception, "Branch staff archive status could not be changed"); }
    }

    [HttpGet("{staffUserId:int}/shift-note")]
    public async Task<IActionResult> GetLatestShiftNote(int staffUserId, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"SELECT TOP (1) a.Username,a.Details,a.CreatedAt FROM dbo.AuditLogs a WHERE a.Module=N'Staff & Performance' AND a.Action=N'Shift Note' AND a.Details LIKE @Prefix ORDER BY a.CreatedAt DESC;";
            await using var command = new SqlCommand(sql, manager.Connection); Add(command, "@Prefix", SqlDbType.NVarChar, "BranchId=" + manager.BranchId + "; StaffUserId=" + staffUserId + ";%", 200);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); if (!await reader.ReadAsync(cancellationToken)) return Ok(null);
            var details = Text(reader, 1);
            var category = ParseAuditValue(details, "Category");
            var shiftDateText = ParseAuditValue(details, "ShiftDate");
            DateTime? shiftDate = DateTime.TryParseExact(shiftDateText, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var parsedShiftDate) ? parsedShiftDate : null;
            return Ok(new BranchShiftNoteRecord { Username = Text(reader, 0), Details = ParseAuditValue(details, "Note"), Category = category, ShiftDate = shiftDate, CreatedAt = reader.GetDateTime(2) });
        }
        catch (Exception exception) { return ServiceError(exception, "Staff shift note could not be loaded"); }
    }

    [HttpPost("{staffUserId:int}/shift-note")]
    public async Task<IActionResult> AddShiftNote(int staffUserId, [FromBody] BranchShiftNoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Category) || string.IsNullOrWhiteSpace(request.Note)) return BadRequest(new { error = "Shift note category and note are required." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            var details = "BranchId=" + manager.BranchId + "; StaffUserId=" + staffUserId + "; ShiftDate=" + request.ShiftDate.ToString("yyyy-MM-dd") + "; Category=" + request.Category.Trim() + "; Note=" + request.Note.Trim();
            if (details.Length > 500) return BadRequest(new { error = "The shift note is too long." });
            const string sql = "SELECT COUNT(1) FROM dbo.StaffUsers s INNER JOIN dbo.Users u ON u.Username=s.Username WHERE s.StaffUserId=@StaffUserId AND u.BranchId=@BranchId AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') AND ISNULL(s.IsArchived,0)=0;";
            await using (var command = new SqlCommand(sql, manager.Connection)) { Add(command, "@StaffUserId", SqlDbType.Int, staffUserId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) != 1) return NotFound(new { error = "The selected staff account is not part of this branch." }); }
            AddCommonAudit(manager.Connection, null, manager, "Staff & Performance", "Shift Note", details);
            return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Staff shift note could not be recorded"); }
    }

    private static void ValidateStaff(SaveBranchStaffRequest request, bool creating)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName)) throw new ArgumentException("Username, first name, and last name are required.");
        if (creating && string.IsNullOrWhiteSpace(request.Password)) throw new ArgumentException("A password is required for a new staff account.");
        if (request.RoleName != "Front Desk" && request.RoleName != "Production") throw new ArgumentException("Only Front Desk and Production accounts may be managed here.");
        if (request.Username.Trim().Length > 50 || request.FirstName.Trim().Length > 80 || request.LastName.Trim().Length > 80 || (request.EmailAddress?.Length ?? 0) > 150) throw new ArgumentException("A staff field exceeds its database field length.");
    }

    private static bool TryResolvePeriod(string period, out DateTime? fromDate, out DateTime? toDate)
    {
        var today = DateTime.Today;
        fromDate = null;
        toDate = null;
        switch ((period ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "today":
                fromDate = today;
                toDate = today.AddDays(1);
                return true;
            case "this week":
                fromDate = today.AddDays(-((int)today.DayOfWeek + 6) % 7);
                toDate = fromDate.Value.AddDays(7);
                return true;
            case "this month":
                fromDate = new DateTime(today.Year, today.Month, 1);
                toDate = fromDate.Value.AddMonths(1);
                return true;
            case "all time":
                return true;
            default:
                return false;
        }
    }

    private static void AddStaffParameters(SqlCommand command, SaveBranchStaffRequest request)
    {
        Add(command, "@Username", SqlDbType.NVarChar, request.Username.Trim(), 50); Add(command, "@Password", SqlDbType.NVarChar, request.Password ?? string.Empty, 255);
        Add(command, "@First", SqlDbType.NVarChar, request.FirstName.Trim(), 80); Add(command, "@Last", SqlDbType.NVarChar, request.LastName.Trim(), 80);
        Add(command, "@FullName", SqlDbType.NVarChar, request.FirstName.Trim() + " " + request.LastName.Trim(), 161); Add(command, "@Role", SqlDbType.NVarChar, request.RoleName, 50);
        Add(command, "@Email", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(request.EmailAddress) ? null : request.EmailAddress.Trim(), 150);
    }

    private static string ParseAuditValue(string details, string key)
    {
        var marker = key + "=";
        var start = details.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) return string.Empty;
        start += marker.Length;
        var end = key == "Note" ? details.Length : details.IndexOf("; ", start, StringComparison.Ordinal);
        if (end < 0) end = details.Length;
        return details.Substring(start, end - start).Trim();
    }
}

public sealed class BranchStaffRecord { public int StaffUserId { get; set; } public string Username { get; set; } = string.Empty; public string FirstName { get; set; } = string.Empty; public string LastName { get; set; } = string.Empty; public string EmailAddress { get; set; } = string.Empty; public string FullName { get; set; } = string.Empty; public string RoleName { get; set; } = string.Empty; public bool IsActive { get; set; } public bool IsOnShift { get; set; } public bool IsArchived { get; set; } public int OrdersHandled { get; set; } public int CompletedJobs { get; set; } public decimal TurnaroundRate { get; set; } public int ReworkCount { get; set; } public decimal AverageTurnaroundMinutes { get; set; } public int FastestTurnaroundMinutes { get; set; } public decimal ReworkRate { get; set; } }
public sealed class SaveBranchStaffRequest { public string Username { get; set; } = string.Empty; public string FirstName { get; set; } = string.Empty; public string LastName { get; set; } = string.Empty; public string RoleName { get; set; } = string.Empty; public bool IsActive { get; set; } = true; public bool IsOnShift { get; set; } public string? Password { get; set; } public string? EmailAddress { get; set; } }
public sealed class BranchStaffActiveRequest { public bool IsActive { get; set; } }
public sealed class BranchStaffArchiveRequest { public bool Archived { get; set; } }
public sealed class BranchShiftNoteRecord { public string Username { get; set; } = string.Empty; public string Details { get; set; } = string.Empty; public string Category { get; set; } = string.Empty; public DateTime? ShiftDate { get; set; } public DateTime CreatedAt { get; set; } }
public sealed class BranchShiftNoteRequest { public DateTime ShiftDate { get; set; } public string Category { get; set; } = string.Empty; public string Note { get; set; } = string.Empty; }
