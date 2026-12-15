using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public sealed class SuperAdminSubscriptionsForm : SuperAdminPageForm
    {
        private readonly List<SuperAdminSubscriptionDto> subscriptions = new List<SuperAdminSubscriptionDto>();
        private readonly List<SuperAdminPlanDto> plans = new List<SuperAdminPlanDto>();
        private readonly List<SuperAdminBranchDto> branches = new List<SuperAdminBranchDto>();
        private readonly FrontDeskRepository repository = new FrontDeskRepository();
        private DataGridView grid;
        private TextBox search;
        private ComboBox statusFilter;
        private ComboBox branch;
        private ComboBox plan;
        private ComboBox cycle;
        private ComboBox status;
        private TextBox seats;
        private DateTimePicker renewal;
        private Label subscriptionCaption;
        private SuperAdminSubscriptionDto selected;

        public SuperAdminSubscriptionsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Manage System Subscriptions")
        {
            BuildPage();
            LoadData();
        }

        private void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            header.Controls.Add(PageHeading("System Subscriptions", "Track company plans, billing cycles, renewals, and shared user seats."));
            var add = ActionButton("+ Add Subscription", true); add.Width = 160; add.Location = new Point(0, 5); add.Anchor = AnchorStyles.Top | AnchorStyles.Right; add.Click += delegate { ShowAddSubscriptionDialog(); };
            var manage = ActionButton("Manage Plans", false); manage.Width = 118; manage.Location = new Point(0, 5); manage.Anchor = AnchorStyles.Top | AnchorStyles.Right; manage.Click += delegate { ManagePlans(); };
            header.Controls.Add(add); header.Controls.Add(manage); add.BringToFront(); manage.BringToFront(); header.Resize += delegate { manage.Left = header.ClientSize.Width - manage.Width; add.Left = manage.Left - add.Width - 8; };
            layout.Controls.Add(header, 0, 0);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            split.Controls.Add(BuildSubscriptionList(), 0, 0); split.Controls.Add(BuildEditor(), 1, 0);
            layout.Controls.Add(split, 0, 1); PageHost.Controls.Add(layout);
        }

        private Control BuildSubscriptionList()
        {
            var card = Surface(); card.Padding = new Padding(15); card.Margin = new Padding(0, 0, 9, 0);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var title = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            title.Controls.Add(new Label { Text = "Company subscriptions", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            title.Controls.Add(new Label { Text = "One subscription and shared seat pool per tenant company.", AutoSize = true, Location = new Point(0, 25), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) });
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 2, 0, 5) };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            search = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 2, 8, 2) }; SetPlaceholder(search, "Search company or subscription ID...");
            statusFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 0, 2) }; statusFilter.Items.AddRange(new object[] { "All statuses", "Active", "Renewal due", "Paused", "Cancelled", "Not subscribed" }); statusFilter.SelectedIndex = 0;
            filters.Controls.Add(search, 0, 0); filters.Controls.Add(statusFilter, 1, 0);
            grid = CreateGrid(); grid.AutoGenerateColumns = false; grid.RowTemplate.Height = 46; ConfigureGovernanceGrid(grid, "Status");
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SubscriptionId", DataPropertyName = "SubscriptionId", Visible = false });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "BranchId", DataPropertyName = "BranchId", Visible = false });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Company account", HeaderText = "COMPANY / TENANT ACCOUNT", DataPropertyName = "Company account", FillWeight = 145, MinimumWidth = 135 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Plan", HeaderText = "PLAN", DataPropertyName = "Plan", FillWeight = 60, MinimumWidth = 58 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Billing cycle", HeaderText = "BILLING CYCLE", DataPropertyName = "Billing cycle", FillWeight = 85, MinimumWidth = 78 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Next renewal", HeaderText = "NEXT RENEWAL", DataPropertyName = "Next renewal", FillWeight = 110, MinimumWidth = 95, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd MMM yyyy" } });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Company seats", HeaderText = "COMPANY SEATS", DataPropertyName = "Company seats", FillWeight = 100, MinimumWidth = 82 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "STATUS", DataPropertyName = "Status", FillWeight = 65, MinimumWidth = 62 });
            grid.CellClick += delegate { SelectFromGrid(); };
            content.Controls.Add(title, 0, 0); content.Controls.Add(filters, 0, 1); content.Controls.Add(grid, 0, 2); card.Controls.Add(content);
            search.TextChanged += delegate { ApplyFilter(); }; statusFilter.SelectedIndexChanged += delegate { ApplyFilter(); };
            return card;
        }

        private Control BuildEditor()
        {
            var card = Surface(); card.Padding = new Padding(15); card.Margin = new Padding(9, 0, 0, 0);
            var body = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Padding = new Padding(0, 0, 6, 0), Margin = Padding.Empty };
            body.Controls.Add(new Label { Text = "Edit subscription", AutoSize = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), Margin = new Padding(0, 0, 0, 2) });
            subscriptionCaption = new Label { Text = "Select a subscription", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 8) }; body.Controls.Add(subscriptionCaption);
            AddEditorLabel(body, "Company / tenant account *"); branch = AddBranchCombo(body);
            AddEditorLabel(body, "Subscription plan *"); plan = AddPlanCombo(body);
            AddEditorLabel(body, "Billing cycle *"); cycle = AddCombo(body, "1 Month", "6 Months", "1 Year"); cycle.Enabled = false;
            AddEditorLabel(body, "Company seat limit *"); seats = AddTextInput(body, "e.g., 30"); seats.ReadOnly = true;
            AddEditorLabel(body, "Next renewal date *"); renewal = new DateTimePicker { Width = 290, Height = 30, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 0, 8) }; body.Controls.Add(renewal);
            AddEditorLabel(body, "Subscription status *"); status = AddCombo(body, "Active", "Renewal due", "Paused", "Cancelled");
            plan.SelectedIndexChanged += delegate { UpdateSeatDefault(); UpdatePlanBillingDefaults(); };
            var actions = new TableLayoutPanel { Width = 260, Height = 42, ColumnCount = 3, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 4, 0, 0), Padding = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F)); actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F)); actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
            var cancel = ActionButton("Delete / Cancel", false); cancel.ForeColor = Color.FromArgb(185, 28, 28); cancel.BackColor = Color.FromArgb(254, 226, 226); cancel.Margin = new Padding(0, 0, 3, 0); cancel.Dock = DockStyle.Fill; cancel.Click += delegate { CancelSubscription(); };
            var renew = ActionButton("Renew Now", false); renew.Margin = new Padding(2, 0, 2, 0); renew.Dock = DockStyle.Fill; renew.Click += delegate { RenewSubscription(); };
            var save = ActionButton("Save Changes", true); save.Margin = new Padding(3, 0, 0, 0); save.Dock = DockStyle.Fill; save.Click += delegate { SaveSubscription(); };
            cancel.Font = renew.Font = save.Font = new Font("Segoe UI", 7F, FontStyle.Bold);
            body.SizeChanged += delegate { actions.Width = Math.Max(220, Math.Min(315, body.ClientSize.Width - 8)); };
            actions.Controls.Add(cancel, 0, 0); actions.Controls.Add(renew, 1, 0); actions.Controls.Add(save, 2, 0); body.Controls.Add(actions); card.Controls.Add(body); return card;
        }

        private void LoadData()
        {
            try
            {
                subscriptions.Clear(); subscriptions.AddRange(repository.GetSuperAdminSubscriptions().Rows.Cast<DataRow>().Select(row => new SuperAdminSubscriptionDto { SubscriptionId = Convert.ToInt32(row["SubscriptionId"]), BranchId = Convert.ToInt32(row["BranchId"]), BranchName = Convert.ToString(row["BranchName"]), BranchCode = Convert.ToString(row["BranchCode"]), PlanTier = Convert.ToString(row["PlanTier"]), MonthlyFee = Convert.ToDecimal(row["MonthlyFee"]), BillingCycle = Convert.ToString(row["BillingCycle"]), SeatLimit = Convert.ToInt32(row["SeatLimit"]), AssignedSeats = Convert.ToInt32(row["AssignedSeats"]), BillingStatus = Convert.ToString(row["BillingStatus"]), RenewalDate = row.IsNull("RenewalDate") ? (DateTime?)null : Convert.ToDateTime(row["RenewalDate"]) }));
                plans.Clear(); plans.AddRange(repository.GetSuperAdminSubscriptionPlans().Rows.Cast<DataRow>().Select(row => new SuperAdminPlanDto { PlanId = Convert.ToInt32(row["PlanId"]), PlanTier = Convert.ToString(row["PlanTier"]), MonthlyPrice = Convert.ToDecimal(row["MonthlyPrice"]), SeatLimit = Convert.ToInt32(row["SeatLimit"]), Description = Convert.ToString(row["Description"]), IsActive = Convert.ToBoolean(row["IsActive"]), ActiveSubscriptions = Convert.ToInt32(row["ActiveSubscriptions"]) }));
                branches.Clear(); branches.AddRange(repository.GetSuperAdminSubscriptionAccounts().Rows.Cast<DataRow>().Select(row => new SuperAdminBranchDto { BranchId = Convert.ToInt32(row["BranchId"]), BranchName = Convert.ToString(row["BranchName"]), BranchCode = Convert.ToString(row["BranchCode"]) }));
                BindCombos(); ApplyFilter();
            }
            catch (Exception exception) { ShowPageError("System subscriptions could not be loaded.", exception); }
        }

        private void BindCombos()
        {
            var branchItems = branches.Select(item => new BranchOption { BranchId = item.BranchId, Display = item.BranchName }).ToList();
            branch.DataSource = branchItems; branch.DisplayMember = "Display"; branch.ValueMember = "BranchId";
            BindPlans();
        }

        private void BindPlans()
        {
            var selectedPlan = Convert.ToString(plan.SelectedValue);
            var items = plans.Where(item => item.IsActive).Select(item => new PlanOption { PlanTier = item.PlanTier, Display = item.PlanTier + " — PHP " + item.MonthlyPrice.ToString("N0", CultureInfo.InvariantCulture) + "/mo" }).ToList();
            plan.DataSource = items; plan.DisplayMember = "Display"; plan.ValueMember = "PlanTier";
            if (!string.IsNullOrWhiteSpace(selectedPlan) && items.Any(item => item.PlanTier == selectedPlan)) plan.SelectedValue = selectedPlan;
        }

        private void ApplyFilter()
        {
            if (grid == null) return;
            var term = InputValue(search, "Search company or subscription ID..."); var selectedStatus = Convert.ToString(statusFilter.SelectedItem);
            var rows = subscriptions.Where(item => (selectedStatus == "All statuses" || item.BillingStatus == selectedStatus) && (term.Length == 0 || (item.BranchName + " " + item.BranchCode + " SUB-" + item.SubscriptionId.ToString("D4", CultureInfo.InvariantCulture)).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            var table = new DataTable(); table.Columns.Add("SubscriptionId", typeof(int)); table.Columns.Add("BranchId", typeof(int)); table.Columns.Add("Company account", typeof(string)); table.Columns.Add("Plan", typeof(string)); table.Columns.Add("Billing cycle", typeof(string)); table.Columns.Add("Next renewal", typeof(DateTime)); table.Columns.Add("Company seats", typeof(string)); table.Columns.Add("Status", typeof(string));
            foreach (var item in rows) table.Rows.Add(item.SubscriptionId, item.BranchId, item.BranchName, item.PlanTier, item.BillingCycle, item.RenewalDate.HasValue ? (object)item.RenewalDate.Value : DBNull.Value, item.AssignedSeats.ToString(CultureInfo.InvariantCulture) + " / " + SeatLimitDisplay(item.SeatLimit), item.BillingStatus);
            grid.DataSource = table;
            grid.ClearSelection(); if (rows.Count > 0) { grid.Rows[0].Selected = true; SelectFromGrid(); } else PopulateEditor(null);
        }

        private void SelectFromGrid()
        {
            if (grid.CurrentRow == null || !(grid.CurrentRow.DataBoundItem is DataRowView)) return;
            var row = ((DataRowView)grid.CurrentRow.DataBoundItem).Row;
            var id = Convert.ToInt32(row["SubscriptionId"]); var branchId = Convert.ToInt32(row["BranchId"]);
            if (id == 0) StartNewSubscription(branchId); else PopulateEditor(subscriptions.FirstOrDefault(item => item.SubscriptionId == id));
        }

        private void StartNewSubscription(int branchId)
        {
            selected = null;
            var branchOption = branches.FirstOrDefault(item => item.BranchId == branchId);
            subscriptionCaption.Text = "Create or update the company subscription for " + (branchOption == null ? "selected tenant" : branchOption.BranchName) + ".";
            branch.SelectedValue = branchId;
            if (plan.Items.Count > 0) plan.SelectedIndex = 0;
            UpdatePlanBillingDefaults(); status.SelectedItem = "Active"; UpdateSeatDefault();
        }

        private void PopulateEditor(SuperAdminSubscriptionDto record)
        {
            selected = record; subscriptionCaption.Text = record == null ? "Select a tenant company to create its subscription." : "SUB-" + record.SubscriptionId.ToString("D4", CultureInfo.InvariantCulture) + " · " + record.BranchName;
            if (record == null)
            {
                if (branch.Items.Count > 0) branch.SelectedIndex = 0; if (plan.Items.Count > 0) plan.SelectedIndex = 0; UpdatePlanBillingDefaults(); seats.Text = "30"; seats.ForeColor = Muted; status.SelectedItem = "Active";
                return;
            }
            branch.SelectedValue = record.BranchId; plan.SelectedValue = record.PlanTier; cycle.SelectedItem = BillingCycleForPlan(record.PlanTier) ?? record.BillingCycle; seats.Text = SeatLimitDisplay(record.SeatLimit); renewal.Value = record.RenewalDate.HasValue ? record.RenewalDate.Value : DateTime.Today; status.SelectedItem = record.BillingStatus;
        }

        private void SaveSubscription()
        {
            var selectedPlan = plans.FirstOrDefault(item => item.PlanTier == Convert.ToString(plan.SelectedValue));
            if (branch.SelectedValue == null || selectedPlan == null)
            { MessageBox.Show(this, "Choose a company and plan with a valid seat allocation.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try
            {
                repository.SaveSuperAdminSubscription(selected == null ? 0 : selected.SubscriptionId, Convert.ToInt32(branch.SelectedValue), selectedPlan.PlanTier, Convert.ToString(cycle.SelectedItem), selectedPlan.SeatLimit, Convert.ToString(status.SelectedItem), renewal.Value.Date, Username);
                LoadData();
            }
            catch (Exception exception) { ShowPageError("The subscription could not be saved.", exception); }
        }

        private void RenewSubscription()
        {
            if (selected == null) { MessageBox.Show(this, "Select a subscription first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            try { repository.RenewSuperAdminSubscription(selected.SubscriptionId, Username); LoadData(); }
            catch (Exception exception) { ShowPageError("The subscription could not be renewed.", exception); }
        }

        private void CancelSubscription()
        {
            if (selected == null) { MessageBox.Show(this, "Select a subscription first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show(this, "Cancel the subscription for " + selected.BranchName + "? Its billing history will be retained.", "Confirm cancellation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { repository.CancelSuperAdminSubscription(selected.SubscriptionId, Username); LoadData(); }
            catch (Exception exception) { ShowPageError("The subscription could not be cancelled.", exception); }
        }

        private void ShowAddSubscriptionDialog()
        {
            var availablePlans = plans.Where(item => item.IsActive).ToList();
            if (availablePlans.Count == 0)
            {
                MessageBox.Show(this, "There are no active plans available. Activate a plan before creating a subscription.", "No active plans", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dialog = new Form { ClientSize = new Size(600, 430), StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi })
            {
                var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
                var heading = new Label { Text = "Add Subscription", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold), Padding = new Padding(22, 7, 0, 0) };
                var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(22, 8, 22, 8) };
                AddDialogLabel(body, "Company / tenant account *", 22, 16);
                var branchBox = new ComboBox { Location = new Point(22, 38), Width = 250, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), DataSource = branches.Select(item => new BranchOption { BranchId = item.BranchId, Display = item.BranchName }).ToList(), DisplayMember = "Display", ValueMember = "BranchId" };
                body.Controls.Add(branchBox);
                AddDialogLabel(body, "Subscription plan *", 300, 16);
                var planBox = new ComboBox { Location = new Point(300, 38), Width = 250, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), DataSource = availablePlans.Select(item => new PlanOption { PlanTier = item.PlanTier, Display = item.PlanTier + " — PHP " + item.MonthlyPrice.ToString("N0", CultureInfo.InvariantCulture) + "/mo (" + SeatLimitDisplay(item.SeatLimit) + " seats)" }).ToList(), DisplayMember = "Display", ValueMember = "PlanTier" };
                body.Controls.Add(planBox);
                AddDialogLabel(body, "Billing cycle *", 22, 92);
                var cycleBox = new ComboBox { Location = new Point(22, 114), Width = 250, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Enabled = false }; cycleBox.Items.AddRange(new object[] { "1 Month", "6 Months", "1 Year" }); cycleBox.SelectedIndex = 0; body.Controls.Add(cycleBox);
                AddDialogLabel(body, "Company seat limit *", 300, 92);
                var seatBox = new TextBox { Location = new Point(300, 114), Width = 250, Height = 30, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, ReadOnly = true }; body.Controls.Add(seatBox);
                AddDialogLabel(body, "Next renewal date *", 22, 168);
                var renewalBox = new DateTimePicker { Location = new Point(22, 190), Width = 250, Height = 30, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Font = new Font("Segoe UI", 9F), Value = DateTime.Today.AddMonths(1) }; body.Controls.Add(renewalBox);
                AddDialogLabel(body, "Status *", 300, 168);
                var statusBox = new ComboBox { Location = new Point(300, 190), Width = 250, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; statusBox.Items.AddRange(new object[] { "Active", "Renewal due", "Paused" }); statusBox.SelectedIndex = 0; body.Controls.Add(statusBox);
                var planDetails = new Label { Location = new Point(22, 244), Size = new Size(520, 36), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) }; body.Controls.Add(planDetails);
                var branchNote = new Label { Text = "Each tenant has one subscription shared by all branches and active users.", Location = new Point(22, 286), Size = new Size(520, 32), ForeColor = Muted, Font = new Font("Segoe UI", 8F) }; body.Controls.Add(branchNote);
                Action updatePlanDetails = delegate
                {
                    var selectedPlan = availablePlans.FirstOrDefault(item => item.PlanTier == Convert.ToString(planBox.SelectedValue));
                    if (selectedPlan == null) return;
                    seatBox.Text = SeatLimitDisplay(selectedPlan.SeatLimit);
                    planDetails.Text = selectedPlan.Description;
                    cycleBox.SelectedItem = BillingCycleForPlan(selectedPlan.PlanTier) ?? "1 Month";
                    renewalBox.Value = DateTime.Today.AddMonths(RenewalMonthsForPlan(selectedPlan.PlanTier, Convert.ToString(cycleBox.SelectedItem)));
                };
                planBox.SelectedIndexChanged += delegate { updatePlanDetails(); };
                updatePlanDetails();

                var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(16, 0, 22, 0) };
                var cancel = ActionButton("Cancel", false); cancel.Size = new Size(96, 36); cancel.Click += delegate { dialog.Close(); };
                var create = ActionButton("Assign Subscription", true); create.Size = new Size(158, 36);
                footer.Controls.Add(cancel); footer.Controls.Add(create);
                footer.Resize += delegate { create.Left = footer.ClientSize.Width - create.Width; create.Top = 13; cancel.Left = create.Left - cancel.Width - 10; cancel.Top = 13; };
                create.Left = footer.ClientSize.Width - create.Width; create.Top = 13; cancel.Left = create.Left - cancel.Width - 10; cancel.Top = 13;
                create.Click += delegate
                {
                    var selectedPlan = availablePlans.FirstOrDefault(item => item.PlanTier == Convert.ToString(planBox.SelectedValue));
                    if (branchBox.SelectedValue == null || selectedPlan == null)
                    {
                        MessageBox.Show(dialog, "Choose a company and plan with a valid seat allocation.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var branchId = Convert.ToInt32(branchBox.SelectedValue);
                    var existingSubscription = subscriptions.FirstOrDefault(item => item.BranchId == branchId);
                    if (existingSubscription != null && MessageBox.Show(dialog, "This company already has a subscription. Update its current plan?", "Update company subscription", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        repository.SaveSuperAdminSubscription(existingSubscription == null ? 0 : existingSubscription.SubscriptionId, branchId, selectedPlan.PlanTier, Convert.ToString(cycleBox.SelectedItem), selectedPlan.SeatLimit, Convert.ToString(statusBox.SelectedItem), renewalBox.Value.Date, Username);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { ShowPageError("The subscription could not be created.", exception); }
                };
                shell.Controls.Add(heading, 0, 0); shell.Controls.Add(body, 0, 1); shell.Controls.Add(footer, 0, 2); dialog.Controls.Add(shell);
                ConfigureBorderlessModal(dialog, cancel); dialog.AcceptButton = create;
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
            }
        }

        private void ManagePlans()
        {
            var editable = plans.OrderBy(item => item.PlanTier == "Starter" ? 0 : item.PlanTier == "Growth" ? 1 : 2).ToList();
            if (editable.Count == 0) return;
            using (var dialog = new Form { ClientSize = new Size(650, 420), MinimumSize = new Size(580, 360), StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi })
            {
                var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
                var heading = new Label { Text = "Manage Plans", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold), Padding = new Padding(22, 7, 0, 0) };
                var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(20), BackColor = Color.White };
                var selector = new ComboBox { Location = new Point(20, 34), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), DataSource = editable, DisplayMember = "PlanTier", ValueMember = "PlanId" };
                AddDialogLabel(body, "Plan", 20, 10); body.Controls.Add(selector);
                 var addPlan = ActionButton("+ Add Plan", true); addPlan.Location = new Point(300, 32); addPlan.Size = new Size(108, 34); addPlan.Click += delegate { if (ShowAddPlanDialog(dialog)) { dialog.DialogResult = DialogResult.OK; dialog.Close(); } }; body.Controls.Add(addPlan);
                 var price = Input(body, "Monthly Price (PHP) *", 20, 72, 270, "0.00", "");
                 var limit = Input(body, "Default Company Seats *", 310, 72, 270, "e.g., 30", "");
                var description = Input(body, "Plan Description *", 20, 150, 580, "Describe included workspace features...", "");
                var active = new CheckBox { Text = "Plan available for new subscriptions", Location = new Point(20, 222), AutoSize = true, ForeColor = Navy }; body.Controls.Add(active);
                 Action loadPlan = delegate { var item = selector.SelectedItem as SuperAdminPlanDto; if (item == null) return; price.Text = item.MonthlyPrice.ToString("0.00", CultureInfo.InvariantCulture); limit.Text = SeatLimitDisplay(item.SeatLimit); limit.ReadOnly = item.PlanTier == "Starter" || item.PlanTier == "Growth" || item.PlanTier == "Enterprise"; description.Text = item.Description; active.Checked = item.IsActive; };
                selector.SelectedIndexChanged += delegate { loadPlan(); }; loadPlan();
                var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(16, 0, 22, 0) };
                var cancel = ActionButton("Close", false); cancel.Size = new Size(90, 36); cancel.Click += delegate { dialog.Close(); };
                var save = ActionButton("Save Plan", true); save.Size = new Size(110, 36);
                footer.Controls.Add(cancel); footer.Controls.Add(save);
                footer.Resize += delegate { save.Left = footer.ClientSize.Width - save.Width; save.Top = 13; cancel.Left = save.Left - cancel.Width - 10; cancel.Top = 13; };
                save.Left = footer.ClientSize.Width - save.Width; save.Top = 13; cancel.Left = save.Left - cancel.Width - 10; cancel.Top = 13;
                save.Click += delegate
                {
                     var item = selector.SelectedItem as SuperAdminPlanDto; if (item == null) return;
                     decimal monthlyPrice; int seatLimit = item.SeatLimit;
                     var descriptionValue = InputValue(description, "Describe included workspace features...");
                     if (item.PlanTier != "Starter" && item.PlanTier != "Growth" && item.PlanTier != "Enterprise" && (!int.TryParse(InputValue(limit, "e.g., 30"), NumberStyles.Integer, CultureInfo.InvariantCulture, out seatLimit) || seatLimit < 1) || !decimal.TryParse(InputValue(price, "0.00"), NumberStyles.Number, CultureInfo.InvariantCulture, out monthlyPrice) || monthlyPrice < 0m || string.IsNullOrWhiteSpace(descriptionValue)) { MessageBox.Show(dialog, "Enter a valid plan price, seat limit, and description.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    try { repository.UpdateSuperAdminSubscriptionPlan(item.PlanId, monthlyPrice, seatLimit, descriptionValue, active.Checked, Username); dialog.DialogResult = DialogResult.OK; dialog.Close(); }
                    catch (Exception exception) { ShowPageError("The plan could not be saved.", exception); }
                };
                shell.Controls.Add(heading, 0, 0); shell.Controls.Add(body, 0, 1); shell.Controls.Add(footer, 0, 2); dialog.Controls.Add(shell);
                ConfigureBorderlessModal(dialog, cancel); dialog.AcceptButton = save;
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
            }
        }

         private bool ShowAddPlanDialog(IWin32Window owner)
         {
             using (var dialog = new Form { ClientSize = new Size(600, 390), MinimumSize = new Size(540, 340), StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
             {
                 var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(22), BackColor = Color.White };
                 var tier = Input(body, "Plan Name *", 22, 18, 245, "e.g., Professional", "");
                 var monthlyPrice = Input(body, "Monthly Price (PHP) *", 300, 18, 245, "0.00", "");
                 var seatLimit = Input(body, "Default Branch Seats *", 22, 96, 245, "e.g., 12", "");
                 var description = Input(body, "Plan Description *", 300, 96, 245, "Describe included workspace features...", "");
                 var active = new CheckBox { Text = "Plan available for new subscriptions", Location = new Point(22, 184), AutoSize = true, Checked = true, ForeColor = Navy }; body.Controls.Add(active);
                 var footer = new Panel { Dock = DockStyle.Bottom, Height = 62, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(16, 0, 22, 0) };
                 var cancel = ActionButton("Cancel", false); cancel.Size = new Size(96, 36); cancel.Click += delegate { dialog.DialogResult = DialogResult.Cancel; dialog.Close(); };
                 var save = ActionButton("Add Plan", true); save.Size = new Size(110, 36);
                 footer.Controls.Add(cancel); footer.Controls.Add(save);
                 footer.Resize += delegate { save.Left = footer.ClientSize.Width - save.Width; save.Top = 13; cancel.Left = save.Left - cancel.Width - 10; cancel.Top = 13; };
                 save.Left = footer.ClientSize.Width - save.Width; save.Top = 13; cancel.Left = save.Left - cancel.Width - 10; cancel.Top = 13;
                 save.Click += delegate
                 {
                     decimal monthly; int seatsValue;
                     var tierValue = InputValue(tier, "e.g., Professional");
                     var descriptionValue = InputValue(description, "Describe included workspace features...");
                     if (tierValue.Length == 0 || !decimal.TryParse(InputValue(monthlyPrice, "0.00"), NumberStyles.Number, CultureInfo.InvariantCulture, out monthly) || monthly < 0m || !int.TryParse(InputValue(seatLimit, "e.g., 12"), NumberStyles.Integer, CultureInfo.InvariantCulture, out seatsValue) || seatsValue < 1 || descriptionValue.Length == 0)
                     {
                         MessageBox.Show(dialog, "Enter a unique plan name, valid price, positive seat limit, and description.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                         return;
                     }
                     try
                     {
                         repository.AddSuperAdminSubscriptionPlan(tierValue, monthly, seatsValue, descriptionValue, active.Checked, Username);
                         dialog.DialogResult = DialogResult.OK;
                         dialog.Close();
                     }
                     catch (Exception exception) { ShowPageError("The plan could not be added.", exception); }
                 };
                 dialog.Controls.Add(body); dialog.Controls.Add(footer);
                 ConfigureBorderlessModal(dialog, cancel); dialog.AcceptButton = save;
                 return dialog.ShowDialog(owner) == DialogResult.OK;
             }
         }

        private void UpdatePlanBillingDefaults()
        {
            var tier = Convert.ToString(plan.SelectedValue);
            var cycleValue = BillingCycleForPlan(tier);
            if (cycleValue == null) return;
            cycle.SelectedItem = cycleValue;
            if (selected == null || !string.Equals(selected.PlanTier, tier, StringComparison.OrdinalIgnoreCase))
                renewal.Value = DateTime.Today.AddMonths(RenewalMonthsForPlan(tier, cycleValue));
        }

        private static string BillingCycleForPlan(string planTier)
        {
            if (string.Equals(planTier, "Starter", StringComparison.OrdinalIgnoreCase)) return "1 Month";
            if (string.Equals(planTier, "Growth", StringComparison.OrdinalIgnoreCase)) return "6 Months";
            if (string.Equals(planTier, "Enterprise", StringComparison.OrdinalIgnoreCase)) return "1 Year";
            return null;
        }

        private static int RenewalMonthsForPlan(string planTier, string billingCycle)
        {
            if (string.Equals(planTier, "Growth", StringComparison.OrdinalIgnoreCase)) return 6;
            if (string.Equals(planTier, "Enterprise", StringComparison.OrdinalIgnoreCase)) return 12;
            if (string.Equals(planTier, "Starter", StringComparison.OrdinalIgnoreCase)) return 1;
            return string.Equals(billingCycle, "Annual", StringComparison.OrdinalIgnoreCase) || string.Equals(billingCycle, "1 Year", StringComparison.OrdinalIgnoreCase) ? 12
                : string.Equals(billingCycle, "6 Months", StringComparison.OrdinalIgnoreCase) ? 6 : 1;
        }

         private void UpdateSeatDefault()
        {
            var chosen = plans.FirstOrDefault(item => item.PlanTier == Convert.ToString(plan.SelectedValue));
             if (chosen != null && (selected == null || !string.Equals(selected.PlanTier, chosen.PlanTier, StringComparison.OrdinalIgnoreCase))) seats.Text = SeatLimitDisplay(chosen.SeatLimit);
        }

         private static string SeatLimitDisplay(int seatLimit) { return seatLimit < 0 ? "Unlimited" : seatLimit.ToString(CultureInfo.InvariantCulture); }

        private static ComboBox AddBranchCombo(FlowLayoutPanel body) { var box = new ComboBox { Width = 290, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 0, 7) }; body.Controls.Add(box); return box; }
        private static ComboBox AddPlanCombo(FlowLayoutPanel body) { var box = new ComboBox { Width = 290, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 0, 7) }; body.Controls.Add(box); return box; }
        private static ComboBox AddCombo(FlowLayoutPanel body, params string[] options) { var box = new ComboBox { Width = 290, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 0, 7) }; box.Items.AddRange(options); box.SelectedIndex = 0; body.Controls.Add(box); return box; }
        private static TextBox AddTextInput(FlowLayoutPanel body, string placeholder) { var box = new TextBox { Width = 290, Height = 30, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 1, 0, 7) }; SetPlaceholder(box, placeholder); body.Controls.Add(box); return box; }
        private static void AddEditorLabel(FlowLayoutPanel body, string text) { body.Controls.Add(new Label { Text = text, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(0, 2, 0, 0) }); }
        private static void AddDialogLabel(Control parent, string text, int x, int y) { parent.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) }); }
        private sealed class BranchOption { public int BranchId { get; set; } public string Display { get; set; } }
        private sealed class PlanOption { public string PlanTier { get; set; } public string Display { get; set; } }
    }
}
