using System.Data;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace PrintCraft.api.Controllers.BranchManager;

[ApiController]
[Route("api/branchmanager/equipment")]
public sealed class BranchManagerEquipmentController : BranchManagerControllerBase
{
    public BranchManagerEquipmentController(IConfiguration configuration) : base(configuration) { }

    [HttpGet]
    public async Task<IActionResult> GetEquipment([FromQuery] string? search, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT EquipmentId,MachineName AS EquipmentName,MachineType,Status AS MachineStatus,DowntimeReason AS DownReason,UpdatedAt FROM dbo.Equipment WHERE BranchId=@BranchId AND (@Search=N'' OR MachineName LIKE @Like OR ISNULL(MachineType,N'') LIKE @Like) AND (@Status=N'' OR (@Status=N'Operational' AND Status=N'Operational') OR (@Status=N'Maintenance' AND Status<>N'Operational')) ORDER BY MachineName;", manager.Connection);
            var term = search?.Trim() ?? string.Empty; var filter = status == "All Machines" ? string.Empty : status?.Trim() ?? string.Empty;
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Search", SqlDbType.NVarChar, term, 200); Add(command, "@Like", SqlDbType.NVarChar, term.Length == 0 ? string.Empty : "%" + term + "%", 202); Add(command, "@Status", SqlDbType.NVarChar, filter, 40);
            return Ok(await ReadListAsync(command, reader => new BranchEquipmentRecord { EquipmentId = Integer(reader, 0), EquipmentName = Text(reader, 1), MachineType = Text(reader, 2), MachineStatus = Text(reader, 3), DownReason = Text(reader, 4), UpdatedAt = NullableDate(reader, 5) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Branch equipment could not be loaded"); }
    }

    [HttpGet("{equipmentId:int}/diagnostics")]
    public async Task<IActionResult> GetDiagnostics(int equipmentId, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            EquipmentDiagnosticsRecord result;
            const string machineSql = @"SELECT e.EquipmentId,e.MachineName,e.MachineType,e.Status,e.DowntimeReason,e.UpdatedAt,
(SELECT COUNT(1) FROM dbo.PrintOrders o WHERE o.BranchId=e.BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(o.AssignedEquipment,N''),o.EquipmentName)))=LTRIM(RTRIM(e.MachineName)) AND o.ProductionStatus IN (N'Queued',N'Printing') AND ISNULL(o.IsArchived,0)=0),
CASE WHEN e.Status=N'Operational' THEN 0 ELSE DATEDIFF(minute,e.UpdatedAt,SYSUTCDATETIME()) END,
(SELECT COUNT(1) FROM dbo.AuditLogs a WHERE a.Module=N'Machine Downtime' AND a.Action=N'Status Changed' AND a.BranchId=e.BranchId AND a.Details LIKE N'%Machine='+e.MachineName+N';%')
FROM dbo.Equipment e WHERE e.EquipmentId=@EquipmentId AND e.BranchId=@BranchId;";
            await using (var command = new SqlCommand(machineSql, manager.Connection))
            {
                Add(command, "@EquipmentId", SqlDbType.Int, equipmentId); Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken)) return NotFound(new { error = "The selected machine is not assigned to this branch." });
                result = new EquipmentDiagnosticsRecord { EquipmentId = Integer(reader, 0), EquipmentName = Text(reader, 1), MachineType = Text(reader, 2), MachineStatus = Text(reader, 3), DownReason = Text(reader, 4), UpdatedAt = NullableDate(reader, 5), ActiveJobCount = Integer(reader, 6), DowntimeMinutes = Integer(reader, 7), IncidentCount = Integer(reader, 8), ActiveJobs = new List<EquipmentActiveJobRecord>() };
            }
            await using (var command = new SqlCommand("SELECT TicketNumber,ProductionStatus,ProductCategory FROM dbo.PrintOrders WHERE BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(AssignedEquipment,N''),EquipmentName)))=@Machine AND ProductionStatus IN (N'Queued',N'Printing') AND ISNULL(IsArchived,0)=0 ORDER BY CASE WHEN ProductionStatus=N'Printing' THEN 0 ELSE 1 END,CreatedAt;", manager.Connection))
            {
                Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Machine", SqlDbType.NVarChar, result.EquipmentName, 100);
                result.ActiveJobs = await ReadListAsync(command, reader => new EquipmentActiveJobRecord { TicketNumber = Text(reader, 0), ProductionStatus = Text(reader, 1), ProductCategory = Text(reader, 2) }, cancellationToken);
            }
            return Ok(result);
        }
        catch (Exception exception) { return ServiceError(exception, "Machine diagnostics could not be loaded"); }
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var command = new SqlCommand("SELECT TOP (200) LogId,Username,Details,CreatedAt,Action FROM dbo.AuditLogs WHERE Module=N'Machine Downtime' AND BranchId=@BranchId ORDER BY CreatedAt DESC,LogId DESC;", manager.Connection);
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            return Ok(await ReadListAsync(command, reader => new BranchDowntimeRecord { LogId = Integer(reader, 0), Username = Text(reader, 1), Details = Text(reader, 2), CreatedAt = reader.GetDateTime(3), Action = Text(reader, 4) }, cancellationToken));
        }
        catch (Exception exception) { return ServiceError(exception, "Equipment downtime history could not be loaded"); }
    }

    [HttpGet("incidents")]
    public async Task<IActionResult> GetIncidents(CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var machineCommand = new SqlCommand("SELECT EquipmentId,MachineName,MachineType,Status,DowntimeReason,UpdatedAt FROM dbo.Equipment WHERE BranchId=@BranchId ORDER BY MachineName;", manager.Connection);
            Add(machineCommand, "@BranchId", SqlDbType.Int, manager.BranchId);
            var machines = await ReadListAsync(machineCommand, reader => new BranchEquipmentRecord { EquipmentId = Integer(reader, 0), EquipmentName = Text(reader, 1), MachineType = Text(reader, 2), MachineStatus = Text(reader, 3), DownReason = Text(reader, 4), UpdatedAt = NullableDate(reader, 5) }, cancellationToken);
            var machineByName = new Dictionary<string, BranchEquipmentRecord>(StringComparer.OrdinalIgnoreCase);
            foreach (var machine in machines) machineByName[machine.EquipmentName] = machine;

            await using var command = new SqlCommand(@"SELECT a.LogId,COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(s.FirstName,N' ',s.LastName))),N''),a.Username),a.Details,a.CreatedAt,a.Action
FROM dbo.AuditLogs a LEFT JOIN dbo.StaffUsers s ON s.Username=a.Username
WHERE a.Module=N'Machine Downtime' AND a.BranchId=@BranchId ORDER BY a.CreatedAt,a.LogId;", manager.Connection);
            Add(command, "@BranchId", SqlDbType.Int, manager.BranchId);
            var events = await ReadListAsync(command, reader => new BranchDowntimeRecord { LogId = Integer(reader, 0), Username = Text(reader, 1), Details = Text(reader, 2), CreatedAt = reader.GetDateTime(3), Action = Text(reader, 4) }, cancellationToken);
            var incidents = new List<EquipmentDowntimeIncidentRecord>();
            var activeByMachine = new Dictionary<string, EquipmentDowntimeIncidentRecord>(StringComparer.OrdinalIgnoreCase);

            foreach (var historyEvent in events)
            {
                var machineName = AuditValue(historyEvent.Details, "Machine");
                if (string.IsNullOrWhiteSpace(machineName)) continue;
                if (historyEvent.Action == "Status Changed")
                {
                    var status = AuditValue(historyEvent.Details, "Status");
                    if (status != "Maintenance" && status != "Down") continue;
                    activeByMachine.TryGetValue(machineName, out var incident);
                    var isNewIncident = incident == null;
                    if (incident == null)
                    {
                        BranchEquipmentRecord? machine;
                        machineByName.TryGetValue(machineName, out machine);
                        incident = new EquipmentDowntimeIncidentRecord
                        {
                            IncidentId = "INC-" + historyEvent.LogId.ToString("D6", System.Globalization.CultureInfo.InvariantCulture),
                            EquipmentId = machine == null ? 0 : machine.EquipmentId,
                            MachineName = machineName,
                            MachineType = machine == null ? string.Empty : machine.MachineType,
                            StartedAt = historyEvent.CreatedAt,
                            LoggedBy = historyEvent.Username,
                            IncidentStatus = status == "Maintenance" ? "In repair" : "Diagnosing",
                            MachineStatus = status,
                            Timeline = new List<EquipmentDowntimeTimelineRecord>()
                        };
                        incidents.Add(incident);
                        activeByMachine[machineName] = incident;
                    }
                    incident.MachineStatus = status;
                    incident.IncidentStatus = status == "Maintenance" ? "In repair" : "Diagnosing";
                    incident.IssueCategory = AuditValue(historyEvent.Details, "Category");
                    incident.ReportedIssue = AuditValue(historyEvent.Details, "Reason");
                    int affected;
                    if (int.TryParse(AuditValue(historyEvent.Details, "Rerouted queued tickets"), out affected)) incident.AffectedTicketCount = affected;
                    var ticketList = AuditValue(historyEvent.Details, "Affected tickets");
                    if (!string.IsNullOrWhiteSpace(ticketList)) incident.AffectedTickets = ticketList.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(value => value.Trim()).Where(value => value.Length > 0).ToList();
                    var timelineDetails = "Category: " + incident.IssueCategory + " · " + incident.ReportedIssue;
                    timelineDetails += incident.AffectedTicketCount > 0 ? " · Rerouted " + incident.AffectedTicketCount + " queued tickets" : " · No queued tickets required rerouting";
                    AddIncidentTimeline(incident, historyEvent, isNewIncident ? "Downtime reported" : "Downtime updated", timelineDetails);
                }
                else if (historyEvent.Action == "Incident Updated")
                {
                    if (!activeByMachine.TryGetValue(machineName, out var incident) || incident == null) continue;
                    var status = AuditValue(historyEvent.Details, "Status");
                    if (status == "Maintenance" || status == "Down")
                    {
                        incident.MachineStatus = status;
                        incident.IncidentStatus = status == "Maintenance" ? "In repair" : "Diagnosing";
                    }
                    var category = AuditValue(historyEvent.Details, "Category");
                    var reason = AuditValue(historyEvent.Details, "Reason");
                    if (!string.IsNullOrWhiteSpace(category)) incident.IssueCategory = category;
                    if (!string.IsNullOrWhiteSpace(reason)) incident.ReportedIssue = reason;
                    AddIncidentTimeline(incident, historyEvent, "Incident updated", reason);
                }
                else if (historyEvent.Action == "Machine Operational")
                {
                    if (!activeByMachine.TryGetValue(machineName, out var incident) || incident == null) continue;
                    incident.IncidentStatus = "Resolved";
                    incident.MachineStatus = "Operational";
                    incident.ResolvedAt = historyEvent.CreatedAt;
                    AddIncidentTimeline(incident, historyEvent, "Machine restored", AuditValue(historyEvent.Details, "Recovery"));
                    activeByMachine.Remove(machineName);
                }
            }

            foreach (var machine in machines)
            {
                if (string.Equals(machine.MachineStatus, "Operational", StringComparison.OrdinalIgnoreCase))
                {
                    if (activeByMachine.TryGetValue(machine.EquipmentName, out var openIncident) && openIncident != null)
                    {
                        openIncident.IncidentStatus = "Resolved";
                        openIncident.MachineStatus = "Operational";
                        openIncident.ResolvedAt = machine.UpdatedAt;
                        openIncident.Timeline.Add(new EquipmentDowntimeTimelineRecord { Action = "Equipment status synchronized", Details = "Machine is operational.", Username = "System", CreatedAt = machine.UpdatedAt ?? DateTime.UtcNow });
                        activeByMachine.Remove(machine.EquipmentName);
                    }
                    continue;
                }

                if (activeByMachine.ContainsKey(machine.EquipmentName))
                {
                    var active = activeByMachine[machine.EquipmentName];
                    active.MachineStatus = machine.MachineStatus;
                    active.IncidentStatus = machine.MachineStatus == "Maintenance" ? "In repair" : "Diagnosing";
                    active.MachineType = machine.MachineType;
                    continue;
                }

                var synthetic = new EquipmentDowntimeIncidentRecord
                {
                    IncidentId = "INC-E" + machine.EquipmentId.ToString("D5", System.Globalization.CultureInfo.InvariantCulture),
                    EquipmentId = machine.EquipmentId,
                    MachineName = machine.EquipmentName,
                    MachineType = machine.MachineType,
                    MachineStatus = machine.MachineStatus,
                    IncidentStatus = machine.MachineStatus == "Maintenance" ? "In repair" : "Diagnosing",
                    IssueCategory = "Equipment status",
                    ReportedIssue = machine.DownReason,
                    StartedAt = machine.UpdatedAt ?? DateTime.UtcNow,
                    LoggedBy = "System",
                    Timeline = new List<EquipmentDowntimeTimelineRecord>
                    {
                        new() { Action = "Downtime reported", Details = machine.DownReason, Username = "System", CreatedAt = machine.UpdatedAt ?? DateTime.UtcNow }
                    }
                };
                incidents.Add(synthetic);
                activeByMachine[machine.EquipmentName] = synthetic;
            }

            return Ok(incidents.OrderByDescending(incident => incident.StartedAt).ToList());
        }
        catch (Exception exception) { return ServiceError(exception, "Machine incidents could not be loaded"); }
    }

    [HttpGet("reroute-preview")]
    public async Task<IActionResult> GetReroutePreview([FromQuery] string equipment, CancellationToken cancellationToken)
    {
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            var queuedTickets = new List<string>();
            await using (var command = new SqlCommand("SELECT TicketNumber FROM dbo.PrintOrders WHERE BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(AssignedEquipment,N''),EquipmentName)))=LTRIM(RTRIM(@Equipment)) AND ProductionStatus=N'Queued' AND ISNULL(IsArchived,0)=0 ORDER BY DueDate,CreatedAt;", manager.Connection))
            {
                Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Equipment", SqlDbType.NVarChar, equipment ?? string.Empty, 100);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken)) queuedTickets.Add(Text(reader, 0));
            }
            var machines = new List<string>();
            await using (var command = new SqlCommand("SELECT MachineName FROM dbo.Equipment WHERE BranchId=@BranchId AND Status=N'Operational' AND MachineName<>@Equipment ORDER BY MachineName;", manager.Connection))
            {
                Add(command, "@BranchId", SqlDbType.Int, manager.BranchId); Add(command, "@Equipment", SqlDbType.NVarChar, equipment ?? string.Empty, 100);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken); while (await reader.ReadAsync(cancellationToken)) machines.Add(Text(reader, 0));
            }
            return Ok(new EquipmentReroutePreview { QueuedTickets = queuedTickets.Count, QueuedTicketNumbers = queuedTickets, AvailableEquipment = machines });
        }
        catch (Exception exception) { return ServiceError(exception, "Equipment reroute options could not be loaded"); }
    }

    [HttpPost("downtime")]
    public async Task<IActionResult> ReportDowntime([FromBody] ReportDowntimeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.EquipmentName) || (request.Status != "Maintenance" && request.Status != "Down") || string.IsNullOrWhiteSpace(request.IssueCategory) || request.IssueCategory.Trim().Length > 60 || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 250)
                return BadRequest(new { error = "Choose an assigned machine, issue category, Maintenance or Down status, and a downtime reason of 1-250 characters." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var affectedTickets = new List<string>();
            await using (var count = new SqlCommand("SELECT TicketNumber FROM dbo.PrintOrders WITH(UPDLOCK,HOLDLOCK) WHERE BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(AssignedEquipment,N''),EquipmentName)))=LTRIM(RTRIM(@Equipment)) AND ProductionStatus=N'Queued' AND ISNULL(IsArchived,0)=0 ORDER BY DueDate,CreatedAt;", manager.Connection, transaction))
            {
                Add(count, "@BranchId", SqlDbType.Int, manager.BranchId); Add(count, "@Equipment", SqlDbType.NVarChar, request.EquipmentName, 100);
                await using var reader = await count.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken)) affectedTickets.Add(Text(reader, 0));
            }
            var queued = affectedTickets.Count;
            var target = request.TargetEquipment?.Trim() ?? string.Empty;
            if (queued > 0)
            {
                await using var validate = new SqlCommand("SELECT COUNT(1) FROM dbo.Equipment WITH(UPDLOCK,HOLDLOCK) WHERE BranchId=@BranchId AND MachineName=@Target AND Status=N'Operational' AND MachineName<>@Equipment;", manager.Connection, transaction);
                Add(validate, "@BranchId", SqlDbType.Int, manager.BranchId); Add(validate, "@Target", SqlDbType.NVarChar, target, 100); Add(validate, "@Equipment", SqlDbType.NVarChar, request.EquipmentName, 100);
                if (Convert.ToInt32(await validate.ExecuteScalarAsync(cancellationToken)) != 1) return BadRequest(new { error = "Select another operational machine in this branch to reroute queued tickets." });
            }
            await using (var update = new SqlCommand("UPDATE dbo.Equipment SET Status=@Status,DowntimeReason=@Reason,UpdatedAt=SYSUTCDATETIME() WHERE BranchId=@BranchId AND MachineName=@Equipment;", manager.Connection, transaction))
            {
                Add(update, "@Status", SqlDbType.NVarChar, request.Status, 40); Add(update, "@Reason", SqlDbType.NVarChar, request.Reason.Trim(), 250); Add(update, "@BranchId", SqlDbType.Int, manager.BranchId); Add(update, "@Equipment", SqlDbType.NVarChar, request.EquipmentName.Trim(), 100);
                if (await update.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new { error = "The selected machine is not assigned to this branch." });
            }
            if (queued > 0)
            {
                await using var reroute = new SqlCommand("UPDATE dbo.PrintOrders SET EquipmentName=@Target,AssignedEquipment=@Target WHERE BranchId=@BranchId AND LTRIM(RTRIM(COALESCE(NULLIF(AssignedEquipment,N''),EquipmentName)))=LTRIM(RTRIM(@Equipment)) AND ProductionStatus=N'Queued' AND ISNULL(IsArchived,0)=0;", manager.Connection, transaction);
                Add(reroute, "@Target", SqlDbType.NVarChar, target, 100); Add(reroute, "@BranchId", SqlDbType.Int, manager.BranchId); Add(reroute, "@Equipment", SqlDbType.NVarChar, request.EquipmentName.Trim(), 100); await reroute.ExecuteNonQueryAsync(cancellationToken);
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Machine Downtime", "Status Changed", "Machine=" + request.EquipmentName.Trim() + "; Status=" + request.Status + "; Rerouted queued tickets=" + queued + "; Category=" + SafeAuditValue(request.IssueCategory) + "; Reason=" + SafeAuditValue(request.Reason));
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true, affectedCount = queued });
        }
        catch (Exception exception) { return ServiceError(exception, "Machine downtime could not be recorded"); }
    }

    [HttpPut("{equipmentId:int}/incident")]
    public async Task<IActionResult> UpdateIncident(int equipmentId, [FromBody] UpdateEquipmentIncidentRequest request, CancellationToken cancellationToken)
    {
        if (request == null || (request.Status != "Maintenance" && request.Status != "Down") || string.IsNullOrWhiteSpace(request.IssueCategory) || request.IssueCategory.Trim().Length > 60 || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 250)
            return BadRequest(new { error = "Choose an issue category, active status, and a downtime reason of 1-250 characters." });
        try
        {
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await using (var update = new SqlCommand("UPDATE dbo.Equipment SET Status=@Status,DowntimeReason=@Reason,UpdatedAt=SYSUTCDATETIME() WHERE EquipmentId=@EquipmentId AND BranchId=@BranchId AND Status<>N'Operational';", manager.Connection, transaction))
            {
                Add(update, "@Status", SqlDbType.NVarChar, request.Status, 40);
                Add(update, "@Reason", SqlDbType.NVarChar, request.Reason.Trim(), 250);
                Add(update, "@EquipmentId", SqlDbType.Int, equipmentId);
                Add(update, "@BranchId", SqlDbType.Int, manager.BranchId);
                if (await update.ExecuteNonQueryAsync(cancellationToken) != 1) return NotFound(new { error = "The active incident is no longer assigned to this branch." });
            }
            await using (var machine = new SqlCommand("SELECT MachineName FROM dbo.Equipment WHERE EquipmentId=@EquipmentId AND BranchId=@BranchId;", manager.Connection, transaction))
            {
                Add(machine, "@EquipmentId", SqlDbType.Int, equipmentId); Add(machine, "@BranchId", SqlDbType.Int, manager.BranchId);
                var machineName = Convert.ToString(await machine.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
                AddCommonAudit(manager.Connection, transaction, manager, "Machine Downtime", "Incident Updated", "Machine=" + machineName + "; Status=" + request.Status + "; Category=" + SafeAuditValue(request.IssueCategory) + "; Reason=" + SafeAuditValue(request.Reason));
            }
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "The machine incident could not be updated"); }
    }

    [HttpPost("operational")]
    public async Task<IActionResult> MarkOperational([FromBody] RestoreEquipmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.EquipmentName) || string.IsNullOrWhiteSpace(request.RecoveryNote) || request.RecoveryNote.Trim().Length > 300) return BadRequest(new { error = "Choose an equipment record and enter a recovery note of 1-300 characters." });
            await using var manager = await OpenManagerContextAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await manager.Connection.BeginTransactionAsync(cancellationToken);
            await using (var update = new SqlCommand("UPDATE dbo.Equipment SET Status=N'Operational',DowntimeReason=NULL,UpdatedAt=SYSUTCDATETIME() WHERE BranchId=@BranchId AND MachineName=@Equipment AND Status<>N'Operational';", manager.Connection, transaction))
            {
                Add(update, "@BranchId", SqlDbType.Int, manager.BranchId);
                Add(update, "@Equipment", SqlDbType.NVarChar, request.EquipmentName.Trim(), 100);
                if (await update.ExecuteNonQueryAsync(cancellationToken) != 1)
                {
                    await using var exists = new SqlCommand("SELECT COUNT(1) FROM dbo.Equipment WHERE BranchId=@BranchId AND MachineName=@Equipment;", manager.Connection, transaction);
                    Add(exists, "@BranchId", SqlDbType.Int, manager.BranchId);
                    Add(exists, "@Equipment", SqlDbType.NVarChar, request.EquipmentName.Trim(), 100);
                    if (Convert.ToInt32(await exists.ExecuteScalarAsync(cancellationToken)) > 0) return Conflict(new { error = "The machine is already operational; there is no active incident to resolve." });
                    return NotFound(new { error = "The selected machine is not assigned to this branch." });
                }
            }
            AddCommonAudit(manager.Connection, transaction, manager, "Machine Downtime", "Machine Operational", "Machine=" + request.EquipmentName.Trim() + "; Status=Operational; Recovery=" + SafeAuditValue(request.RecoveryNote));
            await transaction.CommitAsync(cancellationToken); return Ok(new { success = true });
        }
        catch (Exception exception) { return ServiceError(exception, "Equipment could not be restored"); }
    }

    private static void AddIncidentTimeline(EquipmentDowntimeIncidentRecord incident, BranchDowntimeRecord historyEvent, string action, string details)
    {
        incident.Timeline.Add(new EquipmentDowntimeTimelineRecord { Action = action, Details = details ?? string.Empty, Username = historyEvent.Username, CreatedAt = historyEvent.CreatedAt });
    }

    private static string AuditValue(string details, string key)
    {
        var prefix = key + "=";
        foreach (var part in (details ?? string.Empty).Split(';'))
        {
            var value = part.Trim();
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return value.Substring(prefix.Length).Trim();
        }
        return string.Empty;
    }

    private static string SafeAuditValue(string value) => (value ?? string.Empty).Trim().Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ');
}

public sealed class BranchEquipmentRecord { public int EquipmentId { get; set; } public string EquipmentName { get; set; } = string.Empty; public string MachineType { get; set; } = string.Empty; public string MachineStatus { get; set; } = string.Empty; public string DownReason { get; set; } = string.Empty; public DateTime? UpdatedAt { get; set; } }
public sealed class EquipmentDiagnosticsRecord { public int EquipmentId { get; set; } public string EquipmentName { get; set; } = string.Empty; public string MachineType { get; set; } = string.Empty; public string MachineStatus { get; set; } = string.Empty; public string DownReason { get; set; } = string.Empty; public DateTime? UpdatedAt { get; set; } public int ActiveJobCount { get; set; } public int DowntimeMinutes { get; set; } public int IncidentCount { get; set; } public List<EquipmentActiveJobRecord> ActiveJobs { get; set; } = new(); }
public sealed class EquipmentDowntimeIncidentRecord { public string IncidentId { get; set; } = string.Empty; public int EquipmentId { get; set; } public string MachineName { get; set; } = string.Empty; public string MachineType { get; set; } = string.Empty; public string MachineStatus { get; set; } = string.Empty; public string IncidentStatus { get; set; } = string.Empty; public string IssueCategory { get; set; } = string.Empty; public string ReportedIssue { get; set; } = string.Empty; public DateTime StartedAt { get; set; } public DateTime? ResolvedAt { get; set; } public string LoggedBy { get; set; } = string.Empty; public int AffectedTicketCount { get; set; } public List<string> AffectedTickets { get; set; } = new(); public List<EquipmentDowntimeTimelineRecord> Timeline { get; set; } = new(); }
public sealed class EquipmentDowntimeTimelineRecord { public string Action { get; set; } = string.Empty; public string Details { get; set; } = string.Empty; public string Username { get; set; } = string.Empty; public DateTime CreatedAt { get; set; } }
public sealed class EquipmentActiveJobRecord { public string TicketNumber { get; set; } = string.Empty; public string ProductionStatus { get; set; } = string.Empty; public string ProductCategory { get; set; } = string.Empty; }
public sealed class BranchDowntimeRecord { public int LogId { get; set; } public string Username { get; set; } = string.Empty; public string Details { get; set; } = string.Empty; public DateTime CreatedAt { get; set; } public string Action { get; set; } = string.Empty; }
public sealed class EquipmentReroutePreview { public int QueuedTickets { get; set; } public List<string> QueuedTicketNumbers { get; set; } = new(); public List<string> AvailableEquipment { get; set; } = new(); }
public sealed class ReportDowntimeRequest { public string EquipmentName { get; set; } = string.Empty; public string Status { get; set; } = string.Empty; public string IssueCategory { get; set; } = string.Empty; public string Reason { get; set; } = string.Empty; public string? TargetEquipment { get; set; } }
public sealed class UpdateEquipmentIncidentRequest { public string Status { get; set; } = string.Empty; public string IssueCategory { get; set; } = string.Empty; public string Reason { get; set; } = string.Empty; }
public sealed class RestoreEquipmentRequest { public string EquipmentName { get; set; } = string.Empty; public string? RecoveryNote { get; set; } }
