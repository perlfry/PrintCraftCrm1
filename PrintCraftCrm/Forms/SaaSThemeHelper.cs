using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PrintCraftCrm.UI
{
    public static partial class SaaSThemeHelper
    {
        public static readonly Color Navy = Color.FromArgb(15, 23, 42);
        public static readonly Color Blue = Color.FromArgb(30, 58, 138);
        public static readonly Color Orange = Color.FromArgb(249, 115, 22);
        public static readonly Color Canvas = Color.FromArgb(248, 250, 252);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color SubtleBorder = Color.FromArgb(203, 213, 225);
        public static readonly Color GridSelection = Color.FromArgb(239, 246, 255);
        public static readonly Color GridDivider = Color.FromArgb(241, 245, 249);
        public const string FontFamily = "Segoe UI";

        public static Color Sidebar { get { return Navy; } }
        public static Color HeaderNavy { get { return Blue; } }
        public static Color ActionOrange { get { return Orange; } }

        public static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            var diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color StatusColor(string status)
        {
            if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Converted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Complete", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(220, 252, 231);
            if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(254, 243, 199);
            if (string.Equals(status, "Urgent", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(254, 226, 226);
            return Color.FromArgb(219, 234, 254);
        }

        public static Color StatusTextColor(string status)
        {
            if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Converted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Complete", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(21, 128, 61);
            if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(180, 83, 9);
            if (string.Equals(status, "Urgent", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(185, 28, 28);
            return Color.FromArgb(29, 78, 216);
        }

        public static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = primary ? 38 : 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59), Font = new Font(FontFamily, primary ? 9.5F : 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderColor = primary ? Orange : SubtleBorder;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            return button;
        }

        private static readonly ConditionalWeakTable<DataGridView, object> UnifiedGridBindings = new ConditionalWeakTable<DataGridView, object>();
        private static readonly ConditionalWeakTable<Control, object> UnifiedControlBindings = new ConditionalWeakTable<Control, object>();

        public static void ApplyUnifiedGridStyle(DataGridView grid)
        {
            if (grid == null) return;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(226, 232, 240);
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeight = 40;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.RowTemplate.Height = 46;
            grid.BackgroundColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font(FontFamily, 8.5F, FontStyle.Bold),
                SelectionBackColor = Color.FromArgb(248, 250, 252),
                SelectionForeColor = Color.FromArgb(100, 116, 139),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                WrapMode = DataGridViewTriState.True,
                Padding = new Padding(8, 0, 4, 0)
            };
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(239, 246, 255);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.White;
            if (!UnifiedGridBindings.TryGetValue(grid, out _))
            {
                UnifiedGridBindings.Add(grid, new object());
                grid.DataBindingComplete += delegate { SetHumanReadableHeaders(grid); };
            }
            SetHumanReadableHeaders(grid);
        }

        private static void SetHumanReadableHeaders(DataGridView grid)
        {
            foreach (DataGridViewColumn column in grid.Columns)
                if (!string.IsNullOrWhiteSpace(column.HeaderText)) column.HeaderText = column.HeaderText.Replace('_', ' ').ToUpperInvariant();
        }

        public static void ApplyUnifiedGridStyles(Control parent)
        {
            if (parent == null) return;
            if (!UnifiedControlBindings.TryGetValue(parent, out _))
            {
                UnifiedControlBindings.Add(parent, new object());
                parent.ControlAdded += delegate(object sender, ControlEventArgs e) { ApplyUnifiedGridStyles(e.Control); };
            }
            foreach (Control child in parent.Controls)
            {
                var grid = child as DataGridView;
                if (grid != null) ApplyUnifiedGridStyle(grid);
                if (child.HasChildren) ApplyUnifiedGridStyles(child);
            }
        }

        public static void ConfigureBorderlessModal(Form dialog, Button cancelButton)
        {
            if (dialog == null) throw new ArgumentNullException("dialog");
            dialog.FormBorderStyle = FormBorderStyle.None;
            dialog.ControlBox = false;
            dialog.Text = string.Empty;
            dialog.ShowInTaskbar = false;
            dialog.KeyPreview = true;
            if (cancelButton != null) dialog.CancelButton = cancelButton;
            dialog.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Escape) return;
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (cancelButton != null && cancelButton.Enabled) cancelButton.PerformClick();
                else dialog.Close();
            };
        }

        public static DataGridView ManagerGrid()
        {
            var result = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, Font = new Font(FontFamily, 8.5F) };
            ApplyUnifiedGridStyle(result);
            return result;
        }

        public static Control ManagerSearchControl(TextBox search, string placeholder, int height = 32)
        {
            var verticalMargin = height == 36 ? 0 : 2;
            var wrapper = new Panel { Dock = DockStyle.Fill, Height = height, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Margin = new Padding(0, verticalMargin, 8, verticalMargin) };
            search.BorderStyle = BorderStyle.None;
            search.Multiline = false;
            search.Location = new Point(8, height == 36 ? 8 : 6);
            search.Height = 20;
            search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            search.Width = Math.Max(0, wrapper.ClientSize.Width - 16);
            wrapper.Resize += delegate { if (!search.IsDisposed) search.Width = Math.Max(0, wrapper.ClientSize.Width - 16); };
            wrapper.Controls.Add(search);
            SetPlaceholder(search, placeholder);
            return wrapper;
        }

        public static Control ManagerLabeledControl(string label, Control control)
        {
            var container = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            container.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font(FontFamily, 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty }, 0, 0);
            control.Dock = DockStyle.Fill;
            control.Margin = Padding.Empty;
            container.Controls.Add(control, 0, 1);
            return container;
        }

        public static Label ProductionFieldLabel(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font(FontFamily, 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false };
        }

        public static Label FeedbackFormLabel(string text, int x, int y, int width)
        {
            return new Label { Text = text, Location = new Point(x, y), Size = new Size(width, 16), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#1E293B"), Font = new Font(FontFamily, 8.5F, FontStyle.Bold), BackColor = Color.Transparent };
        }

        public static Control SectionHeading(string title, string subtitle, float titleSize, Color titleColor)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(0) };
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 2), ForeColor = titleColor, Font = new Font(FontFamily, titleSize, FontStyle.Bold) });
            return panel;
        }

        public static Panel NewFieldPanel(string label, int width)
        {
            var panel = new Panel { Width = width, Height = 62, Margin = new Padding(0, 0, 10, 8), BackColor = Color.White, Padding = new Padding(0, 0, 0, 2) };
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 23, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font(FontFamily, 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            return panel;
        }

        public static TextBox AddTextField(FlowLayoutPanel parent, string label, int width)
        {
            var field = NewFieldPanel(label, width);
            var input = new TextBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font(FontFamily, 9.5F), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(input, "Enter " + label.ToLowerInvariant() + "...");
            field.Controls.Add(input);
            parent.Controls.Add(field);
            return input;
        }

        public static NumericUpDown AddNumberField(FlowLayoutPanel parent, string label, int width, decimal minimum, decimal maximum, int decimals)
        {
            var field = NewFieldPanel(label, width);
            var input = new NumericUpDown { Dock = DockStyle.Bottom, Height = 30, Font = new Font(FontFamily, 9.5F), Minimum = minimum, Maximum = maximum, DecimalPlaces = decimals, ThousandsSeparator = true, BorderStyle = BorderStyle.FixedSingle };
            field.Controls.Add(input);
            parent.Controls.Add(field);
            return input;
        }

        public static ComboBox AddComboField(FlowLayoutPanel parent, string label, string[] items)
        {
            var field = NewFieldPanel(label, 185);
            var input = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font(FontFamily, 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false };
            input.Items.AddRange(items);
            if (input.Items.Count > 0) input.SelectedIndex = 0;
            field.Controls.Add(input);
            parent.Controls.Add(field);
            return input;
        }

        public static DateTimePicker AddDateField(FlowLayoutPanel parent, string label)
        {
            var field = NewFieldPanel(label, 185);
            var input = new DateTimePicker { Dock = DockStyle.Bottom, Height = 30, Font = new Font(FontFamily, 9.5F), Format = DateTimePickerFormat.Short };
            field.Controls.Add(input);
            parent.Controls.Add(field);
            return input;
        }

        public static Label AddInlineStatusField(FlowLayoutPanel parent, string label, string initial)
        {
            var field = NewFieldPanel(label, 185);
            var value = new Label { Dock = DockStyle.Bottom, Height = 30, Text = initial, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Navy, Font = new Font(FontFamily, 9F, FontStyle.Bold), Padding = new Padding(8, 0, 4, 0), BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle };
            field.Controls.Add(value);
            parent.Controls.Add(field);
            return value;
        }

        public static void AddKpiBadge(RoundedPanel card, string status)
        {
            Color fill;
            Color fore;
            if (status == "Pending" || status == "Queued") { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#B45309"); }
            else if (status == "Printing" || status == "In Progress") { fill = ColorTranslator.FromHtml("#DBEAFE"); fore = ColorTranslator.FromHtml("#1D4ED8"); }
            else if (status == "Complete" || status == "Active") { fill = ColorTranslator.FromHtml("#DCFCE7"); fore = ColorTranslator.FromHtml("#15803D"); }
            else { fill = ColorTranslator.FromHtml("#FEE2E2"); fore = ColorTranslator.FromHtml("#B91C1C"); }
            var badge = new StatusPill(status, fill, fore) { Size = new Size(76, 24), Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font(FontFamily, 8.5F, FontStyle.Bold), BackColor = Color.Transparent };
            card.Controls.Add(badge);
            card.Resize += delegate { badge.Left = card.ClientSize.Width - badge.Width - 14; };
            badge.Left = Math.Max(0, card.ClientSize.Width - badge.Width - 14);
        }

        public static void StyleGrid(DataGridView table, bool compact)
        {
            if (table == null) return;
            table.DataBindingComplete += delegate { ApplySaaSTableStyle(table); };
            ApplySaaSTableStyle(table);
            table.DefaultCellStyle.WrapMode = compact ? DataGridViewTriState.True : DataGridViewTriState.False;
        }

        public static void ApplySaaSTableStyle(DataGridView dgv)
        {
            if (dgv == null) return;
            ApplyUnifiedGridStyle(dgv);
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ScrollBars = ScrollBars.Vertical;
            dgv.DefaultCellStyle.Font = new Font(FontFamily, 9F);
            dgv.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
        }

        public static void ResetEditorInputs(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                var textBox = control as TextBox;
                var number = control as NumericUpDown;
                var combo = control as ComboBox;
                var date = control as DateTimePicker;
                if (textBox != null) textBox.Clear();
                else if (number != null) number.Value = number.Minimum;
                else if (combo != null && combo.Items.Count > 0) combo.SelectedIndex = 0;
                else if (date != null) date.Value = DateTime.Today;
                else if (control.HasChildren) ResetEditorInputs(control);
            }
        }

        internal static class FrontDeskTheme
    {
        private static readonly ConditionalWeakTable<Control, object> StyledControls = new ConditionalWeakTable<Control, object>();
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color SlateNavy = Color.FromArgb(30, 41, 59);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color OrangeHover = Color.FromArgb(234, 88, 12);
        private static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        private static readonly Color Inset = Color.FromArgb(248, 250, 252);
        private static readonly Color Border = Color.FromArgb(226, 232, 240);
        private static readonly Color SubtleBorder = Color.FromArgb(203, 213, 225);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color FieldLabel = Color.FromArgb(51, 65, 85);
        private static bool registered;

        public static string GetOperatorName(DataRow user)
        {
            if (user == null || user.Table == null) return "Operator";
            var name = user.Table.Columns.Contains("FullName") && !user.IsNull("FullName") ? Convert.ToString(user["FullName"]).Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(name) || string.Equals(name, "Front Desk", StringComparison.OrdinalIgnoreCase))
                name = user.Table.Columns.Contains("Username") && !user.IsNull("Username") ? Convert.ToString(user["Username"]).Trim() : string.Empty;
            return string.IsNullOrWhiteSpace(name) ? "Operator" : name;
        }

        public static void ProtectOperatorBadge(Form owner, Label badge)
        {
            if (badge == null) throw new ArgumentNullException("badge");
            badge.Tag = "FrontDeskOperatorBadge";
            badge.UseCompatibleTextRendering = false;
            badge.ForeColor = Color.White;
            badge.ForeColorChanged += delegate { if (badge.ForeColor != Color.White) badge.ForeColor = Color.White; };
            badge.Paint += delegate { if (badge.ForeColor != Color.White) badge.ForeColor = Color.White; };
            if (owner != null) owner.Activated += delegate { if (!badge.IsDisposed) badge.ForeColor = Color.White; };
        }

        public static void ApplyModalShell(Form dialog, string title, string subtitle)
        {
            if (dialog == null) throw new ArgumentNullException("dialog");
            const int headerHeight = 88;
            const int footerHeight = 64;
            const int surfaceHorizontalInset = 24;
            const int surfaceVerticalInset = 12;
            var originalControls = new List<Control>();
            var contentControls = new List<Control>();
            var footerButtons = new List<Button>();
            var contentTop = int.MaxValue;
            var contentBottom = 0;

            foreach (Control control in dialog.Controls) originalControls.Add(control);
            foreach (var control in originalControls)
            {
                var label = control as Label;
                if (label != null && label.Top < headerHeight && label.Font.Bold && label.Font.Size >= 15F)
                {
                    dialog.Controls.Remove(control);
                    control.Dispose();
                    continue;
                }
                if (label != null && string.Equals(label.Text, subtitle, StringComparison.Ordinal))
                {
                    dialog.Controls.Remove(control);
                    control.Dispose();
                    continue;
                }

                var button = control as Button;
                if (button != null)
                {
                    footerButtons.Add(button);
                    dialog.Controls.Remove(button);
                    continue;
                }

                contentControls.Add(control);
                if (control.Dock != DockStyle.Fill)
                {
                    contentTop = Math.Min(contentTop, control.Top);
                    contentBottom = Math.Max(contentBottom, control.Bottom);
                }
            }

            if (contentTop == int.MaxValue) contentTop = 0;
            var contentHeight = Math.Max(0, contentBottom - contentTop);
            var minimumClientHeight = headerHeight + footerHeight + surfaceVerticalInset * 2 + contentHeight + 2;
            var clientWidth = Math.Min(760, dialog.ClientSize.Width);
            var clientHeight = Math.Min(540, Math.Max(dialog.ClientSize.Height, minimumClientHeight));
            if (dialog.ClientSize.Width != clientWidth || dialog.ClientSize.Height != clientHeight)
                dialog.ClientSize = new Size(clientWidth, clientHeight);

            dialog.FormBorderStyle = FormBorderStyle.None;
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.MinimizeBox = false;
            dialog.MaximizeBox = false;
            dialog.ShowInTaskbar = false;
            dialog.BackColor = SubtleBorder;
            dialog.Padding = Padding.Empty;

            var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = SubtleBorder, Margin = new Padding(1), Padding = Padding.Empty };
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, headerHeight));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, footerHeight));

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(24, 16, 24, 12) };
            header.Controls.Add(new Label { Text = title ?? string.Empty, Location = new Point(24, 12), Size = new Size(Math.Max(0, clientWidth - 48), 26), ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            if (!string.IsNullOrWhiteSpace(subtitle)) header.Controls.Add(new Label { Text = subtitle, Location = new Point(24, 43), Size = new Size(Math.Max(0, clientWidth - 48), 18), ForeColor = Muted, Font = new Font("Segoe UI", 9.5F), AutoEllipsis = true, UseMnemonic = false });
            header.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1); };

            var body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            var surface = new Panel
            {
                Location = new Point(surfaceHorizontalInset, surfaceVerticalInset),
                Size = new Size(Math.Max(0, clientWidth - surfaceHorizontalInset * 2 - 2), Math.Max(0, dialog.ClientSize.Height - headerHeight - footerHeight - surfaceVerticalInset * 2 - 2)),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Inset,
                Margin = Padding.Empty,
                AutoScroll = true
            };
            surface.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, surface.Width - 1), Math.Max(0, surface.Height - 1)); };
            foreach (var control in contentControls)
            {
                if (control.Dock != DockStyle.Fill) control.Location = new Point(Math.Max(0, control.Left - surfaceHorizontalInset), Math.Max(0, control.Top - contentTop));
                surface.Controls.Add(control);
            }
            body.Controls.Add(surface);

            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Inset, Margin = Padding.Empty, Padding = new Padding(24, 0, 24, 0) };
            footer.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Inset, Margin = Padding.Empty, Padding = new Padding(0, 12, 0, 12) };
            foreach (var button in footerButtons)
                if (IsPrimaryAction(button.Text)) AddModalFooterButton(actions, button);
            foreach (var button in footerButtons)
                if (!IsPrimaryAction(button.Text) && (string.Equals(button.Text, "Cancel", StringComparison.OrdinalIgnoreCase) || string.Equals(button.Text, "Close", StringComparison.OrdinalIgnoreCase))) AddModalFooterButton(actions, button);
            foreach (var button in footerButtons)
                if (!IsPrimaryAction(button.Text) && !string.Equals(button.Text, "Cancel", StringComparison.OrdinalIgnoreCase) && !string.Equals(button.Text, "Close", StringComparison.OrdinalIgnoreCase)) AddModalFooterButton(actions, button);
            footer.Controls.Add(actions);

            shell.Controls.Add(header, 0, 0);
            shell.Controls.Add(body, 0, 1);
            shell.Controls.Add(footer, 0, 2);
            dialog.Controls.Add(shell);
            Button cancelButton = null;
            foreach (var button in footerButtons)
                if (string.Equals(button.Text, "Cancel", StringComparison.OrdinalIgnoreCase) || string.Equals(button.Text, "Close", StringComparison.OrdinalIgnoreCase)) { cancelButton = button; break; }
            ConfigureBorderlessModal(dialog, cancelButton);
        }

        private static void AddModalFooterButton(FlowLayoutPanel actions, Button button)
        {
            button.Height = 38;
            button.Width = Math.Max(button.Width, TextRenderer.MeasureText(button.Text, button.Font).Width + 32);
            button.Margin = new Padding(8, 0, 0, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            if (IsPrimaryAction(button.Text))
            {
                button.BackColor = Orange;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderColor = Orange;
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = OrangeHover;
            }
            else if (IsDestructiveAction(button.Text))
            {
                button.BackColor = Color.White;
                button.ForeColor = Color.FromArgb(220, 38, 38);
                button.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
                button.FlatAppearance.BorderSize = 1;
            }
            else
            {
                button.BackColor = Color.White;
                button.ForeColor = Navy;
                button.FlatAppearance.BorderColor = SubtleBorder;
                button.FlatAppearance.BorderSize = 1;
            }
            actions.Controls.Add(button);
        }

        private static bool IsDestructiveAction(string text)
        {
            var value = (text ?? string.Empty).Trim();
            return value.IndexOf("archive", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("delete", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("void", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static void Apply(Form form)
        {
            if (form == null) throw new ArgumentNullException("form");
            if (!registered)
            {
                Application.Idle += StyleOpenDialogs;
                registered = true;
            }
            ApplyTree(form);
        }

        private static void StyleOpenDialogs(object sender, EventArgs e)
        {
            foreach (Form form in Application.OpenForms)
            {
                if (form == null || form.IsDisposed) continue;
                var owner = form.Owner;
                var ownerNamespace = owner == null || owner.GetType().Namespace == null ? string.Empty : owner.GetType().Namespace;
                if (form.GetType().Namespace == typeof(FrontDeskTheme).Namespace || ownerNamespace.StartsWith(typeof(FrontDeskTheme).Namespace, StringComparison.Ordinal))
                    ApplyTree(form);
            }
        }

        private static void ApplyTree(Control control)
        {
            if (control == null || control.IsDisposed || StyledControls.TryGetValue(control, out _)) return;
            StyledControls.Add(control, new object());
            control.ControlAdded += ControlAdded;
            StyleControl(control);
            foreach (Control child in control.Controls) ApplyTree(child);
        }

        private static void ControlAdded(object sender, ControlEventArgs e)
        {
            ApplyTree(e.Control);
        }

        private static void StyleControl(Control control)
        {
            var form = control as Form;
            if (form != null)
            {
                form.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                form.BackColor = form.FormBorderStyle == FormBorderStyle.None ? Canvas : Color.White;
                return;
            }

            var grid = control as DataGridView;
            if (grid != null)
            {
                ApplyUnifiedGridStyle(grid);
                grid.DataBindingComplete += delegate { StyleGridColumns(grid); };
                return;
            }

            var textBox = control as TextBox;
            if (textBox != null)
            {
                textBox.ForeColor = Navy; textBox.BackColor = Color.White; textBox.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                if (textBox.BorderStyle != BorderStyle.None) textBox.BorderStyle = BorderStyle.FixedSingle;
                if (!textBox.Multiline && textBox.BorderStyle != BorderStyle.None && textBox.Height < 36) textBox.Height = 36;
                return;
            }

            var combo = control as ComboBox;
            if (combo != null)
            {
                combo.ForeColor = Navy; combo.BackColor = Color.White; combo.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                if (combo.Height < 36) combo.Height = 36;
                return;
            }

            var numeric = control as NumericUpDown;
            if (numeric != null)
            {
                numeric.ForeColor = Navy; numeric.BackColor = Color.White; numeric.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                if (numeric.Height < 36) numeric.Height = 36;
                return;
            }

            var date = control as DateTimePicker;
            if (date != null)
            {
                date.CalendarForeColor = Navy; date.CalendarMonthBackground = Color.White; date.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                if (date.Height < 36) date.Height = 36;
                return;
            }

            var button = control as Button;
            if (button != null) { StyleButton(button); return; }

            var label = control as Label;
            if (label != null) { StyleLabel(label); return; }

            if (control.BackColor == Color.FromArgb(248, 250, 252)) control.BackColor = Inset;
        }

        private static void StyleGridColumns(DataGridView grid)
        {
            if (grid == null || grid.IsDisposed) return;
            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (!string.IsNullOrWhiteSpace(column.HeaderText)) column.HeaderText = column.HeaderText.ToUpperInvariant();
                var link = column as DataGridViewLinkColumn;
                if (link != null) { link.LinkColor = SlateNavy; link.ActiveLinkColor = OrangeHover; link.VisitedLinkColor = SlateNavy; }
            }
        }

        private static void StyleButton(Button button)
        {
            if ((button.Parent != null && button.Parent.BackColor == Navy) || button.Tag != null || (button.Width <= 32 && button.Height <= 32)) return;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold); button.Padding = new Padding(16, 0, 16, 0); button.Height = 38; button.FlatStyle = FlatStyle.Flat;
            if (IsPrimaryAction(button.Text))
            {
                button.BackColor = Orange; button.ForeColor = Color.White; button.FlatAppearance.BorderColor = Orange; button.FlatAppearance.BorderSize = 0; button.FlatAppearance.MouseOverBackColor = OrangeHover;
            }
            else
            {
                button.BackColor = Color.White; button.ForeColor = Navy; button.FlatAppearance.BorderColor = SubtleBorder; button.FlatAppearance.BorderSize = 1; button.FlatAppearance.MouseOverBackColor = Inset;
            }
        }

        private static bool IsPrimaryAction(string text)
        {
            var value = (text ?? string.Empty).Trim();
            return value.IndexOf("add ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("create ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("save", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("record ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("receive ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("generate ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("convert ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("send ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("resolve ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("submit ", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("edit profile", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("new ", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void StyleLabel(Label label)
        {
            if (string.Equals(Convert.ToString(label.Tag), "FrontDeskOperatorBadge", StringComparison.Ordinal)) { label.ForeColor = Color.White; return; }
            if (string.Equals(Convert.ToString(label.Tag), "FrontDeskStatusText", StringComparison.Ordinal)) return;
            if (string.Equals(Convert.ToString(label.Tag), "FrontDeskModalBadge", StringComparison.Ordinal)) return;
            var text = (label.Text ?? string.Empty).Trim();
            if (text.StartsWith("WORKSPACE", StringComparison.OrdinalIgnoreCase))
            {
                label.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold); label.ForeColor = Muted; return;
            }

            var form = label.FindForm(); var isModal = form != null && form.FormBorderStyle != FormBorderStyle.None; var size = label.Font.Size;
            if (size >= 16F) { label.Font = new Font("Segoe UI", isModal ? 16F : 20F, FontStyle.Bold); label.ForeColor = Navy; }
            else if (label.Font.Bold && size >= 10F) { label.Font = new Font("Segoe UI", 12F, FontStyle.Bold); label.ForeColor = Navy; }
            else if (label.Font.Bold) { label.Font = new Font("Segoe UI", 9F, FontStyle.Bold); label.ForeColor = FieldLabel; }
            else if (size >= 8.5F)
            {
                label.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                label.ForeColor = label.ForeColor == Muted || label.ForeColor == Color.FromArgb(100, 116, 139) ? Muted : Navy;
            }

            if (label.ForeColor == Color.FromArgb(30, 58, 138) || label.ForeColor == Color.FromArgb(29, 78, 216) || label.ForeColor == Color.FromArgb(37, 99, 235)) label.ForeColor = SlateNavy;
        }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, string text);

        public static void SetPlaceholder(TextBox textBox, string placeholder)
        {
            if (textBox == null) return;
            textBox.HandleCreated += delegate { SendMessage(textBox.Handle, 0x1501, new IntPtr(1), placeholder ?? string.Empty); };
            if (textBox.IsHandleCreated) SendMessage(textBox.Handle, 0x1501, new IntPtr(1), placeholder ?? string.Empty);
        }

        public static void DrawStatusPill(Graphics graphics, Rectangle bounds, string text, Font font, Color fill, Color fore)
        {
            if (graphics == null || bounds.Width < 1 || bounds.Height < 1) return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(bounds, Math.Min(bounds.Height / 2, 12)))
            using (var brush = new SolidBrush(fill)) graphics.FillPath(brush, path);
            TextRenderer.DrawText(graphics, text ?? string.Empty, font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        public static void DrawRoundedCard(Graphics graphics, Rectangle bounds, int radius, Color fill, Color border)
        {
            if (graphics == null || bounds.Width < 1 || bounds.Height < 1) return;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = CreateRoundedPath(bounds, Math.Min(Math.Max(0, radius), Math.Min(bounds.Width, bounds.Height) / 2)))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(border))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            var diameter = radius * 2;
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public sealed class RoundedPanel : Panel
    {
        public int Radius { get; set; }
        public Color BorderColor { get; set; }
        public RoundedPanel() { Radius = 0; BorderColor = SaaSThemeHelper.Border; BorderStyle = BorderStyle.FixedSingle; DoubleBuffered = true; }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(BorderColor, 1F)) e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
        }
    }

    public sealed class StatusPill : Control
    {
        private Color fill;
        private Color fore;

        public StatusPill(string text, Color fillColor, Color foreColor)
        {
            Text = text;
            fill = fillColor;
            fore = foreColor;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void SetColors(Color fillColor, Color foreColor)
        {
            fill = fillColor;
            fore = foreColor;
            Invalidate();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var textSize = TextRenderer.MeasureText(Text ?? string.Empty, Font, Size.Empty, TextFormatFlags.NoPadding);
            return new Size(Math.Max(MinimumSize.Width, textSize.Width + Padding.Horizontal), Math.Max(MinimumSize.Height, textSize.Height + Padding.Vertical));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            SaaSThemeHelper.DrawStatusPill(e.Graphics, bounds, Text, Font, fill, fore);
        }
    }

    public sealed class ManagerPillButton : Button
    {
        private readonly Color fill;
        private readonly Color fore;

        public ManagerPillButton(string text, Color background, Color foreground)
        {
            Text = text;
            fill = background;
            fore = foreground;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = background;
            ForeColor = foreground;
            Font = new Font(SaaSThemeHelper.FontFamily, 8.5F, FontStyle.Bold);
            UseMnemonic = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent == null ? BackColor : Parent.BackColor); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            using (var path = SaaSThemeHelper.RoundedPath(bounds, 8))
            using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, Text, Font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    public sealed class BrandLogoMark : Control
    {
        private static readonly Color LogoNavy = Color.FromArgb(30, 58, 138);
        private static readonly Color LogoOrange = Color.FromArgb(249, 115, 22);

        public BrandLogoMark()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            using (var path = new GraphicsPath())
            using (var background = new SolidBrush(Color.White))
            {
                var diameter = 18;
                path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();
                e.Graphics.FillPath(background, path);
                e.Graphics.SetClip(path);
                var size = Height * 0.78F;
                using (var pFont = new Font(SaaSThemeHelper.FontFamily, size, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var cFont = new Font(SaaSThemeHelper.FontFamily, size * 0.82F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var orange = new SolidBrush(LogoOrange))
                using (var navy = new SolidBrush(LogoNavy))
                {
                    e.Graphics.DrawString("P", pFont, orange, new PointF(Width * 0.08F, Height * 0.03F));
                    e.Graphics.DrawString("C", cFont, navy, new PointF(Width * 0.39F, Height * 0.22F));
                }
                e.Graphics.ResetClip();
            }
        }
    }
}
