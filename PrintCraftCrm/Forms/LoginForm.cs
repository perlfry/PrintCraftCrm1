using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms
{
    public class LoginForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Blue = Color.FromArgb(30, 58, 138);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private readonly FrontDeskRepository repository;
        private TextBox usernameTextBox;
        private TextBox passwordTextBox;
        private Label errorLabel;
        private static readonly string[] DemoAccounts =
        {
            "frontdesk / 1234  -  Front Desk",
            "production / 1234  -  Production",
            "manager / 1234  -  Branch Manager",
            "admin / 1234  -  Admin",
            "superadmin / 1234  -  Super Admin"
        };

        public LoginForm()
        {
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9.5F);
            repository = new FrontDeskRepository();
            BuildForm();
        }

        private void BuildForm()
        {
            Text = "PrintCraft CRM - Login";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(540, 650);
            Size = new Size(600, 700);
            BackColor = Color.FromArgb(248, 250, 252);

            var card = new RoundedPanel { Width = 420, Height = 590, BackColor = Color.White, BorderColor = Color.FromArgb(226, 232, 240), Radius = 16, Anchor = AnchorStyles.None, Padding = new Padding(34) };
            Controls.Add(card);
            CenterCard(card);
            Resize += delegate { CenterCard(card); };

            var badge = new BrandLogoMark { Location = new Point(36, 34), Size = new Size(48, 48) };
            card.Controls.Add(badge);
            card.Controls.Add(new Label { Text = "PrintCraft", AutoSize = true, Location = new Point(96, 36), ForeColor = Navy, Font = new Font("Segoe UI", 17F, FontStyle.Bold) });
            card.Controls.Add(new Label { Text = "CUSTOMER RELATIONSHIP MANAGEMENT", AutoSize = true, Location = new Point(98, 65), ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });

            card.Controls.Add(new Label { Text = "Welcome back", AutoSize = true, Location = new Point(36, 112), ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold) });
            card.Controls.Add(new Label { Text = "Sign in to your role-based workspace.", AutoSize = true, Location = new Point(38, 151), ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 9.5F) });

            card.Controls.Add(new Label { Text = "USERNAME", AutoSize = true, Location = new Point(38, 207), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            usernameTextBox = new TextBox { Width = 340, Height = 34, Location = new Point(36, 228), Font = new Font("Segoe UI", 10F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 50 };
            card.Controls.Add(usernameTextBox);
            card.Controls.Add(new Label { Text = "PASSWORD", AutoSize = true, Location = new Point(38, 278), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            passwordTextBox = new TextBox { Width = 340, Height = 34, Location = new Point(36, 299), UseSystemPasswordChar = true, Font = new Font("Segoe UI", 10F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 100 };
            card.Controls.Add(passwordTextBox);

            var hint = new Label { Text = "DEMO ACCOUNTS  (password: 1234)\r\n" + string.Join("\r\n", DemoAccounts), AutoSize = false, Width = 340, Height = 82, ForeColor = Color.FromArgb(100, 116, 139), Location = new Point(38, 343), Font = new Font("Segoe UI", 8F) };
            card.Controls.Add(hint);
            errorLabel = new Label { AutoSize = false, Width = 340, Height = 24, ForeColor = Color.FromArgb(185, 28, 28), Location = new Point(36, 430), Font = new Font("Segoe UI", 8.5F) };
            card.Controls.Add(errorLabel);

            var loginButton = new Button { Text = "Sign in to PrintCraft", Width = 340, Height = 42, Location = new Point(36, 462), FlatStyle = FlatStyle.Flat, BackColor = Blue, ForeColor = Color.White, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Cursor = Cursors.Hand };
            loginButton.FlatAppearance.BorderSize = 0;
            loginButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 64, 175);
            loginButton.Click += LoginButton_Click;
            card.Controls.Add(loginButton);
            card.Controls.Add(new Panel { BackColor = Orange, Width = 42, Height = 3, Location = new Point(38, 520) });
            AcceptButton = loginButton;
            usernameTextBox.Focus();
        }

        private void CenterCard(Control card)
        {
            card.Left = Math.Max(0, (ClientSize.Width - card.Width) / 2);
            card.Top = Math.Max(0, (ClientSize.Height - card.Height) / 2);
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            errorLabel.Text = string.Empty;
            if (string.IsNullOrWhiteSpace(usernameTextBox.Text) || string.IsNullOrWhiteSpace(passwordTextBox.Text))
            {
                errorLabel.Text = "Enter your username and password.";
                return;
            }

            try
            {
                var result = repository.GetStaffUser(usernameTextBox.Text.Trim(), passwordTextBox.Text);
                if (result.Rows.Count == 0)
                {
                    errorLabel.Text = "Invalid username or password.";
                    passwordTextBox.SelectAll();
                    passwordTextBox.Focus();
                    return;
                }

                var user = result.Rows[0];
                var role = NormalizeRole(Convert.ToString(user["Role"]));
                if (role == null)
                {
                    errorLabel.Text = "This account has no supported workspace role.";
                    return;
                }

                repository.LogSuccessfulLogin(Convert.ToString(user["Username"]), role);
                Hide();
                using (var roleForm = CreateRoleForm(user, role))
                {
                    roleForm.ShowDialog(this);
                }
                if (!IsDisposed)
                {
                    passwordTextBox.Clear();
                    Show();
                    Activate();
                    usernameTextBox.Focus();
                }
            }
            catch (Exception ex)
            {
                errorLabel.Text = "Local database unavailable.";
                MessageBox.Show(ex.Message, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Form CreateRoleForm(System.Data.DataRow user, string role)
        {
            if (role == "Front Desk") return new MainFrontDeskForm(user);
            if (role == "Production") return new MainProductionForm(user);
            if (role == "Manager") return new MainManagerForm(user);
            if (role == "Admin") return new MainAdminForm(user);
            if (role == "Super Admin") return new MainSuperAdminForm(user);
            throw new InvalidOperationException("The account role is not supported.");
        }

        private static string NormalizeRole(string role)
        {
            var normalized = (role ?? string.Empty).Replace(" ", string.Empty).ToLowerInvariant();
            if (normalized == "frontdesk") return "Front Desk";
            if (normalized == "production") return "Production";
            if (normalized == "manager") return "Manager";
            if (normalized == "admin") return "Admin";
            if (normalized == "superadmin") return "Super Admin";
            return null;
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

        private sealed class RoundedPanel : Panel
        {
            public int Radius { get; set; }
            public Color BorderColor { get; set; }
            public RoundedPanel() { DoubleBuffered = true; }
            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Radius))
                using (var brush = new SolidBrush(BackColor)) e.Graphics.FillPath(brush, path);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Radius))
                using (var pen = new Pen(BorderColor, 1)) e.Graphics.DrawPath(pen, path);
            }
        }
    }
}
