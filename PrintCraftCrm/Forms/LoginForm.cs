using System;
using System.Drawing;
using System.Windows.Forms;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms
{
    public class LoginForm : Form
    {
        private readonly FrontDeskRepository repository;
        private TextBox usernameTextBox;
        private TextBox passwordTextBox;
        private Label errorLabel;

        public LoginForm()
        {
            repository = new FrontDeskRepository();
            BuildForm();
        }

        private void BuildForm()
        {
            Text = "PrintCraft CRM - Login";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(420, 400);
            Size = new Size(480, 430);
            BackColor = Color.FromArgb(245, 247, 251);
            Font = new Font("Segoe UI", 9F);

            var card = new Panel
            {
                Width = 350,
                Height = 315,
                BackColor = Color.White,
                Anchor = AnchorStyles.None,
                Padding = new Padding(30)
            };
            Controls.Add(card);
            card.Left = (ClientSize.Width - card.Width) / 2;
            card.Top = (ClientSize.Height - card.Height) / 2;
            Resize += delegate { card.Left = (ClientSize.Width - card.Width) / 2; card.Top = (ClientSize.Height - card.Height) / 2; };

            var title = new Label { Text = "PrintCraft CRM", Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.FromArgb(27, 45, 80), AutoSize = true, Location = new Point(30, 25) };
            var subtitle = new Label { Text = "Front Desk Workspace", ForeColor = Color.FromArgb(100, 112, 132), AutoSize = true, Location = new Point(32, 63) };
            card.Controls.Add(title);
            card.Controls.Add(subtitle);

            card.Controls.Add(new Label { Text = "Username", AutoSize = true, Location = new Point(32, 105), ForeColor = Color.FromArgb(60, 70, 90) });
            usernameTextBox = new TextBox { Width = 285, Location = new Point(30, 125), Font = new Font("Segoe UI", 10F) };
            card.Controls.Add(usernameTextBox);
            card.Controls.Add(new Label { Text = "Password", AutoSize = true, Location = new Point(32, 165), ForeColor = Color.FromArgb(60, 70, 90) });
            passwordTextBox = new TextBox { Width = 285, Location = new Point(30, 185), PasswordChar = '*', Font = new Font("Segoe UI", 10F) };
            card.Controls.Add(passwordTextBox);

            var hint = new Label { Text = "Demo: frontdesk / 1234", AutoSize = true, ForeColor = Color.FromArgb(100, 112, 132), Location = new Point(32, 220) };
            card.Controls.Add(hint);
            errorLabel = new Label { AutoSize = false, Width = 285, Height = 22, ForeColor = Color.FromArgb(190, 55, 55), Location = new Point(30, 244) };
            card.Controls.Add(errorLabel);

            var loginButton = new Button { Text = "Login", Width = 285, Height = 36, Location = new Point(30, 267), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(38, 104, 190), ForeColor = Color.White, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Cursor = Cursors.Hand };
            loginButton.FlatAppearance.BorderSize = 0;
            loginButton.Click += LoginButton_Click;
            card.Controls.Add(loginButton);
            AcceptButton = loginButton;
            usernameTextBox.Focus();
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

                Hide();
                using (var mainForm = new MainFrontDeskForm(result.Rows[0]["FullName"].ToString()))
                {
                    mainForm.ShowDialog(this);
                }
                Close();
            }
            catch (Exception ex)
            {
                errorLabel.Text = "Local database unavailable.";
                MessageBox.Show(ex.Message, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
