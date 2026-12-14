using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace PrintCraftCrm.Forms.BranchManager
{
    public sealed class BranchManagerStockForm : BranchManagerPageForm
    {
        private readonly PrintCraftCrm.Data.FrontDeskRepository repository = new PrintCraftCrm.Data.FrontDeskRepository();
        private readonly List<Button> filterButtons = new List<Button>();
        private DataGridView grid;
        private DataGridView historyGrid;
        private TextBox search;
        private ComboBox category;
        private Label selectedMaterial;
        private BranchMaterialDto selection;
        private string tab = "All materials";

        public BranchManagerStockForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Material Stock")
        {
            BuildPage();
            LoadStock();
            StartAutoRefresh(LoadStock, "Branch stock could not be refreshed.");
        }

        protected override void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(Heading("Material Stock", "Track on-hand inventory, manage FIFO lots, and review stock movements."), 0, 0);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));

            var inventory = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Padding = new Padding(14), Margin = new Padding(0, 0, 12, 0) };
            inventory.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            inventory.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            inventory.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            inventory.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            inventory.Controls.Add(new Label { Text = "Branch inventory", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);

            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, WrapContents = false, Margin = Padding.Empty, Padding = Padding.Empty };
            tabs.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Border)) e.Graphics.DrawLine(pen, 0, tabs.Height - 1, tabs.Width, tabs.Height - 1);
            };
            foreach (var filter in new[] { "All materials", "Low stock", "Critical", "Archived" })
            {
                var name = filter;
                var button = CreateFilterButton(name, name == tab);
                button.Click += delegate { tab = name; UpdateFilterButtons(); LoadStock(); };
                filterButtons.Add(button);
                tabs.Controls.Add(button);
            }
            inventory.Controls.Add(tabs, 0, 1);

            var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.White, Margin = Padding.Empty };
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));
            search = SearchBox("Search material name or category...");
            search.Margin = new Padding(0, 2, 6, 2);
            search.TextChanged += delegate { LoadStock(); };
            category = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 2, 6, 2) };
            category.Items.Add("All Categories");
            category.Items.AddRange(new object[] { "Vinyl", "Fabric", "T-Shirt", "Banner", "Paper", "Ink" });
            category.SelectedIndex = 0;
            category.SelectedIndexChanged += delegate { LoadStock(); };
            var add = ActionButton("+ Add Material", true);
            add.Dock = DockStyle.Fill;
            add.Margin = new Padding(0, 1, 0, 1);
            add.Click += delegate { AddMaterial(); };
            toolbar.Controls.Add(search, 0, 0);
            toolbar.Controls.Add(category, 1, 0);
            toolbar.Controls.Add(add, 2, 0);
            inventory.Controls.Add(toolbar, 0, 2);

            grid = CreateGrid();
            grid.AutoGenerateColumns = false;
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MaterialId", Visible = false });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MaterialName", HeaderText = "MATERIAL", FillWeight = 110 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Category", HeaderText = "CATEGORY", FillWeight = 68 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "CurrentStock", HeaderText = "ON HAND", FillWeight = 58, DefaultCellStyle = new DataGridViewCellStyle { Format = "N3" } });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ReorderLevel", HeaderText = "REORDER", FillWeight = 58, DefaultCellStyle = new DataGridViewCellStyle { Format = "N3" } });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Unit", HeaderText = "UNIT", FillWeight = 48 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "StockStatus", HeaderText = "STATUS", FillWeight = 70 });
            grid.Columns.Add(new DataGridViewButtonColumn { Name = "ViewAction", HeaderText = "", Text = "View", UseColumnTextForButtonValue = true, FillWeight = 42 });
            grid.Columns.Add(new DataGridViewButtonColumn { Name = "ArchiveAction", HeaderText = "", FillWeight = 52 });
            grid.CellFormatting += FormatStockCell;
            grid.CellPainting += PaintStatusPill;
            grid.CellContentClick += StockActionClicked;
            grid.SelectionChanged += delegate { SelectMaterial(); };
            inventory.Controls.Add(grid, 0, 3);
            split.Controls.Add(Card(inventory, Padding.Empty), 0, 0);

            var side = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, BackColor = Color.White, Padding = new Padding(20), Margin = Padding.Empty };
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 16F));
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 16F));
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 16F));
            side.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            side.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            selectedMaterial = new Label { Text = "Select a material", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            side.Controls.Add(selectedMaterial, 0, 0);
            var batchIn = ActionButton("+ Batch Stock In", true);
            batchIn.Dock = DockStyle.Fill;
            batchIn.Margin = new Padding(0, 1, 0, 2);
            batchIn.Click += delegate { ShowBatchMovement(true); };
            var batchOut = ActionButton("Batch Stock Out", false);
            batchOut.BackColor = Navy;
            batchOut.ForeColor = Color.White;
            batchOut.FlatAppearance.BorderColor = Navy;
            batchOut.FlatAppearance.BorderSize = 0;
            batchOut.FlatAppearance.MouseOverBackColor = Blue;
            batchOut.Dock = DockStyle.Fill;
            batchOut.Margin = new Padding(0, 1, 0, 2);
            batchOut.Click += delegate { ShowBatchMovement(false); };
            side.Controls.Add(batchIn, 0, 2);
            side.Controls.Add(batchOut, 0, 4);
            side.Controls.Add(new Label { Text = "Stock movement history", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 11F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 6);
            historyGrid = CreateHistoryGrid();
            side.Controls.Add(historyGrid, 0, 7);
            split.Controls.Add(Card(side, Padding.Empty), 1, 0);
            layout.Controls.Add(split, 0, 1);
            PageHostPanel.Controls.Add(layout);
        }

        private static Button CreateFilterButton(string text, bool active)
        {
            var button = new Button { Text = text, Height = 36, Width = FilterTabWidth(text), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = active ? Navy : Muted, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Margin = new Padding(0, 0, 6, 0), Padding = Padding.Empty };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.White;
            button.Paint += delegate(object sender, PaintEventArgs e)
            {
                var tabButton = (Button)sender;
                using (var pen = new Pen(string.Equals(tabButton.Tag as string, "active", StringComparison.Ordinal) ? Navy : Border, string.Equals(tabButton.Tag as string, "active", StringComparison.Ordinal) ? 3F : 1F))
                    e.Graphics.DrawLine(pen, 0, tabButton.Height - 2, tabButton.Width, tabButton.Height - 2);
            };
            button.Tag = active ? "active" : string.Empty;
            return button;
        }

        private static int FilterTabWidth(string text)
        {
            using (var font = new Font("Segoe UI", 9.5F, FontStyle.Bold))
                return TextRenderer.MeasureText(text, font).Width + 18;
        }

        private void UpdateFilterButtons()
        {
            foreach (var button in filterButtons)
            {
                var active = string.Equals(button.Text, tab, StringComparison.Ordinal);
                button.BackColor = Color.White;
                button.ForeColor = active ? Navy : Muted;
                button.Tag = active ? "active" : string.Empty;
                button.Invalidate();
            }
        }

        private void LoadStock()
        {
            if (grid == null || search == null || category == null) return;
            try
            {
                var selectedId = selection == null ? 0 : selection.MaterialId;
                var categoryValue = Convert.ToString(category.SelectedItem, CultureInfo.InvariantCulture);
                var includeArchived = tab == "Archived";
                var categoryFilter = categoryValue == "All Categories" ? string.Empty : categoryValue ?? string.Empty;
                var source = repository.GetBranchManagerMaterials(ManagerBranchId(), SearchValue(search, "Search material name or category..."), categoryFilter, includeArchived);
                var rows = source.Rows.Cast<DataRow>().Select(row => new BranchMaterialDto
                {
                    MaterialId = Convert.ToInt32(row["MaterialId"], CultureInfo.InvariantCulture),
                    MaterialCode = Convert.ToString(row["MaterialCode"], CultureInfo.InvariantCulture),
                    MaterialName = Convert.ToString(row["MaterialName"], CultureInfo.InvariantCulture),
                    Category = Convert.ToString(row["Category"], CultureInfo.InvariantCulture),
                    Unit = Convert.ToString(row["Unit"], CultureInfo.InvariantCulture),
                    UnitOfMeasure = Convert.ToString(row["UnitOfMeasure"], CultureInfo.InvariantCulture),
                    CurrentStock = Convert.ToDecimal(row["CurrentStock"], CultureInfo.InvariantCulture),
                    QuantityOnHand = Convert.ToDecimal(row["QuantityOnHand"], CultureInfo.InvariantCulture),
                    ReorderLevel = Convert.ToDecimal(row["ReorderLevel"], CultureInfo.InvariantCulture),
                    UnitCost = Convert.ToDecimal(row["UnitCost"], CultureInfo.InvariantCulture),
                    IsArchived = Convert.ToBoolean(row["IsArchived"], CultureInfo.InvariantCulture),
                    StockStatus = Convert.ToString(row["StockStatus"], CultureInfo.InvariantCulture)
                }).ToList();
                var filtered = new List<BranchMaterialDto>();
                foreach (var row in rows)
                {
                    if (tab == "Archived" && !row.IsArchived) continue;
                    if (tab == "Low stock" && (row.IsArchived || row.CurrentStock > row.ReorderLevel)) continue;
                    if (tab == "Critical" && (row.IsArchived || row.CurrentStock > 0)) continue;
                    filtered.Add(row);
                }
                grid.DataSource = filtered;
                if (filtered.Count > 0)
                {
                    var target = filtered.FindIndex(row => row.MaterialId == selectedId);
                    var rowIndex = target < 0 ? 0 : target;
                    grid.CurrentCell = grid.Rows[rowIndex].Cells[1];
                    grid.Rows[rowIndex].Selected = true;
                    SelectMaterial();
                }
                else
                {
                    selection = null;
                    selectedMaterial.Text = "Select a material";
                }
                historyGrid.DataSource = repository.GetBranchManagerStockHistory(ManagerBranchId());
            }
            catch (Exception exception) { ShowPageError("Branch stock could not be loaded.", exception); }
        }

        private void SelectMaterial()
        {
            if (grid.CurrentRow == null) return;
            selection = grid.CurrentRow.DataBoundItem as BranchMaterialDto;
            if (selection != null)
                selectedMaterial.Text = selection.MaterialName + " · " + selection.StockStatus + " · " + selection.CurrentStock.ToString("N3") + " " + (selection.Unit ?? selection.UnitOfMeasure);
        }

        private void FormatStockCell(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = grid.Rows[e.RowIndex].DataBoundItem as BranchMaterialDto;
            if (row == null) return;
            if (grid.Columns[e.ColumnIndex].Name == "ArchiveAction")
            {
                e.Value = row.IsArchived ? "Restore" : "Archive";
                e.CellStyle.ForeColor = row.IsArchived ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
                e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
            }
        }

        private void PaintStatusPill(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != "StockStatus") return;
            var row = grid.Rows[e.RowIndex].DataBoundItem as BranchMaterialDto;
            if (row == null) return;
            e.PaintBackground(e.CellBounds, true);
            Color back;
            Color fore;
            if (row.StockStatus == "In Stock") { back = Color.FromArgb(220, 252, 231); fore = Color.FromArgb(21, 128, 61); }
            else if (row.StockStatus == "Low Stock") { back = Color.FromArgb(254, 243, 199); fore = Color.FromArgb(180, 83, 9); }
            else { back = Color.FromArgb(254, 226, 226); fore = Color.FromArgb(185, 28, 28); }
            var text = row.StockStatus ?? string.Empty;
            var textSize = TextRenderer.MeasureText(text, e.CellStyle.Font);
            var width = Math.Min(e.CellBounds.Width - 8, textSize.Width + 16);
            var pill = new Rectangle(e.CellBounds.Left + (e.CellBounds.Width - width) / 2, e.CellBounds.Top + (e.CellBounds.Height - 24) / 2, width, 24);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = RoundedPath(pill, 12))
            using (var brush = new SolidBrush(back)) e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, text, e.CellStyle.Font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.Handled = true;
        }

        private void StockActionClicked(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            selection = grid.Rows[e.RowIndex].DataBoundItem as BranchMaterialDto;
            if (selection == null) return;
            if (grid.Columns[e.ColumnIndex].Name == "ViewAction") ShowMaterialDetails();
            else if (grid.Columns[e.ColumnIndex].Name == "ArchiveAction") SetArchived(!selection.IsArchived);
        }

        private void SetArchived(bool archived)
        {
            if (selection == null) return;
            if (archived && MessageBox.Show(this, "Archive " + selection.MaterialName + "? It will be hidden from active inventory but retained in stock history.", "Archive material", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                ApiPost<BranchMutationDto>("api/branchmanager/stock/" + selection.MaterialId.ToString(CultureInfo.InvariantCulture) + "/archive", new { Archived = archived });
                selection = null;
                LoadStock();
            }
            catch (Exception exception) { ShowPageError("The material archive state could not be changed.", exception); }
        }

        private void ShowMaterialDetails()
        {
            if (selection == null) return;
            try
            {
                var material = selection;
                var batches = repository.GetBranchManagerMaterialBatches(ManagerBranchId(), material.MaterialId);
                var movements = repository.GetBranchManagerStockHistory(ManagerBranchId(), material.MaterialId);
                using (var dialog = new Form { Text = "Material Details & Active FIFO Batches", ClientSize = new Size(740, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = true })
                {
                    var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(12), BackColor = Color.White, Margin = Padding.Empty };
                    content.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
                    content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                    content.Controls.Add(BuildMaterialSummary(material), 0, 0);
                    var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 8, 0, 0) };
                    var batchTab = new TabPage("Active FIFO Lots");
                    var batchGrid = CreateGrid();
                    batchGrid.AutoGenerateColumns = false;
                    batchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BatchCode", HeaderText = "BATCH / LOT #", FillWeight = 92 });
                    batchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "SupplierReference", HeaderText = "SUPPLIER", FillWeight = 90 });
                    batchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ReceivedDate", HeaderText = "RECEIVED DATE", FillWeight = 86, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd MMM yyyy" } });
                    batchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ExpiryDate", HeaderText = "EXPIRY DATE", FillWeight = 82, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd MMM yyyy" } });
                    batchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "RemainingQty", HeaderText = "REMAINING QTY", FillWeight = 80, DefaultCellStyle = new DataGridViewCellStyle { Format = "N3" } });
                    batchGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "UnitCost", HeaderText = "UNIT COST PHP", FillWeight = 78, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } });
                    batchGrid.DataSource = batches;
                    batchTab.Controls.Add(batchGrid);
                    var movementTab = new TabPage("Stock movement history");
                    var movementGrid = CreateHistoryGrid();
                    movementGrid.DataSource = movements;
                    movementTab.Controls.Add(movementGrid);
                    tabs.TabPages.Add(batchTab);
                    tabs.TabPages.Add(movementTab);
                    content.Controls.Add(tabs, 0, 1);
                    var close = ActionButton("Close", false);
                    close.Width = 100;
                    close.Click += delegate { dialog.Close(); };
                    dialog.Controls.Add(content);
                    dialog.Controls.Add(close);
                    PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Material Details & FIFO Batches", "Material profile, open lot balances, and stock movement audit.");
                    dialog.ShowDialog(this);
                }

            }
            catch (Exception exception) { ShowPageError("Material details could not be loaded.", exception); }
        }

        private int ManagerBranchId()
        {
            if (User.Table == null || !User.Table.Columns.Contains("BranchId") || User.IsNull("BranchId"))
                throw new InvalidOperationException("The signed-in Branch Manager is not assigned to a branch.");
            return Convert.ToInt32(User["BranchId"], CultureInfo.InvariantCulture);
        }

        private static Control BuildMaterialSummary(BranchMaterialDto material)
        {
            var summary = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, BackColor = Color.FromArgb(248, 250, 252), CellBorderStyle = TableLayoutPanelCellBorderStyle.Single, Margin = Padding.Empty, Padding = new Padding(8) };
            for (var i = 0; i < 4; i++) summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            summary.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            summary.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            summary.Controls.Add(DetailValue("MATERIAL NAME", material.MaterialName), 0, 0);
            summary.Controls.Add(DetailValue("SKU", material.MaterialCode), 1, 0);
            summary.Controls.Add(DetailValue("CATEGORY", material.Category), 2, 0);
            summary.Controls.Add(DetailValue("UNIT", material.Unit ?? material.UnitOfMeasure), 3, 0);
            summary.Controls.Add(DetailValue("ON-HAND QTY", material.CurrentStock.ToString("N3", CultureInfo.InvariantCulture)), 0, 1);
            summary.Controls.Add(DetailValue("REORDER LEVEL", material.ReorderLevel.ToString("N3", CultureInfo.InvariantCulture)), 1, 1);
            summary.Controls.Add(DetailStatus(material.StockStatus), 2, 1);
            summary.Controls.Add(DetailValue("ACTIVE LOTS", "FIFO · Oldest received first"), 3, 1);
            return summary;
        }

        private static Control DetailStatus(string status)
        {
            var field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = Padding.Empty, Padding = new Padding(6, 2, 4, 2) };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 17F));
            field.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            field.Controls.Add(new Label { Text = "STATUS", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            var pill = new Label { Text = status ?? string.Empty, AutoSize = false, Size = new Size(108, 22), Anchor = AnchorStyles.Left, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            pill.BackColor = status == "In Stock" ? Color.FromArgb(220, 252, 231) : status == "Low Stock" ? Color.FromArgb(254, 243, 199) : Color.FromArgb(254, 226, 226);
            pill.ForeColor = status == "In Stock" ? Color.FromArgb(21, 128, 61) : status == "Low Stock" ? Color.FromArgb(180, 83, 9) : Color.FromArgb(185, 28, 28);
            field.Controls.Add(pill, 0, 1);
            return field;
        }

        private static Control DetailValue(string title, string value)
        {
            var field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = Padding.Empty, Padding = new Padding(6, 2, 4, 2) };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 17F));
            field.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            field.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 0);
            field.Controls.Add(new Label { Text = value ?? string.Empty, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 1);
            return field;
        }

        private static DataGridView CreateHistoryGrid()
        {
            var history = CreateGrid();
            history.AutoGenerateColumns = false;
            history.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            history.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "LogId", HeaderText = "LOG #", FillWeight = 15, MinimumWidth = 45 });
            history.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Username", HeaderText = "USERNAME", FillWeight = 22, MinimumWidth = 65 });
            history.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Details", HeaderText = "MOVEMENT / DETAILS", FillWeight = 41, MinimumWidth = 90 });
            history.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "CreatedAt", HeaderText = "TIMESTAMP", FillWeight = 22, MinimumWidth = 72, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd MMM HH:mm" } });
            return history;
        }

        private void ShowBatchMovement(bool stockIn)
        {
            try
            {
                var materials = ApiGet<List<BranchMaterialDto>>("api/branchmanager/stock?includeArchived=false") ?? new List<BranchMaterialDto>();
                var batches = stockIn ? new List<BranchMaterialBatchDto>() : ApiGet<List<BranchMaterialBatchDto>>("api/branchmanager/stock/batches") ?? new List<BranchMaterialBatchDto>();
                var suppliers = stockIn ? ApiGet<List<BranchSupplierDto>>("api/branchmanager/stock/suppliers") ?? new List<BranchSupplierDto>() : new List<BranchSupplierDto>();
                if (materials.Count == 0)
                {
                    MessageBox.Show(this, "Add an active material before recording a batch movement.", "Material stock", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                using (var dialog = new Form { Text = stockIn ? "Batch Stock In" : "Batch Stock Out", ClientSize = new Size(740, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = true })
                {
                    var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12), BackColor = Color.White, Margin = Padding.Empty };
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94F));
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
                    layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
                    var supplier = BuildSupplierSelector(suppliers);
                    var reference = CreateInput("e.g., DR-2026-0142");
                    var notes = CreateMultilineInput("Optional delivery or batch notes...");
                    var reason = BuildReasonSelector();
                    var referenceField = CreateField("BATCH REFERENCE / INVOICE #", reference);
                    var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.FromArgb(248, 250, 252), CellBorderStyle = TableLayoutPanelCellBorderStyle.Single, Padding = new Padding(7), Margin = Padding.Empty };
                    if (stockIn)
                    {
                        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
                        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31F));
                        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39F));
                        header.Controls.Add(CreateField("SUPPLIER", supplier), 0, 0);
                        header.Controls.Add(referenceField, 1, 0);
                        header.Controls.Add(CreateField("NOTES (OPTIONAL)", notes), 2, 0);
                    }
                    else
                    {
                        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
                        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29F));
                        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43F));
                        header.Controls.Add(CreateField("REASON", reason), 0, 0);
                        header.Controls.Add(referenceField, 1, 0);
                        header.Controls.Add(CreateField("NOTES (OPTIONAL)", notes), 2, 0);
                    }
                    layout.Controls.Add(header, 0, 0);

                    var headers = CreateLineHeaders(stockIn);
                    layout.Controls.Add(headers, 0, 1);
                    var rowContainer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                    layout.Controls.Add(rowContainer, 0, 2);
                    var lines = new List<MovementLine>();
                    var lotSequence = 0;
                    var summary = new Label { TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true };
                    var addLine = ActionButton("+ Add Line", false);
                    addLine.Width = 112;
                    addLine.Height = 34;
                    var footerContent = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
                    footerContent.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122F));
                    footerContent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                    footerContent.Controls.Add(addLine, 0, 0);
                    footerContent.Controls.Add(summary, 1, 0);
                    layout.Controls.Add(footerContent, 0, 3);

                    Action updateSummary = delegate
                    {
                        var total = lines.Sum(line => line.Quantity.Value);
                        var cost = lines.Where(line => line.UnitCost != null).Sum(line => line.Quantity.Value * line.UnitCost.Value);
                        summary.Text = stockIn
                            ? "Total Items: " + lines.Count.ToString(CultureInfo.InvariantCulture) + "    ·    Total Batch Cost: PHP " + cost.ToString("N2", CultureInfo.InvariantCulture)
                            : "Total Items: " + lines.Count.ToString(CultureInfo.InvariantCulture) + "    ·    Total Quantity: " + total.ToString("N3", CultureInfo.InvariantCulture);
                        foreach (var line in lines) if (!stockIn) UpdateFifoPreview(line, batches);
                    };
                    Action updateWidths = delegate
                    {
                        var width = Math.Max(0, rowContainer.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
                        foreach (var line in lines) line.Row.Width = width;
                    };
                    rowContainer.Resize += delegate { updateWidths(); };
                    Action addMovementLine = delegate
                    {
                        var material = stockIn && selection != null ? materials.Find(item => item.MaterialId == selection.MaterialId) : null;
                        if (material == null) material = FindAvailableMaterial(materials, lines, stockIn);
                        if (material == null)
                        {
                            MessageBox.Show(dialog, stockIn ? "No active materials are available." : "Each active material can be added once to a stock-out batch.", "Batch movement", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                        var lineNumber = stockIn ? ++lotSequence : lines.Count + 1;
                        var line = CreateMovementLine(materials, material, stockIn, lineNumber, rowContainer, lines, batches, updateSummary, updateWidths);
                        lines.Add(line);
                        rowContainer.Controls.Add(line.Row);
                        updateWidths();
                        updateSummary();
                    };
                    addLine.Click += delegate { addMovementLine(); };

                    var save = ActionButton(stockIn ? "Receive Batch Stock" : "Record Batch Stock Out", true);
                    save.Width = 188;
                    save.Click += delegate
                    {
                        var requests = new List<StockBatchLineRequest>();
                        var usedMaterialIds = new HashSet<int>();
                        foreach (var line in lines)
                        {
                            var material = line.Material.SelectedItem as BranchMaterialDto;
                            if (material == null || line.Quantity.Value <= 0)
                            {
                                MessageBox.Show(dialog, "Select a material and enter a positive quantity on every line.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                            if (!stockIn && !usedMaterialIds.Add(material.MaterialId))
                            {
                                MessageBox.Show(dialog, "Use one stock-out line per material so the FIFO preview stays accurate.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                            var requestLine = new StockBatchLineRequest { MaterialId = material.MaterialId, Quantity = line.Quantity.Value };
                            if (stockIn)
                            {
                                if (line.UnitCost.Value < 0 || string.IsNullOrWhiteSpace(line.BatchCode.Text))
                                {
                                    MessageBox.Show(dialog, "Enter a non-negative unit cost and a batch / lot code on every stock-in line.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    return;
                                }
                                requestLine.UnitCost = line.UnitCost.Value;
                                requestLine.BatchCode = line.BatchCode.Text.Trim();
                                requestLine.ExpiryDate = line.Expiry.Checked ? (DateTime?)line.Expiry.Value.Date : null;
                            }
                            else
                            {
                                var available = batches.Where(batch => batch.MaterialId == material.MaterialId).Sum(batch => batch.RemainingQty);
                                if (available < line.Quantity.Value)
                                {
                                    MessageBox.Show(dialog, "Insufficient active FIFO stock for " + material.MaterialName + ". Available: " + available.ToString("N3", CultureInfo.InvariantCulture) + ".", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    return;
                                }
                            }
                            requests.Add(requestLine);
                        }
                        if (requests.Count == 0)
                        {
                            MessageBox.Show(dialog, "Add at least one complete material line.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        var selectedSupplier = supplier.SelectedItem as BranchSupplierDto;
                        var supplierId = stockIn && selectedSupplier != null && selectedSupplier.SupplierId > 0 ? (int?)selectedSupplier.SupplierId : null;
                        var reasonValue = stockIn ? string.Empty : Convert.ToString(reason.SelectedItem, CultureInfo.InvariantCulture);
                        if (!stockIn && (string.IsNullOrWhiteSpace(reasonValue) || reasonValue == "Select reason..."))
                        {
                            MessageBox.Show(dialog, "Choose a reason for this stock-out batch.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        try
                        {
                            ApiPost<BranchMutationDto>("api/branchmanager/stock/" + (stockIn ? "batch-in" : "batch-out"), new
                            {
                                SupplierId = supplierId,
                                Reference = string.IsNullOrWhiteSpace(reference.Text) ? null : reference.Text.Trim(),
                                Reason = reasonValue,
                                Notes = string.IsNullOrWhiteSpace(notes.Text) ? null : notes.Text.Trim(),
                                Lines = requests
                            });
                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                        catch (Exception exception) { MessageBox.Show(dialog, exception.Message, "Stock movement error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    };
                    var cancel = ActionButton("Cancel", false);
                    cancel.Width = 90;
                    cancel.Click += delegate { dialog.DialogResult = DialogResult.Cancel; dialog.Close(); };
                    dialog.Controls.Add(layout);
                    dialog.Controls.Add(save);
                    dialog.Controls.Add(cancel);
                    PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog,
                        stockIn ? "Batch Stock In" : "Batch Stock Out",
                        stockIn ? "Receive multiple tracked material lots in one transaction." : "Review exact FIFO lots before recording stock usage or loss.");
                    addMovementLine();
                    if (dialog.ShowDialog(this) == DialogResult.OK) LoadStock();
                }
            }
            catch (Exception exception) { ShowPageError("The batch movement dialog could not be opened.", exception); }
        }

        private static Control CreateLineHeaders(bool stockIn)
        {
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = stockIn ? 6 : 4, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            if (stockIn)
            {
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 10F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 5F));
                AddLineHeader(header, "MATERIAL", 0); AddLineHeader(header, "QUANTITY", 1); AddLineHeader(header, "UNIT COST (PHP)", 2); AddLineHeader(header, "BATCH / LOT CODE", 3); AddLineHeader(header, "EXPIRY DATE", 4); AddLineHeader(header, "", 5);
            }
            else
            {
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
                header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 5F));
                AddLineHeader(header, "MATERIAL", 0); AddLineHeader(header, "QUANTITY", 1); AddLineHeader(header, "FIFO DEDUCTION PREVIEW", 2); AddLineHeader(header, "", 3);
            }
            return header;
        }

        private static void AddLineHeader(TableLayoutPanel header, string title, int column)
        {
            header.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(4, 0, 2, 0) }, column, 0);
        }

        private static MovementLine CreateMovementLine(List<BranchMaterialDto> materials, BranchMaterialDto initialMaterial, bool stockIn, int rowNumber, FlowLayoutPanel rowContainer, List<MovementLine> lines, List<BranchMaterialBatchDto> batches, Action updateSummary, Action updateWidths)
        {
            var line = new MovementLine();
            var row = new TableLayoutPanel { Height = 42, ColumnCount = stockIn ? 6 : 4, RowCount = 1, BackColor = Color.FromArgb(248, 250, 252), Margin = new Padding(0, 0, 0, 4), Padding = new Padding(2) };
            line.Row = row;
            line.Material = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8F), Margin = new Padding(2) };
            line.Material.DataSource = materials.ToList();
            line.Material.DisplayMember = "MaterialName";
            line.Material.ValueMember = "MaterialId";
            line.Material.SelectedItem = initialMaterial;
            line.Quantity = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 3, Minimum = 0.001M, Maximum = 1000000000M, Value = 1M, Increment = 0.1M, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(2) };
            line.Remove = new Button { Text = "×", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Color.FromArgb(185, 28, 28), Font = new Font("Segoe UI", 11F, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(2), UseMnemonic = false, AccessibleName = "Remove line" };
            line.Remove.FlatAppearance.BorderColor = Border;
            line.Remove.FlatAppearance.BorderSize = 1;
            line.Remove.Click += delegate
            {
                lines.Remove(line);
                rowContainer.Controls.Remove(row);
                row.Dispose();
                updateWidths();
                updateSummary();
            };
            if (stockIn)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 10F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 5F));
                line.UnitCost = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Minimum = 0M, Maximum = 1000000000M, Value = 0M, ThousandsSeparator = true, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(2) };
                line.BatchCode = new TextBox { Dock = DockStyle.Fill, Text = "LOT-" + DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-" + rowNumber.ToString("00", CultureInfo.InvariantCulture), MaxLength = 100, Font = new Font("Segoe UI", 8F), Margin = new Padding(2), BorderStyle = BorderStyle.FixedSingle };
                var expiryPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
                expiryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F)); expiryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
                line.Expiry = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", ShowCheckBox = true, Checked = false, Font = new Font("Segoe UI", 7.5F), Margin = new Padding(1, 2, 2, 2) };
                line.ExpiryPreset = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 7.5F), Margin = new Padding(1, 2, 1, 2) };
                line.ExpiryPreset.Items.AddRange(new object[] { "No Expiry", "Choose Date", "+30 Days", "+6 Months", "+1 Year" });
                if (line.ExpiryPreset.Items.Count > 0) line.ExpiryPreset.SelectedIndex = 0;
                line.ExpiryPreset.SelectedIndexChanged += delegate
                {
                    var preset = Convert.ToString(line.ExpiryPreset.SelectedItem, CultureInfo.InvariantCulture);
                    if (preset == "No Expiry") line.Expiry.Checked = false;
                    else if (preset == "Choose Date") line.Expiry.Checked = true;
                    else
                    {
                        var date = DateTime.Today;
                        if (preset == "+30 Days") date = date.AddDays(30);
                        else if (preset == "+6 Months") date = date.AddMonths(6);
                        else if (preset == "+1 Year") date = date.AddYears(1);
                        line.Expiry.Value = date;
                        line.Expiry.Checked = true;
                    }
                };
                line.Expiry.ValueChanged += delegate { if (line.Expiry.Checked && line.ExpiryPreset.SelectedIndex != 1) line.ExpiryPreset.SelectedIndex = 1; };
                expiryPanel.Controls.Add(line.Expiry, 0, 0); expiryPanel.Controls.Add(line.ExpiryPreset, 1, 0);
                row.Controls.Add(line.Material, 0, 0); row.Controls.Add(line.Quantity, 1, 0); row.Controls.Add(line.UnitCost, 2, 0); row.Controls.Add(line.BatchCode, 3, 0); row.Controls.Add(expiryPanel, 4, 0); row.Controls.Add(line.Remove, 5, 0);
                line.Quantity.ValueChanged += delegate { updateSummary(); };
                line.UnitCost.ValueChanged += delegate { updateSummary(); };
            }
            else
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 5F));
                line.FifoPreview = new Label { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(4, 0, 4, 0) };
                row.Controls.Add(line.Material, 0, 0); row.Controls.Add(line.Quantity, 1, 0); row.Controls.Add(line.FifoPreview, 2, 0); row.Controls.Add(line.Remove, 3, 0);
                line.Quantity.ValueChanged += delegate { UpdateFifoPreview(line, batches); updateSummary(); };
                line.Material.SelectedIndexChanged += delegate { UpdateFifoPreview(line, batches); updateSummary(); };
                UpdateFifoPreview(line, batches);
            }
            return line;
        }

        private static void UpdateFifoPreview(MovementLine line, List<BranchMaterialBatchDto> batches)
        {
            if (line.FifoPreview == null) return;
            var material = line.Material.SelectedItem as BranchMaterialDto;
            if (material == null) return;
            var remaining = line.Quantity.Value;
            var available = 0M;
            var parts = new List<string>();
            foreach (var batch in batches.Where(item => item.MaterialId == material.MaterialId))
            {
                available += batch.RemainingQty;
                if (remaining <= 0) continue;
                var use = Math.Min(remaining, batch.RemainingQty);
                if (use <= 0) continue;
                var batchName = string.IsNullOrWhiteSpace(batch.BatchCode) ? "Batch #" + batch.BatchId.ToString(CultureInfo.InvariantCulture) : batch.BatchCode;
                parts.Add(batchName + " (" + use.ToString("N3", CultureInfo.InvariantCulture) + ")");
                remaining -= use;
            }
            if (available < line.Quantity.Value)
            {
                line.FifoPreview.Text = "Insufficient FIFO stock · available " + available.ToString("N3", CultureInfo.InvariantCulture);
                line.FifoPreview.ForeColor = Color.FromArgb(185, 28, 28);
            }
            else
            {
                line.FifoPreview.Text = string.Join(" -> ", parts);
                line.FifoPreview.ForeColor = Color.FromArgb(51, 65, 85);
            }
        }

        private static BranchMaterialDto FindAvailableMaterial(List<BranchMaterialDto> materials, List<MovementLine> lines, bool stockIn)
        {
            if (stockIn) return materials.Count == 0 ? null : materials[0];
            foreach (var material in materials)
                if (!lines.Any(line => line.Material.SelectedItem is BranchMaterialDto selected && selected.MaterialId == material.MaterialId)) return material;
            return null;
        }

        private static Panel CreateField(string title, Control input)
        {
            var field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(4, 1, 4, 1), Padding = Padding.Empty };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            field.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            field.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 0);
            input.Dock = DockStyle.Fill;
            field.Controls.Add(input, 0, 1);
            return new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = Padding.Empty, Padding = Padding.Empty, Controls = { field } };
        }

        private static ComboBox BuildSupplierSelector(List<BranchSupplierDto> suppliers)
        {
            var choices = new List<BranchSupplierDto> { new BranchSupplierDto { SupplierId = 0, SupplierName = "Select supplier..." } };
            if (suppliers != null) choices.AddRange(suppliers);
            var supplier = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), DataSource = choices, DisplayMember = "SupplierName", ValueMember = "SupplierId", Margin = new Padding(1) };
            if (supplier.Items.Count > 0) supplier.SelectedIndex = 0;
            return supplier;
        }

        private static ComboBox BuildReasonSelector()
        {
            var reason = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(1) };
            reason.Items.AddRange(new object[] { "Select reason...", "Damaged / Spoiled", "Internal Sample", "Manual Adjustment" });
            if (reason.Items.Count > 0) reason.SelectedIndex = 0;
            return reason;
        }

        private static TextBox CreateMultilineInput(string placeholder)
        {
            var input = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 450, Multiline = true, Margin = new Padding(1) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(input, placeholder);
            return input;
        }

        private void AddMaterial()
        {
            try
            {
                var suppliers = ApiGet<List<BranchSupplierDto>>("api/branchmanager/stock/suppliers") ?? new List<BranchSupplierDto>();
                using (var dialog = new Form { Text = "Add Branch Material", ClientSize = new Size(760, 500), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false })
                {
                    var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(16), BackColor = Color.FromArgb(248, 250, 252), Margin = Padding.Empty };
                    body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                    body.RowStyles.Add(new RowStyle(SizeType.Percent, 25F)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 25F)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 25F)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
                    var code = CreateInput("Enter material code...");
                    var name = CreateInput("Enter material name...");
                    var materialCategory = CreateInput("Enter or select a category...");
                    var unit = CreateInput("Enter unit of measure...");
                    code.MaxLength = 50;
                    name.MaxLength = 120;
                    materialCategory.MaxLength = 80;
                    unit.MaxLength = 20;
                    var opening = CreateNumberInput(3);
                    var reorder = CreateNumberInput(3);
                    var cost = CreateNumberInput(2);
                    var supplier = BuildSupplierSelector(suppliers);
                    body.Controls.Add(CreateField("MATERIAL CODE", code), 0, 0); body.Controls.Add(CreateField("MATERIAL NAME", name), 1, 0);
                    body.Controls.Add(CreateField("CATEGORY", materialCategory), 0, 1); body.Controls.Add(CreateField("UNIT OF MEASURE", unit), 1, 1);
                    body.Controls.Add(CreateField("OPENING STOCK", opening), 0, 2); body.Controls.Add(CreateField("REORDER LEVEL", reorder), 1, 2);
                    body.Controls.Add(CreateField("UNIT COST (PHP)", cost), 0, 3); body.Controls.Add(CreateField("SUPPLIER", supplier), 1, 3);
                    var save = ActionButton("Add Material", true); save.Width = 140;
                    save.Click += delegate
                    {
                        if (string.IsNullOrWhiteSpace(code.Text) || string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(materialCategory.Text) || string.IsNullOrWhiteSpace(unit.Text))
                        {
                            MessageBox.Show(dialog, "Complete material code, name, category, and unit.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        var selectedSupplier = supplier.SelectedItem as BranchSupplierDto;
                        try
                        {
                            ApiPost<BranchMutationDto>("api/branchmanager/stock", new
                            {
                                MaterialCode = code.Text.Trim(), MaterialName = name.Text.Trim(), Category = materialCategory.Text.Trim(), Unit = unit.Text.Trim(),
                                OpeningQuantity = opening.Value, ReorderLevel = reorder.Value, UnitCost = cost.Value,
                                SupplierId = selectedSupplier == null || selectedSupplier.SupplierId == 0 ? (int?)null : selectedSupplier.SupplierId
                            });
                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                        catch (Exception exception) { MessageBox.Show(dialog, "The material could not be added. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    };
                    var cancel = ActionButton("Cancel", false); cancel.Width = 90; cancel.Click += delegate { dialog.DialogResult = DialogResult.Cancel; dialog.Close(); };
                    dialog.Controls.Add(body); dialog.Controls.Add(save); dialog.Controls.Add(cancel);
                    PrintCraftCrm.UI.SaaSThemeHelper.FrontDeskTheme.ApplyModalShell(dialog, "Add Branch Material", "Create an inventory record and optional opening FIFO lot.");
                    if (dialog.ShowDialog(this) == DialogResult.OK) LoadStock();
                }
            }
            catch (Exception exception) { ShowPageError("The material form could not be opened.", exception); }
        }

        private static NumericUpDown CreateNumberInput(int decimals)
        {
            return new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = decimals, Minimum = 0M, Maximum = 100000000M, Font = new Font("Segoe UI", 9F), ThousandsSeparator = true, Margin = new Padding(1) };
        }

        private static TextBox CreateInput(string placeholder)
        {
            var input = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 150, Margin = new Padding(1) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(input, placeholder);
            return input;
        }

        private static GraphicsPath RoundedPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            var diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private sealed class MovementLine
        {
            public TableLayoutPanel Row { get; set; }
            public ComboBox Material { get; set; }
            public NumericUpDown Quantity { get; set; }
            public NumericUpDown UnitCost { get; set; }
            public TextBox BatchCode { get; set; }
            public DateTimePicker Expiry { get; set; }
            public ComboBox ExpiryPreset { get; set; }
            public Label FifoPreview { get; set; }
            public Button Remove { get; set; }
        }
    }
}