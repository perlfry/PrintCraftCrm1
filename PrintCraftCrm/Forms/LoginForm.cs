using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.Services;
using PrintCraftCrm.UI;

namespace PrintCraftCrm.Forms
{
    public class LoginForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color Border = Color.FromArgb(203, 213, 225);
        private readonly FrontDeskRepository repository;
        private readonly AuthService authService;
        private TextBox usernameTextBox;
        private TextBox passwordTextBox;
        private Panel usernameField;
        private Panel passwordField;
        private Button showPasswordButton;
        private Button signInButton;
        private CheckBox rememberUsernameCheckBox;
        private LinkLabel helpLink;
        private Label helpTip;
        private RoundedAlertPanel alertPanel;
        private Label alertLabel;
        private string rememberSettingsWarning;

        private const int WmNcLButtonDown = 0x00A1;
        private const int HtCaption = 0x0002;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

        public LoginForm()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            Font = new Font("Segoe UI", 9.5F);
            repository = new FrontDeskRepository();
            authService = new AuthService(repository);
            BuildForm();
        }

        private void BuildForm()
        {
            Text = "PrintCraft CRM - Login";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(920, 560);
            BackColor = Border;
            MaximizeBox = false;
            MinimizeBox = false;

            var frame = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(1),
                Margin = Padding.Empty,
                BackColor = Border
            };
            frame.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            frame.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));

            frame.Controls.Add(BuildBrandPanel(), 0, 0);
            frame.Controls.Add(BuildSignInPanel(), 1, 0);
            Controls.Add(frame);
            AcceptButton = signInButton;

            Shown += delegate
            {
                usernameTextBox.Focus();
                usernameTextBox.SelectionStart = usernameTextBox.TextLength;
            };
        }

        private Control BuildBrandPanel()
        {
            var brand = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Navy,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
            brand.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Navy };
            var logo = new BrandLogoMark { Location = new Point(30, 20), Size = new Size(48, 48) };
            var brandName = new Label
            {
                Text = "PrintCraft",
                AutoSize = true,
                Location = new Point(90, 21),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold)
            };
            var brandDescriptor = new Label
            {
                Text = "CUSTOMER RELATIONSHIP MANAGEMENT",
                AutoSize = true,
                Location = new Point(92, 54),
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold)
            };
            header.Controls.Add(logo);
            header.Controls.Add(brandName);
            header.Controls.Add(brandDescriptor);
            AttachDragHandler(header);
            AttachDragHandler(logo);
            AttachDragHandler(brandName);
            AttachDragHandler(brandDescriptor);

            var showcase = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Padding = new Padding(30, 0, 24, 0) };
            var headline = new Label
            {
                Text = "Unified Print Operations,\r\nFrom Counter to Press.",
                Location = new Point(30, 55),
                Size = new Size(330, 76),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold)
            };
            var accent = new Panel { BackColor = Orange, Location = new Point(30, 145), Size = new Size(36, 3) };
            showcase.Controls.Add(headline);
            showcase.Controls.Add(accent);
            showcase.Controls.Add(CreateHighlight("Real-time order tracking && POS checkout", 184));
            showcase.Controls.Add(CreateHighlight("Live production queue && FIFO material stock", 240));
            showcase.Controls.Add(CreateHighlight("Multi-branch analytics && executive governance", 296));

            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Padding = new Padding(30, 0, 12, 0) };
            var footerText = new Label
            {
                Text = "PrintCraft Enterprise Suite · v2.6 · Secure Role-Based Access",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 8.5F),
                TextAlign = ContentAlignment.MiddleLeft
            };
            footer.Controls.Add(footerText);

            brand.Controls.Add(header, 0, 0);
            brand.Controls.Add(showcase, 0, 1);
            brand.Controls.Add(footer, 0, 2);
            return brand;
        }

        private Control CreateHighlight(string text, int top)
        {
            var item = new Panel { Location = new Point(30, top), Size = new Size(338, 42), BackColor = Navy };
            var bullet = new Panel { Location = new Point(1, 9), Size = new Size(6, 6), BackColor = Orange };
            var description = new Label
            {
                Text = text,
                Location = new Point(18, 0),
                Size = new Size(310, 38),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9.5F)
            };
            item.Controls.Add(bullet);
            item.Controls.Add(description);
            return item;
        }

        private Control BuildSignInPanel()
        {
            var signInLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.White,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            signInLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            signInLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var topBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            topBar.MouseDown += BeginWindowDrag;
            var close = new Button
            {
                Text = "×",
                Size = new Size(32, 32),
                Location = new Point(0, 6),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Muted,
                Font = new Font("Segoe UI", 16F, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabIndex = 6
            };
            close.FlatAppearance.BorderSize = 0;
            close.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);
            close.FlatAppearance.MouseDownBackColor = Color.FromArgb(226, 232, 240);
            close.Click += delegate { Close(); };
            topBar.Controls.Add(close);
            topBar.Resize += delegate { close.Left = topBar.ClientSize.Width - close.Width - 12; };
            close.Left = topBar.ClientSize.Width - close.Width - 12;

            var body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(42, 0, 42, 0) };
            var fields = BuildSignInFields();
            body.Controls.Add(fields);
            body.Resize += delegate
            {
                fields.Width = body.ClientSize.Width;
                fields.Left = 0;
                fields.Top = Math.Max(0, (body.ClientSize.Height - fields.Height) / 2);
            };

            signInLayout.Controls.Add(topBar, 0, 0);
            signInLayout.Controls.Add(body, 0, 1);
            return signInLayout;
        }

        private TableLayoutPanel BuildSignInFields()
        {
            var fields = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 10,
                Height = 363,
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                BackColor = Color.White,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 13F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));

            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            heading.Controls.Add(new Label
            {
                Text = "Welcome back",
                AutoSize = true,
                Location = new Point(0, 0),
                ForeColor = Navy,
                Font = new Font("Segoe UI", 22F, FontStyle.Bold)
            });
            heading.Controls.Add(new Label
            {
                Text = "Sign in with your assigned staff or administrator credentials.",
                AutoSize = true,
                Location = new Point(2, 39),
                ForeColor = Muted,
                Font = new Font("Segoe UI", 9.5F)
            });

            var usernameLabel = CreateFieldLabel("USERNAME OR WORK EMAIL");
            usernameTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10F),
                MaxLength = 150,
                TabIndex = 0
            };
            SaaSThemeHelper.SetPlaceholder(usernameTextBox, "Enter your username or email...");
            usernameField = CreateFieldHost(usernameTextBox);
            usernameTextBox.Enter += delegate { SetFieldFocus(usernameField, true); };
            usernameTextBox.Leave += delegate { SetFieldFocus(usernameField, false); };

            var passwordLabel = CreateFieldLabel("PASSWORD");
            passwordTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10F),
                MaxLength = 100,
                UseSystemPasswordChar = true,
                TabIndex = 1
            };
            SaaSThemeHelper.SetPlaceholder(passwordTextBox, "Enter your password...");
            passwordField = CreatePasswordHost(passwordTextBox);
            passwordTextBox.Enter += delegate { SetFieldFocus(passwordField, true); };
            passwordTextBox.Leave += delegate { SetFieldFocus(passwordField, passwordField.ContainsFocus); };
            showPasswordButton.Enter += delegate { SetFieldFocus(passwordField, true); };
            showPasswordButton.Leave += delegate { SetFieldFocus(passwordField, passwordField.ContainsFocus); };

            var utilityRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            rememberUsernameCheckBox = new CheckBox
            {
                Text = "Remember username",
                AutoSize = true,
                Location = new Point(0, 7),
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 9F),
                TabIndex = 3
            };
            helpLink = new LinkLabel
            {
                Text = "Need help signing in?",
                AutoSize = true,
                Location = new Point(0, 8),
                LinkColor = Orange,
                ActiveLinkColor = Navy,
                VisitedLinkColor = Orange,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Font = new Font("Segoe UI", 9F),
                TabIndex = 4
            };
            helpLink.LinkClicked += delegate
            {
                helpTip.Visible = !helpTip.Visible;
                helpLink.Text = helpTip.Visible ? "Hide sign-in help" : "Need help signing in?";
            };
            utilityRow.Controls.Add(rememberUsernameCheckBox);
            utilityRow.Controls.Add(helpLink);
            utilityRow.Resize += delegate { helpLink.Left = utilityRow.ClientSize.Width - helpLink.Width; };

            helpTip = new Label
            {
                Text = "Contact your Branch Manager or SuperAdmin to reset your password.",
                Dock = DockStyle.Fill,
                ForeColor = Muted,
                Font = new Font("Segoe UI", 8.5F),
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };

            alertPanel = new RoundedAlertPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(254, 242, 242),
                BorderColor = Color.FromArgb(254, 202, 202),
                Radius = 8,
                Padding = new Padding(10, 4, 10, 4),
                Visible = false
            };
            alertLabel = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 8.5F),
                TextAlign = ContentAlignment.MiddleLeft
            };
            alertPanel.Controls.Add(alertLabel);

            signInButton = new Button
            {
                Text = "Sign in to PrintCraft",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = Navy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabIndex = 5
            };
            signInButton.FlatAppearance.BorderSize = 0;
            signInButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            signInButton.Click += LoginButton_Click;

            fields.Controls.Add(heading, 0, 0);
            fields.Controls.Add(usernameLabel, 0, 1);
            fields.Controls.Add(usernameField, 0, 2);
            fields.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.White }, 0, 3);
            fields.Controls.Add(passwordLabel, 0, 4);
            fields.Controls.Add(passwordField, 0, 5);
            fields.Controls.Add(utilityRow, 0, 6);
            fields.Controls.Add(helpTip, 0, 7);
            fields.Controls.Add(alertPanel, 0, 8);
            fields.Controls.Add(signInButton, 0, 9);

            var rememberedUsername = Properties.Settings.Default.LastSignedInUsername;
            if (!string.IsNullOrWhiteSpace(rememberedUsername))
            {
                usernameTextBox.Text = rememberedUsername;
                rememberUsernameCheckBox.Checked = true;
            }
            return fields;
        }

        private static Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.BottomLeft
            };
        }

        private static Panel CreateFieldHost(Control editor)
        {
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Border, Padding = new Padding(1), Margin = Padding.Empty };
            var surface = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10, 11, 10, 7), Margin = Padding.Empty };
            editor.Dock = DockStyle.Fill;
            surface.Controls.Add(editor);
            host.Controls.Add(surface);
            return host;
        }

        private Panel CreatePasswordHost(Control editor)
        {
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Border, Padding = new Padding(1), Margin = Padding.Empty };
            var surface = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10, 0, 6, 0), Margin = Padding.Empty };
            showPasswordButton = new Button
            {
                Text = "Show",
                Dock = DockStyle.Right,
                Width = 48,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Orange,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabIndex = 2
            };
            showPasswordButton.FlatAppearance.BorderSize = 0;
            showPasswordButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(248, 250, 252);
            showPasswordButton.Click += delegate
            {
                passwordTextBox.UseSystemPasswordChar = !passwordTextBox.UseSystemPasswordChar;
                showPasswordButton.Text = passwordTextBox.UseSystemPasswordChar ? "Show" : "Hide";
                passwordTextBox.Focus();
            };
            editor.Dock = DockStyle.Fill;
            surface.Controls.Add(editor);
            surface.Controls.Add(showPasswordButton);
            host.Controls.Add(surface);
            return host;
        }

        private void SetFieldFocus(Panel field, bool focused)
        {
            if (field != null) field.BackColor = focused ? Navy : Border;
        }

        private void AttachDragHandler(Control control)
        {
            control.MouseDown += BeginWindowDrag;
        }

        private void BeginWindowDrag(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WmNcLButtonDown, new IntPtr(HtCaption), IntPtr.Zero);
        }

        private async void LoginButton_Click(object sender, EventArgs e)
        {
            ClearAlert();
            var enteredUsername = usernameTextBox.Text.Trim();
            var password = passwordTextBox.Text;
            if (string.IsNullOrWhiteSpace(enteredUsername) || string.IsNullOrWhiteSpace(password))
            {
                ShowAlert("Enter your username or work email and password.");
                return;
            }

            signInButton.Enabled = false;
            signInButton.Text = "Signing in...";
            UseWaitCursor = true;
            signInButton.Refresh();

            Form roleForm = null;
            try
            {
                AuthenticationResult result = await authService.AuthenticateAsync(enteredUsername, password);
                if (result.Status != AuthenticationStatus.Succeeded)
                {
                    if (result.Status == AuthenticationStatus.Suspended)
                        ShowAlert("This account is suspended or its branch is inactive. Contact your Branch Manager or SuperAdmin.");
                    else if (result.Status == AuthenticationStatus.SubscriptionInactive)
                        ShowAlert("Your branch subscription is paused or expired. Contact your SuperAdmin for assistance.");
                    else if (result.Status == AuthenticationStatus.TenantSelectionRequired)
                        ShowAlert("These credentials match more than one tenant. Sign in using tenantA\\username, tenantB\\username, or tenantC\\username.");
                    else
                        ShowAlert("We couldn't sign you in with those credentials. Check your username and password.");
                    passwordTextBox.SelectAll();
                    passwordTextBox.Focus();
                    return;
                }

                try
                {
                    int? branchId = result.User.IsNull("BranchId") ? (int?)null : Convert.ToInt32(result.User["BranchId"]);
                    SubscriptionFeatureGate.Initialize(result.Role == "Super Admin" ? "Enterprise" : repository.GetActiveSubscriptionPlan(branchId));
                }
                catch (Exception exception)
                {
                    SubscriptionFeatureGate.Initialize("Starter");
                    MessageBox.Show(this, "The active subscription could not be verified. Starter-level feature availability is in effect; your workspace remains available. " + exception.Message, "Subscription lookup warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                SaveRememberedUsername(Convert.ToString(result.User["Username"]));
                roleForm = CreateRoleForm(result.User, result.Role);
                roleForm.FormClosed += RoleForm_FormClosed;
                Hide();
                roleForm.Show();
                roleForm.Activate();
            }
            catch (Exception exception)
            {
                if (roleForm != null && !roleForm.IsDisposed) roleForm.Close();
                if (!IsDisposed && !Visible) Show();
                ShowAlert("Sign-in could not be completed: " + exception.Message);
            }
            finally
            {
                UseWaitCursor = false;
                if (!IsDisposed)
                {
                    signInButton.Text = "Sign in to PrintCraft";
                    signInButton.Enabled = true;
                }
            }
        }

        private void SaveRememberedUsername(string username)
        {
            try
            {
                Properties.Settings.Default.LastSignedInUsername = rememberUsernameCheckBox.Checked ? username : string.Empty;
                Properties.Settings.Default.Save();
                rememberSettingsWarning = null;
            }
            catch (Exception)
            {
                rememberSettingsWarning = "Your sign-in succeeded, but the username preference could not be saved on this device.";
            }
        }

        private void ShowAlert(string message)
        {
            alertLabel.Text = message;
            alertPanel.Visible = true;
        }

        private void ClearAlert()
        {
            alertLabel.Text = string.Empty;
            alertPanel.Visible = false;
        }

        private void RoleForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (IsDisposed || Disposing || Visible) return;
            passwordTextBox.Clear();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            BringToFront();
            Activate();
            if (!string.IsNullOrEmpty(rememberSettingsWarning)) ShowAlert(rememberSettingsWarning);
            else ClearAlert();
            usernameTextBox.Focus();
        }

        private Form CreateRoleForm(System.Data.DataRow user, string role)
        {
            if (role == "Front Desk") return new FrontDesk.FrontDeskDashboardForm(user, this);
            if (role == "Production") return new Production.ProductionDashboardForm(user, this);
            if (role == "Manager") return new BranchManager.BranchManagerDashboardForm(user, this);
            if (role == "Admin") return new Admin.BiSalesAnalyticsForm(user, this);
            if (role == "Super Admin") return new SuperAdmin.SuperAdminDashboardForm(user, this);
            throw new InvalidOperationException("The account role is not supported.");
        }

        private static GraphicsPath RoundedPath(Rectangle rect, int radius)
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

        private sealed class RoundedAlertPanel : Panel
        {
            public int Radius { get; set; }
            public Color BorderColor { get; set; }

            public RoundedAlertPanel()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = LoginForm.RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Radius))
                using (var brush = new SolidBrush(BackColor)) e.Graphics.FillPath(brush, path);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = LoginForm.RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Radius))
                using (var pen = new Pen(BorderColor, 1)) e.Graphics.DrawPath(pen, path);
            }
        }
    }
}
