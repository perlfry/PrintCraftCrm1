using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public sealed class SuperAdminCredentialsForm : SuperAdminPageForm
    {
        private readonly List<SuperAdminCredentialDto> credentials = new List<SuperAdminCredentialDto>();
        private readonly List<SuperAdminBranchDto> branches = new List<SuperAdminBranchDto>();
        private readonly FrontDeskRepository repository = new FrontDeskRepository();
        private DataGridView grid;
        private TextBox search;
        private ComboBox roleFilter;
        private TextBox firstName;
        private TextBox middleName;
        private TextBox lastName;
        private TextBox email;
        private ComboBox role;
        private ComboBox branch;
        private Label accountCaption;
        private StatusPillLabel activeBadge;
        private Button toggleButton;
        private SuperAdminCredentialDto selected;

        public SuperAdminCredentialsForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Manage Administrative Credentials")
        {
            BuildPage();
            LoadData();
        }

        private void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            header.Controls.Add(PageHeading("Administrative Credentials", "Manage administrator and branch manager access across PrintCraft."));
            var add = ActionButton("+ Add User", true); add.Width = 132; add.Location = new Point(0, 8); add.Anchor = AnchorStyles.Top | AnchorStyles.Right; add.Click += delegate { try { ShowCreateDialog(); } catch (Exception exception) { ShowPageError("The Create User dialog could not be opened.", exception); } };
            header.Controls.Add(add); add.BringToFront(); header.Resize += delegate { add.Left = header.ClientSize.Width - add.Width; };
            layout.Controls.Add(header, 0, 0);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            split.Controls.Add(BuildAccountsCard(), 0, 0); split.Controls.Add(BuildEditCard(), 1, 0);
            layout.Controls.Add(split, 0, 1); PageHost.Controls.Add(layout);
        }

        private Control BuildAccountsCard()
        {
            var card = Surface(); card.Padding = new Padding(16); card.Margin = new Padding(0, 0, 10, 0);
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            heading.Controls.Add(new Label { Text = "Admin & manager accounts", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = "Select an account to manage access and branch scope.", AutoSize = true, Location = new Point(0, 25), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) });
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 4, 0, 6) };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            search = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 2, 8, 2) }; SetPlaceholder(search, "Search by name, username, or email...");
            roleFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 2, 0, 2) }; roleFilter.Items.AddRange(new object[] { "All roles", "Admin", "Branch Manager" }); roleFilter.SelectedIndex = 0;
            filters.Controls.Add(search, 0, 0); filters.Controls.Add(roleFilter, 1, 0);
            grid = CreateGrid(); grid.AutoGenerateColumns = true; grid.RowTemplate.Height = 46; ConfigureGovernanceGrid(grid, "Status"); grid.CellClick += delegate { SelectFromGrid(); };
            content.Controls.Add(heading, 0, 0); content.Controls.Add(filters, 0, 1); content.Controls.Add(grid, 0, 2); card.Controls.Add(content);
            search.TextChanged += delegate { ApplyFilter(); }; roleFilter.SelectedIndexChanged += delegate { ApplyFilter(); };
            return card;
        }

        private Control BuildEditCard()
        {
            var card = Surface(); card.Padding = new Padding(16); card.Margin = new Padding(10, 0, 0, 0);
            var body = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Padding = new Padding(0, 0, 8, 0), Margin = Padding.Empty };
            var title = new Label { Text = "Edit account", AutoSize = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), Margin = new Padding(0, 0, 0, 3) };
            accountCaption = new Label { Text = "Select an account", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 8) };
            activeBadge = Badge("No account", "Neutral");
            body.Controls.Add(title); body.Controls.Add(accountCaption); body.Controls.Add(activeBadge);
            firstName = AddEditorInput(body, "First Name *", "e.g., Juan");
            middleName = AddEditorInput(body, "Middle Name", "e.g., Santos (optional)");
            lastName = AddEditorInput(body, "Last Name *", "e.g., Dela Cruz");
            email = AddEditorInput(body, "Work email *", "e.g., east.manager@printcraft.ph");
            AddEditorLabel(body, "Role *"); role = AddEditorCombo(body, "Admin", "Branch Manager");
            AddEditorLabel(body, "Branch scope *"); branch = new ComboBox { Width = 310, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 0, 10) }; body.Controls.Add(branch);
            var save = ActionButton("Save Changes", true); save.Width = 310; save.Margin = new Padding(0, 0, 0, 8); save.Click += delegate { SaveSelected(); }; body.Controls.Add(save);
            var resetPassword = ActionButton("Reset Password", false); resetPassword.Width = 310; resetPassword.Margin = new Padding(0, 0, 0, 8); resetPassword.Click += delegate { ResetPassword(); }; body.Controls.Add(resetPassword);
            toggleButton = ActionButton("Suspend Account", false); toggleButton.Width = 310; toggleButton.Margin = new Padding(0, 0, 0, 8); toggleButton.Click += delegate { ToggleAccount(); }; body.Controls.Add(toggleButton);
            var delete = ActionButton("Delete Account", false); delete.Width = 310; delete.BackColor = Color.FromArgb(254, 226, 226); delete.ForeColor = Color.FromArgb(185, 28, 28); delete.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202); delete.FlatAppearance.MouseOverBackColor = Color.FromArgb(254, 202, 202); delete.Margin = new Padding(0, 0, 0, 8); delete.Click += delegate { DeleteAccount(); }; body.Controls.Add(delete);
            card.Controls.Add(body);
            role.SelectedIndexChanged += delegate { UpdateBranchAvailability(); };
            return card;
        }

        private void LoadData()
        {
            try
            {
                credentials.Clear(); credentials.AddRange(repository.GetSuperAdminCredentials().Rows.Cast<DataRow>().Select(row => new SuperAdminCredentialDto { UserId = Convert.ToInt32(row["UserId"]), Username = Convert.ToString(row["Username"]), FullName = Convert.ToString(row["FullName"]), FirstName = row.IsNull("FirstName") ? null : Convert.ToString(row["FirstName"]), MiddleName = row.IsNull("MiddleName") ? null : Convert.ToString(row["MiddleName"]), LastName = row.IsNull("LastName") ? null : Convert.ToString(row["LastName"]), EmailAddress = row.IsNull("EmailAddress") ? string.Empty : Convert.ToString(row["EmailAddress"]), Role = Convert.ToString(row["Role"]), BranchId = row.IsNull("BranchId") ? (int?)null : Convert.ToInt32(row["BranchId"]), BranchName = row.IsNull("BranchName") ? "All branches" : Convert.ToString(row["BranchName"]), IsActive = Convert.ToBoolean(row["IsActive"]), RequireTwoFactor = Convert.ToBoolean(row["RequireTwoFactor"]) }));
                branches.Clear(); branches.AddRange(repository.GetSuperAdminBranches().Rows.Cast<DataRow>().Select(row => new SuperAdminBranchDto { BranchId = Convert.ToInt32(row["BranchId"]), BranchName = Convert.ToString(row["BranchName"]), BranchCode = Convert.ToString(row["BranchCode"]) }));
                BindBranches(); ApplyFilter();
            }
            catch (Exception exception) { ShowPageError("Administrative credentials could not be loaded.", exception); }
        }

        private void BindBranches()
        {
            var options = new List<BranchOption> { new BranchOption { BranchId = 0, Display = "All branches" } };
            options.AddRange(branches.Select(item => new BranchOption { BranchId = item.BranchId, Display = item.BranchName + " (" + item.BranchCode + ")" }));
            branch.DisplayMember = "Display"; branch.ValueMember = "BranchId"; branch.DataSource = options; SelectBranch(branch, 0);
        }

        private void ApplyFilter()
        {
            if (grid == null) return;
            var term = InputValue(search, "Search by name, username, or email..."); var selectedRole = Convert.ToString(roleFilter.SelectedItem);
            var rows = credentials.Where(item => (selectedRole == "All roles" || item.Role == selectedRole) && (term.Length == 0 || (item.FullName + " " + item.Username + " " + item.EmailAddress).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            var table = new DataTable(); table.Columns.Add("UserId", typeof(int)); table.Columns.Add("FullName", typeof(string)); table.Columns.Add("Email / username", typeof(string)); table.Columns.Add("Role", typeof(string)); table.Columns.Add("Branch", typeof(string)); table.Columns.Add("Status", typeof(string));
            foreach (var item in rows) table.Rows.Add(item.UserId, item.FullName, string.IsNullOrWhiteSpace(item.EmailAddress) ? item.Username : item.EmailAddress + " / " + item.Username, item.Role, item.BranchName, item.IsActive ? "Active" : "Suspended");
            grid.DataSource = table;
            if (grid.Columns.Contains("UserId")) grid.Columns["UserId"].Visible = false;
            if (grid.Columns.Contains("Email / username")) grid.Columns["Email / username"].FillWeight = 145;
            grid.ClearSelection();
            if (rows.Count > 0) { grid.Rows[0].Selected = true; SelectFromGrid(); } else PopulateEditor(null);
        }

        private void SelectFromGrid()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.DataBoundItem as DataRowView == null) return;
            var id = Convert.ToInt32(((DataRowView)grid.CurrentRow.DataBoundItem).Row["UserId"]);
            PopulateEditor(credentials.FirstOrDefault(item => item.UserId == id));
        }

        private void PopulateEditor(SuperAdminCredentialDto record)
        {
            selected = record;
            if (record == null)
            {
                accountCaption.Text = "Select an account"; activeBadge.SetStatus("No account", "Neutral"); toggleButton.Text = "Suspend Account";
                SetEditorValue(firstName, string.Empty, "e.g., Juan"); SetEditorValue(middleName, string.Empty, "e.g., Santos (optional)"); SetEditorValue(lastName, string.Empty, "e.g., Dela Cruz"); SetEditorValue(email, string.Empty, "e.g., east.manager@printcraft.ph"); role.SelectedIndex = -1; SelectBranch(branch, 0); return;
            }
            accountCaption.Text = record.FullName + " · ID " + record.UserId.ToString(); activeBadge.SetStatus(record.IsActive ? "Active" : "Suspended", record.IsActive ? "Healthy" : "Alert"); toggleButton.Text = record.IsActive ? "Suspend Account" : "Activate Account";
            PopulateNameFields(record); SetEditorValue(email, record.EmailAddress, "e.g., east.manager@printcraft.ph"); role.SelectedItem = record.Role; SelectBranch(branch, record.BranchId.HasValue ? record.BranchId.Value : 0); UpdateBranchAvailability();
        }

        private void PopulateNameFields(SuperAdminCredentialDto record)
        {
            if (!string.IsNullOrWhiteSpace(record.FirstName) && !string.IsNullOrWhiteSpace(record.LastName))
            {
                SetEditorValue(firstName, record.FirstName, "e.g., Juan");
                SetEditorValue(middleName, record.MiddleName, "e.g., Santos (optional)");
                SetEditorValue(lastName, record.LastName, "e.g., Dela Cruz");
                return;
            }
            var parts = (record.FullName ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            SetEditorValue(firstName, parts.Length == 0 ? string.Empty : parts[0], "e.g., Juan");
            SetEditorValue(middleName, parts.Length > 2 ? string.Join(" ", parts.Skip(1).Take(parts.Length - 2)) : string.Empty, "e.g., Santos (optional)");
            SetEditorValue(lastName, parts.Length > 1 ? string.Join(" ", parts.Skip(parts.Length - 1)) : string.Empty, "e.g., Dela Cruz");
        }

        private void SaveSelected()
        {
            if (selected == null) { MessageBox.Show(this, "Select an account first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var selectedRole = Convert.ToString(role.SelectedItem); int? branchId = SelectedBranchId(branch);
            var first = InputValue(firstName, "e.g., Juan"); var middle = InputValue(middleName, "e.g., Santos (optional)"); var last = InputValue(lastName, "e.g., Dela Cruz"); var emailValue = InputValue(email, "e.g., east.manager@printcraft.ph");
            if (first.Length == 0 || last.Length == 0 || emailValue.IndexOf('@') < 1 || (selectedRole == "Branch Manager" && (!branchId.HasValue || branchId.Value <= 0)) || (selectedRole == "Admin" && (!branchId.HasValue || branchId.Value >= 0))) { MessageBox.Show(this, "Enter first and last name, a valid work email, and a valid tenant or branch scope.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try
            {
                repository.UpdateSuperAdminCredential(selected.UserId, selected.Username, first, middle, last, emailValue, selectedRole, branchId, null, Username);
                LoadData();
            }
            catch (Exception exception) { ShowPageError("The account could not be saved.", exception); }
        }

        private void ShowCreateDialog()
        {
            using (var dialog = new Form { ClientSize = new Size(700, 560), MinimumSize = new Size(640, 500), StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi })
            {
                var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
                shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
                var heading = new Label { Text = "Create User", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold), Padding = new Padding(22, 7, 0, 0), BackColor = Color.White };
                var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(22, 8, 22, 8) };
                var first = Input(body, "First Name *", 22, 16, 286, "e.g., Juan", "");
                var middle = Input(body, "Middle Name", 350, 16, 286, "e.g., Santos (optional)", "");
                var last = Input(body, "Last Name *", 22, 86, 286, "e.g., Dela Cruz", "");
                var username = Input(body, "Username *", 350, 86, 286, "e.g., manager_east", "");
                var workEmail = Input(body, "Work Email *", 22, 156, 286, "e.g., east.manager@printcraft.ph", "");
                var password = Input(body, "Password *", 350, 156, 286, "Enter temporary password...", ""); password.UseSystemPasswordChar = true;
                AddDialogLabel(body, "Role *", 22, 226); var roleBox = DialogCombo(22, 248, 286); roleBox.Items.AddRange(new object[] { "Admin", "Branch Manager" }); roleBox.SelectedIndex = 0; body.Controls.Add(roleBox);
                AddDialogLabel(body, "Assigned Branch *", 350, 226); var branchBox = DialogBranchCombo(350, 248, 286); body.Controls.Add(branchBox);
                var help = new Label { Text = "Front Desk and Production accounts are managed by their Branch Manager.", Location = new Point(22, 294), Size = new Size(580, 32), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) }; body.Controls.Add(help);
                var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(16, 0, 22, 0) };
                var cancel = ActionButton("Cancel", false); cancel.Size = new Size(96, 36); cancel.Click += delegate { dialog.Close(); };
                var create = ActionButton("Create User", true); create.Size = new Size(132, 36);
                footer.Controls.Add(cancel); footer.Controls.Add(create);
                footer.Resize += delegate { create.Left = footer.ClientSize.Width - create.Width; create.Top = 13; cancel.Left = create.Left - cancel.Width - 10; cancel.Top = 13; };
                create.Left = footer.ClientSize.Width - create.Width; create.Top = 13; cancel.Left = create.Left - cancel.Width - 10; cancel.Top = 13;
                roleBox.SelectedIndexChanged += delegate
                {
                    var isBranchManager = Convert.ToString(roleBox.SelectedItem) == "Branch Manager";
                    branchBox.Enabled = true;
                    if (!isBranchManager)
                    {
                        var tenantScope = branches.FirstOrDefault(item => item.BranchId < 0);
                        SelectBranch(branchBox, tenantScope == null ? 0 : tenantScope.BranchId);
                    }
                    else if (SelectedBranchId(branchBox) <= 0)
                    {
                        var firstBranch = branches.FirstOrDefault(item => item.BranchId > 0);
                        SelectBranch(branchBox, firstBranch == null ? 0 : firstBranch.BranchId);
                    }
                };
                branchBox.Enabled = true; SelectBranch(branchBox, branches.FirstOrDefault(item => item.BranchId < 0) == null ? 0 : branches.First(item => item.BranchId < 0).BranchId);
                create.Click += delegate
                {
                    var firstValue = InputValue(first, "e.g., Juan"); var middleValue = InputValue(middle, "e.g., Santos (optional)"); var lastValue = InputValue(last, "e.g., Dela Cruz"); var userValue = InputValue(username, "e.g., manager_east"); var emailValue = InputValue(workEmail, "e.g., east.manager@printcraft.ph"); var passwordValue = InputValue(password, "Enter temporary password..."); var selectedRole = Convert.ToString(roleBox.SelectedItem); var branchId = SelectedBranchId(branchBox);
                    if (firstValue.Length == 0 || lastValue.Length == 0 || userValue.Length == 0 || emailValue.IndexOf('@') < 1 || passwordValue.Length < 8 || (selectedRole != "Admin" && selectedRole != "Branch Manager") || (selectedRole == "Branch Manager" && branchId <= 0) || (selectedRole == "Admin" && branchId >= 0)) { MessageBox.Show(dialog, "Complete the required fields. Choose a tenant scope for Admin or a branch for Branch Manager.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    try
                    {
                        repository.AddSuperAdminCredential(userValue, firstValue, middleValue, lastValue, emailValue, selectedRole, branchId, passwordValue, Username);
                        dialog.DialogResult = DialogResult.OK; dialog.Close();
                    }
                    catch (Exception exception) { ShowPageError("The account could not be created.", exception); }
                };
                shell.Controls.Add(heading, 0, 0); shell.Controls.Add(body, 0, 1); shell.Controls.Add(footer, 0, 2); dialog.Controls.Add(shell);
                ConfigureBorderlessModal(dialog, cancel); dialog.AcceptButton = create;
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
            }
        }

        private ComboBox DialogBranchCombo(int x, int y, int width)
        {
            var options = new List<BranchOption> { new BranchOption { BranchId = 0, Display = "All branches" } };
            options.AddRange(branches.Select(item => new BranchOption { BranchId = item.BranchId, Display = item.BranchName + " (" + item.BranchCode + ")" }));
            var box = new ComboBox { Location = new Point(x, y), Width = width, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), DisplayMember = "Display", ValueMember = "BranchId" };
            box.DataSource = options;
            var firstBranch = branches.FirstOrDefault(item => item.BranchId > 0); var firstBranchId = firstBranch == null ? 0 : firstBranch.BranchId; SelectBranch(box, firstBranchId);
            box.ParentChanged += delegate { if (box.SelectedIndex < 0) SelectBranch(box, firstBranchId); };
            return box;
        }

        private void ResetPassword()
        {
            if (selected == null) return;
            using (var dialog = new Form { ClientSize = new Size(430, 190), StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), AutoScaleMode = AutoScaleMode.Dpi })
            {
                var password = Input(dialog, "Temporary Password *", 22, 18, 380, "Enter a new temporary password...", ""); password.UseSystemPasswordChar = true;
                var cancel = ActionButton("Cancel", false); cancel.Size = new Size(90, 36); cancel.Location = new Point(206, 132); cancel.Click += delegate { dialog.Close(); };
                var save = ActionButton("Save Password", true); save.Size = new Size(130, 36); save.Location = new Point(302, 132);
                save.Click += delegate
                {
                    var value = InputValue(password, "Enter a new temporary password...");
                    if (value.Length < 8) { MessageBox.Show(dialog, "Use a password with at least 8 characters.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    try
                    {
                        repository.ResetSuperAdminCredentialPassword(selected.UserId, value, Username);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { ShowPageError("The password could not be reset.", exception); }
                };
                dialog.Controls.Add(save); dialog.Controls.Add(cancel); ConfigureBorderlessModal(dialog, cancel); dialog.AcceptButton = save;
                if (dialog.ShowDialog(this) == DialogResult.OK) MessageBox.Show(this, "Temporary password updated.", "Password reset", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ToggleAccount()
        {
            if (selected == null) return;
            var activate = !selected.IsActive;
            if (MessageBox.Show(this, "Are you sure you want to " + (activate ? "activate " : "suspend ") + selected.Username + "?", "Confirm account change", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { repository.SetSuperAdminCredentialActive(selected.UserId, activate, Username); LoadData(); }
            catch (Exception exception) { ShowPageError("The account status could not be changed.", exception); }
        }

        private void DeleteAccount()
        {
            if (selected == null) return;
            if (MessageBox.Show(this, "Permanently delete " + selected.Username + "?", "Confirm account deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { repository.DeleteSuperAdminCredential(selected.UserId, Username); LoadData(); }
            catch (Exception exception) { ShowPageError("The account could not be deleted.", exception); }
        }

        private void UpdateBranchAvailability()
        {
            if (branch == null || role == null) return;
            var isAdmin = Convert.ToString(role.SelectedItem) == "Admin"; branch.Enabled = true;
            int currentBranch = SelectedBranchId(branch);
            var currentOption = branches.FirstOrDefault(item => item.BranchId == currentBranch);
            string tenantName = currentOption == null ? string.Empty : currentOption.BranchName.Split(new[] { '·', '—' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
            if (isAdmin && currentBranch >= 0)
            {
                var tenantScope = branches.FirstOrDefault(item => item.BranchId < 0 && (tenantName.Length == 0 || item.BranchName.StartsWith(tenantName, StringComparison.OrdinalIgnoreCase)));
                SelectBranch(branch, tenantScope == null ? 0 : tenantScope.BranchId);
            }
            else if (!isAdmin && currentBranch <= 0)
            {
                var firstBranch = branches.FirstOrDefault(item => item.BranchId > 0 && (tenantName.Length == 0 || item.BranchName.StartsWith(tenantName + " ·", StringComparison.OrdinalIgnoreCase)));
                if (firstBranch == null) firstBranch = branches.FirstOrDefault(item => item.BranchId > 0);
                SelectBranch(branch, firstBranch == null ? 0 : firstBranch.BranchId);
            }
        }

        private static int SelectedBranchId(ComboBox selector)
        {
            var option = selector == null ? null : selector.SelectedItem as BranchOption;
            return option == null ? 0 : option.BranchId;
        }

        private static void SelectBranch(ComboBox selector, int branchId)
        {
            if (selector == null) return;
            for (var index = 0; index < selector.Items.Count; index++)
            {
                var option = selector.Items[index] as BranchOption;
                if (option != null && option.BranchId == branchId) { selector.SelectedIndex = index; return; }
            }
            if (selector.Items.Count > 0) selector.SelectedIndex = 0;
        }

        private static TextBox AddEditorInput(FlowLayoutPanel body, string label, string placeholder)
        {
            AddEditorLabel(body, label); var box = new TextBox { Width = 310, Height = 30, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 1, 0, 10) }; SetPlaceholder(box, placeholder); body.Controls.Add(box); return box;
        }
        private static void SetEditorValue(TextBox box, string value, string placeholder)
        {
            var hasValue = !string.IsNullOrWhiteSpace(value);
            box.Text = hasValue ? value : placeholder;
            box.ForeColor = hasValue ? Navy : Muted;
        }
        private static void AddEditorLabel(FlowLayoutPanel body, string text) { body.Controls.Add(new Label { Text = text, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(0, 2, 0, 0) }); }
        private static ComboBox AddEditorCombo(FlowLayoutPanel body, params string[] values) { var box = new ComboBox { Width = 310, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 0, 10) }; box.Items.AddRange(values); box.SelectedIndex = 0; body.Controls.Add(box); return box; }
        private static StatusPillLabel Badge(string text, string status) { var pill = CreateStatusPill(text, status); pill.Margin = new Padding(0, 4, 0, 8); return pill; }
        private static ComboBox DialogCombo(int x, int y, int width) { return new ComboBox { Location = new Point(x, y), Width = width, Height = 30, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; }
        private static void AddDialogLabel(Control parent, string text, int x, int y) { parent.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) }); }
        private sealed class BranchOption { public int BranchId { get; set; } public string Display { get; set; } }
    }
}
