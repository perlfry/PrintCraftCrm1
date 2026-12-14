using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerApprovalsForm : BranchManagerPageForm
    {
        private static readonly Color Inset = Color.FromArgb(248, 250, 252);
        private static readonly Color Hairline = Color.FromArgb(226, 232, 240);
        private DataGridView grid;
        private TextBox search, decisionNote, requesterReason;
        private ComboBox requestType;
        private Label requestSubtitle, requestStatus, requestTypeText, requestAmount, ticketValue, invoiceValue, requesterValue, paymentValue;
        private Label pendingTab, approvedTab, rejectedTab;
        private Button approveButton, rejectButton, historyButton;
        private BranchApprovalDto selected;
        private string activeStatus = "Pending";
        private bool historyOnly;
        private int pendingCount;

        public BranchManagerApprovalsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Voids & Refunds")
        {
            BuildPage();
            LoadRequests();
            StartAutoRefresh(LoadRequests, "Branch approval requests could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Voids & Refunds", AutoSize = true, Location = new Point(0, 17), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            var subtitle = new Label { Text = "Review exceptions with a clear decision and a complete audit trail.", Location = new Point(0, 53), Size = new Size(600, 20), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, UseMnemonic = false };
            historyButton = ActionButton("Decision history", false);
            historyButton.Size = new Size(144, 36);
            historyButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            historyButton.Click += delegate
            {
                historyOnly = !historyOnly;
                activeStatus = historyOnly ? "All" : "Pending";
                historyButton.Text = historyOnly ? "Back to requests" : "Decision history";
                UpdateTabs();
                LoadRequests();
            };
            header.Controls.Add(subtitle);
            header.Controls.Add(historyButton);
            header.Resize += delegate { historyButton.Left = header.ClientSize.Width - historyButton.Width; subtitle.Width = Math.Max(0, historyButton.Left - 12); };
            layout.Controls.Add(header, 0, 0);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            var list = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Padding = new Padding(14), Margin = new Padding(0, 0, 8, 0) };
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            list.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            var listHeading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            listHeading.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            listHeading.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            listHeading.Controls.Add(new Label { Text = "Override requests", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false }, 0, 0);
            listHeading.Controls.Add(new Label { Text = "Only Branch Managers can approve or reject requests.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false }, 0, 1);
            list.Controls.Add(listHeading, 0, 0);
            var tabs = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            pendingTab = CreateTab("Pending (0)", "Pending");
            approvedTab = CreateTab("Approved", "Approved");
            rejectedTab = CreateTab("Rejected", "Rejected");
            tabs.Controls.Add(pendingTab, 0, 0);
            tabs.Controls.Add(approvedTab, 1, 0);
            tabs.Controls.Add(rejectedTab, 2, 0);
            list.Controls.Add(tabs, 0, 1);
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138F));
            search = new TextBox { Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 8, 2) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(search, "Search request, invoice, or ticket...");
            search.TextChanged += delegate { LoadRequests(); };
            requestType = new ComboBox { Dock = DockStyle.Fill, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 0, 2) };
            requestType.Items.AddRange(new object[] { "All request types", "Refund", "Void" });
            requestType.SelectedIndex = 0;
            requestType.SelectedIndexChanged += delegate { LoadRequests(); };
            filters.Controls.Add(search, 0, 0);
            filters.Controls.Add(requestType, 1, 0);
            list.Controls.Add(filters, 0, 2);

            grid = CreateGrid();
            grid.AutoGenerateColumns = false;
            grid.RowTemplate.Height = 54;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RequestCode", HeaderText = "REQ # / REQUESTED BY", FillWeight = 35, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "TicketNumber", HeaderText = "TYPE / TICKET", FillWeight = 24, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Amount", HeaderText = "AMOUNT", FillWeight = 21, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RequestedAt", HeaderText = "SUBMITTED", FillWeight = 22, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns[2].DefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            grid.SelectionChanged += delegate { ShowSelected(); };
            grid.CellPainting += PaintRequestCells;
            grid.CellFormatting += FormatRequestCells;
            list.Controls.Add(grid, 0, 3);
            var auditNotice = new Panel { Dock = DockStyle.Fill, BackColor = Inset, Padding = new Padding(10, 7, 10, 6), Margin = new Padding(0, 8, 0, 0) };
            auditNotice.Controls.Add(new Label { Text = "Every decision leaves a trail. The requester, reason, manager, and decision time are retained for audit.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false });
            BorderPanel(auditNotice, Color.FromArgb(203, 213, 225));
            list.Controls.Add(auditNotice, 0, 4);
            split.Controls.Add(Card(list, Padding.Empty), 0, 0);
            split.Controls.Add(BuildDetailsSurface(), 1, 0);
            layout.Controls.Add(split, 0, 1);
            PageHostPanel.Controls.Add(layout);
            UpdateTabs();
        }

        private Control BuildDetailsSurface()
        {
            var surface = Surface();
            surface.Dock = DockStyle.Fill;
            surface.Margin = new Padding(8, 0, 0, 0);
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(14, 12, 14, 10) };
            var content = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Margin = Padding.Empty };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 102F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 118F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "Request details", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            requestSubtitle = new Label { Text = "Select a request", Location = new Point(0, 25), Size = new Size(230, 19), ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, UseMnemonic = false };
            requestStatus = new Label { Text = "", TextAlign = ContentAlignment.MiddleCenter, Size = new Size(82, 24), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 4), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Visible = false, UseMnemonic = false };
            header.Controls.Add(requestSubtitle);
            header.Controls.Add(requestStatus);
            header.Resize += delegate { requestStatus.Left = header.ClientSize.Width - requestStatus.Width; requestSubtitle.Width = Math.Max(0, requestStatus.Left - requestSubtitle.Left - 8); };
            content.Controls.Add(header, 0, 0);
            var summary = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            summary.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            summary.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            requestTypeText = new Label { Text = "Override request", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false };
            requestAmount = new Label { Text = "PHP 0.00", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false };
            summary.Controls.Add(requestTypeText, 0, 0);
            summary.Controls.Add(requestAmount, 0, 1);
            content.Controls.Add(summary, 0, 1);
            var keyValues = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty };
            keyValues.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
            keyValues.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (var row = 0; row < 4; row++) keyValues.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            AddKeyValue(keyValues, 0, "Ticket", out ticketValue);
            AddKeyValue(keyValues, 1, "Invoice", out invoiceValue);
            AddKeyValue(keyValues, 2, "Requested by", out requesterValue);
            AddKeyValue(keyValues, 3, "Refund / payment", out paymentValue);
            content.Controls.Add(keyValues, 0, 2);
            var reason = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Inset, Padding = new Padding(10), Margin = new Padding(0, 4, 0, 4) };
            reason.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            reason.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            reason.Controls.Add(new Label { Text = "REASON FROM REQUESTER", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false }, 0, 0);
            requesterReason = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Inset, ForeColor = Navy, Font = new Font("Segoe UI", 9F), Margin = Padding.Empty };
            reason.Controls.Add(requesterReason, 0, 1);
            BorderPanel(reason, Color.FromArgb(203, 213, 225));
            content.Controls.Add(reason, 0, 3);
            var noteCard = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Inset, Padding = new Padding(10), Margin = new Padding(0, 4, 0, 4) };
            noteCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            noteCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            noteCard.Controls.Add(new Label { Text = "SUPPORTING EVIDENCE / MANAGER DECISION NOTE", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false }, 0, 0);
            decisionNote = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 250, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), Margin = Padding.Empty };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(decisionNote, "Enter manager approval or rejection reason...");
            noteCard.Controls.Add(decisionNote, 0, 1);
            BorderPanel(noteCard, Color.FromArgb(203, 213, 225));
            content.Controls.Add(noteCard, 0, 4);
            scroll.Controls.Add(content);
            var footer = new TableLayoutPanel { Dock = DockStyle.Bottom, ColumnCount = 1, RowCount = 2, Height = 86, BackColor = Color.White, Padding = new Padding(14, 6, 14, 10), Margin = Padding.Empty };
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            footer.Controls.Add(new Label { Text = "A structured decision is required for either action.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), UseMnemonic = false }, 0, 0);
            var decisions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            decisions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            decisions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            approveButton = DecisionButton("Approve", true);
            rejectButton = DecisionButton("Reject", false);
            approveButton.Click += delegate { Review("Approved"); };
            rejectButton.Click += delegate { Review("Rejected"); };
            decisions.Controls.Add(approveButton, 0, 0);
            decisions.Controls.Add(rejectButton, 1, 0);
            footer.Controls.Add(decisions, 0, 1);
            surface.Controls.Add(footer);
            surface.Controls.Add(scroll);
            return surface;
        }

        private Label CreateTab(string text, string filter)
        {
            var tab = new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), BackColor = Color.White, ForeColor = Muted, UseMnemonic = false };
            tab.Click += delegate { historyOnly = false; activeStatus = filter; historyButton.Text = "Decision history"; UpdateTabs(); LoadRequests(); };
            tab.Paint += delegate(object sender, PaintEventArgs e)
            {
                var active = !historyOnly && activeStatus == filter;
                using (var pen = new Pen(active ? Navy : Hairline, active ? 3F : 1F)) e.Graphics.DrawLine(pen, 0, tab.Height - (active ? 2 : 1), tab.Width, tab.Height - (active ? 2 : 1));
            };
            return tab;
        }

        private void UpdateTabs()
        {
            if (pendingTab == null) return;
            pendingTab.Text = "Pending (" + pendingCount.ToString(CultureInfo.InvariantCulture) + ")";
            StyleTab(pendingTab, !historyOnly && activeStatus == "Pending");
            StyleTab(approvedTab, !historyOnly && activeStatus == "Approved");
            StyleTab(rejectedTab, !historyOnly && activeStatus == "Rejected");
        }

        private static void StyleTab(Label tab, bool active)
        {
            tab.ForeColor = active ? Navy : Muted;
            tab.Invalidate();
        }

        private void LoadRequests()
        {
            try
            {
                var previousId = selected == null ? 0 : selected.OverrideRequestId;
                var previousNote = decisionNote == null ? string.Empty : decisionNote.Text;
                var type = Convert.ToString(requestType.SelectedItem, CultureInfo.InvariantCulture);
                if (type == "All request types") type = "All";
                var path = "api/branchmanager/approvals?status=All&requestType=" + Uri.EscapeDataString(type) + "&search=" + Uri.EscapeDataString(search.Text.Trim());
                var requests = ApiGet<List<BranchApprovalDto>>(path) ?? new List<BranchApprovalDto>();
                pendingCount = requests.Count(request => string.Equals(request.Status, "Pending", StringComparison.OrdinalIgnoreCase));
                UpdateTabs();
                var visible = historyOnly ? requests.Where(request => request.Status == "Approved" || request.Status == "Rejected").ToList() : activeStatus == "All" ? requests : requests.Where(request => string.Equals(request.Status, activeStatus, StringComparison.OrdinalIgnoreCase)).ToList();
                grid.DataSource = visible;
                var selectionIndex = visible.FindIndex(request => request.OverrideRequestId == previousId);
                if (selectionIndex < 0 && visible.Count > 0) selectionIndex = 0;
                if (selectionIndex >= 0)
                {
                    grid.ClearSelection();
                    grid.Rows[selectionIndex].Selected = true;
                    grid.CurrentCell = grid.Rows[selectionIndex].Cells[0];
                    if (visible[selectionIndex].OverrideRequestId == previousId) decisionNote.Text = previousNote;
                }
                else ClearDetails();
            }
            catch (Exception exception) { ShowPageError("Branch approval requests could not be loaded.", exception); }
        }

        private void PaintRequestCells(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || (e.ColumnIndex != 0 && e.ColumnIndex != 1)) return;
            var request = grid.Rows[e.RowIndex].DataBoundItem as BranchApprovalDto;
            if (request == null) return;
            e.PaintBackground(e.CellBounds, true);
            var bounds = Rectangle.Inflate(e.CellBounds, -7, -4);
            var foreground = e.State.HasFlag(DataGridViewElementStates.Selected) ? Navy : Color.FromArgb(51, 65, 85);
            using (var requestFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (var typeFont = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            using (var detailFont = new Font("Segoe UI", 8F))
            {
                if (e.ColumnIndex == 0)
                {
                    TextRenderer.DrawText(e.Graphics, request.RequestCode, requestFont, new Rectangle(bounds.X, bounds.Y + 4, bounds.Width, 18), Navy, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(e.Graphics, request.RequestedBy, detailFont, new Rectangle(bounds.X, bounds.Y + 23, bounds.Width, 17), Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                else
                {
                    TextRenderer.DrawText(e.Graphics, request.RequestType, typeFont, new Rectangle(bounds.X, bounds.Y + 4, bounds.Width, 17), foreground, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(e.Graphics, request.TicketNumber, detailFont, new Rectangle(bounds.X, bounds.Y + 22, bounds.Width, 18), Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
            e.Paint(e.CellBounds, DataGridViewPaintParts.Border);
            e.Handled = true;
        }

        private void FormatRequestCells(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var request = grid.Rows[e.RowIndex].DataBoundItem as BranchApprovalDto;
            if (request == null) return;
            if (e.ColumnIndex == 2)
            {
                e.Value = "PHP " + request.Amount.ToString("N2", CultureInfo.InvariantCulture);
                e.FormattingApplied = true;
            }
            else if (e.ColumnIndex == 3)
            {
                e.Value = request.RequestedAt.ToString("dd MMM yyyy\nHH:mm", CultureInfo.InvariantCulture);
                e.CellStyle.WrapMode = DataGridViewTriState.True;
                e.FormattingApplied = true;
            }
        }

        private void ShowSelected()
        {
            selected = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as BranchApprovalDto;
            if (selected == null) { ClearDetails(); return; }
            requestSubtitle.Text = selected.RequestCode + " · Submitted " + selected.RequestedAt.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
            requestStatus.Text = selected.Status;
            requestStatus.Visible = true;
            requestStatus.BackColor = selected.Status == "Approved" ? Color.FromArgb(220, 252, 231) : selected.Status == "Rejected" ? Color.FromArgb(254, 226, 226) : Color.FromArgb(254, 243, 199);
            requestStatus.ForeColor = selected.Status == "Approved" ? Color.FromArgb(21, 128, 61) : selected.Status == "Rejected" ? Color.FromArgb(185, 28, 28) : Color.FromArgb(180, 83, 9);
            requestTypeText.Text = selected.RequestType + " request";
            requestAmount.Text = "PHP " + selected.Amount.ToString("N2", CultureInfo.InvariantCulture);
            ticketValue.Text = string.IsNullOrWhiteSpace(selected.TicketNumber) ? "—" : selected.TicketNumber;
            invoiceValue.Text = string.IsNullOrWhiteSpace(selected.InvoiceNumber) ? "—" : selected.InvoiceNumber;
            requesterValue.Text = string.IsNullOrWhiteSpace(selected.RequestedBy) ? "—" : selected.RequestedBy;
            paymentValue.Text = string.IsNullOrWhiteSpace(selected.PaymentMethod) ? (selected.RequestType == "Refund" ? "Not recorded" : "Not applicable") : selected.PaymentMethod;
            requesterReason.Text = selected.Reason ?? string.Empty;
            var canDecide = string.Equals(selected.Status, "Pending", StringComparison.OrdinalIgnoreCase);
            approveButton.Enabled = canDecide;
            rejectButton.Enabled = canDecide;
            decisionNote.Clear();
        }

        private void ClearDetails()
        {
            selected = null;
            if (requestSubtitle == null) return;
            requestSubtitle.Text = "Select a request";
            requestStatus.Visible = false;
            requestTypeText.Text = "Override request";
            requestAmount.Text = "PHP 0.00";
            ticketValue.Text = invoiceValue.Text = requesterValue.Text = paymentValue.Text = "—";
            requesterReason.Clear();
            decisionNote.Clear();
            approveButton.Enabled = rejectButton.Enabled = false;
        }

        private void Review(string decision)
        {
            if (selected == null) { MessageBox.Show(this, "Select an approval request first.", "Approval", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (!string.Equals(selected.Status, "Pending", StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(this, "Only pending requests can be reviewed.", "Approval", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var requestId = selected.OverrideRequestId;
            using (var dialog = new Form { Text = "Override Decision", ClientSize = new Size(620, 480), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                dialog.Controls.Add(new Label { Text = "OV-" + requestId.ToString("D3", CultureInfo.InvariantCulture) + " · " + selected.RequestType + " · " + selected.TicketNumber, Location = new Point(24, 22), Size = new Size(560, 24), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold), AutoEllipsis = true });
                dialog.Controls.Add(new Label { Text = "PHP " + selected.Amount.ToString("N2", CultureInfo.InvariantCulture) + " · Invoice " + selected.InvoiceNumber + " · Requested by " + selected.RequestedBy, Location = new Point(24, 54), Size = new Size(560, 24), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true });
                dialog.Controls.Add(new Label { Text = "REASON: " + selected.Reason, Location = new Point(24, 84), Size = new Size(560, 44), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true });
                var category = new ComboBox { Location = new Point(24, 156), Size = new Size(260, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
                category.Items.AddRange(new object[] { "Evidence verified", "Policy exception", "Customer service resolution", "Other" });
                category.SelectedIndex = 0;
                var initialNote = decisionNote.Text.Trim();
                var notes = new TextBox { Location = new Point(24, 220), Size = new Size(560, 100), Multiline = true, MaxLength = 250, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F) };
                PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(notes, "Enter approval or rejection notes...");
                if (!string.IsNullOrWhiteSpace(initialNote)) notes.Text = initialNote;
                var confirm = new CheckBox { Text = "I confirm this decision is within my branch approval authority.", Location = new Point(24, 342), AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI", 8.5F), ForeColor = Color.FromArgb(51, 65, 85) };
                dialog.Controls.Add(new Label { Text = "REASON CATEGORY *", Location = new Point(24, 132), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(category);
                dialog.Controls.Add(new Label { Text = "MANAGER DECISION REASON *", Location = new Point(24, 196), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(notes);
                dialog.Controls.Add(confirm);
                var save = ActionButton(decision == "Approved" ? "Confirm approve" : "Confirm reject", true);
                save.Location = new Point(444, 402);
                save.Width = 140;
                save.Click += delegate
                {
                    if (category.SelectedItem == null || string.IsNullOrWhiteSpace(notes.Text)) { MessageBox.Show(dialog, "Choose a reason category and enter decision notes.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (!confirm.Checked) { MessageBox.Show(dialog, "Confirm your branch approval authority before continuing.", "Confirmation required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (MessageBox.Show(dialog, decision + " request OV-" + requestId.ToString("D3", CultureInfo.InvariantCulture) + "?", "Confirm override decision", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        ApiPost<BranchMutationDto>("api/branchmanager/approvals/" + requestId.ToString(CultureInfo.InvariantCulture) + "/decision", new { Decision = decision, Note = Convert.ToString(category.SelectedItem, CultureInfo.InvariantCulture) + ": " + notes.Text.Trim() });
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, "The override decision could not be saved. " + exception.Message, "Review error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                var cancel = ActionButton("Cancel", false);
                cancel.Location = new Point(340, 402);
                cancel.Width = 92;
                cancel.Click += delegate { dialog.Close(); };
                dialog.Controls.Add(save);
                dialog.Controls.Add(cancel);
                PrepareDialog(dialog);
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadRequests();
            }
        }

        private static void AddKeyValue(TableLayoutPanel table, int row, string caption, out Label value)
        {
            table.Controls.Add(new Label { Text = caption, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false }, 0, row);
            value = new Label { Text = "—", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false };
            table.Controls.Add(value, 1, row);
        }

        private static Button DecisionButton(string text, bool approve)
        {
            var fill = approve ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
            var foreground = approve ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
            var hover = approve ? Color.FromArgb(187, 247, 208) : Color.FromArgb(254, 202, 202);
            var button = new Button { Text = text, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = fill, ForeColor = foreground, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(3), UseMnemonic = false };
            button.FlatAppearance.BorderColor = approve ? Color.FromArgb(134, 239, 172) : Color.FromArgb(252, 165, 165);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = hover;
            return button;
        }

        private static void BorderPanel(Control panel, Color color)
        {
            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(color)) e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
        }
    }
}
