using System;
using System.Collections.Generic;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchDashboardDto
    {
        public string BranchName { get; set; }
        public string PeriodLabel { get; set; }
        public decimal PeriodRevenue { get; set; }
        public decimal RevenueTarget { get; set; }
        public int CompletedOrders { get; set; }
        public decimal OnTimeRate { get; set; }
        public int LowStockAlerts { get; set; }
        public int PendingOverrides { get; set; }
        public int OpenComplaints { get; set; }
        public int ActiveStaff { get; set; }
        public List<BranchSalesDayDto> SalesTrend { get; set; }
        public List<BranchApprovalDto> PendingRequests { get; set; }
    }
    public sealed class BranchSalesDayDto { public string DayLabel { get; set; } public decimal Revenue { get; set; } public decimal PreviousRevenue { get; set; } public int OrderCount { get; set; } public DateTime SalesDate { get; set; } public List<BranchProductBreakdownDto> TopProducts { get; set; } }
    public sealed class BranchProductBreakdownDto { public string Category { get; set; } public decimal Revenue { get; set; } public int OrderCount { get; set; } public DateTime SalesDate { get; set; } }
    public sealed class BranchApprovalDto { public int OverrideRequestId { get; set; } public string RequestCode { get; set; } public string TicketNumber { get; set; } public string InvoiceNumber { get; set; } public string RequestType { get; set; } public string ClientName { get; set; } public string PaymentMethod { get; set; } public string TypeTicket { get { return (string.IsNullOrWhiteSpace(RequestType) ? string.Empty : RequestType + " · ") + TicketNumber + Environment.NewLine + (string.IsNullOrWhiteSpace(ClientName) ? RequestedBy : ClientName) + " · " + Reason; } } public decimal Amount { get; set; } public string RequestedBy { get; set; } public string Reason { get; set; } public DateTime RequestedAt { get; set; } public string Status { get; set; } }
    public sealed class BranchStaffDto { public int StaffUserId { get; set; } public string Username { get; set; } public string FirstName { get; set; } public string LastName { get; set; } public string FullName { get; set; } public string EmailAddress { get; set; } public string RoleName { get; set; } public bool IsActive { get; set; } public bool IsOnShift { get; set; } public bool IsArchived { get; set; } public int OrdersHandled { get; set; } public int CompletedJobs { get; set; } public decimal TurnaroundRate { get; set; } public int ReworkCount { get; set; } public decimal ReworkRate { get; set; } public decimal AverageTurnaroundMinutes { get; set; } public int FastestTurnaroundMinutes { get; set; } }
    public sealed class BranchMaterialDto { public int MaterialId { get; set; } public string MaterialCode { get; set; } public string MaterialName { get; set; } public string Category { get; set; } public string Unit { get; set; } public string UnitOfMeasure { get; set; } public decimal CurrentStock { get; set; } public decimal QuantityOnHand { get; set; } public decimal ReorderLevel { get; set; } public decimal UnitCost { get; set; } public bool IsArchived { get; set; } public string StockStatus { get; set; } }
    public sealed class BranchMaterialDetailsDto { public BranchMaterialDto Material { get; set; } public List<BranchMaterialBatchDto> Batches { get; set; } public List<BranchStockHistoryDto> Movements { get; set; } }
    public sealed class BranchMaterialBatchDto { public int MaterialId { get; set; } public string MaterialName { get; set; } public int BatchId { get; set; } public string BatchCode { get; set; } public string SupplierReference { get; set; } public DateTime ReceivedDate { get; set; } public DateTime? ExpiryDate { get; set; } public decimal InitialQty { get; set; } public decimal RemainingQty { get; set; } public decimal UnitCost { get; set; } }
    public sealed class StockBatchLineRequest { public int MaterialId { get; set; } public decimal Quantity { get; set; } public decimal UnitCost { get; set; } public string BatchCode { get; set; } public DateTime? ExpiryDate { get; set; } }
    public sealed class BranchEquipmentDto { public int EquipmentId { get; set; } public string EquipmentName { get; set; } public string MachineType { get; set; } public string MachineStatus { get; set; } public string DownReason { get; set; } public DateTime? UpdatedAt { get; set; } }
    public sealed class BranchEquipmentDiagnosticsDto { public int EquipmentId { get; set; } public string EquipmentName { get; set; } public string MachineType { get; set; } public string MachineStatus { get; set; } public string DownReason { get; set; } public DateTime? UpdatedAt { get; set; } public int ActiveJobCount { get; set; } public int DowntimeMinutes { get; set; } public int IncidentCount { get; set; } public List<BranchEquipmentActiveJobDto> ActiveJobs { get; set; } }
    public sealed class BranchEquipmentActiveJobDto { public string TicketNumber { get; set; } public string ProductionStatus { get; set; } public string ProductCategory { get; set; } }
    public sealed class BranchEquipmentIncidentDto { public string IncidentId { get; set; } public int EquipmentId { get; set; } public string MachineName { get; set; } public string MachineType { get; set; } public string MachineStatus { get; set; } public string IncidentStatus { get; set; } public string IssueCategory { get; set; } public string ReportedIssue { get; set; } public DateTime StartedAt { get; set; } public DateTime? ResolvedAt { get; set; } public string LoggedBy { get; set; } public int AffectedTicketCount { get; set; } public List<string> AffectedTickets { get; set; } public List<BranchEquipmentTimelineDto> Timeline { get; set; } }
    public sealed class BranchEquipmentTimelineDto { public string Action { get; set; } public string Details { get; set; } public string Username { get; set; } public DateTime CreatedAt { get; set; } }
    public sealed class BranchFeedbackDto { public int FeedbackId { get; set; } public int PrintOrderId { get; set; } public int OwnerStaffUserId { get; set; } public string TicketNumber { get; set; } public string ClientName { get; set; } public string Type { get; set; } public string Subject { get; set; } public string Message { get; set; } public string ResolutionStatus { get; set; } public string AssignedTo { get; set; } public DateTime CreatedAt { get; set; } public List<BranchFeedbackActivityDto> Activity { get; set; } }
    public sealed class BranchFeedbackActivityDto { public string Action { get; set; } public string Details { get; set; } public string Username { get; set; } public DateTime CreatedAt { get; set; } }
    public sealed class BranchOwnerDto { public int StaffUserId { get; set; } public string FullName { get; set; } }
    public sealed class BranchMetricDto { public string Label { get; set; } public decimal Value { get; set; } public int OrderCount { get; set; } }
    public sealed class BranchReportDto { public string RecordType { get; set; } public string Reference { get; set; } public string ClientOrStaff { get; set; } public string Detail { get; set; } public decimal Amount { get; set; } public string Status { get; set; } public DateTime? CreatedAt { get; set; } }
    public sealed class BranchWeeklyMetricDto { public string Metric { get; set; } public string ThisWeek { get; set; } public string LastWeek { get; set; } public string Change { get; set; } public decimal Difference { get; set; } public bool HasComparison { get; set; } public bool IsImprovement { get; set; } }
    public sealed class BranchReportsResponse { public string BranchName { get; set; } public List<BranchWeeklyMetricDto> WeeklyMetrics { get; set; } public List<BranchReportDto> Details { get; set; } }
    public sealed class BranchReportExportDto { public int LogId { get; set; } public string Reference { get; set; } public string Title { get; set; } public string Format { get; set; } public long SizeBytes { get; set; } public string FromDate { get; set; } public string ToDate { get; set; } public string CompareWith { get; set; } public string IncludeSections { get; set; } public DateTime CreatedAt { get; set; } }
    public sealed class BranchDowntimeDto { public int LogId { get; set; } public string Username { get; set; } public string Action { get; set; } public string Details { get; set; } public DateTime CreatedAt { get; set; } }
    public sealed class BranchStockHistoryDto { public int LogId { get; set; } public string Username { get; set; } public string Details { get; set; } public DateTime CreatedAt { get; set; } }
    public sealed class BranchSupplierDto { public int SupplierId { get; set; } public string SupplierName { get; set; } }
    public sealed class BranchShiftNoteDto { public string Username { get; set; } public string Details { get; set; } public string Category { get; set; } public DateTime? ShiftDate { get; set; } public DateTime CreatedAt { get; set; } }
    public sealed class BranchMutationDto { public bool Success { get; set; } public int AffectedCount { get; set; } public string Message { get; set; } }
}
