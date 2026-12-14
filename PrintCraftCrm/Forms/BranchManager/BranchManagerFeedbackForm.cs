using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerFeedbackForm : BranchManagerPageForm
    {
        private static readonly Color Inset = Color.FromArgb(248, 250, 252);
        private static readonly Color Hairline = Color.FromArgb(226, 232, 240);
        private DataGridView casesGrid;
        private TextBox search, concern, activity, notes;
        private ComboBox owner, priorityFilter;
        private Label caseTitle, caseSubtitle, casePriority, escalatedAt, openTab, resolvedTab, allTab;
        private Button assignButton, addUpdateButton, resolveButton;
        private List<BranchOwnerDto> owners;
        private List<BranchFeedbackDto> currentCases = new List<BranchFeedbackDto>();
        private BranchFeedbackDto selected;
        private string activeTab = "Open";
        private bool bindingCases;
        private int openCount, resolvedCount;

        public BranchManagerFeedbackForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Feedback Escalations")
        {
            BuildPage();
            LoadCases();
            StartAutoRefresh(LoadCases, "Branch feedback cases could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Feedback Escalations", AutoSize = true, Location = new Point(0, 17), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Resolve the issues that need a manager's attention.", Location = new Point(0, 53), Size = new Size(440, 20), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, UseMnemonic = false });
            priorityFilter = new ComboBox { Size = new Size(178, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            priorityFilter.Items.AddRange(new object[] { "All priorities", "Urgent", "High", "Normal", "Feedback", "Complaint" });
            priorityFilter.SelectedIndex = 0;
            priorityFilter.SelectedIndexChanged += delegate { LoadCases(); };
            header.Controls.Add(priorityFilter);
            header.Resize += delegate { priorityFilter.Left = header.ClientSize.Width - priorityFilter.Width; };
            layout.Controls.Add(header, 0, 0);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            var list = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Padding = new Padding(14), Margin = new Padding(0, 0, 8, 0) };
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            list.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var listHeading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            listHeading.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            listHeading.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            listHeading.Controls.Add(new Label { Text = "Escalated feedback", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false }, 0, 0);
            listHeading.Controls.Add(new Label { Text = "Manager-owned cases requiring resolution or follow-up.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, UseMnemonic = false }, 0, 1);
            list.Controls.Add(listHeading, 0, 0);
            var tabs = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            openTab = CreateTab("Open (0)", "Open");
            resolvedTab = CreateTab("Resolved", "Resolved");
            allTab = CreateTab("All cases", "All");
            tabs.Controls.Add(openTab, 0, 0);
            tabs.Controls.Add(resolvedTab, 1, 0);
            tabs.Controls.Add(allTab, 2, 0);
            list.Controls.Add(tabs, 0, 1);
            search = new TextBox { Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(search, "Search client, case, or ticket...");
            search.TextChanged += delegate { LoadCases(); };
            list.Controls.Add(search, 0, 2);
            casesGrid = CreateGrid();
            casesGrid.AutoGenerateColumns = false;
            casesGrid.ColumnHeadersVisible = false;
            casesGrid.RowTemplate.Height = 88;
            casesGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "FeedbackId", HeaderText = "CASE", FillWeight = 100, SortMode = DataGridViewColumnSortMode.NotSortable });
            casesGrid.SelectionChanged += delegate { if (!bindingCases) ShowSelected(); };
            casesGrid.CellPainting += PaintCaseCard;
            list.Controls.Add(casesGrid, 0, 3);
            split.Controls.Add(Card(list, Padding.Empty), 0, 0);
            split.Controls.Add(BuildDetailsSurface(), 1, 0);
            layout.Controls.Add(split, 0, 1);
            PageHostPanel.Controls.Add(layout);
            UpdateTabs();
            ClearDetails();
        }

        private Control BuildDetailsSurface()
        {
            var surface = Surface();
            surface.Dock = DockStyle.Fill;
            surface.Margin = new Padding(8, 0, 0, 0);
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(14, 12, 14, 10) };
            var content = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 8, BackColor = Color.White, Margin = Padding.Empty };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 49F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 122F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 91F));
            var titlePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            titlePanel.Controls.Add(new Label { Text = "Case resolution", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            caseSubtitle = new Label { Text = "Select a case", Location = new Point(0, 25), Size = new Size(230, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, UseMnemonic = false };
            casePriority = new Label { Text = "", Size = new Size(70, 24), TextAlign = ContentAlignment.MiddleCenter, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 2), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Visible = false, UseMnemonic = false };
            titlePanel.Controls.Add(caseSubtitle);
            titlePanel.Controls.Add(casePriority);
            titlePanel.Resize += delegate { casePriority.Left = titlePanel.ClientSize.Width - casePriority.Width; caseSubtitle.Width = Math.Max(0, casePriority.Left - caseSubtitle.Left - 8); };
            content.Controls.Add(titlePanel, 0, 0);
            caseTitle = new Label { Text = "Select a case", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false };
            content.Controls.Add(caseTitle, 0, 1);
            escalatedAt = new Label { Text = "", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), UseMnemonic = false };
            content.Controls.Add(escalatedAt, 0, 2);
            var concernCard = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Inset, Padding = new Padding(10), Margin = new Padding(0, 4, 0, 4) };
            concernCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            concernCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            concernCard.Controls.Add(new Label { Text = "CUSTOMER CONCERN", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false }, 0, 0);
            concern = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Inset, ForeColor = Navy, Font = new Font("Segoe UI", 9F), Margin = Padding.Empty };
            concernCard.Controls.Add(concern, 0, 1);
            BorderPanel(concernCard);
            content.Controls.Add(concernCard, 0, 3);
            var assign = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            assign.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            assign.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            owner = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 3, 8, 3) };
            assignButton = ActionButton("Assign", false);
            assignButton.Dock = DockStyle.Fill;
            assignButton.Margin = new Padding(0, 3, 0, 3);
            assignButton.Click += delegate { AssignOwner(); };
            assign.Controls.Add(owner, 0, 0);
            assign.Controls.Add(assignButton, 1, 0);
            content.Controls.Add(assign, 0, 4);
            content.Controls.Add(new Label { Text = "CASE ACTIVITY", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false }, 0, 5);
            activity = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Inset, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            content.Controls.Add(activity, 0, 6);
            var noteCard = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Padding = new Padding(0, 4, 0, 0), Margin = Padding.Empty };
            noteCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 23F));
            noteCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            noteCard.Controls.Add(new Label { Text = "Resolution note *", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), UseMnemonic = false }, 0, 0);
            notes = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 500, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9.5F), Margin = Padding.Empty };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(notes, "Enter resolution note or customer follow-up remedy...");
            noteCard.Controls.Add(notes, 0, 1);
            content.Controls.Add(noteCard, 0, 7);
            scroll.Controls.Add(content);
            var footer = new TableLayoutPanel { Dock = DockStyle.Bottom, ColumnCount = 1, RowCount = 2, Height = 88, BackColor = Color.White, Padding = new Padding(14, 4, 14, 8), Margin = Padding.Empty };
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 21F));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            footer.Controls.Add(new Label { Text = "Linked refund decisions remain in Voids & Refunds.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, UseMnemonic = false }, 0, 0);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            addUpdateButton = ActionButton("Add update", false);
            addUpdateButton.Dock = DockStyle.Fill;
            resolveButton = ActionButton("Resolve Case", true);
            resolveButton.Dock = DockStyle.Fill;
            addUpdateButton.Click += delegate { AddUpdate(); };
            resolveButton.Click += delegate { Resolve(); };
            actions.Controls.Add(addUpdateButton, 0, 0);
            actions.Controls.Add(resolveButton, 1, 0);
            footer.Controls.Add(actions, 0, 1);
            surface.Controls.Add(footer);
            surface.Controls.Add(scroll);
            return surface;
        }

        private Label CreateTab(string text, string filter)
        {
            var tab = new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), BackColor = Color.White, ForeColor = Muted, UseMnemonic = false };
            tab.Click += delegate { activeTab = filter; UpdateTabs(); LoadCases(); };
            tab.Paint += delegate(object sender, PaintEventArgs e)
            {
                var active = activeTab == filter;
                using (var pen = new Pen(active ? Navy : Hairline, active ? 3F : 1F)) e.Graphics.DrawLine(pen, 0, tab.Height - (active ? 2 : 1), tab.Width, tab.Height - (active ? 2 : 1));
            };
            return tab;
        }

        private void UpdateTabs()
        {
            if (openTab == null) return;
            openTab.Text = "Open (" + openCount.ToString(CultureInfo.InvariantCulture) + ")";
            StyleTab(openTab, activeTab == "Open");
            StyleTab(resolvedTab, activeTab == "Resolved");
            StyleTab(allTab, activeTab == "All");
        }

        private static void StyleTab(Label tab, bool active)
        {
            tab.ForeColor = active ? Navy : Muted;
            tab.Invalidate();
        }

        private void LoadCases()
        {
            try
            {
                var previousId = selected == null ? 0 : selected.FeedbackId;
                var previousNote = notes == null ? string.Empty : notes.Text;
                if (owners == null)
                {
                    owners = ApiGet<List<BranchOwnerDto>>("api/branchmanager/feedback/owners") ?? new List<BranchOwnerDto>();
                    owners.Insert(0, new BranchOwnerDto { StaffUserId = 0, FullName = "Select staff owner..." });
                    owner.DataSource = owners;
                    owner.DisplayMember = "FullName";
                    owner.ValueMember = "StaffUserId";
                    owner.SelectedIndex = 0;
                }
                var selectedFilter = Convert.ToString(priorityFilter.SelectedItem, CultureInfo.InvariantCulture);
                var type = selectedFilter == "Feedback" || selectedFilter == "Complaint" ? selectedFilter : "All";
                var path = "api/branchmanager/feedback?search=" + Uri.EscapeDataString(search.Text.Trim()) + "&tab=All&type=" + Uri.EscapeDataString(type);
                var result = ApiGet<List<BranchFeedbackDto>>(path) ?? new List<BranchFeedbackDto>();
                if (selectedFilter == "Urgent" || selectedFilter == "High" || selectedFilter == "Normal") result = result.Where(item => PriorityFor(item) == selectedFilter).ToList();
                currentCases = result;
                openCount = currentCases.Count(item => !string.Equals(item.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase));
                resolvedCount = currentCases.Count(item => string.Equals(item.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase));
                UpdateTabs();
                var visible = activeTab == "Open" ? currentCases.Where(item => !string.Equals(item.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase)).ToList()
                    : activeTab == "Resolved" ? currentCases.Where(item => string.Equals(item.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase)).ToList()
                    : currentCases;
                bindingCases = true;
                casesGrid.DataSource = visible;
                var selectionIndex = visible.FindIndex(item => item.FeedbackId == previousId);
                if (selectionIndex < 0 && visible.Count > 0) selectionIndex = 0;
                if (selectionIndex >= 0)
                {
                    casesGrid.ClearSelection();
                    casesGrid.Rows[selectionIndex].Selected = true;
                    casesGrid.CurrentCell = casesGrid.Rows[selectionIndex].Cells[0];
                }
                bindingCases = false;
                if (selectionIndex >= 0)
                {
                    ShowSelected();
                    if (visible[selectionIndex].FeedbackId == previousId) notes.Text = previousNote;
                }
                else ClearDetails();
            }
            catch (Exception exception) { bindingCases = false; ShowPageError("Branch feedback cases could not be loaded.", exception); }
        }

        private void PaintCaseCard(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0) return;
            var item = casesGrid.Rows[e.RowIndex].DataBoundItem as BranchFeedbackDto;
            if (item == null) return;
            var selectedRow = e.State.HasFlag(DataGridViewElementStates.Selected);
            var background = selectedRow ? Color.FromArgb(239, 246, 255) : Color.White;
            using (var brush = new SolidBrush(background)) e.Graphics.FillRectangle(brush, e.CellBounds);
            var bounds = Rectangle.Inflate(e.CellBounds, -10, -5);
            using (var titleFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (var subjectFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (var detailFont = new Font("Segoe UI", 8F))
            {
                TextRenderer.DrawText(e.Graphics, "FB-" + item.FeedbackId.ToString("D3", CultureInfo.InvariantCulture) + " · " + item.ClientName, titleFont, new Rectangle(bounds.X, bounds.Y + 1, Math.Max(0, bounds.Width - 76), 18), Navy, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, item.Subject, subjectFont, new Rectangle(bounds.X, bounds.Y + 21, bounds.Width, 18), Color.FromArgb(30, 41, 59), TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, item.TicketNumber + " · Escalated by Front Desk", detailFont, new Rectangle(bounds.X, bounds.Y + 41, bounds.Width, 16), Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                var ownerText = string.IsNullOrWhiteSpace(item.AssignedTo) ? "Unassigned" : item.AssignedTo;
                TextRenderer.DrawText(e.Graphics, "Assigned to " + ownerText, detailFont, new Rectangle(bounds.X, bounds.Y + 59, bounds.Width, 16), Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                DrawPriorityPill(e.Graphics, new Rectangle(bounds.Right - 68, bounds.Y, 68, 20), PriorityFor(item));
            }
            using (var pen = new Pen(Hairline)) e.Graphics.DrawLine(pen, e.CellBounds.Left + 8, e.CellBounds.Bottom - 1, e.CellBounds.Right - 8, e.CellBounds.Bottom - 1);
            e.Handled = true;
        }

        private void ShowSelected()
        {
            var next = casesGrid.CurrentRow == null ? null : casesGrid.CurrentRow.DataBoundItem as BranchFeedbackDto;
            var previousId = selected == null ? 0 : selected.FeedbackId;
            selected = next;
            if (selected == null) { ClearDetails(); return; }
            caseTitle.Text = selected.Subject;
            caseSubtitle.Text = "FB-" + selected.FeedbackId.ToString("D3", CultureInfo.InvariantCulture) + " · " + selected.ClientName + " · " + selected.TicketNumber;
            casePriority.Text = PriorityFor(selected);
            casePriority.Visible = true;
            SetPriorityPill(casePriority, PriorityFor(selected));
            escalatedAt.Text = "Escalated " + selected.CreatedAt.ToString("dd MMM yyyy · HH:mm", CultureInfo.InvariantCulture);
            concern.Text = selected.Message ?? string.Empty;
            activity.Text = FormatActivity(selected);
            if (selected.OwnerStaffUserId > 0) owner.SelectedValue = selected.OwnerStaffUserId;
            else owner.SelectedIndex = 0;
            var resolved = string.Equals(selected.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase);
            assignButton.Enabled = addUpdateButton.Enabled = !resolved;
            resolveButton.Enabled = !resolved;
            if (previousId != selected.FeedbackId) notes.Clear();
        }

        private void ClearDetails()
        {
            selected = null;
            if (caseTitle == null) return;
            caseTitle.Text = "Select a case";
            caseSubtitle.Text = "Select a case";
            casePriority.Visible = false;
            escalatedAt.Text = string.Empty;
            concern.Clear();
            activity.Clear();
            notes.Clear();
            assignButton.Enabled = addUpdateButton.Enabled = resolveButton.Enabled = false;
            if (owner.Items.Count > 0) owner.SelectedIndex = 0;
        }

        private void AssignOwner()
        {
            int ownerId;
            if (selected == null || !TryOwnerId(out ownerId) || string.IsNullOrWhiteSpace(notes.Text)) { MessageBox.Show(this, "Select a case and staff owner, then enter an assignment note.", "Assignment", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try
            {
                ApiPut<BranchMutationDto>("api/branchmanager/feedback/" + selected.FeedbackId.ToString(CultureInfo.InvariantCulture) + "/assignment", new { OwnerStaffUserId = ownerId, Notes = notes.Text.Trim() });
                LoadCases();
            }
            catch (Exception exception) { ShowPageError("The escalation owner could not be assigned.", exception); }
        }

        private void AddUpdate()
        {
            if (selected == null || string.IsNullOrWhiteSpace(notes.Text)) { MessageBox.Show(this, "Select a case and enter an update.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try
            {
                ApiPost<BranchMutationDto>("api/branchmanager/feedback/" + selected.FeedbackId.ToString(CultureInfo.InvariantCulture) + "/notes", new { Notes = notes.Text.Trim() });
                notes.Clear();
                LoadCases();
            }
            catch (Exception exception) { ShowPageError("The case update could not be saved.", exception); }
        }

        private void Resolve()
        {
            int ownerId;
            if (selected == null || !TryOwnerId(out ownerId) || string.IsNullOrWhiteSpace(notes.Text)) { MessageBox.Show(this, "Select a resolution owner and enter resolution notes.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Resolve " + selected.TicketNumber + " — " + selected.Subject + "?", "Confirm resolution", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ApiPost<BranchMutationDto>("api/branchmanager/feedback/" + selected.FeedbackId.ToString(CultureInfo.InvariantCulture) + "/resolve", new { OwnerStaffUserId = ownerId, Notes = notes.Text.Trim() });
                notes.Clear();
                LoadCases();
            }
            catch (Exception exception) { ShowPageError("The escalation could not be resolved.", exception); }
        }

        private bool TryOwnerId(out int ownerId)
        {
            ownerId = 0;
            return owner != null && owner.SelectedValue != null && int.TryParse(Convert.ToString(owner.SelectedValue, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out ownerId) && ownerId > 0;
        }

        private static string PriorityFor(BranchFeedbackDto item)
        {
            if (string.Equals(item.ResolutionStatus, "Urgent", StringComparison.OrdinalIgnoreCase)) return "Urgent";
            if (string.Equals(item.ResolutionStatus, "High", StringComparison.OrdinalIgnoreCase) || string.Equals(item.ResolutionStatus, "Escalated", StringComparison.OrdinalIgnoreCase)) return "High";
            return "Normal";
        }

        private static string FormatActivity(BranchFeedbackDto item)
        {
            var events = item.Activity ?? new List<BranchFeedbackActivityDto>();
            if (events.Count == 0) return "No activity recorded yet.";
            var text = new StringBuilder();
            foreach (var entry in events.OrderBy(value => value.CreatedAt))
            {
                var action = entry.Action == "Feedback case created" ? "Front Desk received complaint"
                    : entry.Action == "Feedback case updated" ? "Case details updated"
                    : entry.Action == "Resolution note added" ? "Front Desk update"
                    : entry.Action == "Owner assigned" ? "Owner assigned"
                    : entry.Action == "Case resolved" ? "Case resolved"
                    : entry.Action == "Case update added" ? "Manager update"
                    : entry.Action;
                var details = (entry.Details ?? string.Empty).Replace("FeedbackId=" + item.FeedbackId.ToString(CultureInfo.InvariantCulture) + ";", string.Empty).Replace("FeedbackId=" + item.FeedbackId.ToString(CultureInfo.InvariantCulture), string.Empty).Replace("OwnerStaffUserId=" + item.OwnerStaffUserId.ToString(CultureInfo.InvariantCulture) + ";", string.Empty).Trim(' ', ';');
                if (text.Length > 0) text.AppendLine();
                text.Append(entry.CreatedAt.ToString("dd MMM HH:mm", CultureInfo.InvariantCulture)).Append(" · ").Append(action);
                if (!string.IsNullOrWhiteSpace(entry.Username)) text.Append(" · ").Append(entry.Username);
                if (!string.IsNullOrWhiteSpace(details)) text.Append(" · ").Append(details);
            }
            return text.ToString();
        }

        private static void DrawPriorityPill(Graphics graphics, Rectangle bounds, string priority)
        {
            Color background, foreground;
            PriorityColors(priority, out background, out foreground);
            using (var brush = new SolidBrush(background)) graphics.FillRectangle(brush, bounds);
            using (var font = new Font("Segoe UI", 7.5F, FontStyle.Bold)) TextRenderer.DrawText(graphics, priority, font, bounds, foreground, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private static void SetPriorityPill(Label label, string priority)
        {
            Color background, foreground;
            PriorityColors(priority, out background, out foreground);
            label.BackColor = background;
            label.ForeColor = foreground;
        }

        private static void PriorityColors(string priority, out Color background, out Color foreground)
        {
            if (priority == "Urgent") { background = Color.FromArgb(254, 226, 226); foreground = Color.FromArgb(185, 28, 28); }
            else if (priority == "High") { background = Color.FromArgb(254, 243, 199); foreground = Color.FromArgb(180, 83, 9); }
            else { background = Color.FromArgb(219, 234, 254); foreground = Color.FromArgb(30, 64, 175); }
        }

        private static void BorderPanel(Control panel)
        {
            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(203, 213, 225))) e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
        }
    }
}
