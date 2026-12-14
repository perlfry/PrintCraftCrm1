using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/feedback")]
public sealed class BranchManagerFeedbackController : BranchManagerControllerBase
{
    public BranchManagerFeedbackController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetCases([FromQuery] string? search, [FromQuery] string? tab, [FromQuery] string? type, CancellationToken cancellationToken)
    {
        try
        {
            var view = string.IsNullOrWhiteSpace(tab) ? "Open" : tab.Trim();
            if (view != "Open" && view != "Resolved" && view != "All") return BadRequest(new { error = "Choose Open, Resolved, or All feedback cases." });
            var requestedType = string.IsNullOrWhiteSpace(type) ? "All" : type.Trim();
            if (requestedType != "All" && requestedType != "Feedback" && requestedType != "Complaint") return BadRequest(new { error = "Choose All, Feedback, or Complaint." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"SELECT f.FeedbackId,ISNULL(f.PrintOrderId,0),ISNULL(f.ResolutionOwnerStaffUserId,0),f.TicketNumber,
LTRIM(RTRIM(CONCAT(c.FirstName,N' ',NULLIF(c.MiddleName,N''),N' ',c.LastName))) AS ClientName,f.Type,f.Subject,f.Message,f.ResolutionStatus,
LTRIM(RTRIM(CONCAT(owner.FirstName,N' ',NULLIF(owner.MiddleName,N''),N' ',owner.LastName))) AS AssignedTo,f.CreatedAt
FROM dbo.FeedbackComplaints f LEFT JOIN dbo.Clients c ON c.ClientId=f.ClientId LEFT JOIN dbo.StaffUsers owner ON owner.StaffUserId=f.ResolutionOwnerStaffUserId
WHERE f.BranchId=@BranchId AND f.IsArchived=0 AND (@Tab=N'All' OR (@Tab=N'Open' AND f.ResolutionStatus<>N'Resolved') OR (@Tab=N'Resolved' AND f.ResolutionStatus=N'Resolved')) AND (@Type=N'All' OR f.Type=@Type)
AND (@Search=N'' OR f.TicketNumber LIKE @Like OR f.Subject LIKE @Like OR f.Message LIKE @Like OR CONCAT(c.FirstName,N' ',c.LastName) LIKE @Like)
ORDER BY CASE WHEN f.ResolutionStatus=N'Urgent' THEN 0 WHEN f.ResolutionStatus IN(N'Pending',N'Escalated') THEN 1 ELSE 2 END,f.CreatedAt DESC;";
            await using var command = new SqlCommand(sql, manager.Connection); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Tab", SqlDbType.NVarChar, view, 20); Add(command, "@Type", SqlDbType.NVarChar, requestedType, 20);
            var term = search?.Trim() ?? string.Empty; Add(command, "@Search", SqlDbType.NVarChar, term, 200); Add(command, "@Like", SqlDbType.NVarChar, term.Length == 0 ? string.Empty : "%" + term + "%", 202);
            var cases = await ReadListAsync(command, reader => new BranchFeedbackRecord { FeedbackId = Integer(reader, 0), PrintOrderId = Integer(reader, 1), OwnerStaffUserId = Integer(reader, 2), TicketNumber = Text(reader, 3), ClientName = Text(reader, 4), Type = Text(reader, 5), Subject = Text(reader, 6), Message = Text(reader, 7), ResolutionStatus = Text(reader, 8), AssignedTo = Text(reader, 9), CreatedAt = reader.GetDateTime(10) }, cancellationToken);
            const string activitySql = @"SELECT f.FeedbackId,a.Action,a.Details,a.Username,a.CreatedAt
FROM dbo.FeedbackComplaints f INNER JOIN dbo.AuditLogs a ON a.BranchId=f.BranchId AND (a.Details=N'FeedbackId='+CONVERT(NVARCHAR(20),f.FeedbackId) OR a.Details LIKE N'FeedbackId='+CONVERT(NVARCHAR(20),f.FeedbackId)+N';%')
LEFT JOIN dbo.Clients c ON c.ClientId=f.ClientId
WHERE f.BranchId=@BranchId AND f.IsArchived=0 AND a.Module IN(N'Feedback & Complaints',N'Feedback Escalations')
AND (@Tab=N'All' OR (@Tab=N'Open' AND f.ResolutionStatus<>N'Resolved') OR (@Tab=N'Resolved' AND f.ResolutionStatus=N'Resolved')) AND (@Type=N'All' OR f.Type=@Type)
AND (@Search=N'' OR f.TicketNumber LIKE @Like OR f.Subject LIKE @Like OR f.Message LIKE @Like OR CONCAT(c.FirstName,N' ',c.LastName) LIKE @Like)
ORDER BY f.FeedbackId,a.CreatedAt,a.LogId;";
            await using (var activityCommand = new SqlCommand(activitySql, manager.Connection))
            {
                Add(activityCommand, "@BranchId", SqlDbType.Int, manager.BranchId); Add(activityCommand, "@Tab", SqlDbType.NVarChar, view, 20); Add(activityCommand, "@Type", SqlDbType.NVarChar, requestedType, 20); Add(activityCommand, "@Search", SqlDbType.NVarChar, term, 200); Add(activityCommand, "@Like", SqlDbType.NVarChar, term.Length == 0 ? string.Empty : "%" + term + "%", 202);
                var events = await ReadListAsync(activityCommand, reader => new BranchFeedbackActivityRecord { FeedbackId = Integer(reader, 0), Action = Text(reader, 1), Details = Text(reader, 2), Username = Text(reader, 3), CreatedAt = reader.GetDateTime(4) }, cancellationToken);
                var casesById = cases.ToDictionary(record => record.FeedbackId);
                foreach (var activity in events) if (casesById.TryGetValue(activity.FeedbackId, out var record)) record.Activity.Add(activity);
            }
            foreach (var feedbackCase in cases)
                if (!feedbackCase.Activity.Any(activity => activity.Action == "Feedback case created")) feedbackCase.Activity.Add(new BranchFeedbackActivityRecord { FeedbackId = feedbackCase.FeedbackId, Action = "Feedback case created", Username = "Front Desk", CreatedAt = feedbackCase.CreatedAt });
            return Ok(cases);
        }
        catch (Exception exception) { return ServiceError(exception, "Branch feedback cases could not be loaded"); }
    }

    [HttpGet("owners")]
    public async Task<IActionResult> GetOwners(CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"SELECT s.StaffUserId,LTRIM(RTRIM(CONCAT(s.FirstName,N' ',NULLIF(s.MiddleName,N''),N' ',s.LastName))) AS FullName
FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username WHERE u.BranchId=@BranchId AND u.IsActive=1 AND s.IsActive=1 AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production') ORDER BY s.FirstName,s.LastName;";
            await using var command = new SqlCommand(sql, manager.Connection); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            return Ok(await ReadListAsync(command, reader => new BranchFeedbackOwner { StaffUserId = Integer(reader, 0), FullName = Text(reader, 1) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Branch resolution owners could not be loaded"); }
    }

    [HttpPut("{feedbackId:int}/assignment")]
    public async Task<IActionResult> Assign(int feedbackId, [FromBody] BranchFeedbackAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || request.OwnerStaffUserId <= 0 || string.IsNullOrWhiteSpace(request.Notes)) return BadRequest(new { error = "Select a resolution owner and document the assignment." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            const string sql = @"UPDATE dbo.FeedbackComplaints SET ResolutionOwnerStaffUserId=@Owner,IsEscalated=1,
ResolutionStatus=CASE WHEN ResolutionStatus IN(N'Pending',N'Urgent',N'Escalated') THEN N'In Progress' ELSE ResolutionStatus END,
ResolutionNotes=CASE WHEN ISNULL(ResolutionNotes,N'')=N'' THEN @Notes ELSE ResolutionNotes+CHAR(10)+@Notes END
WHERE FeedbackId=@Id AND BranchId=@BranchId AND IsArchived=0 AND EXISTS(SELECT 1 FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username WHERE u.BranchId=@BranchId AND u.IsActive=1 AND s.IsActive=1 AND s.StaffUserId=@Owner AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production'));";
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await using var command = new SqlCommand(sql, manager.Connection, transaction); Add(command, "@Owner", SqlDbType.Int, request.OwnerStaffUserId); Add(command, "@Notes", SqlDbType.NVarChar, request.Notes.Trim(), 500); Add(command, "@Id", SqlDbType.Int, feedbackId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new { error = "Select a branch complaint and active resolution owner." });
            AddCommonAudit(manager.Connection, transaction, manager, "Feedback Escalations", "Owner assigned", "FeedbackId=" + feedbackId + "; OwnerStaffUserId=" + request.OwnerStaffUserId + "; " + request.Notes.Trim());
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Feedback case owner could not be assigned"); }
    }

    [HttpPost("{feedbackId:int}/notes")]
    public async Task<IActionResult> AddUpdate(int feedbackId, [FromBody] BranchFeedbackUpdateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 500) return BadRequest(new { error = "Enter an update of 1-500 characters." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            const string sql = @"UPDATE dbo.FeedbackComplaints SET ResolutionNotes=CASE WHEN ISNULL(ResolutionNotes,N'')=N'' THEN @Notes ELSE ResolutionNotes+CHAR(10)+@Notes END
WHERE FeedbackId=@Id AND BranchId=@BranchId AND IsArchived=0;";
            await using (var command = new SqlCommand(sql, manager.Connection, transaction))
            {
                Add(command, "@Notes", SqlDbType.NVarChar, request.Notes.Trim(), 500); Add(command, "@Id", SqlDbType.Int, feedbackId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new { error = "The feedback case is no longer available in this branch." });
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Feedback Escalations", "Case update added", "FeedbackId=" + feedbackId + "; " + request.Notes.Trim());
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "The feedback update could not be saved"); }
    }

    [HttpPost("{feedbackId:int}/resolve")]
    public async Task<IActionResult> Resolve(int feedbackId, [FromBody] BranchFeedbackAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || request.OwnerStaffUserId <= 0 || string.IsNullOrWhiteSpace(request.Notes)) return BadRequest(new { error = "Select a resolution owner and document the resolution." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            const string sql = @"UPDATE dbo.FeedbackComplaints SET ResolutionOwnerStaffUserId=@Owner,ResolutionStatus=N'Resolved',IsEscalated=1,
ResolutionNotes=CASE WHEN ISNULL(ResolutionNotes,N'')=N'' THEN @Notes ELSE ResolutionNotes+CHAR(10)+@Notes END
WHERE FeedbackId=@Id AND BranchId=@BranchId AND IsArchived=0 AND EXISTS(SELECT 1 FROM dbo.Users u INNER JOIN dbo.StaffUsers s ON s.Username=u.Username WHERE u.BranchId=@BranchId AND u.IsActive=1 AND s.IsActive=1 AND s.StaffUserId=@Owner AND u.Role IN(N'Front Desk',N'FrontDesk',N'Production'));";
            await using (var command = new SqlCommand(sql, manager.Connection, transaction))
            {
                Add(command, "@Owner", SqlDbType.Int, request.OwnerStaffUserId); Add(command, "@Notes", SqlDbType.NVarChar, request.Notes.Trim(), 500); Add(command, "@Id", SqlDbType.Int, feedbackId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new { error = "The selected feedback record or branch resolution owner is no longer available." });
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Feedback Escalations", "Case resolved", "FeedbackId=" + feedbackId + "; OwnerStaffUserId=" + request.OwnerStaffUserId + "; " + request.Notes.Trim());
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Feedback case could not be resolved"); }
    }
}

public sealed class BranchFeedbackRecord { public int FeedbackId { get; set; } public int PrintOrderId { get; set; } public int OwnerStaffUserId { get; set; } public string TicketNumber { get; set; } = string.Empty; public string ClientName { get; set; } = string.Empty; public string Type { get; set; } = string.Empty; public string Subject { get; set; } = string.Empty; public string Message { get; set; } = string.Empty; public string ResolutionStatus { get; set; } = string.Empty; public string AssignedTo { get; set; } = string.Empty; public DateTime CreatedAt { get; set; } public List<BranchFeedbackActivityRecord> Activity { get; set; } = new(); }
public sealed class BranchFeedbackActivityRecord { public int FeedbackId { get; set; } public string Action { get; set; } = string.Empty; public string Details { get; set; } = string.Empty; public string Username { get; set; } = string.Empty; public DateTime CreatedAt { get; set; } }
public sealed class BranchFeedbackOwner { public int StaffUserId { get; set; } public string FullName { get; set; } = string.Empty; }
public sealed class BranchFeedbackAssignmentRequest { public int OwnerStaffUserId { get; set; } public string Notes { get; set; } = string.Empty; }
public sealed class BranchFeedbackUpdateRequest { public string Notes { get; set; } = string.Empty; }
