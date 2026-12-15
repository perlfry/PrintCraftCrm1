using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.Admin
{
    public abstract class AdminModuleForm : AdminFormBase
    {
        private readonly string title;
        private readonly string module;
        private readonly string[] tabs;
        private DataGridView grid;
        private ComboBox status;
        private TextBox search;
        private string activeTab;
        private DataTable source;
        private Button addButton;
        private Button archiveButton;
        private ComboBox materialFilter;
        private Label listSubtitle;
        private Label tierBenefitPreview;
        private Label supplierCostNotice;
        private Label editorTitle;
        private Label editorSubtitle;
        private Label rewardPreview;
        private Label serviceMarginPreview;
        private DataGridView leaderboardGrid;
        private Label leaderboardDate;
        private readonly List<Button> tabButtons = new List<Button>();
        private decimal selectedBaselineCost;
        private readonly Dictionary<string, Control> editorFields = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase);
        private int selectedId;

        protected AdminModuleForm(DataRow user, LoginForm login, string title, string module, string[] tabs) : base(user, login, title)
        {
            this.title = title; this.module = module; this.tabs = tabs; activeTab = tabs[0];
            if (module == "branches" && !SubscriptionFeatureGate.CanUseBranching || (module == "promos" || module == "loyalty") && !SubscriptionFeatureGate.CanUseActions)
            {
                PageHost.Visible = false;
                return;
            }
            BuildPage(); LoadRows();
        }

        protected override void BuildPage()
        {
            if (module == "loyalty") { BuildLoyaltyPage(); return; }
            if (module == "branches") { BuildBranchesPage(); return; }
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE / ADMINISTRATION / " + title.ToUpperInvariant(), AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 18), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold) });
            if (module == "promos") heading.Controls.Add(new Label { Text = "Create offers that grow sales without eroding margins.", AutoSize = true, Location = new Point(0, 49), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
            addButton = ActionButton(AddLabel(), true); addButton.Size = new Size(154, 36); addButton.Anchor = AnchorStyles.Top | AnchorStyles.Right; addButton.Location = new Point(0, 18); addButton.Click += delegate
            {
                if (module == "suppliers" && activeTab == "Supplier directory") AddSupplierDialog();
                else if (module == "tiers" && activeTab == "Tier configuration") AddTierDialog();
                else EditRecord(null);
            };
            heading.Controls.Add(addButton); heading.Resize += delegate { addButton.Left = heading.ClientSize.Width - addButton.Width; }; layout.Controls.Add(heading, 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var left = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 8, 0) };
            var right = new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = new Padding(8, 0, 0, 0) };
            body.Controls.Add(left, 0, 0); body.Controls.Add(right, 1, 0); layout.Controls.Add(body, 0, 1); PageHost.Controls.Add(layout);
            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, module == "suppliers" || module == "tiers" ? 46F : 32F)); leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); left.Controls.Add(leftLayout);
            var listHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            listHeader.Controls.Add(new Label { Text = ListTitle(), AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            listSubtitle = new Label { Text = string.Empty, AutoSize = false, Location = new Point(0, 23), Size = new Size(400, 16), ForeColor = Muted, Font = new Font("Segoe UI", 7F), AutoEllipsis = true };
            listHeader.Controls.Add(listSubtitle);
            leftLayout.Controls.Add(listHeader, 0, 0);
            var filterPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty };
            search = new TextBox { Width = 235, Height = 30, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 4, 8, 0) }; PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(search, module == "suppliers" ? "Search supplier or material..." : module == "tiers" ? "Search tier name..." : module == "promos" ? "Search promo name or code..." : "Search..."); search.TextChanged += delegate { FilterRows(); };
            status = new ComboBox { Width = 132, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 4, 8, 0) };
            status.Items.AddRange(module == "promos" ? new object[] { "All statuses", "Active", "Scheduled", "Expired", "Inactive" } : new object[] { "All statuses", "Active", "Archived" }); status.SelectedIndex = 0; status.SelectedIndexChanged += delegate { FilterRows(); };
            materialFilter = new ComboBox { Width = 130, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 4, 8, 0), Visible = module == "suppliers" && activeTab == "Material costs" };
            materialFilter.SelectedIndexChanged += delegate { FilterRows(); };
            filterPanel.Controls.Add(search); filterPanel.Controls.Add(status); leftLayout.Controls.Add(filterPanel, 0, 1);
            if (materialFilter.Visible) filterPanel.Controls.Add(materialFilter);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); leftLayout.Controls.Add(content, 0, 2);
            var tabsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty };
            foreach (var tab in tabs) { var button = new Button { Text = tab, AutoSize = true, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = tab == activeTab ? Blue : Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(0, 0, 12, 0), Cursor = Cursors.Hand, Tag = tab }; button.FlatAppearance.BorderSize = 0; button.Click += delegate { activeTab = Convert.ToString(button.Tag); foreach (Button b in tabsPanel.Controls) b.ForeColor = b.Tag.ToString().StartsWith(activeTab, StringComparison.Ordinal) ? Blue : Muted; var readOnly = IsReadOnlyTab(activeTab); addButton.Visible = !readOnly && (module != "suppliers" || activeTab == "Supplier directory"); status.Visible = !readOnly; archiveButton.Visible = !readOnly; if (materialFilter != null) materialFilter.Visible = module == "suppliers" && activeTab == "Material costs"; LoadRows(); }; tabsPanel.Controls.Add(button); tabButtons.Add(button); }
            content.Controls.Add(tabsPanel, 0, 0);
            grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 36, RowTemplate = { Height = 42 }, Font = new Font("Segoe UI", 8F), GridColor = Border };
            ApplyAdminGridStyle(grid);
            content.Controls.Add(grid, 0, 1);
            var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); right.Controls.Add(editor);
            editorTitle = new Label { Text = module == "promos" ? "Edit promotion" : "Edit " + title, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            editor.Controls.Add(editorTitle, 0, 0);
            var extraEditorRows = module == "tiers" && activeTab == "Tier configuration" || module == "suppliers" && activeTab == "Material costs" || module == "promos" || module == "services" ? 1 : 0;
            var fieldLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = FieldNames().Length + extraEditorRows, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 4), AutoScroll = true };
            fieldLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var fieldIndex = 0;
            foreach (var key in FieldNames())
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
                var cell = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
                cell.Controls.Add(new Label { Text = EditorFieldLabel(key, false), AutoSize = false, Location = new Point(0, 0), Size = new Size(220, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7.2F, FontStyle.Bold), AutoEllipsis = true });
                Control input;
                if (key == "IsActive" || key == "Status") input = new CheckBox { Text = "Enabled / active", AutoSize = false, Height = 28, Location = new Point(0, 17), Width = 220, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Navy };
                else if (module == "promos" && key == "DiscountType") { var discountType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 }; discountType.Items.AddRange(new object[] { "Percentage", "Fixed Amount" }); input = discountType; }
                else if (module == "promos" && key == "EligibleBranchId") input = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 };
                else if (module == "suppliers" && (key == "MaterialId" || key == "SupplierId")) input = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 };
                else if (key == "UnitOfMeasure" || module == "tiers" && key == "EligibleServices") { var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 }; if (key == "UnitOfMeasure") combo.Items.AddRange(new object[] { "Piece", "Sheet", "Roll", "Square foot", "Meter", "Kilogram", "Pack" }); else { combo.DropDownStyle = ComboBoxStyle.DropDownList; combo.Items.AddRange(new object[] { "All services", "Digital print", "Large format", "Offset print", "Finishing" }); } input = combo; }
                else if (key.EndsWith("Date", StringComparison.OrdinalIgnoreCase) || key == "LastUpdatedAt") input = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 };
                else { var text = new TextBox { BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 }; SetFieldPlaceholder(text, key); input = text; }
                input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; cell.Resize += delegate { input.Width = Math.Max(80, cell.ClientSize.Width); }; cell.Controls.Add(input); editorFields[key] = input; fieldLayout.Controls.Add(cell, 0, fieldIndex++);
            }
            if (module == "tiers" && activeTab == "Tier configuration")
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                tierBenefitPreview = new Label { Text = "0% off + 1× loyalty points", Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 246, 255), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(8) };
                fieldLayout.Controls.Add(tierBenefitPreview, 0, fieldIndex);
                EventHandler updateBenefit = delegate { UpdateTierBenefitPreview(); };
                if (editorFields.TryGetValue("DiscountRate", out var discountInput)) discountInput.TextChanged += updateBenefit;
                if (editorFields.TryGetValue("PointsMultiplier", out var multiplierInput)) multiplierInput.TextChanged += updateBenefit;
            }
            else if (module == "suppliers" && activeTab == "Material costs")
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
                supplierCostNotice = new Label { Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 247, 237), ForeColor = Color.FromArgb(154, 52, 18), Font = new Font("Segoe UI", 8F), Padding = new Padding(8), TextAlign = ContentAlignment.MiddleLeft };
                fieldLayout.Controls.Add(supplierCostNotice, 0, fieldIndex);
                if (editorFields.TryGetValue("UnitCost", out var costInput)) costInput.TextChanged += delegate { UpdateSupplierCostNotice(); };
                UpdateSupplierCostNotice();
            }
            else if (module == "promos")
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                fieldLayout.Controls.Add(new Label { Text = "Cannot combine with tier or loyalty discounts. The best eligible discount applies at checkout.", Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 247, 237), ForeColor = Color.FromArgb(154, 52, 18), Font = new Font("Segoe UI", 8F), Padding = new Padding(8), TextAlign = ContentAlignment.MiddleLeft }, 0, fieldIndex);
            }
            else if (module == "services")
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                serviceMarginPreview = new Label { Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 246, 255), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Padding = new Padding(8), TextAlign = ContentAlignment.MiddleCenter };
                fieldLayout.Controls.Add(serviceMarginPreview, 0, fieldIndex);
                EventHandler updateMargin = delegate { UpdateServiceMarginPreview(); };
                if (editorFields.TryGetValue("BasePrice", out var priceInput)) priceInput.TextChanged += updateMargin;
                if (editorFields.TryGetValue("MaterialCost", out var materialCostInput)) materialCostInput.TextChanged += updateMargin;
                UpdateServiceMarginPreview();
            }
            editor.Controls.Add(fieldLayout, 0, 1);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White, Padding = new Padding(0, 6, 0, 0) };
            archiveButton = ActionButton("Archive / Deactivate", false); archiveButton.Width = 142; archiveButton.ForeColor = Color.FromArgb(185, 28, 28); archiveButton.Click += delegate { ArchiveSelected(); };
            var save = ActionButton("Save Changes", false); save.BackColor = Navy; save.ForeColor = Color.White; save.FlatAppearance.BorderColor = Navy; save.Width = 118; save.Click += delegate { SaveEditor(); };
            var cancel = ActionButton("Cancel", false); cancel.Width = 78; cancel.Click += delegate { ClearEditor(); };
            buttons.Controls.Add(save); buttons.Controls.Add(cancel); buttons.Controls.Add(archiveButton); editor.Controls.Add(buttons, 0, 2);
            grid.SelectionChanged += delegate { var row = SelectedRow(); if (row != null) FillEditor(row); };
            addButton.Visible = !IsReadOnlyTab(activeTab) && (module != "suppliers" || activeTab == "Supplier directory");
        }

        private void BuildLoyaltyPage()
        {
            addButton = ActionButton("+ Add Reward", true);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(CreateWorkspaceHeader("Reward every return visit and recognize your best clients."), 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var left = NewCard(new Padding(10)); var right = NewCard(new Padding(14));
            body.Controls.Add(left, 0, 0); body.Controls.Add(right, 1, 0); layout.Controls.Add(body, 0, 1); PageHost.Controls.Add(layout);

            var stack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 58F)); stack.RowStyles.Add(new RowStyle(SizeType.Percent, 42F)); left.Controls.Add(stack);
            var rewardsCard = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            rewardsCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); rewardsCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); rewardsCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); stack.Controls.Add(rewardsCard, 0, 0);
            var rewardHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            rewardHeader.Controls.Add(new Label { Text = "Redemption rewards", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            listSubtitle = new Label { Text = "Base earn rate: 1 point per PHP 100 spent (multiplied by client tier)", AutoSize = false, Location = new Point(0, 21), Size = new Size(480, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7F), AutoEllipsis = true };
            rewardHeader.Controls.Add(listSubtitle); rewardsCard.Controls.Add(rewardHeader, 0, 0);
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty };
            search = new TextBox { Width = 230, Height = 30, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 3, 8, 0) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(search, "Search reward code..."); search.TextChanged += delegate { FilterRows(); };
            status = new ComboBox { Width = 132, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 3, 8, 0) };
            status.Items.AddRange(new object[] { "All rewards", "Active", "Expired", "Deactivated" }); status.SelectedIndex = 0; status.SelectedIndexChanged += delegate { FilterRows(); };
            filters.Controls.Add(search); filters.Controls.Add(status); rewardsCard.Controls.Add(filters, 0, 1);
            grid = NewGrid(); grid.SelectionChanged += delegate { var row = SelectedRow(); if (row != null) FillEditor(row); };
            rewardsCard.Controls.Add(grid, 0, 2);

            var leaderboardCard = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = new Padding(0, 6, 0, 0), Padding = Padding.Empty };
            leaderboardCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F)); leaderboardCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); stack.Controls.Add(leaderboardCard, 0, 1);
            var leaderboardHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            leaderboardHeader.Controls.Add(new Label { Text = "Client leaderboard", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            leaderboardHeader.Controls.Add(new Label { Text = "Highest available point balances", AutoSize = true, Location = new Point(0, 22), ForeColor = Muted, Font = new Font("Segoe UI", 7F) });
            leaderboardDate = new Label { Text = DateTime.Now.ToString("dd MMM yyyy"), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, ForeColor = Muted, Font = new Font("Segoe UI", 8F), Location = new Point(0, 5) };
            leaderboardHeader.Controls.Add(leaderboardDate); leaderboardHeader.Resize += delegate { leaderboardDate.Left = leaderboardHeader.ClientSize.Width - leaderboardDate.Width; };
            leaderboardCard.Controls.Add(leaderboardHeader, 0, 0); leaderboardGrid = NewGrid(); leaderboardCard.Controls.Add(leaderboardGrid, 0, 1);

            ConfigureWorkspaceEditor(right, false);
        }

        private void BuildBranchesPage()
        {
            addButton = ActionButton("+ Add Branch", true);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(CreateWorkspaceHeader("Manage locations, branch managers, and operating details."), 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var left = NewCard(new Padding(12)); var right = NewCard(new Padding(14));
            body.Controls.Add(left, 0, 0); body.Controls.Add(right, 1, 0); layout.Controls.Add(body, 0, 1); PageHost.Controls.Add(layout);
            var list = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            list.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F)); list.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); list.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F)); list.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); list.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F)); left.Controls.Add(list);
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            header.Controls.Add(new Label { Text = "Branch directory", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            listSubtitle = new Label { Text = "", AutoSize = false, Location = new Point(0, 21), Size = new Size(480, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7F), AutoEllipsis = true }; header.Controls.Add(listSubtitle); list.Controls.Add(header, 0, 0);
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty };
            search = new TextBox { Width = 235, Height = 30, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 4, 8, 0) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(search, "Search branch, city, or manager..."); search.TextChanged += delegate { FilterRows(); };
            status = new ComboBox { Width = 132, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 4, 8, 0) };
            status.Items.AddRange(new object[] { "All statuses", "Active", "Archived" }); status.SelectedIndex = 0; status.SelectedIndexChanged += delegate { FilterRows(); };
            filters.Controls.Add(search); filters.Controls.Add(status); list.Controls.Add(filters, 0, 1);
            var tabsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty };
            foreach (var tab in tabs)
            {
                var button = new Button { Text = tab, AutoSize = true, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = tab == activeTab ? Blue : Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(0, 0, 12, 0), Cursor = Cursors.Hand, Tag = tab };
                button.FlatAppearance.BorderSize = 0;
                button.Click += delegate { activeTab = Convert.ToString(button.Tag); foreach (Button b in tabsPanel.Controls) b.ForeColor = Convert.ToString(b.Tag) == activeTab ? Blue : Muted; LoadRows(); };
                tabsPanel.Controls.Add(button); tabButtons.Add(button);
            }
            list.Controls.Add(tabsPanel, 0, 2); grid = NewGrid(); grid.SelectionChanged += delegate { var row = SelectedRow(); if (row != null) FillEditor(row); }; list.Controls.Add(grid, 0, 3);
            list.Controls.Add(new Label { Text = "One organization. Consistent operations. Service pricing, client tiers, and loyalty rewards are managed centrally. Branch managers handle local staff, stock, and day-to-day production.", Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), Padding = new Padding(8, 5, 8, 4), TextAlign = ContentAlignment.MiddleLeft }, 0, 4);
            ConfigureWorkspaceEditor(right, true);
        }

        private Panel CreateWorkspaceHeader(string subtitle)
        {
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE / ADMINISTRATION / " + title.ToUpperInvariant(), AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 16), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = subtitle, AutoSize = true, Location = new Point(0, 48), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
            addButton.Anchor = AnchorStyles.Top | AnchorStyles.Right; addButton.Size = new Size(154, 36); addButton.Location = new Point(0, 18);
            addButton.Click += delegate { EditRecord(null); };
            heading.Controls.Add(addButton); heading.Resize += delegate { addButton.Left = heading.ClientSize.Width - addButton.Width; };
            return heading;
        }

        private void ConfigureWorkspaceEditor(PrintCraftCrm.UI.RoundedPanel right, bool branchEditor)
        {
            var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); right.Controls.Add(editor);
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            editorTitle = new Label { Text = branchEditor ? "Edit branch" : "Edit reward", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) };
            editorSubtitle = new Label { Text = branchEditor ? "Select a location" : "Select a reward", AutoSize = true, Location = new Point(0, 23), ForeColor = Muted, Font = new Font("Segoe UI", 7F), AutoEllipsis = true };
            heading.Controls.Add(editorTitle); heading.Controls.Add(editorSubtitle); editor.Controls.Add(heading, 0, 0);
            var body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, AutoScroll = true, Margin = Padding.Empty };
            var fields = FieldNames();
            var fieldLayout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = fields.Length + 1, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 2, 8, 2), AutoSize = true };
            fieldLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            editorFields.Clear();
            var rowIndex = 0;
            foreach (var key in fields)
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                var cell = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
                cell.Controls.Add(new Label { Text = EditorFieldLabel(key, branchEditor), AutoSize = false, Location = new Point(0, 0), Size = new Size(230, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7.2F, FontStyle.Bold), AutoEllipsis = true });
                var input = CreateEditorInput(key, null, branchEditor);
                input.Location = new Point(0, 17); input.Height = 28; input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                cell.Resize += delegate { input.Width = Math.Max(100, cell.ClientSize.Width); }; cell.Controls.Add(input); editorFields[key] = input; fieldLayout.Controls.Add(cell, 0, rowIndex++);
            }
            if (branchEditor)
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
                fieldLayout.Controls.Add(new Label { Text = "Branch status · Open for new orders when active", Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8) }, 0, rowIndex);
            }
            else
            {
                fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                rewardPreview = new Label { Text = "REWARD PREVIEW\r\n0 points → 0% off\r\nPoints are deducted when a reward is redeemed.", Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 246, 255), ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(8) };
                fieldLayout.Controls.Add(rewardPreview, 0, rowIndex);
                EventHandler update = delegate { UpdateRewardPreview(); };
                if (editorFields.TryGetValue("RequiredPoints", out var pointsInput)) pointsInput.TextChanged += update;
                if (editorFields.TryGetValue("DiscountPercent", out var percentInput)) percentInput.TextChanged += update;
            }
            body.Controls.Add(fieldLayout); editor.Controls.Add(body, 0, 1);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White, Padding = new Padding(0, 6, 0, 0) };
            archiveButton = ActionButton(branchEditor ? "Deactivate" : "Deactivate", false); archiveButton.Width = 98; archiveButton.ForeColor = Color.FromArgb(185, 28, 28); archiveButton.Click += delegate { ArchiveSelected(); };
            var save = ActionButton("Save Changes", false); save.BackColor = Navy; save.ForeColor = Color.White; save.FlatAppearance.BorderColor = Navy; save.Width = 118; save.Click += delegate { SaveEditor(); };
            var cancel = ActionButton("Cancel", false); cancel.Width = 78; cancel.Click += delegate { ClearEditor(); };
            buttons.Controls.Add(save); buttons.Controls.Add(cancel); buttons.Controls.Add(archiveButton); editor.Controls.Add(buttons, 0, 2);
            archiveButton.Enabled = false;
        }

        private Control CreateEditorInput(string key, DataRow row, bool branchEditor)
        {
            if (key == "Status" || key == "IsActive")
                return new CheckBox { Text = branchEditor ? "Active · Open for new orders" : "Active reward", Checked = row == null || string.Equals(ReadText(row, key), "Active", StringComparison.OrdinalIgnoreCase) || string.Equals(ReadText(row, key), "True", StringComparison.OrdinalIgnoreCase) };
            if (branchEditor && key == "ManagerName") return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) };
            if (module == "suppliers" && (key == "MaterialId" || key == "SupplierId")) return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) };
            if (module == "suppliers" && key == "UnitOfMeasure") { var units = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 8.5F) }; units.Items.AddRange(new object[] { "Piece", "Sheet", "Roll", "Square foot", "Meter", "Kilogram", "Pack" }); return units; }
            if (module == "tiers" && key == "EligibleServices") { var services = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) }; services.Items.AddRange(new object[] { "All services", "Digital print", "Large format", "Offset print", "Finishing" }); services.SelectedItem = row == null ? "All services" : ReadText(row, key); return services; }
            if (module == "branches" && key == "BranchCode") { var code = new TextBox { BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 8.5F), MaxLength = 20, Text = row == null ? string.Empty : ReadText(row, key) }; SetFieldPlaceholder(code, key); return code; }
            if (key == "ValidityDays")
            {
                var validity = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) };
                validity.Items.AddRange(new object[] { "30 days after redemption", "60 days after redemption", "90 days after redemption" });
                validity.SelectedIndex = row == null ? 0 : ValidityIndex(ReadText(row, key));
                return validity;
            }
            if (key.EndsWith("Date", StringComparison.OrdinalIgnoreCase) || key == "LastUpdatedAt")
            {
                var date = row != null && row.Table.Columns.Contains(key) && row[key] != DBNull.Value ? DateValue(row[key]) : key == "ExpiryDate" ? DateTime.Today.AddDays(30) : DateTime.Today;
                return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Font = new Font("Segoe UI", 8.5F), Value = date };
            }
            var text = new TextBox { BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 8.5F), MaxLength = key == "RetentionReason" ? 430 : 32767, Text = row != null && row.Table.Columns.Contains(key) && row[key] != DBNull.Value ? Convert.ToString(row[key]) : string.Empty };
            SetFieldPlaceholder(text, key);
            return text;
        }

        private string EditorFieldLabel(string key, bool branchEditor)
        {
            if (key == "BranchCode") return "Branch Code *";
            if (branchEditor)
            {
                var branchLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "BranchName", "Branch name *" }, { "Address", "Street address *" }, { "City", "City *" }, { "ManagerName", "Branch manager *" }, { "ContactNumber", "Contact number *" }, { "OperatingHours", "Operating hours *" }, { "Status", "Branch status" } };
                return branchLabels.ContainsKey(key) ? branchLabels[key] : key;
            }
            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "ServiceName", "Service name *" }, { "Category", "Category *" }, { "BasePrice", "Selling price (PHP) *" }, { "MaterialCost", "Material cost per unit (PHP) *" }, { "UnitType", "Unit type *" },
                { "SupplierName", "Supplier name *" }, { "ContactEmail", "Contact email" }, { "LeadTimeDays", "Lead time (days)" }, { "MaterialId", "Material *" }, { "SupplierId", "Supplier *" }, { "UnitOfMeasure", "Unit of measure *" }, { "UnitCost", "Baseline unit cost (PHP) *" }, { "LastUpdatedAt", "Effective date *" },
                { "TierName", "Tier name *" }, { "TierCode", module == "loyalty" ? "Reward code *" : "Tier code" }, { "MinAnnualSpend", "Minimum lifetime spend (PHP) *" }, { "DiscountRate", "Discount rate (%) *" }, { "PointsMultiplier", "Points multiplier *" }, { "EligibleServices", "Eligible services" },
                { "Description", "Promo name *" }, { "PromoCode", "Promo code *" }, { "DiscountType", "Discount type *" }, { "DiscountValue", "Discount value *" }, { "MinimumSpend", "Minimum spend (PHP)" }, { "UsageLimit", "Usage limit" }, { "StartDate", "Start date *" }, { "ExpiryDate", module == "promos" ? "End date *" : "Expiry date *" }, { "EligibleBranchId", "Eligible branches" }, { "RetentionReason", module == "promos" ? "Retention / Campaign Reason *" : "Retention / Reward Reason *" },
                { "RequiredPoints", "Points required *" }, { "DiscountPercent", "Discount value (%) *" }, { "MinimumOrder", "Minimum order (PHP)" }, { "ValidityDays", "Reward validity" },
                { "Status", "Status" }, { "IsActive", "Status" }
            };
            return labels.ContainsKey(key) ? labels[key] : key;
        }

        private PrintCraftCrm.UI.RoundedPanel NewCard(Padding padding)
        {
            return new PrintCraftCrm.UI.RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = padding, Margin = new Padding(0, 0, 8, 0) };
        }

        private static DataGridView NewGrid()
        {
            var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, RowTemplate = { Height = 46 }, Font = new Font("Segoe UI", 8F), GridColor = Border };
            ApplyAdminGridStyle(grid);
            return grid;
        }

        private void FormatStatusCell(object sender, DataGridViewCellFormattingEventArgs args)
        {
            var view = sender as DataGridView;
            if (view == null || args.Value == null || args.ColumnIndex < 0 || view.Columns[args.ColumnIndex].Name != "Status") return;
            var value = Convert.ToString(args.Value);
            args.CellStyle.ForeColor = value == "Active" ? Color.FromArgb(21, 128, 61) : value == "Scheduled" ? Color.FromArgb(180, 83, 9) : Muted;
            args.CellStyle.BackColor = value == "Active" ? Color.FromArgb(220, 252, 231) : value == "Scheduled" ? Color.FromArgb(255, 247, 237) : Color.FromArgb(241, 245, 249);
        }

        private int ValidityIndex(string value)
        {
            var days = IntegerValue(value);
            return days >= 90 ? 2 : days >= 60 ? 1 : 0;
        }

        private static int IntegerValue(string value)
        {
            int parsed; return int.TryParse(value, out parsed) ? parsed : 0;
        }

        private void UpdateRewardPreview()
        {
            if (rewardPreview == null || rewardPreview.IsDisposed) return;
            var points = editorFields.ContainsKey("RequiredPoints") ? Convert.ToString(editorFields["RequiredPoints"].Text) : "0";
            var discount = editorFields.ContainsKey("DiscountPercent") ? Convert.ToString(editorFields["DiscountPercent"].Text) : "0";
            decimal value; if (!decimal.TryParse(discount, out value)) value = 0m;
            rewardPreview.Text = "REWARD PREVIEW\r\n" + points + " points → " + value.ToString("0.##") + "% off\r\nPoints are deducted when a reward is redeemed.";
        }

        private void UpdateServiceMarginPreview()
        {
            if (serviceMarginPreview == null || serviceMarginPreview.IsDisposed) return;
            decimal price;
            decimal cost;
            decimal.TryParse(editorFields.ContainsKey("BasePrice") ? Convert.ToString(editorFields["BasePrice"].Text) : "0", out price);
            decimal.TryParse(editorFields.ContainsKey("MaterialCost") ? Convert.ToString(editorFields["MaterialCost"].Text) : "0", out cost);
            var profit = price - cost;
            var margin = price <= 0m ? 0m : profit / price * 100m;
            serviceMarginPreview.Text = "GROSS MARGIN PREVIEW\r\n" + margin.ToString("0.0") + "% · PHP " + profit.ToString("N2") + " profit / unit";
        }

        private void UpdateServiceMarginPreviewFrom(Label preview, Dictionary<string, Control> controls)
        {
            if (preview == null || preview.IsDisposed) return;
            decimal price;
            decimal cost;
            decimal.TryParse(controls.ContainsKey("BasePrice") ? Convert.ToString(FieldValue("BasePrice", controls["BasePrice"])) : "0", out price);
            decimal.TryParse(controls.ContainsKey("MaterialCost") ? Convert.ToString(FieldValue("MaterialCost", controls["MaterialCost"])) : "0", out cost);
            var profit = price - cost;
            var margin = price <= 0m ? 0m : profit / price * 100m;
            preview.Text = "GROSS MARGIN PREVIEW\r\n" + margin.ToString("0.0") + "% · PHP " + profit.ToString("N2") + " profit / unit";
        }

        private void SetFieldPlaceholder(TextBox textBox, string key)
        {
            if (key == "RetentionReason")
            {
                PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(textBox, module == "promos" ? "e.g., Win-back offer for 60-day inactive clients or bulk repeat order retention..." : "e.g., Reward repeat visits and incentivize Platinum tier upgrades...");
                return;
            }
            var placeholders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "ServiceName", "e.g., Custom Heat Transfer Shirt" }, { "Category", "e.g., Apparel, Banner, Sticker, Digital Print" }, { "BasePrice", "0.00" }, { "MaterialCost", "0.00" }, { "UnitType", "e.g., Piece, Square foot, Sheet" },
                { "SupplierName", "e.g., Paperline Trading Co." }, { "ContactEmail", "e.g., orders@supplier.com" }, { "LeadTimeDays", "e.g., 3" }, { "UnitCost", "0.00" },
                { "TierName", "e.g., Gold, Platinum, Enterprise" }, { "TierCode", "e.g., TIER-003" }, { "MinAnnualSpend", "0.00" }, { "DiscountRate", "e.g., 5" }, { "PointsMultiplier", "e.g., 1.50" },
                { "Description", "e.g., Holiday repeat-order offer" }, { "PromoCode", "e.g., HOLIDAY10" }, { "DiscountValue", "e.g., 10" }, { "MinimumSpend", "0.00" }, { "UsageLimit", "e.g., 500" },
                { "RequiredPoints", "e.g., 50" }, { "DiscountPercent", "e.g., 5" }, { "MinimumOrder", "0.00" },
                { "BranchCode", "e.g., BR-003" }, { "BranchName", "e.g., PrintCraft Makati" }, { "Address", "e.g., 123 Main Street" }, { "City", "e.g., Makati City" }, { "ContactNumber", "e.g., +63 912 345 6789" }, { "OperatingHours", "e.g., Mon-Sat, 8:00 AM - 7:00 PM" }
            };
            if (placeholders.TryGetValue(key, out var placeholder)) PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(textBox, placeholder);
        }

        private string AddLabel() { return module == "services" ? "+ Add Service" : module == "suppliers" ? "+ Add Supplier" : module == "tiers" ? "+ Add Tier" : module == "promos" ? "+ Add Promo" : module == "loyalty" ? "+ Add Reward" : "+ Add Branch"; }
        private string ListTitle() { return module == "services" ? "Print services" : module == "suppliers" ? "Suppliers & material costs" : module == "tiers" ? "Client tier rules" : module == "promos" ? "Promotional offers" : module == "loyalty" ? "Redemption rewards" : "Branch directory"; }
        private bool IsReadOnlyTab(string tab) { return tab == "Client assignments" || tab == "Client leaderboard" || tab == "Cost history"; }

        private string ApiPath()
        {
            if (module == "services") return "api/admin/services";
            if (module == "suppliers") return "api/admin/suppliers-costs";
            if (module == "tiers") return "api/admin/client-tiers";
            if (module == "promos") return "api/admin/promotions";
            if (module == "loyalty") return "api/admin/loyalty";
            return "api/admin/branches";
        }

        private void LoadRows(int selectId = 0)
        {
            try
            {
                var path = ApiPath() + "?adminUserId=" + AdminUserId + "&tab=" + Q(activeTab);
                source = ToDataTable(ApiGetRows(path));
                if (module == "loyalty")
                {
                    var leaderboard = ToDataTable(ApiGetRows(ApiPath() + "?adminUserId=" + AdminUserId + "&tab=" + Q("Client leaderboard")));
                    leaderboardGrid.DataSource = leaderboard;
                    ConfigureLeaderboardColumns();
                }
                if (module == "branches") ConfigureBranchManagerEditorLookups();
                if (module == "promos") ConfigurePromoBranchEditorLookups();
                if (module == "suppliers" && activeTab == "Material costs")
                {
                    ConfigureMaterialCostEditorLookups();
                    materialFilter.BeginUpdate();
                    try
                    {
                        var selectedMaterial = Convert.ToString(materialFilter.SelectedItem);
                        materialFilter.Items.Clear();
                        materialFilter.Items.Add("All materials");
                        foreach (var materialName in source.AsEnumerable().Select(row => Convert.ToString(row["MaterialName"])).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name, StringComparer.OrdinalIgnoreCase)) materialFilter.Items.Add(materialName);
                        materialFilter.SelectedItem = materialFilter.Items.Contains(selectedMaterial) ? selectedMaterial : "All materials";
                    }
                    finally { materialFilter.EndUpdate(); }
                }
                FilterRows();
                grid.ClearSelection();
                grid.CurrentCell = null;
                ClearEditor();
                if (selectId > 0)
                {
                    foreach (DataGridViewRow item in grid.Rows)
                    {
                        var view = item.DataBoundItem as DataRowView;
                        if (view == null || ReadId(view.Row) != selectId) continue;
                        item.Selected = true;
                        if (item.Cells.Cast<DataGridViewCell>().Any(cell => cell.Visible)) grid.CurrentCell = item.Cells.Cast<DataGridViewCell>().First(cell => cell.Visible);
                        break;
                    }
                }
            }
            catch (Exception exception) { MessageBox.Show(this, "The " + title + " data could not be loaded. " + exception.Message, "Admin data error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ConfigureMaterialCostEditorLookups()
        {
            if (editorFields.TryGetValue("MaterialId", out var materialControl) && materialControl is ComboBox materialCombo)
            {
                var activeMaterials = source.Clone();
                foreach (DataRow row in source.Rows)
                    if (string.Equals(Convert.ToString(row["Status"]), "Active", StringComparison.OrdinalIgnoreCase)) activeMaterials.ImportRow(row);
                materialCombo.DataSource = activeMaterials;
                materialCombo.DisplayMember = "MaterialName";
                materialCombo.ValueMember = "MaterialId";
                materialCombo.Enabled = false;
            }
            if (editorFields.TryGetValue("SupplierId", out var supplierControl) && supplierControl is ComboBox supplierCombo)
            {
                var suppliers = ToDataTable(ApiGetRows(ApiPath() + "?adminUserId=" + AdminUserId + "&tab=" + Q("Supplier directory")));
                var supplierTable = suppliers.Clone();
                foreach (DataRow supplier in suppliers.Rows)
                    if (string.Equals(Convert.ToString(supplier["Status"]), "Active", StringComparison.OrdinalIgnoreCase)) supplierTable.ImportRow(supplier);
                supplierCombo.DataSource = supplierTable;
                supplierCombo.DisplayMember = "SupplierName";
                supplierCombo.ValueMember = "SupplierId";
            }
        }

        private void ClearEditor()
        {
            selectedId = 0;
            selectedBaselineCost = 0m;
            foreach (var field in editorFields)
            {
                var check = field.Value as CheckBox;
                if (check != null)
                {
                    check.Checked = field.Key == "Status" || field.Key == "IsActive";
                    continue;
                }

                var date = field.Value as DateTimePicker;
                if (date != null)
                {
                    date.Value = field.Key == "ExpiryDate" ? DateTime.Today.AddDays(30) : DateTime.Today;
                    continue;
                }

                var combo = field.Value as ComboBox;
                if (combo != null)
                {
                    combo.SelectedIndex = module == "promos" && (field.Key == "EligibleBranchId" || field.Key == "DiscountType") || module == "loyalty" && field.Key == "ValidityDays" ? 0 : -1;
                    continue;
                }

                var text = field.Value as TextBox;
                if (text != null) text.Clear();
            }
            if (editorFields.TryGetValue("ExpiryDate", out var expiry) && expiry is DateTimePicker expiryPicker) expiryPicker.Value = DateTime.Today.AddDays(30);
            UpdateTierBenefitPreview();
            UpdateSupplierCostNotice();
            UpdateRewardPreview();
            UpdateServiceMarginPreview();
            if (module == "loyalty" && editorTitle != null) editorTitle.Text = "Edit reward";
            else if (module == "branches" && editorTitle != null) editorTitle.Text = "Edit branch";
            else if (editorTitle != null) editorTitle.Text = module == "promos" ? "Edit promotion" : "Edit " + title;
            if (editorSubtitle != null) editorSubtitle.Text = module == "branches" ? "New branch · code assigned on save" : module == "loyalty" ? "New reward · define points and validity" : string.Empty;
            if (archiveButton != null) archiveButton.Enabled = false;
        }

        private void FillEditor(DataRow row)
        {
            selectedId = ReadId(row);
            if (module == "loyalty")
            {
                if (editorTitle != null) editorTitle.Text = "Edit reward";
                if (editorSubtitle != null) editorSubtitle.Text = ReadText(row, "TierCode") + " · " + ReadText(row, "Redeemed") + " redemptions";
            }
            else if (module == "branches")
            {
                if (editorTitle != null) editorTitle.Text = "Edit branch";
                if (editorSubtitle != null) editorSubtitle.Text = ReadText(row, "BranchCode") + " · " + ReadText(row, "BranchName");
            }
            else if (editorTitle != null) editorTitle.Text = module == "promos" ? "Edit promotion · " + ReadText(row, "PromoCode") + " · " + ReadText(row, "Status") : "Edit " + title;
            if (archiveButton != null) archiveButton.Enabled = true;
            if (module == "suppliers" && activeTab == "Material costs" && row.Table.Columns.Contains("UnitCost")) selectedBaselineCost = Convert.ToDecimal(row["UnitCost"]);
            foreach (var field in editorFields)
            {
                if (!row.Table.Columns.Contains(field.Key) || row.IsNull(field.Key)) continue;

                var check = field.Value as CheckBox;
                if (check != null)
                {
                    var value = Convert.ToString(row[field.Key]);
                    check.Checked = field.Key == "Status"
                        ? string.Equals(value, "Active", StringComparison.OrdinalIgnoreCase)
                        : string.Equals(value, "True", StringComparison.OrdinalIgnoreCase) || value == "1";
                    continue;
                }

                var date = field.Value as DateTimePicker;
                if (date != null)
                {
                    date.Value = DateValue(row[field.Key]);
                    continue;
                }

                var combo = field.Value as ComboBox;
                if (combo != null)
                {
                    if (field.Key == "MaterialId" || field.Key == "SupplierId" || field.Key == "EligibleBranchId" || field.Key == "ManagerName") combo.SelectedValue = row[field.Key];
                    else if (field.Key == "DiscountType") combo.SelectedItem = Convert.ToString(row[field.Key]) == "Fixed" || Convert.ToString(row[field.Key]) == "Fixed PHP" ? "Fixed Amount" : "Percentage";
                    else if (field.Key == "ValidityDays") combo.SelectedIndex = ValidityIndex(Convert.ToString(row[field.Key]));
                    else combo.Text = Convert.ToString(row[field.Key]);
                    continue;
                }
                var text = field.Value as TextBox;
                if (text != null) text.Text = Convert.ToString(row[field.Key]);
            }
            UpdateTierBenefitPreview();
            UpdateSupplierCostNotice();
            UpdateRewardPreview();
            UpdateServiceMarginPreview();
        }

        private void ConfigureBranchManagerEditorLookups()
        {
            if (!editorFields.TryGetValue("ManagerName", out var managerControl) || !(managerControl is ComboBox combo)) return;
            combo.DataSource = LoadBranchManagers();
            combo.DisplayMember = "FullName";
            combo.ValueMember = "FullName";
        }

        private DataTable LoadBranchManagers()
        {
            return ToDataTable(ApiGetRows("api/admin/branches/managers?adminUserId=" + AdminUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        private DataTable LoadActiveBranches()
        {
            var rows = ToDataTable(ApiGetRows("api/admin/branches?adminUserId=" + AdminUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            var branches = new DataTable(); branches.Columns.Add("BranchId", typeof(int)); branches.Columns.Add("BranchName", typeof(string));
            branches.Rows.Add(0, "All branches");
            foreach (DataRow row in rows.Rows)
                if (string.Equals(Convert.ToString(row["Status"]), "Active", StringComparison.OrdinalIgnoreCase)) branches.Rows.Add(Convert.ToInt32(row["BranchId"]), Convert.ToString(row["BranchName"]));
            return branches;
        }

        private void UpdateBranchTabCounts()
        {
            if (source == null) return;
            foreach (var button in tabButtons)
            {
                var tab = Convert.ToString(button.Tag);
                var count = tab == "All branches" ? source.Rows.Count : source.AsEnumerable().Count(row => tab == "Active" ? string.Equals(Convert.ToString(row["Status"]), "Active", StringComparison.OrdinalIgnoreCase) : !string.Equals(Convert.ToString(row["Status"]), "Active", StringComparison.OrdinalIgnoreCase));
                button.Text = tab + " (" + count.ToString("N0") + ")";
            }
        }

        private void ConfigurePromoBranchEditorLookups()
        {
            if (!editorFields.TryGetValue("EligibleBranchId", out var control) || !(control is ComboBox combo)) return;
            combo.DataSource = LoadActiveBranches();
            combo.DisplayMember = "BranchName";
            combo.ValueMember = "BranchId";
            if (combo.SelectedIndex < 0) combo.SelectedIndex = 0;
        }

        private void UpdatePromoTabCounts()
        {
            if (source == null) return;
            foreach (var button in tabButtons)
            {
                var tab = Convert.ToString(button.Tag);
                var count = tab == "All promos" ? source.Rows.Count : source.AsEnumerable().Count(row => string.Equals(Convert.ToString(row["Status"]), tab, StringComparison.OrdinalIgnoreCase));
                button.Text = tab + " (" + count.ToString("N0") + ")";
            }
        }

        private void UpdateTierBenefitPreview()
        {
            if (tierBenefitPreview == null || tierBenefitPreview.IsDisposed) return;
            decimal discount;
            decimal multiplier;
            decimal.TryParse(editorFields.ContainsKey("DiscountRate") ? Convert.ToString(editorFields["DiscountRate"].Text) : "0", out discount);
            decimal.TryParse(editorFields.ContainsKey("PointsMultiplier") ? Convert.ToString(editorFields["PointsMultiplier"].Text) : "1", out multiplier);
            tierBenefitPreview.Text = "TIER BENEFITS\r\n" + discount.ToString("0.##") + "% off + " + multiplier.ToString("0.##") + "× loyalty points";
        }

        private void UpdateSupplierCostNotice()
        {
            if (supplierCostNotice == null || supplierCostNotice.IsDisposed) return;
            decimal newCost;
            decimal.TryParse(editorFields.ContainsKey("UnitCost") ? Convert.ToString(editorFields["UnitCost"].Text) : "0", out newCost);
            supplierCostNotice.Text = "Cost change: PHP " + selectedBaselineCost.ToString("N2") + " → PHP " + newCost.ToString("N2") + ". Updated costs affect future baseline estimates; existing FIFO batch lots retain their recorded purchase cost.";
        }

        private void SaveEditor()
        {
            if (IsReadOnlyTab(activeTab)) return;
            if (module == "suppliers" && activeTab == "Supplier directory")
            {
                var supplierRow = SelectedRow();
                if (supplierRow == null) { MessageBox.Show(this, "Select a supplier first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                EditRecord(supplierRow);
                return;
            }

            var fields = new Dictionary<string, object>();
            foreach (var field in editorFields) fields[field.Key] = FieldValue(field.Key, field.Value);
            if ((module == "loyalty" || module == "branches") && selectedId <= 0) { MessageBox.Show(this, "Select an existing record or use the Add button first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            try
            {
                ApiPut<Dictionary<string, object>>(ApiPath(), new Dictionary<string, object>
                {
                    { "adminUserId", AdminUserId },
                    { "id", selectedId },
                    { "tab", activeTab },
                    { "fields", fields }
                });
                LoadRows(selectedId);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, "The record could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FilterRows()
        {
            if (source == null || grid == null || grid.IsDisposed) return;
            var filtered = source.Clone(); var term = search == null ? string.Empty : search.Text.Trim(); var state = status == null || status.SelectedItem == null ? "All statuses" : Convert.ToString(status.SelectedItem);
            foreach (DataRow row in source.Rows)
            {
                if (!string.IsNullOrEmpty(term) && string.Join(" ", row.ItemArray).IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (state != "All statuses" && state != "All rewards" && source.Columns.Contains("Status") && !string.Equals(Convert.ToString(row["Status"]), state, StringComparison.OrdinalIgnoreCase)) continue;
                if (module == "suppliers" && activeTab == "Material costs" && materialFilter != null && materialFilter.SelectedIndex > 0 && !string.Equals(Convert.ToString(row["MaterialName"]), Convert.ToString(materialFilter.SelectedItem), StringComparison.OrdinalIgnoreCase)) continue;
                if (module == "services" && (activeTab == "Active" || activeTab == "Archived") && source.Columns.Contains("IsActive") && Convert.ToBoolean(row["IsActive"]) != (activeTab == "Active")) continue;
                if (module == "branches" && (activeTab == "Active" || activeTab == "Archived") && source.Columns.Contains("Status") && (activeTab == "Active" ? Convert.ToString(row["Status"]) != "Active" : Convert.ToString(row["Status"]) == "Active")) continue;
                if (module == "promos" && activeTab != "All promos" && source.Columns.Contains("Status") && !string.Equals(Convert.ToString(row["Status"]), activeTab, StringComparison.OrdinalIgnoreCase)) continue;
                filtered.ImportRow(row);
            }
            grid.DataSource = filtered;
            foreach (DataGridViewColumn column in grid.Columns) if (IsId(column.Name) || column.Name == "IsActive" || column.Name == "EligibleBranchId" || column.Name == "SupplierId") column.Visible = false;
            ConfigureGridColumns();
            if (listSubtitle != null)
            {
                if (module == "suppliers" && activeTab == "Material costs") listSubtitle.Text = source.AsEnumerable().Select(row => Convert.ToString(row["SupplierName"])).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.OrdinalIgnoreCase).Count().ToString("N0") + " suppliers · Latest purchasing costs";
                else if (module == "tiers" && activeTab == "Tier configuration") listSubtitle.Text = source.Rows.Count.ToString("N0") + " tiers · Benefits based on lifetime spend & tier assignment";
                else if (module == "promos") listSubtitle.Text = source.Rows.Count.ToString("N0") + " offers · Manage eligibility, limits, and validity";
                else if (module == "loyalty") listSubtitle.Text = "Base earn rate: 1 point per PHP 100 spent (multiplied by client tier)";
                else if (module == "branches") listSubtitle.Text = source.Rows.Count.ToString("N0") + " locations · Organization-wide administration";
                else listSubtitle.Text = filtered.Rows.Count.ToString("N0") + (activeTab == "Client assignments" ? " client assignments" : activeTab == "Cost history" ? " cost history entries" : " records");
            }
            if (module == "promos") UpdatePromoTabCounts();
            if (module == "branches") UpdateBranchTabCounts();
        }

        private void ConfigureGridColumns()
        {
            string[] visible = null;
            if (module == "suppliers" && activeTab == "Material costs") visible = new[] { "MaterialName", "SupplierName", "UnitOfMeasure", "UnitCost", "CostChange", "Status" };
            else if (module == "suppliers" && activeTab == "Supplier directory") visible = new[] { "SupplierName", "ContactEmail", "LeadTimeDays", "MaterialCount", "Status" };
            else if (module == "suppliers" && activeTab == "Cost history") visible = new[] { "Material", "Supplier", "UnitCost", "Quantity", "EntryType", "Details", "ChangedBy", "CreatedAt" };
            else if (module == "tiers" && activeTab == "Tier configuration") visible = new[] { "TierName", "TierCode", "MinAnnualSpend", "DiscountRate", "ClientCount", "Status" };
            else if (module == "tiers" && activeTab == "Client assignments") visible = new[] { "ClientName", "AssignedTier", "LifetimeSpend", "DiscountRate" };
            else if (module == "promos") visible = new[] { "Description", "PromoCode", "DiscountLabel", "ExpiryDate", "UsageDisplay", "Status" };
            else if (module == "loyalty") visible = new[] { "TierCode", "RequiredPoints", "DiscountPercent", "Redeemed", "Status" };
            else if (module == "branches") visible = new[] { "BranchDisplay", "City", "ManagerName", "StaffCount", "Status" };
            if (visible == null) return;
            foreach (DataGridViewColumn column in grid.Columns) column.Visible = visible.Contains(column.Name, StringComparer.OrdinalIgnoreCase);
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "MaterialName", "MATERIAL" }, { "SupplierName", "SUPPLIER" }, { "UnitOfMeasure", "UNIT" }, { "UnitCost", "UNIT COST (PHP)" },
                { "CostChange", "CHANGE" }, { "Status", "STATUS" }, { "ContactEmail", "CONTACT EMAIL" }, { "LeadTimeDays", "LEAD TIME (DAYS)" },
                { "MaterialCount", "MATERIALS" }, { "TierName", "TIER" }, { "TierCode", "CODE" }, { "MinAnnualSpend", "MIN. SPEND (PHP)" },
                { "DiscountRate", "DISCOUNT" }, { "ClientCount", "CLIENTS" }, { "ClientName", "CLIENT" }, { "AssignedTier", "ASSIGNED TIER" },
                { "LifetimeSpend", "LIFETIME SPEND (PHP)" }, { "Material", "MATERIAL" }, { "Quantity", "QUANTITY" }, { "EntryType", "ENTRY TYPE" },
                { "Details", "DETAILS" }, { "ChangedBy", "CHANGED BY" }, { "CreatedAt", "DATE" }
            };
            headers["Description"] = "PROMOTION"; headers["PromoCode"] = "CODE"; headers["DiscountLabel"] = "DISCOUNT"; headers["ExpiryDate"] = "VALID UNTIL"; headers["UsageDisplay"] = "USED / LIMIT";
            headers["BranchDisplay"] = "BRANCH / CODE"; headers["City"] = "CITY"; headers["ManagerName"] = "BRANCH MANAGER"; headers["StaffCount"] = "STAFF";
            headers["RequiredPoints"] = "POINTS REQUIRED"; headers["Redeemed"] = "REDEEMED";
            headers["DiscountPercent"] = "DISCOUNT";
            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (headers.TryGetValue(column.Name, out var header)) column.HeaderText = header;
                if (column.Name == "UnitCost" || column.Name == "MinAnnualSpend" || column.Name == "LifetimeSpend" || column.Name == "MinimumOrder") column.DefaultCellStyle.Format = "N2";
                if (column.Name == "DiscountRate" || column.Name == "DiscountPercent") column.DefaultCellStyle.Format = "0.##'%'";
                if (column.Name == "CreatedAt" || column.Name == "ExpiryDate") column.DefaultCellStyle.Format = "dd MMM yyyy";
                if (column.Name == "BranchDisplay") { column.DefaultCellStyle.WrapMode = DataGridViewTriState.True; column.DefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold); }
            }
        }

        private void ConfigureLeaderboardColumns()
        {
            if (leaderboardGrid == null || leaderboardGrid.Columns.Count == 0) return;
            var visible = new[] { "Rank", "ClientName", "TierCode", "AvailablePoints" };
            foreach (DataGridViewColumn column in leaderboardGrid.Columns)
            {
                column.Visible = visible.Contains(column.Name, StringComparer.OrdinalIgnoreCase);
                if (column.Name == "Rank") column.HeaderText = "RANK";
                else if (column.Name == "ClientName") column.HeaderText = "CLIENT";
                else if (column.Name == "TierCode") column.HeaderText = "TIER";
                else if (column.Name == "AvailablePoints") { column.HeaderText = "AVAILABLE POINTS"; column.DefaultCellStyle.Format = "N0"; column.DefaultCellStyle.ForeColor = Blue; column.DefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold); }
            }
        }

        private DataRow SelectedRow()
        {
            if (grid == null || grid.CurrentRow == null) return null; var view = grid.CurrentRow.DataBoundItem as DataRowView; return view == null ? null : view.Row;
        }

        private void EditRecord(DataRow row)
        {
            if (IsReadOnlyTab(activeTab)) return;
            var fields = FieldNames(); var dialog = new Form { ClientSize = new Size(620, 520), MinimumSize = new Size(500, 380), MaximumSize = new Size(760, 520), MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi };
            var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Navy, Padding = new Padding(20, 9, 20, 7) };
            header.Controls.Add(new Label { Text = row == null ? AddLabel().TrimStart('+', ' ') : "Edit " + title, Dock = DockStyle.Top, Height = 28, ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
            header.Controls.Add(new Label { Text = module == "promos" ? "Manage eligibility, limits, and validity." : module == "loyalty" ? "Create a reward with clear points and discount rules." : module == "branches" ? "Add a branch and assign an active Branch Manager." : "Complete the required details to create this record.", Dock = DockStyle.Bottom, Height = 17, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 8F) });
            var body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, AutoScroll = true, Padding = new Padding(22, 14, 22, 14) };
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 62, BackColor = Color.White, Padding = new Padding(12) };
            var controls = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase); var y = 8; int savedId = row == null ? 0 : ReadId(row);
            foreach (var key in fields)
            {
                var labelText = module == "promos" && key == "Description" ? "PROMO NAME *" : module == "loyalty" || module == "branches" ? EditorFieldLabel(key, module == "branches").ToUpperInvariant() : key.ToUpperInvariant() + (module == "promos" && (key == "PromoCode" || key == "DiscountType" || key == "DiscountValue" || key == "StartDate" || key == "ExpiryDate") ? " *" : string.Empty);
                var label = new Label { Text = labelText, Location = new Point(0, y), Size = new Size(500, 17), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; body.Controls.Add(label); y += 18;
                Control input;
                if (key == "IsActive" || key == "Status") { var check = new CheckBox { Text = "Enabled / active", Location = new Point(0, y), Width = 500, Height = 26, Checked = row == null || row.Table.Columns.Contains(key) && (Convert.ToString(row[key]) == "Active" || Convert.ToString(row[key]) == "True"), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; input = check; }
                else if (module == "branches" && key == "ManagerName") { var manager = new ComboBox { Location = new Point(0, y), Width = 500, Height = 28, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = LoadBranchManagers(), DisplayMember = "FullName", ValueMember = "FullName" }; if (row != null && row.Table.Columns.Contains(key)) manager.SelectedValue = Convert.ToString(row[key]); input = manager; }
                else if (module == "tiers" && key == "EligibleServices") { var services = new ComboBox { Location = new Point(0, y), Width = 500, Height = 28, DropDownStyle = ComboBoxStyle.DropDownList }; services.Items.AddRange(new object[] { "All services", "Digital print", "Large format", "Offset print", "Finishing" }); services.SelectedItem = row == null ? "All services" : ReadText(row, key); input = services; }
                else if (module == "branches" && key == "BranchCode") { var code = new TextBox { Location = new Point(0, y), Width = 500, Height = 28, MaxLength = 20, Text = row == null ? string.Empty : ReadText(row, key), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; SetFieldPlaceholder(code, key); input = code; }
                else if (module == "loyalty" && key == "ValidityDays") { var validity = new ComboBox { Location = new Point(0, y), Width = 500, Height = 28, DropDownStyle = ComboBoxStyle.DropDownList }; validity.Items.AddRange(new object[] { "30 days after redemption", "60 days after redemption", "90 days after redemption" }); validity.SelectedIndex = row == null ? 0 : ValidityIndex(ReadText(row, key)); input = validity; }
                else if (module == "promos" && key == "DiscountType") { var combo = new ComboBox { Location = new Point(0, y), Width = 500, Height = 28, DropDownStyle = ComboBoxStyle.DropDownList }; combo.Items.AddRange(new object[] { "Percentage", "Fixed Amount" }); combo.SelectedItem = row != null && row.Table.Columns.Contains(key) && (Convert.ToString(row[key]) == "Fixed" || Convert.ToString(row[key]) == "Fixed PHP") ? "Fixed Amount" : "Percentage"; input = combo; }
                else if (module == "promos" && key == "EligibleBranchId") { var combo = new ComboBox { Location = new Point(0, y), Width = 500, Height = 28, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = LoadActiveBranches(), DisplayMember = "BranchName", ValueMember = "BranchId" }; if (row != null && row.Table.Columns.Contains(key) && row[key] != DBNull.Value) combo.SelectedValue = row[key]; input = combo; }
                else if (key.EndsWith("Date", StringComparison.OrdinalIgnoreCase) || key == "LastUpdatedAt") { var date = new DateTimePicker { Location = new Point(0, y), Width = 500, Format = DateTimePickerFormat.Short, Value = row != null && row.Table.Columns.Contains(key) && row[key] != DBNull.Value ? DateValue(row[key]) : key == "ExpiryDate" ? DateTime.Today.AddDays(30) : DateTime.Today, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; input = date; }
                else { var text = new TextBox { Location = new Point(0, y), Width = 500, Height = 28, MaxLength = key == "RetentionReason" ? 430 : 32767, Text = row != null && row.Table.Columns.Contains(key) ? Convert.ToString(row[key]) : string.Empty, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; SetFieldPlaceholder(text, key); input = text; }
                input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; body.Controls.Add(input); controls[key] = input; y += 40;
            }
            if (module == "services")
            {
                var modalMarginPreview = new Label { Location = new Point(0, y), Size = new Size(500, 54), ForeColor = Navy, BackColor = Color.FromArgb(239, 246, 255), Font = new Font("Segoe UI", 9F, FontStyle.Bold), Padding = new Padding(8), TextAlign = ContentAlignment.MiddleCenter, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                body.Controls.Add(modalMarginPreview);
                EventHandler updateMargin = delegate { UpdateServiceMarginPreviewFrom(modalMarginPreview, controls); };
                if (controls.TryGetValue("BasePrice", out var priceControl)) priceControl.TextChanged += updateMargin;
                if (controls.TryGetValue("MaterialCost", out var materialControl)) materialControl.TextChanged += updateMargin;
                UpdateServiceMarginPreviewFrom(modalMarginPreview, controls);
            }
            if (module == "promos") body.Controls.Add(new Label { Text = "Cannot combine with tier or loyalty discounts. The best eligible discount applies at checkout.", Location = new Point(0, y), Size = new Size(500, 42), ForeColor = Color.FromArgb(154, 52, 18), BackColor = Color.FromArgb(255, 247, 237), Font = new Font("Segoe UI", 8F), Padding = new Padding(8), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right });
            body.Resize += delegate { foreach (Control control in body.Controls) if (control is Label || control is TextBox || control is DateTimePicker || control is ComboBox || control is CheckBox) control.Width = Math.Max(120, body.ClientSize.Width - 46); };
            var save = ActionButton(row == null ? AddLabel().TrimStart('+', ' ') : "Save Changes", row == null); if (row != null) { save.BackColor = Navy; save.ForeColor = Color.White; save.FlatAppearance.BorderColor = Navy; } save.Location = new Point(0, 10); save.Width = 132; save.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            var cancel = ActionButton("Cancel", false); cancel.Location = new Point(0, 10); cancel.Width = 86; cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; cancel.Click += delegate { dialog.Close(); };
            footer.Controls.Add(save); footer.Controls.Add(cancel); footer.Resize += delegate { cancel.Left = footer.ClientSize.Width - cancel.Width - 8; save.Left = cancel.Left - save.Width - 10; };
            save.Click += delegate
            {
                try
                {
                    var validation = ValidateModalFields(controls);
                    if (!string.IsNullOrEmpty(validation)) { MessageBox.Show(dialog, validation, "Required information", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    var data = new Dictionary<string, object>(); foreach (var item in controls) data[item.Key] = FieldValue(item.Key, item.Value);
                    if (module == "branches" && !data.ContainsKey("BranchCode")) data["BranchCode"] = row != null && row.Table.Columns.Contains("BranchCode") ? Convert.ToString(row["BranchCode"]) : string.Empty;
                    var payload = new Dictionary<string, object> { { "adminUserId", AdminUserId }, { "id", row == null ? 0 : ReadId(row) }, { "tab", activeTab }, { "fields", data } };
                    var result = ApiPut<Dictionary<string, object>>(ApiPath(), payload);
                    if (result != null && result.ContainsKey("id")) savedId = Convert.ToInt32(result["id"], System.Globalization.CultureInfo.InvariantCulture);
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                }
                catch (Exception exception) { MessageBox.Show(dialog, "The record could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.Controls.Add(body); dialog.Controls.Add(header); dialog.Controls.Add(footer);
            PrintCraftCrm.UI.SaaSThemeHelper.ConfigureBorderlessModal(dialog, cancel);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                if (row == null && module == "promos" && activeTab != "All promos")
                {
                    activeTab = "All promos";
                    foreach (var button in tabButtons) button.ForeColor = Convert.ToString(button.Tag) == activeTab ? Blue : Muted;
                }
                if (row == null && module == "branches" && activeTab != "All branches")
                {
                    activeTab = "All branches";
                    foreach (var button in tabButtons) button.ForeColor = Convert.ToString(button.Tag) == activeTab ? Blue : Muted;
                }
                LoadRows(savedId);
            }
        }

        private string ValidateModalFields(Dictionary<string, Control> controls)
        {
            Func<string, string> value = key => controls.ContainsKey(key) ? Convert.ToString(FieldValue(key, controls[key])) ?? string.Empty : string.Empty;
            if (module == "promos")
            {
                if (string.IsNullOrWhiteSpace(value("Description")) || string.IsNullOrWhiteSpace(value("PromoCode")) || string.IsNullOrWhiteSpace(value("RetentionReason"))) return "Enter the promo name, promo code, and retention/campaign reason.";
                decimal discount;
                if (!decimal.TryParse(value("DiscountValue"), out discount) || discount <= 0m || (value("DiscountType") == "Percent" && discount > 100m)) return "Enter a valid discount value; percentage discounts cannot exceed 100%.";
                if (DateValue(FieldValue("StartDate", controls["StartDate"])).Date > DateValue(FieldValue("ExpiryDate", controls["ExpiryDate"])).Date) return "The end date cannot be earlier than the start date.";
            }
            else if (module == "loyalty")
            {
                int points; decimal discount;
                if (string.IsNullOrWhiteSpace(value("TierCode")) || string.IsNullOrWhiteSpace(value("RetentionReason")) || !int.TryParse(value("RequiredPoints"), out points) || points <= 0 || !decimal.TryParse(value("DiscountPercent"), out discount) || discount <= 0m || discount > 100m || value("ValidityDays") == "0") return "Enter the reward code, retention/reward reason, positive points requirement, discount up to 100%, and validity period.";
                if (DateValue(FieldValue("StartDate", controls["StartDate"])).Date > DateValue(FieldValue("ExpiryDate", controls["ExpiryDate"])).Date) return "The expiry date cannot be earlier than the start date.";
            }
            else if (module == "branches" && (string.IsNullOrWhiteSpace(value("BranchCode")) || string.IsNullOrWhiteSpace(value("BranchName")) || string.IsNullOrWhiteSpace(value("Address")) || string.IsNullOrWhiteSpace(value("City")) || string.IsNullOrWhiteSpace(value("ManagerName")) || string.IsNullOrWhiteSpace(value("ContactNumber")) || string.IsNullOrWhiteSpace(value("OperatingHours")))) return "Complete the branch code, branch name, address, city, manager, contact number, and operating hours.";
            return string.Empty;
        }

        private void AddSupplierDialog()
        {
            try
            {
                var savedSupplierId = 0;
                var materials = ToDataTable(ApiGetRows(ApiPath() + "?adminUserId=" + AdminUserId.ToString(System.Globalization.CultureInfo.InvariantCulture) + "&tab=" + Q("Material costs")));
                var selectable = materials.Clone();
                foreach (DataRow item in materials.Rows) if (string.Equals(Convert.ToString(item["Status"]), "Active", StringComparison.OrdinalIgnoreCase)) selectable.ImportRow(item);
                if (selectable.Rows.Count == 0) { MessageBox.Show(this, "Add an active material before adding a supplier baseline cost.", "No active materials", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                using (var dialog = new Form { ClientSize = new Size(680, 430), MinimumSize = new Size(560, 400), MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
                {
                    var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(22, 18, 22, 14), BackColor = Color.FromArgb(248, 250, 252) };
                    fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                    for (var i = 0; i < 4; i++) fields.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
                    var supplierName = new TextBox { Dock = DockStyle.Fill, MaxLength = 120, Font = new Font("Segoe UI", 9F) };
                    var email = new TextBox { Dock = DockStyle.Fill, MaxLength = 100, Font = new Font("Segoe UI", 9F) };
                    SetFieldPlaceholder(supplierName, "SupplierName");
                    SetFieldPlaceholder(email, "ContactEmail");
                    var lead = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0, Maximum = 3650, ThousandsSeparator = true, Font = new Font("Segoe UI", 9F) };
                    var material = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = selectable, DisplayMember = "MaterialName", ValueMember = "MaterialId", Font = new Font("Segoe UI", 9F) };
                    var unit = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 9F) }; unit.Items.AddRange(new object[] { "Piece", "Sheet", "Roll", "Square foot", "Meter", "Kilogram", "Pack" });
                    var cost = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Minimum = 0, Maximum = 1000000000, ThousandsSeparator = true, Font = new Font("Segoe UI", 9F) };
                    var effective = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9F) };
                    fields.Controls.Add(ModalField("Supplier Name *", supplierName), 0, 0); fields.Controls.Add(ModalField("Contact Email", email), 1, 0);
                    fields.Controls.Add(ModalField("Lead Time (Days)", lead), 0, 1); fields.Controls.Add(ModalField("Material *", material), 1, 1);
                    fields.Controls.Add(ModalField("Unit of Measure *", unit), 0, 2); fields.Controls.Add(ModalField("Unit Cost (PHP) *", cost), 1, 2);
                    fields.Controls.Add(ModalField("Effective Date *", effective), 0, 3);
                    material.SelectedValueChanged += delegate
                    {
                        var selected = material.SelectedItem as DataRowView;
                        if (selected == null) return;
                        var unitValue = Convert.ToString(selected["UnitOfMeasure"]);
                        unit.Text = string.IsNullOrWhiteSpace(unitValue) ? "Piece" : unitValue;
                        decimal current;
                        if (decimal.TryParse(Convert.ToString(selected["UnitCost"], System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out current)) cost.Value = Math.Min(cost.Maximum, Math.Max(cost.Minimum, current));
                    };
                    var note = new Label { Text = "The supplier will be linked to this material. The entered cost becomes its baseline estimate; received FIFO stock keeps each lot's actual purchase cost.", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true, Padding = new Padding(0, 5, 0, 0) };
                    fields.Controls.Add(note, 1, 3);
                    var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Navy, Padding = new Padding(20, 10, 20, 8) };
                    header.Controls.Add(new Label { Text = "Add Supplier & Baseline Cost", Dock = DockStyle.Top, Height = 29, ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
                    header.Controls.Add(new Label { Text = "Create the supplier record and update one material's purchasing baseline.", Dock = DockStyle.Bottom, Height = 17, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 8F) });
                    var cancel = ActionButton("Cancel", false); cancel.Size = new Size(92, 36); cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; cancel.Click += delegate { dialog.Close(); };
                    var save = ActionButton("Add Supplier", true); save.Size = new Size(132, 36); save.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                    var footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.White, Padding = new Padding(12) };
                    footer.Controls.Add(cancel); footer.Controls.Add(save); footer.Resize += delegate { save.Location = new Point(footer.ClientSize.Width - save.Width, 10); cancel.Location = new Point(save.Left - cancel.Width - 10, 10); };
                    save.Click += delegate
                    {
                        if (string.IsNullOrWhiteSpace(supplierName.Text) || material.SelectedValue == null || string.IsNullOrWhiteSpace(unit.Text) || cost.Value <= 0m) { 
                            MessageBox.Show(dialog, "Complete Supplier Name, Material, Unit of Measure, and a positive baseline unit cost.", "Required information", MessageBoxButtons.OK, MessageBoxIcon.Warning); 
                            return; 
                        }
                        try
                        {
                            var data = new Dictionary<string, object> { { "SupplierName", supplierName.Text.Trim() }, { "ContactEmail", email.Text.Trim() }, { "LeadTimeDays", (int)lead.Value }, { "MaterialId", Convert.ToInt32(material.SelectedValue) }, { "UnitOfMeasure", unit.Text.Trim() }, { "UnitCost", cost.Value }, { "LastUpdatedAt", effective.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) } };
                            var result = ApiPut<Dictionary<string, object>>(ApiPath(), new Dictionary<string, object> { { "adminUserId", AdminUserId }, { "id", 0 }, { "tab", "Supplier directory" }, { "fields", data } });
                            if (result != null && result.ContainsKey("supplierId")) savedSupplierId = Convert.ToInt32(result["supplierId"], System.Globalization.CultureInfo.InvariantCulture);
                            dialog.DialogResult = DialogResult.OK; dialog.Close();
                        }
                        catch (Exception exception) { MessageBox.Show(dialog, "Supplier and baseline cost could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    };
                    dialog.Controls.Add(fields); dialog.Controls.Add(header); dialog.Controls.Add(footer);
                    PrintCraftCrm.UI.SaaSThemeHelper.ConfigureBorderlessModal(dialog, cancel);
                    if (dialog.ShowDialog(this) == DialogResult.OK) LoadRows(savedSupplierId);
                }
            }
            catch (Exception exception) { MessageBox.Show(this, "The supplier form could not be opened. " + exception.Message, "Supplier error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void AddTierDialog()
        {
            var savedTierId = 0;
            using (var dialog = new Form { ClientSize = new Size(600, 440), MinimumSize = new Size(520, 400), MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true })
            {
                var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(22, 18, 22, 14), BackColor = Color.FromArgb(248, 250, 252) };
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                for (var i = 0; i < 4; i++) fields.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
                var name = new TextBox { Dock = DockStyle.Fill, MaxLength = 60, Font = new Font("Segoe UI", 9F) };
                var code = new TextBox { Dock = DockStyle.Fill, MaxLength = 20, Font = new Font("Segoe UI", 9F) };
                SetFieldPlaceholder(name, "TierName");
                SetFieldPlaceholder(code, "TierCode");
                var spend = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Minimum = 0, Maximum = 1000000000, ThousandsSeparator = true, Font = new Font("Segoe UI", 9F) };
                var discount = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Minimum = 0, Maximum = 100, Font = new Font("Segoe UI", 9F) };
                var multiplier = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Minimum = 0.01M, Maximum = 100, Value = 1, Font = new Font("Segoe UI", 9F) };
                var services = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; services.Items.AddRange(new object[] { "All services", "Digital print", "Large format", "Offset print", "Finishing" }); services.SelectedIndex = 0;
                fields.Controls.Add(ModalField("Tier Name *", name), 0, 0); fields.Controls.Add(ModalField("Tier Code", code), 1, 0);
                fields.Controls.Add(ModalField("Minimum Lifetime Spend (PHP) *", spend), 0, 1); fields.Controls.Add(ModalField("Discount Rate (%) *", discount), 1, 1);
                fields.Controls.Add(ModalField("Points Multiplier *", multiplier), 0, 2); fields.Controls.Add(ModalField("Eligible Services", services), 1, 2);
                var preview = new Label { Text = "TIER BENEFITS\r\n0% off + 1× loyalty points", Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 246, 255), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(8) };
                fields.Controls.Add(preview, 0, 3); fields.SetColumnSpan(preview, 2);
                EventHandler updatePreview = delegate { preview.Text = "TIER BENEFITS\r\n" + discount.Value.ToString("0.##") + "% off + " + multiplier.Value.ToString("0.##") + "× loyalty points"; };
                discount.ValueChanged += updatePreview; multiplier.ValueChanged += updatePreview;
                var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Navy, Padding = new Padding(20, 10, 20, 8) };
                 header.Controls.Add(new Label { Text = "Add Client Tier", Dock = DockStyle.Top, Height = 29, ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
                header.Controls.Add(new Label { Text = "Set spend qualification, discount, points, and eligible services.", Dock = DockStyle.Bottom, Height = 17, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 8F) });
                var cancel = ActionButton("Cancel", false); cancel.Size = new Size(92, 36); cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; cancel.Click += delegate { dialog.Close(); };
                var save = ActionButton("Add Tier", true); save.Size = new Size(108, 36); save.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                var footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.White, Padding = new Padding(12) };
                footer.Controls.Add(cancel); footer.Controls.Add(save); footer.Resize += delegate { save.Location = new Point(footer.ClientSize.Width - save.Width, 10); cancel.Location = new Point(save.Left - cancel.Width - 10, 10); };
                save.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(services.Text)) { MessageBox.Show(dialog, "Enter a tier name and eligible services.", "Required information", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    try
                    {
                        var data = new Dictionary<string, object> { { "TierName", name.Text.Trim() }, { "TierCode", code.Text.Trim() }, { "MinAnnualSpend", spend.Value }, { "DiscountRate", discount.Value }, { "PointsMultiplier", multiplier.Value }, { "EligibleServices", services.Text.Trim() }, { "IsActive", true } };
                        var result = ApiPut<Dictionary<string, object>>(ApiPath(), new Dictionary<string, object> { { "adminUserId", AdminUserId }, { "id", 0 }, { "tab", "Tier configuration" }, { "fields", data } });
                        if (result != null && result.ContainsKey("id")) savedTierId = Convert.ToInt32(result["id"], System.Globalization.CultureInfo.InvariantCulture);
                        dialog.DialogResult = DialogResult.OK; dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, "The client tier could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                dialog.Controls.Add(fields); dialog.Controls.Add(header); dialog.Controls.Add(footer);
                PrintCraftCrm.UI.SaaSThemeHelper.ConfigureBorderlessModal(dialog, cancel);
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadRows(savedTierId);
            }
        }

        private static Control ModalField(string label, Control input)
        {
            var field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(4), Margin = new Padding(4) };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F)); field.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            field.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 0);
            field.Controls.Add(input, 0, 1);
            return field;
        }

        private void ArchiveSelected()
        {
            var row = SelectedRow(); if (row == null) { MessageBox.Show(this, "Select a record first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show(this, "Archive or deactivate this record?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { ApiPost<Dictionary<string, object>>(ApiPath() + "/" + ReadId(row) + "?adminUserId=" + AdminUserId + "&tab=" + Q(activeTab), new { }); LoadRows(); }
            catch (Exception exception) { MessageBox.Show(this, "The record could not be archived. " + exception.Message, "Archive error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private int ReadId(DataRow row)
        {
            var keys = module == "suppliers" && activeTab != "Supplier directory" ? new[] { "MaterialId", "SupplierId" } : new[] { "ServiceId", "SupplierId", "TierId", "PromoId", "LoyaltyTierId", "BranchId" };
            foreach (var key in keys) if (row.Table.Columns.Contains(key) && row[key] != DBNull.Value) return Convert.ToInt32(row[key]); return 0;
        }

        private string[] FieldNames()
        {
            if (module == "services") return new[] { "ServiceName", "Category", "BasePrice", "MaterialCost", "UnitType", "IsActive" };
            if (module == "suppliers") return activeTab == "Supplier directory" ? new[] { "SupplierName", "ContactEmail", "LeadTimeDays", "Status" } : new[] { "SupplierName", "ContactEmail", "MaterialId", "UnitOfMeasure", "UnitCost", "LastUpdatedAt", "SupplierId" };
            if (module == "tiers") return new[] { "TierName", "TierCode", "MinAnnualSpend", "DiscountRate", "PointsMultiplier", "EligibleServices", "IsActive" };
            if (module == "promos") return new[] { "Description", "PromoCode", "DiscountType", "DiscountValue", "MinimumSpend", "UsageLimit", "StartDate", "ExpiryDate", "EligibleBranchId", "RetentionReason", "IsActive" };
            if (module == "loyalty") return new[] { "TierCode", "RequiredPoints", "DiscountPercent", "MinimumOrder", "StartDate", "ExpiryDate", "ValidityDays", "RetentionReason", "IsActive" };
            return new[] { "BranchCode", "BranchName", "Address", "City", "ManagerName", "ContactNumber", "OperatingHours", "Status" };
        }

        private static object FieldValue(string key, Control control)
        {
            var check = control as CheckBox; if (check != null) return key == "Status" ? (check.Checked ? "Active" : "Inactive") : (object)check.Checked;
            var date = control as DateTimePicker; if (date != null) return date.Value.ToString("yyyy-MM-dd");
            var combo = control as ComboBox;
            if (combo != null && (key == "SupplierId" || key == "MaterialId" || key == "EligibleBranchId")) return combo.SelectedValue == null || combo.SelectedValue == DBNull.Value || Convert.ToInt32(combo.SelectedValue) <= 0 ? (object)null : Convert.ToInt32(combo.SelectedValue);
            if (combo != null && key == "DiscountType") return combo.Text == "Fixed Amount" ? "Fixed PHP" : "Percent";
            var value = combo == null ? ((TextBox)control).Text.Trim() : combo.Text.Trim(); decimal number; int integer;
            if (key == "ValidityDays" && combo != null) value = value.Split(' ')[0];
            if (key == "EligibleBranchId" || key == "SupplierId" || key == "MaterialId" || key == "UsageLimit" || key == "LeadTimeDays" || key == "RequiredPoints" || key == "ValidityDays") return int.TryParse(value, out integer) ? (object)integer : null;
            if (key == "BasePrice" || key == "MaterialCost" || key == "UnitCost" || key == "MinAnnualSpend" || key == "DiscountRate" || key == "PointsMultiplier" || key == "DiscountValue" || key == "MinimumSpend" || key == "DiscountPercent" || key == "MinimumOrder") return decimal.TryParse(value, out number) ? (object)number : 0m;
            return value;
        }

        private static bool IsId(string name) { return name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) || name == "HistoryId"; }
        private static DateTime DateValue(object value) { DateTime date; return DateTime.TryParse(Convert.ToString(value), out date) ? date : DateTime.Today; }
    }

    public sealed class ServiceCatalogForm : AdminModuleForm { public ServiceCatalogForm(DataRow user, LoginForm login) : base(user, login, "Service Catalog", "services", new[] { "All services", "Active", "Archived" }) { } }
    public sealed class SuppliersCostsForm : AdminModuleForm { public SuppliersCostsForm(DataRow user, LoginForm login) : base(user, login, "Suppliers & Costs", "suppliers", new[] { "Material costs", "Supplier directory", "Cost history" }) { } }
    public sealed class ClientTiersForm : AdminModuleForm { public ClientTiersForm(DataRow user, LoginForm login) : base(user, login, "Client Tiers", "tiers", new[] { "Tier configuration", "Client assignments" }) { } }
    public sealed class PromosDiscountsForm : AdminModuleForm { public PromosDiscountsForm(DataRow user, LoginForm login) : base(user, login, "Promos & Discounts", "promos", new[] { "All promos", "Active", "Scheduled", "Expired" }) { } }
    public sealed class LoyaltyProgramForm : AdminModuleForm { public LoyaltyProgramForm(DataRow user, LoginForm login) : base(user, login, "Loyalty Program", "loyalty", new[] { "Rewards", "Client leaderboard" }) { } }
    public sealed class ManageBranchesForm : AdminModuleForm { public ManageBranchesForm(DataRow user, LoginForm login) : base(user, login, "Manage Branches", "branches", new[] { "All branches", "Active", "Archived" }) { } }
}
