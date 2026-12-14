using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.SuperAdmin
{
    public sealed class SuperAdminPoliciesForm : SuperAdminPageForm
    {
        private static readonly string[] PolicyTypes = { "Terms of Service", "Data Privacy", "Service Level Agreement" };
        private readonly List<SuperAdminPolicyDto> policies = new List<SuperAdminPolicyDto>();
        private readonly List<Panel> documentCards = new List<Panel>();
        private string selectedPolicyType = PolicyTypes[0];
        private RichTextBox content;
        private Label editorTitle;
        private Label editorSubtitle;
        private StatusPillLabel editorStatus;
        private Label placeholder;
        private Label lastEdited;
        private bool loading;
        private bool dirty;
        private readonly FrontDeskRepository repository = new FrontDeskRepository();

        public SuperAdminPoliciesForm(DataRow user, LoginForm loginForm) : base(user, loginForm, "Manage Platform Terms & Policies") { BuildPage(); LoadPolicies(); }

        private void BuildPage()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = true };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            header.Controls.Add(PageHeading("Platform Terms & Policies", "Manage policy drafts and keep a record of every published version."));
            var publish = ActionButton("Publish New Version", true); publish.Size = new Size(156, 36); publish.Location = new Point(0, 3); publish.Anchor = AnchorStyles.Top | AnchorStyles.Right; publish.Click += delegate { Publish(); };
            header.Controls.Add(publish); header.Resize += delegate { publish.Left = header.ClientSize.Width - publish.Width; };
            layout.Controls.Add(header, 0, 0);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
            split.Controls.Add(BuildLeftCards(), 0, 0); split.Controls.Add(BuildEditorCard(), 1, 0);
            layout.Controls.Add(split, 0, 1); PageHost.Controls.Add(layout);
        }

        private Control BuildLeftCards()
        {
            var stack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = new Padding(0, 0, 9, 0), Padding = Padding.Empty };
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 48F)); stack.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));
            var documents = Surface(); documents.Padding = new Padding(13); documents.Margin = new Padding(0, 0, 0, 8);
            var docContent = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            docContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F)); docContent.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var docHeading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            docHeading.Controls.Add(new Label { Text = "Policy documents", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            docHeading.Controls.Add(new Label { Text = "Select a document to edit or review.", AutoSize = true, Location = new Point(0, 25), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
            var docList = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            foreach (var type in PolicyTypes) { var card = BuildDocumentCard(type); documentCards.Add(card); docList.Controls.Add(card); }
            docList.Resize += delegate { foreach (Control card in docList.Controls) card.Width = Math.Max(120, docList.ClientSize.Width - 10); };
            docContent.Controls.Add(docHeading, 0, 0); docContent.Controls.Add(docList, 0, 1); documents.Controls.Add(docContent);

            var history = Surface(); history.Padding = new Padding(13); history.Margin = Padding.Empty;
            var historyContent = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            historyContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F)); historyContent.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var historyHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            historyHeader.Controls.Add(new Label { Text = "Version history", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            historyHeader.Controls.Add(new Label { Text = "Published versions for " + selectedPolicyType + ".", AutoSize = true, Location = new Point(0, 26), ForeColor = Muted, Font = new Font("Segoe UI", 8F), Name = "historySubtitle" });
            var historyList = new FlowLayoutPanel { Name = "historyList", Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            historyList.Resize += delegate { foreach (Control row in historyList.Controls) row.Width = Math.Max(120, historyList.ClientSize.Width - 10); };
            historyContent.Controls.Add(historyHeader, 0, 0); historyContent.Controls.Add(historyList, 0, 1); history.Controls.Add(historyContent);
            stack.Controls.Add(documents, 0, 0); stack.Controls.Add(history, 0, 1);
            return stack;
        }

        private Panel BuildDocumentCard(string type)
        {
            var card = new Panel { Height = 56, Margin = new Padding(0, 0, 0, 2), BackColor = Color.White, Cursor = Cursors.Hand, Tag = type };
            card.Controls.Add(new Label { Text = type, AutoSize = false, Location = new Point(12, 9), Size = new Size(210, 18), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Name = "effective", Text = "Effective date pending", AutoSize = false, Location = new Point(12, 29), Size = new Size(220, 16), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), Cursor = Cursors.Hand });
            var versionBadge = new Label { Name = "version", Text = "v—", AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Size = new Size(42, 22), Location = new Point(0, 16), BackColor = Color.FromArgb(241, 245, 249), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Cursor = Cursors.Hand };
            card.Controls.Add(versionBadge); card.Resize += delegate { versionBadge.Left = card.ClientSize.Width - versionBadge.Width - 7; };
            EventHandler select = delegate { SelectPolicy(type); };
            card.Click += select; foreach (Control child in card.Controls) child.Click += select;
            return card;
        }

        private Control BuildEditorCard()
        {
            var card = Surface(); card.Padding = new Padding(15); card.Margin = new Padding(9, 0, 0, 0);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            editorTitle = new Label { Text = "Terms of Service", AutoSize = true, Location = new Point(0, 0), ForeColor = Navy, Font = new Font("Segoe UI", 15F, FontStyle.Bold) };
            editorSubtitle = new Label { Text = "Editing v1.1 · Published version: v1.0", AutoSize = true, Location = new Point(1, 26), ForeColor = Muted, Font = new Font("Segoe UI", 8F) };
            editorStatus = CreateStatusPill("Published", "Published");
            heading.Controls.Add(editorTitle); heading.Controls.Add(editorSubtitle); heading.Controls.Add(editorStatus); heading.Resize += delegate { editorStatus.Left = heading.ClientSize.Width - editorStatus.Width; };
            var descriptionStrip = new Label { Text = "Versioned policy document · Use this editor to maintain the approved clauses and compliance terms.", Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), ForeColor = Muted, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 8, 0), AutoEllipsis = true, UseMnemonic = false };
            var editorHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1), Margin = Padding.Empty };
            content = new RichTextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, DetectUrls = false, MaxLength = 20000, Font = new Font("Segoe UI", 9F), ForeColor = Navy, BackColor = Color.White, AcceptsTab = true, ScrollBars = RichTextBoxScrollBars.Vertical };
            placeholder = new Label { Text = "Enter policy clauses and compliance terms...", AutoSize = false, Location = new Point(8, 8), Size = new Size(350, 20), ForeColor = Muted, BackColor = Color.White, Font = new Font("Segoe UI", 9F), Cursor = Cursors.IBeam };
            placeholder.Click += delegate { content.Focus(); };
            content.TextChanged += delegate { placeholder.Visible = content.TextLength == 0; if (!loading) { dirty = true; editorStatus.Text = "Draft"; SetStatusColor("Draft"); } };
            content.GotFocus += delegate { placeholder.Visible = content.TextLength == 0; };
            content.LostFocus += delegate { placeholder.Visible = content.TextLength == 0; };
            editorHost.Controls.Add(content); editorHost.Controls.Add(placeholder);
            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            lastEdited = new Label { Text = "Draft last edited —", AutoSize = true, Location = new Point(0, 12), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) };
            var save = ActionButton("Save Draft", false); save.Size = new Size(102, 32); save.Location = new Point(0, 4); save.Anchor = AnchorStyles.Top | AnchorStyles.Right; save.Click += delegate { SaveDraft(); };
            footer.Controls.Add(lastEdited); footer.Controls.Add(save); footer.Resize += delegate { save.Left = footer.ClientSize.Width - save.Width; };
            layout.Controls.Add(heading, 0, 0); layout.Controls.Add(descriptionStrip, 0, 1); layout.Controls.Add(editorHost, 0, 2); layout.Controls.Add(footer, 0, 3); card.Controls.Add(layout);
            return card;
        }

        private void LoadPolicies()
        {
            try
            {
                policies.Clear(); policies.AddRange(repository.GetSuperAdminPolicies().Rows.Cast<DataRow>().Select(row => new SuperAdminPolicyDto { PolicyId = Convert.ToInt32(row["PolicyId"]), PolicyType = Convert.ToString(row["PolicyType"]), Version = Convert.ToString(row["Version"]), Content = Convert.ToString(row["Content"]), ContentFormat = Convert.ToString(row["ContentFormat"]), Status = Convert.ToString(row["Status"]), UpdatedBy = Convert.ToString(row["UpdatedBy"]), UpdatedAt = row.IsNull("UpdatedAt") ? (DateTime?)null : Convert.ToDateTime(row["UpdatedAt"]) }));
                RefreshDocumentCards(); SelectPolicy(selectedPolicyType, false);
            }
            catch (Exception exception) { ShowPageError("Platform policies could not be loaded.", exception); }
        }

        private void RefreshDocumentCards()
        {
            for (var index = 0; index < documentCards.Count; index++)
            {
                var card = documentCards[index]; var type = PolicyTypes[index]; var published = LatestPublished(type); var draft = LatestDraft(type);
                card.BackColor = type == selectedPolicyType ? Color.FromArgb(255, 247, 237) : Color.White;
                card.Controls[0].ForeColor = type == selectedPolicyType ? Color.FromArgb(194, 65, 12) : Navy;
                ((Label)card.Controls[1]).Text = published == null ? "Effective date pending" : "Effective " + (published.UpdatedAt.HasValue ? ToPht(published.UpdatedAt.Value).ToString("dd MMM yyyy") : "date unavailable");
                var badge = (Label)card.Controls[2]; badge.Text = published == null ? "v—" : "v" + published.Version;
                badge.BackColor = type == selectedPolicyType ? Color.FromArgb(255, 237, 213) : Color.FromArgb(241, 245, 249);
                badge.ForeColor = type == selectedPolicyType ? Color.FromArgb(194, 65, 12) : Color.FromArgb(71, 85, 105);
                if (draft != null) card.Controls[1].Text += " · Draft v" + draft.Version;
            }
        }

        private void SelectPolicy(string type, bool confirmDiscard = true)
        {
            if (type == selectedPolicyType && content != null && !dirty && confirmDiscard) { RefreshHistory(); return; }
            if (confirmDiscard && dirty && MessageBox.Show(this, "Discard unsaved policy edits?", "Unsaved changes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            selectedPolicyType = type; loading = true; dirty = false;
            var draft = LatestDraft(type); var published = LatestPublished(type); var selected = draft ?? published;
            editorTitle.Text = type;
            var nextVersion = draft != null ? draft.Version : NextVersion(published == null ? string.Empty : published.Version);
            editorSubtitle.Text = "Editing v" + nextVersion + " · Published version: " + (published == null ? "None" : "v" + published.Version);
            editorStatus.Text = draft == null ? (published == null ? "Draft" : "Published") : "Draft"; SetStatusColor(editorStatus.Text);
            content.Clear();
            if (selected != null)
            {
                if (string.Equals(selected.ContentFormat, "RTF", StringComparison.OrdinalIgnoreCase)) content.Rtf = selected.Content;
                else content.Text = selected.Content ?? string.Empty;
                lastEdited.Text = (draft == null ? "Published " : "Draft last edited ") + PhtDateTime(selected.UpdatedAt);
            }
            else lastEdited.Text = "Draft last edited —";
            placeholder.Visible = content.TextLength == 0; loading = false;
            RefreshDocumentCards(); RefreshHistory();
        }

        private void RefreshHistory()
        {
            var historyList = FindControl<FlowLayoutPanel>(this, "historyList");
            if (historyList == null) return;
            var subtitle = FindControl<Label>(this, "historySubtitle");
            if (subtitle != null) subtitle.Text = "Published versions for " + selectedPolicyType + ".";
            historyList.Controls.Clear();
            var versions = policies.Where(item => item.PolicyType == selectedPolicyType && item.Status == "Published").OrderByDescending(item => item.UpdatedAt).ThenByDescending(item => item.PolicyId).ToList();
            foreach (var item in versions)
            {
                var row = new Panel { Height = 46, Margin = new Padding(0, 0, 0, 1), BackColor = Color.White, Cursor = Cursors.Hand, Tag = item };
                var versionTitle = new Label { Text = "Version " + item.Version, AutoSize = false, Location = new Point(8, 5), Size = new Size(180, 17), ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand };
                var author = new Label { Text = PhtDateTime(item.UpdatedAt, "dd MMM yyyy") + " · " + item.UpdatedBy, AutoSize = false, Location = new Point(8, 24), Size = new Size(235, 16), ForeColor = Muted, Font = new Font("Segoe UI", 7F), Cursor = Cursors.Hand };
                row.Controls.Add(versionTitle); row.Controls.Add(author);
                var badge = CreateStatusPill("Published", "Published"); badge.Location = new Point(0, 11); badge.Cursor = Cursors.Hand;
                row.Controls.Add(badge);
                Action layoutRow = delegate { badge.Left = row.ClientSize.Width - badge.Width - 5; versionTitle.Width = Math.Max(70, badge.Left - versionTitle.Left - 6); author.Width = Math.Max(70, badge.Left - author.Left - 6); };
                row.Resize += delegate { layoutRow(); }; badge.SizeChanged += delegate { layoutRow(); }; layoutRow();
                EventHandler preview = delegate { PreviewVersion(item); }; row.Click += preview; foreach (Control child in row.Controls) child.Click += preview;
                historyList.Controls.Add(row);
            }
            if (versions.Count == 0) historyList.Controls.Add(new Label { Text = "No published versions yet.", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F), Margin = new Padding(6, 8, 0, 0) });
        }

        private SuperAdminPolicyDto LatestPublished(string type) { return policies.Where(item => item.PolicyType == type && item.Status == "Published").OrderByDescending(item => item.UpdatedAt).ThenByDescending(item => item.PolicyId).FirstOrDefault(); }
        private SuperAdminPolicyDto LatestDraft(string type) { return policies.Where(item => item.PolicyType == type && item.Status == "Draft").OrderByDescending(item => item.UpdatedAt).ThenByDescending(item => item.PolicyId).FirstOrDefault(); }

        private static string NextVersion(string version)
        {
            if (string.IsNullOrEmpty(version)) return "1.0";
            var parts = version.Split('.'); int major; int minor;
            if (parts.Length != 2 || !int.TryParse(parts[0], out major) || !int.TryParse(parts[1], out minor)) return "1.0";
            return minor == 9 ? (major + 1).ToString() + ".0" : major.ToString() + "." + (minor + 1).ToString();
        }

        private void SetStatusColor(string value)
        {
            editorStatus.SetStatus(value, value == "Draft" ? "Draft" : "Published");
        }

        private void PreviewVersion(SuperAdminPolicyDto item)
        {
            using (var dialog = new Form { ClientSize = new Size(720, 500), MinimumSize = new Size(560, 360), StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Dpi, MaximizeBox = false })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12), BackColor = Color.White };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
                var heading = new Label { Text = selectedPolicyType + " · Version " + item.Version, Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 14F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
                var preview = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font("Segoe UI", 9F), ScrollBars = RichTextBoxScrollBars.Vertical, Padding = new Padding(16) };
                if (item.ContentFormat == "RTF") preview.Rtf = item.Content; else preview.Text = item.Content;
                var info = new Label { Text = "Published " + PhtDateTime(item.UpdatedAt) + " · " + item.UpdatedBy, Dock = DockStyle.Top, Height = 34, ForeColor = Muted, Font = new Font("Segoe UI", 8F), Padding = new Padding(8, 10, 0, 0) };
                var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(10) };
                var close = ActionButton("Close", false); close.Size = new Size(90, 34); close.Anchor = AnchorStyles.Top | AnchorStyles.Right; close.Click += delegate { dialog.Close(); }; footer.Controls.Add(close);
                footer.Resize += delegate { close.Left = footer.ClientSize.Width - close.Width - 10; };
                layout.Controls.Add(heading, 0, 0); layout.Controls.Add(info, 0, 1); layout.Controls.Add(preview, 0, 2); layout.Controls.Add(footer, 0, 3); dialog.Controls.Add(layout);
                ConfigureBorderlessModal(dialog, close); dialog.ShowDialog(this);
            }
        }

        private void SaveDraft()
        {
            if (string.IsNullOrWhiteSpace(content.Text)) { MessageBox.Show(this, "Policy content is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try
            {
                repository.SaveSuperAdminPolicyDraft(selectedPolicyType, content.Rtf, "RTF", Username);
                dirty = false; LoadPolicies();
            }
            catch (Exception exception) { ShowPageError("The platform policy draft could not be saved.", exception); }
        }

        private void Publish()
        {
            if (string.IsNullOrWhiteSpace(content.Text)) { MessageBox.Show(this, "Policy content is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Publish a new version of " + selectedPolicyType + "?", "Confirm publication", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                repository.PublishSuperAdminPolicy(selectedPolicyType, content.Rtf, "RTF", Username);
                dirty = false; LoadPolicies();
                MessageBox.Show(this, "The new policy version has been published.", "Policy published", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception) { ShowPageError("The platform policy could not be published.", exception); }
        }

        private static T FindControl<T>(Control parent, string name) where T : Control
        {
            foreach (Control control in parent.Controls)
            {
                if (control.Name == name && control is T) return (T)control;
                var nested = FindControl<T>(control, name); if (nested != null) return nested;
            }
            return null;
        }
    }
}
