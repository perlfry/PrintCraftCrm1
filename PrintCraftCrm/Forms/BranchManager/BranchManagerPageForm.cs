using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms.BranchManager
{
    public abstract class BranchManagerPageForm : Form
    {
        protected static readonly Color Navy = Color.FromArgb(15, 23, 42);
        protected static readonly Color Blue = Color.FromArgb(30, 41, 59);
        protected static readonly Color Orange = Color.FromArgb(249, 115, 22);
        protected static readonly Color Canvas = Color.FromArgb(241, 245, 249);
        protected static readonly Color Border = Color.FromArgb(226, 232, 240);
        protected static readonly Color Muted = Color.FromArgb(100, 116, 139);
        protected readonly DataRow User;
        protected readonly LoginForm LoginForm;
        protected readonly int CompanyId;
        protected readonly int StaffUserId;
        protected readonly string Username;
        protected readonly string StaffName;
        protected Panel PageHostPanel;
        private Button activeNavButton;
        private readonly List<Button> navigationButtons = new List<Button>();
        private System.Windows.Forms.Timer autoRefreshTimer;
        private bool autoRefreshInProgress;
        private bool autoRefreshErrorDisplayed;
        private bool autoRefreshErrorInCurrentRefresh;
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        public static event EventHandler PerformanceDataChanged;

        public static void NotifyPerformanceDataChanged()
        {
            var handler = PerformanceDataChanged;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        protected BranchManagerPageForm(DataRow user, LoginForm loginForm, string title)
        {
            if (user == null) throw new ArgumentNullException("user");
            if (loginForm == null) throw new ArgumentNullException("loginForm");
            User = user;
            LoginForm = loginForm;
            CompanyId = UserInt("CompanyId", 1);
            StaffUserId = UserInt("StaffUserId", 0);
            Username = UserText("Username");
            StaffName = UserText("FullName");
            Text = "PrintCraft CRM | Branch Manager";
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 560);
            BackColor = Canvas;
            BuildShell(title);
        }

        protected void NavigateToPage(string destination) { NavigateTo(destination); }

        protected abstract void BuildPage();

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            PrintCraftCrm.UI.SaaSThemeHelper.ApplyUnifiedGridStyles(this);
        }

        protected T ApiGet<T>(string path) { return SendApiRequest<T>("GET", path, null); }
        protected T ApiPost<T>(string path, object body) { return SendApiRequest<T>("POST", path, body); }
        protected T ApiPut<T>(string path, object body) { return SendApiRequest<T>("PUT", path, body); }

        private T SendApiRequest<T>(string method, string path, object body)
        {
            var baseUri = PrintCraftCrm.Services.LocalApiHost.GetApiBaseUri();
            var request = (HttpWebRequest)WebRequest.Create(new Uri(baseUri, path.TrimStart('/')));
            request.Method = method;
            request.Accept = "application/json";
            request.ContentType = "application/json; charset=utf-8";
            request.Headers["X-Company-Id"] = CompanyId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            request.Headers["X-Staff-User-Id"] = StaffUserId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            request.Timeout = 20000;
            request.ReadWriteTimeout = 20000;
            if (body != null)
            {
                var bytes = Encoding.UTF8.GetBytes(Json.Serialize(body));
                request.ContentLength = bytes.Length;
                using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    return Json.Deserialize<T>(reader.ReadToEnd());
            }
            catch (WebException exception)
            {
                var response = exception.Response as HttpWebResponse;
                if (response == null) throw new InvalidOperationException("The PrintCraft API request failed: " + exception.Message, exception);
                using (response)
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    throw new InvalidOperationException("PrintCraft API returned HTTP " + (int)response.StatusCode + " " + response.StatusDescription + ": " + reader.ReadToEnd(), exception);
            }
        }

        protected void ShowPageError(string message, Exception exception)
        {
            if (autoRefreshInProgress && autoRefreshErrorDisplayed) return;
            if (autoRefreshInProgress) autoRefreshErrorDisplayed = true;
            MessageBox.Show(this, message + " " + exception.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        protected static DataGridView CreateGrid()
        {
            return new DataGridView { Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, GridColor = Color.FromArgb(241, 245, 249), EnableHeadersVisualStyles = false, ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), SelectionBackColor = Color.FromArgb(248, 250, 252), SelectionForeColor = Muted }, DefaultCellStyle = new DataGridViewCellStyle { Font = new Font("Segoe UI", 9.5F), ForeColor = Color.FromArgb(51, 65, 85), SelectionBackColor = Color.FromArgb(239, 246, 255), SelectionForeColor = Navy }, RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false };
        }

        protected static Panel Card(Control content, Padding padding)
        {
            var panel = Surface(); panel.Dock = DockStyle.Fill; panel.Padding = padding; panel.Margin = Padding.Empty;
            panel.Controls.Add(content);
            return panel;
        }

        protected static Panel Surface() { return new RoundedSurface(); }

        protected static Panel Heading(string title, string subtitle)
        {
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE  /  BRANCH MANAGER", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 20), ForeColor = Navy, Font = new Font("Segoe UI", 20F, FontStyle.Bold), UseMnemonic = false });
            return heading;
        }

        protected static Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = primary ? 38 : 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Blue, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Margin = new Padding(4) };
            button.FlatAppearance.BorderColor = primary ? Orange : Border;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(234, 88, 12) : Canvas;
            return button;
        }

        protected void StartAutoRefresh(Action refreshAction, string failureMessage)
        {
            if (refreshAction == null) throw new ArgumentNullException("refreshAction");
            if (autoRefreshTimer != null) throw new InvalidOperationException("Automatic refresh is already running for this form.");
            autoRefreshTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            autoRefreshTimer.Tick += delegate
            {
                if (autoRefreshInProgress || !Visible || IsDisposed) return;
                autoRefreshInProgress = true;
                autoRefreshErrorInCurrentRefresh = false;
                try { refreshAction(); if (!autoRefreshErrorInCurrentRefresh) autoRefreshErrorDisplayed = false; }
                catch (Exception exception)
                {
                    autoRefreshErrorInCurrentRefresh = true;
                    if (!autoRefreshErrorDisplayed && !IsDisposed && Visible)
                    {
                        ShowPageError(failureMessage, exception);
                        autoRefreshErrorDisplayed = true;
                    }
                }
                finally { autoRefreshInProgress = false; }
            };
            FormClosed += delegate { autoRefreshTimer.Stop(); autoRefreshTimer.Dispose(); autoRefreshTimer = null; };
            autoRefreshTimer.Start();
        }

        protected static void PrepareDialog(Form dialog)
        {
            if (dialog == null) throw new ArgumentNullException("dialog");
            dialog.BackColor = Color.White;
            dialog.Font = new Font("Segoe UI", 9.5F);
            PrintCraftCrm.UI.SaaSThemeHelper.ConfigureBorderlessModal(dialog, null);
            dialog.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, dialog.ClientSize.Width - 1, dialog.ClientSize.Height - 1);
            };
            ApplyInputPlaceholders(dialog);
        }

        private static void ApplyInputPlaceholders(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                var input = child as TextBox;
                if (input != null)
                {
                    var label = FindInputLabel(parent, input);
                    var prompt = label == null ? "Enter details..." : "Enter " + label.Text.Trim().TrimEnd('*', ':').ToLowerInvariant() + "...";
                    PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(input, prompt);
                    input.Font = new Font("Segoe UI", 9.5F);
                    input.ForeColor = Navy;
                }
                if (child.HasChildren) ApplyInputPlaceholders(child);
            }
        }

        private static Label FindInputLabel(Control parent, TextBox input)
        {
            Label nearest = null;
            var distance = int.MaxValue;
            foreach (Control child in parent.Controls)
            {
                var label = child as Label;
                if (label == null || string.IsNullOrWhiteSpace(label.Text) || label.Top > input.Top) continue;
                var horizontalDistance = Math.Abs(label.Left - input.Left);
                if (horizontalDistance > 40) continue;
                var verticalDistance = input.Top - label.Bottom;
                if (verticalDistance < 0 || verticalDistance > 36 || verticalDistance >= distance) continue;
                nearest = label;
                distance = verticalDistance;
            }
            return nearest;
        }

        protected static TextBox SearchBox(string placeholder)
        {
            var box = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(4) };
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(box, placeholder);
            return box;
        }

        protected string SearchValue(TextBox box, string placeholder)
        {
            return box == null || box.Text == placeholder ? string.Empty : box.Text.Trim();
        }

        private void BuildShell(string selectedPage)
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = Padding.Empty };
            var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F)); left.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); left.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); left.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            var brand = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            var logo = new Panel { Location = new Point(16, 20), Size = new Size(40, 40), BackColor = Color.White };
            logo.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = new Rectangle(0, 0, Math.Max(1, logo.Width - 1), Math.Max(1, logo.Height - 1));
                using (var path = RoundedPath(bounds, 8)) using (var brush = new SolidBrush(Color.White)) { e.Graphics.FillPath(brush, path); e.Graphics.SetClip(path); }
                using (var pFont = new Font("Segoe UI", 31F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var cFont = new Font("Segoe UI", 25F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var orange = new SolidBrush(Orange)) using (var navy = new SolidBrush(Blue)) { e.Graphics.DrawString("P", pFont, orange, new PointF(3, 1)); e.Graphics.DrawString("C", cFont, navy, new PointF(15, 9)); }
                e.Graphics.ResetClip();
            };
            brand.Controls.Add(logo);
            brand.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            brand.Controls.Add(new Label { Text = "Branch operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false });
            left.Controls.Add(brand, 0, 0);
            left.Controls.Add(new Label { Text = "MANAGEMENT", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty }, 0, 1);
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            string[] names = { "Dashboard", "Staff & Performance", "Material Stock", "Machine Downtime", "Voids & Refunds", "Feedback Escalations", "Branch Analytics", "Branch Reports" };
            foreach (var name in names)
            {
                if (!SubscriptionFeatureGate.CanUseBusinessIntelligence && (name == "Branch Analytics" || name == "Branch Reports")) continue;
                AddNavButton(nav, name, selectedPage == name);
            }
            nav.Resize += delegate { foreach (Control button in nav.Controls) button.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            left.Controls.Add(nav, 0, 2);
            left.Controls.Add(new Label { Text = "PRINTCRAFT / BRANCH MANAGER\r\nManager workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty }, 0, 3);
            sidebar.Controls.Add(left);
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var top = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            var badge = new BranchManagerBadge { Size = new Size(258, 38), Location = new Point(0, 13), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            badge.Controls.Add(new Label { Text = (string.IsNullOrWhiteSpace(StaffName) ? Username : StaffName) + " · Branch Manager", Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Padding = new Padding(8, 0, 8, 0), UseMnemonic = false, BackColor = Color.Transparent });
            var signout = new Button { Text = "Sign Out", Size = new Size(115, 36), MinimumSize = new Size(115, 36), AutoEllipsis = false, Location = new Point(0, 13), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter };
            signout.FlatAppearance.BorderColor = Border; signout.FlatAppearance.BorderSize = 1; signout.Click += delegate { SignOut(); };
            var date = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy").ToUpperInvariant() + "  |  PrintCraft - Branch Operations", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            top.Controls.Add(badge); top.Controls.Add(signout); top.Controls.Add(date);
            top.Resize += delegate { signout.Left = top.ClientSize.Width - signout.Width - 20; badge.Left = signout.Left - badge.Width - 10; date.Left = Math.Max(20, badge.Left - date.Width - 24); };
            PageHostPanel = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty };
            right.Controls.Add(top, 0, 0); right.Controls.Add(PageHostPanel, 0, 1);
            root.Controls.Add(sidebar, 0, 0); root.Controls.Add(right, 1, 0); Controls.Add(root);
        }

        private void AddNavButton(Control parent, string text, bool selected)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = selected ? Color.White : Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Tag = selected };
            button.FlatAppearance.BorderSize = 0; button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += delegate(object sender, PaintEventArgs e) { var b = (Button)sender; var rect = new Rectangle(2, 2, b.Width - 5, b.Height - 5); using (var path = RoundedPath(rect, 9)) using (var brush = new SolidBrush(Convert.ToBoolean(b.Tag) ? Blue : b.BackColor)) e.Graphics.FillPath(brush, path); if (Convert.ToBoolean(b.Tag)) using (var brush = new SolidBrush(Orange)) e.Graphics.FillRectangle(brush, rect.X, rect.Y + 7, 4, rect.Height - 14); TextRenderer.DrawText(e.Graphics, b.Text, b.Font, new Rectangle(14, 0, b.Width - 22, b.Height), b.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix); };
            button.Click += delegate { NavigateTo(text); };
            navigationButtons.Add(button); parent.Controls.Add(button); if (selected) activeNavButton = button;
        }

        private void NavigateTo(string destination)
        {
            if ((destination == "Branch Analytics" || destination == "Branch Reports") && !SubscriptionFeatureGate.CanUseBusinessIntelligence) return;
            Type targetType = PageType(destination);
            if (targetType == null) return;
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (form == this || form.IsDisposed || form.GetType() != targetType) continue;
                form.Show(); form.WindowState = FormWindowState.Maximized; form.BringToFront(); form.Activate(); Hide(); return;
            }
            try
            {
                var target = (Form)Activator.CreateInstance(targetType, new object[] { User, LoginForm });
                target.Show(); target.WindowState = FormWindowState.Maximized; target.BringToFront(); target.Activate(); Hide();
            }
            catch (Exception exception)
            {
                var cause = exception is System.Reflection.TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                MessageBox.Show(this, "The " + destination + " page could not be opened. " + cause.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Type PageType(string name)
        {
            switch (name)
            {
                case "Dashboard": return typeof(BranchManagerDashboardForm);
                case "Staff & Performance": return typeof(BranchManagerStaffForm);
                case "Material Stock": return typeof(BranchManagerStockForm);
                case "Machine Downtime": return typeof(BranchManagerEquipmentForm);
                case "Voids & Refunds": return typeof(BranchManagerApprovalsForm);
                case "Feedback Escalations": return typeof(BranchManagerFeedbackForm);
                case "Branch Analytics": return typeof(BranchManagerAnalyticsForm);
                case "Branch Reports": return typeof(BranchManagerReportsForm);
                default: return null;
            }
        }

        private void SignOut()
        {
            var roleForms = Application.OpenForms.Cast<Form>().Where(form => form != null && form != LoginForm && form.GetType().Namespace != null && form.GetType().Namespace.StartsWith("PrintCraftCrm.Forms.BranchManager", StringComparison.Ordinal)).ToArray();
            foreach (var form in roleForms) if (!form.IsDisposed) form.Close();
            if (!IsDisposed) Close();
            if (LoginForm != null && !LoginForm.IsDisposed) { if (LoginForm.WindowState == FormWindowState.Minimized) LoginForm.WindowState = FormWindowState.Normal; LoginForm.Show(); LoginForm.BringToFront(); LoginForm.Activate(); }
        }

        private string UserText(string column)
        {
            return User.Table != null && User.Table.Columns.Contains(column) && !User.IsNull(column) ? Convert.ToString(User[column]) : string.Empty;
        }

        private int UserInt(string column, int fallback)
        {
            int value; return int.TryParse(UserText(column), out value) && value > 0 ? value : fallback;
        }

        private static GraphicsPath RoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath(); var d = radius * 2; path.AddArc(rect.X, rect.Y, d, d, 180, 90); path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90); path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90); path.CloseFigure(); return path;
        }

        private sealed class RoundedSurface : Panel
        {
            public RoundedSurface() { BackColor = Color.White; }
            protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Color.White); }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        private sealed class BranchManagerBadge : Panel
        {
            public BranchManagerBadge() { BackColor = Navy; }
        }
    }
}
