using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using PrintCraftCrm.Data;
using PrintCraftCrm.Services;

namespace PrintCraftCrm.Forms
{
    public class RoleWorkspaceForm : Form
    {
        private static readonly Color Navy = Color.FromArgb(15, 23, 42);
        private static readonly Color Blue = Color.FromArgb(30, 58, 138);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);
        private static readonly Color Canvas = Color.FromArgb(248, 250, 252);
        private static readonly Color Border = Color.FromArgb(226, 232, 240);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color SubtleBorder = Color.FromArgb(203, 213, 225);
        private static readonly Color GridSelection = Color.FromArgb(239, 246, 255);
        private static readonly Color GridDivider = Color.FromArgb(241, 245, 249);
        private readonly FrontDeskRepository repository;
        private readonly string staffName;
        private readonly string username;
        private readonly string roleName;
        private readonly int currentStaffUserId;
        private readonly int currentBranchId;
        private readonly string currentBranchName;
        private Panel contentPanel;
        private Panel pageHostPanel;
        private Panel moduleHeader;
        private FlowLayoutPanel moduleToolbar;
        private Label pageTitle;
        private Button activeNavButton;
        private readonly System.Collections.Generic.List<Button> navigationButtons = new System.Collections.Generic.List<Button>();
        private DataGridView grid;
        private TextBox searchBox;
        private ComboBox filterBox;
        private DataTable gridDataSource;
        private string filterField;
        private bool updatingFilter;
        private int selectedId;
        private bool loadingSelection;
        private Label clientTotalMetric, clientActiveMetric, clientNewMetric;
        private DataTable inquiryViewData;
        private Panel inquiryContentHost;
        private ComboBox inquiryCategoryFilter, inquiryDateFilter;
        private TextBox inquirySearchBox;
        private DataGridView inquiryListGrid;
        private TextBox orderSearchBox;
        private ComboBox orderServiceFilter, orderDueFilter;
        private DataGridView orderQueueGrid;
        private Panel orderQueueHost;
        private Label[] orderMetricValues;
        private Label orderQueueFooter;
        private Button[] orderStatusTabs;
        private FlowLayoutPanel invoiceStatusTabs;
        private string orderStatusFilter = "All orders";
        private DataTable orderQueueData;
        private DataRow selectedOrder;
        private int preferredOrderClientId;
        private Label[] inquiryMetricValues;
        private Button inquiryBoardButton, inquiryListButton, inquiryEditButton, inquiryConvertButton, inquiryArchiveButton;
        private DataRow selectedEnquiry;
        private bool inquiryListView;
        private DataTable productionTickets;
        private TextBox productionSearch;
        private ComboBox productionEquipmentFilter;
        private DataGridView productionGrid, productionDashboardGrid, productionHoldGrid, productionEquipmentGrid, productionNotificationsGrid;
        private Panel productionTabs;
        private FlowLayoutPanel productionTabFlow;
        private string productionStatusFilter = "All";
        private bool productionDueTodayOnly;
        private DataTable productionEquipmentRows;
        private FlowLayoutPanel productionDashboardEquipmentList, productionLoadEquipmentList;
        private TextBox productionWorkspaceArtwork, productionWorkspaceNotes, productionNotificationSearch, productionNotificationMessage;
        private ComboBox productionWorkspaceEquipment, productionWorkspaceStatus, productionNotificationTicket;
        private Label productionWorkspaceTicketLabel, productionWorkspaceSpecsLabel;
        private StatusPill productionWorkspaceStatusPill;
        private int selectedProductionTicketId;
        private bool loadingProductionSelection;
        private System.Windows.Forms.Timer managerOverviewTimer;
        private DataGridView managerQueueGrid, managerStaffGrid, managerStockGrid, managerEquipmentGrid, managerOverrideGrid, managerEscalationGrid, managerReportGrid;
        private DataGridView managerDashboardOverridesGrid, managerWeeklyPerformanceGrid;
        private TextBox managerStaffSearch, managerOverrideSearch, managerEscalationSearch, managerEscalationNotes;
        private TextBox managerMaterialSearch, managerMaterialReference, managerMaterialReason, managerAdjustmentUnit;
        private ComboBox managerMaterialCategory, managerStockMovement;
        private NumericUpDown managerAdjustmentQuantity;
        private DataGridView managerStockHistoryGrid;
        private Label managerSelectedMaterialName, managerStockAlert;
        private StatusPill managerSelectedMaterialStatus;
        private string managerStockTab = "All materials";
        private bool loadingManagerStockSelection;
        private ComboBox managerEscalationOwner;
        private ComboBox managerMachineStatus;
        private int selectedManagerEscalationId;
        private int selectedManagerEscalationOrderId;
        private string selectedManagerEscalationEmail = string.Empty;
        private Button[] managerEscalationTabs;
        private string managerEscalationTab = "Open";
        private Label[] managerOverviewValues;
        private Label managerOverviewRefreshStatus, managerEscalationSubject, managerEscalationClient, managerEscalationMessage, managerEscalationActivity;
        private Label managerDashboardPendingCount, managerOverviewSalesDeltaLabel, managerOverviewGoalSummary;
        private DateTimePicker managerOverviewDate;
        private Panel managerOverviewSalesChart;
        private DataTable _currentReportTable;
        private int _printRowIndex;
        private int _printPageNumber = 1;
        private ComboBox managerStaffStatusFilter;
        private Label managerStaffDetailName, managerStaffDetailRole, managerStaffCompleted, managerStaffOnTime, managerStaffAverage, managerStaffFastest, managerStaffRework, managerStaffLatestNote;
        private StatusPill managerStaffDetailStatus;
        private Button[] managerStaffRoleTabs;
        private string managerStaffRoleTab = "All Staff";
        private int selectedManagerStaffId;
        private DataGridView managerDowntimeGrid;
        private Label managerDowntimeMachine, managerDowntimeStatus, managerDowntimeIssue, managerDowntimeTimeline;
        private Button[] managerDowntimeTabs;
        private string managerDowntimeTab = "All incidents";
        private ComboBox managerOverrideTypeFilter;
        private Button[] managerOverrideTabs;
        private string managerOverrideStatus = "Pending";
        private int selectedManagerOverrideId;
        private Label managerOverrideDetailHeader, managerOverrideDetailAmount, managerOverrideDetailContext, managerOverrideDetailReason, managerOverrideDetailNote;
        private ComboBox managerReportType;
        private ComboBox managerReportDateRange, managerReportCompare;
        private Label managerReportPreviewSummary;
        private DataGridView superAdminGrid, superAdminAuditGrid;
        private ComboBox superAdminAuditRole, superAdminAuditModule;
        private TextBox superAdminAuditSearch;
        private DateTimePicker superAdminAuditFrom, superAdminAuditTo;
        private Label[] superAdminOverviewValues;
        private Label superAdminHealthStatus;
        private string superAdminIntegrityStatus = "Not run";
        private int selectedSuperAdminRecordId;
        private ComboBox adminBiBranchFilter, adminBiDateFilter, adminExecutiveReportTypeFilter;
        private DataTable adminBiBranchRows;
        private Label[] adminBiMetricValues;
        private Label[] adminBiMetricTitles, adminBiMetricDetails;
        private Label[] adminBiMetricBadges;
        private Panel[] adminBiChartPanels;
        private DataGridView adminBiRetentionGrid;

        private TextBox clientFirst, clientMiddle, clientLast, clientCompany, clientPhone, clientEmail, clientAddress;
        private NumericUpDown clientPoints;
        private TextBox clientSearchBox;
        private ComboBox clientDirectoryFilter;
        private Button clientEditButton, clientArchiveButton, clientOrderButton, clientHistoryButton;
        private Label clientProfileName, clientProfileCode, clientProfileType, clientProfileStatus, clientProfileSince, clientProfileEmail, clientProfilePhone, clientProfileAddress, clientProfileLoyalty;
        private ComboBox enquiryClient, enquiryCategory, enquiryMaterial, enquirySpecifications, enquiryQuantity, enquiryStatus;
        private ComboBox enquiryArchiveView;
        private Button enquiryArchiveButton;
        private NumericUpDown enquiryCost;
        private DateTimePicker enquiryFollowUp;
        private ComboBox orderClient, orderMaterial, orderService, orderStatus;
        private NumericUpDown orderWidth, orderHeight, orderQuantity, orderDiscount;
        private DateTimePicker orderDueDate;
        private TextBox orderArtwork;
        private Label orderStock, orderSubtotal, orderTotal;
        private ComboBox paymentOrder, paymentMethod;
        private TextBox paymentPromo;
        private FlowLayoutPanel paymentMethodButtons;
        private NumericUpDown paymentLoyalty;
        private TextBox paymentAmount;
        private Label paymentClient, paymentPromoDiscount, paymentLoyaltyDiscount, paymentNet, paymentChange, paymentBalance;
        private Label paymentInvoiceCode, paymentInvoiceClient, paymentInvoiceTicket, paymentAlreadyPaid;
        private StatusPill paymentInvoiceStatus;
        private Label[] paymentMetricValues;
        private ComboBox feedbackClient, feedbackTicket, feedbackType, feedbackStatus;
        private TextBox feedbackSubject, feedbackMessage;
        private Label[] feedbackMetricValues;
        private Label feedbackDetailCode, feedbackDetailSubject, feedbackDetailMeta;
        private TextBox feedbackDetailMessage, feedbackDetailConcern;
        private StatusPill feedbackDetailStatus;
        private TextBox feedbackNote;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, string text);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendWindowMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        private const int WmNcLButtonDown = 0x00A1;
        private static readonly IntPtr HtCaption = new IntPtr(2);

        public RoleWorkspaceForm(DataRow user, string expectedRole)
            : this(Convert.ToString(user["FullName"]), Convert.ToString(user["Username"]), expectedRole, Convert.ToInt32(user["StaffUserId"]))
        {
            if (NormalizeWorkspaceRole(Convert.ToString(user["Role"])) != expectedRole) throw new InvalidOperationException("The authenticated account role does not match this workspace.");
        }

        protected RoleWorkspaceForm(string loggedInStaffName, string loggedInUsername, string loggedInRole)
            : this(loggedInStaffName, loggedInUsername, loggedInRole, 0)
        {
        }

        protected RoleWorkspaceForm(string loggedInStaffName, string loggedInUsername, string loggedInRole, int loggedInStaffUserId)
        {
            staffName = Regex.Replace((loggedInStaffName ?? string.Empty).Trim(), @"\s+", " ");
            if (string.IsNullOrWhiteSpace(staffName)) staffName = "Front Desk";
            username = string.IsNullOrWhiteSpace(loggedInUsername) ? staffName : loggedInUsername.Trim();
            roleName = NormalizeWorkspaceRole(loggedInRole);
            currentStaffUserId = loggedInStaffUserId;
            repository = new FrontDeskRepository();
            if (roleName == "Manager")
            {
                currentBranchId = repository.GetManagerBranchId(username);
                currentBranchName = repository.GetManagerBranchName(currentBranchId);
            }
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9.5F);
            Text = "PrintCraft CRM | " + roleName;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1080, 720);
            BackColor = Canvas;
            BuildShell();
            DisableMnemonics(this);
            if (roleName == "Front Desk") ShowDashboard();
            else if (roleName == "Production") ShowProductionDashboard();
            else ShowRolePage(GetRoleNavigation(roleName)[0]);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (managerOverviewTimer != null)
            {
                managerOverviewTimer.Stop();
                managerOverviewTimer.Dispose();
                managerOverviewTimer = null;
            }
            base.OnFormClosed(e);
        }

        protected RoleWorkspaceForm(DataRow user) : this(user, NormalizeWorkspaceRole(Convert.ToString(user["Role"]))) { }

        private void BuildShell()
        {
            Controls.Clear();
            var rootLayout = new TableLayoutPanel { Name = "rootLayout", Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, roleName == "Admin" || roleName == "Production" || roleName == "Manager" ? 220F : 240F));
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var sidebarPanel = new Panel { Name = "sidebarPanel", Dock = DockStyle.Fill, BackColor = Navy, Padding = Padding.Empty, Margin = Padding.Empty };
            var sidebarLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Navy, Margin = Padding.Empty, Padding = Padding.Empty };
            sidebarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            sidebarPanel.Controls.Add(sidebarLayout);

            var brandHeader = new Panel { Dock = DockStyle.Fill, Height = 84, Padding = new Padding(16, 20, 16, 10), BackColor = Navy, Margin = Padding.Empty };
            brandHeader.Controls.Add(new BrandLogoMark { Location = new Point(16, 20), Size = new Size(40, 40) });
            brandHeader.Controls.Add(new Label { Text = "PrintCraft", AutoSize = false, Location = new Point(66, 20), Size = new Size(158, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft });
            brandHeader.Controls.Add(new Label { Text = roleName == "Manager" ? "Branch operations" : "Enterprise operations", AutoSize = false, Location = new Point(67, 43), Size = new Size(158, 20), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F), BackColor = Color.Transparent, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true });

            var workspace = new Label { Text = roleName == "Manager" ? "MANAGEMENT" : roleName == "Admin" ? "ADMINISTRATION" : "WORKSPACE", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Padding = new Padding(16, 8, 0, 8), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Navy, Padding = new Padding(8, 0, 8, 0), Margin = Padding.Empty };
            if (roleName == "Front Desk")
            {
                AddNavButton(nav, "Dashboard", ShowDashboard);
                AddNavButton(nav, "Client Profiles", ShowClients);
                AddNavButton(nav, "Inquiries & Quotes", ShowEnquiries);
                AddNavButton(nav, "Print Orders", ShowOrders);
                AddNavButton(nav, "Invoices & Payments", ShowPayments);
                AddNavButton(nav, "Feedback & Complaints", ShowFeedback);
            }
            else if (roleName == "Production")
            {
                AddNavButton(nav, "Dashboard", ShowProductionDashboard);
                AddNavButton(nav, "Job Queue & Tickets", ShowProductionTickets);
                AddNavButton(nav, "Equipment & File Holds", ShowProductionEquipmentAndHolds);
                AddNavButton(nav, "Customer Notifications", ShowProductionNotifications);
            }
            else
            {
                foreach (var page in GetRoleNavigation(roleName))
                {
                    var targetPage = page;
                    AddNavButton(nav, targetPage, delegate { ShowRolePage(targetPage); });
                }
            }

            nav.Resize += delegate { foreach (Control button in nav.Controls) button.Width = Math.Max(150, nav.ClientSize.Width - 16); };
            var sideFooter = new Label { Text = roleName == "Manager" ? "PRINTCRAFT / " + currentBranchName.ToUpperInvariant() + "\nManager workspace" : roleName == "Admin" ? "PRINTCRAFT / ALL BRANCHES\nAdministrator workspace" : "PRINTCRAFT / " + roleName.ToUpperInvariant() + "\n" + roleName + " workspace", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 8, 0), UseMnemonic = false, BackColor = Navy, Margin = Padding.Empty };
            sidebarLayout.Controls.Add(brandHeader, 0, 0);
            sidebarLayout.Controls.Add(workspace, 0, 1);
            sidebarLayout.Controls.Add(nav, 0, 2);
            sidebarLayout.Controls.Add(sideFooter, 0, 3);

            var rightShell = new TableLayoutPanel { Name = "rightShell", Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Canvas };
            rightShell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            rightShell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var topHeaderBar = new Panel { Name = "topHeaderBar", Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(20, 0, 20, 0), Margin = Padding.Empty };
            var userBadgeHeight = roleName == "Front Desk" || roleName == "Production" || roleName == "Manager" || roleName == "Admin" ? 34 : 36;
            var userBadgeTop = (64 - userBadgeHeight) / 2;
            var normalizedStaffName = Regex.Replace((staffName ?? string.Empty).Trim(), @"\s+", " ");
            var badgeRole = roleName == "Manager" ? "Branch Manager" : roleName;
            var operatorName = string.IsNullOrWhiteSpace(normalizedStaffName) ? badgeRole : normalizedStaffName + " · " + badgeRole;
            var operatorBadge = new RoundedPanel { Size = new Size(roleName == "Production" ? 124 : 258, userBadgeHeight), Radius = 18, BackColor = Color.FromArgb(30, 41, 59), BorderColor = Color.FromArgb(51, 65, 85), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, userBadgeTop) };
            operatorBadge.Controls.Add(new Label { Text = operatorName, Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(8, 0, 8, 0), UseMnemonic = false });
            var signOut = new Button { Text = "Sign Out", Size = new Size(88, userBadgeHeight), Location = new Point(0, userBadgeTop), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand };
            signOut.FlatAppearance.BorderColor = Border;
            signOut.FlatAppearance.BorderSize = 1;
            signOut.Click += delegate { Close(); };
            var minimize = CreateWindowButton("—", false);
            var close = CreateWindowButton("×", true);
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            close.Click += delegate { Close(); };
            var dateLabel = new Label { Text = DateTime.Now.ToString("dddd, dd MMM yyyy").ToUpperInvariant() + "  |  PrintCraft - " + (roleName == "Manager" ? currentBranchName : "Main Branch"), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 23), UseMnemonic = false };
            topHeaderBar.Controls.Add(operatorBadge);
            topHeaderBar.Controls.Add(signOut);
            topHeaderBar.Controls.Add(minimize);
            topHeaderBar.Controls.Add(close);
            topHeaderBar.Controls.Add(dateLabel);
            AttachWindowDrag(topHeaderBar);
            AttachWindowDrag(dateLabel);
            AttachWindowDrag(operatorBadge);
            AttachWindowDrag(operatorBadge.Controls[0]);
            topHeaderBar.Resize += delegate
            {
                close.Left = topHeaderBar.ClientSize.Width - close.Width - 20;
                minimize.Left = close.Left - minimize.Width - 4;
                signOut.Left = minimize.Left - signOut.Width - 10;
                operatorBadge.Left = signOut.Left - operatorBadge.Width - 10;
                dateLabel.Left = Math.Max(20, operatorBadge.Left - dateLabel.Width - 24);
            };
            pageHostPanel = new Panel { Name = "pageHostPanel", Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(24), Margin = Padding.Empty };
            rightShell.Controls.Add(topHeaderBar, 0, 0);
            rightShell.Controls.Add(pageHostPanel, 0, 1);
            rootLayout.Controls.Add(sidebarPanel, 0, 0);
            rootLayout.Controls.Add(rightShell, 1, 0);
            Controls.Add(rootLayout);
        }

        private static Button CreateWindowButton(string text, bool close)
        {
            var button = new Button { Text = text, Size = new Size(28, 28), Location = new Point(0, 18), Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = close ? Color.FromArgb(185, 28, 28) : Muted, Font = new Font("Segoe UI", close ? 13F : 12F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false, Margin = Padding.Empty };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = close ? Color.FromArgb(254, 226, 226) : Color.FromArgb(241, 245, 249);
            return button;
        }

        private void AttachWindowDrag(Control control)
        {
            if (control == null) return;
            control.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left || WindowState != FormWindowState.Normal) return;
                ReleaseCapture();
                SendWindowMessage(Handle, WmNcLButtonDown, HtCaption, IntPtr.Zero);
            };
        }

        private static void DisableMnemonics(Control control)
        {
            if (control == null) return;
            var label = control as Label;
            if (label != null) label.UseMnemonic = false;
            var button = control as Button;
            if (button != null) button.UseMnemonic = false;
            control.ControlAdded -= MnemonicSafeControlAdded;
            control.ControlAdded += MnemonicSafeControlAdded;
            foreach (Control child in control.Controls) DisableMnemonics(child);
        }

        private static void MnemonicSafeControlAdded(object sender, ControlEventArgs e)
        {
            DisableMnemonics(e.Control);
        }

        private void AddNavButton(Control parent, string text, Action action)
        {
            var button = new Button { Text = text, Width = parent.ClientSize.Width - 16, Height = 42, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 6, 0), Margin = new Padding(0, 2, 0, 2), FlatStyle = FlatStyle.Flat, BackColor = Navy, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand, Tag = action, UseMnemonic = false };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            button.Paint += NavButton_Paint;
            button.Click += delegate { Navigate(action); };
            navigationButtons.Add(button);
            parent.Controls.Add(button);
            if (activeNavButton == null)
            {
                activeNavButton = button;
                button.Invalidate();
            }
        }

        private void NavigateToWorkspace(string destination)
        {
            foreach (var button in navigationButtons)
            {
                if (button == null || button.IsDisposed) continue;
                var text = button.Text.Trim();
                if (text.EndsWith(destination, StringComparison.OrdinalIgnoreCase))
                {
                    button.PerformClick();
                    return;
                }
            }
            throw new InvalidOperationException("The workspace navigation target '" + destination + "' is unavailable for " + roleName + ".");
        }

        private void Navigate(Action action)
        {
            foreach (var button in navigationButtons)
            {
                if (Equals(button.Tag, action))
                {
                    if (activeNavButton != null) activeNavButton.Invalidate();
                    activeNavButton = button;
                    activeNavButton.Invalidate();
                    break;
                }
            }

            try
            {
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Visible = true;
                action();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The selected page could not be opened. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                {
                    if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                    Visible = true;
                    BringToFront();
                    Activate();
                }
            }
        }

        private void NavButton_Paint(object sender, PaintEventArgs e)
        {
            var button = (Button)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(2, 2, button.Width - 5, button.Height - 5);
            using (var path = RoundedPath(rect, 9))
            using (var brush = new SolidBrush(button == activeNavButton ? Blue : button.BackColor))
            {
                e.Graphics.FillPath(brush, path);
                if (button == activeNavButton)
                {
                    using (var accent = new SolidBrush(Orange)) e.Graphics.FillRectangle(accent, rect.X, rect.Y + 7, 4, rect.Height - 14);
                }
            }
            TextRenderer.DrawText(e.Graphics, button.Text, button.Font, new Rectangle(14, 0, button.Width - 22, button.Height), button.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void ClearPage(string title)
        {
            if (managerOverviewTimer != null)
            {
                managerOverviewTimer.Stop();
                managerOverviewTimer.Dispose();
                managerOverviewTimer = null;
            }
            managerQueueGrid = managerStaffGrid = managerStockGrid = managerEquipmentGrid = managerOverrideGrid = managerEscalationGrid = managerReportGrid = managerWeeklyPerformanceGrid = null;
            managerStaffSearch = managerOverrideSearch = managerEscalationSearch = managerEscalationNotes = null;
            managerEscalationOwner = null;
            managerMachineStatus = managerReportType = null;
            adminExecutiveReportTypeFilter = null;
            invoiceStatusTabs = null;
            managerMaterialSearch = managerMaterialReference = managerMaterialReason = managerAdjustmentUnit = null;
            managerMaterialCategory = managerStockMovement = managerStaffStatusFilter = managerOverrideTypeFilter = managerReportDateRange = managerReportCompare = null;
            managerStockHistoryGrid = managerDowntimeGrid = null;
            managerStaffRoleTabs = managerDowntimeTabs = managerOverrideTabs = managerEscalationTabs = null;
            managerStaffDetailStatus = null;
            managerStaffDetailName = managerStaffDetailRole = managerStaffCompleted = managerStaffOnTime = managerStaffAverage = managerStaffFastest = managerStaffRework = managerStaffLatestNote = null;
            managerSelectedMaterialName = managerStockAlert = null;
            managerSelectedMaterialStatus = null;
            managerOverrideDetailHeader = managerOverrideDetailAmount = managerOverrideDetailContext = managerOverrideDetailReason = managerOverrideDetailNote = null;
            managerDowntimeMachine = managerDowntimeStatus = managerDowntimeIssue = managerDowntimeTimeline = managerReportPreviewSummary = null;
            managerAdjustmentQuantity = null; managerOverviewDate = null; managerOverviewSalesChart = null; managerDashboardOverridesGrid = managerWeeklyPerformanceGrid = null;
            _currentReportTable = null;
            _printRowIndex = 0;
            _printPageNumber = 1;
            selectedManagerEscalationId = selectedManagerStaffId = selectedManagerOverrideId = selectedManagerEscalationOrderId = 0; selectedManagerEscalationEmail = string.Empty;
            managerOverviewValues = null; managerOverviewRefreshStatus = null;
            managerEscalationSubject = managerEscalationClient = managerEscalationMessage = managerEscalationActivity = null;
            adminBiBranchFilter = adminBiDateFilter = adminExecutiveReportTypeFilter = null; adminBiBranchRows = null;
            adminBiMetricValues = null; adminBiMetricTitles = adminBiMetricDetails = adminBiMetricBadges = null; adminBiChartPanels = null; adminBiRetentionGrid = null;
            superAdminGrid = superAdminAuditGrid = null; superAdminAuditRole = superAdminAuditModule = null; superAdminAuditSearch = null;
            superAdminAuditFrom = superAdminAuditTo = null; superAdminOverviewValues = null; superAdminHealthStatus = null; selectedSuperAdminRecordId = 0;
            loadingSelection = true;
            enquiryArchiveButton = null;
            enquiryUpdateButton = null;
            enquiryConvertButton = null;
            clientEditButton = null;
            clientArchiveButton = null;
            clientOrderButton = null;
            clientHistoryButton = null;
            clientProfileName = null;
            clientProfileCode = null;
            clientProfileType = null;
            clientProfileStatus = null;
            clientProfileSince = null;
            clientProfileEmail = null;
            clientProfilePhone = null;
            clientProfileAddress = null;
            clientProfileLoyalty = null;
            clientCountLabel = null;
            clientTotalMetric = null; clientActiveMetric = null; clientNewMetric = null;
            clientSearchBox = null;
            clientDirectoryFilter = null;
            clientFirst = clientMiddle = null; clientLast = null; clientCompany = null; clientPhone = null; clientEmail = null; clientAddress = null; clientPoints = null;
            enquiryClient = null; enquiryCategory = null; enquiryMaterial = null; enquirySpecifications = null; enquiryQuantity = null; enquiryStatus = null; enquiryArchiveView = null; enquiryCost = null; enquiryFollowUp = null;
            inquiryContentHost = null; inquiryCategoryFilter = null; inquiryDateFilter = null; inquirySearchBox = null; inquiryListGrid = null; inquiryMetricValues = null; inquiryBoardButton = null; inquiryListButton = null; inquiryEditButton = null; inquiryConvertButton = null; inquiryArchiveButton = null; inquiryViewData = null; selectedEnquiry = null;
            orderClient = orderMaterial = orderService = null; orderStatus = null; orderWidth = null; orderHeight = null; orderQuantity = null; orderDiscount = null; orderDueDate = null; orderArtwork = null; orderStock = null; orderSubtotal = null; orderTotal = null;
            orderSearchBox = null; orderServiceFilter = null; orderDueFilter = null; orderQueueGrid = null; orderQueueHost = null; orderMetricValues = null; orderQueueFooter = null; orderStatusTabs = null; orderQueueData = null; selectedOrder = null;
            paymentOrder = null; paymentPromo = null; paymentMethod = null; paymentMethodButtons = null; paymentLoyalty = null; paymentAmount = null; paymentClient = null; paymentPromoDiscount = null; paymentLoyaltyDiscount = null; paymentNet = null; paymentChange = null; paymentBalance = null;
            paymentInvoiceCode = null; paymentInvoiceClient = null; paymentInvoiceStatus = null; paymentInvoiceTicket = null; paymentAlreadyPaid = null; paymentMetricValues = null;
            feedbackClient = null; feedbackTicket = null; feedbackType = null; feedbackStatus = null; feedbackSubject = null; feedbackMessage = null;
            feedbackMetricValues = null; feedbackDetailCode = null; feedbackDetailSubject = null; feedbackDetailMeta = null; feedbackDetailStatus = null; feedbackDetailMessage = null; feedbackDetailConcern = null; feedbackNote = null;
            productionTickets = null; productionSearch = null; productionEquipmentFilter = null; productionGrid = productionDashboardGrid = productionHoldGrid = productionEquipmentGrid = productionNotificationsGrid = null; productionTabs = null; productionTabFlow = null; productionEquipmentRows = null; productionDashboardEquipmentList = productionLoadEquipmentList = null;
            productionWorkspaceArtwork = productionWorkspaceNotes = productionNotificationSearch = productionNotificationMessage = null; productionWorkspaceEquipment = productionWorkspaceStatus = productionNotificationTicket = null; productionWorkspaceTicketLabel = productionWorkspaceSpecsLabel = null; productionWorkspaceStatusPill = null; selectedProductionTicketId = 0;
            _editorFlow = null;
            _editorActions = null;
            gridHost = null;
            moduleToolbar = null;
            moduleHeader = null;
            pageHostPanel.SuspendLayout();
            try
            {
                foreach (Control page in pageHostPanel.Controls) page.Visible = false;
                while (pageHostPanel.Controls.Count > 0)
                {
                    var oldPage = pageHostPanel.Controls[0];
                    pageHostPanel.Controls.RemoveAt(0);
                    oldPage.Dispose();
                }
                contentPanel = new Panel { Name = PageViewName(title), Dock = DockStyle.Fill, BackColor = Canvas, Padding = Padding.Empty, Margin = Padding.Empty, AutoScroll = false };
                pageHostPanel.Controls.Add(contentPanel);
                pageTitle = new Label { Text = title };
                grid = null;
                searchBox = null;
                filterBox = null;
                gridDataSource = null;
                filterField = null;
                selectedId = 0;
                contentPanel.Visible = true;
                contentPanel.BringToFront();
            }
            finally
            {
                pageHostPanel.ResumeLayout(true);
            }
        }

        private static string PageViewName(string title)
        {
            if (title == "Dashboard") return "dashboardView";
            if (title == "Client Profiles") return "clientsView";
            if (title == "Inquiries & Quotes") return "inquiriesView";
            if (title == "Print Orders") return "ordersView";
            if (title == "Invoices & Payments") return "paymentsView";
            if (title == "Feedback & Complaints") return "feedbackView";
            return "pageView";
        }

        private static string NormalizeWorkspaceRole(string role)
        {
            var value = (role ?? string.Empty).Replace(" ", string.Empty).ToLowerInvariant();
            if (value == "frontdesk") return "Front Desk";
            if (value == "production") return "Production";
            if (value == "manager" || value == "branchmanager") return "Manager";
            if (value == "admin") return "Admin";
            if (value == "superadmin") return "Super Admin";
            throw new ArgumentException("The account role is not supported.", "role");
        }

        private static string[] GetRoleNavigation(string role)
        {
            if (role == "Manager") return new[] { "Branch Dashboard", "Staff & Performance", "Material Stock", "Machine Downtime", "Voids & Refunds", "Feedback Escalations", "Branch Reports" };
            if (role == "Admin") return new[] { "BI & Sales Analytics", "Executive Reports", "Service Catalog", "Suppliers & Costs", "Client Tiers", "Promos & Discounts", "Loyalty Program", "Manage Branches" };
            if (role == "Super Admin") return new[] { "Dashboard", "View Sales Analytics", "Manage Administrative Credentials", "Manage System Subscriptions", "Manage Platform Terms & Policies", "Manage Cloud Sync & DB Health", "View Audit Logs" };
            throw new ArgumentException("No navigation is configured for this role.", "role");
        }

        private void ShowRolePage(string title)
        {
            if (roleName == "Manager")
            {
                if (title == "Branch Dashboard") ShowManagerOverview();
                else if (title == "Staff & Performance") ShowManagerStaff();
                else if (title == "Material Stock") ShowManagerMaterialStock();
                else if (title == "Machine Downtime") ShowManagerMachineDowntime();
                else if (title == "Voids & Refunds") ShowManagerOverrides();
                else if (title == "Feedback Escalations") ShowManagerEscalations();
                else if (title == "Branch Reports") ShowManagerReports();
                return;
            }
            if (roleName == "Admin") { ShowAdminPage(title); return; }
            if (roleName == "Super Admin") { ShowSuperAdminPage(title); return; }
            ClearPage(title);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 126F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE  /  " + roleName.ToUpperInvariant(), AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 22), ForeColor = Blue, Font = new Font("Segoe UI", 19F, FontStyle.Bold) });
            layout.Controls.Add(heading, 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var index = 0; index < 3; index++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            metrics.Controls.Add(DashboardMetric("Print orders", repository.TotalOrders().ToString("N0"), "Recorded in local CRM", "▣", Blue, delegate { ShowRolePage(title); }), 0, 0);
            metrics.Controls.Add(DashboardMetric("Open inquiries", repository.PendingEnquiries().ToString("N0"), "Awaiting follow-up", "♙", Orange, delegate { ShowRolePage(title); }), 1, 0);
            metrics.Controls.Add(DashboardMetric("Customer feedback", repository.TotalFeedback().ToString("N0"), "Cases recorded", "✉", Blue, delegate { ShowRolePage(title); }), 2, 0);
            layout.Controls.Add(metrics, 0, 1);

            var moduleCard = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(24), Margin = new Padding(0, 12, 0, 0) };
            moduleCard.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(24, 22), ForeColor = Blue, Font = new Font("Segoe UI", 14F, FontStyle.Bold) });
            moduleCard.Controls.Add(new Label { Text = "Signed in as " + staffName + " · " + roleName + ". Use the role navigation to open the available workspace modules.", AutoSize = false, Location = new Point(24, 58), Size = new Size(720, 48), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 9.5F) });
            layout.Controls.Add(moduleCard, 0, 2);
            contentPanel.Controls.Add(layout);
        }

        private void ShowAdminPage(string title)
        {
            if (title == "BI & Sales Analytics") { ShowAdminAnalytics(); return; }
            if (title == "Executive Reports") { ShowAdminReports(title); return; }
            if (title == "Service Catalog") { ShowAdminManagementPage(title, "Services"); return; }
            if (title == "Suppliers & Costs") { ShowAdminManagementPage(title, "SupplierCosts"); return; }
            if (title == "Client Tiers") { ShowAdminManagementPage(title, "Tiers"); return; }
            if (title == "Promos & Discounts") { ShowAdminManagementPage(title, "Promos"); return; }
            if (title == "Loyalty Program") { ShowAdminManagementPage(title, "Rewards"); return; }
            if (title == "Manage Branches") { ShowAdminManagementPage(title, "Branches"); return; }
            throw new ArgumentOutOfRangeException("title", title, "Unsupported Admin workspace.");
        }

        private sealed class AdminFieldSpec
        {
            public string Key;
            public string Label;
            public string Type;
            public string[] Options;
        }

        private void ShowAdminManagementPage(string title, string entity)
        {
            ClearPage(title);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            heading.Controls.Add(new Label { Text = "WORKSPACE / ADMINISTRATION / " + title.ToUpperInvariant(), AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 18), ForeColor = Navy, Font = new Font("Segoe UI", 17F, FontStyle.Bold) });
            var add = ActionButton(AdminAddLabel(entity), true); add.Size = new Size(142, 36); add.Anchor = AnchorStyles.Top | AnchorStyles.Right; add.Location = new Point(0, 22);
            heading.Controls.Add(add); heading.Resize += delegate { if (!heading.IsDisposed) add.Left = heading.ClientSize.Width - add.Width; };
            layout.Controls.Add(heading, 0, 0);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var left = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 8, 0) };
            var right = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = new Padding(8, 0, 0, 0) };
            body.Controls.Add(left, 0, 0); body.Controls.Add(right, 1, 0); layout.Controls.Add(body, 0, 1); contentPanel.Controls.Add(layout);

            var stackedRewards = entity == "Rewards";
            var leftInfo = entity == "Tiers" || entity == "Branches";
            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = stackedRewards ? 6 : leftInfo ? 5 : 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F)); leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, stackedRewards ? 0F : 28F)); leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, stackedRewards ? 52F : 100F));
            if (stackedRewards) { leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F)); leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 48F)); }
            else if (leftInfo) leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
            left.Controls.Add(leftLayout);
            leftLayout.Controls.Add(new Label { Text = AdminListTitle(entity), Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            var searchWrapper = new Panel { Width = 260, Height = 32, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
            var search = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            SetPlaceholder(search, AdminSearchPlaceholder(entity)); searchWrapper.Controls.Add(search); filters.Controls.Add(searchWrapper);
            var statusFilter = new ComboBox { Width = 132, Height = 32, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            if (entity == "Services")
            {
                statusFilter.Items.Add("All categories");
                foreach (DataRow row in repository.GetAdminServiceCatalog().Rows)
                {
                    var category = Convert.ToString(row["Category"]);
                    if (!statusFilter.Items.Contains(category)) statusFilter.Items.Add(category);
                }
            }
            else if (entity == "SupplierCosts")
            {
                statusFilter.Items.Add("All materials");
                foreach (DataRow row in repository.GetAdminMaterialsForCostEditor().Rows)
                {
                    var material = Convert.ToString(row["MaterialName"]);
                    if (!statusFilter.Items.Contains(material)) statusFilter.Items.Add(material);
                }
            }
            else if (entity == "Rewards") statusFilter.Items.AddRange(new object[] { "All rewards", "Active", "Inactive" });
            else if (entity == "Branches") statusFilter.Items.AddRange(new object[] { "All statuses", "Active", "Inactive" });
            else if (entity == "Promos") statusFilter.Items.AddRange(new object[] { "All statuses", "Active", "Scheduled", "Expired" });
            else statusFilter.Items.AddRange(new object[] { "All statuses", "Active", "Archived" });
            statusFilter.SelectedIndex = 0; filters.Controls.Add(statusFilter);
            leftLayout.Controls.Add(filters, 0, 1);
            var tabs = stackedRewards ? new string[0] : AdminTabs(entity);
            var tabPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            leftLayout.Controls.Add(tabPanel, 0, 2);
            var moduleGrid = ManagerGrid(); moduleGrid.Dock = DockStyle.Fill; moduleGrid.RowTemplate.Height = 48; moduleGrid.AutoGenerateColumns = false;
            moduleGrid.CellPainting += delegate(object sender, DataGridViewCellPaintingEventArgs e)
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || moduleGrid.Columns[e.ColumnIndex].Name != "Status") return;
                e.Handled = true;
                e.PaintBackground(e.CellBounds, true);
                var status = Convert.ToString(e.FormattedValue);
                var scheduled = string.Equals(status, "Scheduled", StringComparison.OrdinalIgnoreCase);
                var active = string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase);
                var fill = scheduled ? Color.FromArgb(254, 243, 199) : active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249);
                var text = scheduled ? Color.FromArgb(180, 83, 9) : active ? Color.FromArgb(21, 128, 61) : Muted;
                var pillWidth = Math.Min(e.CellBounds.Width - 8, Math.Max(48, TextRenderer.MeasureText(status, moduleGrid.Font).Width + 18));
                var pill = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - pillWidth) / 2, e.CellBounds.Y + (e.CellBounds.Height - 20) / 2, pillWidth, 20);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(pill, 10))
                using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font(moduleGrid.Font, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, status, font, pill, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                e.Paint(e.CellBounds, DataGridViewPaintParts.Border);
            };
            moduleGrid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs e)
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || moduleGrid.Columns[e.ColumnIndex].Name != "CostChange") return;
                var change = Convert.ToString(e.Value);
                e.CellStyle.ForeColor = change.StartsWith("+", StringComparison.Ordinal) ? Color.FromArgb(185, 28, 28) : change.StartsWith("-", StringComparison.Ordinal) ? Color.FromArgb(21, 128, 61) : Muted;
            };
            leftLayout.Controls.Add(moduleGrid, 0, 3);
            DataGridView leaderboardGrid = null;
            if (stackedRewards)
            {
                leftLayout.Controls.Add(new Label { Text = "Client leaderboard", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 4);
                leaderboardGrid = ManagerGrid(); leaderboardGrid.Dock = DockStyle.Fill; leaderboardGrid.RowTemplate.Height = 32; leaderboardGrid.AutoGenerateColumns = false;
                ConfigureAdminColumns(leaderboardGrid, entity, "Client leaderboard");
                leftLayout.Controls.Add(leaderboardGrid, 0, 5);
            }
            else if (leftInfo)
            {
                var info = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(12), Margin = new Padding(0, 8, 0, 0) };
                info.Controls.Add(new Label { Text = entity == "Tiers" ? "How automatic tiering works" : "One organization. Consistent operations.", AutoSize = true, Location = new Point(12, 8), ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                info.Controls.Add(new Label { Text = entity == "Tiers" ? "Clients move up when their lifetime spend reaches the next threshold. Tier discounts do not stack with promo codes or loyalty rewards." : "Service pricing, client tiers, and loyalty rewards are managed centrally. Branch managers handle local staff, stock, and day-to-day production.", AutoSize = false, Location = new Point(12, 28), Size = new Size(480, 38), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true });
                leftLayout.Controls.Add(info, 0, 4);
            }

            var rightLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); right.Controls.Add(rightLayout);
            var editorHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            editorHeader.Controls.Add(new Label { Text = AdminEditorTitle(entity), AutoSize = true, Location = new Point(0, 2), ForeColor = Navy, Font = new Font("Segoe UI", 11F, FontStyle.Bold) });
            editorHeader.Controls.Add(new Label { Text = "×", AutoSize = false, Size = new Size(28, 28), TextAlign = ContentAlignment.MiddleCenter, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 14F) });
            editorHeader.Resize += delegate { if (!editorHeader.IsDisposed && editorHeader.Controls.Count > 1) editorHeader.Controls[1].Left = editorHeader.ClientSize.Width - 28; };
            rightLayout.Controls.Add(editorHeader, 0, 0);
            var specs = AdminFields(entity);
            var fields = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase);
            var hasEditorInfo = entity == "Services" || entity == "SupplierCosts" || entity == "Tiers" || entity == "Promos" || entity == "Rewards";
            var fieldLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = specs.Count + (hasEditorInfo ? 1 : 0), AutoScroll = false, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 4) };
            fieldLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (var rowIndex = 0; rowIndex < fieldLayout.RowCount; rowIndex++) fieldLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, rowIndex < specs.Count ? 46F : 54F));
            decimal originalMaterialCost = 0m;
            Action updateCostChange = delegate { };
            for (var index = 0; index < specs.Count; index++)
            {
                var spec = specs[index]; var cell = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
                cell.Controls.Add(new Label { Text = spec.Label.ToUpperInvariant(), AutoSize = false, Location = new Point(0, 0), Size = new Size(220, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7.2F, FontStyle.Bold), AutoEllipsis = true });
                Control input;
                if (spec.Type == "Combo")
                {
                    var combo = new ComboBox { DropDownStyle = entity == "Branches" && spec.Key == "ManagerName" ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 };
                    combo.Items.AddRange(spec.Options ?? new string[0]);
                    if (spec.Key == "EligibleBranchId" || spec.Key == "EligibleServices") combo.Items.Insert(0, spec.Key == "EligibleBranchId" ? "All branches" : "All services");
                    input = combo;
                }
                else if (spec.Type == "Date") input = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220 };
                else if (spec.Type == "Check") input = new CheckBox { Text = "Enabled", AutoSize = false, Height = 28, Location = new Point(0, 17), Width = 220, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Navy };
                else input = new TextBox { Multiline = true, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 8.5F), Height = 28, Location = new Point(0, 17), Width = 220, MaxLength = spec.Key == "Address" ? 250 : 150 };
                input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                if (input is TextBox) SetPlaceholder((TextBox)input, "Enter " + spec.Label.TrimEnd('*', ' ').ToLowerInvariant() + "...");
                cell.Resize += delegate { if (!cell.IsDisposed) input.Width = Math.Max(80, cell.ClientSize.Width); };
                cell.Controls.Add(input); fields[spec.Key] = input; fieldLayout.Controls.Add(cell, 0, index);
            }
            if (entity == "Services")
            {
                var marginCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 246, 255), Padding = new Padding(12), Margin = new Padding(0, 2, 8, 0) };
                var marginTitle = new Label { Text = "LIVE GROSS MARGIN", AutoSize = true, Location = new Point(12, 8), ForeColor = Blue, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
                var marginValue = new Label { Text = "0.0%", AutoSize = true, Location = new Point(12, 25), ForeColor = Blue, Font = new Font("Segoe UI", 15F, FontStyle.Bold) };
                var marginDetail = new Label { Text = "PHP 0.00 profit / unit", AutoSize = true, Location = new Point(125, 31), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
                marginCard.Controls.Add(marginTitle); marginCard.Controls.Add(marginValue); marginCard.Controls.Add(marginDetail);
                fieldLayout.Controls.Add(marginCard, 0, specs.Count);
                Action updateMargin = delegate
                {
                    decimal price, cost;
                    decimal.TryParse(FieldText(fields, "BasePrice"), NumberStyles.Number, CultureInfo.CurrentCulture, out price);
                    decimal.TryParse(FieldText(fields, "MaterialCost"), NumberStyles.Number, CultureInfo.CurrentCulture, out cost);
                    marginValue.Text = (price <= 0m ? 0m : (price - cost) / price * 100m).ToString("0.0", CultureInfo.CurrentCulture) + "%";
                    marginDetail.Text = "PHP " + (price - cost).ToString("N2", CultureInfo.CurrentCulture) + " profit / unit";
                };
                ((TextBox)fields["BasePrice"]).TextChanged += delegate { updateMargin(); };
                ((TextBox)fields["MaterialCost"]).TextChanged += delegate { updateMargin(); };
                updateMargin();
            }
            else if (entity == "Tiers")
            {
                var benefits = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 246, 255), Padding = new Padding(12), Margin = new Padding(0, 2, 8, 0) };
                var titleLabel = new Label { Text = "GOLD BENEFITS", AutoSize = true, Location = new Point(12, 8), ForeColor = Blue, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
                var detailLabel = new Label { Text = "0% off · 1.0× loyalty points", AutoSize = false, Location = new Point(12, 25), Size = new Size(300, 22), ForeColor = Blue, Font = new Font("Segoe UI", 10F, FontStyle.Bold), AutoEllipsis = true };
                benefits.Controls.Add(titleLabel); benefits.Controls.Add(detailLabel); fieldLayout.Controls.Add(benefits, 0, specs.Count);
                Action updateBenefits = delegate { detailLabel.Text = FieldText(fields, "DiscountRate") + "% off · " + FieldText(fields, "PointsMultiplier") + "× loyalty points"; };
                ((TextBox)fields["DiscountRate"]).TextChanged += delegate { updateBenefits(); };
                ((TextBox)fields["PointsMultiplier"]).TextChanged += delegate { updateBenefits(); };
                updateBenefits();
            }
            else if (entity == "SupplierCosts")
            {
                var changeCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(254, 243, 199), Padding = new Padding(12), Margin = new Padding(0, 2, 8, 0) };
                var changeLabel = new Label { Text = "Cost change: New material cost", AutoSize = true, Location = new Point(12, 8), ForeColor = Color.FromArgb(146, 64, 14), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
                var changeNote = new Label { Text = "Updated costs affect future margin estimates only.", AutoSize = true, Location = new Point(12, 28), ForeColor = Color.FromArgb(146, 64, 14), Font = new Font("Segoe UI", 7.5F) };
                changeCard.Controls.Add(changeLabel); changeCard.Controls.Add(changeNote); fieldLayout.Controls.Add(changeCard, 0, specs.Count);
                updateCostChange = delegate
                {
                    decimal newCost;
                    decimal.TryParse(FieldText(fields, "UnitCost"), NumberStyles.Number, CultureInfo.CurrentCulture, out newCost);
                    changeLabel.Text = originalMaterialCost == 0m ? "Cost change: New material cost" : "Cost change: PHP " + originalMaterialCost.ToString("N2") + " → PHP " + newCost.ToString("N2");
                    changeLabel.ForeColor = originalMaterialCost == 0m || newCost >= originalMaterialCost ? Color.FromArgb(146, 64, 14) : Color.FromArgb(21, 128, 61);
                };
                ((TextBox)fields["UnitCost"]).TextChanged += delegate { updateCostChange(); };
                updateCostChange();
            }
            else if (entity == "Promos")
            {
                var notice = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(254, 243, 199), Padding = new Padding(12), Margin = new Padding(0, 2, 8, 0) };
                notice.Controls.Add(new Label { Text = "Cannot combine with tier or loyalty discounts. The best eligible discount applies at checkout.", AutoSize = false, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(146, 64, 14), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
                fieldLayout.Controls.Add(notice, 0, specs.Count);
            }
            else if (entity == "Rewards")
            {
                var preview = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 246, 255), Padding = new Padding(12), Margin = new Padding(0, 2, 8, 0) };
                var titleLabel = new Label { Text = "REWARD PREVIEW", AutoSize = true, Location = new Point(12, 8), ForeColor = Blue, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
                var detailLabel = new Label { Text = "0 points → 0% off", AutoSize = false, Location = new Point(12, 25), Size = new Size(300, 22), ForeColor = Blue, Font = new Font("Segoe UI", 10F, FontStyle.Bold), AutoEllipsis = true };
                preview.Controls.Add(titleLabel); preview.Controls.Add(detailLabel); fieldLayout.Controls.Add(preview, 0, specs.Count);
                Action updatePreview = delegate { detailLabel.Text = FieldText(fields, "RequiredPoints") + " points → " + FieldText(fields, "DiscountPercent") + "% off"; };
                ((TextBox)fields["RequiredPoints"]).TextChanged += delegate { updatePreview(); };
                ((TextBox)fields["DiscountPercent"]).TextChanged += delegate { updatePreview(); };
                updatePreview();
            }
            rightLayout.Controls.Add(fieldLayout, 0, 1);
            var footer = new FlowLayoutPanel { Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, Height = 48, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 6, 0, 0) };
            var save = ActionButton("Save Changes", true); save.Size = new Size(118, 36); var cancel = ActionButton("Cancel", false); cancel.Size = new Size(78, 36); var archive = ActionButton(entity == "Promos" || entity == "Rewards" || entity == "Branches" ? "Deactivate" : "Archive", false); archive.Size = new Size(78, 36); archive.ForeColor = Color.FromArgb(185, 28, 28);
            footer.Controls.Add(save); footer.Controls.Add(cancel); footer.Controls.Add(archive); rightLayout.Controls.Add(footer, 0, 2);

            var suppliers = repository.GetAdminSupplierDirectory(); var materials = repository.GetAdminMaterialsForCostEditor(); var branches = repository.GetAdminPromoBranches(); var managers = repository.GetAdminBranchManagers(); var services = repository.GetAdminServiceCatalog();
            PopulateAdminCombo(fields, "SupplierId", suppliers, "SupplierId", "SupplierName"); PopulateAdminCombo(fields, "MaterialId", materials, "MaterialId", "MaterialName"); PopulateAdminCombo(fields, "EligibleBranchId", branches, "BranchId", "BranchName"); PopulateAdminCombo(fields, "ManagerName", managers, "FullName", "FullName"); PopulateAdminServicesCombo(fields, services);
            if (entity == "Promos" && fields.ContainsKey("EligibleBranchId") && fields["EligibleBranchId"] is ComboBox) ((ComboBox)fields["EligibleBranchId"]).SelectedIndex = 0;

            string activeTab = stackedRewards ? "Rewards" : tabs.Length == 0 ? string.Empty : tabs[0];
            DataTable currentRows = null;
            Action reload = delegate
            {
                if (moduleGrid.IsDisposed) return;
                currentRows = GetAdminModuleData(entity, activeTab);
                var filtered = FilterAdminModuleData(currentRows, search.Text, statusFilter.SelectedItem == null ? "All statuses" : Convert.ToString(statusFilter.SelectedItem), entity, activeTab);
                ConfigureAdminColumns(moduleGrid, entity, activeTab);
                moduleGrid.DataSource = filtered;
                if (leaderboardGrid != null && !leaderboardGrid.IsDisposed)
                {
                    var leaderboard = repository.GetAdminLoyaltyLeaderboard();
                    if (leaderboard.Columns.Contains("ClientName")) foreach (DataRow clientRow in leaderboard.Rows) clientRow["ClientName"] = Regex.Replace(Convert.ToString(clientRow["ClientName"]).Trim(), @"\s+", " ");
                    leaderboardGrid.DataSource = leaderboard;
                }
            };
            Action clearEditor = delegate
            {
                originalMaterialCost = 0m;
                foreach (var spec in specs) ResetAdminField(fields[spec.Key], spec);
                if (entity == "SupplierCosts" && fields["SupplierId"] is ComboBox) ((ComboBox)fields["SupplierId"]).SelectedIndex = -1;
                moduleGrid.ClearSelection();
                updateCostChange();
            };
            Action<DataRow> fillEditor = delegate(DataRow row)
            {
                if (row == null) return;
                originalMaterialCost = entity == "SupplierCosts" && activeTab == "Material costs" && row.Table.Columns.Contains("UnitCost") ? Convert.ToDecimal(row["UnitCost"]) : 0m;
                foreach (var spec in specs) ResetAdminField(fields[spec.Key], spec);
                foreach (var spec in specs) FillAdminField(fields[spec.Key], spec, row);
                updateCostChange();
            };
            foreach (var tab in tabs)
            {
                var tabName = tab;
                var button = new Button { Text = tab, AutoSize = true, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = tabName == activeTab ? Blue : Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(0, 0, 12, 0), Cursor = Cursors.Hand };
                button.FlatAppearance.BorderSize = 0;
                button.Paint += delegate(object sender, PaintEventArgs e) { var b = sender as Button; if (b != null && b.Text == activeTab) using (var p = new Pen(Blue, 2F)) e.Graphics.DrawLine(p, 0, b.Height - 2, b.Width, b.Height - 2); };
                button.Click += delegate { activeTab = tabName; var readOnlyTab = tabName == "Client assignments" || tabName == "Client leaderboard" || tabName == "Cost history"; save.Visible = !readOnlyTab; archive.Visible = !readOnlyTab; add.Visible = !readOnlyTab; foreach (Control control in tabPanel.Controls) { var tabButton = control as Button; if (tabButton != null) { tabButton.ForeColor = tabButton.Text == activeTab ? Blue : Muted; tabButton.Invalidate(); } } clearEditor(); reload(); };
                tabPanel.Controls.Add(button);
            }
            moduleGrid.SelectionChanged += delegate
            {
                if (moduleGrid == null || moduleGrid.IsDisposed || right == null || right.IsDisposed || moduleGrid.CurrentRow == null || moduleGrid.CurrentRow.DataBoundItem == null) return;
                var view = moduleGrid.CurrentRow.DataBoundItem as DataRowView;
                if (view == null) return;
                fillEditor(view.Row);
            };
            search.TextChanged += delegate { reload(); };
            statusFilter.SelectedIndexChanged += delegate { reload(); };
            add.Click += delegate
            {
                if (entity == "Services") OpenAdminServiceDialog(delegate(string value)
                {
                    activeTab = "All services";
                    foreach (Control control in tabPanel.Controls) { var tabButton = control as Button; if (tabButton != null) { tabButton.ForeColor = tabButton.Text == activeTab ? Blue : Muted; tabButton.Invalidate(); } }
                    search.Clear();
                    statusFilter.SelectedIndex = 0;
                    reload();
                    foreach (DataGridViewRow gridRow in moduleGrid.Rows)
                    {
                        var view = gridRow.DataBoundItem as DataRowView;
                        if (view == null || !string.Equals(Convert.ToString(view.Row["ServiceName"]), value, StringComparison.OrdinalIgnoreCase)) continue;
                        moduleGrid.ClearSelection(); gridRow.Selected = true; if (gridRow.Cells.Count > 0) moduleGrid.CurrentCell = gridRow.Cells[0]; fillEditor(view.Row); break;
                    }
                });
                else OpenAdminRecordDialog(entity, activeTab, delegate(string key, string value)
                {
                    if (entity == "SupplierCosts") activeTab = "Material costs";
                    else if (entity == "Services") activeTab = "All services";
                    else if (entity == "Tiers") activeTab = "Tier configuration";
                    else if (entity == "Promos") activeTab = "All promos";
                    else if (entity == "Rewards") activeTab = "Rewards";
                    else activeTab = "All branches";
                    foreach (Control control in tabPanel.Controls)
                    {
                        var tabButton = control as Button;
                        if (tabButton != null) { tabButton.ForeColor = tabButton.Text == activeTab ? Blue : Muted; tabButton.Invalidate(); }
                    }
                    search.Clear();
                    statusFilter.SelectedIndex = 0;
                    reload();
                    foreach (DataGridViewRow gridRow in moduleGrid.Rows)
                    {
                        var view = gridRow.DataBoundItem as DataRowView;
                        if (view == null || !view.Row.Table.Columns.Contains(key)) continue;
                        if (!string.Equals(Convert.ToString(view.Row[key]), value, StringComparison.OrdinalIgnoreCase)) continue;
                        moduleGrid.ClearSelection();
                        gridRow.Selected = true;
                        if (gridRow.Cells.Count > 0) moduleGrid.CurrentCell = gridRow.Cells[0];
                        fillEditor(view.Row);
                        break;
                    }
                });
            };
            cancel.Click += delegate { clearEditor(); };
            archive.Click += delegate
            {
                var row = SelectedAdminRow(moduleGrid);
                if (row == null) { MessageBox.Show(this, "Select a record first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                if (entity == "SupplierCosts" && activeTab == "Supplier directory") { ArchiveAdminWithConfirmation("Suppliers", Convert.ToInt32(row["SupplierId"]), reload); return; }
                if (entity == "SupplierCosts" && activeTab == "Material costs") { ArchiveAdminWithConfirmation("Material", Convert.ToInt32(row["MaterialId"]), reload); return; }
                ArchiveAdminWithConfirmation(AdminArchiveModule(entity), Convert.ToInt32(row[AdminIdColumn(entity, activeTab)]), reload);
            };
            save.Click += delegate
            {
                try
                {
                    if (!ValidateAdminFields(entity, activeTab, fields)) return;
                    if (MessageBox.Show(this, "Save these Admin workspace changes?", "Confirm save", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    SaveAdminEditor(entity, activeTab, SelectedAdminId(moduleGrid, entity, activeTab), fields);
                    reload(); clearEditor();
                }
                catch (Exception exception) { MessageBox.Show(this, "The Admin record could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            reload();
        }

        private void OpenAdminRecordDialog(string entity, string activeTab, Action<string, string> afterSaved)
        {
            var specs = AdminFields(entity);
            if (entity == "SupplierCosts") specs.RemoveAll(delegate(AdminFieldSpec field) { return field.Key == "SupplierId"; });
            var dialog = new Form { Text = AdminAddLabel(entity).TrimStart('+', ' '), ClientSize = new Size(740, 670), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), ShowInTaskbar = false, MinimumSize = new Size(740, 670) };
            var frame = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(24) };
            frame.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, frame.Width - 1, frame.Height - 1); using (var brush = new SolidBrush(Orange)) e.Graphics.FillRectangle(brush, 0, 0, frame.Width, 3); };
            dialog.Controls.Add(frame);
            var title = AdminAddLabel(entity).TrimStart('+', ' ');
            frame.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(24, 18), ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
            frame.Controls.Add(new Label { Text = "Enter the required details to create this Admin record.", AutoSize = true, Location = new Point(25, 50), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) });
            var rowCount = (specs.Count + 1) / 2;
            var editor = new TableLayoutPanel { Location = new Point(24, 84), Size = new Size(692, rowCount * 76), ColumnCount = 2, RowCount = rowCount, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            for (var row = 0; row < rowCount; row++) editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            frame.Controls.Add(editor);
            var fields = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < specs.Count; index++)
            {
                var spec = specs[index];
                var cell = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 14, 0) };
                cell.Controls.Add(new Label { Text = spec.Label.ToUpperInvariant(), Location = new Point(0, 0), Size = new Size(320, 16), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), AutoEllipsis = true });
                Control input;
                if (spec.Type == "Combo")
                {
                    var combo = new ComboBox { DropDownStyle = entity == "Branches" && spec.Key == "ManagerName" ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Location = new Point(0, 19), Size = new Size(320, 34), MaxLength = 100 };
                    combo.Items.AddRange(spec.Options ?? new string[0]); input = combo;
                }
                else if (spec.Type == "Date") input = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Font = new Font("Segoe UI", 8.5F), Location = new Point(0, 19), Size = new Size(320, 34), Value = DateTime.Today };
                else if (spec.Type == "Check") input = new CheckBox { Text = "Enabled", AutoSize = false, Location = new Point(0, 19), Size = new Size(320, 34), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Navy, Checked = true };
                else
                {
                    var box = new TextBox { Location = new Point(0, 19), Size = new Size(320, 34), Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle, MaxLength = spec.Key == "Address" ? 250 : 150 };
                    SetPlaceholder(box, "Enter " + spec.Label.TrimEnd('*', ' ').ToLowerInvariant() + "...");
                    if (spec.Key == "ValidityDays") box.Text = "90";
                    input = box;
                }
                cell.Controls.Add(input); fields[spec.Key] = input;
                editor.Controls.Add(cell, index % 2, index / 2);
            }
            PopulateAdminCombo(fields, "MaterialId", repository.GetAdminMaterialsForCostEditor(), "MaterialId", "MaterialName");
            PopulateAdminCombo(fields, "EligibleBranchId", repository.GetAdminPromoBranches(), "BranchId", "BranchName");
            PopulateAdminCombo(fields, "ManagerName", repository.GetAdminBranchManagers(), "FullName", "FullName");
            PopulateAdminServicesCombo(fields, repository.GetAdminServiceCatalog());
            if (fields.ContainsKey("DiscountType") && fields["DiscountType"] is ComboBox) ((ComboBox)fields["DiscountType"]).SelectedIndex = 0;
            var footerTop = dialog.ClientSize.Height - 68;
            var cancel = ActionButton("Cancel", false); cancel.Size = new Size(96, 36); cancel.Location = new Point(484, footerTop); cancel.Click += delegate { dialog.Close(); }; frame.Controls.Add(cancel);
            var save = ActionButton(AdminAddLabel(entity).TrimStart('+', ' '), true); save.Size = new Size(144, 36); save.Location = new Point(592, footerTop); frame.Controls.Add(save);
            save.Click += delegate
            {
                if (!ValidateAdminFields(entity, entity == "SupplierCosts" ? "Material costs" : activeTab, fields)) return;
                if (MessageBox.Show(dialog, "Create this record?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    SaveAdminEditor(entity, entity == "SupplierCosts" ? "Material costs" : activeTab, 0, fields);
                    string key = entity == "SupplierCosts" ? "MaterialId" : entity == "Services" ? "ServiceName" : entity == "Tiers" ? "TierName" : entity == "Promos" ? "PromoCode" : entity == "Rewards" ? "TierCode" : "BranchCode";
                    string value = key == "MaterialId" ? Convert.ToString(FieldValue(fields, key)) : FieldText(fields, key);
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                    if (afterSaved != null) afterSaved(key, value);
                    MessageBox.Show(this, title + " added successfully.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception exception) { MessageBox.Show(dialog, "The record could not be added. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.AcceptButton = save; dialog.CancelButton = cancel; dialog.ShowDialog(this);
        }

        private void OpenAdminServiceDialog(Action<string> onAdded)
        {
            var dialog = new Form { Text = "Add Service", ClientSize = new Size(460, 470), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.White, Font = new Font("Segoe UI", 9F), ShowInTaskbar = false };
            var frame = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(24) };
            frame.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, frame.Width - 1, frame.Height - 1); using (var brush = new SolidBrush(Orange)) e.Graphics.FillRectangle(brush, 0, 0, frame.Width, 3); };
            dialog.Controls.Add(frame);
            frame.Controls.Add(new Label { Text = "Add Service", AutoSize = true, Location = new Point(24, 20), ForeColor = Navy, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
            frame.Controls.Add(new Label { Text = "Create a print service and set its unit economics.", AutoSize = true, Location = new Point(25, 52), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) });
            var name = AddAdminServiceInput(frame, "SERVICE NAME *", 94, "Enter service name...");
            var category = AddAdminServiceInput(frame, "CATEGORY *", 158, "Enter category...");
            var price = AddAdminServiceInput(frame, "SELLING PRICE (PHP) *", 222, "0.00");
            var cost = AddAdminServiceInput(frame, "MATERIAL COST PER UNIT (PHP) *", 286, "0.00");
            var unit = AddAdminServiceInput(frame, "UNIT OF MEASURE *", 350, "Unit");
            var cancel = ActionButton("Cancel", false); cancel.Size = new Size(88, 36); cancel.Location = new Point(242, 408); cancel.Click += delegate { dialog.Close(); }; frame.Controls.Add(cancel);
            var save = ActionButton("Add Service", true); save.Size = new Size(116, 36); save.Location = new Point(338, 408); frame.Controls.Add(save);
            save.Click += delegate
            {
                decimal sellingPrice, materialCost;
                if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(category.Text) || string.IsNullOrWhiteSpace(unit.Text) || !decimal.TryParse(price.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out sellingPrice) || !decimal.TryParse(cost.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out materialCost))
                {
                    MessageBox.Show(dialog, "Enter a service name, category, unit, selling price, and material cost.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (MessageBox.Show(dialog, "Add " + name.Text.Trim() + " to the service catalog?", "Confirm service", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    repository.SaveAdminService(0, name.Text, category.Text, unit.Text, sellingPrice, materialCost, true, username);
                    dialog.Close();
                    if (onAdded != null) onAdded(name.Text.Trim());
                }
                catch (Exception exception) { MessageBox.Show(dialog, "The service could not be added. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.AcceptButton = save;
            dialog.CancelButton = cancel;
            dialog.ShowDialog(this);
        }

        private static TextBox AddAdminServiceInput(Control parent, string label, int top, string placeholder)
        {
            parent.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(25, top), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            var input = new TextBox { Location = new Point(24, top + 20), Size = new Size(388, 36), Multiline = true, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 100 };
            SetPlaceholder(input, placeholder);
            parent.Controls.Add(input);
            return input;
        }

        private static string AdminAddLabel(string entity)
        {
            if (entity == "Services") return "+ Add Service";
            if (entity == "SupplierCosts") return "+ Add Supplier";
            if (entity == "Tiers") return "+ Add Tier";
            if (entity == "Promos") return "+ Add Promo";
            if (entity == "Rewards") return "+ Add Reward";
            return "+ Add Branch";
        }

        private static string AdminListTitle(string entity)
        {
            if (entity == "Services") return "Print services";
            if (entity == "SupplierCosts") return "Suppliers & material costs";
            if (entity == "Tiers") return "Client tier rules";
            if (entity == "Promos") return "Promotional offers";
            if (entity == "Rewards") return "Redemption rewards";
            return "Branch directory";
        }

        private static string AdminEditorTitle(string entity)
        {
            if (entity == "Services") return "Edit service";
            if (entity == "SupplierCosts") return "Edit supplier & cost";
            if (entity == "Tiers") return "Edit client tier";
            if (entity == "Promos") return "Edit promotion";
            if (entity == "Rewards") return "Edit reward";
            return "Edit branch";
        }

        private static string[] AdminTabs(string entity)
        {
            if (entity == "Services") return new[] { "All services", "Active", "Archived" };
            if (entity == "SupplierCosts") return new[] { "Material costs", "Supplier directory", "Cost history" };
            if (entity == "Tiers") return new[] { "Tier configuration", "Client assignments" };
            if (entity == "Promos") return new[] { "All promos", "Active", "Scheduled", "Expired" };
            if (entity == "Rewards") return new[] { "Rewards", "Client leaderboard" };
            return new[] { "All branches", "Active", "Archived" };
        }

        private static List<AdminFieldSpec> AdminFields(string entity)
        {
            var result = new List<AdminFieldSpec>();
            if (entity == "Services")
            {
                result.Add(new AdminFieldSpec { Key = "ServiceName", Label = "Service name *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "Category", Label = "Category *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "BasePrice", Label = "Selling price (PHP) *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "MaterialCost", Label = "Material cost per unit (PHP) *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "UnitType", Label = "Unit of measure *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "IsActive", Label = "Active service", Type = "Check" });
            }
            else if (entity == "SupplierCosts")
            {
                result.Add(new AdminFieldSpec { Key = "SupplierName", Label = "Supplier name *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "ContactEmail", Label = "Contact email *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "MaterialId", Label = "Material *", Type = "Combo" });
                result.Add(new AdminFieldSpec { Key = "UnitOfMeasure", Label = "Unit of measure *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "UnitCost", Label = "Unit cost (PHP) *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "LastUpdatedAt", Label = "Effective date *", Type = "Date" });
                result.Add(new AdminFieldSpec { Key = "SupplierId", Label = "Linked supplier", Type = "Combo" });
            }
            else if (entity == "Tiers")
            {
                result.Add(new AdminFieldSpec { Key = "TierName", Label = "Tier name *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "TierCode", Label = "Tier code *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "MinAnnualSpend", Label = "Minimum lifetime spend (PHP) *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "DiscountRate", Label = "Discount rate (%) *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "PointsMultiplier", Label = "Points multiplier *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "EligibleServices", Label = "Eligible services", Type = "Combo" });
                result.Add(new AdminFieldSpec { Key = "IsActive", Label = "Tier active", Type = "Check" });
            }
            else if (entity == "Promos")
            {
                result.Add(new AdminFieldSpec { Key = "Description", Label = "Promo name *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "PromoCode", Label = "Promo code *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "DiscountType", Label = "Discount type *", Type = "Combo", Options = new[] { "Percent", "Fixed" } });
                result.Add(new AdminFieldSpec { Key = "DiscountValue", Label = "Value *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "MinimumSpend", Label = "Minimum spend (PHP)", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "UsageLimit", Label = "Usage limit", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "StartDate", Label = "Start date *", Type = "Date" });
                result.Add(new AdminFieldSpec { Key = "ExpiryDate", Label = "End date *", Type = "Date" });
                result.Add(new AdminFieldSpec { Key = "EligibleBranchId", Label = "Eligible branches", Type = "Combo" });
                result.Add(new AdminFieldSpec { Key = "IsActive", Label = "Promotion active", Type = "Check" });
            }
            else if (entity == "Rewards")
            {
                result.Add(new AdminFieldSpec { Key = "TierCode", Label = "Reward code *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "RequiredPoints", Label = "Points required *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "DiscountPercent", Label = "Discount value (%) *", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "MinimumOrder", Label = "Minimum order (PHP)", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "ValidityDays", Label = "Reward validity (days)", Type = "Number" });
                result.Add(new AdminFieldSpec { Key = "IsActive", Label = "Reward active", Type = "Check" });
            }
            else
            {
                result.Add(new AdminFieldSpec { Key = "BranchCode", Label = "Branch code *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "BranchName", Label = "Branch name *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "Address", Label = "Street address *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "City", Label = "City *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "ManagerName", Label = "Branch manager *", Type = "Combo" });
                result.Add(new AdminFieldSpec { Key = "BranchEmail", Label = "Branch email *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "OperatingHours", Label = "Operating hours *", Type = "Text" });
                result.Add(new AdminFieldSpec { Key = "Status", Label = "Branch status", Type = "Check" });
            }
            return result;
        }

        private static string AdminSearchPlaceholder(string entity)
        {
            if (entity == "Services") return "Search service name or code...";
            if (entity == "SupplierCosts") return "Search supplier or material...";
            if (entity == "Tiers") return "Search tier name...";
            if (entity == "Promos") return "Search promo name or code...";
            if (entity == "Rewards") return "Search reward code...";
            if (entity == "Branches") return "Search branch, city, or manager...";
            return "Search...";
        }

        private DataTable GetAdminModuleData(string entity, string tab)
        {
            if (entity == "Services") return repository.GetAdminServiceCatalog();
            if (entity == "SupplierCosts") return tab == "Supplier directory" ? repository.GetAdminSupplierDirectory() : tab == "Cost history" ? repository.GetAdminCostHistory() : repository.GetAdminSupplierMaterialCosts();
            if (entity == "Tiers") return tab == "Client assignments" ? repository.GetAdminClientAssignments() : repository.GetAdminClientTiers();
            if (entity == "Promos") return repository.GetAdminPromotions();
            if (entity == "Rewards") return tab == "Client leaderboard" ? repository.GetAdminLoyaltyLeaderboard() : repository.GetAdminLoyaltyTiers();
            return repository.GetAdminBranches();
        }

        private static DataTable FilterAdminModuleData(DataTable source, string search, string status, string entity, string tab)
        {
            if (source == null) return new DataTable();
            var result = source.Clone();
            foreach (DataRow row in source.Rows)
            {
                if (!string.IsNullOrWhiteSpace(status) && !status.StartsWith("All ", StringComparison.OrdinalIgnoreCase))
                {
                    if (entity == "Services") { if (source.Columns.Contains("Category") && !string.Equals(Convert.ToString(row["Category"]), status, StringComparison.OrdinalIgnoreCase)) continue; }
                    else if (entity == "SupplierCosts") { if (source.Columns.Contains("MaterialName") && !string.Equals(Convert.ToString(row["MaterialName"]), status, StringComparison.OrdinalIgnoreCase)) continue; }
                    else if (source.Columns.Contains("Status") && !string.Equals(Convert.ToString(row["Status"]), status, StringComparison.OrdinalIgnoreCase)) continue;
                }
                if (entity == "Services" && tab == "Active" && Convert.ToBoolean(row["IsActive"]) == false) continue;
                if (entity == "Services" && tab == "Archived" && Convert.ToBoolean(row["IsActive"])) continue;
                if (entity == "Branches" && tab == "Active" && !string.Equals(Convert.ToString(row["Status"]), "Active", StringComparison.OrdinalIgnoreCase)) continue;
                if (entity == "Promos" && tab != "All promos" && !string.Equals(Convert.ToString(row["Status"]), tab, StringComparison.OrdinalIgnoreCase)) continue;
                var haystack = string.Join(" ", row.ItemArray);
                if (!string.IsNullOrWhiteSpace(search) && haystack.IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) < 0) continue;
                result.ImportRow(row);
            }
            return result;
        }

        private static DataGridView AdminGrid()
        {
            var grid = ManagerGrid(); grid.RowTemplate.Height = 48; grid.ColumnHeadersHeight = 36; return grid;
        }

        private static void ConfigureAdminColumns(DataGridView grid, string entity, string tab)
        {
            grid.Columns.Clear();
            if (entity == "Services")
            {
                AdminAddGridColumn(grid, "ServiceName", "SERVICE / CODE", 140, 150); AdminAddGridColumn(grid, "Category", "CATEGORY", 80, 90); AdminAddGridColumn(grid, "BasePrice", "PRICE", 70, 75, "PHP #,##0.00"); AdminAddGridColumn(grid, "MarginPercent", "MARGIN", 65, 75, "0.0'%'"); AdminAddGridColumn(grid, "Status", "STATUS", 60, 75);
            }
            else if (entity == "SupplierCosts" && tab == "Supplier directory")
            {
                AdminAddGridColumn(grid, "SupplierName", "SUPPLIER", 110, 125); AdminAddGridColumn(grid, "ContactEmail", "CONTACT EMAIL", 115, 145); AdminAddGridColumn(grid, "MaterialCount", "MATERIALS", 60, 80); AdminAddGridColumn(grid, "Status", "STATUS", 55, 75);
            }
            else if (entity == "SupplierCosts" && tab == "Cost history")
            {
                AdminAddGridColumn(grid, "Details", "COST CHANGE", 180, 230); AdminAddGridColumn(grid, "ChangedBy", "CHANGED BY", 80, 95); AdminAddGridColumn(grid, "CreatedAt", "DATE", 85, 110, "dd MMM yyyy");
            }
            else if (entity == "SupplierCosts")
            {
                AdminAddGridColumn(grid, "MaterialName", "MATERIAL / SUPPLIER", 135, 150); AdminAddGridColumn(grid, "UnitOfMeasure", "UNIT", 60, 70); AdminAddGridColumn(grid, "UnitCost", "UNIT COST", 80, 90, "PHP #,##0.00"); AdminAddGridColumn(grid, "CostChange", "CHANGE", 65, 75); AdminAddGridColumn(grid, "Status", "STATUS", 55, 75);
            }
            else if (entity == "Tiers" && tab == "Client assignments")
            {
                AdminAddGridColumn(grid, "ClientCode", "CLIENT", 80, 100); AdminAddGridColumn(grid, "ClientName", "CLIENT NAME", 130, 150); AdminAddGridColumn(grid, "AssignedTier", "TIER", 80, 90); AdminAddGridColumn(grid, "AvailablePoints", "AVAILABLE POINTS", 70, 100);
            }
            else if (entity == "Tiers")
            {
                AdminAddGridColumn(grid, "TierName", "TIER NAME", 100, 110); AdminAddGridColumn(grid, "TierCode", "TIER CODE", 70, 80); AdminAddGridColumn(grid, "MinAnnualSpend", "MIN. SPEND", 95, 105, "PHP #,##0"); AdminAddGridColumn(grid, "DiscountRate", "DISCOUNT", 65, 75, "0'%'"); AdminAddGridColumn(grid, "ClientCount", "CLIENTS", 55, 65); AdminAddGridColumn(grid, "Status", "STATUS", 55, 75);
            }
            else if (entity == "Promos")
            {
                AdminAddGridColumn(grid, "PromoCode", "PROMO / CODE", 115, 130); AdminAddGridColumn(grid, "DiscountValue", "DISCOUNT", 70, 85); AdminAddGridColumn(grid, "ExpiryDate", "VALID UNTIL", 80, 100, "dd MMM yyyy"); AdminAddGridColumn(grid, "UsedCount", "USED", 55, 65); AdminAddGridColumn(grid, "Status", "STATUS", 65, 80);
            }
            else if (entity == "Rewards" && tab == "Client leaderboard")
            {
                AdminAddGridColumn(grid, "Rank", "RANK", 45, 50); AdminAddGridColumn(grid, "ClientName", "CLIENT", 130, 150); AdminAddGridColumn(grid, "TierCode", "TIER", 75, 85); AdminAddGridColumn(grid, "AvailablePoints", "AVAILABLE POINTS", 85, 110);
            }
            else if (entity == "Rewards")
            {
                AdminAddGridColumn(grid, "TierCode", "REWARD CODE", 90, 100); AdminAddGridColumn(grid, "RequiredPoints", "POINTS REQUIRED", 90, 105); AdminAddGridColumn(grid, "DiscountPercent", "DISCOUNT", 65, 75, "0'%'"); AdminAddGridColumn(grid, "Redeemed", "REDEEMED", 65, 75); AdminAddGridColumn(grid, "Status", "STATUS", 55, 75);
            }
            else
            {
                AdminAddGridColumn(grid, "BranchName", "BRANCH / CODE", 105, 120); AdminAddGridColumn(grid, "City", "CITY", 80, 90); AdminAddGridColumn(grid, "ManagerName", "BRANCH MANAGER", 105, 125); AdminAddGridColumn(grid, "StaffCount", "STAFF", 45, 55); AdminAddGridColumn(grid, "Status", "STATUS", 55, 75);
            }
        }

        private static void AdminAddGridColumn(DataGridView grid, string property, string header, float weight, int minimumWidth, string format = null)
        {
            var column = new DataGridViewTextBoxColumn { Name = property, DataPropertyName = property, HeaderText = header, FillWeight = weight, MinimumWidth = minimumWidth, SortMode = DataGridViewColumnSortMode.NotSortable };
            if (!string.IsNullOrEmpty(format)) column.DefaultCellStyle.Format = format;
            grid.Columns.Add(column);
        }

        private static DataRow SelectedAdminRow(DataGridView grid)
        {
            if (grid == null || grid.IsDisposed || grid.CurrentRow == null) return null;
            var view = grid.CurrentRow.DataBoundItem as DataRowView;
            return view == null ? null : view.Row;
        }

        private static string AdminIdColumn(string entity, string tab)
        {
            if (entity == "Services") return "ServiceId";
            if (entity == "SupplierCosts") return tab == "Supplier directory" ? "SupplierId" : "MaterialId";
            if (entity == "Tiers") return "TierId";
            if (entity == "Promos") return "PromoId";
            if (entity == "Rewards") return "LoyaltyTierId";
            return "BranchId";
        }

        private static int SelectedAdminId(DataGridView grid, string entity, string tab)
        {
            var row = SelectedAdminRow(grid);
            var column = AdminIdColumn(entity, tab);
            return row == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0 : Convert.ToInt32(row[column]);
        }

        private sealed class AdminOption
        {
            public object Value;
            public string Label;
            public override string ToString() { return Label; }
        }

        private static void PopulateAdminCombo(Dictionary<string, Control> fields, string key, DataTable data, string valueColumn, string labelColumn)
        {
            if (!fields.ContainsKey(key) || !(fields[key] is ComboBox)) return;
            var combo = (ComboBox)fields[key]; combo.Items.Clear();
            if (key == "EligibleBranchId") combo.Items.Add(new AdminOption { Value = 0, Label = "All branches" });
            if (data != null)
                foreach (DataRow row in data.Rows) combo.Items.Add(new AdminOption { Value = row[valueColumn], Label = Convert.ToString(row[labelColumn]) });
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        private static void PopulateAdminServicesCombo(Dictionary<string, Control> fields, DataTable data)
        {
            if (!fields.ContainsKey("EligibleServices") || !(fields["EligibleServices"] is ComboBox)) return;
            var combo = (ComboBox)fields["EligibleServices"]; combo.Items.Clear(); combo.Items.Add("All services");
            if (data != null) foreach (DataRow row in data.Rows) if (Convert.ToBoolean(row["IsActive"])) combo.Items.Add(Convert.ToString(row["ServiceName"]));
            combo.SelectedIndex = 0;
        }

        private static void ResetAdminField(Control input, AdminFieldSpec spec)
        {
            if (input is TextBox) ((TextBox)input).Clear();
            else if (input is ComboBox && ((ComboBox)input).Items.Count > 0) ((ComboBox)input).SelectedIndex = 0;
            else if (input is DateTimePicker) ((DateTimePicker)input).Value = DateTime.Today;
            else if (input is CheckBox) ((CheckBox)input).Checked = spec.Key == "IsActive" || spec.Key == "Status";
        }

        private static void FillAdminField(Control input, AdminFieldSpec spec, DataRow row)
        {
            if (!row.Table.Columns.Contains(spec.Key)) return;
            if (input is TextBox) ((TextBox)input).Text = row.IsNull(spec.Key) ? string.Empty : Convert.ToString(row[spec.Key]);
            else if (input is DateTimePicker && !row.IsNull(spec.Key)) ((DateTimePicker)input).Value = Convert.ToDateTime(row[spec.Key]);
            else if (input is CheckBox)
            {
                var value = Convert.ToString(row[spec.Key]); ((CheckBox)input).Checked = value == "1" || value.Equals("True", StringComparison.OrdinalIgnoreCase) || value.Equals("Active", StringComparison.OrdinalIgnoreCase);
            }
            else if (input is ComboBox)
            {
                var combo = (ComboBox)input;
                var value = Convert.ToString(row[spec.Key]);
                if (spec.Key == "DiscountType" && value == "Fixed PHP") value = "Fixed";
                for (var index = 0; index < combo.Items.Count; index++)
                {
                    var option = combo.Items[index] as AdminOption;
                    if (option != null && !row.IsNull(spec.Key) && Convert.ToString(option.Value) == value) { combo.SelectedIndex = index; return; }
                    if (option == null && Convert.ToString(combo.Items[index]).Equals(value, StringComparison.OrdinalIgnoreCase)) { combo.SelectedIndex = index; return; }
                }
            }
        }

        private bool ValidateAdminFields(string entity, string tab, Dictionary<string, Control> fields)
        {
            foreach (var field in fields)
            {
                var requiredCombo = field.Key == "ManagerName" || (field.Key == "MaterialId" && !(entity == "SupplierCosts" && tab == "Supplier directory"));
                if (field.Value is ComboBox && requiredCombo && ((ComboBox)field.Value).SelectedItem == null)
                {
                    MessageBox.Show(this, "Choose a value for " + field.Key + ".", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    field.Value.Focus(); return false;
                }
                if (!(field.Value is TextBox)) continue;
                if (entity == "SupplierCosts" && tab == "Supplier directory" && field.Key != "SupplierName" && field.Key != "ContactEmail") continue;
                var text = ((TextBox)field.Value).Text.Trim();
                var optional = field.Key == "UsageLimit" || field.Key == "MinimumSpend" || field.Key == "MinimumOrder" || field.Key == "ValidityDays";
                if (string.IsNullOrWhiteSpace(text) && !optional) { MessageBox.Show(this, "Complete the required " + field.Key + " field.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); field.Value.Focus(); return false; }
                if (field.Value is TextBox && (field.Key == "BasePrice" || field.Key == "MaterialCost" || field.Key == "MinAnnualSpend" || field.Key == "DiscountRate" || field.Key == "PointsMultiplier" || field.Key == "DiscountValue" || field.Key == "MinimumSpend" || field.Key == "UsageLimit" || field.Key == "UnitCost" || field.Key == "RequiredPoints" || field.Key == "MinimumOrder" || field.Key == "ValidityDays"))
                {
                    decimal value;
                    if (text.Length > 0 && !decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value)) { MessageBox.Show(this, "Enter a valid number for " + field.Key + ".", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); field.Value.Focus(); return false; }
                }
            }
            if (entity == "SupplierCosts")
            {
                var email = FieldText(fields, "ContactEmail");
                try { new System.Net.Mail.MailAddress(email); } catch { MessageBox.Show(this, "Enter a valid supplier email address.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
                if (tab != "Supplier directory" && FieldValue(fields, "MaterialId") == null) { MessageBox.Show(this, "Select a material for the supplier cost.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            }
            if (entity == "Branches")
            {
                try { new System.Net.Mail.MailAddress(FieldText(fields, "BranchEmail")); } catch { MessageBox.Show(this, "Enter a valid branch email address.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            }
            return true;
        }

        private void SaveAdminEditor(string entity, string tab, int id, Dictionary<string, Control> fields)
        {
            if (entity == "Services") repository.SaveAdminService(id, FieldText(fields, "ServiceName"), FieldText(fields, "Category"), FieldText(fields, "UnitType"), FieldDecimal(fields, "BasePrice"), FieldDecimal(fields, "MaterialCost"), FieldBool(fields, "IsActive"), username);
            else if (entity == "SupplierCosts")
            {
                if (tab == "Supplier directory")
                {
                    repository.SaveAdminSupplier(id, FieldText(fields, "SupplierName"), FieldText(fields, "ContactEmail"), 0, "Active", username);
                    return;
                }
                int? supplierId = FieldValue(fields, "SupplierId") == null ? (int?)null : Convert.ToInt32(FieldValue(fields, "SupplierId"));
                repository.SaveAdminSupplierWithMaterialCost(supplierId.GetValueOrDefault(), FieldText(fields, "SupplierName"), FieldText(fields, "ContactEmail"), Convert.ToInt32(FieldValue(fields, "MaterialId")), FieldText(fields, "UnitOfMeasure"), FieldDecimal(fields, "UnitCost"), ((DateTimePicker)fields["LastUpdatedAt"]).Value, username);
            }
            else if (entity == "Tiers") repository.SaveAdminClientTier(id, FieldText(fields, "TierCode"), FieldText(fields, "TierName"), FieldDecimal(fields, "MinAnnualSpend"), FieldDecimal(fields, "DiscountRate"), FieldDecimal(fields, "PointsMultiplier"), FieldText(fields, "EligibleServices"), "Standard", 0m, FieldBool(fields, "IsActive"), username);
            else if (entity == "Promos")
            {
                int? branchId = FieldValue(fields, "EligibleBranchId") == null || Convert.ToInt32(FieldValue(fields, "EligibleBranchId")) == 0 ? (int?)null : Convert.ToInt32(FieldValue(fields, "EligibleBranchId"));
                var usage = FieldText(fields, "UsageLimit"); int parsedUsage; int? usageLimit = int.TryParse(usage, out parsedUsage) && parsedUsage > 0 ? parsedUsage : (int?)null;
                var discountType = FieldText(fields, "DiscountType");
                repository.SaveAdminPromotion(id, FieldText(fields, "PromoCode"), FieldText(fields, "Description"), discountType == "Fixed" ? "Fixed PHP" : discountType, FieldDecimal(fields, "DiscountValue"), FieldDecimal(fields, "MinimumSpend"), usageLimit, ((DateTimePicker)fields["StartDate"]).Value, ((DateTimePicker)fields["ExpiryDate"]).Value, branchId, FieldBool(fields, "IsActive"), username);
            }
            else if (entity == "Rewards") repository.SaveAdminReward(id, FieldText(fields, "TierCode"), (int)FieldDecimal(fields, "RequiredPoints"), FieldDecimal(fields, "DiscountPercent"), FieldDecimal(fields, "MinimumOrder"), (int)FieldDecimal(fields, "ValidityDays"), FieldBool(fields, "IsActive"), username);
            else repository.SaveAdminBranch(id, FieldText(fields, "BranchCode"), FieldText(fields, "BranchName"), FieldText(fields, "Address"), FieldText(fields, "City"), FieldText(fields, "ManagerName"), FieldText(fields, "BranchEmail"), FieldText(fields, "OperatingHours"), FieldBool(fields, "Status"), username);
        }

        private void ArchiveAdminWithConfirmation(string module, int id, Action reload)
        {
            if (MessageBox.Show(this, "Archive or deactivate this record?", "Confirm archive", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { repository.ArchiveAdminRecord(module, id, username); reload(); }
            catch (Exception exception) { MessageBox.Show(this, "The record could not be archived. " + exception.Message, "Archive error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private static string AdminArchiveModule(string entity)
        {
            if (entity == "Services") return "Service Catalog";
            if (entity == "Tiers") return "Client Tiers";
            if (entity == "Promos") return "Promos & Discounts";
            if (entity == "Rewards") return "Loyalty Program";
            if (entity == "Branches") return "Manage Branches";
            return "Material";
        }

        private static string FieldText(Dictionary<string, Control> fields, string key)
        {
            if (!fields.ContainsKey(key)) return string.Empty;
            var control = fields[key];
            if (control is TextBox) return ((TextBox)control).Text.Trim();
            if (control is ComboBox)
            {
                var option = ((ComboBox)control).SelectedItem as AdminOption;
                return option == null ? Convert.ToString(((ComboBox)control).SelectedItem) : option.Label;
            }
            return control.Text.Trim();
        }

        private static object FieldValue(Dictionary<string, Control> fields, string key)
        {
            if (!fields.ContainsKey(key)) return null;
            var combo = fields[key] as ComboBox;
            if (combo == null || combo.SelectedItem == null) return null;
            var option = combo.SelectedItem as AdminOption;
            return option == null ? combo.SelectedItem : option.Value;
        }

        private static decimal FieldDecimal(Dictionary<string, Control> fields, string key)
        {
            decimal value;
            return decimal.TryParse(FieldText(fields, key), NumberStyles.Number, CultureInfo.CurrentCulture, out value) ? value : 0m;
        }

        private static bool FieldBool(Dictionary<string, Control> fields, string key)
        {
            return fields.ContainsKey(key) && fields[key] is CheckBox && ((CheckBox)fields[key]).Checked;
        }

        private void ShowAdminAnalytics()
        {
            ClearPage("BI & Sales Analytics");
            contentPanel.AutoScroll = false;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 116F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            heading.Controls.Add(new Label { Text = "BI & Sales Analytics", AutoSize = false, Location = new Point(0, 4), Size = new Size(540, 30), ForeColor = Navy, Font = new Font("Segoe UI", 17F, FontStyle.Bold), AutoEllipsis = true });
            var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var lastMonth = currentMonth.AddMonths(-1);
            var lastMonthLabel = lastMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            heading.Controls.Add(new Label { Text = lastMonth.ToString("dd", CultureInfo.InvariantCulture) + "–" + lastMonth.AddMonths(1).AddDays(-1).ToString("dd MMMM yyyy", CultureInfo.InvariantCulture) + "  ·  Compared with " + lastMonth.AddMonths(-1).ToString("MMMM yyyy", CultureInfo.InvariantCulture), AutoSize = false, Location = new Point(1, 37), Size = new Size(550, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            var filterFlow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, Height = 40, Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            adminBiBranchFilter = new ComboBox { Width = 150, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 0, 0) };
            adminBiBranchRows = repository.GetAdminBiBranches(); adminBiBranchFilter.Items.Add("All branches");
            foreach (DataRow branch in adminBiBranchRows.Rows) adminBiBranchFilter.Items.Add(Convert.ToString(branch["BranchName"]));
            adminBiBranchFilter.SelectedIndex = 0;
            filterFlow.Controls.Add(adminBiBranchFilter);
            heading.Controls.Add(filterFlow);
            heading.Resize += delegate { filterFlow.Left = Math.Max(0, heading.ClientSize.Width - filterFlow.Width); };
            layout.Controls.Add(heading, 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var index = 0; index < 4; index++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            adminBiMetricValues = new Label[4]; adminBiMetricTitles = new Label[4]; adminBiMetricDetails = new Label[4]; adminBiMetricBadges = new Label[4];
            metrics.Controls.Add(AdminBiMetricCard("Gross Revenue", "PHP 0", "+12.8%", "vs. last month · all branches", 0, delegate { OpenAdminExecutiveReport("Executive sales summary"); }), 0, 0);
            metrics.Controls.Add(AdminBiMetricCard("Retention Rate", "0.0%", "+4.2 pts", "Returning customers this month", 1, delegate { NavigateToWorkspace("Loyalty Program"); }), 1, 0);
            metrics.Controls.Add(AdminBiMetricCard("At-Risk Clients", "0", "Needs action", "No purchase in the last 60 days", 2, delegate { NavigateToWorkspace("Client Tiers"); }), 2, 0);
            metrics.Controls.Add(AdminBiMetricCard("Quote Win Rate", "0.0%", "+3.6 pts", "0 won of 0 issued quotes", 3, delegate { NavigateToWorkspace("Promos & Discounts"); }), 3, 0);
            layout.Controls.Add(metrics, 0, 1);

            var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 5, 0, 5) };
            for (var index = 0; index < 3; index++) charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
            charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F)); charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            adminBiChartPanels = new Panel[6];
            charts.Controls.Add(AdminBiChartCard("Monthly Revenue Trend", "Revenue by branch · PHP thousands", "line", 0), 0, 0);
            charts.Controls.Add(AdminBiChartCard("Sales by Print Category", lastMonthLabel + " · PHP thousands", "column", 1), 1, 0);
            charts.Controls.Add(AdminBiChartCard("Customer Retention Breakdown", "Returning, new, and at-risk clients", "donut", 2), 2, 0);
            charts.Controls.Add(AdminBiChartCard("Branch Revenue Comparison", lastMonthLabel + " · PHP", "horizontal", 3), 0, 1);
            charts.Controls.Add(AdminBiChartCard("Quote Conversion Funnel", "Issued, qualified, accepted, and won · " + lastMonthLabel, "funnel", 4), 1, 1);
            charts.Controls.Add(AdminBiChartCard("Material Cost vs. Gross Margin", "PHP thousands · gross margin and material cost", "area", 5), 2, 1);
            layout.Controls.Add(charts, 0, 2);
            contentPanel.Controls.Add(layout);
            adminBiBranchFilter.SelectedIndexChanged += delegate { RefreshAdminAnalytics(); };
            RefreshAdminAnalytics();
        }

        private Control AdminBiMetricCard(string title, string initialValue, string pill, string detail, int index, Action navigate)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 8, 12, 8) };
            var titleLabel = new Label { Text = title, AutoSize = false, Location = new Point(12, 10), Size = new Size(170, 20), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 9F, FontStyle.Regular), AutoEllipsis = true };
            card.Controls.Add(titleLabel);
            var pillColors = index == 2 ? new[] { Color.FromArgb(254, 243, 199), Color.FromArgb(180, 83, 9) } : new[] { Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61) };
            var badge = new Label { Text = pill, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 9), Size = new Size(86, 20), BackColor = pillColors[0], ForeColor = pillColors[1], Font = new Font("Segoe UI", 7F, FontStyle.Bold) };
            adminBiMetricBadges[index] = badge;
            card.Controls.Add(badge);
            card.Resize += delegate { if (!card.IsDisposed) { badge.Left = card.ClientSize.Width - badge.Width - 12; titleLabel.Width = Math.Max(90, badge.Left - titleLabel.Left - 8); } };
            var value = new Label { Text = initialValue, AutoSize = false, Location = new Point(12, 36), Size = new Size(240, 36), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold), AutoEllipsis = true };
            adminBiMetricValues[index] = value; card.Controls.Add(value);
            var detailLabel = new Label { Text = detail, AutoSize = false, Location = new Point(12, 78), Size = new Size(240, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true };
            adminBiMetricTitles[index] = (Label)card.Controls[0]; adminBiMetricDetails[index] = detailLabel; card.Controls.Add(detailLabel);
            MakeKpiCardClickable(card, navigate);
            return card;
        }

        private void OpenAdminExecutiveReport(string reportType)
        {
            NavigateToWorkspace("Executive Reports");
            if (adminExecutiveReportTypeFilter == null || adminExecutiveReportTypeFilter.IsDisposed) return;
            var index = adminExecutiveReportTypeFilter.Items.IndexOf(reportType);
            if (index >= 0) adminExecutiveReportTypeFilter.SelectedIndex = index;
        }

        private Control AdminBiChartCard(string title, string subtitle, string kind, int index)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 9, 9), Padding = new Padding(10) };
            var header = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, AutoSize = false, Location = new Point(0, 0), Size = new Size(360, 20), ForeColor = Navy, Font = new Font("Segoe UI", 8F, FontStyle.Bold), AutoEllipsis = true });
            header.Controls.Add(new Label { Text = subtitle, AutoSize = false, Location = new Point(0, 21), Size = new Size(360, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7F), AutoEllipsis = true });
            var plot = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Tag = Tuple.Create(title, subtitle, kind, (DataTable)null) };
            plot.Paint += AdminBiChart_Paint; adminBiChartPanels[index] = plot;
            card.Controls.Add(plot); card.Controls.Add(header); return card;
        }

        private void RefreshAdminAnalytics()
        {
            if (adminBiBranchFilter == null || adminBiBranchFilter.IsDisposed || adminBiMetricValues == null || adminBiMetricTitles == null || adminBiMetricDetails == null || adminBiMetricBadges == null) return;
            var branchId = SelectedAdminBranchId();
            var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fromDate = currentMonth.AddMonths(-1);
            var chartFrom = currentMonth.AddMonths(-6);
            adminBiMetricDetails[0].Text = branchId == 0 ? "vs. last month · all branches" : "vs. last month · " + Convert.ToString(adminBiBranchFilter.Text);
            var summary = repository.GetAdminBiSummary(branchId, fromDate);
            if (summary.Rows.Count > 0)
            {
                var row = summary.Rows[0];
                adminBiMetricValues[0].Text = "PHP " + Convert.ToDecimal(row["GrossRevenue"]).ToString("N0");
                adminBiMetricValues[1].Text = Convert.ToDecimal(row["RetentionRate"]).ToString("N1") + "%";
                adminBiMetricValues[2].Text = Convert.ToInt32(row["AtRiskClients"]).ToString("N0");
                adminBiMetricValues[3].Text = Convert.ToDecimal(row["QuoteWinRate"]).ToString("N1") + "%";
                adminBiMetricTitles[0].Text = "Gross Revenue";
                adminBiMetricDetails[1].Text = "Returning customers this month";
                adminBiMetricDetails[2].Text = "No purchase in the last 60 days";
                adminBiMetricDetails[3].Text = Convert.ToInt32(row["WonQuotes"]).ToString("N0") + " won of " + Convert.ToInt32(row["IssuedQuotes"]).ToString("N0") + " issued quotes";
                var previous = Convert.ToDecimal(row["PreviousGrossRevenue"]);
                var revenueChange = previous <= 0m ? 0m : 100m * (Convert.ToDecimal(row["GrossRevenue"]) - previous) / previous;
                adminBiMetricBadges[0].Text = (revenueChange >= 0m ? "+" : string.Empty) + revenueChange.ToString("N1") + "%";
            }
            SetAdminBiChartData(0, repository.GetAdminBiMonthlyBranchRevenue(branchId, chartFrom, 6));
            SetAdminBiChartData(1, repository.GetAdminBiServiceVolume(branchId, chartFrom));
            SetAdminBiChartData(2, repository.GetAdminBiRetentionBreakdown(branchId));
            SetAdminBiChartData(3, repository.GetAdminBiBranchComparison(branchId, chartFrom));
            SetAdminBiChartData(4, repository.GetAdminBiQuoteFunnel(branchId, fromDate, fromDate.AddMonths(1)));
            SetAdminBiChartData(5, repository.GetAdminBiCostProfitTrend(branchId, chartFrom, 6));
        }

        private void SetAdminBiChartData(int index, DataTable data)
        {
            if (adminBiChartPanels == null || index < 0 || index >= adminBiChartPanels.Length) return;
            var panel = adminBiChartPanels[index]; if (panel == null || panel.IsDisposed) return;
            var current = panel.Tag as Tuple<string, string, string, DataTable>;
            if (current != null) panel.Tag = Tuple.Create(current.Item1, current.Item2, current.Item3, data);
            panel.Invalidate();
        }

        private void OpenAdminRetentionActionDialog()
        {
            var dialog = new Form { Text = "Document BI Retention Action", ClientSize = new Size(620, 520), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F) };
            var header = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Blue };
            header.Controls.Add(new Label { Text = "DOCUMENT RETENTION ACTION", AutoSize = true, Location = new Point(24, 21), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold) }); dialog.Controls.Add(header);
            dialog.Controls.Add(new Label { Text = "BI TRIGGER", AutoSize = true, Location = new Point(24, 92), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var trigger = new ComboBox { Location = new Point(24, 114), Size = new Size(272, 36), DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 9F), MaxLength = 120 };
            trigger.Items.AddRange(new object[] { "At-Risk VIP > 45 days", "Drop in order frequency", "High loyalty engagement", "Open service complaint", "Quote inactivity" }); trigger.Text = "At-Risk VIP > 45 days"; dialog.Controls.Add(trigger);
            dialog.Controls.Add(new Label { Text = "TARGET CLIENT", AutoSize = true, Location = new Point(316, 92), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var client = new TextBox { Location = new Point(316, 114), Size = new Size(280, 36), MaxLength = 120, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(client, "Client name or business..."); dialog.Controls.Add(client);
            dialog.Controls.Add(new Label { Text = "ACTION TAKEN", AutoSize = true, Location = new Point(24, 166), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var action = new ComboBox { Location = new Point(24, 188), Size = new Size(272, 36), DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 9F), MaxLength = 80 };
            action.Items.AddRange(new object[] { "Win-Back Promo Offer", "Personal Follow-Up", "Loyalty Reward", "Service-Recovery Offer", "Quote Follow-Up" }); action.Text = "Win-Back Promo Offer"; dialog.Controls.Add(action);
            dialog.Controls.Add(new Label { Text = "DOCUMENTED BI REASON", AutoSize = true, Location = new Point(24, 240), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var reason = new TextBox { Location = new Point(24, 262), Size = new Size(572, 112), Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 500, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(reason, "Describe the metric evidence and why this retention action was chosen..."); dialog.Controls.Add(reason);
            dialog.Controls.Add(new Label { Text = "SCOPE: " + Convert.ToString(adminBiBranchFilter.Text), AutoSize = true, Location = new Point(24, 390), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
            var cancel = ActionButton("Cancel", false); cancel.Location = new Point(378, 448); cancel.Size = new Size(96, 36); cancel.DialogResult = DialogResult.Cancel; dialog.Controls.Add(cancel);
            var save = ActionButton("Save BI Action", true); save.Location = new Point(484, 448); save.Size = new Size(112, 36); dialog.Controls.Add(save);
            save.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(trigger.Text) || string.IsNullOrWhiteSpace(client.Text) || string.IsNullOrWhiteSpace(action.Text) || string.IsNullOrWhiteSpace(reason.Text)) { MessageBox.Show(dialog, "Complete the BI trigger, target client, action taken, and documented reason.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (MessageBox.Show(dialog, "Save this documented BI retention action?", "Confirm retention action", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    var selectedBranchId = SelectedAdminBranchId();
                    repository.AddAdminBiRetentionAction(selectedBranchId == 0 ? (int?)null : selectedBranchId, trigger.Text, client.Text, action.Text, reason.Text, username);
                    dialog.DialogResult = DialogResult.OK; dialog.Close(); RefreshAdminAnalytics();
                }
                catch (Exception exception) { MessageBox.Show(dialog, "The BI retention action could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.AcceptButton = save; dialog.CancelButton = cancel; dialog.ShowDialog(this);
        }

        private int SelectedAdminBranchId()
        {
            if (adminBiBranchFilter == null || adminBiBranchFilter.SelectedIndex <= 0 || adminBiBranchRows == null) return 0;
            var rowIndex = adminBiBranchFilter.SelectedIndex - 1;
            return rowIndex < adminBiBranchRows.Rows.Count ? Convert.ToInt32(adminBiBranchRows.Rows[rowIndex]["BranchId"]) : 0;
        }

        private void AdminBiChart_Paint(object sender, PaintEventArgs e)
        {
            var chart = sender as Panel;
            var model = chart == null ? null : chart.Tag as Tuple<string, string, string, DataTable>;
            if (model == null || chart.ClientSize.Width < 40 || chart.ClientSize.Height < 45) return;
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var data = model.Item4;
            if (data == null || data.Rows.Count == 0)
            {
                DrawAdminBiText(g, "No matching data for this branch and date range", 8F, FontStyle.Regular, new Rectangle(4, 4, chart.ClientSize.Width - 8, chart.ClientSize.Height - 8), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }
            if (model.Item3 == "line") DrawAdminBiLine(g, chart.ClientSize, data);
            else if (model.Item3 == "column") DrawAdminBiColumns(g, chart.ClientSize, data);
            else if (model.Item3 == "donut") DrawAdminBiDonut(g, chart.ClientSize, data);
            else if (model.Item3 == "horizontal") DrawAdminBiComparison(g, chart.ClientSize, data);
            else if (model.Item3 == "funnel") DrawAdminBiFunnel(g, chart.ClientSize, data);
            else DrawAdminBiArea(g, chart.ClientSize, data);
        }

        private static void DrawAdminBiLine(Graphics g, Size size, DataTable data)
        {
            var plot = new Rectangle(34, 20, Math.Max(10, size.Width - 48), Math.Max(10, size.Height - 54));
            var columns = new List<string>();
            var preferred = new[] { "Main", "North", "South", "Paid", "Unpaid" };
            foreach (var columnName in preferred)
            {
                if (data.Columns.Contains(columnName)) columns.Add(columnName);
            }
            if (columns.Count == 0)
            {
                foreach (DataColumn column in data.Columns)
                {
                    if (!column.ColumnName.Equals("Label", StringComparison.OrdinalIgnoreCase)
                        && column.DataType != typeof(string)
                        && column.DataType != typeof(bool))
                    {
                        columns.Add(column.ColumnName);
                    }
                }
            }
            if (columns.Count == 0)
            {
                DrawAdminBiText(g, "No chart values available", 8F, FontStyle.Regular, new Rectangle(4, 4, size.Width - 8, size.Height - 8), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }

            var max = 1d;
            foreach (DataRow row in data.Rows)
            {
                foreach (var columnName in columns)
                {
                    if (row[columnName] != DBNull.Value)
                        max = Math.Max(max, Convert.ToDouble(row[columnName]));
                }
            }
            DrawAdminBiGrid(g, plot);

            var palette = new[] { Blue, Orange, Color.FromArgb(13, 148, 136), Color.FromArgb(124, 58, 237), Color.FromArgb(236, 72, 153), Color.FromArgb(8, 145, 178) };
            var legendColors = new Color[columns.Count];
            for (var series = 0; series < columns.Count; series++)
            {
                var color = palette[series % palette.Length]; legendColors[series] = color;
                var points = new List<PointF>();
                for (var i = 0; i < data.Rows.Count; i++)
                {
                    var x = plot.Left + (data.Rows.Count == 1 ? plot.Width / 2F : i * plot.Width / (float)(data.Rows.Count - 1));
                    var value = data.Rows[i][columns[series]] == DBNull.Value ? 0d : Convert.ToDouble(data.Rows[i][columns[series]]);
                    points.Add(new PointF(x, plot.Bottom - (float)(value / max) * plot.Height));
                    if (series == 0 && data.Columns.Contains("Label"))
                        DrawAdminBiText(g, Convert.ToString(data.Rows[i]["Label"]), 6.5F, FontStyle.Regular, new Rectangle((int)x - 24, plot.Bottom + 4, 48, 16), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
                }
                using (var pen = new Pen(color, 2F)) if (points.Count > 1) g.DrawLines(pen, points.ToArray());
                using (var brush = new SolidBrush(color))
                {
                    for (var i = 0; i < points.Count; i++) g.FillEllipse(brush, points[i].X - 2.5F, points[i].Y - 2.5F, 5, 5);
                }
            }
            DrawAdminBiLegend(g, size, columns.ToArray(), legendColors);
        }

        private static void DrawAdminBiColumns(Graphics g, Size size, DataTable data)
        {
            var plot = new Rectangle(24, 24, Math.Max(10, size.Width - 38), Math.Max(10, size.Height - 60));
            var max = 1d; foreach (DataRow row in data.Rows) max = Math.Max(max, Convert.ToDouble(row["Value"]));
            DrawAdminBiGrid(g, plot); var slot = plot.Width / Math.Max(1, data.Rows.Count);
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var value = Convert.ToDouble(data.Rows[i]["Value"]); var height = (float)(plot.Height * value / max); var barWidth = Math.Max(10, (int)(slot * 0.48));
                var rect = new Rectangle(plot.Left + i * slot + (slot - barWidth) / 2, plot.Bottom - (int)height, barWidth, (int)Math.Max(2, height));
                using (var brush = new SolidBrush(i == 0 ? Orange : Blue)) g.FillRectangle(brush, rect);
                DrawAdminBiText(g, value.ToString("N0"), 7F, FontStyle.Bold, new Rectangle(rect.Left - 15, rect.Top - 18, rect.Width + 30, 16), Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
                DrawAdminBiText(g, Convert.ToString(data.Rows[i]["Label"]), 6.5F, FontStyle.Regular, new Rectangle(plot.Left + i * slot, plot.Bottom + 3, slot, 25), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.WordBreak);
            }
        }

        private static void DrawAdminBiDonut(Graphics g, Size size, DataTable data)
        {
            var diameter = Math.Min(size.Height - 32, size.Width / 2); var x = Math.Max(8, (size.Width - diameter) / 2 - 30); var y = Math.Max(4, (size.Height - diameter) / 2 + 5);
            var total = 0d; foreach (DataRow row in data.Rows) total += Convert.ToDouble(row["Value"]);
            if (total <= 0) return;
            var colors = new[] { Blue, Color.FromArgb(59, 130, 246), Orange }; var start = -90F;
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var value = Convert.ToDouble(data.Rows[i]["Value"]); var sweep = (float)(value * 360 / total);
                using (var brush = new SolidBrush(colors[i % colors.Length])) g.FillPie(brush, x, y, diameter, diameter, start, sweep);
                start += sweep;
            }
            var hole = new Rectangle(x + diameter / 4, y + diameter / 4, diameter / 2, diameter / 2);
            using (var brush = new SolidBrush(Color.White)) g.FillEllipse(brush, hole);
            var retained = 0d; foreach (DataRow row in data.Rows) if (Convert.ToString(row["Label"]) == "Returning") retained = Convert.ToDouble(row["Value"]);
            var retainedPercent = total <= 0 ? 0 : retained * 100d / total;
            DrawAdminBiText(g, retainedPercent.ToString("N1") + "%", 11F, FontStyle.Bold, new Rectangle(hole.X, hole.Y + 1, hole.Width, hole.Height / 2), Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            DrawAdminBiText(g, "retained", 6.5F, FontStyle.Regular, new Rectangle(hole.X, hole.Y + hole.Height / 2, hole.Width, hole.Height / 2), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            var legendX = x + diameter + 12; var legendY = y + 8;
            for (var i = 0; i < data.Rows.Count; i++)
            {
                using (var brush = new SolidBrush(colors[i % colors.Length])) g.FillRectangle(brush, legendX, legendY + i * 31, 9, 9);
                DrawAdminBiText(g, Convert.ToString(data.Rows[i]["Label"]) + "  " + Convert.ToDouble(data.Rows[i]["Value"]).ToString("N0"), 7F, FontStyle.Regular, new Rectangle(legendX + 14, legendY + i * 31 - 4, Math.Max(55, size.Width - legendX - 20), 22), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static void DrawAdminBiComparison(Graphics g, Size size, DataTable data)
        {
            var max = 1d; foreach (DataRow row in data.Rows) max = Math.Max(max, Convert.ToDouble(row["Revenue"]));
            var plotTop = 24; var rowHeight = Math.Max(32, (size.Height - 58) / Math.Max(1, data.Rows.Count)); var labelWidth = Math.Min(92, size.Width / 3); var barLeft = labelWidth + 8; var barWidth = Math.Max(10, size.Width - barLeft - 125);
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var row = data.Rows[i]; var y = plotTop + i * rowHeight;
                DrawAdminBiText(g, Convert.ToString(row["Label"]), 7F, FontStyle.Regular, new Rectangle(0, y, labelWidth, 22), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                using (var track = new SolidBrush(Color.FromArgb(241, 245, 249))) g.FillRectangle(track, barLeft, y + 3, barWidth, 14);
                var revenueWidth = (int)(barWidth * Convert.ToDouble(row["Revenue"]) / max);
                using (var brush = new SolidBrush(i == 0 ? Orange : Blue)) g.FillRectangle(brush, barLeft, y + 3, Math.Max(2, revenueWidth), 14);
                var val = Convert.ToDouble(row["Revenue"]);
                DrawAdminBiText(g, $"PHP {val:N0}", 6.5F, FontStyle.Bold, new Rectangle(barLeft + barWidth + 4, y, 115, 20), Navy, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static void DrawAdminBiFunnel(Graphics g, Size size, DataTable data)
        {
            var colors = new[] { Blue, Color.FromArgb(52, 89, 160), Color.FromArgb(76, 115, 180), Orange };
            var centerX = size.Width / 2; var maxWidth = Math.Max(140, size.Width - 46); var rowHeight = Math.Max(28, (size.Height - 34) / Math.Max(1, data.Rows.Count)); var max = data.Rows.Count == 0 ? 1d : Math.Max(1d, Convert.ToDouble(data.Rows[0]["Value"]));
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var row = data.Rows[i]; var y = 4 + i * rowHeight; var value = Convert.ToDouble(row["Value"]); var width = Math.Min(maxWidth, Math.Max(140, (int)(maxWidth * value / max))); var left = centerX - width / 2;
                using (var path = new GraphicsPath()) using (var brush = new SolidBrush(colors[i % colors.Length]))
                {
                    path.AddPolygon(new[] { new Point(left, y), new Point(left + width, y), new Point(left + width - 8, y + 18), new Point(left + 8, y + 18) }); g.FillPath(brush, path);
                }
                DrawAdminBiText(g, Convert.ToString(row["Label"]) + "   " + value.ToString("N0"), 7F, FontStyle.Bold, new Rectangle(left, y, width, 18), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            var winRate = data.Rows.Count == 0 || Convert.ToDouble(data.Rows[0]["Value"]) == 0 ? 0d : 100d * Convert.ToDouble(data.Rows[data.Rows.Count - 1]["Value"]) / Convert.ToDouble(data.Rows[0]["Value"]);
            DrawAdminBiText(g, $"{winRate:N1}% overall conversion", 6.5F, FontStyle.Bold, new Rectangle(0, size.Height - 16, size.Width, 15), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static void DrawAdminBiArea(Graphics g, Size size, DataTable data)
        {
            var plot = new Rectangle(34, 21, Math.Max(10, size.Width - 48), Math.Max(10, size.Height - 55)); var max = 1d;
            foreach (DataRow row in data.Rows) max = Math.Max(max, Math.Max(Convert.ToDouble(row["MaterialCost"]), Convert.ToDouble(row["GrossProfit"])));
            DrawAdminBiGrid(g, plot);
            var cost = new List<PointF>(); var profit = new List<PointF>();
            for (var i = 0; i < data.Rows.Count; i++)
            {
                var x = plot.Left + (data.Rows.Count == 1 ? plot.Width / 2F : i * plot.Width / (float)(data.Rows.Count - 1));
                cost.Add(new PointF(x, plot.Bottom - (float)(Convert.ToDouble(data.Rows[i]["MaterialCost"]) / max) * plot.Height));
                profit.Add(new PointF(x, plot.Bottom - (float)(Convert.ToDouble(data.Rows[i]["GrossProfit"]) / max) * plot.Height));
                DrawAdminBiText(g, Convert.ToString(data.Rows[i]["Label"]), 7F, FontStyle.Regular, new Rectangle((int)x - 24, plot.Bottom + 4, 48, 16), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            }
            DrawAdminBiAreaSeries(g, plot, profit, Color.FromArgb(80, 30, 58, 138), Blue);
            DrawAdminBiAreaSeries(g, plot, cost, Color.FromArgb(85, 249, 115, 22), Orange);
            DrawAdminBiLegend(g, size, new[] { "Gross margin", "Material cost" }, new[] { Blue, Orange });
        }

        private static void DrawAdminBiAreaSeries(Graphics g, Rectangle plot, List<PointF> points, Color fill, Color line)
        {
            if (points.Count == 0) return;
            var polygon = new List<PointF>(points); polygon.Add(new PointF(points[points.Count - 1].X, plot.Bottom)); polygon.Add(new PointF(points[0].X, plot.Bottom));
            using (var path = new GraphicsPath()) using (var brush = new SolidBrush(fill)) using (var pen = new Pen(line, 1.8F))
            {
                path.AddPolygon(polygon.ToArray()); g.FillPath(brush, path); if (points.Count > 1) g.DrawLines(pen, points.ToArray());
            }
        }

        private static void DrawAdminBiGrid(Graphics g, Rectangle plot)
        {
            using (var pen = new Pen(Color.FromArgb(226, 232, 240)))
                for (var i = 0; i < 4; i++) { var y = plot.Top + i * plot.Height / 3; g.DrawLine(pen, plot.Left, y, plot.Right, y); }
        }

        private static void DrawAdminBiLegend(Graphics g, Size size, string[] labels, Color[] colors)
        {
            var totalWidth = labels.Length * 100; var x = Math.Max(6, (size.Width - totalWidth) / 2); var y = size.Height - 15;
            for (var i = 0; i < labels.Length; i++)
            {
                using (var brush = new SolidBrush(colors[i])) g.FillRectangle(brush, x + i * 100, y + 3, 9, 8);
                DrawAdminBiText(g, labels[i], 6.5F, FontStyle.Regular, new Rectangle(x + i * 100 + 13, y - 2, 84, 16), Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static void DrawAdminBiText(Graphics graphics, string text, float size, FontStyle style, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            using (var font = new Font("Segoe UI", size, style)) TextRenderer.DrawText(graphics, text, font, bounds, color, flags);
        }

        private Control AdminChart(string title, DataTable data)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(8), Margin = new Padding(0, 0, 8, 8) };
            var chart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            chart.Tag = Tuple.Create(title, data);
            chart.Paint += AdminChart_Paint;
            card.Controls.Add(chart);
            return card;
        }

        private void AdminChart_Paint(object sender, PaintEventArgs e)
        {
            var chart = sender as Panel;
            var details = chart == null ? null : chart.Tag as Tuple<string, DataTable>;
            if (details == null) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var titleFont = new Font("Segoe UI", 7.5F, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, details.Item1, titleFont, new Rectangle(4, 2, chart.ClientSize.Width - 8, 22), Navy, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            var rows = details.Item2.Rows;
            var count = Math.Min(6, rows.Count);
            if (count == 0)
            {
                TextRenderer.DrawText(e.Graphics, "No data yet", Font, new Rectangle(6, 30, chart.ClientSize.Width - 12, chart.ClientSize.Height - 34), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            var valueColumn = details.Item2.Columns.Contains("Value") ? "Value" : details.Item2.Columns[1].ColumnName;
            var maximum = 1d;
            for (var index = 0; index < count; index++) maximum = Math.Max(maximum, Convert.ToDouble(rows[index][valueColumn]));
            var top = 29;
            var bottom = Math.Max(top + 1, chart.ClientSize.Height - 28);
            var availableWidth = chart.ClientSize.Width - 18;
            var slot = availableWidth / count;
            for (var index = 0; index < count; index++)
            {
                var label = Convert.ToString(rows[index][0]);
                var value = Convert.ToDouble(rows[index][valueColumn]);
                var barHeight = (int)Math.Max(2, (bottom - top - 8) * value / maximum);
                var barWidth = Math.Max(5, (int)(slot * 0.52));
                var x = 9 + index * slot + (slot - barWidth) / 2;
                var bounds = new Rectangle(x, bottom - barHeight, barWidth, barHeight);
                using (var path = RoundedPath(bounds, Math.Min(6, barWidth / 2)))
                using (var brush = new SolidBrush(index == 0 ? Orange : Blue)) e.Graphics.FillPath(brush, path);
                TextRenderer.DrawText(e.Graphics, label, new Font("Segoe UI", 6F), new Rectangle(5 + index * slot, bottom + 3, slot, 20), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static DataTable GroupCounts(DataTable source, string columnName)
        {
            var result = new DataTable(); result.Columns.Add("Label"); result.Columns.Add("Value", typeof(int));
            if (source == null || !source.Columns.Contains(columnName)) return result;
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in source.Rows)
            {
                var key = row.IsNull(columnName) || string.IsNullOrWhiteSpace(Convert.ToString(row[columnName])) ? "Other" : Convert.ToString(row[columnName]);
                if (!counts.ContainsKey(key)) counts[key] = 0;
                counts[key]++;
            }
            AddTopCounts(counts, result);
            return result;
        }

        private static DataTable GroupStock(DataTable source)
        {
            var result = new DataTable(); result.Columns.Add("Label"); result.Columns.Add("Value", typeof(int));
            if (source == null || !source.Columns.Contains("Category")) return result;
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in source.Rows)
            {
                var key = Convert.ToString(row["Category"]);
                if (!counts.ContainsKey(key)) counts[key] = 0;
                counts[key] += Convert.ToInt32(Math.Max(0, Convert.ToDecimal(row["QuantityOnHand"])));
            }
            AddTopCounts(counts, result);
            return result;
        }

        private static void AddTopCounts(Dictionary<string, int> counts, DataTable result)
        {
            var pairs = new List<KeyValuePair<string, int>>(counts);
            pairs.Sort(delegate(KeyValuePair<string, int> left, KeyValuePair<string, int> right) { return right.Value.CompareTo(left.Value); });
            for (var index = 0; index < pairs.Count && index < 6; index++) result.Rows.Add(pairs[index].Key, pairs[index].Value);
        }

        private static DataTable MonthlyOrderCounts(DataTable source)
        {
            var result = new DataTable(); result.Columns.Add("Label"); result.Columns.Add("Value", typeof(int));
            if (source == null || !source.Columns.Contains("CreatedAt")) return result;
            for (var offset = 5; offset >= 0; offset--)
            {
                var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-offset);
                var count = 0;
                foreach (DataRow row in source.Rows) if (!row.IsNull("CreatedAt") && Convert.ToDateTime(row["CreatedAt"]).Year == month.Year && Convert.ToDateTime(row["CreatedAt"]).Month == month.Month) count++;
                result.Rows.Add(month.ToString("MMM"), count);
            }
            return result;
        }

        private void ShowAdminReports(string title)
        {
            ClearPage(title);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE / ADMINISTRATION / EXECUTIVE REPORTS", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = "Executive Reports", AutoSize = true, Location = new Point(0, 18), ForeColor = Navy, Font = new Font("Segoe UI", 17F, FontStyle.Bold) });
            layout.Controls.Add(heading, 0, 0);
            var filters = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 0, 8) };
            var filterLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 5; i++) filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, i == 4 ? 25F : 18.75F)); filterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F)); filterLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); filters.Controls.Add(filterLayout);
            var reportType = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 8, 0) }; reportType.Items.AddRange(new object[] { "Executive sales summary", "Branch performance breakdown", "Customer retention & loyalty audit", "Supplier & material cost report", "Promotions & quotes conversion report" }); reportType.SelectedIndex = 0; adminExecutiveReportTypeFilter = reportType;
            var branchFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 8, 0) }; var branchRows = repository.GetAdminBiBranches(); branchFilter.Items.Add("All branches"); foreach (DataRow branch in branchRows.Rows) branchFilter.Items.Add(Convert.ToString(branch["BranchName"])); branchFilter.SelectedIndex = 0;
            var from = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1), Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 8, 0) };
            var to = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddDays(-1), Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 8, 0) };
            var preview = ActionButton("Generate & Print Report", true); preview.Dock = DockStyle.Fill; preview.Margin = new Padding(0, 2, 0, 0); preview.UseMnemonic = false;
            var filterLabels = new[] { "REPORT TYPE", "BRANCH", "DATE RANGE · FROM", "DATE RANGE · TO", "" };
            for (var i = 0; i < filterLabels.Length; i++) filterLayout.Controls.Add(new Label { Text = filterLabels[i], Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, i, 0);
            filterLayout.Controls.Add(reportType, 0, 1); filterLayout.Controls.Add(branchFilter, 1, 1); filterLayout.Controls.Add(from, 2, 1); filterLayout.Controls.Add(to, 3, 1); filterLayout.Controls.Add(preview, 4, 1);
            layout.Controls.Add(filters, 0, 1);
            var previewCanvas = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(241, 245, 249), Margin = Padding.Empty };
            previewCanvas.Controls.Add(new Label { Text = "PRINT PREVIEW", AutoSize = true, Location = new Point(4, 2), ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
            var paper = new Panel { Location = new Point(0, 28), Size = new Size(860, 550), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            paper.Paint += delegate(object sender, PaintEventArgs e) { using (var brush = new SolidBrush(Orange)) e.Graphics.FillRectangle(brush, 0, 0, paper.Width, 3); };
            paper.Controls.Add(new Label { Text = "PrintCraft", AutoSize = true, Location = new Point(24, 20), ForeColor = Blue, Font = new Font("Segoe UI", 17F, FontStyle.Bold) });
            var reportTitle = new Label { Text = "EXECUTIVE SALES SUMMARY", AutoSize = true, Location = new Point(26, 51), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), UseMnemonic = false }; paper.Controls.Add(reportTitle);
            var reportId = new Label { Text = "REPORT ID ER-" + DateTime.Today.ToString("yyyy-MM") + "-001", AutoSize = true, Location = new Point(520, 27), ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) }; paper.Controls.Add(reportId);
            var reportPeriod = new Label { Text = string.Empty, AutoSize = false, Location = new Point(26, 76), Size = new Size(680, 20), ForeColor = Muted, Font = new Font("Segoe UI", 8F) }; paper.Controls.Add(reportPeriod);
            var metricLayout = new TableLayoutPanel { Location = new Point(24, 108), Size = new Size(810, 62), ColumnCount = 4, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 4; i++) metricLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F)); metricLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var metricValues = new Label[4]; var metricNames = new[] { "Gross revenue", "Gross margin", "Completed jobs", "Retention rate" };
            for (var i = 0; i < 4; i++) { var box = new Panel { Dock = DockStyle.Fill, BackColor = Color.White }; box.Controls.Add(new Label { Text = metricNames[i].ToUpperInvariant(), Location = new Point(2, 1), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 6.5F, FontStyle.Bold) }); metricValues[i] = new Label { Text = "—", Location = new Point(2, 22), AutoSize = true, ForeColor = Navy, Font = new Font("Segoe UI", 11F, FontStyle.Bold) }; box.Controls.Add(metricValues[i]); metricLayout.Controls.Add(box, i, 0); }
            paper.Controls.Add(metricLayout);
            var reportSection = new Label { Text = "EXECUTIVE SALES SUMMARY", AutoSize = true, Location = new Point(26, 188), ForeColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false }; paper.Controls.Add(reportSection);
            var reportGrid = ManagerGrid(); reportGrid.Location = new Point(24, 211); reportGrid.Size = new Size(812, 38); reportGrid.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; reportGrid.RowTemplate.Height = 36; reportGrid.ColumnHeadersHeight = 38; reportGrid.AutoGenerateColumns = true; reportGrid.ScrollBars = ScrollBars.None; reportGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; reportGrid.EnableHeadersVisualStyles = false; reportGrid.ColumnHeadersVisible = true; reportGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing; reportGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False; ConfigureExecutiveReportGrid(reportGrid); paper.Controls.Add(reportGrid);
            reportGrid.DataBindingComplete += delegate
            {
                foreach (DataGridViewRow row in reportGrid.Rows)
                {
                    var view = row.DataBoundItem as DataRowView;
                    if (view != null && view.Row.Table.Columns.Contains("BranchName") && string.Equals(Convert.ToString(view.Row["BranchName"]), "TOTAL", StringComparison.OrdinalIgnoreCase))
                    {
                        row.DefaultCellStyle.Font = new Font(reportGrid.Font, FontStyle.Bold);
                        row.DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
                    }
                }
            };
            var preparedBy = new Label { Text = "Prepared By: " + staffName + " · Admin", AutoSize = true, Location = new Point(26, 438), ForeColor = Navy, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }; paper.Controls.Add(preparedBy);
            var approvedBy = new Label { Text = "Approved By: ____________________", AutoSize = true, Location = new Point(500, 438), ForeColor = Navy, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }; paper.Controls.Add(approvedBy);
            var foot = new Label { Text = "All amounts in PHP. Gross margin = revenue less material cost.\nPrintCraft | Confidential — Internal use only", Location = new Point(26, 478), Size = new Size(810, 36), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F) }; paper.Controls.Add(foot);
            Action resizePreviewPaper = delegate { if (!previewCanvas.IsDisposed && !paper.IsDisposed) { paper.Left = Math.Max(12, (previewCanvas.ClientSize.Width - paper.Width) / 2); previewCanvas.AutoScrollMinSize = new Size(900, paper.Bottom + 36); } };
            previewCanvas.Controls.Add(paper); previewCanvas.Resize += delegate { resizePreviewPaper(); };
            layout.Controls.Add(previewCanvas, 0, 2); contentPanel.Controls.Add(layout);
            Action updatePreview = delegate
            {
                if (reportGrid.IsDisposed) return;
                int? branchId = branchFilter.SelectedIndex <= 0 ? (int?)null : Convert.ToInt32(branchRows.Rows[branchFilter.SelectedIndex - 1]["BranchId"]);
                var start = from.Value.Date; var end = to.Value.Date.AddDays(1);
                if (end <= start) { MessageBox.Show(this, "The report end date must be on or after the start date.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                var selectedType = Convert.ToString(reportType.SelectedItem);
                _currentReportTable = repository.GetAdminExecutiveReportRows(selectedType, branchId, start, end);
                var metrics = repository.GetAdminExecutiveReportMetrics(branchId, start, end);
                reportTitle.Text = selectedType.ToUpperInvariant();
                reportSection.Text = selectedType.ToUpperInvariant();
                reportPeriod.Text = start.ToString("dd MMMM yyyy") + " – " + to.Value.ToString("dd MMMM yyyy") + "   |   " + Convert.ToString(branchFilter.SelectedItem);
                reportGrid.DataSource = _currentReportTable;
                ConfigureExecutiveReportGrid(reportGrid);
                var reportRows = _currentReportTable.Rows.Count;
                reportGrid.Size = new Size(paper.ClientSize.Width - 48, (reportRows * 36) + 38);
                reportId.Text = "REPORT ID ER-" + DateTime.Today.ToString("yyyy-MM") + "-" + DateTime.Now.ToString("ddHHmmss");
                preparedBy.Top = reportGrid.Bottom + 26; approvedBy.Top = reportGrid.Bottom + 26; approvedBy.Left = paper.ClientSize.Width - approvedBy.Width - 26;
                foot.Top = reportGrid.Bottom + 62;
                paper.Height = Math.Max(420 + (reportRows * 36), foot.Bottom + 48);
                resizePreviewPaper();
                if (metrics.Rows.Count > 0) { var row = metrics.Rows[0]; metricValues[0].Text = "PHP " + Convert.ToDecimal(row["GrossRevenue"]).ToString("N0"); metricValues[1].Text = "PHP " + Convert.ToDecimal(row["GrossMargin"]).ToString("N0"); metricValues[2].Text = Convert.ToInt32(row["CompletedJobs"]).ToString("N0"); metricValues[3].Text = Convert.ToDecimal(row["RetentionRate"]).ToString("N1") + "%"; }
            };
            reportType.SelectedIndexChanged += delegate { updatePreview(); };
            branchFilter.SelectedIndexChanged += delegate { updatePreview(); };
            from.ValueChanged += delegate { updatePreview(); };
            to.ValueChanged += delegate { updatePreview(); };
            preview.Click += delegate { updatePreview(); if (to.Value.Date < from.Value.Date) return; int? branchId = branchFilter.SelectedIndex <= 0 ? (int?)null : Convert.ToInt32(branchRows.Rows[branchFilter.SelectedIndex - 1]["BranchId"]); PreviewAdminExecutiveReport(Convert.ToString(reportType.SelectedItem), branchId.HasValue ? Convert.ToString(branchFilter.SelectedItem) : "All Branches", branchId, from.Value.Date, to.Value.Date.AddDays(1)); };
            updatePreview();
        }

        private void PreviewAdminExecutiveReport(string reportName, string branchName, int? branchId, DateTime fromDate, DateTime toDate)
        {
            if (_currentReportTable == null) throw new InvalidOperationException("Apply report filters before opening Print Preview.");
            var metrics = repository.GetAdminExecutiveReportMetrics(branchId, fromDate, toDate);
            string summary = string.Empty;
            if (metrics.Rows.Count > 0)
            {
                var metric = metrics.Rows[0];
                summary = "Gross Revenue: " + Php(Convert.ToDecimal(metric["GrossRevenue"])) + "   Completed Jobs: " + Convert.ToInt32(metric["CompletedJobs"]).ToString("N0") + "   Gross Margin / Collections: " + Php(Convert.ToDecimal(metric["GrossMargin"])) + "   Retention Rate: " + Convert.ToDecimal(metric["RetentionRate"]).ToString("N1") + "%   Active Staff: " + Convert.ToInt32(metric["ActiveStaff"]).ToString("N0") + "   Pending Overrides: " + Convert.ToInt32(metric["PendingOverrides"]).ToString("N0") + "   Open Complaints: " + Convert.ToInt32(metric["OpenComplaints"]).ToString("N0");
            }
            var reference = "ER-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            var duration = toDate - fromDate;
            var comparePeriod = "Previous period (" + fromDate.Subtract(duration).ToString("dd MMM yyyy") + " - " + fromDate.AddDays(-1).ToString("dd MMM yyyy") + ")";
            repository.LogReportPrinted(username, roleName, currentStaffUserId, branchId, reference, reportName);
            ShowReportPrintPreview(_currentReportTable, reportName, branchName, fromDate, toDate, comparePeriod, reference, summary);
        }

        private static void ConfigureExecutiveReportGrid(DataGridView reportGrid)
        {
            if (reportGrid == null || reportGrid.IsDisposed) return;
            reportGrid.EnableHeadersVisualStyles = false;
            reportGrid.ColumnHeadersVisible = true;
            reportGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            reportGrid.ColumnHeadersHeight = 36;
            reportGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            reportGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            reportGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            reportGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            foreach (DataGridViewColumn column in reportGrid.Columns)
            {
                column.HeaderText = ManagerReportHeaderText(column.DataPropertyName);
                column.MinimumWidth = Math.Max(86, TextRenderer.MeasureText(column.HeaderText, reportGrid.ColumnHeadersDefaultCellStyle.Font).Width + 18);
                column.FillWeight = Math.Max(80, column.MinimumWidth);
                if (string.Equals(column.DataPropertyName, "MarginPercent", StringComparison.OrdinalIgnoreCase)) column.DefaultCellStyle.Format = "N1'%'";
                else if (IsCurrencyReportColumn(column.DataPropertyName)) column.DefaultCellStyle.Format = "PHP #,##0.00";
            }
        }

        private void ShowReportPrintPreview(DataTable reportTable, string reportTitle, string branchName, DateTime fromDate, DateTime toDate, string comparePeriod, string reportReference, string executiveSummary)
        {
            _currentReportTable = reportTable ?? throw new ArgumentNullException("reportTable");
            var generatedAt = DateTime.Now;
            var document = new PrintDocument { DocumentName = "PrintCraft " + reportTitle, DefaultPageSettings = { Landscape = true } };
            document.BeginPrint += delegate { _printRowIndex = 0; _printPageNumber = 1; };
            document.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                if (_currentReportTable == null) throw new InvalidOperationException("The report data is not available for printing.");
                var graphics = e.Graphics;
                var left = e.MarginBounds.Left;
                var width = e.MarginBounds.Width;
                var y = e.MarginBounds.Top;
                const int headerHeight = 24;
                const int rowHeight = 23;
                using (var brandFont = new Font("Segoe UI", 17F, FontStyle.Bold))
                using (var titleFont = new Font("Segoe UI", 11F, FontStyle.Bold))
                using (var bodyFont = new Font("Segoe UI", 8F))
                using (var bodyBold = new Font("Segoe UI", 8F, FontStyle.Bold))
                using (var summaryFont = new Font("Segoe UI", 7.5F))
                using (var tableFont = new Font("Segoe UI", 7F))
                using (var tableBold = new Font("Segoe UI", 7F, FontStyle.Bold))
                using (var brandBrush = new SolidBrush(Blue))
                using (var navyBrush = new SolidBrush(Navy))
                using (var mutedBrush = new SolidBrush(Color.FromArgb(71, 85, 105)))
                using (var headerBrush = new SolidBrush(Color.FromArgb(241, 245, 249)))
                using (var alternateBrush = new SolidBrush(Color.FromArgb(248, 250, 252)))
                using (var borderPen = new Pen(Border))
                using (var cellFormat = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    if (_printPageNumber == 1)
                    {
                        graphics.DrawString("PrintCraft CRM", brandFont, brandBrush, left, y); y += 31;
                        graphics.DrawString(branchName, titleFont, navyBrush, left, y); y += 21;
                        graphics.DrawString(reportTitle, titleFont, navyBrush, left, y); y += 20;
                        graphics.DrawString("Period: " + fromDate.ToString("dd MMM yyyy") + " - " + toDate.AddDays(-1).ToString("dd MMM yyyy") + "    Compare with: " + comparePeriod, bodyFont, mutedBrush, left, y); y += 16;
                        graphics.DrawString("Report Reference #: " + reportReference, bodyFont, mutedBrush, left, y); y += 14;
                        graphics.DrawString("Generated By: " + staffName + " · " + roleName + "    Generated: " + generatedAt.ToString("dd MMM yyyy h:mm tt"), bodyFont, mutedBrush, left, y); y += 18;
                        graphics.DrawString("Executive Summary", bodyBold, navyBrush, left, y); y += 14;
                        graphics.DrawString(executiveSummary ?? string.Empty, summaryFont, mutedBrush, new RectangleF(left, y, width, 42)); y += 46;
                    }
                    else
                    {
                        graphics.DrawString("PrintCraft CRM · " + reportTitle + " · Report Ref # " + reportReference + " · Page " + _printPageNumber, bodyBold, navyBrush, left, y); y += 24;
                    }

                    var table = _currentReportTable;
                    var columnCount = Math.Max(1, table.Columns.Count);
                    var columnWidth = width / columnCount;
                    graphics.FillRectangle(headerBrush, left, y, width, headerHeight);
                    for (var column = 0; column < table.Columns.Count; column++)
                    {
                        var cell = new RectangleF(left + column * columnWidth + 3, y, columnWidth - 6, headerHeight);
                        graphics.DrawString(ManagerReportHeaderText(table.Columns[column].ColumnName), tableBold, navyBrush, cell, cellFormat);
                    }
                    graphics.DrawRectangle(borderPen, left, y, width, headerHeight);
                    y += headerHeight;

                    while (_printRowIndex < table.Rows.Count)
                    {
                        if (y + rowHeight > e.MarginBounds.Bottom - 75)
                        {
                            e.HasMorePages = true;
                            _printPageNumber++;
                            return;
                        }
                        var row = table.Rows[_printRowIndex];
                        var totalRow = table.Columns.Contains("BranchName") && string.Equals(Convert.ToString(row["BranchName"]), "TOTAL", StringComparison.OrdinalIgnoreCase);
                        if (totalRow) graphics.FillRectangle(headerBrush, left, y, width, rowHeight);
                        else if (_printRowIndex % 2 == 1) graphics.FillRectangle(alternateBrush, left, y, width, rowHeight);
                        for (var column = 0; column < table.Columns.Count; column++)
                        {
                            var value = FormatReportCell(row[column], table.Columns[column].ColumnName);
                            var cell = new RectangleF(left + column * columnWidth + 3, y, columnWidth - 6, rowHeight);
                            graphics.DrawString(value, totalRow ? tableBold : tableFont, totalRow ? navyBrush : mutedBrush, cell, cellFormat);
                        }
                        graphics.DrawLine(borderPen, left, y + rowHeight, left + width, y + rowHeight);
                        y += rowHeight;
                        _printRowIndex++;
                    }

                    if (table.Rows.Count == 0)
                    {
                        graphics.DrawString("No records found for the selected period.", bodyFont, mutedBrush, left + 4, y + 5);
                        y += rowHeight;
                    }
                    decimal totalValue = 0m;
                    string totalColumn = null;
                    foreach (DataColumn column in table.Columns)
                    {
                        if (!IsCurrencyReportColumn(column.ColumnName)) continue;
                        totalColumn = column.ColumnName;
                        if (column.ColumnName.IndexOf("amount", StringComparison.OrdinalIgnoreCase) >= 0 || column.ColumnName.IndexOf("revenue", StringComparison.OrdinalIgnoreCase) >= 0 || column.ColumnName.IndexOf("value", StringComparison.OrdinalIgnoreCase) >= 0 || column.ColumnName.IndexOf("spend", StringComparison.OrdinalIgnoreCase) >= 0) break;
                    }
                    int reportRecordCount = 0;
                    foreach (DataRow row in table.Rows)
                    {
                        if (table.Columns.Contains("BranchName") && string.Equals(Convert.ToString(row["BranchName"]), "TOTAL", StringComparison.OrdinalIgnoreCase)) continue;
                        reportRecordCount++;
                        if (totalColumn != null && !row.IsNull(totalColumn)) totalValue += Convert.ToDecimal(row[totalColumn]);
                    }
                    var totalY = Math.Min(y + 7, e.MarginBounds.Bottom - 73);
                    graphics.FillRectangle(headerBrush, left, totalY, width, 25);
                    graphics.DrawString("Report Summary / Grand Total", bodyBold, navyBrush, left + 6, totalY + 5);
                    var totalDescription = totalColumn == null ? "Total Amount / Value (PHP): N/A" : "Total Amount / Value (PHP): " + Php(totalValue);
                    graphics.DrawString("Total Records: " + reportRecordCount.ToString("N0") + "    " + totalDescription, bodyBold, navyBrush, left + Math.Max(170, width * .42F), totalY + 5);
                    var signatureY = e.MarginBounds.Bottom - 45;
                    graphics.DrawLine(borderPen, left, signatureY, left + 250, signatureY);
                    graphics.DrawLine(borderPen, left + width - 250, signatureY, left + width, signatureY);
                    graphics.DrawString("Prepared By: " + staffName, bodyFont, navyBrush, left, signatureY + 3);
                    graphics.DrawString("Approved By: ____________________", bodyFont, navyBrush, left + width - 250, signatureY + 3);
                    e.HasMorePages = false;
                }
            };
            using (document)
            using (var previewDialog = new PrintPreviewDialog { Document = document, Width = 1100, Height = 800, StartPosition = FormStartPosition.CenterParent }) previewDialog.ShowDialog(this);
        }

        private static string FormatReportCell(object value, string columnName)
        {
            if (value == null || value == DBNull.Value) return string.Empty;
            if (value is DateTime) return ((DateTime)value).ToString("MMM d, yyyy h:mm tt");
            if (string.Equals(columnName, "MarginPercent", StringComparison.OrdinalIgnoreCase)) return Convert.ToDecimal(value).ToString("N1") + "%";
            if (IsCurrencyReportColumn(columnName)) return Php(Convert.ToDecimal(value));
            if (value is decimal || value is double || value is float) return Convert.ToDecimal(value).ToString("N2");
            return Convert.ToString(value);
        }

        private static bool IsCurrencyReportColumn(string columnName)
        {
            var name = (columnName ?? string.Empty).ToLowerInvariant();
            return name.Contains("amount") || name.Contains("revenue") || name.Contains("cost") || name.Contains("margin") || name.Contains("spend") || name.Contains("value");
        }

        private void ShowSuperAdminPage(string title)
        {
            if (title == "Dashboard") { ShowSuperAdminDashboard(); return; }
            if (title == "View Sales Analytics") { ShowSuperAdminSalesAnalytics(); return; }
            if (title == "Manage Administrative Credentials") { ShowSuperAdminCredentials(); return; }
            if (title == "Manage System Subscriptions") { ShowSuperAdminSubscriptions(); return; }
            if (title == "Manage Platform Terms & Policies") { ShowSuperAdminPolicies(); return; }
            if (title == "Manage Cloud Sync & DB Health") { ShowSuperAdminCloudHealth(); return; }
            if (title == "View Audit Logs") { ShowSuperAdminAuditLogs(); return; }
            throw new ArgumentOutOfRangeException("title", title, "Unsupported Super Admin workspace.");
        }

        private Control SuperAdminPageLayout(string title, string subtitle, int height)
        {
            ClearPage(title);
            contentPanel.AutoScroll = true;
            var layout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 2, Width = contentPanel.ClientSize.Width, Height = height, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ManagerHeading(title, subtitle), 0, 0);
            contentPanel.SizeChanged += delegate { if (!layout.IsDisposed) layout.Width = contentPanel.ClientSize.Width; };
            contentPanel.Controls.Add(layout);
            return layout;
        }

        private void ShowSuperAdminDashboard()
        {
            var layout = (TableLayoutPanel)SuperAdminPageLayout("Platform Dashboard", "Global subscription, database health, and sales overview. Pending sync is a timestamp-based estimate, not an outbox queue.", 560);
            layout.RowCount = 3; layout.RowStyles.Clear(); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 122F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 5; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F)); metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            superAdminOverviewValues = new Label[5];
            var labels = new[] { "Total Branches", "Active Subscriptions", "Local SQL Database", "Pending Sync Records", "Platform Gross Volume" };
            var pills = new[] { "Platform", "Active", "Healthy", "Pending", "Sales" };
            for (var i = 0; i < labels.Length; i++)
            {
                var card = ManagerMetricCard(labels[i], pills[i], "Platform status overview", i == 3 ? 2 : 0);
                superAdminOverviewValues[i] = (Label)card.Tag;
                metrics.Controls.Add(card, i, 0);
            }
            layout.Controls.Add(metrics, 0, 1);
            var lower = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0) };
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F)); lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            var trend = SuperAdminChart("PLATFORM-WIDE MONTHLY COLLECTIONS", "Global paid and outstanding amounts across all branches", "line", repository.GetAdminBiRevenueCollections(0, new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5), 6));
            lower.Controls.Add(trend, 0, 0);
            var branches = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = new Padding(8, 0, 0, 0) };
            var branchGrid = ManagerGrid(); branchGrid.AutoGenerateColumns = true; branchGrid.DataSource = repository.GetAdminBiBranchComparison(0, DateTime.Today.AddMonths(-6)); branches.Controls.Add(branchGrid); lower.Controls.Add(branches, 1, 0);
            layout.Controls.Add(lower, 0, 2);
            RefreshSuperAdminOverview();
        }

        private void RefreshSuperAdminOverview()
        {
            if (superAdminOverviewValues == null) return;
            var overview = repository.GetSuperAdminOverview();
            var row = overview.Rows[0];
            superAdminOverviewValues[0].Text = Convert.ToInt32(row["TotalBranches"]).ToString("N0");
            superAdminOverviewValues[1].Text = Convert.ToInt32(row["ActiveSubscriptions"]).ToString("N0");
            superAdminOverviewValues[2].Text = "Connected";
            superAdminOverviewValues[3].Text = Convert.ToInt32(row["PendingSyncRecords"]).ToString("N0");
            superAdminOverviewValues[4].Text = "PHP " + Convert.ToDecimal(row["PlatformGrossVolume"]).ToString("N0");
        }

        private void ShowSuperAdminSalesAnalytics()
        {
            var layout = (TableLayoutPanel)SuperAdminPageLayout("Platform Sales Analytics", "Platform-wide revenue, collections, branch comparison, and commercial mix.", 715);
            layout.RowCount = 2; layout.RowStyles.Clear(); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 6, 0, 0) };
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F)); charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            var from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
            charts.Controls.Add(SuperAdminChart("MONTHLY REVENUE & COLLECTIONS", "Paid receipts and unpaid invoice balances", "line", repository.GetAdminBiRevenueCollections(0, from, 6)), 0, 0);
            charts.Controls.Add(SuperAdminChart("BRANCH REVENUE & MARGIN", "Gross revenue compared with estimated material margin", "horizontal", repository.GetAdminBiBranchComparison(0, from)), 1, 0);
            charts.Controls.Add(SuperAdminChart("PRINT SERVICE VOLUME", "Order volume by print service category", "column", repository.GetAdminBiServiceVolume(0, from)), 0, 1);
            charts.Controls.Add(SuperAdminChart("QUOTE CONVERSION FUNNEL", "Inquiries through converted orders", "funnel", repository.GetAdminBiQuoteFunnel(0, from)), 1, 1);
            layout.Controls.Add(charts, 0, 1);
        }

        private Control SuperAdminChart(string title, string subtitle, string kind, DataTable data)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = new Padding(0, 0, 8, 8) };
            var header = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.White };
            header.Controls.Add(new Label { Text = title, Location = new Point(2, 0), Size = new Size(420, 20), AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
            header.Controls.Add(new Label { Text = subtitle, Location = new Point(2, 21), Size = new Size(420, 18), AutoEllipsis = true, ForeColor = Muted, Font = new Font("Segoe UI", 7F) });
            var plot = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Tag = Tuple.Create(title, subtitle, kind, data) }; plot.Paint += AdminBiChart_Paint;
            card.Controls.Add(plot); card.Controls.Add(header); return card;
        }

        private void ShowSuperAdminCredentials()
        {
            var layout = (TableLayoutPanel)SuperAdminPageLayout("Administrative Credentials", "Create, edit, reset passwords, suspend, or remove Admin and Branch Manager accounts.", 680);
            layout.RowCount = 3; layout.RowStyles.Clear(); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Canvas, Margin = Padding.Empty };
            var add = ActionButton("+ Add Account", true); add.Width = 132; add.Click += delegate { OpenSuperAdminCredentialEditor(null); };
            var edit = ActionButton("Edit / Reset Password", false); edit.Width = 172; edit.Click += delegate { OpenSelectedSuperAdminCredential(); };
            var toggle = ActionButton("Suspend / Activate", false); toggle.Width = 150; toggle.Click += delegate { ToggleSelectedSuperAdminCredential(); };
            var delete = ActionButton("Delete Account", false); delete.Width = 132; delete.ForeColor = Color.FromArgb(185, 28, 28); delete.Click += delegate { DeleteSelectedSuperAdminCredential(); };
            toolbar.Controls.Add(add); toolbar.Controls.Add(edit); toolbar.Controls.Add(toggle); toolbar.Controls.Add(delete); layout.Controls.Add(toolbar, 0, 1);
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(8) };
            superAdminGrid = ManagerGrid(); superAdminGrid.AutoGenerateColumns = true; card.Controls.Add(superAdminGrid); layout.Controls.Add(card, 0, 2); RefreshSuperAdminCredentialGrid();
        }

        private void RefreshSuperAdminCredentialGrid()
        {
            if (superAdminGrid == null || superAdminGrid.IsDisposed) return;
            superAdminGrid.DataSource = repository.GetSuperAdminCredentials();
        }

        private DataRow SelectedSuperAdminRow(DataGridView selectedGrid)
        {
            if (selectedGrid == null || selectedGrid.IsDisposed || selectedGrid.CurrentRow == null || selectedGrid.CurrentRow.IsNewRow) return null;
            var view = selectedGrid.CurrentRow.DataBoundItem as DataRowView; return view == null ? null : view.Row;
        }

        private void OpenSelectedSuperAdminCredential()
        {
            var row = SelectedSuperAdminRow(superAdminGrid);
            if (row == null) { MessageBox.Show(this, "Select an account first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            OpenSuperAdminCredentialEditor(row);
        }

        private void OpenSuperAdminCredentialEditor(DataRow row)
        {
            var editing = row != null; var branches = repository.GetAdminBranches();
            var dialog = new Form { Text = editing ? "Edit Administrative Account" : "Add Administrative Account", ClientSize = new Size(520, 440), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F) };
            dialog.Controls.Add(new Label { Text = dialog.Text.ToUpperInvariant(), Location = new Point(24, 20), AutoSize = true, ForeColor = Blue, Font = new Font("Segoe UI", 14F, FontStyle.Bold) });
            var usernameBox = SuperAdminInput(dialog, "USERNAME", 24, 66, 220, "Login username", row == null ? string.Empty : Convert.ToString(row["Username"]));
            var nameBox = SuperAdminInput(dialog, "FULL NAME", 270, 66, 226, "Display name", row == null ? string.Empty : Convert.ToString(row["FullName"]));
            var roleBox = new ComboBox { Location = new Point(24, 154), Size = new Size(220, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; roleBox.Items.AddRange(new object[] { "Admin", "Manager" }); roleBox.SelectedItem = row == null ? "Admin" : Convert.ToString(row["Role"]); dialog.Controls.Add(roleBox); dialog.Controls.Add(new Label { Text = "ROLE", Location = new Point(24, 132), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var branchBox = new ComboBox { Location = new Point(270, 154), Size = new Size(226, 36), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "BranchName", ValueMember = "BranchId", DataSource = branches, Font = new Font("Segoe UI", 9F) }; dialog.Controls.Add(branchBox); dialog.Controls.Add(new Label { Text = "ASSIGNED BRANCH (REQUIRED FOR MANAGERS)", Location = new Point(270, 132), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            if (row != null && !row.IsNull("BranchId")) branchBox.SelectedValue = Convert.ToInt32(row["BranchId"]);
            var passwordBox = SuperAdminInput(dialog, editing ? "NEW PASSWORD (OPTIONAL)" : "INITIAL PASSWORD", 24, 226, 472, editing ? "Leave blank to keep current password" : "Enter initial password", string.Empty); passwordBox.UseSystemPasswordChar = true;
            roleBox.SelectedIndexChanged += delegate { branchBox.Enabled = Convert.ToString(roleBox.SelectedItem) == "Manager"; };
            branchBox.Enabled = Convert.ToString(roleBox.SelectedItem) == "Manager";
            var cancel = ActionButton("Cancel", false); cancel.Location = new Point(292, 374); cancel.Size = new Size(96, 36); cancel.DialogResult = DialogResult.Cancel; dialog.Controls.Add(cancel);
            var save = ActionButton(editing ? "Save Account" : "Create Account", true); save.Location = new Point(398, 374); save.Size = new Size(98, 36); dialog.Controls.Add(save);
            save.Click += delegate
            {
                var selectedRole = Convert.ToString(roleBox.SelectedItem); int? branchId = selectedRole == "Manager" && branchBox.SelectedValue != null ? (int?)Convert.ToInt32(branchBox.SelectedValue) : null;
                if (string.IsNullOrWhiteSpace(usernameBox.Text) || string.IsNullOrWhiteSpace(nameBox.Text) || (!editing && string.IsNullOrWhiteSpace(passwordBox.Text)) || (selectedRole == "Manager" && !branchId.HasValue)) { MessageBox.Show(dialog, "Complete username, full name, password as required, role, and the Manager branch.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (MessageBox.Show(dialog, editing ? "Save these administrative account changes?" : "Create this administrative account?", "Confirm account change", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    if (editing) repository.UpdateSuperAdminCredential(Convert.ToInt32(row["UserId"]), usernameBox.Text, nameBox.Text, selectedRole, branchId, passwordBox.Text, username);
                    else repository.AddSuperAdminCredential(usernameBox.Text, nameBox.Text, selectedRole, branchId, passwordBox.Text, username);
                    dialog.DialogResult = DialogResult.OK; dialog.Close(); RefreshSuperAdminCredentialGrid();
                }
                catch (Exception exception) { MessageBox.Show(dialog, "The account could not be saved. " + exception.Message, "Account error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.AcceptButton = save; dialog.CancelButton = cancel; dialog.ShowDialog(this);
        }

        private TextBox SuperAdminInput(Form dialog, string label, int x, int y, int width, string placeholder, string value)
        {
            dialog.Controls.Add(new Label { Text = label, Location = new Point(x, y), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var box = new TextBox { Location = new Point(x, y + 22), Size = new Size(width, 36), MaxLength = label.IndexOf("PASSWORD", StringComparison.OrdinalIgnoreCase) >= 0 ? 255 : 120, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = value ?? string.Empty };
            if (string.IsNullOrEmpty(value)) SetPlaceholder(box, placeholder); dialog.Controls.Add(box); return box;
        }

        private void ToggleSelectedSuperAdminCredential()
        {
            var row = SelectedSuperAdminRow(superAdminGrid); if (row == null) { MessageBox.Show(this, "Select an account first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var active = !Convert.ToBoolean(row["IsActive"]); var usernameValue = Convert.ToString(row["Username"]);
            if (MessageBox.Show(this, (active ? "Activate " : "Suspend ") + usernameValue + "?", "Confirm account status", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { repository.SetSuperAdminCredentialActive(Convert.ToInt32(row["UserId"]), active, username); RefreshSuperAdminCredentialGrid(); }
            catch (Exception exception) { MessageBox.Show(this, "Account status could not be updated. " + exception.Message, "Update error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void DeleteSelectedSuperAdminCredential()
        {
            var row = SelectedSuperAdminRow(superAdminGrid); if (row == null) { MessageBox.Show(this, "Select an account first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var selectedUsername = Convert.ToString(row["Username"]);
            if (selectedUsername.Equals(username, StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(this, "You cannot delete the account currently signed in.", "Action blocked", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Permanently delete " + selectedUsername + "? This cannot be undone.", "Confirm account deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { repository.DeleteSuperAdminCredential(Convert.ToInt32(row["UserId"]), username); RefreshSuperAdminCredentialGrid(); }
            catch (Exception exception) { MessageBox.Show(this, "The account could not be deleted. " + exception.Message, "Delete error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowSuperAdminSubscriptions()
        {
            var layout = (TableLayoutPanel)SuperAdminPageLayout("System Subscriptions", "Manage branch SaaS plan, monthly fee, billing state, and renewal date.", 680);
            layout.RowCount = 3; layout.RowStyles.Clear(); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, BackColor = Canvas, Margin = Padding.Empty };
            var add = ActionButton("+ Add Subscription", true); add.Width = 154; add.Click += delegate { OpenSuperAdminSubscriptionEditor(null, false); };
            var edit = ActionButton("Edit Selected", false); edit.Width = 130; edit.Click += delegate { OpenSuperAdminSubscriptionEditor(SelectedSuperAdminRow(superAdminGrid), true); };
            toolbar.Controls.Add(add); toolbar.Controls.Add(edit); layout.Controls.Add(toolbar, 0, 1);
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(8) }; superAdminGrid = ManagerGrid(); superAdminGrid.AutoGenerateColumns = true; card.Controls.Add(superAdminGrid); layout.Controls.Add(card, 0, 2); RefreshSuperAdminSubscriptionGrid();
        }

        private void RefreshSuperAdminSubscriptionGrid()
        {
            if (superAdminGrid == null || superAdminGrid.IsDisposed) return; superAdminGrid.DataSource = repository.GetSuperAdminSubscriptions();
        }

        private void OpenSuperAdminSubscriptionEditor(DataRow row, bool editRequested)
        {
            if (editRequested && row == null) { MessageBox.Show(this, "Select a subscription to edit.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var editing = row != null; var branches = repository.GetAdminBranches();
            var dialog = new Form { Text = editing ? "Edit SaaS Subscription" : "Add SaaS Subscription", ClientSize = new Size(500, 410), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F) };
            dialog.Controls.Add(new Label { Text = dialog.Text.ToUpperInvariant(), Location = new Point(24, 20), AutoSize = true, ForeColor = Blue, Font = new Font("Segoe UI", 14F, FontStyle.Bold) });
            var branch = new ComboBox { Location = new Point(24, 88), Size = new Size(452, 36), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "BranchName", ValueMember = "BranchId", DataSource = branches, Font = new Font("Segoe UI", 9F) }; dialog.Controls.Add(branch); dialog.Controls.Add(new Label { Text = "BRANCH", Location = new Point(24, 66), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var plan = SuperAdminInput(dialog, "PLAN TIER", 24, 138, 220, "e.g. Professional", row == null ? string.Empty : Convert.ToString(row["PlanTier"]));
            dialog.Controls.Add(new Label { Text = "MONTHLY FEE (PHP)", Location = new Point(270, 138), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var fee = new NumericUpDown { Location = new Point(270, 160), Size = new Size(206, 36), DecimalPlaces = 2, Maximum = 100000000, Minimum = 0, ThousandsSeparator = true, Value = row == null ? 2499m : Convert.ToDecimal(row["MonthlyFee"]), Font = new Font("Segoe UI", 9F) }; dialog.Controls.Add(fee);
            dialog.Controls.Add(new Label { Text = "BILLING STATUS", Location = new Point(24, 222), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var status = new ComboBox { Location = new Point(24, 244), Size = new Size(220, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; status.Items.AddRange(new object[] { "Active", "Trial", "Past Due" }); status.SelectedItem = row == null ? "Trial" : Convert.ToString(row["BillingStatus"]); dialog.Controls.Add(status);
            dialog.Controls.Add(new Label { Text = "RENEWAL DATE", Location = new Point(270, 222), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var renewal = new DateTimePicker { Location = new Point(270, 244), Size = new Size(206, 36), Format = DateTimePickerFormat.Short, Value = row == null ? DateTime.Today.AddMonths(1) : Convert.ToDateTime(row["RenewalDate"]) }; dialog.Controls.Add(renewal);
            if (row != null) branch.SelectedValue = Convert.ToInt32(row["BranchId"]);
            var cancel = ActionButton("Cancel", false); cancel.Location = new Point(270, 330); cancel.Size = new Size(96, 36); cancel.DialogResult = DialogResult.Cancel; dialog.Controls.Add(cancel);
            var save = ActionButton("Save Plan", true); save.Location = new Point(376, 330); save.Size = new Size(100, 36); dialog.Controls.Add(save);
            save.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(plan.Text) || branch.SelectedValue == null || status.SelectedItem == null) { MessageBox.Show(dialog, "Select a branch and status and enter a plan tier.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (MessageBox.Show(dialog, "Save this subscription plan?", "Confirm subscription", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try { repository.SaveSuperAdminSubscription(editing ? Convert.ToInt32(row["SubscriptionId"]) : 0, Convert.ToInt32(branch.SelectedValue), plan.Text, fee.Value, Convert.ToString(status.SelectedItem), renewal.Value.Date, username); dialog.Close(); RefreshSuperAdminSubscriptionGrid(); }
                catch (Exception exception) { MessageBox.Show(dialog, "The subscription could not be saved. " + exception.Message, "Subscription error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.AcceptButton = save; dialog.CancelButton = cancel; dialog.ShowDialog(this);
        }

        private void ShowSuperAdminPolicies()
        {
            var layout = (TableLayoutPanel)SuperAdminPageLayout("Platform Terms & Policies", "Edit and publish versioned Terms of Service, Privacy Policy, and Data Sync SLA.", 680);
            layout.RowCount = 2; layout.RowStyles.Clear(); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(18) };
            var type = new ComboBox { Location = new Point(18, 18), Size = new Size(260, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; type.Items.AddRange(new object[] { "Terms of Service", "Privacy Policy", "Data Sync SLA" }); type.SelectedIndex = 0;
            var version = new Label { Location = new Point(300, 26), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
            var content = new TextBox { Location = new Point(18, 70), Size = new Size(700, 420), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 20000, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
            var load = ActionButton("Load Current", false); load.Location = new Point(18, 506); load.Size = new Size(128, 36); load.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            var publish = ActionButton("Publish New Version", true); publish.Location = new Point(560, 506); publish.Size = new Size(170, 36); publish.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            card.Controls.Add(type); card.Controls.Add(version); card.Controls.Add(content); card.Controls.Add(load); card.Controls.Add(publish); layout.Controls.Add(card, 0, 1);
            Action loadPolicy = delegate { var policies = repository.GetSuperAdminPolicies(); foreach (DataRow item in policies.Rows) if (Convert.ToString(item["PolicyType"]) == Convert.ToString(type.SelectedItem)) { content.Text = Convert.ToString(item["Content"]); version.Text = "Current version " + Convert.ToString(item["Version"]) + " · Updated " + Convert.ToDateTime(item["UpdatedAt"]).ToString("dd MMM yyyy") + " by " + Convert.ToString(item["UpdatedBy"]); return; } content.Clear(); version.Text = "Not yet published"; };
            load.Click += delegate { loadPolicy(); }; type.SelectedIndexChanged += delegate { loadPolicy(); };
            publish.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(content.Text)) { MessageBox.Show(this, "Enter policy content before publishing.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (MessageBox.Show(this, "Publish a new version of " + Convert.ToString(type.SelectedItem) + "? The current version will remain in the version history.", "Confirm policy publication", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try { repository.PublishSuperAdminPolicy(Convert.ToString(type.SelectedItem), content.Text, username); loadPolicy(); MessageBox.Show(this, "The new policy version has been published.", "Policy published", MessageBoxButtons.OK, MessageBoxIcon.Information); }
                catch (Exception exception) { MessageBox.Show(this, "The policy could not be published. " + exception.Message, "Policy error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            loadPolicy();
        }

        private void ShowSuperAdminCloudHealth()
        {
            var layout = (TableLayoutPanel)SuperAdminPageLayout("Cloud Sync & Database Health", "Local persistence is SQL Server LocalDB (not SQLite); cloud backup targets are configured separately.", 700);
            layout.RowCount = 3; layout.RowStyles.Clear(); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 142F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var summary = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = new Padding(0, 0, 0, 8) };
            superAdminHealthStatus = new Label { Location = new Point(14, 14), Size = new Size(700, 48), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Text = "Loading local SQL Server and cloud synchronization diagnostics..." }; summary.Controls.Add(superAdminHealthStatus);
            var check = ActionButton("Run Integrity Check", false); check.Location = new Point(14, 78); check.Size = new Size(160, 36); check.Click += delegate { RunSuperAdminIntegrityCheck(); }; summary.Controls.Add(check);
            var sync = ActionButton("Sync Local SQL Server DB to Cloud DB", true); sync.Location = new Point(188, 78); sync.Size = new Size(260, 36); sync.Click += delegate { StartSuperAdminCloudSync(); }; summary.Controls.Add(sync);
            layout.Controls.Add(summary, 0, 1);
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(8) }; superAdminGrid = ManagerGrid(); superAdminGrid.AutoGenerateColumns = true; card.Controls.Add(superAdminGrid); layout.Controls.Add(card, 0, 2);
            RefreshSuperAdminHealth();
        }

        private void RefreshSuperAdminHealth()
        {
            if (superAdminHealthStatus == null || superAdminHealthStatus.IsDisposed) return;
            var health = repository.GetSuperAdminLocalDatabaseHealth(); var summary = repository.GetSuperAdminOverview();
            var row = health.Rows.Count == 0 ? null : health.Rows[0]; var overview = summary.Rows[0];
            var syncAt = overview.IsNull("LastCloudSync") ? "Never" : Convert.ToDateTime(overview["LastCloudSync"]).ToString("dd MMM yyyy h:mm tt");
            superAdminHealthStatus.Text = "Local SQL Server: " + (row == null ? "Unavailable" : Convert.ToString(row["DatabaseName"]) + " · " + Convert.ToDecimal(row["SizeMb"]).ToString("N2") + " MB") + "     Last cloud sync: " + syncAt + "     Unsynced timestamp estimate: " + Convert.ToInt32(overview["PendingSyncRecords"]).ToString("N0") + "     Integrity check: " + superAdminIntegrityStatus;
            if (superAdminGrid != null && !superAdminGrid.IsDisposed) superAdminGrid.DataSource = repository.GetSuperAdminTableRowCounts();
        }

        private void RunSuperAdminIntegrityCheck()
        {
            if (MessageBox.Show(this, "Run DBCC CHECKDB PHYSICAL_ONLY against the local SQL Server database?", "Confirm database check", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { var result = repository.CheckSuperAdminDatabaseIntegrity(); superAdminIntegrityStatus = result; superAdminHealthStatus.Text = "Integrity check: " + result; repository.LogSuperAdminAudit("Integrity check", result, username); }
            catch (Exception exception) { superAdminIntegrityStatus = "Failed: " + exception.Message; superAdminHealthStatus.Text = "Integrity check failed: " + exception.Message; MessageBox.Show(this, "The local database integrity check failed. " + exception.Message, "Database check error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void StartSuperAdminCloudSync()
        {
            if (MessageBox.Show(this, "Synchronize all local SQL Server tenant and master records to the configured cloud databases?", "Confirm cloud synchronization", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var progress = new Form { Text = "Cloud Database Synchronization", ClientSize = new Size(460, 150), FormBorderStyle = FormBorderStyle.FixedDialog, ControlBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F) };
            progress.Controls.Add(new Label { Text = "Syncing local SQL Server records to cloud...", AutoSize = true, Location = new Point(22, 24), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            progress.Controls.Add(new Label { Text = "Please keep the application open until this finishes.", AutoSize = true, Location = new Point(22, 53), ForeColor = Muted });
            progress.Controls.Add(new ProgressBar { Location = new Point(22, 88), Size = new Size(416, 22), Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 24 });
            var service = new CloudSyncService();
            Task.Run(delegate { return service.SyncFromLocal(username); }).ContinueWith(delegate(Task<int> completed)
            {
                if (IsDisposed || !IsHandleCreated) { progress.Dispose(); return; }
                BeginInvoke(new Action(delegate
                {
                    progress.Close(); progress.Dispose();
                    if (completed.IsFaulted)
                    {
                        var error = completed.Exception == null ? "Unknown cloud sync error." : completed.Exception.GetBaseException().Message;
                        MessageBox.Show(this, "Cloud synchronization failed. " + error, "Cloud sync error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        MessageBox.Show(this, "Cloud synchronization completed. Rows processed: " + completed.Result.ToString("N0") + ".", "Cloud sync complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        RefreshSuperAdminHealth(); RefreshSuperAdminOverview();
                    }
                }));
            }, TaskScheduler.Default);
            progress.ShowDialog(this);
        }

        private void ShowSuperAdminAuditLogs()
        {
            var layout = (TableLayoutPanel)SuperAdminPageLayout("System Audit Logs", "Search and filter the read-only platform trail for login, approvals, pricing, retention, and synchronization events.", 710);
            layout.RowCount = 3; layout.RowStyles.Clear(); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12F));
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            superAdminAuditRole = AuditFilterCombo("All Roles", repository.GetSuperAdminAuditFilterValues("UserRole"));
            superAdminAuditModule = AuditFilterCombo("All Modules", repository.GetSuperAdminAuditFilterValues("Module"));
            superAdminAuditFrom = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false, Font = new Font("Segoe UI", 8F) };
            superAdminAuditTo = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false, Font = new Font("Segoe UI", 8F) };
            superAdminAuditSearch = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(superAdminAuditSearch, "Search user, action, details...");
            var refresh = ActionButton("Refresh", true); refresh.Dock = DockStyle.Fill; refresh.Click += delegate { RefreshSuperAdminAuditGrid(); };
            var labels = new[] { "ROLE", "MODULE", "FROM DATE", "TO DATE", "SEARCH", "" };
            var controls = new Control[] { superAdminAuditRole, superAdminAuditModule, superAdminAuditFrom, superAdminAuditTo, superAdminAuditSearch, refresh };
            for (var i = 0; i < controls.Length; i++) { filters.Controls.Add(new Label { Text = labels[i], Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, i, 0); filters.Controls.Add(controls[i], i, 1); }
            layout.Controls.Add(filters, 0, 1);
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(8) }; superAdminAuditGrid = ManagerGrid(); superAdminAuditGrid.AutoGenerateColumns = true; card.Controls.Add(superAdminAuditGrid); layout.Controls.Add(card, 0, 2);
            superAdminAuditRole.SelectedIndexChanged += delegate { RefreshSuperAdminAuditGrid(); }; superAdminAuditModule.SelectedIndexChanged += delegate { RefreshSuperAdminAuditGrid(); }; superAdminAuditFrom.ValueChanged += delegate { RefreshSuperAdminAuditGrid(); }; superAdminAuditTo.ValueChanged += delegate { RefreshSuperAdminAuditGrid(); }; superAdminAuditSearch.TextChanged += delegate { RefreshSuperAdminAuditGrid(); };
            RefreshSuperAdminAuditGrid();
        }

        private ComboBox AuditFilterCombo(string firstItem, DataTable values)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8F) }; combo.Items.Add(firstItem);
            foreach (DataRow row in values.Rows) combo.Items.Add(Convert.ToString(row["FilterValue"]));
            combo.SelectedIndex = 0; return combo;
        }

        private void RefreshSuperAdminAuditGrid()
        {
            if (superAdminAuditGrid == null || superAdminAuditGrid.IsDisposed) return;
            var role = superAdminAuditRole == null || superAdminAuditRole.SelectedIndex <= 0 ? string.Empty : Convert.ToString(superAdminAuditRole.SelectedItem);
            var module = superAdminAuditModule == null || superAdminAuditModule.SelectedIndex <= 0 ? string.Empty : Convert.ToString(superAdminAuditModule.SelectedItem);
            DateTime? from = superAdminAuditFrom != null && superAdminAuditFrom.Checked ? (DateTime?)superAdminAuditFrom.Value.Date : null;
            DateTime? to = superAdminAuditTo != null && superAdminAuditTo.Checked ? (DateTime?)superAdminAuditTo.Value.Date : null;
            superAdminAuditGrid.DataSource = repository.GetSuperAdminAuditLogs(role, module, from, to, superAdminAuditSearch == null ? string.Empty : superAdminAuditSearch.Text);
        }

        private void ShowManagerOverview()
        {
            ClearPage("Branch Dashboard");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 106F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = ManagerHeading("Branch Dashboard", "Your branch at a glance. Keep sales, service, and approvals on track.");
            managerOverviewDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Width = 142, Height = 30, Font = new Font("Segoe UI", 8.5F), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 36), Value = DateTime.Today };
            managerOverviewDate.ValueChanged += delegate { RefreshManagerOverview(); };
            heading.Controls.Add(managerOverviewDate);
            heading.Resize += delegate { if (!managerOverviewDate.IsDisposed) managerOverviewDate.Left = heading.ClientSize.Width - managerOverviewDate.Width; };
            layout.Controls.Add(heading, 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var index = 0; index < 4; index++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var titles = new[] { "Branch Sales", "On-Time Rate", "Low Stock Alerts", "Pending Overrides" };
            var pills = new[] { "Goal reached", "Within target", "Action needed", "Urgent" };
            var details = new[] { "This week's branch revenue", "Delivered before due date", "Materials below reorder level", "Voids & refunds awaiting approval" };
            managerOverviewValues = new Label[4];
            var drillDowns = new Action[]
            {
                delegate { NavigateToWorkspace("Branch Reports"); if (managerReportType != null) { managerReportType.SelectedIndex = 0; ApplyManagerReportFilters(); } },
                delegate { NavigateToWorkspace("Staff & Performance"); },
                delegate { NavigateToWorkspace("Material Stock"); managerStockTab = "Low stock"; RefreshManagerStockGrid(); },
                delegate { NavigateToWorkspace("Voids & Refunds"); SetManagerOverrideTab("Pending"); RefreshManagerOverrideGrid(); }
            };
            for (var index = 0; index < titles.Length; index++)
            {
                var metricCard = (Panel)ManagerMetricCard(titles[index], pills[index], details[index], index);
                managerOverviewValues[index] = (Label)metricCard.Tag;
                MakeKpiCardClickable(metricCard, drillDowns[index]);
                metrics.Controls.Add(metricCard, index, 0);
            }
            layout.Controls.Add(metrics, 0, 1);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 12, 0, 0) };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            split.Controls.Add(BuildManagerWeeklySalesCard(), 0, 0);
            split.Controls.Add(BuildManagerPendingOverridesCard(), 1, 0);
            layout.Controls.Add(split, 0, 2);
            contentPanel.Controls.Add(layout);
            RefreshManagerOverview();
            if (managerOverviewTimer != null) { managerOverviewTimer.Stop(); managerOverviewTimer.Dispose(); }
            managerOverviewTimer = new System.Windows.Forms.Timer { Interval = 30000 };
            managerOverviewTimer.Tick += delegate { RefreshManagerOverview(); };
            managerOverviewTimer.Start();
        }

        private void RefreshManagerOverview()
        {
            if (managerOverviewValues == null || managerOverviewValues.Length != 4 || managerDashboardOverridesGrid == null || managerDashboardOverridesGrid.IsDisposed) return;
            try
            {
                var counts = repository.GetManagerOverviewCounts(currentBranchId);
                var selectedDate = managerOverviewDate == null || managerOverviewDate.IsDisposed ? DateTime.Today : managerOverviewDate.Value.Date;
                var salesTrend = repository.GetBranchWeeklySalesTrend(currentBranchId, selectedDate);
                decimal currentWeek = 0m;
                decimal previousWeek = 0m;
                foreach (DataRow day in salesTrend.Rows)
                {
                    currentWeek += Convert.ToDecimal(day["Revenue"]);
                    previousWeek += Convert.ToDecimal(day["PreviousRevenue"]);
                }
                if (counts.Rows.Count > 0)
                {
                    var row = counts.Rows[0];
                    managerOverviewValues[0].Text = Php(currentWeek);
                    managerOverviewValues[1].Text = Convert.ToDecimal(row["OnTimeRate"]).ToString("N1") + "%";
                    managerOverviewValues[2].Text = Convert.ToInt32(row["LowStockAlerts"]).ToString("N0");
                    managerOverviewValues[3].Text = Convert.ToInt32(row["PendingOverrides"]).ToString("N0");
                }
                if (managerOverviewSalesChart != null && !managerOverviewSalesChart.IsDisposed)
                {
                    managerOverviewSalesChart.Tag = salesTrend;
                    managerOverviewSalesChart.Invalidate();
                }
                var delta = managerOverviewSalesDeltaLabel;
                if (delta != null && !delta.IsDisposed)
                {
                    var change = previousWeek <= 0m ? 0m : (currentWeek - previousWeek) / previousWeek * 100m;
                    delta.Text = (change >= 0m ? "+" : string.Empty) + change.ToString("N1") + "% vs last week";
                }
                var summary = managerOverviewGoalSummary;
                if (summary != null && !summary.IsDisposed)
                {
                    const decimal weeklyGoal = 140000m;
                    summary.Text = "Weekly goal " + (currentWeek >= weeklyGoal ? "achieved" : "progress") + "   ·   " + Php(currentWeek) + " of " + Php(weeklyGoal) + "   ·   " + (currentWeek / weeklyGoal * 100m).ToString("N1") + "% of target";
                }
                var requests = repository.GetBranchPendingVoidRefundRequests(currentBranchId, string.Empty);
                var requestTable = new DataTable();
                requestTable.Columns.Add("OverrideRequestId", typeof(int));
                requestTable.Columns.Add("RequestCode", typeof(string));
                requestTable.Columns.Add("TypeTicket", typeof(string));
                requestTable.Columns.Add("Amount", typeof(decimal));
                foreach (DataRow request in requests.Rows)
                    requestTable.Rows.Add(Convert.ToInt32(request["OverrideRequestId"]), "OV-" + Convert.ToInt32(request["OverrideRequestId"]).ToString("D3"), Convert.ToString(request["RequestType"]) + " · " + Convert.ToString(request["TicketNumber"]), Convert.ToDecimal(request["Amount"]));
                managerDashboardOverridesGrid.DataSource = requestTable;
                if (managerDashboardPendingCount != null && !managerDashboardPendingCount.IsDisposed) managerDashboardPendingCount.Text = requests.Rows.Count.ToString("N0") + " pending";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The branch dashboard could not be refreshed. " + ex.Message, "Dashboard error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private RoundedPanel BuildManagerWeeklySalesCard()
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 10, 0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            var title = new Label { Text = "Weekly Branch Sales Trend", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 11F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            managerOverviewSalesDeltaLabel = new Label { Text = "0.0% vs last week", AutoSize = false, Size = new Size(150, 22), Anchor = AnchorStyles.Top | AnchorStyles.Right, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(21, 128, 61), BackColor = Color.FromArgb(220, 252, 231), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            var titleRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            titleRow.Controls.Add(title);
            titleRow.Controls.Add(managerOverviewSalesDeltaLabel);
            titleRow.Resize += delegate { if (!managerOverviewSalesDeltaLabel.IsDisposed) managerOverviewSalesDeltaLabel.Left = titleRow.ClientSize.Width - managerOverviewSalesDeltaLabel.Width; };
            var legend = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            legend.Controls.Add(new Panel { BackColor = Blue, Size = new Size(10, 10), Margin = new Padding(2, 7, 5, 0) });
            legend.Controls.Add(new Label { Text = "Revenue", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), Margin = new Padding(0, 4, 16, 0) });
            legend.Controls.Add(new Panel { BackColor = Orange, Size = new Size(18, 2), Margin = new Padding(0, 11, 5, 0) });
            legend.Controls.Add(new Label { Text = "Trend", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), Margin = new Padding(0, 4, 0, 0) });
            managerOverviewSalesChart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            managerOverviewSalesChart.Paint += ManagerOverviewSalesChart_Paint;
            var goal = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 253, 244), Padding = new Padding(10, 5, 8, 4), Margin = Padding.Empty };
            managerOverviewGoalSummary = new Label { Text = "Weekly goal progress", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(21, 128, 61), Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            goal.Controls.Add(managerOverviewGoalSummary);
            layout.Controls.Add(titleRow, 0, 0);
            layout.Controls.Add(legend, 0, 1);
            layout.Controls.Add(managerOverviewSalesChart, 0, 2);
            layout.Controls.Add(goal, 0, 3);
            card.Controls.Add(layout);
            return card;
        }

        private void ManagerOverviewSalesChart_Paint(object sender, PaintEventArgs e)
        {
            var chart = sender as Panel;
            if (chart == null || chart.IsDisposed) return;
            var data = chart.Tag as DataTable;
            var left = 40;
            var right = Math.Max(left + 1, chart.ClientSize.Width - 14);
            var top = 14;
            var bottom = Math.Max(top + 1, chart.ClientSize.Height - 28);
            var maximum = 0m;
            if (data != null)
                foreach (DataRow row in data.Rows) maximum = Math.Max(maximum, Convert.ToDecimal(row["Revenue"]));
            maximum = Math.Max(maximum, 1000m);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var gridPen = new Pen(GridDivider))
            using (var barBrush = new SolidBrush(Blue))
            using (var trendPen = new Pen(Orange, 2F))
            using (var dotBrush = new SolidBrush(Orange))
            using (var axisPen = new Pen(Border))
            using (var labelFont = new Font("Segoe UI", 7F))
            {
                for (var index = 0; index < 4; index++)
                {
                    var y = top + (bottom - top) * index / 3;
                    e.Graphics.DrawLine(gridPen, left, y, right, y);
                }
                e.Graphics.DrawLine(axisPen, left, bottom, right, bottom);
                if (data == null || data.Rows.Count == 0)
                {
                    TextRenderer.DrawText(e.Graphics, "No branch sales recorded for this week.", Font, new Rectangle(left, top + 24, right - left, 32), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    return;
                }
                var slot = (right - left) / (float)data.Rows.Count;
                PointF previous = PointF.Empty;
                for (var index = 0; index < data.Rows.Count; index++)
                {
                    var row = data.Rows[index];
                    var x = left + slot * (index + .5F);
                    var revenue = Convert.ToDecimal(row["Revenue"]);
                    var barHeight = Math.Max(2F, (float)(revenue / maximum) * (bottom - top - 8));
                    var barY = bottom - barHeight;
                    var trendY = bottom - (float)(revenue / maximum) * (bottom - top - 8);
                    var barWidth = Math.Max(8F, slot * .46F);
                    var barBounds = new Rectangle((int)Math.Round(x - barWidth / 2F), (int)Math.Round(barY), Math.Max(1, (int)Math.Round(barWidth)), Math.Max(1, (int)Math.Round(barHeight)));
                    using (var barPath = RoundedPath(barBounds, Math.Min(4, barBounds.Width / 2)))
                        e.Graphics.FillPath(barBrush, barPath);
                    var point = new PointF(x, trendY);
                    if (index > 0) e.Graphics.DrawLine(trendPen, previous, point);
                    e.Graphics.FillEllipse(dotBrush, point.X - 3.5F, point.Y - 3.5F, 7F, 7F);
                    previous = point;
                    TextRenderer.DrawText(e.Graphics, Convert.ToString(row["DayLabel"]).Substring(0, 3), labelFont, new Rectangle((int)(x - slot / 2F), bottom + 4, (int)slot, 18), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }

        private RoundedPanel BuildManagerPendingOverridesCard()
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = Padding.Empty };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            header.Controls.Add(new Label { Text = "Pending Voids & Refund Overrides", AutoSize = true, Location = new Point(0, 9), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold), AutoEllipsis = true });
            managerDashboardPendingCount = new Label { Text = "0 pending", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 12), ForeColor = Color.FromArgb(185, 28, 28), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            header.Controls.Add(managerDashboardPendingCount);
            header.Resize += delegate { if (!managerDashboardPendingCount.IsDisposed) managerDashboardPendingCount.Left = header.ClientSize.Width - managerDashboardPendingCount.Width; };
            managerDashboardOverridesGrid = ManagerGrid();
            managerDashboardOverridesGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "OverrideRequestId", DataPropertyName = "OverrideRequestId", Visible = false });
            managerDashboardOverridesGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "RequestCode", DataPropertyName = "RequestCode", HeaderText = "REQ #", FillWeight = 58, MinimumWidth = 58 });
            managerDashboardOverridesGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TypeTicket", DataPropertyName = "TypeTicket", HeaderText = "TYPE / TICKET", FillWeight = 120, MinimumWidth = 106 });
            managerDashboardOverridesGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Amount", DataPropertyName = "Amount", HeaderText = "AMOUNT", FillWeight = 82, MinimumWidth = 86 });
            managerDashboardOverridesGrid.Columns.Add(ManagerDecisionActionColumn());
            managerDashboardOverridesGrid.CellPainting += ManagerDashboardOverridesGrid_CellPainting;
            managerDashboardOverridesGrid.CellFormatting += ManagerDashboardOverridesGrid_CellFormatting;
            managerDashboardOverridesGrid.CellClick += ManagerDashboardOverridesGrid_CellClick;
            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            footer.Controls.Add(new Label { Text = "Every decision is logged with the manager's reason.", AutoSize = true, Location = new Point(0, 1), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            var viewAll = ActionButton("View all requests →", false);
            viewAll.Size = new Size(160, 30);
            viewAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            viewAll.Location = new Point(0, 27);
            viewAll.Click += delegate { ActivateManagerPage("Voids & Refunds"); };
            footer.Controls.Add(viewAll);
            footer.Resize += delegate { if (!viewAll.IsDisposed) viewAll.Left = footer.ClientSize.Width - viewAll.Width; };
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(managerDashboardOverridesGrid, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            card.Controls.Add(layout);
            return card;
        }

        private static DataGridViewTextBoxColumn ManagerDecisionActionColumn()
        {
            return new DataGridViewTextBoxColumn { Name = "Decision", HeaderText = "ACTION", AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Width = 150, MinimumWidth = 150, SortMode = DataGridViewColumnSortMode.NotSortable, ReadOnly = true };
        }

        private void ManagerDashboardOverridesGrid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= current.Columns.Count) return;
            if (current.Columns[e.ColumnIndex].Name != "Decision") return;
            e.PaintBackground(e.CellBounds, true);
            var pillWidth = Math.Max(54, (e.CellBounds.Width - 18) / 2);
            var top = e.CellBounds.Y + (e.CellBounds.Height - 24) / 2;
            var approveBounds = new Rectangle(e.CellBounds.X + 4, top, pillWidth, 24);
            var rejectBounds = new Rectangle(approveBounds.Right + 6, top, pillWidth, 24);
            using (var approvePath = RoundedPath(approveBounds, 6))
            using (var approveBrush = new SolidBrush(Color.FromArgb(220, 252, 231))) e.Graphics.FillPath(approveBrush, approvePath);
            using (var rejectPath = RoundedPath(rejectBounds, 6))
            using (var rejectBrush = new SolidBrush(Color.FromArgb(254, 226, 226))) e.Graphics.FillPath(rejectBrush, rejectPath);
            using (var font = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, "Approve", font, approveBounds, Color.FromArgb(21, 128, 61), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(e.Graphics, "Reject", font, rejectBounds, Color.FromArgb(185, 28, 28), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            e.Handled = true;
        }

        private void ManagerDashboardOverridesGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || current.Columns[e.ColumnIndex].Name != "Amount" || e.Value == null) return;
            e.Value = Php(Convert.ToDecimal(e.Value));
            e.FormattingApplied = true;
        }

        private void ManagerDashboardOverridesGrid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex >= current.Rows.Count || e.ColumnIndex >= current.Columns.Count || current.Rows[e.RowIndex].IsNewRow) return;
            var view = current.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null || view.Row == null || view.Row.RowState == DataRowState.Detached) return;
            if (current.Columns[e.ColumnIndex].Name != "Decision") return;
            var cellBounds = current.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
            var pointer = current.PointToClient(Cursor.Position);
            var decision = pointer.X < cellBounds.Left + cellBounds.Width / 2 ? "Approved" : "Rejected";
            ShowManagerOverrideDecision(Convert.ToInt32(view["OverrideRequestId"]), decision);
        }

        private void ActivateManagerPage(string pageName)
        {
            foreach (var button in navigationButtons)
                if (!button.IsDisposed && string.Equals(button.Text, pageName, StringComparison.Ordinal))
                {
                    button.PerformClick();
                    return;
                }
        }

        private void ShowManagerOverrideDecision(int requestId, string decision)
        {
            var requests = repository.GetBranchPendingVoidRefundRequests(currentBranchId, string.Empty);
            DataRow request = null;
            foreach (DataRow row in requests.Rows)
                if (Convert.ToInt32(row["OverrideRequestId"]) == requestId) { request = row; break; }
            if (request == null)
            {
                MessageBox.Show(this, "This request is no longer pending in your branch.", "Request unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshManagerOverview();
                if (managerOverrideGrid != null && !managerOverrideGrid.IsDisposed) RefreshManagerOverrideGrid();
                return;
            }
            var requestType = Convert.ToString(request["RequestType"]);
            var accepted = decision == "Approved";
            using (var dialog = new Form { Text = "Override Decision", ClientSize = new Size(620, 570), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Location = new Point(20, 20), Size = new Size(580, 530), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                card.Controls.Add(new Label { Text = "OVERRIDE DECISION", AutoSize = true, Location = new Point(20, 16), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                card.Controls.Add(new Label { Text = (accepted ? "Approve " : "Reject ") + requestType.ToLowerInvariant() + " request", AutoSize = true, Location = new Point(20, 38), ForeColor = Navy, Font = new Font("Segoe UI", 15F, FontStyle.Bold) });
                var close = ActionButton("×", false); close.UseMnemonic = false; close.Size = new Size(34, 32); close.Location = new Point(526, 12); close.Click += delegate { dialog.Close(); }; card.Controls.Add(close);
                var context = new Panel { Location = new Point(20, 84), Size = new Size(538, 114), BackColor = Canvas, BorderStyle = BorderStyle.FixedSingle };
                context.Controls.Add(new Label { Text = "OV-" + requestId.ToString("D3") + " · " + requestType + " · " + Convert.ToString(request["TicketNumber"]), AutoEllipsis = true, Location = new Point(14, 12), Size = new Size(500, 20), ForeColor = Blue, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
                context.Controls.Add(new Label { Text = Php(Convert.ToDecimal(request["Amount"])), AutoSize = true, Location = new Point(14, 38), ForeColor = Navy, Font = new Font("Segoe UI", 18F, FontStyle.Bold) });
                context.Controls.Add(new Label { Text = Convert.ToString(request["RequestedBy"]) + " · Invoice " + Convert.ToString(request["InvoiceNumber"]), AutoEllipsis = true, Location = new Point(14, 72), Size = new Size(500, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) });
                context.Controls.Add(new Label { Text = "Reason: " + Convert.ToString(request["Reason"]), AutoEllipsis = true, Location = new Point(14, 91), Size = new Size(500, 18), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8F) });
                card.Controls.Add(context);
                card.Controls.Add(new Label { Text = "DECISION", AutoSize = true, Location = new Point(20, 214), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                var decisionBox = new TextBox { Location = new Point(20, 236), Size = new Size(190, 36), ReadOnly = true, Text = accepted ? "Approve" : "Reject", Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, BackColor = Canvas };
                    SetPlaceholder(decisionBox, "Decision"); card.Controls.Add(decisionBox);
                card.Controls.Add(new Label { Text = "REASON CATEGORY *", AutoSize = true, Location = new Point(230, 214), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                var category = new ComboBox { Location = new Point(230, 236), Size = new Size(328, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
                category.Items.AddRange(new object[] { "Evidence verified", "Policy exception", "Customer service resolution", "Other" });
                category.SelectedIndex = 0;
                card.Controls.Add(category);
                card.Controls.Add(new Label { Text = "DECISION NOTES *", AutoSize = true, Location = new Point(20, 292), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                var notes = new TextBox { Location = new Point(20, 314), Size = new Size(538, 84), Multiline = true, MaxLength = 1000, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
                SetPlaceholder(notes, "Enter manager approval/rejection notes...");
                card.Controls.Add(notes);
                var confirm = new CheckBox { Text = "I confirm this decision is within my branch approval authority.", AutoSize = true, Location = new Point(20, 414), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), UseMnemonic = false };
                card.Controls.Add(confirm);
                card.Controls.Add(new Label { Text = "Recorded as " + staffName + " · Branch Manager", AutoSize = true, Location = new Point(20, 450), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
                var cancel = ActionButton("Cancel", false); cancel.UseMnemonic = false; cancel.Location = new Point(348, 476); cancel.Size = new Size(96, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(cancel);
                var save = ActionButton(accepted ? "Confirm approve" : "Confirm reject", true); save.UseMnemonic = false; save.Location = new Point(454, 476); save.Size = new Size(104, 36);
                if (!accepted) save.BackColor = Color.FromArgb(220, 38, 38);
                save.Click += delegate
                {
                    if (category.SelectedItem == null || string.IsNullOrWhiteSpace(notes.Text)) { MessageBox.Show(dialog, "Choose a reason category and enter decision notes.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (!confirm.Checked) { MessageBox.Show(dialog, "Confirm your branch approval authority before continuing.", "Confirmation required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (MessageBox.Show(dialog, decision + " request OV-" + requestId.ToString("D3") + "?", "Confirm override decision", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        repository.ReviewBranchVoidRefundRequest(currentBranchId, requestId, decision, Convert.ToString(category.SelectedItem) + ": " + notes.Text.Trim(), username);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, "The override decision could not be saved. " + ex.Message, "Review error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                card.Controls.Add(save);
                dialog.Controls.Add(card);
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (managerDashboardOverridesGrid != null && !managerDashboardOverridesGrid.IsDisposed) RefreshManagerOverview();
                    if (managerOverrideGrid != null && !managerOverrideGrid.IsDisposed) RefreshManagerOverrideGrid();
                }
            }
        }

        private Control ManagerMetricCard(string title, string pillText, string subLabel, int index)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(16, 12, 12, 10) };
            var fill = index < 2 ? Color.FromArgb(220, 252, 231) : index == 2 ? Color.FromArgb(254, 243, 199) : Color.FromArgb(254, 226, 226);
            var fore = index < 2 ? Color.FromArgb(21, 128, 61) : index == 2 ? Color.FromArgb(180, 83, 9) : Color.FromArgb(185, 28, 28);
            var pill = new StatusPill(pillText, fill, fore) { AutoSize = true, MinimumSize = new Size(0, 22), Padding = new Padding(10, 2, 10, 2), Size = new Size(TextRenderer.MeasureText(pillText, new Font("Segoe UI", 7.5F, FontStyle.Bold)).Width + 20, 26), Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            card.Controls.Add(pill);
            var titleLabel = new Label { Text = title, AutoSize = false, Location = new Point(16, 14), Width = 0, Height = 22, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 9F), AutoEllipsis = true, BackColor = Color.Transparent };
            card.Controls.Add(titleLabel);
            var value = new Label { Text = "0", AutoSize = true, Location = new Point(14, 42), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold) };
            card.Controls.Add(value);
            card.Controls.Add(new Label { Text = subLabel, AutoEllipsis = true, Location = new Point(14, 78), Size = new Size(210, 16), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            Action positionHeader = delegate
            {
                pill.Left = card.ClientSize.Width - pill.Width - 14;
                titleLabel.Width = Math.Max(0, pill.Left - 24);
                pill.BringToFront();
            };
            card.Resize += delegate { positionHeader(); };
            positionHeader();
            card.Tag = value;
            return card;
        }

        private static Control ManagerSearchControl(TextBox search, string placeholder, int height = 32)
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

        private Panel ManagerHeading(string title, string subtitle)
        {
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "WORKSPACE  /  " + (roleName == "Manager" ? "BRANCH MANAGER" : roleName.ToUpperInvariant()), AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 20), ForeColor = Blue, Font = new Font("Segoe UI", 18F, FontStyle.Bold) });
            return heading;
        }

        private static DataGridView ManagerGrid()
        {
            var result = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 36, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 52 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = GridDivider, Font = new Font("Segoe UI", 8.5F) };
            result.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
            result.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            result.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
            result.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            result.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            result.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            result.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            result.DefaultCellStyle.SelectionBackColor = GridSelection;
            result.DefaultCellStyle.SelectionForeColor = Navy;
            result.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            result.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            return result;
        }

        private void ShowManagerStaff()
        {
            ClearPage("Staff & Performance");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ManagerHeading("Staff & Performance", "Manage Front Desk and Production branch accounts."), 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var roster = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = new Padding(0, 0, 12, 0) };
            var rosterLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            rosterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            rosterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            rosterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            rosterLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var rosterHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            rosterHeader.Controls.Add(new Label { Text = "Branch roster", AutoSize = true, Location = new Point(0, 1), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold) });
            rosterLayout.Controls.Add(rosterHeader, 0, 0);
            var roleTabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            managerStaffRoleTabs = new Button[3];
            var roleNames = new[] { "All Staff", "Front Desk", "Production" };
            for (var i = 0; i < roleNames.Length; i++)
            {
                var roleTab = new Button { Text = roleNames[i], Tag = roleNames[i], Width = 105, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
                roleTab.FlatAppearance.BorderSize = 0;
                roleTab.Click += ManagerStaffRoleTab_Click;
                managerStaffRoleTabs[i] = roleTab;
                roleTabs.Controls.Add(roleTab);
            }
            rosterLayout.Controls.Add(roleTabs, 0, 1);
            var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116F));
            managerStaffSearch = new TextBox { Font = new Font("Segoe UI", 9F) };
            var staffSearchControl = ManagerSearchControl(managerStaffSearch, "Search staff name or role...");
            managerStaffSearch.TextChanged += delegate { RefreshManagerStaffGrid(); };
            managerStaffStatusFilter = new ComboBox { Dock = DockStyle.Fill, Height = 32, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 8, 2) };
            managerStaffStatusFilter.Items.AddRange(new object[] { "All statuses", "Active", "Inactive" });
            managerStaffStatusFilter.SelectedIndex = 0;
            managerStaffStatusFilter.SelectedIndexChanged += delegate { RefreshManagerStaffGrid(); };
            var add = ActionButton("+ Add Staff", true);
            add.Dock = DockStyle.Fill;
            add.Height = 32;
            add.Margin = new Padding(0, 2, 0, 2);
            add.Click += delegate { OpenManagerStaffEditor(null); };
            toolbar.Controls.Add(staffSearchControl, 0, 0);
            toolbar.Controls.Add(managerStaffStatusFilter, 1, 0);
            toolbar.Controls.Add(add, 2, 0);
            rosterLayout.Controls.Add(toolbar, 0, 2);
            managerStaffGrid = ManagerGrid();
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "StaffUserId", DataPropertyName = "StaffUserId", Visible = false });
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "FullName", DataPropertyName = "FullName", HeaderText = "STAFF NAME", FillWeight = 125, MinimumWidth = 120 });
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "RoleName", DataPropertyName = "RoleName", HeaderText = "ROLE", FillWeight = 75, MinimumWidth = 90 });
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "OrdersHandled", DataPropertyName = "OrdersHandled", HeaderText = "JOBS HANDLED", FillWeight = 78, MinimumWidth = 90 });
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TurnaroundRate", DataPropertyName = "TurnaroundRate", HeaderText = "ON-TIME %", FillWeight = 72, MinimumWidth = 75 });
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "IsActive", DataPropertyName = "IsActive", HeaderText = "STATUS", FillWeight = 70, MinimumWidth = 78 });
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EditStaff", HeaderText = "EDIT", Tag = "Edit", FillWeight = 48, MinimumWidth = 58, SortMode = DataGridViewColumnSortMode.NotSortable });
            managerStaffGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ToggleStaff", HeaderText = "TOGGLE", Tag = "Toggle", FillWeight = 55, MinimumWidth = 66, SortMode = DataGridViewColumnSortMode.NotSortable });
            managerStaffGrid.CellFormatting += ManagerStaffGrid_CellFormatting;
            managerStaffGrid.CellPainting += ManagerStaffGrid_CellPainting;
            managerStaffGrid.CellClick += ManagerStaffGrid_CellContentClick;
            managerStaffGrid.SelectionChanged += ManagerStaffGrid_SelectionChanged;
            rosterLayout.Controls.Add(managerStaffGrid, 0, 3);
            roster.Controls.Add(rosterLayout);
            body.Controls.Add(roster, 0, 0);
            BuildManagerStaffPerformanceCard(body);
            layout.Controls.Add(body, 0, 1);
            contentPanel.Controls.Add(layout);
            SetManagerStaffRoleTab("All Staff");
            RefreshManagerStaffGrid();
        }

        private void RefreshManagerStaffGrid()
        {
            if (managerStaffGrid == null || managerStaffGrid.IsDisposed) return;
            var staff = repository.GetManagerStaffPerformance(currentBranchId, managerStaffSearch == null ? string.Empty : managerStaffSearch.Text.Trim());
            var filtered = staff.Clone();
            foreach (DataRow row in staff.Rows)
            {
                row["FullName"] = Regex.Replace(Convert.ToString(row["FullName"]).Trim(), @"\s+", " ");
                var role = Convert.ToString(row["RoleName"]);
                if (managerStaffRoleTab == "Front Desk" && role != "Front Desk" && role != "FrontDesk") continue;
                if (managerStaffRoleTab == "Production" && role != "Production") continue;
                if (managerStaffStatusFilter != null && managerStaffStatusFilter.SelectedIndex > 0 && Convert.ToBoolean(row["IsActive"]) != (managerStaffStatusFilter.SelectedItem.ToString() == "Active")) continue;
                filtered.ImportRow(row);
            }
            managerStaffGrid.DataSource = filtered;            if (filtered.Rows.Count > 0 && managerStaffGrid.Rows.Count > 0 && managerStaffGrid.Rows[0].DataBoundItem is DataRowView selected) SelectManagerStaff(selected);
            else ClearManagerStaffSelection();
        }

        private void BuildManagerStaffPerformanceCard(TableLayoutPanel body)
        {
            var performance = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(16), Margin = Padding.Empty };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 9, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
            for (var i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            managerStaffDetailName = new Label { Text = "Select a staff member", AutoSize = false, Location = new Point(0, 0), Size = new Size(240, 24), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true };
            managerStaffDetailRole = new Label { Text = "Branch operator", AutoSize = false, Location = new Point(0, 28), Size = new Size(190, 18), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) };
            managerStaffDetailStatus = new StatusPill("On shift", Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61)) { AutoSize = true, MinimumSize = new Size(0, 22), Padding = new Padding(8, 2, 8, 2), Size = new Size(72, 26), Location = new Point(205, 22), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            header.Controls.Add(managerStaffDetailName); header.Controls.Add(managerStaffDetailRole); header.Controls.Add(managerStaffDetailStatus);
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(new Panel { Dock = DockStyle.Fill, Height = 1, BackColor = Border, Margin = Padding.Empty }, 0, 1);
            managerStaffCompleted = AddManagerPerformanceRow(layout, 2, "Jobs handled");
            managerStaffOnTime = AddManagerPerformanceRow(layout, 3, "On-time completion");
            managerStaffAverage = AddManagerPerformanceRow(layout, 4, "Average turnaround");
            managerStaffFastest = AddManagerPerformanceRow(layout, 5, "Fastest turnaround");
            managerStaffRework = AddManagerPerformanceRow(layout, 6, "Rework count");
            var noteCard = new RoundedPanel { Dock = DockStyle.Fill, Radius = 8, BackColor = Color.FromArgb(248, 250, 252), BorderColor = Border, Padding = new Padding(10), Margin = new Padding(0, 6, 0, 8) };
            noteCard.Controls.Add(new Label { Text = "LATEST SHIFT NOTE", Dock = DockStyle.Top, Height = 18, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
            managerStaffLatestNote = new Label { Text = "Select a staff member to review shift notes.", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true };
            noteCard.Controls.Add(managerStaffLatestNote);
            layout.Controls.Add(noteCard, 0, 7);
            var logShift = ActionButton("+ Log Shift Note", true); logShift.Dock = DockStyle.Fill; logShift.Margin = Padding.Empty; logShift.Click += delegate { OpenManagerShiftNoteDialog(); };
            layout.Controls.Add(logShift, 0, 8);
            Action positionStaffHeader = delegate
            {
                if (managerStaffDetailStatus == null || managerStaffDetailStatus.IsDisposed) return;
                managerStaffDetailStatus.Left = header.ClientSize.Width - managerStaffDetailStatus.Width - 20;
                managerStaffDetailStatus.Top = 22;
                managerStaffDetailStatus.BringToFront();
                managerStaffDetailName.Width = Math.Max(0, managerStaffDetailStatus.Left - 16);
            };
            managerStaffDetailStatus.TextChanged += delegate { positionStaffHeader(); };
            header.Resize += delegate { positionStaffHeader(); };
            performance.Resize += delegate { positionStaffHeader(); };
            positionStaffHeader();
            performance.Controls.Add(layout);
            body.Controls.Add(performance, 1, 0);
        }

        private static Label AddManagerPerformanceRow(TableLayoutPanel layout, int row, string caption)
        {
            var item = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            item.Controls.Add(new Label { Text = caption, AutoSize = false, Location = new Point(0, 0), Size = new Size(180, 34), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft });
            var value = new Label { Text = "—", AutoSize = false, Dock = DockStyle.Right, Width = 90, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight };
            item.Controls.Add(value);
            layout.Controls.Add(item, 0, row);
            return value;
        }

        private void ManagerStaffRoleTab_Click(object sender, EventArgs e)
        {
            var tab = sender as Button;
            if (tab == null || tab.IsDisposed) return;
            SetManagerStaffRoleTab(Convert.ToString(tab.Tag));
            RefreshManagerStaffGrid();
        }

        private void SetManagerStaffRoleTab(string role)
        {
            managerStaffRoleTab = role;
            if (managerStaffRoleTabs != null)
            {
                foreach (var item in managerStaffRoleTabs)
                {
                    if (item == null || item.IsDisposed) continue;
                    var active = Convert.ToString(item.Tag) == managerStaffRoleTab;
                    item.ForeColor = active ? Navy : Muted;
                    item.Font = new Font("Segoe UI", 8.5F, active ? FontStyle.Bold : FontStyle.Regular);
                }
            }
        }

        private void ManagerStaffGrid_SelectionChanged(object sender, EventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || current.SelectedRows.Count == 0 || current.SelectedRows[0].IsNewRow || current.SelectedRows[0].DataBoundItem == null) return;
            SelectManagerStaff(current.SelectedRows[0].DataBoundItem as DataRowView);
        }

        private void SelectManagerStaff(DataRowView staff)
        {
            if (staff == null || managerStaffLatestNote == null || managerStaffLatestNote.IsDisposed) return;
            selectedManagerStaffId = Convert.ToInt32(staff["StaffUserId"]);
            managerStaffDetailName.Text = Regex.Replace(Convert.ToString(staff["FullName"]).Trim(), @"\s+", " ");
            var role = Convert.ToString(staff["RoleName"]);
            managerStaffDetailRole.Text = "STF-" + selectedManagerStaffId.ToString("D3") + " · " + (role == "FrontDesk" ? "Front Desk" : role);
            var active = Convert.ToBoolean(staff["IsActive"]);
            managerStaffDetailStatus.Text = active ? "On shift" : "Inactive";
            managerStaffDetailStatus.SetColors(active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249), active ? Color.FromArgb(21, 128, 61) : Muted);
            managerStaffCompleted.Text = Convert.ToString(staff["OrdersHandled"]);
            managerStaffOnTime.Text = Convert.ToDecimal(staff["TurnaroundRate"]).ToString("N1") + "%";
            managerStaffAverage.Text = FormatManagerDuration(Convert.ToDouble(staff["AverageTurnaroundMinutes"]));
            managerStaffFastest.Text = FormatManagerDuration(Convert.ToDouble(staff["FastestTurnaroundMinutes"]));
            managerStaffRework.Text = Convert.ToString(staff["ReworkCount"]);
            var notes = repository.GetBranchManagerLatestShiftNote(currentBranchId, selectedManagerStaffId);
            if (notes.Rows.Count == 0) managerStaffLatestNote.Text = "No shift notes have been recorded.";
            else
            {
                var details = Convert.ToString(notes.Rows[0]["Details"]);
                var separator = "; Note=";
                managerStaffLatestNote.Text = (details.Contains(separator) ? details.Substring(details.IndexOf(separator, StringComparison.Ordinal) + separator.Length) : details) + Environment.NewLine + Convert.ToDateTime(notes.Rows[0]["CreatedAt"]).ToString("MMM d, yyyy");
            }
        }

        private void ClearManagerStaffSelection()
        {
            selectedManagerStaffId = 0;
            if (managerStaffDetailName == null || managerStaffDetailName.IsDisposed) return;
            managerStaffDetailName.Text = "Select a staff member";
            managerStaffDetailRole.Text = "Branch operator";
            managerStaffDetailStatus.Text = "On shift";
            managerStaffDetailStatus.SetColors(Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61));
            managerStaffCompleted.Text = managerStaffOnTime.Text = managerStaffAverage.Text = managerStaffFastest.Text = managerStaffRework.Text = "—";
            managerStaffLatestNote.Text = "Select a staff member to review shift notes.";
        }

        private static string FormatManagerDuration(double minutes)
        {
            if (minutes <= 0) return "—";
            var value = TimeSpan.FromMinutes(minutes);
            return value.TotalHours >= 1 ? ((int)value.TotalHours).ToString() + "h " + value.Minutes.ToString() + "m" : Math.Max(1, value.Minutes).ToString() + "m";
        }

        private void OpenManagerShiftNoteDialog()
        {
            if (selectedManagerStaffId <= 0 || managerStaffDetailName == null || managerStaffDetailName.IsDisposed)
            {
                MessageBox.Show(this, "Select a staff member before logging a shift note.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (var dialog = new Form { Text = "Log Shift Note", ClientSize = new Size(680, 500), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Size = new Size(620, 438), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                Action centerCard = delegate { card.Location = new Point((dialog.ClientSize.Width - card.Width) / 2, (dialog.ClientSize.Height - card.Height) / 2); };
                dialog.Resize += delegate { centerCard(); };
                centerCard();
                var header = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Blue };
                header.Controls.Add(new Label { Text = "BRANCH MANAGEMENT  /  LOG SHIFT NOTE", AutoSize = true, Location = new Point(24, 10), ForeColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                header.Controls.Add(new Label { Text = "Log Shift Note", AutoSize = true, Location = new Point(24, 30), ForeColor = Color.White, Font = new Font("Segoe UI", 15F, FontStyle.Bold) });
                var close = new Button { Text = "×", Dock = DockStyle.Right, Width = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Blue, Font = new Font("Segoe UI", 15F), DialogResult = DialogResult.Cancel };
                close.FlatAppearance.BorderSize = 0;
                header.Controls.Add(close);
                card.Controls.Add(header);
                card.Controls.Add(new Label { Text = managerStaffDetailName.Text + " · " + managerStaffDetailRole.Text, Location = new Point(24, 88), Size = new Size(572, 42), BackColor = Color.FromArgb(248, 250, 252), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0) });
                AddManagerFieldLabel(card, "SHIFT DATE *", 24, 145);
                var shiftDate = new DateTimePicker { Location = new Point(24, 166), Size = new Size(270, 36), Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 9F) };
                card.Controls.Add(shiftDate);
                AddManagerFieldLabel(card, "NOTE CATEGORY *", 316, 145);
                var category = new ComboBox { Location = new Point(316, 166), Size = new Size(280, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
                category.Items.AddRange(new object[] { "Performance", "Coaching", "Attendance", "Recognition", "Other" }); category.SelectedIndex = 0; card.Controls.Add(category);
                AddManagerFieldLabel(card, "SHIFT NOTE *", 24, 215);
                var note = new TextBox { Location = new Point(24, 236), Size = new Size(572, 110), Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 400, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
                SetPlaceholder(note, "Enter shift note..."); card.Controls.Add(note);
                card.Controls.Add(new Label { Text = "This note is stored in the branch audit trail and visible to authorized managers.", Location = new Point(24, 356), Size = new Size(572, 26), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
                var save = ActionButton("Save Note", true); save.Location = new Point(466, 386); save.Size = new Size(130, 36);
                save.Click += delegate
                {
                    if (category.SelectedItem == null || string.IsNullOrWhiteSpace(note.Text)) { MessageBox.Show(dialog, "Choose a category and enter the shift note.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (MessageBox.Show(dialog, "Save this shift note for " + managerStaffDetailName.Text + "?", "Confirm shift note", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        repository.LogBranchManagerShiftNote(currentBranchId, selectedManagerStaffId, shiftDate.Value.Date, Convert.ToString(category.SelectedItem), note.Text.Trim(), username);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, "The shift note could not be saved. " + ex.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(354, 386); cancel.Size = new Size(100, 36); cancel.DialogResult = DialogResult.Cancel;
                card.Controls.Add(save); card.Controls.Add(cancel); dialog.Controls.Add(card); dialog.AcceptButton = save; dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK && managerStaffGrid != null && !managerStaffGrid.IsDisposed && managerStaffGrid.SelectedRows.Count > 0) SelectManagerStaff(managerStaffGrid.SelectedRows[0].DataBoundItem as DataRowView);
            }
        }

        private void ManagerStaffGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null) return;
            var column = current.Columns[e.ColumnIndex].Name;
            if (column == "TurnaroundRate")
            {
                var onTimeRate = Convert.ToDecimal(e.Value);
                e.Value = onTimeRate.ToString("N1") + "%";
                e.FormattingApplied = true;
            }
            else if (column == "IsActive")
            {
                var active = Convert.ToBoolean(e.Value);
                e.Value = active ? "Active" : "Inactive";
                e.FormattingApplied = true;
                e.CellStyle.ForeColor = active ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
                e.CellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            }
        }

        private void ManagerStaffGrid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= current.Columns.Count) return;
            var column = current.Columns[e.ColumnIndex];
            if (column.Name != "EditStaff" && column.Name != "ToggleStaff") return;
            e.PaintBackground(e.CellBounds, true);
            var bounds = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 24) / 2, Math.Max(1, e.CellBounds.Width - 12), 24);
            var edit = column.Name == "EditStaff";
            var fill = edit ? Color.FromArgb(239, 246, 255) : Color.FromArgb(241, 245, 249);
            var fore = edit ? Blue : Color.FromArgb(51, 65, 85);
            using (var path = RoundedPath(bounds, 6))
            using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
            using (var font = new Font("Segoe UI", 7.5F, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, Convert.ToString(column.Tag), font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.Handled = true;
        }

        private void ManagerStaffGrid_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || current.Rows[e.RowIndex].IsNewRow || current.Rows[e.RowIndex].DataBoundItem == null) return;
            var view = current.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var column = current.Columns[e.ColumnIndex].Name;
            if (column == "EditStaff") OpenManagerStaffEditor(view);
            else if (column == "ToggleStaff")
            {
                var active = Convert.ToBoolean(view["IsActive"]);
                var action = active ? "Deactivate" : "Activate";
                if (MessageBox.Show(this, action + " branch account '" + Convert.ToString(view["Username"]) + "'?", "Confirm staff status", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    repository.ToggleManagerStaffActive(currentBranchId, Convert.ToInt32(view["StaffUserId"]), !active);
                    RefreshManagerStaffGrid();
                }
                catch (Exception ex) { MessageBox.Show(this, "Staff status could not be changed. " + ex.Message, "Update error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void OpenManagerStaffEditor(DataRowView staff)
        {
            var editing = staff != null;
            var dialog = new Form { Text = editing ? "Edit Branch Staff" : "Add Branch Staff", ClientSize = new Size(680, 560), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), AutoScroll = false, Font = new Font("Segoe UI", 9F), ShowInTaskbar = false };
            var card = new Panel { Location = new Point(30, 31), Size = new Size(620, 498), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var top = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Blue };
            top.Controls.Add(new Label { Text = editing ? "Edit Staff Account" : "Add Staff Account", AutoSize = true, Location = new Point(24, 17), ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold) });
            top.Controls.Add(new Label { Text = "Front Desk and Production accounts only", AutoSize = true, Location = new Point(26, 46), ForeColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 8F) });
            var close = new Button { Text = "×", Dock = DockStyle.Right, Width = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Blue, Font = new Font("Segoe UI", 15F), DialogResult = DialogResult.Cancel }; close.FlatAppearance.BorderSize = 0; top.Controls.Add(close); card.Controls.Add(top);
            AddManagerFieldLabel(card, "USERNAME", 28, 92);
            var usernameBox = new TextBox { Location = new Point(28, 112), Size = new Size(270, 36), Multiline = true, MaxLength = 50, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = editing ? Convert.ToString(staff["Username"]) : string.Empty };
            SetPlaceholder(usernameBox, "e.g. juan.delacruz"); card.Controls.Add(usernameBox);
            AddManagerFieldLabel(card, "ROLE", 328, 92);
            var roleBox = new ComboBox { Location = new Point(328, 112), Size = new Size(264, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
            roleBox.Items.AddRange(new object[] { "Front Desk", "Production" });
            roleBox.SelectedItem = editing ? (Convert.ToString(staff["RoleName"]) == "Production" ? "Production" : "Front Desk") : "Front Desk";
            card.Controls.Add(roleBox);
            AddManagerFieldLabel(card, "FIRST NAME", 28, 166);
            var firstBox = new TextBox { Location = new Point(28, 186), Size = new Size(270, 36), Multiline = true, MaxLength = 80, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = editing ? Convert.ToString(staff.Row["FullName"]).Split(' ')[0] : string.Empty };
            SetPlaceholder(firstBox, "Enter first name..."); card.Controls.Add(firstBox);
            AddManagerFieldLabel(card, "LAST NAME", 328, 166);
            var lastBox = new TextBox { Location = new Point(328, 186), Size = new Size(264, 36), Multiline = true, MaxLength = 80, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = editing ? LastName(Convert.ToString(staff.Row["FullName"])) : string.Empty };
            SetPlaceholder(lastBox, "Enter last name..."); card.Controls.Add(lastBox);
            AddManagerFieldLabel(card, "EMAIL FOR EMAIL-ONLY ALERTS", 28, 240);
            var emailBox = new TextBox { Location = new Point(28, 260), Size = new Size(564, 36), MaxLength = 150, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = editing && staff.Row.Table.Columns.Contains("EmailAddress") ? Convert.ToString(staff["EmailAddress"]) : string.Empty };
            SetPlaceholder(emailBox, "Enter email address..."); card.Controls.Add(emailBox);
            AddManagerFieldLabel(card, "PASSWORD", 28, 312);
            var passwordBox = new TextBox { Location = new Point(28, 332), Size = new Size(564, 36), Multiline = true, MaxLength = 100, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true };
            SetPlaceholder(passwordBox, editing ? "Leave blank to keep the current password" : "Create temporary password..."); card.Controls.Add(passwordBox);
            var save = ActionButton(editing ? "Save Changes" : "Create Account", true);
            save.Location = new Point(442, 420); save.Size = new Size(150, 36);
            save.Click += delegate
            {
                if (!string.IsNullOrWhiteSpace(emailBox.Text))
                {
                    try { new System.Net.Mail.MailAddress(emailBox.Text.Trim()); }
                    catch (FormatException) { MessageBox.Show(dialog, "Enter a valid email address for email-only alerts.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); emailBox.Focus(); return; }
                }
                if (string.IsNullOrWhiteSpace(usernameBox.Text) || string.IsNullOrWhiteSpace(firstBox.Text) || string.IsNullOrWhiteSpace(lastBox.Text) || roleBox.SelectedItem == null || (!editing && string.IsNullOrWhiteSpace(passwordBox.Text)))
                {
                    MessageBox.Show(dialog, editing ? "Username, first name, last name, and role are required." : "Complete all account fields, including the initial password.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var caption = editing ? "Save these staff account changes?" : "Create this branch staff account?";
                if (MessageBox.Show(dialog, caption, "Confirm staff account", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                var role = Convert.ToString(roleBox.SelectedItem) == "Front Desk" ? "FrontDesk" : "Production";
                try
                {
                    if (editing) repository.UpdateManagerStaff(currentBranchId, Convert.ToInt32(staff["StaffUserId"]), usernameBox.Text.Trim(), firstBox.Text.Trim(), lastBox.Text.Trim(), role, passwordBox.Text, emailBox.Text.Trim());
                    else repository.AddManagerStaff(currentBranchId, usernameBox.Text.Trim(), firstBox.Text.Trim(), lastBox.Text.Trim(), role, passwordBox.Text, emailBox.Text.Trim());
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                }
                catch (Exception ex) { MessageBox.Show(dialog, "Staff account could not be saved. " + ex.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            card.Controls.Add(save);
            var cancel = ActionButton("Cancel", false); cancel.Location = new Point(332, 420); cancel.Size = new Size(100, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(cancel); dialog.Controls.Add(card);
            dialog.AcceptButton = save; dialog.CancelButton = cancel;
            if (dialog.ShowDialog(this) == DialogResult.OK) RefreshManagerStaffGrid();
        }

        private static string LastName(string fullName)
        {
            var parts = (fullName ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length < 2 ? string.Empty : parts[parts.Length - 1];
        }

        private static void AddManagerFieldLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
        }

        private static Control ManagerLabeledControl(string label, Control control)
        {
            var container = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F)); container.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            container.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty }, 0, 0);
            control.Dock = DockStyle.Fill; control.Margin = Padding.Empty; container.Controls.Add(control, 0, 1);
            return container;
        }

        private void ShowManagerStockAndDowntime()
        {
            ClearPage("Stock & Machine Downtime");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ManagerHeading("Stock & Machine Downtime", "Monitor substrate and ink levels, printer availability, and ticket rerouting."), 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var stockCard = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = new Padding(0, 0, 10, 0) };
            var stockLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            stockLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); stockLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var stockHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            stockHeader.Controls.Add(new Label { Text = "MATERIAL STOCK LEVELS", AutoSize = true, Location = new Point(6, 12), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold) });
            var restock = ActionButton("Request Restock", true); restock.Size = new Size(132, 34); restock.Anchor = AnchorStyles.Top | AnchorStyles.Right; restock.Location = new Point(0, 3); restock.Click += delegate { RequestManagerRestock(); };
            stockHeader.Controls.Add(restock);
            stockHeader.Resize += delegate { restock.Left = stockHeader.ClientSize.Width - restock.Width; };
            stockLayout.Controls.Add(stockHeader, 0, 0);
            managerStockGrid = ManagerGrid();
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaterialName", DataPropertyName = "MaterialName", HeaderText = "MATERIAL / SUBSTRATE", FillWeight = 130, MinimumWidth = 135 });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Category", DataPropertyName = "Category", HeaderText = "TYPE", FillWeight = 75, MinimumWidth = 85 });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "CurrentStock", DataPropertyName = "CurrentStock", HeaderText = "ON HAND", FillWeight = 65, MinimumWidth = 82, DefaultCellStyle = { Format = "N2" } });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Unit", DataPropertyName = "Unit", HeaderText = "UNIT", FillWeight = 48, MinimumWidth = 58 });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ReorderLevel", DataPropertyName = "ReorderLevel", HeaderText = "REORDER", FillWeight = 60, MinimumWidth = 76, DefaultCellStyle = { Format = "N2" } });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "StockStatus", DataPropertyName = "StockStatus", HeaderText = "STOCK", FillWeight = 75, MinimumWidth = 92 });
            managerStockGrid.CellPainting += ManagerStatusCellPainting;
            stockLayout.Controls.Add(managerStockGrid, 0, 1);
            stockCard.Controls.Add(stockLayout);
            body.Controls.Add(stockCard, 0, 0);

            var machineCard = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = Padding.Empty };
            var machineLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            machineLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); machineLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); machineLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            machineLayout.Controls.Add(new Label { Text = "MACHINE AVAILABILITY", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0) }, 0, 0);
            managerEquipmentGrid = ManagerGrid();
            managerEquipmentGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EquipmentName", DataPropertyName = "EquipmentName", HeaderText = "PRINTER", FillWeight = 100, MinimumWidth = 125 });
            managerEquipmentGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MachineStatus", DataPropertyName = "MachineStatus", HeaderText = "STATUS", FillWeight = 85, MinimumWidth = 108 });
            managerEquipmentGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "DownReason", DataPropertyName = "DownReason", HeaderText = "DOWNTIME REASON", FillWeight = 120, MinimumWidth = 140 });
            managerEquipmentGrid.CellPainting += ManagerStatusCellPainting;
            machineLayout.Controls.Add(managerEquipmentGrid, 0, 1);
            var machineActions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(2, 4, 0, 0) };
            var operational = ActionButton("Operational", false); operational.Size = new Size(126, 36); operational.Margin = new Padding(0, 0, 8, 0); operational.Click += delegate { SetSelectedMachineOperational(); };
            managerMachineStatus = new ComboBox { Width = 120, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 8, 0) };
            managerMachineStatus.Items.AddRange(new object[] { "Maintenance", "Down" }); managerMachineStatus.SelectedIndex = 0;
            var down = ActionButton("Set Status", true); down.Size = new Size(100, 36); down.Margin = Padding.Empty; down.Click += delegate { SetSelectedMachineDown(); };
            machineActions.Controls.Add(operational); machineActions.Controls.Add(managerMachineStatus); machineActions.Controls.Add(down);
            machineLayout.Controls.Add(machineActions, 0, 2);
            machineCard.Controls.Add(machineLayout);
            body.Controls.Add(machineCard, 1, 0);
            layout.Controls.Add(body, 0, 1);
            contentPanel.Controls.Add(layout);
            RefreshManagerStockGrid();
            RefreshManagerEquipmentGrid();
        }

        private void ShowManagerMaterialStock()
        {
            ClearPage("Material Stock");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ManagerHeading("Material Stock", "Monitor branch inventory, low-stock alerts, and material movements."), 0, 0);
            var addMaterial = ActionButton("+ Add Material", true); addMaterial.Size = new Size(138, 36); addMaterial.Anchor = AnchorStyles.Top | AnchorStyles.Right; addMaterial.Click += delegate { OpenManagerAddMaterialDialog(); };
            var heading = layout.GetControlFromPosition(0, 0); heading.Controls.Add(addMaterial); heading.Resize += delegate { addMaterial.Location = new Point(Math.Max(0, heading.ClientSize.Width - addMaterial.Width), 10); };
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            var inventory = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 10, 0) };
            var inventoryLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            inventoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F)); inventoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); inventoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); inventoryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            inventoryLayout.Controls.Add(new Label { Text = "Material inventory", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142F));
            managerMaterialSearch = new TextBox { Font = new Font("Segoe UI", 8.5F) };
            var materialSearchControl = ManagerSearchControl(managerMaterialSearch, "Search material name or SKU...", 36);
            managerMaterialSearch.TextChanged += delegate { RefreshManagerStockGrid(); };
            managerMaterialCategory = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty }; managerMaterialCategory.Items.Add("All categories"); managerMaterialCategory.SelectedIndex = 0; managerMaterialCategory.SelectedIndexChanged += delegate { if (!loadingManagerStockSelection) RefreshManagerStockGrid(); };
            filters.Controls.Add(materialSearchControl, 0, 0); filters.Controls.Add(managerMaterialCategory, 1, 0); inventoryLayout.Controls.Add(filters, 0, 1);
            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            foreach (var tabName in new[] { "All materials", "Low stock", "Adjustment history" }) { var tab = new Button { Text = tabName, Tag = tabName, Width = 120, Height = 32, FlatStyle = FlatStyle.Flat, FlatAppearance = { BorderSize = 0 }, ForeColor = Muted, BackColor = Color.White, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 0, 6, 0) }; tab.Click += ManagerMaterialTab_Click; tabs.Controls.Add(tab); }
            inventoryLayout.Controls.Add(tabs, 0, 2);
            managerStockGrid = ManagerGrid(); managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaterialId", DataPropertyName = "MaterialId", Visible = false });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaterialCode", DataPropertyName = "MaterialCode", HeaderText = "SKU", FillWeight = 66, MinimumWidth = 75 });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaterialName", DataPropertyName = "MaterialName", HeaderText = "MATERIAL", FillWeight = 105, MinimumWidth = 110 });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "CurrentStock", DataPropertyName = "CurrentStock", HeaderText = "ON HAND", FillWeight = 66, MinimumWidth = 74, DefaultCellStyle = { Format = "N2" } });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ReorderLevel", DataPropertyName = "ReorderLevel", HeaderText = "REORDER", FillWeight = 66, MinimumWidth = 74, DefaultCellStyle = { Format = "N2" } });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Unit", DataPropertyName = "Unit", HeaderText = "UNIT", FillWeight = 50, MinimumWidth = 54 });
            managerStockGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "StockStatus", DataPropertyName = "StockStatus", HeaderText = "STATUS", FillWeight = 74, MinimumWidth = 80 });
            managerStockGrid.CellPainting += ManagerStatusCellPainting; managerStockGrid.SelectionChanged += ManagerStockGrid_SelectionChanged;
            managerStockHistoryGrid = ManagerGrid(); managerStockHistoryGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "CreatedAt", DataPropertyName = "CreatedAt", HeaderText = "DATE", FillWeight = 65, MinimumWidth = 90, DefaultCellStyle = { Format = "g" } }); managerStockHistoryGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Details", DataPropertyName = "Details", HeaderText = "MOVEMENT / REASON", FillWeight = 200, MinimumWidth = 240 }); managerStockHistoryGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Username", DataPropertyName = "Username", HeaderText = "RECORDED BY", FillWeight = 90, MinimumWidth = 90 });
            inventoryLayout.Controls.Add(managerStockGrid, 0, 3); inventoryLayout.Controls.Add(managerStockHistoryGrid, 0, 3); managerStockHistoryGrid.Visible = false; inventory.Controls.Add(inventoryLayout); body.Controls.Add(inventory, 0, 0);

            var adjustment = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(16), Margin = Padding.Empty };
            var adjustmentLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F)); adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F)); adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F)); adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F)); adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F)); adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F)); adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); adjustmentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            adjustmentLayout.Controls.Add(new Label { Text = "Stock Adjustment", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            var selectedMaterial = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Margin = new Padding(0, 4, 0, 6) };
            managerSelectedMaterialName = new Label { Text = "Select a material", Location = new Point(10, 3), Size = new Size(185, 20), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true };
            managerSelectedMaterialStatus = new StatusPill("—", Color.FromArgb(241, 245, 249), Muted) { AutoSize = true, MinimumSize = new Size(0, 22), Padding = new Padding(8, 2, 8, 2), Size = new Size(44, 24), Location = new Point(200, 3), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            selectedMaterial.Controls.Add(managerSelectedMaterialName); selectedMaterial.Controls.Add(managerSelectedMaterialStatus); adjustmentLayout.Controls.Add(selectedMaterial, 0, 1);
            managerStockAlert = new Label { Text = "Choose an inventory item to view its reorder status.", Dock = DockStyle.Fill, BackColor = Color.FromArgb(254, 243, 199), ForeColor = Color.FromArgb(180, 83, 9), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0), Margin = new Padding(0, 0, 0, 6) }; adjustmentLayout.Controls.Add(managerStockAlert, 0, 2);
            managerStockMovement = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) }; managerStockMovement.Items.AddRange(new object[] { "Stock received", "Waste / Spoilage" }); managerStockMovement.SelectedIndex = 0;
            adjustmentLayout.Controls.Add(ManagerLabeledControl("MOVEMENT TYPE *", managerStockMovement), 0, 3);
            var quantityPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; quantityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F)); quantityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            managerAdjustmentQuantity = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Minimum = 0.01m, Maximum = 1000000m, Value = 1m, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 0, 8, 0) }; managerAdjustmentUnit = new TextBox { Dock = DockStyle.Fill, Height = 36, ReadOnly = true, Text = "—", BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9F), Margin = Padding.Empty }; quantityPanel.Controls.Add(managerAdjustmentQuantity, 0, 0); quantityPanel.Controls.Add(managerAdjustmentUnit, 1, 0); adjustmentLayout.Controls.Add(ManagerLabeledControl("QUANTITY *", quantityPanel), 0, 4);
            managerMaterialReference = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 100, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 8.5F) }; SetPlaceholder(managerMaterialReference, "e.g. DR-2026-1184"); adjustmentLayout.Controls.Add(ManagerLabeledControl("REFERENCE / DELIVERY NO.", managerMaterialReference), 0, 5);
            managerMaterialReason = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 300, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 8.5F) }; SetPlaceholder(managerMaterialReason, "Enter stock movement reason..."); adjustmentLayout.Controls.Add(ManagerLabeledControl("REASON / NOTES *", managerMaterialReason), 0, 6);
            var saveAdjustment = ActionButton("Save Adjustment", true); saveAdjustment.Dock = DockStyle.Fill; saveAdjustment.Margin = Padding.Empty; saveAdjustment.Click += delegate { SaveManagerStockAdjustment(); }; adjustmentLayout.Controls.Add(saveAdjustment, 0, 7);
            adjustment.Controls.Add(adjustmentLayout); body.Controls.Add(adjustment, 1, 0); layout.Controls.Add(body, 0, 1); contentPanel.Controls.Add(layout);
            RefreshManagerStockGrid();
        }

        private void ShowManagerMachineDowntime()
        {
            ClearPage("Machine Downtime");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = ManagerHeading("Machine Downtime", "Track incidents, coordinate recovery, and keep queued tickets moving.");
            var logDowntime = ActionButton("+ Log Downtime", true); logDowntime.Size = new Size(138, 36); logDowntime.Anchor = AnchorStyles.Top | AnchorStyles.Right; logDowntime.Click += delegate { SetSelectedMachineDown(); }; heading.Controls.Add(logDowntime); heading.Resize += delegate { logDowntime.Location = new Point(Math.Max(0, heading.ClientSize.Width - logDowntime.Width), 10); };
            layout.Controls.Add(heading, 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            var incidents = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 10, 0) };
            var incidentLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; incidentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F)); incidentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); incidentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); incidentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            incidentLayout.Controls.Add(new Label { Text = "Machine downtime log", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            var machineTabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; managerDowntimeTabs = new Button[3]; var incidentTabNames = new[] { "All incidents", "Active", "Resolved" };
            for (var i = 0; i < incidentTabNames.Length; i++) { var tab = new Button { Text = incidentTabNames[i], Tag = incidentTabNames[i], Width = 108, Height = 32, FlatStyle = FlatStyle.Flat, FlatAppearance = { BorderSize = 0 }, ForeColor = Muted, BackColor = Color.White, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 0, 5, 0) }; tab.Click += ManagerDowntimeTab_Click; managerDowntimeTabs[i] = tab; machineTabs.Controls.Add(tab); }
            incidentLayout.Controls.Add(machineTabs, 0, 1);
            incidentLayout.Controls.Add(new Label { Text = "Review active incidents and identify queued-ticket impact.", Dock = DockStyle.Fill, BackColor = Color.FromArgb(254, 243, 199), ForeColor = Color.FromArgb(180, 83, 9), Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0), Margin = new Padding(0, 0, 0, 6) }, 0, 2);
            managerDowntimeGrid = ManagerGrid(); managerDowntimeGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EquipmentName", DataPropertyName = "EquipmentName", HeaderText = "MACHINE / INCIDENT", FillWeight = 120, MinimumWidth = 145 }); managerDowntimeGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "UpdatedAt", DataPropertyName = "UpdatedAt", HeaderText = "STARTED", FillWeight = 85, MinimumWidth = 100, DefaultCellStyle = { Format = "g" } }); managerDowntimeGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MachineStatus", DataPropertyName = "MachineStatus", HeaderText = "STATUS", FillWeight = 78, MinimumWidth = 90 }); managerDowntimeGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "DownReason", DataPropertyName = "DownReason", HeaderText = "REPORTED ISSUE", FillWeight = 150, MinimumWidth = 170 }); managerDowntimeGrid.CellPainting += ManagerStatusCellPainting; managerDowntimeGrid.SelectionChanged += ManagerDowntimeGrid_SelectionChanged; incidentLayout.Controls.Add(managerDowntimeGrid, 0, 3); incidents.Controls.Add(incidentLayout); body.Controls.Add(incidents, 0, 0);
            var details = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(16), Margin = Padding.Empty }; managerDowntimeMachine = new Label { Text = "Select an incident", AutoSize = false, Location = new Point(16, 16), Size = new Size(300, 26), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true }; managerDowntimeStatus = new Label { Text = "—", AutoSize = true, Location = new Point(16, 48), Padding = new Padding(7, 2, 7, 2), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) }; managerDowntimeIssue = new Label { Text = "Choose an active machine to review its reported issue.", AutoSize = false, Location = new Point(16, 80), Size = new Size(320, 86), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 9F), AutoEllipsis = true }; managerDowntimeTimeline = new Label { Text = "RECOVERY TIMELINE\r\nNo incident selected.", AutoSize = false, Location = new Point(16, 176), Size = new Size(320, 130), BackColor = Color.FromArgb(248, 250, 252), ForeColor = Muted, Font = new Font("Segoe UI", 8F), Padding = new Padding(10) }; details.Controls.Add(managerDowntimeMachine); details.Controls.Add(managerDowntimeStatus); details.Controls.Add(managerDowntimeIssue); details.Controls.Add(managerDowntimeTimeline);
            var markDown = ActionButton("Update Incident", false); markDown.Location = new Point(16, 326); markDown.Size = new Size(140, 36); markDown.Click += delegate { SetSelectedMachineDown(); }; details.Controls.Add(markDown); var operational = ActionButton("Mark Operational", true); operational.BackColor = ColorTranslator.FromHtml("#F97316"); operational.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#F97316"); operational.Location = new Point(174, 326); operational.Size = new Size(145, 36); operational.Click += delegate { SetSelectedMachineOperational(); }; details.Controls.Add(operational); details.Resize += delegate { managerDowntimeIssue.Width = Math.Max(120, details.ClientSize.Width - 32); managerDowntimeTimeline.Width = managerDowntimeIssue.Width; };
            body.Controls.Add(details, 1, 0); layout.Controls.Add(body, 0, 1); contentPanel.Controls.Add(layout); RefreshManagerEquipmentGrid(); RefreshManagerDowntimeGrid();
        }

        private void ShowManagerOverrides()
        {
            ClearPage("Voids & Refunds");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ManagerHeading("Voids & Refunds", "Review branch transaction requests and document manager decisions."), 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 59F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41F));
            var inbox = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 10, 0) };
            var inboxLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            inboxLayout.Controls.Add(new Label { Text = "Override requests", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; managerOverrideTabs = new Button[3]; var statusNames = new[] { "Pending", "Approved", "Rejected" };
            for (var i = 0; i < statusNames.Length; i++) { var tab = new Button { Text = statusNames[i], Tag = statusNames[i], Width = 96, Height = 32, FlatStyle = FlatStyle.Flat, FlatAppearance = { BorderSize = 0 }, ForeColor = Muted, BackColor = Color.White, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 6, 0) }; tab.Click += ManagerOverrideTab_Click; managerOverrideTabs[i] = tab; tabs.Controls.Add(tab); }
            inboxLayout.Controls.Add(tabs, 0, 1);
            var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F)); toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            managerOverrideSearch = new TextBox { Font = new Font("Segoe UI", 8.5F) }; var overrideSearchControl = ManagerSearchControl(managerOverrideSearch, "Search request #, ticket #, or requester..."); managerOverrideSearch.TextChanged += delegate { RefreshManagerOverrideGrid(); };
            managerOverrideTypeFilter = new ComboBox { Dock = DockStyle.Fill, Height = 32, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 2, 0, 2) }; managerOverrideTypeFilter.Items.AddRange(new object[] { "All types", "Refund", "Void" }); managerOverrideTypeFilter.SelectedIndex = 0; managerOverrideTypeFilter.SelectedIndexChanged += delegate { RefreshManagerOverrideGrid(); }; toolbar.Controls.Add(overrideSearchControl, 0, 0); toolbar.Controls.Add(managerOverrideTypeFilter, 1, 0); inboxLayout.Controls.Add(toolbar, 0, 2);
            managerOverrideGrid = ManagerGrid(); managerOverrideGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "OverrideRequestId", DataPropertyName = "OverrideRequestId", Visible = false }); managerOverrideGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "RequestCode", DataPropertyName = "RequestCode", HeaderText = "REQ #", FillWeight = 62, MinimumWidth = 64 }); managerOverrideGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "RequestType", DataPropertyName = "RequestType", HeaderText = "TYPE", FillWeight = 62, MinimumWidth = 70 }); managerOverrideGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "TICKET #", FillWeight = 82, MinimumWidth = 88 }); managerOverrideGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Amount", DataPropertyName = "Amount", HeaderText = "AMOUNT", FillWeight = 80, MinimumWidth = 84 }); managerOverrideGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "RequestedAt", DataPropertyName = "RequestedAt", HeaderText = "SUBMITTED", FillWeight = 100, MinimumWidth = 104, DefaultCellStyle = { Format = "d" } }); managerOverrideGrid.CellFormatting += ManagerOverrideGrid_CellFormatting; managerOverrideGrid.SelectionChanged += ManagerOverrideGrid_SelectionChanged; inboxLayout.Controls.Add(managerOverrideGrid, 0, 3); inbox.Controls.Add(inboxLayout); body.Controls.Add(inbox, 0, 0);
            var detail = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(16), Margin = Padding.Empty };
            managerOverrideDetailHeader = new Label { Text = "Request details", AutoSize = false, Location = new Point(16, 16), Size = new Size(310, 28), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true }; managerOverrideDetailAmount = new Label { Text = "—", AutoSize = false, Location = new Point(16, 48), Size = new Size(300, 32), ForeColor = Color.FromArgb(185, 28, 28), Font = new Font("Segoe UI", 20F, FontStyle.Bold) }; managerOverrideDetailContext = new Label { Text = "Select a request from the branch queue.", AutoSize = false, Location = new Point(16, 88), Size = new Size(300, 44), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) }; detail.Controls.Add(managerOverrideDetailHeader); detail.Controls.Add(managerOverrideDetailAmount); detail.Controls.Add(managerOverrideDetailContext);
            detail.Controls.Add(new Label { Text = "REASON FROM REQUESTER", AutoSize = true, Location = new Point(16, 144), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }); managerOverrideDetailReason = new Label { Text = "—", AutoSize = false, Location = new Point(16, 164), Size = new Size(300, 110), BackColor = Color.FromArgb(248, 250, 252), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), Padding = new Padding(10), AutoEllipsis = true }; detail.Controls.Add(managerOverrideDetailReason);
            managerOverrideDetailNote = new Label { Text = "Supporting evidence / decision note appears here.", AutoSize = false, Location = new Point(16, 286), Size = new Size(300, 58), BackColor = ColorTranslator.FromHtml("#EFF6FF"), ForeColor = ColorTranslator.FromHtml("#1D4ED8"), Font = new Font("Segoe UI", 8F), Padding = new Padding(10), AutoEllipsis = true }; detail.Controls.Add(managerOverrideDetailNote);
            var approve = new ManagerPillButton("Approve", ColorTranslator.FromHtml("#DCFCE7"), ColorTranslator.FromHtml("#15803D")); approve.Location = new Point(16, 360); approve.Size = new Size(128, 36); approve.Click += delegate { if (selectedManagerOverrideId > 0) ShowManagerOverrideDecision(selectedManagerOverrideId, "Approved"); }; detail.Controls.Add(approve);
            var reject = new ManagerPillButton("Reject", ColorTranslator.FromHtml("#FEE2E2"), ColorTranslator.FromHtml("#B91C1C")); reject.Location = new Point(156, 360); reject.Size = new Size(128, 36); reject.Click += delegate { if (selectedManagerOverrideId > 0) ShowManagerOverrideDecision(selectedManagerOverrideId, "Rejected"); }; detail.Controls.Add(reject);
            detail.Resize += delegate { var width = Math.Max(120, detail.ClientSize.Width - 32); managerOverrideDetailHeader.Width = width; managerOverrideDetailAmount.Width = width; managerOverrideDetailContext.Width = width; managerOverrideDetailReason.Width = width; managerOverrideDetailNote.Width = width; };
            body.Controls.Add(detail, 1, 0); layout.Controls.Add(body, 0, 1); contentPanel.Controls.Add(layout); SetManagerOverrideTab("Pending"); RefreshManagerOverrideGrid();
        }

        private void ManagerOverrideGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || current.Columns[e.ColumnIndex].Name != "Amount" || e.Value == null) return;
            e.Value = Php(Convert.ToDecimal(e.Value));
            e.FormattingApplied = true;
        }

        private void RefreshManagerOverrideGrid()
        {
            if (managerOverrideGrid == null || managerOverrideGrid.IsDisposed) return;
            var requests = repository.GetBranchVoidRefundRequests(currentBranchId, managerOverrideStatus, managerOverrideSearch == null ? string.Empty : managerOverrideSearch.Text.Trim());
            var filtered = requests.Clone(); var type = managerOverrideTypeFilter == null || managerOverrideTypeFilter.SelectedIndex <= 0 ? "All types" : Convert.ToString(managerOverrideTypeFilter.SelectedItem);
            foreach (DataRow row in requests.Rows) { if (type != "All types" && !string.Equals(Convert.ToString(row["RequestType"]), type, StringComparison.OrdinalIgnoreCase)) continue; filtered.ImportRow(row); }
            managerOverrideGrid.DataSource = filtered;
            if (filtered.Rows.Count > 0 && managerOverrideGrid.Rows.Count > 0) SelectManagerOverride(managerOverrideGrid.Rows[0].DataBoundItem as DataRowView); else ClearManagerOverrideSelection();
        }

        private void ManagerOverrideTab_Click(object sender, EventArgs e)
        {
            var tab = sender as Button; if (tab == null || tab.IsDisposed) return; SetManagerOverrideTab(Convert.ToString(tab.Tag)); RefreshManagerOverrideGrid();
        }

        private void SetManagerOverrideTab(string selected)
        {
            managerOverrideStatus = selected; if (managerOverrideTabs == null) return;
            foreach (var tab in managerOverrideTabs) { if (tab == null || tab.IsDisposed) continue; var active = Convert.ToString(tab.Tag) == selected; tab.ForeColor = active ? Navy : Muted; tab.Font = new Font("Segoe UI", 8.5F, active ? FontStyle.Bold : FontStyle.Regular); }
        }

        private void ManagerOverrideGrid_SelectionChanged(object sender, EventArgs e)
        {
            var grid = sender as DataGridView; if (grid == null || grid.IsDisposed || grid.SelectedRows.Count == 0 || grid.SelectedRows[0].IsNewRow || grid.SelectedRows[0].DataBoundItem == null) return; SelectManagerOverride(grid.SelectedRows[0].DataBoundItem as DataRowView);
        }

        private void SelectManagerOverride(DataRowView request)
        {
            if (request == null || managerOverrideDetailHeader == null || managerOverrideDetailHeader.IsDisposed) return;
            selectedManagerOverrideId = Convert.ToInt32(request["OverrideRequestId"]); managerOverrideDetailHeader.Text = "OV-" + selectedManagerOverrideId.ToString("D3") + " · " + Convert.ToString(request["RequestType"]) + " request"; managerOverrideDetailAmount.Text = Php(Convert.ToDecimal(request["Amount"]));
            managerOverrideDetailContext.Text = "Ticket " + Convert.ToString(request["TicketNumber"]) + " · Invoice " + Convert.ToString(request["InvoiceNumber"]) + "\r\nRequested by " + Convert.ToString(request["RequestedBy"]) + " · " + Convert.ToDateTime(request["RequestedAt"]).ToString("MMM d, yyyy"); managerOverrideDetailReason.Text = Convert.ToString(request["Reason"]);
            managerOverrideDetailNote.Text = Convert.ToString(request["Status"]) == "Pending" ? "Supporting evidence attached\r\nDecision note will be recorded when reviewed." : Convert.ToString(request["Status"]) + " by " + Convert.ToString(request["ApprovedBy"]) + "\r\n" + Convert.ToString(request["OverrideNote"]);
        }

        private void ClearManagerOverrideSelection()
        {
            selectedManagerOverrideId = 0; if (managerOverrideDetailHeader == null || managerOverrideDetailHeader.IsDisposed) return; managerOverrideDetailHeader.Text = "Request details"; managerOverrideDetailAmount.Text = "—"; managerOverrideDetailContext.Text = "No requests match this filter."; managerOverrideDetailReason.Text = "—"; managerOverrideDetailNote.Text = "Supporting evidence / decision note appears here.";
        }

        private void ManagerOverrideGrid_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || current.Rows[e.RowIndex].IsNewRow || current.Rows[e.RowIndex].DataBoundItem == null) return;
            var view = current.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var column = current.Columns[e.ColumnIndex].Name;
            if (column != "Approve" && column != "Reject") return;
            var decision = column == "Approve" ? "Approved" : "Rejected";
            string note;
            if (!ShowManagerReasonDialog("Manager Override Note", "Document why this request is being " + decision.ToLowerInvariant() + ".", "Required manager override note...", 250, out note)) return;
            if (MessageBox.Show(this, decision + " the " + Convert.ToString(view["RequestType"]).ToLowerInvariant() + " request for ticket " + Convert.ToString(view["TicketNumber"]) + "?", "Confirm override decision", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                repository.ReviewBranchVoidRefundRequest(currentBranchId, Convert.ToInt32(view["OverrideRequestId"]), decision, note, username);
                RefreshManagerOverrideGrid();
                RefreshManagerOverview();
            }
            catch (Exception ex) { MessageBox.Show(this, "The override request could not be reviewed. " + ex.Message, "Review error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowManagerEscalations()
        {
            ClearPage("Feedback Escalations");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.Controls.Add(ManagerHeading("Feedback Escalations", "Assign urgent customer complaints and document their resolution."), 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            var inbox = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 10, 0) };
            var inboxLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); inboxLayout.Controls.Add(new Label { Text = "Escalated feedback", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; managerEscalationTabs = new Button[3]; var tabNames = new[] { "Open", "Resolved", "All cases" }; for (var i = 0; i < tabNames.Length; i++) { var tab = new Button { Text = tabNames[i], Tag = tabNames[i], Width = 96, Height = 32, FlatStyle = FlatStyle.Flat, FlatAppearance = { BorderSize = 0 }, ForeColor = Muted, BackColor = Color.White, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 6, 0) }; tab.Click += ManagerEscalationTab_Click; managerEscalationTabs[i] = tab; tabs.Controls.Add(tab); } inboxLayout.Controls.Add(tabs, 0, 1);
            managerEscalationSearch = new TextBox { Font = new Font("Segoe UI", 8.5F) }; var escalationSearchControl = ManagerSearchControl(managerEscalationSearch, "Search ticket #, client name, or issue...", 36); managerEscalationSearch.TextChanged += delegate { RefreshManagerEscalationGrid(); }; inboxLayout.Controls.Add(escalationSearchControl, 0, 2);
            managerEscalationGrid = ManagerGrid(); managerEscalationGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "FeedbackId", DataPropertyName = "FeedbackId", Visible = false }); managerEscalationGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "TICKET #", FillWeight = 76, MinimumWidth = 82 }); managerEscalationGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientName", DataPropertyName = "ClientName", HeaderText = "CUSTOMER", FillWeight = 102, MinimumWidth = 105 }); managerEscalationGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Subject", DataPropertyName = "Subject", HeaderText = "CUSTOMER CONCERN", FillWeight = 142, MinimumWidth = 140 }); managerEscalationGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ResolutionStatus", DataPropertyName = "ResolutionStatus", HeaderText = "STATUS", FillWeight = 78, MinimumWidth = 82 }); managerEscalationGrid.CellPainting += ManagerStatusCellPainting; managerEscalationGrid.SelectionChanged += ManagerEscalationGrid_SelectionChanged; inboxLayout.Controls.Add(managerEscalationGrid, 0, 3); inbox.Controls.Add(inboxLayout); body.Controls.Add(inbox, 0, 0);
            var detail = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(16), Margin = Padding.Empty };
            managerEscalationSubject = new Label { Text = "Select a case to review", AutoSize = false, Location = new Point(16, 16), Size = new Size(310, 26), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoEllipsis = true }; managerEscalationClient = new Label { AutoSize = false, Location = new Point(16, 46), Size = new Size(310, 36), ForeColor = Muted, Font = new Font("Segoe UI", 8F) }; managerEscalationMessage = new Label { Text = "CUSTOMER CONCERN", AutoSize = false, Location = new Point(16, 92), Size = new Size(310, 82), BackColor = Color.FromArgb(248, 250, 252), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), Padding = new Padding(10), AutoEllipsis = true }; detail.Controls.Add(managerEscalationSubject); detail.Controls.Add(managerEscalationClient); detail.Controls.Add(managerEscalationMessage);
            detail.Controls.Add(new Label { Text = "CASE ACTIVITY", AutoSize = true, Location = new Point(16, 182), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }); managerEscalationActivity = new Label { Text = "No activity recorded.", AutoSize = false, Location = new Point(16, 200), Size = new Size(310, 30), ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoEllipsis = true }; detail.Controls.Add(managerEscalationActivity);
            detail.Controls.Add(new Label { Text = "RESOLUTION OWNER", AutoSize = true, Location = new Point(16, 238), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }); managerEscalationOwner = new ComboBox { Location = new Point(16, 258), Size = new Size(310, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) }; managerEscalationOwner.DataSource = repository.GetBranchManagerResolutionOwners(currentBranchId); managerEscalationOwner.DisplayMember = "FullName"; managerEscalationOwner.ValueMember = "StaffUserId"; detail.Controls.Add(managerEscalationOwner);
            detail.Controls.Add(new Label { Text = "RESOLUTION / ASSIGNMENT NOTES", AutoSize = true, Location = new Point(16, 306), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });            managerEscalationNotes = new TextBox { Location = new Point(16, 326), Size = new Size(310, 66), Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle, MaxLength = 1000 }; SetPlaceholder(managerEscalationNotes, "Enter resolution or assignment notes..."); detail.Controls.Add(managerEscalationNotes);
            var assign = ActionButton("Add Update", false); assign.Location = new Point(16, 410); assign.Size = new Size(126, 36); assign.Click += delegate { SaveManagerEscalationAssignment(); }; var resolve = ActionButton("Resolve Case", true); resolve.Location = new Point(158, 410); resolve.Size = new Size(136, 36); resolve.Click += delegate { ResolveManagerEscalation(); }; detail.Controls.Add(assign); detail.Controls.Add(resolve); detail.Resize += delegate { var width = Math.Max(120, detail.ClientSize.Width - 32); managerEscalationSubject.Width = width; managerEscalationClient.Width = width; managerEscalationMessage.Width = width; managerEscalationOwner.Width = width; managerEscalationNotes.Width = width; };
            body.Controls.Add(detail, 1, 0); layout.Controls.Add(body, 0, 1); contentPanel.Controls.Add(layout); detail.Resize += delegate { if (managerEscalationActivity != null && !managerEscalationActivity.IsDisposed) managerEscalationActivity.Width = Math.Max(120, detail.ClientSize.Width - 32); }; SetManagerEscalationTab("Open"); RefreshManagerEscalationGrid();
        }

        private void RefreshManagerEscalationGrid()
        {
            if (managerEscalationGrid == null || managerEscalationGrid.IsDisposed) return;
            var cases = repository.GetBranchManagerFeedback(currentBranchId, managerEscalationSearch == null ? string.Empty : managerEscalationSearch.Text.Trim()); var filtered = cases.Clone();
            foreach (DataRow row in cases.Rows) { var resolved = Convert.ToString(row["ResolutionStatus"]) == "Resolved"; if (managerEscalationTab == "Open" && resolved || managerEscalationTab == "Resolved" && !resolved) continue; filtered.ImportRow(row); }
            managerEscalationGrid.DataSource = filtered;
            if (filtered.Rows.Count > 0 && managerEscalationGrid.Rows.Count > 0) SelectManagerEscalation(managerEscalationGrid.Rows[0].DataBoundItem as DataRowView); else ClearManagerEscalationSelection();
        }

        private void ManagerEscalationTab_Click(object sender, EventArgs e)
        {
            var tab = sender as Button; if (tab == null || tab.IsDisposed) return; SetManagerEscalationTab(Convert.ToString(tab.Tag)); RefreshManagerEscalationGrid();
        }

        private void SetManagerEscalationTab(string selected)
        {
            managerEscalationTab = selected; if (managerEscalationTabs == null) return;
            foreach (var tab in managerEscalationTabs) { if (tab == null || tab.IsDisposed) continue; var active = Convert.ToString(tab.Tag) == selected; tab.ForeColor = active ? Navy : Muted; tab.Font = new Font("Segoe UI", 8.5F, active ? FontStyle.Bold : FontStyle.Regular); }
        }

        private void ManagerEscalationGrid_SelectionChanged(object sender, EventArgs e)
        {
            var current = sender as DataGridView; if (current == null || current.IsDisposed || current.SelectedRows.Count == 0 || current.SelectedRows[0].IsNewRow || current.SelectedRows[0].DataBoundItem == null) return; SelectManagerEscalation(current.SelectedRows[0].DataBoundItem as DataRowView);
        }

        private void ManagerEscalationGrid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.RowIndex >= current.Rows.Count || current.Rows[e.RowIndex].IsNewRow || current.Rows[e.RowIndex].DataBoundItem == null) return;
            SelectManagerEscalation(current.Rows[e.RowIndex].DataBoundItem as DataRowView);
        }

        private void SelectManagerEscalation(DataRowView view)
        {
            if (view == null || managerEscalationOwner == null || managerEscalationOwner.IsDisposed) return;
            selectedManagerEscalationId = Convert.ToInt32(view["FeedbackId"]);
            selectedManagerEscalationOrderId = view.Row.IsNull("PrintOrderId") ? 0 : Convert.ToInt32(view["PrintOrderId"]);
            selectedManagerEscalationEmail = view.Row.IsNull("ClientEmail") ? string.Empty : Convert.ToString(view["ClientEmail"]);
            managerEscalationSubject.Text = Convert.ToString(view["Subject"]);
            managerEscalationClient.Text = Convert.ToString(view["TicketNumber"]) + " · " + Convert.ToString(view["ClientName"]) + " · " + Convert.ToString(view["ResolutionStatus"]) + " · " + (string.IsNullOrWhiteSpace(selectedManagerEscalationEmail) ? "No email address" : selectedManagerEscalationEmail);
            managerEscalationMessage.Text = Convert.ToString(view["Message"]);
            managerEscalationActivity.Text = "Opened " + Convert.ToDateTime(view["CreatedAt"]).ToString("MMM d, yyyy") + (string.IsNullOrWhiteSpace(Convert.ToString(view["ResolutionOwner"])) ? " · Unassigned" : " · Owner: " + Convert.ToString(view["ResolutionOwner"])) + (string.IsNullOrWhiteSpace(Convert.ToString(view["ResolutionNotes"])) ? string.Empty : "\r\n" + Convert.ToString(view["ResolutionNotes"]).Replace(Environment.NewLine, " "));
            if (view.Row["ResolutionOwnerStaffUserId"] != DBNull.Value) managerEscalationOwner.SelectedValue = Convert.ToInt32(view["ResolutionOwnerStaffUserId"]);
            else if (managerEscalationOwner.Items.Count > 0) managerEscalationOwner.SelectedIndex = 0;
            managerEscalationNotes.Clear();
        }

        private void ClearManagerEscalationSelection()
        {
            selectedManagerEscalationId = 0; selectedManagerEscalationOrderId = 0; selectedManagerEscalationEmail = string.Empty;
            if (managerEscalationSubject == null || managerEscalationSubject.IsDisposed) return;
            managerEscalationSubject.Text = "Select a case to review"; managerEscalationClient.Text = string.Empty; managerEscalationMessage.Text = "No cases match this filter."; managerEscalationActivity.Text = "No activity recorded."; managerEscalationNotes.Clear();
        }

        private void SaveManagerEscalationAssignment()
        {
            if (selectedManagerEscalationId <= 0 || managerEscalationOwner == null || managerEscalationOwner.SelectedValue == null || managerEscalationOwner.SelectedValue is DataRowView) { MessageBox.Show(this, "Select a complaint and active resolution owner.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (managerEscalationNotes == null || string.IsNullOrWhiteSpace(managerEscalationNotes.Text)) { MessageBox.Show(this, "Enter assignment notes before saving the owner.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Assign this escalation to the selected owner?", "Confirm complaint assignment", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { repository.AssignBranchManagerFeedback(currentBranchId, selectedManagerEscalationId, Convert.ToInt32(managerEscalationOwner.SelectedValue), managerEscalationNotes.Text); RefreshManagerEscalationGrid(); }
            catch (Exception ex) { MessageBox.Show(this, "The escalation could not be assigned. " + ex.Message, "Assignment error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ResolveManagerEscalation()
        {
            if (selectedManagerEscalationId <= 0 || managerEscalationOwner == null || managerEscalationOwner.SelectedValue == null || managerEscalationOwner.SelectedValue is DataRowView) { MessageBox.Show(this, "Select a complaint and active resolution owner.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            ShowManagerResolveFeedbackDialog();
        }

        private void ShowManagerResolveFeedbackDialog()
        {
            if (selectedManagerEscalationId <= 0 || selectedManagerEscalationOrderId <= 0 || string.IsNullOrWhiteSpace(selectedManagerEscalationEmail)) { MessageBox.Show(this, "This case needs a linked ticket and customer email address before email notification can be sent.", "Email required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            using (var dialog = new Form { Text = "Resolve Feedback Case", ClientSize = new Size(700, 560), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Size = new Size(640, 500), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle }; Action center = delegate { card.Location = new Point((dialog.ClientSize.Width - card.Width) / 2, (dialog.ClientSize.Height - card.Height) / 2); }; dialog.Resize += delegate { center(); }; center();
                var header = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Blue }; header.Controls.Add(new Label { Text = "BRANCH MANAGEMENT  /  RESOLVE FEEDBACK CASE", AutoSize = true, Location = new Point(22, 9), ForeColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }); header.Controls.Add(new Label { Text = "Resolve Feedback Case", AutoSize = true, Location = new Point(22, 29), ForeColor = Color.White, Font = new Font("Segoe UI", 15F, FontStyle.Bold) }); var close = new Button { Text = "×", Dock = DockStyle.Right, Width = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Blue, Font = new Font("Segoe UI", 15F), DialogResult = DialogResult.Cancel }; close.FlatAppearance.BorderSize = 0; header.Controls.Add(close); card.Controls.Add(header);
                AddManagerFieldLabel(card, "RESOLUTION TYPE *", 24, 88); var type = new ComboBox { Location = new Point(24, 109), Size = new Size(280, 36), DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 80, Font = new Font("Segoe UI", 9F) }; type.Items.AddRange(new object[] { "Issue resolved", "Replacement arranged", "Reprint completed", "Refund referred", "Other" }); type.Text = "Issue resolved"; card.Controls.Add(type);
                AddManagerFieldLabel(card, "CUSTOMER NOTIFIED VIA", 328, 88); var channel = new TextBox { Location = new Point(328, 109), Size = new Size(288, 36), ReadOnly = true, Text = "Email", Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, BackColor = Canvas }; card.Controls.Add(channel);
                AddManagerFieldLabel(card, "CUSTOMER EMAIL", 24, 156); var email = new TextBox { Location = new Point(24, 177), Size = new Size(592, 36), ReadOnly = true, Text = selectedManagerEscalationEmail, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, BackColor = Canvas }; card.Controls.Add(email);
                AddManagerFieldLabel(card, "RESOLUTION SUMMARY *", 24, 226); var summary = new TextBox { Location = new Point(24, 247), Size = new Size(592, 116), Multiline = true, MaxLength = 700, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(summary, "Enter resolution or assignment notes..."); card.Controls.Add(summary);
                card.Controls.Add(new Label { Text = "Resolving this case does not approve any linked refund request.", Location = new Point(24, 378), Size = new Size(592, 36), BackColor = Color.FromArgb(254, 243, 199), ForeColor = Color.FromArgb(180, 83, 9), Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 10, 0) });
                var resolve = ActionButton("Resolve Case", true); resolve.Location = new Point(486, 438); resolve.Size = new Size(130, 36); resolve.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(type.Text) || string.IsNullOrWhiteSpace(summary.Text)) { MessageBox.Show(dialog, "Choose a resolution type and enter a summary.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (MessageBox.Show(dialog, "Resolve this feedback case and send the customer an email?", "Confirm case resolution", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        var notes = type.Text.Trim() + ": " + summary.Text.Trim();
                        var feedbackId = selectedManagerEscalationId; var orderId = selectedManagerEscalationOrderId; var recipientEmail = selectedManagerEscalationEmail; var ownerId = Convert.ToInt32(managerEscalationOwner.SelectedValue); var emailMessage = summary.Text.Trim();
                        repository.ResolveBranchManagerFeedback(currentBranchId, feedbackId, ownerId, notes, username);
                        dialog.DialogResult = DialogResult.OK; dialog.Close(); RefreshManagerEscalationGrid(); RefreshManagerOverview();
                        try
                        {
                            var result = new EmailNotificationService(repository).SendCustomerEmail(orderId, recipientEmail, "Update on your PrintCraft feedback case", emailMessage, username, currentStaffUserId, true);
                            if (!result.Delivered) MessageBox.Show(this, "The case was resolved. The email was recorded as " + result.DeliveryStatus + " because SMTP delivery is not configured or available.", "Email status", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        catch (Exception ex) { MessageBox.Show(this, "The case was resolved, but the customer email could not be completed. " + ex.Message, "Email error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, "The case update or customer email could not be completed. " + ex.Message, "Resolution error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(374, 438); cancel.Size = new Size(100, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(resolve); card.Controls.Add(cancel); dialog.Controls.Add(card); dialog.AcceptButton = resolve; dialog.CancelButton = cancel; dialog.ShowDialog(this);
            }
        }

        private void ShowManagerAnalytics()
        {
            ClearPage("Branch Sales Analytics");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ManagerHeading("Branch Sales Analytics", "Revenue trend, product mix, and staff throughput for " + currentBranchName + "."), 0, 0);
            var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var index = 0; index < 3; index++) charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
            charts.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            charts.Controls.Add(ManagerChartCard("BRANCH REVENUE TREND", repository.GetBranchSalesTrend(currentBranchId), "Period", "Revenue", true), 0, 0);
            charts.Controls.Add(ManagerChartCard("PRODUCT MIX", repository.GetBranchProductMix(currentBranchId), "ProductCategory", "Orders", false), 1, 0);
            charts.Controls.Add(ManagerChartCard("STAFF THROUGHPUT", repository.GetBranchStaffThroughput(currentBranchId), "Username", "Orders", false), 2, 0);
            layout.Controls.Add(charts, 0, 1);
            contentPanel.Controls.Add(layout);
        }

        private Control ManagerChartCard(string title, DataTable data, string labelColumn, string valueColumn, bool lineChart)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12) };
            card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 34, ForeColor = Navy, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            var chart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            chart.Paint += delegate(object sender, PaintEventArgs e)
            {
                var area = sender as Panel;
                if (area == null || area.IsDisposed) return;
                var left = 34; var right = Math.Max(left + 1, area.ClientSize.Width - 12); var top = 14; var bottom = Math.Max(top + 1, area.ClientSize.Height - 44);
                var values = new decimal[data == null ? 0 : data.Rows.Count];
                var maximum = 0m;
                for (var i = 0; i < values.Length; i++)
                {
                    values[i] = data.Rows[i].IsNull(valueColumn) ? 0m : Convert.ToDecimal(data.Rows[i][valueColumn]);
                    if (values[i] > maximum) maximum = values[i];
                }
                if (maximum <= 0m) maximum = 1m;
                using (var axis = new Pen(Border))
                using (var gridPen = new Pen(Color.FromArgb(241, 245, 249)))
                using (var valueFont = new Font("Segoe UI", 7F))
                using (var labelFont = new Font("Segoe UI", 7F))
                using (var barBrush = new SolidBrush(lineChart ? Blue : Orange))
                using (var linePen = new Pen(Blue, 2.5F))
                using (var textBrush = new SolidBrush(Muted))
                {
                    for (var grid = 0; grid < 4; grid++)
                    {
                        var y = top + (bottom - top) * grid / 3;
                        e.Graphics.DrawLine(gridPen, left, y, right, y);
                    }
                    e.Graphics.DrawLine(axis, left, bottom, right, bottom);
                    var count = values.Length;
                    if (count == 0)
                    {
                        TextRenderer.DrawText(e.Graphics, "No branch data available", Font, new Rectangle(left, top + 20, right - left, 36), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        return;
                    }
                    PointF previous = PointF.Empty;
                    for (var i = 0; i < count; i++)
                    {
                        var x = count == 1 ? (left + right) / 2f : left + (right - left) * i / (float)(count - 1);
                        var y = bottom - (float)(values[i] / maximum) * (bottom - top - 8);
                        var label = Convert.ToString(data.Rows[i][labelColumn]);
                        if (lineChart)
                        {
                            var point = new PointF(x, y);
                            if (i > 0) e.Graphics.DrawLine(linePen, previous, point);
                            e.Graphics.FillEllipse(barBrush, x - 4, y - 4, 8, 8);
                            previous = point;
                        }
                        else
                        {
                            var slot = (right - left) / (float)count;
                            var barWidth = Math.Max(5, slot * .56f);
                            e.Graphics.FillRectangle(barBrush, x - barWidth / 2, y, barWidth, bottom - y);
                        }
                        var labelBounds = new Rectangle((int)(x - 43), bottom + 5, 86, 34);
                        TextRenderer.DrawText(e.Graphics, label, labelFont, labelBounds, Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.WordBreak);
                        var number = lineChart ? Php(values[i]) : values[i].ToString("N0");
                        TextRenderer.DrawText(e.Graphics, number, valueFont, new Rectangle((int)x - 42, Math.Max(top, (int)y - 19), 84, 18), Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
                    }
                }
            };
            card.Controls.Add(chart);
            return card;
        }

        private void ShowManagerReports()
        {
            ClearPage("Branch Reports");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ManagerHeading("Branch Reports", "Review performance and print an official branch-scoped report."), 0, 0);
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12F));
            managerReportType = new ComboBox { Dock = DockStyle.Fill, Height = 34, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10F), Margin = new Padding(0, 14, 8, 14) }; managerReportType.Items.AddRange(new object[] { "Branch Sales & Collections Report", "Staff Productivity & Turnaround Report", "Material Stock & Usage Report", "Machine Downtime & Maintenance Report", "Voids, Refunds & Escalations Audit" }); managerReportType.SelectedIndex = 0;
            managerReportDateRange = new ComboBox { Dock = DockStyle.Fill, Height = 34, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10F), Margin = new Padding(0, 14, 8, 14) }; managerReportDateRange.Items.AddRange(new object[] { "This week", "Last week", "This month", "Last month", "This quarter" }); managerReportDateRange.SelectedIndex = 0;
            managerReportCompare = new ComboBox { Dock = DockStyle.Fill, Height = 34, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10F), Margin = new Padding(0, 14, 8, 14) }; managerReportCompare.Items.AddRange(new object[] { "Previous period", "No comparison", "Same period last year" }); managerReportCompare.SelectedIndex = 0;
            var apply = ActionButton("Apply Filters", false); apply.Dock = DockStyle.Fill; apply.Height = 34; apply.Margin = new Padding(0, 14, 0, 14); apply.Click += delegate { ApplyManagerReportFilters(); }; filters.Controls.Add(managerReportType, 0, 0); filters.Controls.Add(managerReportDateRange, 1, 0); filters.Controls.Add(managerReportCompare, 2, 0); filters.Controls.Add(apply, 3, 0); layout.Controls.Add(filters, 0, 1);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty }; body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var report = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(16), Margin = new Padding(0, 0, 10, 0) }; var reportLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; reportLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F)); reportLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); reportLayout.Controls.Add(new Label { Text = "Weekly branch performance", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false }, 0, 0); var reportTabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(12, 4), Margin = Padding.Empty }; var weeklyTab = new TabPage("Weekly metrics") { BackColor = Color.White, Padding = new Padding(0, 4, 0, 0) }; var detailsTab = new TabPage("Report details") { BackColor = Color.White, Padding = new Padding(0, 4, 0, 0) }; managerWeeklyPerformanceGrid = ManagerGrid(); managerWeeklyPerformanceGrid.AutoGenerateColumns = false; managerWeeklyPerformanceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Metric", DataPropertyName = "Metric", HeaderText = "METRIC", FillWeight = 130, MinimumWidth = 140 }); managerWeeklyPerformanceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ThisWeek", DataPropertyName = "ThisWeek", HeaderText = "THIS WEEK", FillWeight = 88, MinimumWidth = 92 }); managerWeeklyPerformanceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "LastWeek", DataPropertyName = "LastWeek", HeaderText = "LAST WEEK", FillWeight = 88, MinimumWidth = 92 }); managerWeeklyPerformanceGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Change", DataPropertyName = "Change", HeaderText = "CHANGE", FillWeight = 86, MinimumWidth = 90 }); managerWeeklyPerformanceGrid.CellFormatting += ManagerWeeklyPerformanceGrid_CellFormatting; ConfigureManagerReportHeaders(managerWeeklyPerformanceGrid); weeklyTab.Controls.Add(managerWeeklyPerformanceGrid); managerReportGrid = ManagerGrid(); managerReportGrid.AutoGenerateColumns = true; managerReportGrid.CellFormatting += ManagerReportDetailGrid_CellFormatting; ConfigureManagerReportHeaders(managerReportGrid); detailsTab.Controls.Add(managerReportGrid); reportTabs.TabPages.Add(weeklyTab); reportTabs.TabPages.Add(detailsTab); reportLayout.Controls.Add(reportTabs, 0, 1); report.Controls.Add(reportLayout); body.Controls.Add(report, 0, 0);
            var previewCard = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(16), Margin = Padding.Empty }; var previewLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty }; previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F)); previewLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F)); previewLayout.Controls.Add(new Label { Text = "Official Report Preview", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false }, 0, 0); managerReportPreviewSummary = new Label { Text = string.Empty, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 9F), UseMnemonic = false, Padding = new Padding(0, 8, 0, 0) }; previewLayout.Controls.Add(managerReportPreviewSummary, 0, 1); var print = ActionButton("Print Preview", true); print.Dock = DockStyle.Fill; print.Margin = new Padding(0, 4, 0, 0); print.Click += delegate { PreviewManagerReport(); }; previewLayout.Controls.Add(print, 0, 2); previewCard.Controls.Add(previewLayout);
            body.Controls.Add(previewCard, 1, 0); layout.Controls.Add(body, 0, 2); contentPanel.Controls.Add(layout); ApplyManagerReportFilters();
        }

        private DataTable ManagerReportRows()
        {
            var type = managerReportType == null ? "Branch Sales & Collections Report" : Convert.ToString(managerReportType.SelectedItem);
            DateTime from; DateTime to; GetManagerReportPeriod(out from, out to);
            return repository.GetBranchManagerReportRows(type, currentBranchId, from, to);
        }

        private void GetManagerReportPeriod(out DateTime from, out DateTime to)
        {
            var today = DateTime.Today; var range = managerReportDateRange == null || managerReportDateRange.SelectedItem == null ? "This week" : Convert.ToString(managerReportDateRange.SelectedItem);
            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            if (range == "Last week") { from = monday.AddDays(-7); to = monday; }
            else if (range == "This month") { from = new DateTime(today.Year, today.Month, 1); to = from.AddMonths(1); }
            else if (range == "Last month") { to = new DateTime(today.Year, today.Month, 1); from = to.AddMonths(-1); }
            else if (range == "This quarter") { var quarterMonth = ((today.Month - 1) / 3) * 3 + 1; from = new DateTime(today.Year, quarterMonth, 1); to = from.AddMonths(3); }
            else { from = monday; to = monday.AddDays(7); }
        }

        private void UpdateManagerReportPreviewSummary()
        {
            if (managerReportPreviewSummary == null || managerReportPreviewSummary.IsDisposed) return;
            DateTime from; DateTime to; GetManagerReportPeriod(out from, out to);
            managerReportPreviewSummary.Text = "Report\r\n" + Convert.ToString(managerReportType.SelectedItem) + "\r\n\r\nBranch\r\n" + currentBranchName + "\r\n\r\nPeriod\r\n" + from.ToString("MMM d, yyyy") + " – " + to.AddDays(-1).ToString("MMM d, yyyy") + "\r\n\r\nCompare with\r\n" + Convert.ToString(managerReportCompare.SelectedItem) + "\r\n\r\nSections\r\nWeekly metrics, report detail rows";
        }

        private DataTable ManagerWeeklyPerformanceRows()
        {
            DateTime from; DateTime to; GetManagerReportPeriod(out from, out to);
            var days = Math.Max(1, (to - from).Days);
            var rows = repository.GetBranchWeeklyPerformance(currentBranchId, from, to, from.AddDays(-days), from);
            rows.Columns.Add("Change", typeof(string));
            foreach (DataRow row in rows.Rows)
            {
                var current = Convert.ToDecimal(row["ThisWeek"]);
                var previous = Convert.ToDecimal(row["LastWeek"]);
                var difference = current - previous;
                var metric = Convert.ToString(row["Metric"]);
                var sign = difference > 0m ? "+" : difference < 0m ? "-" : string.Empty;
                var magnitude = Math.Abs(difference);
                if (metric == "Branch revenue" || metric == "Refunds issued") row["Change"] = sign + Php(magnitude);
                else if (metric == "On-time delivery") row["Change"] = sign + magnitude.ToString("N1") + " pp";
                else if (metric == "Average turnaround") row["Change"] = sign + magnitude.ToString("N1") + " hrs";
                else row["Change"] = sign + magnitude.ToString(metric == "Materials consumed" ? "N2" : "N0");
            }
            return rows;
        }

        private static void ConfigureManagerReportHeaders(DataGridView grid)
        {
            if (grid == null || grid.IsDisposed) return;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersVisible = true;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        }

        private static string ManagerReportHeaderText(string columnName)
        {
            if (columnName == "TicketNumber") return "TICKET #";
            if (columnName == "InvoiceNumber") return "INVOICE #";
            if (columnName == "ClientName") return "CLIENT NAME";
            if (columnName == "AmountPaid" || columnName == "Amount") return "AMOUNT (PHP)";
            if (columnName == "PaidAt") return "DATE";
            if (columnName == "InvoiceStatus") return "PAYMENT STATUS";
            if (columnName == "IssueReason") return "ISSUE / REASON";
            if (columnName == "ReferenceNumber") return "REF #";
            if (columnName == "TicketInvoice") return "TICKET / INVOICE";
            if (columnName == "DecisionStatus") return "DECISION STATUS";
            if (columnName == "BranchName") return "BRANCH";
            if (columnName == "Jobs") return "COMPLETED JOBS";
            if (columnName == "Revenue") return "GROSS REVENUE (PHP)";
            if (columnName == "MaterialCost") return "MATERIAL COST (PHP)";
            if (columnName == "GrossMargin") return "GROSS MARGIN (PHP)";
            if (columnName == "MarginPercent") return "MARGIN %";
            if (columnName == "UnitCost") return "UNIT COST (PHP)";
            if (columnName == "TotalStockValue") return "TOTAL STOCK VALUE (PHP)";
            if (columnName == "LifetimeSpend") return "LIFETIME SPEND (PHP)";
            if (columnName == "QuotedValue") return "QUOTED VALUE (PHP)";
            if (columnName == "OnTimePercent") return "ON-TIME %";
            return System.Text.RegularExpressions.Regex.Replace(columnName ?? string.Empty, "([a-z])([A-Z])", "$1 $2").ToUpperInvariant();
        }

        private void ApplyManagerReportFilters()
        {
            if (managerWeeklyPerformanceGrid == null || managerWeeklyPerformanceGrid.IsDisposed || managerReportGrid == null || managerReportGrid.IsDisposed) return;
            managerWeeklyPerformanceGrid.DataSource = ManagerWeeklyPerformanceRows();
            ConfigureManagerReportHeaders(managerWeeklyPerformanceGrid);
            _currentReportTable = ManagerReportRows();
            managerReportGrid.DataSource = _currentReportTable;
            foreach (DataGridViewColumn column in managerReportGrid.Columns)
            {
                column.HeaderText = ManagerReportHeaderText(column.DataPropertyName);
                column.MinimumWidth = column.DataPropertyName == "TicketNumber" ? 84 : column.DataPropertyName == "InvoiceNumber" ? 92 : column.DataPropertyName == "ClientName" ? 150 : column.DataPropertyName == "AmountPaid" ? 132 : column.DataPropertyName == "PaidAt" ? 90 : column.DataPropertyName == "InvoiceStatus" ? 140 : Math.Max(90, TextRenderer.MeasureText(column.HeaderText, managerReportGrid.ColumnHeadersDefaultCellStyle.Font).Width + 18);
                if (column.DataPropertyName == "PaidAt") column.DefaultCellStyle.Format = "MMM d, yyyy";
            }
            ConfigureManagerReportHeaders(managerReportGrid);
            UpdateManagerReportPreviewSummary();
        }

        private void ManagerWeeklyPerformanceGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || grid.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var row = grid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (row == null) return;
            var column = grid.Columns[e.ColumnIndex].Name;
            var metric = Convert.ToString(row["Metric"]);
            if (column == "ThisWeek" || column == "LastWeek")
            {
                var value = Convert.ToDecimal(e.Value);
                if (metric == "Branch revenue" || metric == "Refunds issued") e.Value = Php(value);
                else if (metric == "On-time delivery") e.Value = value.ToString("N1") + "%";
                else if (metric == "Average turnaround") e.Value = value.ToString("N1") + " hrs";
                else e.Value = value.ToString("N1");
                e.FormattingApplied = true;
            }
            else if (column == "Change")
            {
                var current = Convert.ToDecimal(row["ThisWeek"]);
                var previous = Convert.ToDecimal(row["LastWeek"]);
                var lowerIsBetter = metric == "Average turnaround" || metric == "Refunds issued" || metric == "Machine downtime" || metric == "Materials consumed";
                e.CellStyle.ForeColor = current == previous ? Muted : ((current > previous) != lowerIsBetter ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28));
                e.CellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
                e.FormattingApplied = true;
            }
        }

        private void ManagerReportDetailGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || grid.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null) return;
            var name = grid.Columns[e.ColumnIndex].DataPropertyName;
            if (IsCurrencyReportColumn(name) && e.Value != DBNull.Value)
            {
                e.Value = Php(Convert.ToDecimal(e.Value));
                e.FormattingApplied = true;
            }
        }

        private void RefreshManagerReportGrid()
        {
            ApplyManagerReportFilters();
        }

        private void PreviewManagerReport()
        {
            if (!ConfirmManagerReportScope()) return;
            DateTime reportFrom; DateTime reportTo; GetManagerReportPeriod(out reportFrom, out reportTo);
            if (_currentReportTable == null) throw new InvalidOperationException("Apply report filters before opening Print Preview.");
            var counts = repository.GetManagerOverviewCounts(currentBranchId);
            var summary = counts.Rows.Count == 0 ? string.Empty : "Branch Revenue: " + Php(Convert.ToDecimal(counts.Rows[0]["BranchRevenue"])) + "   On-Time Rate: " + Convert.ToDecimal(counts.Rows[0]["OnTimeRate"]).ToString("N1") + "%   Active Staff: " + Convert.ToString(counts.Rows[0]["ActiveStaff"]) + "   Low Stock Alerts: " + Convert.ToString(counts.Rows[0]["LowStockAlerts"]) + "   Pending Overrides: " + Convert.ToString(counts.Rows[0]["PendingOverrides"]) + "   Open Complaints: " + Convert.ToString(counts.Rows[0]["OpenComplaints"]);
            var reportType = Convert.ToString(managerReportType.SelectedItem);
            var reference = "PC-BR-" + currentBranchId.ToString("D3") + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            repository.LogReportPrinted(username, roleName, currentStaffUserId, currentBranchId, reference, reportType);
            ShowReportPrintPreview(_currentReportTable, reportType, "Main Branch", reportFrom, reportTo, Convert.ToString(managerReportCompare.SelectedItem), reference, summary);
        }

        private bool ConfirmManagerReportScope()
        {
            DateTime from; DateTime to; GetManagerReportPeriod(out from, out to);
            using (var dialog = new Form { Text = "Print Branch Report", ClientSize = new Size(620, 480), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Size = new Size(560, 420), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle }; Action center = delegate { card.Location = new Point((dialog.ClientSize.Width - card.Width) / 2, (dialog.ClientSize.Height - card.Height) / 2); }; dialog.Resize += delegate { center(); }; center();
                var header = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Blue }; header.Controls.Add(new Label { Text = "BRANCH MANAGEMENT  /  PRINT REPORT", AutoSize = true, Location = new Point(22, 9), ForeColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }); header.Controls.Add(new Label { Text = "Confirm report scope", AutoSize = true, Location = new Point(22, 29), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold) }); var close = new Button { Text = "×", Dock = DockStyle.Right, Width = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Blue, Font = new Font("Segoe UI", 15F), DialogResult = DialogResult.Cancel }; close.FlatAppearance.BorderSize = 0; header.Controls.Add(close); card.Controls.Add(header);
                card.Controls.Add(new Label { Text = "REPORT\r\n" + Convert.ToString(managerReportType.SelectedItem) + "\r\n\r\nBRANCH\r\n" + currentBranchName + "\r\n\r\nPERIOD\r\n" + from.ToString("MMM d, yyyy") + " – " + to.AddDays(-1).ToString("MMM d, yyyy") + "\r\n\r\nSECTIONS\r\nExecutive summary, selected metrics, detail rows", Location = new Point(24, 88), Size = new Size(512, 220), BackColor = Color.FromArgb(248, 250, 252), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 9F), Padding = new Padding(14) });
                var print = ActionButton("Continue to Print Preview", true); print.Location = new Point(344, 350); print.Size = new Size(192, 36); print.Click += delegate { if (MessageBox.Show(dialog, "Open the Print Preview for " + currentBranchName + "?", "Confirm print preview", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; dialog.DialogResult = DialogResult.OK; dialog.Close(); };
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(232, 350); cancel.Size = new Size(100, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(print); card.Controls.Add(cancel); dialog.Controls.Add(card); dialog.AcceptButton = print; dialog.CancelButton = cancel; return dialog.ShowDialog(this) == DialogResult.OK;
            }
        }

        private void RefreshManagerStockGrid()
        {
            if (managerStockGrid == null || managerStockGrid.IsDisposed) return;
            var stock = repository.GetBranchManagerStockLevels(currentBranchId);
            if (managerMaterialCategory != null && !managerMaterialCategory.IsDisposed)
            {
                loadingManagerStockSelection = true;
                var previous = managerMaterialCategory.SelectedItem == null ? "All categories" : Convert.ToString(managerMaterialCategory.SelectedItem);
                var categories = new List<string>();
                foreach (DataRow row in stock.Rows)
                {
                    var value = Convert.ToString(row["Category"]);
                    if (!string.IsNullOrWhiteSpace(value) && !categories.Exists(item => string.Equals(item, value, StringComparison.OrdinalIgnoreCase))) categories.Add(value);
                }
                categories.Sort(StringComparer.OrdinalIgnoreCase);
                managerMaterialCategory.BeginUpdate(); managerMaterialCategory.Items.Clear(); managerMaterialCategory.Items.Add("All categories");
                foreach (var category in categories) managerMaterialCategory.Items.Add(category);
                managerMaterialCategory.SelectedItem = managerMaterialCategory.Items.Contains(previous) ? previous : "All categories"; managerMaterialCategory.EndUpdate();
                loadingManagerStockSelection = false;
            }
            if (managerStockHistoryGrid != null && !managerStockHistoryGrid.IsDisposed) managerStockHistoryGrid.DataSource = repository.GetBranchManagerStockAdjustmentHistory(currentBranchId);
            if (managerStockTab == "Adjustment history")
            {
                managerStockGrid.Visible = false; if (managerStockHistoryGrid != null && !managerStockHistoryGrid.IsDisposed) managerStockHistoryGrid.Visible = true;
                return;
            }
            managerStockGrid.Visible = true; if (managerStockHistoryGrid != null && !managerStockHistoryGrid.IsDisposed) managerStockHistoryGrid.Visible = false;
            var filtered = stock.Clone();
            var search = managerMaterialSearch == null ? string.Empty : managerMaterialSearch.Text.Trim();
            var categoryFilter = managerMaterialCategory == null || managerMaterialCategory.SelectedItem == null ? "All categories" : Convert.ToString(managerMaterialCategory.SelectedItem);
            foreach (DataRow row in stock.Rows)
            {
                var status = Convert.ToString(row["StockStatus"]);
                if (managerStockTab == "Low stock" && status == "In Stock") continue;
                if (categoryFilter != "All categories" && !string.Equals(Convert.ToString(row["Category"]), categoryFilter, StringComparison.OrdinalIgnoreCase)) continue;
                if (search.Length > 0 && Convert.ToString(row["MaterialName"]).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 && Convert.ToString(row["MaterialCode"]).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                filtered.ImportRow(row);
            }
            managerStockGrid.DataSource = filtered;
            if (filtered.Rows.Count > 0 && managerStockGrid.Rows.Count > 0) SelectManagerMaterial(managerStockGrid.Rows[0].DataBoundItem as DataRowView);
            else ClearManagerMaterialSelection();
        }

        private void ManagerMaterialTab_Click(object sender, EventArgs e)
        {
            var tab = sender as Button; if (tab == null || tab.IsDisposed) return;
            managerStockTab = Convert.ToString(tab.Tag);
            foreach (Control control in tab.Parent.Controls)
            {
                var item = control as Button; if (item == null) continue;
                var active = Convert.ToString(item.Tag) == managerStockTab;
                item.ForeColor = active ? Navy : Muted; item.Font = new Font("Segoe UI", 8F, active ? FontStyle.Bold : FontStyle.Regular);
            }
            RefreshManagerStockGrid();
        }

        private void ManagerStockGrid_SelectionChanged(object sender, EventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || grid.IsDisposed || grid.SelectedRows.Count == 0 || grid.SelectedRows[0].IsNewRow || grid.SelectedRows[0].DataBoundItem == null) return;
            SelectManagerMaterial(grid.SelectedRows[0].DataBoundItem as DataRowView);
        }

        private void SelectManagerMaterial(DataRowView material)
        {
            if (material == null || managerSelectedMaterialName == null || managerSelectedMaterialName.IsDisposed) return;
            managerSelectedMaterialName.Text = Convert.ToString(material["MaterialName"]);
            var status = Convert.ToString(material["StockStatus"]);
            managerSelectedMaterialStatus.Text = status;
            managerSelectedMaterialStatus.SetColors(status == "Critical" ? Color.FromArgb(254, 226, 226) : status == "Low Stock" ? Color.FromArgb(254, 243, 199) : Color.FromArgb(220, 252, 231), status == "Critical" ? Color.FromArgb(185, 28, 28) : status == "Low Stock" ? Color.FromArgb(180, 83, 9) : Color.FromArgb(21, 128, 61));
            managerSelectedMaterialStatus.Width = Math.Max(44, TextRenderer.MeasureText(status, managerSelectedMaterialStatus.Font).Width + 16);
            managerAdjustmentUnit.Text = Convert.ToString(material["Unit"]);
            if (managerStockAlert != null && !managerStockAlert.IsDisposed) managerStockAlert.Text = status == "In Stock" ? "Stock is above its reorder level." : status + " · On hand: " + Convert.ToDecimal(material["CurrentStock"]).ToString("N2") + " " + Convert.ToString(material["Unit"]) + " · Reorder at " + Convert.ToDecimal(material["ReorderLevel"]).ToString("N2");
        }

        private void ClearManagerMaterialSelection()
        {
            if (managerSelectedMaterialName == null || managerSelectedMaterialName.IsDisposed) return;
            managerSelectedMaterialName.Text = "Select a material"; managerSelectedMaterialStatus.Text = "—"; managerSelectedMaterialStatus.SetColors(Color.FromArgb(241, 245, 249), Muted); managerAdjustmentUnit.Text = "—"; managerStockAlert.Text = "Choose an inventory item to view its reorder status.";
        }

        private void SaveManagerStockAdjustment()
        {
            if (managerStockGrid == null || managerStockGrid.IsDisposed || managerStockGrid.CurrentRow == null || managerStockGrid.CurrentRow.IsNewRow || !(managerStockGrid.CurrentRow.DataBoundItem is DataRowView material)) { MessageBox.Show(this, "Select a branch material before saving an adjustment.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (managerStockMovement == null || managerStockMovement.SelectedItem == null || managerAdjustmentQuantity == null || managerAdjustmentQuantity.Value <= 0m || managerMaterialReason == null || string.IsNullOrWhiteSpace(managerMaterialReason.Text)) { MessageBox.Show(this, "Choose a movement, enter a quantity, and provide a reason.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var movement = Convert.ToString(managerStockMovement.SelectedItem); var quantity = managerAdjustmentQuantity.Value;
            var current = Convert.ToDecimal(material["CurrentStock"]); if (movement == "Waste / Spoilage" && quantity > current) { MessageBox.Show(this, "Waste quantity cannot exceed the current on-hand stock.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, movement + " · " + quantity.ToString("N2") + " " + Convert.ToString(material["Unit"]) + " of " + Convert.ToString(material["MaterialName"]) + "?", "Confirm stock adjustment", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { repository.AdjustBranchManagerStock(currentBranchId, Convert.ToInt32(material["MaterialId"]), movement, quantity, managerMaterialReference == null ? string.Empty : managerMaterialReference.Text, managerMaterialReason.Text, username); managerMaterialReason.Clear(); managerMaterialReference.Clear(); RefreshManagerStockGrid(); RefreshManagerOverview(); }
            catch (Exception ex) { MessageBox.Show(this, "The stock adjustment could not be saved. " + ex.Message, "Adjustment error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OpenManagerAddMaterialDialog()
        {
            using (var dialog = new Form { Text = "Add Material", ClientSize = new Size(820, 620), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Size = new Size(760, 560), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                Action centerCard = delegate { card.Location = new Point((dialog.ClientSize.Width - card.Width) / 2, (dialog.ClientSize.Height - card.Height) / 2); }; dialog.Resize += delegate { centerCard(); }; centerCard();
                var header = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Blue };
                header.Controls.Add(new Label { Text = "BRANCH MANAGEMENT  /  ADD MATERIAL", AutoSize = true, Location = new Point(24, 9), ForeColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                header.Controls.Add(new Label { Text = "Add Material", AutoSize = true, Location = new Point(24, 29), ForeColor = Color.White, Font = new Font("Segoe UI", 15F, FontStyle.Bold) });
                var close = new Button { Text = "×", Dock = DockStyle.Right, Width = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Blue, Font = new Font("Segoe UI", 15F), DialogResult = DialogResult.Cancel }; close.FlatAppearance.BorderSize = 0; header.Controls.Add(close); card.Controls.Add(header);
                card.Controls.Add(new Label { Text = "MATERIAL DETAILS", AutoSize = true, Location = new Point(26, 86), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                card.Controls.Add(new Label { Text = "STOCK & REORDER SETTINGS", AutoSize = true, Location = new Point(390, 86), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                AddManagerFieldLabel(card, "MATERIAL NAME *", 26, 112); var name = new TextBox { Location = new Point(26, 133), Size = new Size(330, 36), Multiline = true, MaxLength = 120, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(name, "e.g. A4 Bond Paper 80gsm"); card.Controls.Add(name);
                AddManagerFieldLabel(card, "SKU / MATERIAL CODE *", 26, 180); var code = new TextBox { Location = new Point(26, 201), Size = new Size(330, 36), Multiline = true, MaxLength = 50, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(code, "e.g. MAT-BOND80"); card.Controls.Add(code);
                AddManagerFieldLabel(card, "CATEGORY *", 26, 248); var category = new ComboBox { Location = new Point(26, 269), Size = new Size(330, 36), DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 80, Font = new Font("Segoe UI", 9F) }; category.Items.AddRange(new object[] { "Paper", "Ink", "Substrate", "Vinyl", "Fabric", "Transfer", "Other" }); category.Text = "Substrate"; card.Controls.Add(category);
                AddManagerFieldLabel(card, "UNIT OF MEASURE *", 26, 316); var unit = new ComboBox { Location = new Point(26, 337), Size = new Size(330, 36), DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 20, Font = new Font("Segoe UI", 9F) }; unit.Items.AddRange(new object[] { "Sheet", "Roll", "Liter", "Bottle", "Piece", "SqFt", "Meter" }); unit.Text = "Roll"; card.Controls.Add(unit);
                AddManagerFieldLabel(card, "OPENING QUANTITY *", 390, 112); var opening = new NumericUpDown { Location = new Point(390, 133), Size = new Size(330, 36), DecimalPlaces = 2, Minimum = 0m, Maximum = 100000000m, Font = new Font("Segoe UI", 9F) }; card.Controls.Add(opening);
                AddManagerFieldLabel(card, "REORDER LEVEL *", 390, 180); var reorder = new NumericUpDown { Location = new Point(390, 201), Size = new Size(330, 36), DecimalPlaces = 2, Minimum = 0m, Maximum = 100000000m, Font = new Font("Segoe UI", 9F) }; card.Controls.Add(reorder);
                AddManagerFieldLabel(card, "UNIT COST (PHP)", 390, 248); var cost = new NumericUpDown { Location = new Point(390, 269), Size = new Size(330, 36), DecimalPlaces = 2, Minimum = 0m, Maximum = 100000000m, Font = new Font("Segoe UI", 9F) }; card.Controls.Add(cost);
                AddManagerFieldLabel(card, "SUPPLIER", 390, 316); var supplier = new ComboBox { Location = new Point(390, 337), Size = new Size(330, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; var suppliers = repository.GetBranchManagerSuppliers(); supplier.DataSource = suppliers; supplier.DisplayMember = "SupplierName"; supplier.ValueMember = "SupplierId"; supplier.SelectedIndex = -1; card.Controls.Add(supplier);
                card.Controls.Add(new Label { Text = "This material will be assigned only to " + currentBranchName + ". Stock movements are recorded in the branch audit history.", Location = new Point(26, 390), Size = new Size(694, 42), BackColor = Color.FromArgb(219, 234, 254), ForeColor = Navy, Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 10, 0) });
                var save = ActionButton("Add Material", true); save.Location = new Point(584, 494); save.Size = new Size(136, 36);
                save.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(code.Text) || string.IsNullOrWhiteSpace(category.Text) || string.IsNullOrWhiteSpace(unit.Text)) { MessageBox.Show(dialog, "Complete all required material fields.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (MessageBox.Show(dialog, "Add " + name.Text.Trim() + " to " + currentBranchName + " with " + opening.Value.ToString("N2") + " opening units?", "Confirm material", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        int? supplierId = supplier.SelectedValue == null || supplier.SelectedValue is DataRowView ? (int?)null : Convert.ToInt32(supplier.SelectedValue);
                        repository.AddBranchManagerMaterial(currentBranchId, code.Text.Trim(), name.Text.Trim(), category.Text.Trim(), unit.Text.Trim(), opening.Value, reorder.Value, cost.Value, supplierId, username);
                        dialog.DialogResult = DialogResult.OK; dialog.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, "The material could not be added. " + ex.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(472, 494); cancel.Size = new Size(100, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(save); card.Controls.Add(cancel); dialog.Controls.Add(card); dialog.AcceptButton = save; dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK) { RefreshManagerStockGrid(); RefreshManagerOverview(); }
            }
        }

        private void RequestManagerRestock()
        {
            if (managerStockGrid == null || managerStockGrid.IsDisposed || managerStockGrid.CurrentRow == null || managerStockGrid.CurrentRow.IsNewRow)
            {
                MessageBox.Show(this, "Select a branch material before requesting restock.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var view = managerStockGrid.CurrentRow.DataBoundItem as DataRowView;
            if (view == null) return;
            var dialog = new Form { Text = "Request Material Restock", ClientSize = new Size(520, 330), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F) };
            var heading = new Panel { Location = new Point(24, 18), Size = new Size(470, 70), BackColor = Canvas };
            heading.Controls.Add(new Label { Text = "REQUEST RESTOCK  /  " + Convert.ToString(view["MaterialName"]), AutoSize = true, Location = new Point(0, 0), ForeColor = Blue, Font = new Font("Segoe UI", 14F, FontStyle.Bold), AutoEllipsis = true });
            heading.Controls.Add(new Label { Text = "Branch: " + currentBranchName, AutoSize = true, Location = new Point(0, 34), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F) });
            dialog.Controls.Add(heading);
            dialog.Controls.Add(new Label { Text = "REQUESTED QUANTITY", AutoSize = true, Location = new Point(26, 104), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var quantity = new NumericUpDown { Location = new Point(26, 126), Size = new Size(190, 36), DecimalPlaces = 2, Minimum = 0.01m, Maximum = 1000000m, Increment = 1m, Value = 1m, Font = new Font("Segoe UI", 9F) };
            dialog.Controls.Add(quantity);
            dialog.Controls.Add(new Label { Text = "REASON / SUPPLIER NOTES", AutoSize = true, Location = new Point(26, 172), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            var reason = new TextBox { Location = new Point(26, 194), Size = new Size(468, 70), Multiline = true, MaxLength = 400, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(reason, "Enter stock movement reason..."); dialog.Controls.Add(reason);
            var save = ActionButton("Log Restock Request", true); save.Location = new Point(340, 278); save.Size = new Size(154, 36);
            save.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(reason.Text)) { MessageBox.Show(dialog, "Enter a restock reason.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); reason.Focus(); return; }
                if (MessageBox.Show(dialog, "Log a restock request for " + quantity.Value.ToString("N2") + " " + Convert.ToString(view["Unit"]) + " of " + Convert.ToString(view["MaterialName"]) + "?", "Confirm restock request", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    repository.LogManagerRestockRequest(currentBranchId, Convert.ToInt32(view["MaterialId"]), quantity.Value, reason.Text, username);
                    MessageBox.Show(dialog, "The restock request was recorded in the branch audit log.", "Request logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                }
                catch (Exception ex) { MessageBox.Show(dialog, "The restock request could not be logged. " + ex.Message, "Request error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            dialog.Controls.Add(save);
            var cancel = ActionButton("Cancel", false); cancel.Location = new Point(234, 278); cancel.Size = new Size(96, 36); cancel.DialogResult = DialogResult.Cancel; dialog.Controls.Add(cancel);
            dialog.CancelButton = cancel; dialog.AcceptButton = save; dialog.ShowDialog(this);
        }

        private void RefreshManagerEquipmentGrid()
        {
            var equipment = repository.GetBranchManagerEquipment(currentBranchId);
            if (managerEquipmentGrid != null && !managerEquipmentGrid.IsDisposed) managerEquipmentGrid.DataSource = equipment;
            if (managerDowntimeGrid != null && !managerDowntimeGrid.IsDisposed) RefreshManagerDowntimeGrid(equipment);
        }

        private void RefreshManagerDowntimeGrid()
        {
            if (managerDowntimeGrid == null || managerDowntimeGrid.IsDisposed) return;
            RefreshManagerDowntimeGrid(repository.GetBranchManagerEquipment(currentBranchId));
        }

        private void RefreshManagerDowntimeGrid(DataTable equipment)
        {
            if (managerDowntimeGrid == null || managerDowntimeGrid.IsDisposed || equipment == null) return;
            var history = repository.GetBranchManagerMachineDowntimeHistory(currentBranchId);
            var rows = equipment.Clone();
            foreach (DataRow row in equipment.Rows)
            {
                var active = Convert.ToString(row["MachineStatus"]) != "Operational";
                DataRow latest = null;
                var name = Convert.ToString(row["EquipmentName"]);
                foreach (DataRow entry in history.Rows)
                {
                    if (Convert.ToString(entry["Details"]).IndexOf("Machine=" + name + ";", StringComparison.OrdinalIgnoreCase) >= 0) { latest = entry; break; }
                }
                var resolved = !active && latest != null && Convert.ToString(latest["Action"]) == "Machine Operational";
                if (managerDowntimeTab == "Active" && !active) continue;
                if (managerDowntimeTab == "Resolved" && !resolved) continue;
                if (managerDowntimeTab == "All incidents" && !active && !resolved) continue;
                rows.ImportRow(row);
            }
            managerDowntimeGrid.DataSource = rows;
            if (rows.Rows.Count > 0 && managerDowntimeGrid.Rows.Count > 0) SelectManagerDowntime(managerDowntimeGrid.Rows[0].DataBoundItem as DataRowView);
            else ClearManagerDowntimeSelection();
        }

        private void ManagerDowntimeTab_Click(object sender, EventArgs e)
        {
            var tab = sender as Button; if (tab == null || tab.IsDisposed) return;
            managerDowntimeTab = Convert.ToString(tab.Tag);
            foreach (var item in managerDowntimeTabs) { if (item == null || item.IsDisposed) continue; var active = Convert.ToString(item.Tag) == managerDowntimeTab; item.ForeColor = active ? Navy : Muted; item.Font = new Font("Segoe UI", 8F, active ? FontStyle.Bold : FontStyle.Regular); }
            RefreshManagerDowntimeGrid();
        }

        private void ManagerDowntimeGrid_SelectionChanged(object sender, EventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || grid.IsDisposed || grid.SelectedRows.Count == 0 || grid.SelectedRows[0].IsNewRow || grid.SelectedRows[0].DataBoundItem == null) return;
            SelectManagerDowntime(grid.SelectedRows[0].DataBoundItem as DataRowView);
        }

        private void SelectManagerDowntime(DataRowView machine)
        {
            if (machine == null || managerDowntimeMachine == null || managerDowntimeMachine.IsDisposed) return;
            var name = Convert.ToString(machine["EquipmentName"]); var status = Convert.ToString(machine["MachineStatus"]);
            managerDowntimeMachine.Text = name;
            managerDowntimeStatus.Text = status; managerDowntimeStatus.BackColor = status == "Operational" ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226); managerDowntimeStatus.ForeColor = status == "Operational" ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
            var reason = machine.Row.IsNull("DownReason") ? "No open issue is recorded." : Convert.ToString(machine["DownReason"]);
            managerDowntimeIssue.Text = reason;
            var history = repository.GetBranchManagerMachineDowntimeHistory(currentBranchId);
            DataRow latest = null;
            foreach (DataRow entry in history.Rows) { if (Convert.ToString(entry["Details"]).IndexOf("Machine=" + name + ";", StringComparison.OrdinalIgnoreCase) >= 0) { latest = entry; break; } }
            managerDowntimeTimeline.Text = "RECOVERY TIMELINE\r\n" + (latest == null ? "No recorded downtime event." : Convert.ToDateTime(latest["CreatedAt"]).ToString("MMM d, yyyy h:mm tt") + " · " + Convert.ToString(latest["Action"]) + "\r\n" + Convert.ToString(latest["Username"]));
        }

        private void ClearManagerDowntimeSelection()
        {
            if (managerDowntimeMachine == null || managerDowntimeMachine.IsDisposed) return;
            managerDowntimeMachine.Text = "Select an incident"; managerDowntimeStatus.Text = "—"; managerDowntimeIssue.Text = "Choose an active machine to review its reported issue."; managerDowntimeTimeline.Text = "RECOVERY TIMELINE\r\nNo incident selected.";
        }

        private void ManagerStatusCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var current = sender as DataGridView;
            if (current == null || current.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var column = current.Columns[e.ColumnIndex].Name;
            if (column != "StockStatus" && column != "MachineStatus" && column != "ResolutionStatus") return;
            e.PaintBackground(e.CellBounds, true);
            var status = Convert.ToString(e.FormattedValue);
            Color fill; Color fore;
            if (status == "Critical" || status == "Down" || status == "Urgent" || status == "High") { fill = ColorTranslator.FromHtml("#FEE2E2"); fore = ColorTranslator.FromHtml("#B91C1C"); }
            else if (status == "Low Stock" || status == "Maintenance" || status == "Pending" || status == "Escalated") { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#B45309"); }
            else if (status == "In Progress") { fill = ColorTranslator.FromHtml("#DBEAFE"); fore = ColorTranslator.FromHtml("#1D4ED8"); }
            else { fill = ColorTranslator.FromHtml("#DCFCE7"); fore = ColorTranslator.FromHtml("#15803D"); }
            var bounds = new Rectangle(e.CellBounds.X + 7, e.CellBounds.Y + 15, Math.Max(1, e.CellBounds.Width - 14), 22);
            using (var path = RoundedPath(bounds, 11))
            using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, status, new Font("Segoe UI", 7.5F, FontStyle.Bold), bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.Handled = true;
        }

        private string SelectedManagerMachine()
        {
            var grid = managerDowntimeGrid != null && !managerDowntimeGrid.IsDisposed ? managerDowntimeGrid : managerEquipmentGrid;
            if (grid == null || grid.IsDisposed || grid.CurrentRow == null || grid.CurrentRow.IsNewRow || grid.CurrentRow.DataBoundItem == null) return string.Empty;
            var view = grid.CurrentRow.DataBoundItem as DataRowView;
            return view == null ? string.Empty : Convert.ToString(view["EquipmentName"]);
        }

        private void SetSelectedMachineOperational()
        {
            var equipment = SelectedManagerMachine();
            if (string.IsNullOrWhiteSpace(equipment)) { MessageBox.Show(this, "Select a printer first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string recoveryNote;
            if (!ShowManagerMachineRecoveryDialog(equipment, out recoveryNote)) return;
            if (MessageBox.Show(this, "Mark " + equipment + " as Operational?", "Confirm machine status", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { repository.SetBranchMachineOperational(currentBranchId, equipment, username, recoveryNote); RefreshManagerEquipmentGrid(); RefreshManagerOverview(); }
            catch (Exception ex) { MessageBox.Show(this, "Machine status could not be updated. " + ex.Message, "Update error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void SetSelectedMachineDown()
        {
            var equipment = SelectedManagerMachine();
            if (string.IsNullOrWhiteSpace(equipment)) { MessageBox.Show(this, "Select a printer first.", "Selection required", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var preview = repository.GetBranchMachineReroutePreview(currentBranchId, equipment);
            var queued = preview.Rows.Count == 0 ? 0 : Convert.ToInt32(preview.Rows[0]["QueuedTickets"]);
            var target = preview.Rows.Count == 0 || preview.Rows[0].IsNull("TargetEquipment") ? string.Empty : Convert.ToString(preview.Rows[0]["TargetEquipment"]);
            if (queued > 0 && string.IsNullOrWhiteSpace(target))
            {
                MessageBox.Show(this, "Queued tickets cannot be rerouted because no other printer is currently Operational.", "No active printer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string reason; string status;
            if (!ShowManagerMachineDowntimeDialog(equipment, out status, out reason)) return;
            var rerouteText = queued == 0 ? "There are no queued tickets to reroute." : queued.ToString("N0") + " queued ticket(s) will be rerouted to " + target + ".";
            if (MessageBox.Show(this, "Set " + equipment + " to " + status + "?\r\n\r\n" + rerouteText, "Confirm downtime and rerouting", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                repository.SetBranchMachineDowntime(currentBranchId, equipment, status, reason, username, target);
                RefreshManagerEquipmentGrid();
                RefreshManagerOverview();
            }
            catch (Exception ex) { MessageBox.Show(this, "Machine downtime could not be saved. " + ex.Message, "Update error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private bool ShowManagerMachineDowntimeDialog(string equipment, out string status, out string reason)
        {
            status = string.Empty; reason = string.Empty;
            var enteredStatus = string.Empty; var enteredReason = string.Empty;
            using (var dialog = new Form { Text = "Log Machine Downtime", ClientSize = new Size(700, 600), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Size = new Size(640, 540), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle }; Action center = delegate { card.Location = new Point((dialog.ClientSize.Width - card.Width) / 2, (dialog.ClientSize.Height - card.Height) / 2); }; dialog.Resize += delegate { center(); }; center();
                var header = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Blue }; header.Controls.Add(new Label { Text = "BRANCH MANAGEMENT  /  LOG MACHINE DOWNTIME", AutoSize = true, Location = new Point(22, 10), ForeColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }); header.Controls.Add(new Label { Text = "Log Machine Downtime", AutoSize = true, Location = new Point(22, 30), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold) }); var close = new Button { Text = "×", Dock = DockStyle.Right, Width = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Blue, Font = new Font("Segoe UI", 15F), DialogResult = DialogResult.Cancel }; close.FlatAppearance.BorderSize = 0; header.Controls.Add(close); card.Controls.Add(header);
                card.Controls.Add(new Label { Text = "MACHINE  ·  " + equipment, Location = new Point(24, 82), Size = new Size(592, 28), BackColor = Color.FromArgb(248, 250, 252), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) });
                AddManagerFieldLabel(card, "STARTED AT *", 24, 122); var started = new DateTimePicker { Location = new Point(24, 143), Size = new Size(270, 36), Format = DateTimePickerFormat.Custom, CustomFormat = "MMM d, yyyy h:mm tt", Font = new Font("Segoe UI", 9F) }; card.Controls.Add(started);
                AddManagerFieldLabel(card, "STATUS *", 326, 122); var state = new ComboBox { Location = new Point(326, 143), Size = new Size(290, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; state.Items.AddRange(new object[] { "Maintenance", "Down" }); state.SelectedIndex = 0; card.Controls.Add(state);
                AddManagerFieldLabel(card, "ISSUE CATEGORY *", 24, 190); var category = new ComboBox { Location = new Point(24, 211), Size = new Size(270, 36), DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 30, Font = new Font("Segoe UI", 9F) }; category.Items.AddRange(new object[] { "Mechanical", "Print quality", "Ink system", "Calibration", "Electrical", "Other" }); category.Text = "Mechanical"; card.Controls.Add(category);
                AddManagerFieldLabel(card, "SEVERITY *", 326, 190); var severity = new ComboBox { Location = new Point(326, 211), Size = new Size(290, 36), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) }; severity.Items.AddRange(new object[] { "Low", "Medium", "High", "Critical" }); severity.SelectedIndex = 1; card.Controls.Add(severity);
                AddManagerFieldLabel(card, "ASSIGNED TECHNICIAN", 24, 258); var technician = new TextBox { Location = new Point(24, 279), Size = new Size(270, 36), MaxLength = 30, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(technician, "Technician name (optional)"); card.Controls.Add(technician);
                AddManagerFieldLabel(card, "AFFECTED TICKETS", 326, 258); var affected = new NumericUpDown { Location = new Point(326, 279), Size = new Size(290, 36), Minimum = 0, Maximum = 100000, Font = new Font("Segoe UI", 9F) }; card.Controls.Add(affected);
                AddManagerFieldLabel(card, "ISSUE DESCRIPTION *", 24, 326); var description = new TextBox { Location = new Point(24, 347), Size = new Size(592, 100), Multiline = true, MaxLength = 100, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(description, "Describe machine issue and temporary workaround..."); card.Controls.Add(description);
                var save = ActionButton("Log Downtime", true); save.Location = new Point(482, 480); save.Size = new Size(134, 36); save.Click += delegate { if (string.IsNullOrWhiteSpace(category.Text) || string.IsNullOrWhiteSpace(description.Text)) { MessageBox.Show(dialog, "Choose an issue category and provide a description.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; } enteredStatus = Convert.ToString(state.SelectedItem); enteredReason = category.Text.Trim() + " · " + Convert.ToString(severity.SelectedItem) + " · Started " + started.Value.ToString("yyyy-MM-dd HH:mm") + " · Technician " + (string.IsNullOrWhiteSpace(technician.Text) ? "Unassigned" : technician.Text.Trim()) + " · Affected tickets " + affected.Value.ToString("N0") + " · " + description.Text.Trim(); dialog.DialogResult = DialogResult.OK; dialog.Close(); };
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(370, 480); cancel.Size = new Size(100, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(save); card.Controls.Add(cancel); dialog.Controls.Add(card); dialog.AcceptButton = save; dialog.CancelButton = cancel;
                var accepted = dialog.ShowDialog(this) == DialogResult.OK; if (accepted) { status = enteredStatus; reason = enteredReason; } return accepted;
            }
        }

        private bool ShowManagerMachineRecoveryDialog(string equipment, out string note)
        {
            note = string.Empty;
            var enteredNote = string.Empty;
            using (var dialog = new Form { Text = "Resolve Machine Incident", ClientSize = new Size(680, 460), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Size = new Size(620, 400), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle }; Action center = delegate { card.Location = new Point((dialog.ClientSize.Width - card.Width) / 2, (dialog.ClientSize.Height - card.Height) / 2); }; dialog.Resize += delegate { center(); }; center();
                var header = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Blue }; header.Controls.Add(new Label { Text = "BRANCH MANAGEMENT  /  RESOLVE MACHINE INCIDENT", AutoSize = true, Location = new Point(22, 8), ForeColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) }); header.Controls.Add(new Label { Text = "Resolve Machine Incident", AutoSize = true, Location = new Point(22, 28), ForeColor = Color.White, Font = new Font("Segoe UI", 14F, FontStyle.Bold) }); var close = new Button { Text = "×", Dock = DockStyle.Right, Width = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Blue, Font = new Font("Segoe UI", 15F), DialogResult = DialogResult.Cancel }; close.FlatAppearance.BorderSize = 0; header.Controls.Add(close); card.Controls.Add(header);
                card.Controls.Add(new Label { Text = "MACHINE  ·  " + equipment, Location = new Point(24, 80), Size = new Size(572, 28), BackColor = Color.FromArgb(248, 250, 252), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) });
                AddManagerFieldLabel(card, "RECOVERED AT *", 24, 120); var recovered = new DateTimePicker { Location = new Point(24, 141), Size = new Size(270, 36), Format = DateTimePickerFormat.Custom, CustomFormat = "MMM d, yyyy h:mm tt", Font = new Font("Segoe UI", 9F) }; card.Controls.Add(recovered);
                AddManagerFieldLabel(card, "RESOLUTION CATEGORY *", 326, 120); var category = new ComboBox { Location = new Point(326, 141), Size = new Size(270, 36), DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 80, Font = new Font("Segoe UI", 9F) }; category.Items.AddRange(new object[] { "Repair completed", "Calibration", "Parts replaced", "Maintenance complete", "Other" }); category.Text = "Repair completed"; card.Controls.Add(category);
                AddManagerFieldLabel(card, "RECOVERY NOTE *", 24, 190); var recovery = new TextBox { Location = new Point(24, 211), Size = new Size(572, 92), Multiline = true, MaxLength = 350, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle }; SetPlaceholder(recovery, "Enter recovery notes..."); card.Controls.Add(recovery);
                var save = ActionButton("Mark Resolved", true); save.Location = new Point(466, 334); save.Size = new Size(130, 36); save.Click += delegate { if (string.IsNullOrWhiteSpace(category.Text) || string.IsNullOrWhiteSpace(recovery.Text)) { MessageBox.Show(dialog, "Choose a resolution category and enter the recovery note.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; } enteredNote = category.Text.Trim() + " · Recovered " + recovered.Value.ToString("yyyy-MM-dd HH:mm") + " · " + recovery.Text.Trim(); dialog.DialogResult = DialogResult.OK; dialog.Close(); };
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(354, 334); cancel.Size = new Size(100, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(save); card.Controls.Add(cancel); dialog.Controls.Add(card); dialog.AcceptButton = save; dialog.CancelButton = cancel; var accepted = dialog.ShowDialog(this) == DialogResult.OK; if (accepted) note = enteredNote; return accepted;
            }
        }

        private bool ShowManagerReasonDialog(string title, string prompt, string placeholder, int maximumLength, out string value)
        {
            value = string.Empty;
            var enteredValue = string.Empty;
            var dialog = new Form { Text = title, ClientSize = new Size(600, 310), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, AutoScroll = false, Font = new Font("Segoe UI", 9F) };
            var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Blue };
            header.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(22, 16), ForeColor = Color.White, Font = new Font("Segoe UI", 15F, FontStyle.Bold) });
            dialog.Controls.Add(header);
            dialog.Controls.Add(new Label { Text = prompt, AutoSize = false, Location = new Point(24, 82), Size = new Size(552, 32), ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold) });
            var notes = new TextBox { Location = new Point(24, 120), Size = new Size(552, 94), Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = maximumLength, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(notes, placeholder); dialog.Controls.Add(notes);
            var save = ActionButton("Continue", true); save.Location = new Point(456, 248); save.Size = new Size(120, 36);
            save.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(notes.Text)) { MessageBox.Show(dialog, "A reason is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning); notes.Focus(); return; }
                enteredValue = notes.Text.Trim(); dialog.DialogResult = DialogResult.OK; dialog.Close();
            };
            dialog.Controls.Add(save);
            var cancel = ActionButton("Cancel", false); cancel.Location = new Point(348, 248); cancel.Size = new Size(98, 36); cancel.DialogResult = DialogResult.Cancel; dialog.Controls.Add(cancel);
            dialog.AcceptButton = save; dialog.CancelButton = cancel;
            var accepted = dialog.ShowDialog(this) == DialogResult.OK;
            if (accepted) value = enteredValue;
            return accepted;
        }

        private void ShowProductionDashboard()
        {
            ClearPage("Dashboard");
            LoadProductionData();
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 104F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ProductionPageHeading("WORKSPACE / DASHBOARD", "Dashboard", null), 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var index = 0; index < 4; index++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            metrics.Controls.Add(ProductionMetric("Assigned Tickets", "Assigned", "In active print queue", ColorTranslator.FromHtml("#DBEAFE"), ColorTranslator.FromHtml("#1D4ED8"), delegate { OpenProductionTickets("All Active", false); }), 0, 0);
            metrics.Controls.Add(ProductionMetric("Printing Now", "Printing", "Currently on presses", ColorTranslator.FromHtml("#DBEAFE"), ColorTranslator.FromHtml("#1D4ED8"), delegate { OpenProductionTickets("Printing", false); }), 1, 0);
            metrics.Controls.Add(ProductionMetric("File Holds / Flagged", "Urgent", "Requires artwork fix", ColorTranslator.FromHtml("#FEE2E2"), ColorTranslator.FromHtml("#B91C1C"), delegate { NavigateToWorkspace("Equipment & File Holds"); }), 2, 0);
            metrics.Controls.Add(ProductionMetric("Due Today", "Pending", "Due for pickup today", ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309"), delegate { OpenProductionTickets("All Active", true); }), 3, 0);
            layout.Controls.Add(metrics, 0, 1);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 10, 0, 0) };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            var queueCard = ProductionCard("Urgent & Due Today Queue", out var queueBody);
            productionDashboardGrid = CreateProductionGrid(48);
            productionDashboardGrid.Columns.Add(ProductionTextColumn("Ticket", "Ticket", "TICKET #", 90, 75));
            productionDashboardGrid.Columns.Add(ProductionTextColumn("Client", "Client", "CLIENT NAME", 100, 75));
            productionDashboardGrid.Columns.Add(ProductionTextColumn("PrintJob", "PrintJob", "ITEM & QTY", 100, 75));
            productionDashboardGrid.Columns.Add(ProductionTextColumn("Due", "Due", "DUE TIME", 78, 66));
            productionDashboardGrid.Columns.Add(ProductionTextColumn("Status", "Status", "STATUS", 92, 75));
            productionDashboardGrid.Columns.Add(ProductionActionColumn("Open", "Open →", 64, 72));
            productionDashboardGrid.CellPainting += ProductionGrid_CellPainting;
            productionDashboardGrid.CellClick += ProductionGrid_CellClick;
            queueBody.Controls.Add(productionDashboardGrid);
            split.Controls.Add(queueCard, 0, 0);

            var equipmentCard = ProductionEquipmentCard("Active Print Equipment", ProductionEquipmentSummary(), out productionDashboardEquipmentList);
            split.Controls.Add(equipmentCard, 1, 0);
            layout.Controls.Add(split, 0, 2);
            contentPanel.Controls.Add(layout);
            RefreshProductionDashboard();
        }

        private void ShowProductionTickets()
        {
            ShowProductionTickets(0);
        }

        private void ShowProductionTickets(int ticketId)
        {
            ClearPage("Job Queue & Tickets");
            if (ticketId == 0) productionDueTodayOnly = false;
            selectedProductionTicketId = ticketId;
            LoadProductionData();
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ProductionPageHeading("WORKSPACE / JOB QUEUE & TICKETS", "Job Queue & Tickets", null), 0, 0);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            productionSearch = new TextBox { Width = 365, Height = 36, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 8, 0) };
            SetPlaceholder(productionSearch, "Search ticket ID, client, or specs...");
            productionSearch.TextChanged += delegate { RefreshProductionGrid(); };
            productionEquipmentFilter = new ComboBox { Width = 210, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 0, 8, 0) };
            productionEquipmentFilter.Items.Add("All Equipment");
            var equipmentFilterRows = repository.GetProductionEquipment(currentStaffUserId);
            foreach (DataRow row in equipmentFilterRows.Rows)
                productionEquipmentFilter.Items.Add(TextValue(row, "MachineName"));
            productionEquipmentFilter.SelectedIndex = 0;
            productionEquipmentFilter.SelectedIndexChanged += delegate { RefreshProductionGrid(); };
            toolbar.Controls.Add(productionSearch);
            toolbar.Controls.Add(productionEquipmentFilter);
            layout.Controls.Add(toolbar, 0, 1);

            productionTabs = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            productionTabFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            foreach (var tab in new[] { "All Active", "Queued", "Printing", "File Hold", "Ready" })
            {
                var tabName = tab;
                var tabButton = new Button { Text = tabName, Tag = tabName, Width = 132, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = Canvas, ForeColor = tabName == productionStatusFilter ? Blue : Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Margin = new Padding(0, 0, 4, 0), Cursor = Cursors.Hand };
                tabButton.FlatAppearance.BorderSize = 0;
                tabButton.Click += delegate { productionStatusFilter = tabName; RefreshProductionGrid(); UpdateProductionTabStyles(); };
                tabButton.Paint += ProductionTabButton_Paint;
                productionTabFlow.Controls.Add(tabButton);
            }
            productionTabs.Controls.Add(productionTabFlow);
            layout.Controls.Add(productionTabs, 0, 2);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            var queueCard = ProductionCard("Production Queue", out var queueBody);
            productionGrid = CreateProductionGrid(48);
            productionGrid.Columns.Add(ProductionTextColumn("TicketClient", "TicketClient", "TICKET / CLIENT", 138, 108));
            productionGrid.Columns.Add(ProductionTextColumn("Specs", "Specs", "PRINT SPECS", 158, 118));
            productionGrid.Columns.Add(ProductionTextColumn("Equipment", "Equipment", "EQUIPMENT", 110, 82));
            productionGrid.Columns.Add(ProductionTextColumn("Due", "Due", "DUE DATE", 92, 74));
            productionGrid.Columns.Add(ProductionTextColumn("Status", "Status", "STATUS", 96, 78));
            productionGrid.Columns.Add(ProductionActionColumn("Open", "Open →", 64, 72));
            productionGrid.CellPainting += ProductionGrid_CellPainting;
            productionGrid.SelectionChanged += ProductionGrid_SelectionChanged;
            productionGrid.CellClick += ProductionGrid_CellClick;
            queueBody.Controls.Add(productionGrid);
            split.Controls.Add(queueCard, 0, 0);

            var workspaceCard = ProductionCard("Ticket Production Workspace", out var workspaceBody);
            BuildProductionTicketWorkspace(workspaceBody);
            split.Controls.Add(workspaceCard, 1, 0);
            layout.Controls.Add(split, 0, 3);
            contentPanel.Controls.Add(layout);
            RefreshProductionGrid();
        }

        private void ShowProductionEquipmentAndHolds()
        {
            ClearPage("Equipment & File Holds");
            LoadProductionData();
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(ProductionPageHeading("WORKSPACE / EQUIPMENT & FILE HOLDS", "Equipment & File Holds", null), 0, 0);
            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            var holdCard = ProductionCard("Flagged Orders / File Issues", out var holdBody);
            productionHoldGrid = CreateProductionGrid(48);
            productionHoldGrid.Columns.Add(ProductionTextColumn("Ticket", "Ticket", "TICKET #", 105, 85));
            productionHoldGrid.Columns.Add(ProductionTextColumn("Client", "Client", "CLIENT NAME", 125, 92));
            productionHoldGrid.Columns.Add(ProductionTextColumn("Reason", "Reason", "FILE ISSUE REASON", 220, 150));
            productionHoldGrid.Columns.Add(ProductionTextColumn("Due", "Due", "DUE DATE", 100, 84));
            productionHoldGrid.Columns.Add(ProductionActionColumn("Resolve", "Resolve Hold", 112, 90));
            productionHoldGrid.CellPainting += ProductionGrid_CellPainting;
            productionHoldGrid.CellClick += ProductionGrid_CellClick;
            holdBody.Controls.Add(productionHoldGrid);
            split.Controls.Add(holdCard, 0, 0);
            var equipmentCard = ProductionEquipmentCard("Print Room Equipment Load", ProductionEquipmentSummary() + " · live workload", out productionLoadEquipmentList);
            split.Controls.Add(equipmentCard, 1, 0);
            layout.Controls.Add(split, 0, 1);
            contentPanel.Controls.Add(layout);
            RefreshProductionHoldsAndEquipment();
        }

        private void ShowProductionNotifications()
        {
            ClearPage("Customer Notifications");
            LoadProductionData();
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var sendAlert = ActionButton("+ Send Email Alert", true);
            sendAlert.Size = new Size(190, 36);
            layout.Controls.Add(ProductionPageHeading("WORKSPACE / CUSTOMER NOTIFICATIONS", "Customer Notifications", sendAlert), 0, 0);
            sendAlert.Click += delegate { ShowProductionNotificationDialog(); };
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            productionNotificationSearch = new TextBox { Width = 370, Height = 36, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Margin = Padding.Empty };
            SetPlaceholder(productionNotificationSearch, "Search ticket, client, or email...");
            productionNotificationSearch.TextChanged += delegate { RefreshProductionNotifications(); };
            toolbar.Controls.Add(productionNotificationSearch);
            layout.Controls.Add(toolbar, 0, 1);
            var logCard = ProductionCard("Customer Alert Log", out var logBody);
            productionNotificationsGrid = CreateProductionGrid(48);
            productionNotificationsGrid.Columns.Add(ProductionTextColumn("Ticket", "Ticket", "TICKET #", 110, 82));
            productionNotificationsGrid.Columns.Add(ProductionTextColumn("Client", "Client", "CLIENT NAME", 130, 100));
            productionNotificationsGrid.Columns.Add(ProductionTextColumn("RecipientEmail", "RecipientEmail", "RECIPIENT EMAIL", 145, 110));
            productionNotificationsGrid.Columns.Add(ProductionTextColumn("Subject", "Subject", "SUBJECT / MESSAGE", 180, 130));
            productionNotificationsGrid.Columns.Add(ProductionTextColumn("SentBy", "SentBy", "SENT BY", 95, 78));
            productionNotificationsGrid.Columns.Add(ProductionTextColumn("SentDate", "SentDate", "SENT DATE", 130, 100));
            productionNotificationsGrid.Columns.Add(ProductionTextColumn("Status", "Status", "EMAIL SENT", 92, 82));
            productionNotificationsGrid.CellPainting += ProductionGrid_CellPainting;
            logBody.Controls.Add(productionNotificationsGrid);
            layout.Controls.Add(logCard, 0, 2);
            contentPanel.Controls.Add(layout);
            RefreshProductionNotifications();
        }

        private void LoadProductionData()
        {
            productionTickets = repository.GetProductionTickets(currentStaffUserId);
            productionEquipmentRows = repository.GetProductionEquipmentOverview(currentStaffUserId);
        }

        private string ProductionEquipmentSummary()
        {
            if (productionEquipmentRows == null) return "No equipment configured";
            var operational = 0;
            foreach (DataRow row in productionEquipmentRows.Rows)
                if (string.Equals(TextValue(row, "Status"), "Operational", StringComparison.OrdinalIgnoreCase)) operational++;
            return productionEquipmentRows.Rows.Count.ToString("N0") + " machines · " + operational.ToString("N0") + " operational";
        }

        private Panel ProductionPageHeading(string breadcrumb, string title, Button action)
        {
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            heading.Controls.Add(new Label { Text = breadcrumb, AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 20), ForeColor = Blue, Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            if (action != null)
            {
                action.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                action.Location = new Point(heading.ClientSize.Width - action.Width, 8);
                heading.Controls.Add(action);
                heading.Resize += delegate { if (action != null && !action.IsDisposed) action.Left = heading.ClientSize.Width - action.Width; };
            }
            return heading;
        }

        private RoundedPanel ProductionCard(string title, out Panel body)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = Padding.Empty, Margin = new Padding(0, 0, 10, 0) };
            var cardLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var heading = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 16, 0), BackColor = Color.White, Margin = Padding.Empty };
            heading.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(16, 0, 16, 14) };
            cardLayout.Controls.Add(heading, 0, 0);
            cardLayout.Controls.Add(body, 0, 1);
            card.Controls.Add(cardLayout);
            return card;
        }

        private RoundedPanel ProductionEquipmentCard(string title, string subtitle, out FlowLayoutPanel equipmentList)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = Padding.Empty, Margin = new Padding(0, 0, 10, 0) };
            var cardLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 8), BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, Location = new Point(18, 12), Size = new Size(420, 24), AutoEllipsis = true, ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            header.Controls.Add(new Label { Text = subtitle, Location = new Point(18, 36), Size = new Size(420, 16), AutoEllipsis = true, ForeColor = Muted, Font = new Font("Segoe UI", 9F), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false });
            header.Resize += delegate
            {
                foreach (Control control in header.Controls)
                    if (control != null && !control.IsDisposed) control.Width = Math.Max(0, header.ClientSize.Width - 36);
            };
            equipmentList = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(16, 8, 16, 16) };
            var machineList = equipmentList;
            machineList.Resize += delegate
            {
                if (machineList.IsDisposed) return;
                foreach (Control control in machineList.Controls)
                    if (control != null && !control.IsDisposed) control.Width = Math.Max(0, machineList.ClientSize.Width - 24);
            };
            cardLayout.Controls.Add(header, 0, 0);
            cardLayout.Controls.Add(equipmentList, 0, 1);
            card.Controls.Add(cardLayout);
            return card;
        }

        private DataGridView CreateProductionGrid(int rowHeight)
        {
            var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, ColumnHeadersVisible = true, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 36, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = rowHeight }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = GridDivider, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(71, 85, 105);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            grid.DefaultCellStyle.SelectionBackColor = GridSelection;
            grid.DefaultCellStyle.SelectionForeColor = Navy;
            grid.DefaultCellStyle.Padding = new Padding(7, 0, 4, 0);
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            return grid;
        }

        private static DataGridViewTextBoxColumn ProductionTextColumn(string name, string dataProperty, string header, float fillWeight, int minimumWidth)
        {
            return new DataGridViewTextBoxColumn { Name = name, DataPropertyName = dataProperty, HeaderText = header, FillWeight = fillWeight, MinimumWidth = minimumWidth, SortMode = DataGridViewColumnSortMode.NotSortable };
        }

        private static DataGridViewTextBoxColumn ProductionActionColumn(string name, string text, float fillWeight, int minimumWidth)
        {
            var column = new DataGridViewTextBoxColumn { Name = name, HeaderText = "ACTION", Tag = text, FillWeight = fillWeight, MinimumWidth = minimumWidth, SortMode = DataGridViewColumnSortMode.NotSortable, ReadOnly = true };
            column.DefaultCellStyle.BackColor = Color.Empty;
            column.DefaultCellStyle.ForeColor = Color.White;
            column.DefaultCellStyle.SelectionBackColor = Color.Empty;
            column.DefaultCellStyle.SelectionForeColor = Color.White;
            column.DefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            return column;
        }

        private Control ProductionMetric(string title, string pillText, string subLabel, Color pillFill, Color pillFore, Action navigate)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(16, 12, 14, 10) };
            card.Controls.Add(new Label { Text = title, AutoSize = false, Size = new Size(174, 20), Location = new Point(14, 10), ForeColor = Muted, Font = new Font("Segoe UI", 9F), AutoEllipsis = true });
            var value = new Label { Text = "0", AutoSize = true, Location = new Point(14, 34), ForeColor = Navy, Font = new Font("Segoe UI", 22F, FontStyle.Bold) };
            card.Controls.Add(value);
            card.Controls.Add(new Label { Text = subLabel, AutoEllipsis = true, Location = new Point(14, 71), Size = new Size(202, 15), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F) });
            var pill = new StatusPill(pillText, pillFill, pillFore) { Size = new Size(78, 22), Location = new Point(0, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
            card.Controls.Add(pill);
            card.Resize += delegate { if (!pill.IsDisposed) pill.Left = card.ClientSize.Width - pill.Width - 12; };
            card.Tag = value;
            MakeKpiCardClickable(card, navigate);
            return card;
        }

        private void OpenProductionTickets(string status, bool dueToday)
        {
            NavigateToWorkspace("Job Queue & Tickets");
            productionStatusFilter = status;
            productionDueTodayOnly = dueToday;
            UpdateProductionTabStyles();
            RefreshProductionGrid();
        }

        private void RefreshProductionDashboard()
        {
            if (productionTickets == null) return;
            var assigned = productionTickets.Rows.Count;
            var printing = 0;
            var flagged = 0;
            var dueToday = 0;
            foreach (DataRow row in productionTickets.Rows)
            {
                var status = TextValue(row, "ProductionStatus");
                if (status == "Printing") printing++;
                if (status == "Flagged - File Issue") flagged++;
                if (!row.IsNull("DueDate") && Convert.ToDateTime(row["DueDate"]).Date == DateTime.Today) dueToday++;
            }
            UpdateProductionMetric("Assigned Tickets", assigned);
            UpdateProductionMetric("Printing Now", printing);
            UpdateProductionMetric("File Holds / Flagged", flagged);
            UpdateProductionMetric("Due Today", dueToday);

            if (productionDashboardGrid != null && !productionDashboardGrid.IsDisposed)
            {
                var queue = new DataTable();
                queue.Columns.Add("PrintOrderId", typeof(int));
                queue.Columns.Add("Ticket", typeof(string));
                queue.Columns.Add("Client", typeof(string));
                queue.Columns.Add("PrintJob", typeof(string));
                queue.Columns.Add("Due", typeof(string));
                queue.Columns.Add("Status", typeof(string));
                foreach (DataRow row in productionTickets.Rows)
                {
                    var due = row.IsNull("DueDate") ? (DateTime?)null : Convert.ToDateTime(row["DueDate"]);
                    var status = TextValue(row, "ProductionStatus");
                    if (status != "Flagged - File Issue" && (!due.HasValue || due.Value.Date > DateTime.Today)) continue;
                    queue.Rows.Add(IntValue(row, "PrintOrderId"), TextValue(row, "TicketNumber"), TextValue(row, "ClientName"), TextValue(row, "ProductCategory") + " · " + TextValue(row, "Quantity"), due.HasValue ? due.Value.ToString("h:mm tt") : "Not set", DisplayProductionStatus(status));
                    if (queue.Rows.Count == 8) break;
                }
                productionDashboardGrid.DataSource = queue;
            }
            PopulateProductionEquipmentList(productionDashboardEquipmentList, productionEquipmentRows);
        }

        private void UpdateProductionMetric(string metricTitle, int value)
        {
            if (contentPanel == null || contentPanel.IsDisposed) return;
            foreach (Control control in contentPanel.Controls)
            {
                var layout = control as TableLayoutPanel;
                if (layout == null) continue;
                foreach (Control row in layout.Controls)
                {
                    var metrics = row as TableLayoutPanel;
                    if (metrics == null) continue;
                    foreach (Control card in metrics.Controls)
                        if (card is RoundedPanel && card.Controls.Count > 1 && card.Controls[0] is Label && card.Controls[0].Text == metricTitle && card.Tag is Label)
                            ((Label)card.Tag).Text = value.ToString("N0");
                }
            }
        }

        private void PopulateProductionEquipmentList(FlowLayoutPanel list, DataTable equipmentRows)
        {
            if (list == null || list.IsDisposed) return;
            list.SuspendLayout();
            try
            {
                while (list.Controls.Count > 0)
                {
                    var oldControl = list.Controls[0];
                    list.Controls.RemoveAt(0);
                    oldControl.Dispose();
                }
                if (equipmentRows == null) return;
                foreach (DataRow row in equipmentRows.Rows)
                {
                    var item = new Panel { Width = Math.Max(0, list.ClientSize.Width - 24), Height = 82, BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 10), AccessibleDescription = TextValue(row, "DowntimeReason") };
                    var name = new Label { Text = TextValue(row, "MachineName"), AutoEllipsis = true, Location = new Point(11, 6), Size = new Size(Math.Max(70, item.Width - 132), 22), ForeColor = Color.FromArgb(15, 23, 42), Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
                    var type = new Label { Text = TextValue(row, "MachineType"), AutoEllipsis = true, Location = new Point(11, 32), Size = new Size(Math.Max(70, item.Width - 150), 19), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft };
                    var activeJobs = IntValue(row, "ActiveJobs");
                    var jobCount = new Label { Text = activeJobs.ToString("N0") + (activeJobs == 1 ? " active job" : " active jobs"), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleRight, Location = new Point(Math.Max(100, item.Width - 142), 32), Size = new Size(128, 19), ForeColor = activeJobs > 0 ? Navy : Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
                    var loadTrack = new Panel { BackColor = Color.FromArgb(226, 232, 240), Location = new Point(11, 62), Size = new Size(Math.Max(0, item.Width - 24), 6), Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
                    var loadBar = new Panel { BackColor = activeJobs >= 8 ? Orange : Blue, Dock = DockStyle.Left, Width = Math.Max(0, (loadTrack.Width * Math.Min(activeJobs, 8)) / 8) };
                    loadTrack.Controls.Add(loadBar);
                    item.Controls.Add(name);
                    item.Controls.Add(type);
                    item.Controls.Add(jobCount);
                    item.Controls.Add(loadTrack);
                    var machineStatus = TextValue(row, "Status");
                    var operational = string.Equals(machineStatus, "Operational", StringComparison.OrdinalIgnoreCase);
                    var pill = new StatusPill(operational ? "Operational" : "Maintenance", operational ? ColorTranslator.FromHtml("#DCFCE7") : ColorTranslator.FromHtml("#FEE2E2"), operational ? ColorTranslator.FromHtml("#15803D") : ColorTranslator.FromHtml("#B91C1C")) { Size = new Size(92, 22), Location = new Point(item.Width - 104, 7), Font = new Font("Segoe UI", 7F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                    item.Controls.Add(pill);
                    item.Resize += delegate
                    {
                        if (item.IsDisposed) return;
                        pill.Left = item.ClientSize.Width - pill.Width - 8;
                        name.Width = Math.Max(70, pill.Left - name.Left - 8);
                        jobCount.Left = item.ClientSize.Width - jobCount.Width - 12;
                        type.Width = Math.Max(70, jobCount.Left - type.Left - 8);
                        loadTrack.Width = Math.Max(0, item.ClientSize.Width - 24);
                        loadBar.Width = Math.Max(0, (loadTrack.Width * Math.Min(activeJobs, 8)) / 8);
                    };
                    list.Controls.Add(item);
                }
            }
            finally { list.ResumeLayout(true); }
        }

        private void RefreshProductionGrid()
        {
            if (productionGrid == null || productionGrid.IsDisposed || productionTickets == null) return;
            var table = new DataTable();
            table.Columns.Add("PrintOrderId", typeof(int));
            table.Columns.Add("TicketClient", typeof(string));
            table.Columns.Add("Specs", typeof(string));
            table.Columns.Add("Equipment", typeof(string));
            table.Columns.Add("Due", typeof(string));
            table.Columns.Add("Status", typeof(string));
            var search = productionSearch == null ? string.Empty : productionSearch.Text.Trim();
            var equipmentFilter = productionEquipmentFilter == null ? "All Equipment" : Convert.ToString(productionEquipmentFilter.SelectedItem);
            foreach (DataRow source in productionTickets.Rows)
            {
                var status = TextValue(source, "ProductionStatus");
                var equipment = TextValue(source, "EquipmentName");
                var dueDate = source.IsNull("DueDate") ? (DateTime?)null : Convert.ToDateTime(source["DueDate"]);
                if (productionStatusFilter == "Queued" && status != "Queued") continue;
                if (productionStatusFilter == "Printing" && status != "Printing") continue;
                if (productionStatusFilter == "File Hold" && status != "Flagged - File Issue") continue;
                if (productionStatusFilter == "Ready" && status != "Ready for Pickup") continue;
                if (productionDueTodayOnly && (!dueDate.HasValue || dueDate.Value.Date != DateTime.Today)) continue;
                if (!string.IsNullOrWhiteSpace(equipmentFilter) && equipmentFilter != "All Equipment" && equipment != equipmentFilter) continue;
                var specs = TextValue(source, "Specifications");
                var searchable = TextValue(source, "TicketNumber") + " " + TextValue(source, "ClientName") + " " + specs + " " + TextValue(source, "ProductCategory");
                if (!string.IsNullOrWhiteSpace(search) && searchable.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                var printJob = TextValue(source, "ProductCategory") + "\r\n" + TextValue(source, "Quantity") + " pcs · " + specs;
                table.Rows.Add(IntValue(source, "PrintOrderId"), TextValue(source, "TicketNumber") + "\r\n" + TextValue(source, "ClientName"), printJob, string.IsNullOrWhiteSpace(equipment) ? "Unassigned" : equipment, dueDate.HasValue ? dueDate.Value.ToString("h:mm tt") : "Not set", DisplayProductionStatus(status));
            }

            loadingProductionSelection = true;
            try
            {
                productionGrid.DataSource = table;
                UpdateProductionTabCounts();
                var selectedRow = -1;
                foreach (DataGridViewRow row in productionGrid.Rows)
                    if (row.DataBoundItem is DataRowView && Convert.ToInt32(((DataRowView)row.DataBoundItem)["PrintOrderId"]) == selectedProductionTicketId) { selectedRow = row.Index; break; }
                if (selectedRow < 0 && productionGrid.Rows.Count > 0) selectedRow = 0;
                if (selectedRow >= 0)
                {
                    productionGrid.Rows[selectedRow].Selected = true;
                    productionGrid.CurrentCell = productionGrid.Rows[selectedRow].Cells[0];
                    selectedProductionTicketId = Convert.ToInt32(((DataRowView)productionGrid.Rows[selectedRow].DataBoundItem)["PrintOrderId"]);
                }
                else selectedProductionTicketId = 0;
            }
            finally { loadingProductionSelection = false; }
            LoadProductionWorkspaceSelection();
        }

        private void UpdateProductionTabCounts()
        {
            if (productionTabFlow == null || productionTabFlow.IsDisposed || productionTickets == null) return;
            foreach (Control control in productionTabFlow.Controls)
            {
                var button = control as Button;
                if (button == null) continue;
                var tab = Convert.ToString(button.Tag);
                var count = 0;
                foreach (DataRow row in productionTickets.Rows)
                {
                    var status = TextValue(row, "ProductionStatus");
                    if (tab == "All Active" || tab == "Queued" && status == "Queued" || tab == "Printing" && status == "Printing" || tab == "File Hold" && status == "Flagged - File Issue" || tab == "Ready" && status == "Ready for Pickup") count++;
                }
                button.Text = tab + " (" + count.ToString("N0") + ")";
                button.ForeColor = tab == productionStatusFilter ? Blue : Muted;
                button.Invalidate();
            }
        }

        private void UpdateProductionTabStyles()
        {
            if (productionTabFlow == null || productionTabFlow.IsDisposed) return;
            foreach (Control control in productionTabFlow.Controls)
            {
                var button = control as Button;
                if (button == null) continue;
                button.ForeColor = Convert.ToString(button.Tag) == productionStatusFilter ? Blue : Muted;
                button.Invalidate();
            }
        }

        private void ProductionTabButton_Paint(object sender, PaintEventArgs e)
        {
            var button = sender as Button;
            if (button == null || button.IsDisposed || Convert.ToString(button.Tag) != productionStatusFilter) return;
            using (var pen = new Pen(Orange, 2F)) e.Graphics.DrawLine(pen, 8, button.Height - 2, button.Width - 8, button.Height - 2);
        }

        private void ProductionGrid_SelectionChanged(object sender, EventArgs e)
        {
            var currentGrid = sender as DataGridView;
            if (currentGrid == null || currentGrid.IsDisposed || loadingProductionSelection || currentGrid.SelectedRows.Count == 0 || productionTickets == null) return;
            var view = currentGrid.SelectedRows[0].DataBoundItem as DataRowView;
            if (view == null || view.Row == null || view.Row.RowState == DataRowState.Detached) return;
            selectedProductionTicketId = Convert.ToInt32(view["PrintOrderId"]);
            try { LoadProductionWorkspaceSelection(); }
            catch (Exception exception) { MessageBox.Show(this, "The selected ticket workspace could not be loaded. " + exception.Message, "Ticket workspace error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void LoadProductionWorkspaceSelection()
        {
            if (productionWorkspaceTicketLabel == null || productionWorkspaceTicketLabel.IsDisposed || productionTickets == null) return;
            DataRow ticket = null;
            foreach (DataRow row in productionTickets.Rows)
                if (IntValue(row, "PrintOrderId") == selectedProductionTicketId) { ticket = row; break; }
            var hasTicket = ticket != null;
            productionWorkspaceTicketLabel.Text = hasTicket ? TextValue(ticket, "TicketNumber") + " · " + TextValue(ticket, "ClientName") : "Select a ticket from the queue";
            if (productionWorkspaceSpecsLabel != null && !productionWorkspaceSpecsLabel.IsDisposed)
                productionWorkspaceSpecsLabel.Text = hasTicket ? TextValue(ticket, "ProductCategory") + " · " + TextValue(ticket, "Specifications") + Environment.NewLine + TextValue(ticket, "WidthInches") + " × " + TextValue(ticket, "HeightInches") + " in  ·  Qty " + TextValue(ticket, "Quantity") : "Print specifications will appear here.";
            if (productionWorkspaceArtwork != null && !productionWorkspaceArtwork.IsDisposed) productionWorkspaceArtwork.Text = hasTicket ? TextValue(ticket, "ArtworkFilePath") : string.Empty;
            if (productionWorkspaceNotes != null && !productionWorkspaceNotes.IsDisposed) productionWorkspaceNotes.Text = hasTicket ? TextValue(ticket, "ProductionNotes") : string.Empty;
            if (productionWorkspaceEquipment != null && !productionWorkspaceEquipment.IsDisposed)
            {
                productionWorkspaceEquipment.Items.Clear();
                productionWorkspaceEquipment.Items.Add("Unassigned");
                var availableEquipment = repository.GetProductionEquipment(currentStaffUserId);
                foreach (DataRow equipment in availableEquipment.Rows)
                {
                    var name = TextValue(equipment, "MachineName");
                    if (!string.IsNullOrWhiteSpace(name) && !productionWorkspaceEquipment.Items.Contains(name)) productionWorkspaceEquipment.Items.Add(name);
                }
                var currentEquipment = hasTicket ? TextValue(ticket, "EquipmentName") : string.Empty;
                if (!string.IsNullOrWhiteSpace(currentEquipment) && !productionWorkspaceEquipment.Items.Contains(currentEquipment)) productionWorkspaceEquipment.Items.Add(currentEquipment);
                productionWorkspaceEquipment.SelectedItem = string.IsNullOrWhiteSpace(currentEquipment) ? "Unassigned" : currentEquipment;
                productionWorkspaceEquipment.Enabled = hasTicket;
            }
            if (productionWorkspaceStatus != null && !productionWorkspaceStatus.IsDisposed)
            {
                var currentStatus = hasTicket ? DisplayProductionStatus(TextValue(ticket, "ProductionStatus")) : "Queued";
                productionWorkspaceStatus.SelectedItem = productionWorkspaceStatus.Items.Contains(currentStatus) ? currentStatus : "Queued";
                productionWorkspaceStatus.Enabled = hasTicket;
            }
            if (productionWorkspaceStatusPill != null && !productionWorkspaceStatusPill.IsDisposed)
            {
                var status = hasTicket ? DisplayProductionStatus(TextValue(ticket, "ProductionStatus")) : "No ticket";
                productionWorkspaceStatusPill.Text = status;
                SetProductionPillColors(productionWorkspaceStatusPill, status);
            }
            if (productionWorkspaceArtwork != null && !productionWorkspaceArtwork.IsDisposed) productionWorkspaceArtwork.Enabled = hasTicket;
            if (productionWorkspaceNotes != null && !productionWorkspaceNotes.IsDisposed) productionWorkspaceNotes.Enabled = hasTicket;
        }

        private void BuildProductionTicketWorkspace(Panel body)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 12, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 19F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            var ticketHeader = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(12, 0, 10, 0), BorderStyle = BorderStyle.FixedSingle };
            productionWorkspaceTicketLabel = new Label { Text = "Select a ticket from the queue", Dock = DockStyle.Fill, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 0, 88, 0) };
            productionWorkspaceStatusPill = new StatusPill("No ticket", Color.FromArgb(241, 245, 249), Muted) { Size = new Size(82, 22), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 8), Font = new Font("Segoe UI", 7F, FontStyle.Bold) };
            ticketHeader.Controls.Add(productionWorkspaceTicketLabel);
            ticketHeader.Controls.Add(productionWorkspaceStatusPill);
            ticketHeader.Resize += delegate { if (!productionWorkspaceStatusPill.IsDisposed) productionWorkspaceStatusPill.Left = ticketHeader.ClientSize.Width - productionWorkspaceStatusPill.Width; };
            layout.Controls.Add(ticketHeader, 0, 0);
            layout.Controls.Add(ProductionFieldLabel("PRINT SPECS"), 0, 1);
            productionWorkspaceSpecsLabel = new Label { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            layout.Controls.Add(productionWorkspaceSpecsLabel, 0, 2);
            layout.Controls.Add(ProductionFieldLabel("DESIGN FILE"), 0, 3);
            var fileRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty };
            fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8F));
            fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64F));
            fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8F));
            fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
            var artworkInput = new Panel { Dock = DockStyle.Fill, Height = 36, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Margin = Padding.Empty };
            productionWorkspaceArtwork = new TextBox { Location = new Point(10, 8), Width = 100, MaxLength = 300, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.None, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Margin = Padding.Empty };
            SetPlaceholder(productionWorkspaceArtwork, "Artwork file path...");
            artworkInput.Controls.Add(productionWorkspaceArtwork);
            artworkInput.Resize += delegate
            {
                if (!productionWorkspaceArtwork.IsDisposed) productionWorkspaceArtwork.Width = Math.Max(0, artworkInput.ClientSize.Width - 20);
            };
            var viewFile = ActionButton("View", false); viewFile.Dock = DockStyle.Fill; viewFile.FlatStyle = FlatStyle.Flat; viewFile.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225); viewFile.Margin = Padding.Empty; viewFile.Click += delegate { ViewProductionArtwork(); };
            var attachFile = ActionButton("Attach", false); attachFile.Dock = DockStyle.Fill; attachFile.FlatStyle = FlatStyle.Flat; attachFile.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225); attachFile.Margin = Padding.Empty; attachFile.Click += delegate { BrowseProductionArtwork(productionWorkspaceArtwork, this); };
            fileRow.Controls.Add(artworkInput, 0, 0);
            fileRow.Controls.Add(viewFile, 2, 0);
            fileRow.Controls.Add(attachFile, 4, 0);
            layout.Controls.Add(fileRow, 0, 4);
            layout.Controls.Add(ProductionFieldLabel("ASSIGN PRINT EQUIPMENT"), 0, 5);
            productionWorkspaceEquipment = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            layout.Controls.Add(productionWorkspaceEquipment, 0, 6);
            layout.Controls.Add(ProductionFieldLabel("PRODUCTION STATUS"), 0, 7);
            productionWorkspaceStatus = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty };
            productionWorkspaceStatus.Items.AddRange(new object[] { "Queued", "Printing", "On Hold", "Ready for Pickup" });
            layout.Controls.Add(productionWorkspaceStatus, 0, 8);
            layout.Controls.Add(ProductionFieldLabel("NOTES / FILE ISSUE REASON"), 0, 9);
            productionWorkspaceNotes = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle, Margin = Padding.Empty };
            SetPlaceholder(productionWorkspaceNotes, "Add production notes; a reason is required for file holds...");
            layout.Controls.Add(productionWorkspaceNotes, 0, 10);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
            var flag = ActionButton("Flag File Issue", false); flag.UseMnemonic = false; flag.Height = 36; flag.Dock = DockStyle.Fill; flag.Margin = new Padding(0, 2, 6, 0); flag.ForeColor = Color.FromArgb(185, 28, 28); flag.FlatAppearance.BorderColor = Color.FromArgb(248, 180, 180); flag.Click += delegate { SaveProductionTicket("Flagged - File Issue", false); };
            var save = ActionButton("Save & Email Client", true); save.UseMnemonic = false; save.Height = 36; save.Dock = DockStyle.Fill; save.Margin = new Padding(0, 2, 0, 0); save.Click += delegate { SaveProductionTicket(null, true); };
            actions.Controls.Add(flag, 0, 0); actions.Controls.Add(save, 1, 0);
            layout.Controls.Add(actions, 0, 11);
            body.Controls.Add(layout);
            LoadProductionWorkspaceSelection();
        }

        private static Label ProductionFieldLabel(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false };
        }

        private void BrowseProductionArtwork(TextBox target, IWin32Window owner)
        {
            if (target == null || target.IsDisposed) return;
            using (var picker = new OpenFileDialog { Title = "Select artwork file", Filter = "Artwork files|*.pdf;*.ai;*.eps;*.svg;*.png;*.jpg;*.jpeg;*.tif;*.tiff|All files|*.*", CheckFileExists = true })
                if (picker.ShowDialog(owner) == DialogResult.OK) target.Text = picker.FileName;
        }

        private void ViewProductionArtwork()
        {
            if (productionWorkspaceArtwork == null || productionWorkspaceArtwork.IsDisposed || string.IsNullOrWhiteSpace(productionWorkspaceArtwork.Text))
            {
                MessageBox.Show(this, "Attach or enter an artwork file path first.", "Design file", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!File.Exists(productionWorkspaceArtwork.Text.Trim()))
            {
                MessageBox.Show(this, "The artwork file could not be found at the entered path.", "Design file", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try { Process.Start(new ProcessStartInfo(productionWorkspaceArtwork.Text.Trim()) { UseShellExecute = true }); }
            catch (Exception exception) { MessageBox.Show(this, "The artwork file could not be opened. " + exception.Message, "Design file error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void SaveProductionTicket(string forcedStatus, bool emailCustomer)
        {
            if (selectedProductionTicketId <= 0 || productionWorkspaceStatus == null || productionWorkspaceStatus.IsDisposed || productionWorkspaceEquipment == null || productionWorkspaceEquipment.IsDisposed || productionWorkspaceArtwork == null || productionWorkspaceArtwork.IsDisposed || productionWorkspaceNotes == null || productionWorkspaceNotes.IsDisposed) return;
            var selectedStatus = forcedStatus ?? (productionWorkspaceStatus.SelectedItem == null ? string.Empty : Convert.ToString(productionWorkspaceStatus.SelectedItem));
            if (selectedStatus == "On Hold") selectedStatus = "Flagged - File Issue";
            if (string.IsNullOrWhiteSpace(selectedStatus))
            {
                MessageBox.Show(this, "Select a production status.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (selectedStatus == "Flagged - File Issue" && string.IsNullOrWhiteSpace(productionWorkspaceNotes.Text))
            {
                MessageBox.Show(this, "Enter the artwork issue reason before placing this ticket on hold.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                productionWorkspaceNotes.Focus();
                return;
            }
            var ticket = FindProductionTicket(selectedProductionTicketId);
            if (ticket == null) return;
            var ticketNumber = TextValue(ticket, "TicketNumber");
            var prompt = emailCustomer ? "Save the production changes and open the email composer for " + ticketNumber + "?" : "Place ticket " + ticketNumber + " on hold and log the file issue?";
            if (MessageBox.Show(this, prompt, "Confirm ticket update", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var equipment = Convert.ToString(productionWorkspaceEquipment.SelectedItem);
                var wasReady = string.Equals(TextValue(ticket, "ProductionStatus"), "Ready for Pickup", StringComparison.OrdinalIgnoreCase);
                repository.UpdateProductionTicket(selectedProductionTicketId, equipment == "Unassigned" ? string.Empty : equipment, selectedStatus, productionWorkspaceArtwork.Text, productionWorkspaceNotes.Text, currentStaffUserId);
                ReloadProductionData(selectedProductionTicketId);
                if (selectedStatus == "Ready for Pickup" && !wasReady)
                {
                    var email = TextValue(ticket, "ClientEmail");
                    if (string.IsNullOrWhiteSpace(email))
                    {
                        MessageBox.Show(this, "The ticket is ready, but the client has no email address for the pickup notice.", "Pickup email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    else
                    {
                        var subject = "Your print order is ready for pickup";
                        var message = "Hello " + TextValue(ticket, "ClientName") + ", your print order " + ticketNumber + " is ready for pickup. Please contact our team to arrange collection.";
                        var result = new EmailNotificationService(repository).SendCustomerEmail(selectedProductionTicketId, email, subject, message, username, currentStaffUserId, true);
                        if (!result.Delivered) MessageBox.Show(this, "The ticket is ready. The pickup email was logged, but SMTP delivery is unavailable.", "Pickup email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else if (emailCustomer && selectedStatus != "Ready for Pickup") ShowProductionNotificationDialog(selectedProductionTicketId);
            }
            catch (Exception exception) { MessageBox.Show(this, "The production ticket could not be saved. " + exception.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private DataRow FindProductionTicket(int id)
        {
            if (productionTickets == null) return null;
            foreach (DataRow row in productionTickets.Rows)
                if (IntValue(row, "PrintOrderId") == id) return row;
            return null;
        }

        private void ReloadProductionData(int selectedTicketId)
        {
            LoadProductionData();
            selectedProductionTicketId = selectedTicketId;
            if (productionGrid != null && !productionGrid.IsDisposed) RefreshProductionGrid();
            if (productionDashboardGrid != null && !productionDashboardGrid.IsDisposed) RefreshProductionDashboard();
            if (productionHoldGrid != null && !productionHoldGrid.IsDisposed) RefreshProductionHoldsAndEquipment();
            LoadProductionWorkspaceSelection();
        }

        private void RefreshProductionHoldsAndEquipment()
        {
            if (productionTickets == null) return;
            if (productionHoldGrid != null && !productionHoldGrid.IsDisposed)
            {
                var holds = new DataTable();
                holds.Columns.Add("PrintOrderId", typeof(int));
                holds.Columns.Add("Ticket", typeof(string));
                holds.Columns.Add("Client", typeof(string));
                holds.Columns.Add("Reason", typeof(string));
                holds.Columns.Add("Due", typeof(string));
                foreach (DataRow row in productionTickets.Rows)
                {
                    if (TextValue(row, "ProductionStatus") != "Flagged - File Issue") continue;
                    var due = row.IsNull("DueDate") ? (DateTime?)null : Convert.ToDateTime(row["DueDate"]);
                    holds.Rows.Add(IntValue(row, "PrintOrderId"), TextValue(row, "TicketNumber"), TextValue(row, "ClientName"), TextValue(row, "HoldReason"), due.HasValue ? due.Value.ToString("dd MMM yyyy") : "Not set");
                }
                productionHoldGrid.DataSource = holds;
            }
            PopulateProductionEquipmentList(productionLoadEquipmentList, productionEquipmentRows);
        }

        private void ProductionGrid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var currentGrid = sender as DataGridView;
            if (currentGrid == null || currentGrid.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex >= currentGrid.Rows.Count || e.ColumnIndex >= currentGrid.Columns.Count) return;
            if (currentGrid.Rows[e.RowIndex].IsNewRow || currentGrid.Rows[e.RowIndex].DataBoundItem == null) return;
            var view = currentGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null || view.Row == null || view.Row.RowState == DataRowState.Detached) return;
            var id = Convert.ToInt32(view["PrintOrderId"]);
            if (currentGrid == productionDashboardGrid && currentGrid.Columns[e.ColumnIndex].Name == "Open") OpenProductionTicketInQueue(id);
            else if (currentGrid == productionGrid && currentGrid.Columns[e.ColumnIndex].Name == "Open")
            {
                selectedProductionTicketId = id;
                LoadProductionWorkspaceSelection();
            }
            else if (currentGrid == productionHoldGrid && currentGrid.Columns[e.ColumnIndex].Name == "Resolve") ResolveProductionHold(id);
        }

        private void ProductionGrid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var currentGrid = sender as DataGridView;
            if (currentGrid == null || currentGrid.IsDisposed || e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= currentGrid.Columns.Count) return;
            var columnName = currentGrid.Columns[e.ColumnIndex].Name;
            if ((currentGrid == productionDashboardGrid || currentGrid == productionGrid) && columnName == "Open" || currentGrid == productionHoldGrid && columnName == "Resolve")
            {
                var selected = (e.State & DataGridViewElementStates.Selected) != 0;
                var rowSurface = selected ? ColorTranslator.FromHtml("#EFF6FF") : e.RowIndex % 2 == 1 ? ColorTranslator.FromHtml("#F8FAFC") : Color.White;
                using (var backgroundBrush = new SolidBrush(rowSurface)) e.Graphics.FillRectangle(backgroundBrush, e.CellBounds);
                using (var dividerBrush = new SolidBrush(ColorTranslator.FromHtml("#E2E8F0")))
                    e.Graphics.FillRectangle(dividerBrush, e.CellBounds.X, e.CellBounds.Bottom - 1, e.CellBounds.Width, 1);
                var buttonText = Convert.ToString(currentGrid.Columns[e.ColumnIndex].Tag);
                var buttonBounds = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - 88) / 2, e.CellBounds.Y + (e.CellBounds.Height - 30) / 2, 88, 30);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(buttonBounds, 6))
                using (var brush = new SolidBrush(Orange)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, buttonText, font, buttonBounds, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                e.Handled = true;
                return;
            }
            if (columnName != "Status") return;
            e.PaintBackground(e.CellBounds, true);
            var status = Convert.ToString(e.FormattedValue);
            var fill = ColorTranslator.FromHtml("#DCFCE7");
            var fore = ColorTranslator.FromHtml("#15803D");
            if (status == "Printing") { fill = ColorTranslator.FromHtml("#DBEAFE"); fore = ColorTranslator.FromHtml("#1D4ED8"); }
            else if (status == "On Hold" || status == "Flagged - File Issue") { fill = ColorTranslator.FromHtml("#FEE2E2"); fore = ColorTranslator.FromHtml("#B91C1C"); }
            else if (status == "Queued") { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#B45309"); }
            else if (currentGrid == productionNotificationsGrid && status != "Sent") { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#B45309"); }
            var pillBounds = new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + Math.Max(4, (e.CellBounds.Height - 22) / 2), Math.Max(1, e.CellBounds.Width - 10), 22);
            using (var font = new Font("Segoe UI", 7.2F, FontStyle.Bold)) PrintCraftCrm.UI.SaaSThemeHelper.DrawStatusPill(e.Graphics, pillBounds, status, font, fill, fore);
            e.Handled = true;
        }

        private void OpenProductionTicketInQueue(int ticketId)
        {
            foreach (var button in navigationButtons)
                if (!button.IsDisposed && button.Text == "Job Queue & Tickets")
                {
                    if (activeNavButton != null) activeNavButton.Invalidate();
                    activeNavButton = button;
                    activeNavButton.Invalidate();
                    break;
                }
            try { ShowProductionTickets(ticketId); }
            catch (Exception exception) { MessageBox.Show(this, "The selected ticket could not be opened. " + exception.Message, "Ticket workspace error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ResolveProductionHold(int id)
        {
            var ticket = FindProductionTicket(id);
            if (ticket == null) return;
            using (var dialog = new Form { Text = "Resolve file hold", ClientSize = new Size(560, 424), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Canvas, Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(22), Margin = new Padding(10) };
                var title = new Label { Text = "Resolve file hold", AutoSize = true, Location = new Point(12, 12), ForeColor = Navy, Font = new Font("Segoe UI", 13F, FontStyle.Bold) };
                card.Controls.Add(title);
                var close = ActionButton("×", false); close.UseMnemonic = false; close.Location = new Point(486, 6); close.Size = new Size(32, 30); close.Click += delegate { dialog.Close(); }; card.Controls.Add(close);
                var ticketStrip = new RoundedPanel { Location = new Point(12, 48), Size = new Size(506, 54), Radius = 8, BackColor = ColorTranslator.FromHtml("#EFF6FF"), BorderColor = ColorTranslator.FromHtml("#DBEAFE") };
                ticketStrip.Controls.Add(new Label { Text = TextValue(ticket, "TicketNumber") + " · " + TextValue(ticket, "ClientName"), Location = new Point(12, 7), Size = new Size(480, 19), ForeColor = Blue, Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true });
                ticketStrip.Controls.Add(new Label { Text = TextValue(ticket, "ProductCategory") + " · " + TextValue(ticket, "Quantity") + " pcs · Due " + (ticket.IsNull("DueDate") ? "not set" : Convert.ToDateTime(ticket["DueDate"]).ToString("dd MMM, h:mm tt")), Location = new Point(12, 28), Size = new Size(480, 16), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F), AutoEllipsis = true });
                card.Controls.Add(ticketStrip);
                var issue = new RoundedPanel { Location = new Point(12, 112), Size = new Size(506, 70), Radius = 8, BackColor = ColorTranslator.FromHtml("#FEF2F2"), BorderColor = ColorTranslator.FromHtml("#FECACA") };
                issue.Controls.Add(new Label { Text = "REPORTED ARTWORK ISSUE", Location = new Point(12, 8), Size = new Size(470, 16), ForeColor = ColorTranslator.FromHtml("#B91C1C"), Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
                issue.Controls.Add(new Label { Text = TextValue(ticket, "HoldReason"), Location = new Point(12, 28), Size = new Size(470, 32), ForeColor = ColorTranslator.FromHtml("#991B1B"), Font = new Font("Segoe UI", 8F), AutoEllipsis = true });
                card.Controls.Add(issue);
                card.Controls.Add(new Label { Text = "CORRECTED DESIGN FILE", AutoSize = true, Location = new Point(12, 192), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                var artwork = new TextBox { Location = new Point(12, 213), Size = new Size(390, 36), MaxLength = 1000, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle, Text = TextValue(ticket, "ArtworkFilePath") };
                SetPlaceholder(artwork, "Corrected artwork file path...");
                card.Controls.Add(artwork);
                var browse = ActionButton("Browse...", false); browse.Location = new Point(410, 213); browse.Size = new Size(108, 36); browse.Click += delegate { BrowseProductionArtwork(artwork, dialog); }; card.Controls.Add(browse);
                card.Controls.Add(new Label { Text = "RESOLUTION NOTE", AutoSize = true, Location = new Point(12, 264), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                var resolutionNote = new TextBox { Location = new Point(12, 285), Size = new Size(506, 48), Multiline = true, MaxLength = 1000, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle };
                SetPlaceholder(resolutionNote, "Document what was corrected before resuming production...");
                card.Controls.Add(resolutionNote);
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(280, 354); cancel.Size = new Size(90, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(cancel);
                var resolve = ActionButton("Re-attach & Resume", true); resolve.UseMnemonic = false; resolve.Location = new Point(378, 354); resolve.Size = new Size(140, 36);
                resolve.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(artwork.Text) || !File.Exists(artwork.Text.Trim()))
                    {
                        MessageBox.Show(dialog, "Select an existing corrected artwork file before resolving this hold.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (string.IsNullOrWhiteSpace(resolutionNote.Text))
                    {
                        MessageBox.Show(dialog, "Enter a brief resolution note before resuming this ticket.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        resolutionNote.Focus();
                        return;
                    }
                    if (MessageBox.Show(dialog, "Attach the corrected artwork and return ticket " + TextValue(ticket, "TicketNumber") + " to the queue?", "Confirm hold resolution", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        repository.UpdateProductionTicket(id, TextValue(ticket, "EquipmentName"), "Queued", artwork.Text, resolutionNote.Text.Trim(), currentStaffUserId);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, "The file hold could not be resolved. " + exception.Message, "Resolve error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                card.Controls.Add(resolve);
                dialog.Controls.Add(card);
                dialog.CancelButton = cancel;
                if (dialog.ShowDialog(this) == DialogResult.OK) ReloadProductionData(id);
            }
        }

        private void RefreshProductionNotifications()
        {
            if (productionNotificationsGrid == null || productionNotificationsGrid.IsDisposed) return;
            var search = productionNotificationSearch == null ? string.Empty : productionNotificationSearch.Text.Trim();
            var notifications = repository.GetProductionNotifications(currentStaffUserId, search);
            var table = new DataTable();
            table.Columns.Add("NotificationId", typeof(int));
            table.Columns.Add("Ticket", typeof(string));
            table.Columns.Add("Client", typeof(string));
            table.Columns.Add("RecipientEmail", typeof(string));
            table.Columns.Add("Subject", typeof(string));
            table.Columns.Add("SentBy", typeof(string));
            table.Columns.Add("SentDate", typeof(string));
            table.Columns.Add("Status", typeof(string));
            foreach (DataRow row in notifications.Rows)
            {
                var subject = TextValue(row, "Subject");
                var message = TextValue(row, "Message");
                table.Rows.Add(IntValue(row, "NotificationId"), TextValue(row, "TicketNumber"), TextValue(row, "ClientName"), TextValue(row, "RecipientEmail"), string.IsNullOrWhiteSpace(subject) ? message : subject, TextValue(row, "SentBy"), row.IsNull("SentAt") ? "Not available" : Convert.ToDateTime(row["SentAt"]).ToLocalTime().ToString("dd MMM yyyy  h:mm tt"), TextValue(row, "DeliveryStatus"));
            }
            productionNotificationsGrid.DataSource = table;
        }

        private void ShowProductionNotificationDialog(int selectedPrintOrderId = 0)
        {
            if (productionTickets == null || productionTickets.Rows.Count == 0)
            {
                MessageBox.Show(this, "There are no active tickets to email.", "Customer email", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new Form { Text = "Send Customer Email Notification", ClientSize = new Size(560, 540), FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(226, 232, 240), Font = new Font("Segoe UI", 9F), ShowInTaskbar = false })
            {
                var card = new Panel { Location = new Point(10, 10), Size = new Size(540, 520), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var header = new Panel { Location = new Point(16, 10), Size = new Size(506, 36), BackColor = Color.White };
                header.Controls.Add(new Label { Text = "Send Customer Email Notification", AutoSize = true, Location = new Point(0, 7), ForeColor = Navy, Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
                var close = ActionButton("×", false); close.UseMnemonic = false; close.Location = new Point(472, 0); close.Size = new Size(34, 32); close.Click += delegate { dialog.Close(); }; header.Controls.Add(close);
                card.Controls.Add(header);

                var context = new Panel { Location = new Point(16, 52), Size = new Size(506, 118), BackColor = Canvas, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(12) };
                context.Controls.Add(new Label { Text = "SELECT TICKET", AutoSize = true, Location = new Point(10, 8), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                productionNotificationTicket = new ComboBox { Location = new Point(10, 26), Size = new Size(462, 32), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) };
                var options = new DataTable(); options.Columns.Add("PrintOrderId", typeof(int)); options.Columns.Add("Display", typeof(string)); options.Columns.Add("ClientEmail", typeof(string));
                foreach (DataRow row in productionTickets.Rows) options.Rows.Add(IntValue(row, "PrintOrderId"), TextValue(row, "TicketNumber") + " · " + TextValue(row, "ClientName"), TextValue(row, "ClientEmail"));
                productionNotificationTicket.DataSource = options; productionNotificationTicket.DisplayMember = "Display"; productionNotificationTicket.ValueMember = "PrintOrderId";
                context.Controls.Add(productionNotificationTicket);
                context.Controls.Add(new Label { Text = "RECIPIENT EMAIL", AutoSize = true, Location = new Point(10, 62), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                var recipient = new TextBox { Location = new Point(10, 80), Size = new Size(462, 30), MaxLength = 150, Font = new Font("Segoe UI", 8.5F), BorderStyle = BorderStyle.FixedSingle };
                SetPlaceholder(recipient, "Customer email address...");
                context.Controls.Add(recipient);
                card.Controls.Add(context);

                card.Controls.Add(new Label { Text = "QUICK EMAIL TEMPLATES", AutoSize = true, Location = new Point(16, 178), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                var subject = new TextBox { Location = new Point(16, 250), Size = new Size(506, 36), MaxLength = 150, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
                SetPlaceholder(subject, "Email subject...");
                card.Controls.Add(new Label { Text = "EMAIL SUBJECT", AutoSize = true, Location = new Point(16, 230), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                card.Controls.Add(subject);
                productionNotificationMessage = new TextBox { Location = new Point(16, 314), Size = new Size(506, 104), Multiline = true, MaxLength = 4000, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
                SetPlaceholder(productionNotificationMessage, "Write the customer email...");
                card.Controls.Add(new Label { Text = "EMAIL MESSAGE", AutoSize = true, Location = new Point(16, 294), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) });
                card.Controls.Add(productionNotificationMessage);
                var recordLog = new CheckBox { Text = "Record in Customer Email Log & Audit Trail", Checked = true, AutoSize = true, Location = new Point(16, 426), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F), UseMnemonic = false };
                card.Controls.Add(recordLog);

                var templates = new[]
                {
                    new[] { "Order Ready for Pickup", "Your print order is ready for pickup", "Hello {client}, your print order {ticket} is ready for pickup. Please contact our team to arrange collection." },
                    new[] { "Printing in Progress", "Your print order is in progress", "Hello {client}, your print order {ticket} is now in production. We will email you when it is ready." },
                    new[] { "Artwork Issue — Action Needed", "Action needed: artwork issue", "Hello {client}, we need an updated artwork file for print order {ticket}. Please contact our team so production can continue." }
                };
                for (var index = 0; index < templates.Length; index++)
                {
                    var template = templates[index];
                    var chip = ActionButton(template[0], false); chip.UseMnemonic = false; chip.Font = new Font("Segoe UI", 7F, FontStyle.Bold); chip.Location = new Point(16 + index * 168, 196); chip.Size = new Size(160, 28);
                    chip.Click += delegate
                    {
                        var selected = productionNotificationTicket.SelectedItem as DataRowView;
                        var client = selected == null ? "customer" : Convert.ToString(selected["Display"]).Split(new[] { " · " }, StringSplitOptions.None).Length > 1 ? Convert.ToString(selected["Display"]).Split(new[] { " · " }, StringSplitOptions.None)[1] : "customer";
                        var ticketCode = selected == null ? "your order" : Convert.ToString(selected["Display"]).Split(new[] { " · " }, StringSplitOptions.None)[0];
                        subject.Text = template[1];
                        productionNotificationMessage.Text = template[2].Replace("{client}", client).Replace("{ticket}", ticketCode);
                    };
                    card.Controls.Add(chip);
                }

                var cancel = ActionButton("Cancel", false); cancel.UseMnemonic = false; cancel.Location = new Point(324, 466); cancel.Size = new Size(90, 36); cancel.DialogResult = DialogResult.Cancel; card.Controls.Add(cancel);
                var send = ActionButton("Send Email Now", true); send.UseMnemonic = false; send.Location = new Point(422, 466); send.Size = new Size(100, 36);
                send.Click += delegate
                {
                    if (productionNotificationTicket.SelectedValue == null || productionNotificationTicket.SelectedValue is DataRowView || string.IsNullOrWhiteSpace(recipient.Text) || !Regex.IsMatch(recipient.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant) || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(productionNotificationMessage.Text))
                    {
                        MessageBox.Show(dialog, "Select a ticket and provide a valid recipient email, subject, and message.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var ticketId = Convert.ToInt32(productionNotificationTicket.SelectedValue);
                    if (MessageBox.Show(dialog, "Send this email to " + recipient.Text.Trim() + " and save its delivery status?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        var result = new EmailNotificationService(repository).SendCustomerEmail(ticketId, recipient.Text.Trim(), subject.Text, productionNotificationMessage.Text, username, currentStaffUserId, recordLog.Checked);
                        MessageBox.Show(dialog, result.Delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo).", result.Delivered ? "Email sent" : "Email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, "The customer email could not be processed. " + exception.Message, "Email error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                card.Controls.Add(send);
                dialog.Controls.Add(card);
                dialog.AcceptButton = send;
                dialog.CancelButton = cancel;
                productionNotificationTicket.SelectedIndexChanged += delegate
                {
                    var selected = productionNotificationTicket.SelectedItem as DataRowView;
                    if (selected != null) recipient.Text = Convert.ToString(selected["ClientEmail"]);
                };
                if (selectedPrintOrderId > 0) productionNotificationTicket.SelectedValue = selectedPrintOrderId;
                else if (productionNotificationTicket.Items.Count > 0) productionNotificationTicket.SelectedIndex = 0;
                var initialSelection = productionNotificationTicket.SelectedItem as DataRowView;
                if (initialSelection != null) recipient.Text = Convert.ToString(initialSelection["ClientEmail"]);
                DialogResult resultCode;
                resultCode = dialog.ShowDialog(this);
                if (resultCode == DialogResult.OK && productionNotificationsGrid != null && !productionNotificationsGrid.IsDisposed) RefreshProductionNotifications();
                productionNotificationTicket = null;
                productionNotificationMessage = null;
            }
        }

        private static string DisplayProductionStatus(string status)
        {
            return status == "Flagged - File Issue" ? "On Hold" : status;
        }

        private static void SetProductionPillColors(StatusPill pill, string status)
        {
            if (pill == null || pill.IsDisposed) return;
            if (status == "Printing") pill.SetColors(ColorTranslator.FromHtml("#DBEAFE"), ColorTranslator.FromHtml("#1D4ED8"));
            else if (status == "On Hold" || status == "Flagged - File Issue" || status == "Maintenance" || status == "Down") pill.SetColors(ColorTranslator.FromHtml("#FEE2E2"), ColorTranslator.FromHtml("#B91C1C"));
            else if (status == "Queued" || status == "Pending") pill.SetColors(ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309"));
            else pill.SetColors(ColorTranslator.FromHtml("#DCFCE7"), ColorTranslator.FromHtml("#15803D"));
        }

        private void ShowDashboard()
        {
            ClearPage("Dashboard");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Canvas, Padding = Padding.Empty, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 116F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(0, 0, 0, 6) };
            heading.Controls.Add(new Label { Text = "WORKSPACE  /  DASHBOARD", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            heading.Controls.Add(new Label { Text = "Front Desk Overview", AutoSize = true, Location = new Point(0, 19), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            layout.Controls.Add(heading, 0, 0);

            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Padding = Padding.Empty, Margin = Padding.Empty };
            for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var orders = repository.GetAllOrders();
            var readyForPickup = CountMatching(orders, "Status", "Ready for Pickup");
            var payments = repository.GetAllPayments();
            var pendingPayments = 0;
            var todaysRevenue = 0m;
            foreach (DataRow payment in payments.Rows)
            {
                if (IsInvoiceArchived(payment)) continue;
                var balance = DecimalValue(payment, "BalanceRemaining");
                var status = TextValue(payment, "PaymentStatus");
                if (balance > 0m || status == "Partial" || status == "Pending" || status == "Unpaid") pendingPayments++;
                if (!payment.IsNull("CreatedAt") && Convert.ToDateTime(payment["CreatedAt"]).Date == DateTime.Today) todaysRevenue += DecimalValue(payment, "AmountPaid");
            }
            metrics.Controls.Add(DashboardMetric("Active Tickets", repository.ActiveOrders().ToString("N0"), "In production or queued", "▣", Blue, delegate { NavigateToWorkspace("Print Orders"); SetOrderStatusFilter("All orders"); }), 0, 0);
            metrics.Controls.Add(DashboardMetric("Pending Payments", pendingPayments.ToString("N0"), "Unpaid or partially paid", "PHP", Orange, delegate { NavigateToWorkspace("Invoices & Payments"); SelectInvoiceStatusTab("Unpaid / Partial"); }), 1, 0);
            metrics.Controls.Add(DashboardMetric("Ready for Pickup", readyForPickup.ToString("N0"), "Notify clients to collect", "◷", Blue, delegate { NavigateToWorkspace("Print Orders"); SetOrderStatusFilter("Ready"); }), 2, 0);
            metrics.Controls.Add(DashboardMetric("Today's Revenue", Php(todaysRevenue), "Payments received today", string.Empty, Blue, delegate { NavigateToWorkspace("Invoices & Payments"); SelectInvoiceStatusTab("Paid Today"); }), 3, 0);
            layout.Controls.Add(metrics, 0, 1);

            var middle = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Padding = new Padding(0, 14, 0, 8), Margin = Padding.Empty };
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            middle.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            middle.Controls.Add(DashboardOrdersCard(orders), 0, 0);
            middle.Controls.Add(DashboardQuickActions(), 1, 0);
            layout.Controls.Add(middle, 0, 2);

            var lower = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Padding = new Padding(0, 8, 0, 0), Margin = Padding.Empty };
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            lower.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            lower.Controls.Add(DashboardActivityCard(), 0, 0);
            lower.Controls.Add(DashboardAttentionCard(), 1, 0);
            layout.Controls.Add(lower, 0, 3);
            contentPanel.Controls.Add(layout);
        }

        private Control DashboardMetric(string title, string value, string detail, string icon, Color accent, Action navigate)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14), Cursor = Cursors.Hand };
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(18, 14), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, UseCompatibleTextRendering = false, UseMnemonic = false, Cursor = Cursors.Hand });
            var valueLabel = new Label { Text = value, AutoSize = true, Location = new Point(18, 40), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", value.Length > 10 ? 13F : 19F, FontStyle.Bold), BackColor = Color.Transparent, UseCompatibleTextRendering = false, UseMnemonic = false, Cursor = Cursors.Hand };
            card.Controls.Add(valueLabel);
            card.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(18, 82), ForeColor = accent == Orange ? Orange : Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, UseCompatibleTextRendering = false, UseMnemonic = false, Cursor = Cursors.Hand });
            var status = title == "Open inquiries" ? "Pending" : title == "Active print orders" ? "In Progress" : title == "Ready for pickup" ? "Complete" : "Complete";
            AddKpiBadge(card, status);
            if (!string.IsNullOrEmpty(icon)) card.Controls.Add(new Label { Text = icon, AutoSize = true, Location = new Point(18, 60), ForeColor = Blue, Font = new Font("Segoe UI Symbol", 9F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false });
            MakeKpiCardClickable(card, navigate);
            return card;
        }

        private Control DashboardOrdersCard(DataTable data)
        {
            var card = DashboardCard("Today's order queue", "Due today and ready for collection", "View all orders  →", ShowOrders);
            var body = (TableLayoutPanel)card.Tag;
            var ordersGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 30, RowTemplate = { Height = 34 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Order", DataPropertyName = "TicketNumber", HeaderText = "ORDER", FillWeight = 80, MinimumWidth = 72 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Client", DataPropertyName = "ClientName", HeaderText = "CLIENT", FillWeight = 95, MinimumWidth = 78 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Job", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 105, MinimumWidth = 85 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 90, MinimumWidth = 80 });
            ordersGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Date", DataPropertyName = "CreatedAt", HeaderText = "CREATED", FillWeight = 85, MinimumWidth = 76, DefaultCellStyle = { Format = "dd MMM" } });
            var activeOrders = data.Clone();
            foreach (DataRow row in data.Rows) if (!IsOrderArchived(row)) activeOrders.ImportRow(row);
            ordersGrid.DataSource = FirstRows(activeOrders, 4);
            StyleGrid(ordersGrid, false);
            AddDetailsActionColumn(ordersGrid, "DashboardDetails", "View order →", "Order details");
            ordersGrid.CellClick += delegate(object sender, DataGridViewCellEventArgs e) { HandleDetailsActionClick(ordersGrid, "DashboardDetails", "Order details", e); };
            body.Controls.Add(ordersGrid, 0, 1);
            return card;
        }

        private Control DashboardQuickActions()
        {
            var card = DashboardCard("Quick actions", "Keep the front desk moving", null, null);
            var body = (TableLayoutPanel)card.Tag;
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(0, 2, 0, 0) };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (var i = 0; i < 3; i++) actions.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
            actions.Controls.Add(DashboardAction("▣", "Create a print order", "Start a new job for a client", ShowOrders), 0, 0);
            actions.Controls.Add(DashboardAction("♙", "Add a client", "Keep customer details in one place", ShowClients), 0, 1);
            actions.Controls.Add(DashboardAction("▤", "Record a payment", "Log a deposit or settle an invoice", ShowPayments), 0, 2);
            body.Controls.Add(actions, 0, 1);
            return card;
        }

        private Control DashboardAction(string icon, string title, string detail, Action navigate)
        {
            var action = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 0, 7), Cursor = Cursors.Hand };
            action.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = RoundedPath(new Rectangle(0, 0, Math.Max(1, action.Width - 1), Math.Max(1, action.Height - 1)), 7))
                using (var pen = new Pen(Border)) e.Graphics.DrawPath(pen, path);
            };
            action.Controls.Add(new Label { Text = icon, AutoSize = true, Location = new Point(10, 8), ForeColor = Blue, Font = new Font("Segoe UI Symbol", 12F, FontStyle.Bold), Cursor = Cursors.Hand });
            action.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(38, 6), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 8F, FontStyle.Bold), Cursor = Cursors.Hand });
            action.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(38, 22), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), Cursor = Cursors.Hand });
            var arrow = new Label { Text = "→", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 12), ForeColor = Blue, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand };
            action.Controls.Add(arrow);
            action.Resize += delegate { arrow.Left = action.ClientSize.Width - arrow.Width - 10; };
            WireClick(action, delegate { ClearEditors(); Navigate(navigate); });
            return action;
        }

        private Control DashboardActivityCard()
        {
            var card = DashboardCard("Recent activity", "Latest front-desk updates", null, null);
            var body = (TableLayoutPanel)card.Tag;
            var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (var i = 0; i < 3; i++) rows.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33F));
            var activity = GetRecentActivity();
            for (var i = 0; i < 3; i++)
            {
                var item = i < activity.Count ? activity[i] : null;
                rows.Controls.Add(DashboardActivityRow(item, i), 0, i);
            }
            body.Controls.Add(rows, 0, 1);
            return card;
        }

        private Control DashboardActivityRow(DashboardActivity activity, int index)
        {
            var row = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            if (activity == null) return row;
            var dotColor = index == 0 ? Color.FromArgb(22, 163, 74) : index == 1 ? Blue : Color.FromArgb(37, 99, 235);
            row.Controls.Add(new Label { Text = "●", AutoSize = true, Location = new Point(0, 8), ForeColor = dotColor, Font = new Font("Segoe UI", 7F) });
            row.Controls.Add(new Label { Text = activity.Title, AutoSize = true, Location = new Point(13, 5), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 7F, FontStyle.Bold), UseMnemonic = false });
            row.Controls.Add(new Label { Text = activity.Detail, AutoSize = true, Location = new Point(128, 5), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), AutoEllipsis = true, UseMnemonic = false });
            row.Controls.Add(new Label { Text = activity.When.ToString("hh:mm tt"), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 5), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F) });
            row.Resize += delegate { var time = row.Controls[row.Controls.Count - 1]; time.Left = row.ClientSize.Width - time.Width - 2; row.Controls[2].Width = Math.Max(50, time.Left - row.Controls[2].Left - 8); };
            return row;
        }

        private Control DashboardAttentionCard()
        {
            var card = DashboardCard("Needs your attention", "", null, null);
            var body = (TableLayoutPanel)card.Tag;
            var items = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            items.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            items.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            items.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            items.Controls.Add(AttentionItem(repository.PendingEnquiries() + " quotes awaiting a reply", "Follow up with clients before end of day.", ShowEnquiries, false), 0, 0);
            items.Controls.Add(AttentionItem(repository.OpenComplaints() + " open complaints", "Review pending customer cases.", ShowFeedback, true), 0, 1);
            body.Controls.Add(items, 0, 1);
            return card;
        }

        private Control AttentionItem(string title, string detail, Action navigate, bool warning)
        {
            var item = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Cursor = Cursors.Hand };
            item.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 4), ForeColor = warning ? Color.FromArgb(185, 28, 28) : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 7.2F, FontStyle.Bold), Cursor = Cursors.Hand });
            item.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(0, 21), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), Cursor = Cursors.Hand });
            WireClick(item, delegate { Navigate(navigate); });
            return item;
        }

        private RoundedPanel DashboardCard(string title, string subtitle, string linkText, Action navigate)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(12) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 0), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
            if (!string.IsNullOrEmpty(subtitle)) header.Controls.Add(new Label { Text = subtitle, AutoSize = true, Location = new Point(0, 21), ForeColor = Muted, Font = new Font("Segoe UI", 7F) });
            if (!string.IsNullOrEmpty(linkText))
            {
                var link = new LinkLabel { Text = linkText, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 3), LinkColor = Blue, Font = new Font("Segoe UI", 7F, FontStyle.Bold) };
                link.Click += delegate { Navigate(navigate); };
                header.Controls.Add(link);
                header.Resize += delegate { link.Left = header.ClientSize.Width - link.Width - 2; };
            }
            layout.Controls.Add(header, 0, 0);
            card.Controls.Add(layout);
            card.Tag = layout;
            return card;
        }

        private static int CountMatching(DataTable table, string column, string value)
        {
            if (table == null || !table.Columns.Contains(column)) return 0;
            var count = 0;
            foreach (DataRow row in table.Rows) if (string.Equals(Convert.ToString(row[column]), value, StringComparison.OrdinalIgnoreCase)) count++;
            return count;
        }

        private static DataTable FirstRows(DataTable source, int count)
        {
            var result = source.Clone();
            if (source == null) return result;
            for (var i = 0; i < Math.Min(count, source.Rows.Count); i++) result.ImportRow(source.Rows[i]);
            return result;
        }

        private System.Collections.Generic.List<DashboardActivity> GetRecentActivity()
        {
            var result = new System.Collections.Generic.List<DashboardActivity>();
            AddActivityRows(result, repository.GetAllPayments(), "CreatedAt", "Payment received", "ClientName", "ReceiptNumber");
            AddActivityRows(result, repository.GetAllOrders(), "CreatedAt", "Print order created", "ClientName", "TicketNumber");
            AddActivityRows(result, repository.GetAllEnquiries(), "CreatedAt", "New inquiry received", "ClientName", "ProductCategory");
            result.Sort(delegate(DashboardActivity left, DashboardActivity right) { return right.When.CompareTo(left.When); });
            if (result.Count > 3) result.RemoveRange(3, result.Count - 3);
            return result;
        }

        private static void AddActivityRows(System.Collections.Generic.List<DashboardActivity> target, DataTable table, string dateColumn, string title, string clientColumn, string detailColumn)
        {
            if (table == null || !table.Columns.Contains(dateColumn)) return;
            foreach (DataRow row in table.Rows)
            {
                if (row.IsNull(dateColumn)) continue;
                DateTime when;
                if (!DateTime.TryParse(Convert.ToString(row[dateColumn]), out when)) continue;
                var client = table.Columns.Contains(clientColumn) ? Convert.ToString(row[clientColumn]) : string.Empty;
                var detail = table.Columns.Contains(detailColumn) ? Convert.ToString(row[detailColumn]) : string.Empty;
                target.Add(new DashboardActivity(title, client + (string.IsNullOrWhiteSpace(detail) ? string.Empty : " · " + detail), when));
            }
        }

        private sealed class DashboardActivity
        {
            public readonly string Title;
            public readonly string Detail;
            public readonly DateTime When;
            public DashboardActivity(string title, string detail, DateTime when) { Title = title; Detail = detail; When = when; }
        }

        private Control SectionHeading(string title, string subtitle, float titleSize, Color titleColor)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(0) };
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 2), ForeColor = titleColor, Font = new Font("Segoe UI", titleSize, FontStyle.Bold) });
            return panel;
        }

        private Control KpiCard(string title, string value, string suffix, Color accent, Action navigate)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Cursor = Cursors.Hand };
            var stripe = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = accent, Cursor = Cursors.Hand };
            card.Controls.Add(stripe);
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(16, 17), ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = value, AutoSize = true, Location = new Point(16, 39), ForeColor = Blue, Font = new Font("Segoe UI", 24F, FontStyle.Bold), Cursor = Cursors.Hand });
            card.Controls.Add(new Label { Text = suffix, AutoSize = true, Location = new Point(95, 57), ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Cursor = Cursors.Hand });
            MakeKpiCardClickable(card, navigate);
            return card;
        }

        private void WireClick(Control control, Action action)
        {
            control.Click += delegate { Navigate(action); };
            foreach (Control child in control.Controls) WireClick(child, action);
        }

        private void MakeKpiCardClickable(Panel card, Action onNavigate)
        {
            if (card == null || card.IsDisposed || onNavigate == null) return;
            var rounded = card as RoundedPanel;
            var originalBorder = rounded == null ? Border : rounded.BorderColor;
            Action<bool> setHover = delegate(bool hovered)
            {
                if (card.IsDisposed) return;
                if (rounded != null) rounded.BorderColor = hovered ? ColorTranslator.FromHtml("#93C5FD") : originalBorder;
                card.Invalidate();
            };
            Action<Control> wire = null;
            wire = delegate(Control control)
            {
                if (control == null || control.IsDisposed) return;
                control.Cursor = Cursors.Hand;
                control.Click += delegate { onNavigate(); };
                control.MouseEnter += delegate { setHover(true); };
                control.MouseLeave += delegate { setHover(false); };
                foreach (Control child in control.Controls) wire(child);
            };
            wire(card);
        }

        private Control DashboardDataCard(string title, string subtitle, DataTable data, int totalRecords, bool feedback, Action viewAll)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(12) };
            var cardLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(2, 0), ForeColor = Navy, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            heading.Controls.Add(new Label { Text = subtitle, AutoSize = true, Location = new Point(2, 23), ForeColor = Muted, Font = new Font("Segoe UI", 8F) });
            var table = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, BorderStyle = BorderStyle.None, BackgroundColor = Color.White, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 36, RowTemplate = { Height = 50 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientInfo", DataPropertyName = "ClientInfo", HeaderText = "CLIENT", FillWeight = 105, MinimumWidth = 115, ReadOnly = true });
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "RequestInfo", DataPropertyName = "RequestInfo", HeaderText = feedback ? "CASE" : "REQUEST", FillWeight = 145, MinimumWidth = 125, ReadOnly = true });
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 70, MinimumWidth = 86, ReadOnly = true });
            table.Columns.Add(new DataGridViewTextBoxColumn { Name = "Notify", DataPropertyName = "Notify", HeaderText = "OPEN", FillWeight = 38, MinimumWidth = 56, ReadOnly = true });
            table.DataSource = data;
            StyleGrid(table, true);
            table.CellPainting += DashboardCellPainting;
            table.CellClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (table == null || table.IsDisposed || e.RowIndex < 0 || e.RowIndex >= table.Rows.Count || e.ColumnIndex < 0 || e.ColumnIndex >= table.Columns.Count || table.Rows[e.RowIndex].IsNewRow || table.Rows[e.RowIndex].DataBoundItem == null || table.Columns[e.ColumnIndex].Name != "Notify") return;
                Navigate(viewAll);
            };
            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            var recordCount = new Label { Text = "Showing " + Math.Min(5, totalRecords) + " of " + totalRecords + " records", AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F), Location = new Point(2, 5) };
            var link = new LinkLabel { Text = feedback ? "View all cases  →" : "View all inquiries  →", AutoSize = true, LinkColor = Blue, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(0, 4) };
            link.Click += delegate { Navigate(viewAll); };
            footer.Controls.Add(recordCount);
            footer.Controls.Add(link);
            footer.Resize += delegate { link.Left = footer.ClientSize.Width - link.Width - 2; };
            cardLayout.Controls.Add(heading, 0, 0);
            cardLayout.Controls.Add(table, 0, 1);
            cardLayout.Controls.Add(footer, 0, 2);
            card.Controls.Add(cardLayout);
            return card;
        }

        private void DashboardCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var table = (DataGridView)sender;
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (table.Columns[e.ColumnIndex].Name == "Notify")
            {
                e.PaintBackground(e.CellBounds, true);
                var size = 28;
                var circle = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - size) / 2, e.CellBounds.Y + (e.CellBounds.Height - size) / 2, size, size);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(Orange)) e.Graphics.FillEllipse(brush, circle);
                using (var font = new Font("Segoe UI Symbol", 9F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, "➤", font, circle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
                return;
            }
            if (table.Columns[e.ColumnIndex].Name == "Status")
            {
                e.PaintBackground(e.CellBounds, true);
                var text = Convert.ToString(e.FormattedValue);
                var fill = StatusColor(text);
                var badge = new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + 14, Math.Max(62, Math.Min(e.CellBounds.Width - 10, TextRenderer.MeasureText(text, table.Font).Width + 18)), 23);
                using (var path = RoundedPath(badge, 11))
                using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, font, badge, StatusTextColor(text), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
                return;
            }
            if (table.Columns[e.ColumnIndex].Name == "ClientInfo" || table.Columns[e.ColumnIndex].Name == "RequestInfo")
            {
                e.PaintBackground(e.CellBounds, true);
                var lines = Convert.ToString(e.FormattedValue).Split(new[] { '\n' }, 2);
                var bounds = new Rectangle(e.CellBounds.X + 9, e.CellBounds.Y + 5, e.CellBounds.Width - 14, 19);
                using (var titleFont = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, lines.Length > 0 ? lines[0] : string.Empty, titleFont, bounds, Navy, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if (lines.Length > 1)
                {
                    bounds.Y += 20;
                    using (var detailFont = new Font("Segoe UI", 7.5F)) TextRenderer.DrawText(e.Graphics, lines[1], detailFont, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                e.Handled = true;
            }
        }

        private void ShowClients()
        {
            try
            {
                ClearPage("Client Profiles");
                pageHostPanel.SuspendLayout();
                try
                {
                    _editorFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
                    clientFirst = AddTextField("First Name", 205);
                    clientMiddle = AddTextField("Middle Name", 205);
                    clientLast = AddTextField("Last Name", 205);
                    clientCompany = AddTextField("Company Name", 260);
                    clientPhone = AddTextField("Contact Number", 205);
                    clientEmail = AddTextField("Email Address", 260);
                    clientAddress = AddTextField("Billing Address", 420);
                    clientPoints = AddNumberField("Loyalty Points", 160, 0, 1000000, 0);

                    var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
                    page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                    page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
                    page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                    page.Controls.Add(BuildClientPageHeader(), 0, 0);
                    page.Controls.Add(BuildClientWorkspace(), 0, 1);
                    contentPanel.Controls.Add(page);
                }
                finally
                {
                    pageHostPanel.ResumeLayout(true);
                }
                LoadClientDirectory();
            }
            catch (Exception ex)
            {
                if (contentPanel != null && !contentPanel.IsDisposed)
                {
                    var errorLabel = new Label { Text = "Client Profiles could not be loaded.\r\n" + ex.Message, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(153, 27, 27), Font = new Font("Segoe UI", 10F), Padding = new Padding(24) };
                    contentPanel.Controls.Add(errorLabel);
                    errorLabel.BringToFront();
                }
                MessageBox.Show(this, "Client Profiles could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Control BuildClientPageHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  CLIENT PROFILES", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Client Profiles", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var add = ActionButton("＋  Add client", true);
            add.Size = new Size(132, 34);
            add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            add.Click += delegate { OpenClientEditor(false); };
            header.Controls.Add(add);
            header.Resize += delegate { add.Left = header.ClientSize.Width - add.Width; };
            return header;
        }

        private Control BuildClientMetrics()
        {
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 8) };
            for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var all = repository.GetClients(string.Empty, true);
            var active = 0;
            var addedThisMonth = 0;
            var now = DateTime.Now;
            foreach (DataRow row in all.Rows)
            {
                if (!row.IsNull("IsActive") && Convert.ToBoolean(row["IsActive"])) active++;
                if (!row.IsNull("CreatedAt") && Convert.ToDateTime(row["CreatedAt"]).Year == now.Year && Convert.ToDateTime(row["CreatedAt"]).Month == now.Month) addedThisMonth++;
            }
            clientTotalMetric = null;
            clientActiveMetric = null;
            clientNewMetric = null;
            var archived = all.Rows.Count - active;
            metrics.Controls.Add(ClientMetric("Total clients", all.Rows.Count.ToString("N0"), "All registered customers"), 0, 0);
            metrics.Controls.Add(ClientMetric("Active clients", active.ToString("N0"), "Current customer base"), 1, 0);
            metrics.Controls.Add(ClientMetric("New this month", addedThisMonth.ToString("N0"), "Recently added profiles"), 2, 0);
            metrics.Controls.Add(ClientMetric("Archived clients", archived.ToString("N0"), "Profiles retained"), 3, 0);
            return metrics;
        }

        private Control ClientMetric(string title, string value, string detail)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14) };
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(18, 14), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent });
            AddKpiBadge(card, title == "Active clients" ? "Active" : title == "Archived clients" ? "Pending" : "Complete");
            var valueLabel = new Label { Text = value, AutoSize = true, Location = new Point(18, 40), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 17F, FontStyle.Bold), BackColor = Color.Transparent };
            if (title == "Total clients") clientTotalMetric = valueLabel;
            else if (title == "Active clients") clientActiveMetric = valueLabel;
            else if (title == "New this month") clientNewMetric = valueLabel;
            card.Controls.Add(valueLabel);
            card.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(18, 82), ForeColor = Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent });
            return card;
        }

        private void UpdateClientMetrics(DataTable clients)
        {
            if (clients == null) return;
            var active = 0;
            var addedThisMonth = 0;
            var now = DateTime.Now;
            foreach (DataRow row in clients.Rows)
            {
                if (!row.IsNull("IsActive") && Convert.ToBoolean(row["IsActive"])) active++;
                if (!row.IsNull("CreatedAt"))
                {
                    var created = Convert.ToDateTime(row["CreatedAt"]);
                    if (created.Year == now.Year && created.Month == now.Month) addedThisMonth++;
                }
            }
            if (clientTotalMetric != null) clientTotalMetric.Text = clients.Rows.Count.ToString("N0");
            if (clientActiveMetric != null) clientActiveMetric.Text = active.ToString("N0");
            if (clientNewMetric != null) clientNewMetric.Text = addedThisMonth.ToString("N0");
        }

        private Control BuildClientWorkspace()
        {
            var workspace = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0) };
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var directory = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = new Padding(0, 0, 12, 0) };
            var directoryLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            directoryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            directoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            directoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            directoryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var directoryHeading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            directoryHeading.Controls.Add(new Label { Text = "Client directory", AutoSize = true, Location = new Point(0, 4), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
            clientCountLabel = new Label { Text = "0 clients", AutoSize = true, Location = new Point(0, 4), ForeColor = Blue, BackColor = Color.FromArgb(219, 234, 254), Font = new Font("Segoe UI", 7F, FontStyle.Bold), Padding = new Padding(8, 3, 8, 3) };
            directoryHeading.Controls.Add(clientCountLabel);
            directoryHeading.Resize += delegate { clientCountLabel.Left = directoryHeading.ClientSize.Width - clientCountLabel.Width - 2; };
            var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = true, Margin = Padding.Empty, Padding = Padding.Empty };
            clientSearchBox = new TextBox { Width = 270, Height = 29, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 4, 8, 0), AccessibleName = "Search client name, email or mobile" };
            SetPlaceholder(clientSearchBox, "Search name, email, or mobile...");
            clientSearchBox.TextChanged += delegate { LoadClientDirectory(); };
            searchBox = clientSearchBox;
            clientDirectoryFilter = new ComboBox { Width = 128, Height = 29, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8F), Margin = new Padding(0, 4, 0, 0), AccessibleName = "Filter client status" };
            clientDirectoryFilter.Items.AddRange(new object[] { "Active clients", "Archived clients", "All clients" });
            clientDirectoryFilter.SelectedIndex = 0;
            clientDirectoryFilter.SelectedIndexChanged += delegate { LoadClientDirectory(); };
            tools.Controls.Add(clientSearchBox);
            tools.Controls.Add(clientDirectoryFilter);
            grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 32, RowTemplate = { Height = 42 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Client", DataPropertyName = "DisplayName", HeaderText = "CLIENT / CONTACT", FillWeight = 150, MinimumWidth = 150 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientType", DataPropertyName = "ClientType", HeaderText = "TYPE", FillWeight = 70, MinimumWidth = 70 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "LastOrder", DataPropertyName = "LastOrder", HeaderText = "LAST ORDER", FillWeight = 85, MinimumWidth = 78, DefaultCellStyle = { Format = "dd MMM yyyy" } });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "OrderCount", DataPropertyName = "OrderCount", HeaderText = "ORDERS", FillWeight = 50, MinimumWidth = 56 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ClientStatus", DataPropertyName = "ClientStatus", HeaderText = "STATUS", FillWeight = 60, MinimumWidth = 68 });
            StyleGrid(grid, false);
            AddDetailsActionColumn(grid, "ClientDetails", "View details →", "Client profile details");
            grid.CellClick += delegate(object sender, DataGridViewCellEventArgs e) { HandleDetailsActionClick(grid, "ClientDetails", "Client profile details", e); };
            grid.CellPainting += ClientDirectoryCellPainting;
            grid.SelectionChanged += ClientSelectionChanged;
            directoryLayout.Controls.Add(directoryHeading, 0, 0);
            directoryLayout.Controls.Add(tools, 0, 1);
            directoryLayout.Controls.Add(grid, 0, 2);
            directory.Controls.Add(directoryLayout);
            workspace.Controls.Add(directory, 0, 0);
            workspace.Controls.Add(BuildClientProfileCard(), 1, 0);
            return workspace;
        }

        private Control BuildClientProfileCard()
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = Padding.Empty };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            header.Controls.Add(new Label { Text = "CLIENT PROFILE", AutoSize = true, Location = new Point(0, 7), ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
            clientEditButton = ActionButton("Edit profile", false);
            clientEditButton.Size = new Size(86, 28);
            clientEditButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            clientEditButton.Click += delegate { OpenClientEditor(true); };
            header.Controls.Add(clientEditButton);
            clientProfileStatus = new Label { Text = string.Empty, AutoSize = true, Location = new Point(0, 5), ForeColor = Color.FromArgb(22, 101, 52), Font = new Font("Segoe UI", 7F, FontStyle.Bold), BackColor = Color.FromArgb(220, 252, 231), Padding = new Padding(7, 2, 7, 2), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            header.Controls.Add(clientProfileStatus);
            header.Resize += delegate
            {
                clientEditButton.Left = header.ClientSize.Width - clientEditButton.Width;
                clientProfileStatus.Left = Math.Max(0, clientEditButton.Left - clientProfileStatus.Width - 8);
            };

            var identity = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            clientProfileName = new Label { Text = "Select a client", AutoSize = false, Location = new Point(0, 4), Size = new Size(250, 30), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 15F, FontStyle.Bold), BackColor = Color.Transparent, AutoEllipsis = true };
            clientProfileCode = new Label { Text = "Choose a record from the directory", AutoSize = false, Location = new Point(0, 37), Size = new Size(250, 18), ForeColor = Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, AutoEllipsis = true };
            clientProfileType = new Label { Text = string.Empty, AutoSize = false, Location = new Point(0, 58), Size = new Size(250, 18), ForeColor = Blue, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, AutoEllipsis = true };
            clientProfileSince = new Label { Text = "—", AutoSize = false, Location = new Point(0, 78), Size = new Size(270, 16), ForeColor = Muted, Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, AutoEllipsis = true };
            identity.Controls.Add(clientProfileName); identity.Controls.Add(clientProfileCode); identity.Controls.Add(clientProfileType); identity.Controls.Add(clientProfileSince);

            var details = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.White, Padding = new Padding(0, 8, 0, 4), Margin = Padding.Empty };
            clientProfileEmail = AddProfileDetail(details, "EMAIL ADDRESS", "—");
            clientProfilePhone = AddProfileDetail(details, "MOBILE NUMBER", "—");
            clientProfileAddress = AddProfileDetail(details, "BILLING ADDRESS", "—");
            clientProfileLoyalty = AddProfileDetail(details, "LOYALTY POINTS", "—");

            var archiveHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            clientArchiveButton = ActionButton("Archive profile", false);
            clientArchiveButton.Dock = DockStyle.Fill;
            clientArchiveButton.Click += delegate { ToggleSelectedClientArchive(); };
            archiveHost.Controls.Add(clientArchiveButton);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            clientOrderButton = ActionButton("New order", true); clientOrderButton.Dock = DockStyle.Fill; clientOrderButton.Margin = new Padding(0, 0, 4, 0); clientOrderButton.Click += delegate { StartOrderForSelectedClient(); };
            clientHistoryButton = ActionButton("View order history", false); clientHistoryButton.Dock = DockStyle.Fill; clientHistoryButton.Margin = new Padding(4, 0, 0, 0); clientHistoryButton.Click += delegate { ShowSelectedClientOrderHistory(); };
            actions.Controls.Add(clientOrderButton, 0, 0); actions.Controls.Add(clientHistoryButton, 1, 0);
            layout.Controls.Add(header, 0, 0); layout.Controls.Add(identity, 0, 1); layout.Controls.Add(details, 0, 2); layout.Controls.Add(archiveHost, 0, 3); layout.Controls.Add(actions, 0, 4);
            card.Controls.Add(layout);
            SetClientActionsEnabled(false);
            return card;
        }

        private Label AddProfileDetail(Control parent, string title, string value)
        {
            var panel = new Panel { Width = 300, Height = 56, Margin = new Padding(0, 0, 0, 2), BackColor = Color.White };
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(0, 1), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F, FontStyle.Bold), BackColor = Color.Transparent });
            var label = new Label { Text = value, AutoSize = false, Location = new Point(0, 19), Size = new Size(280, 30), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, AutoEllipsis = true };
            panel.Controls.Add(label);
            parent.Controls.Add(panel);
            return label;
        }

        private void LoadClientDirectory()
        {
            if (grid == null || grid.IsDisposed || grid.Disposing || clientDirectoryFilter == null || clientDirectoryFilter.IsDisposed) return;
            try
            {
                var clientSearch = clientSearchBox == null ? string.Empty : clientSearchBox.Text;
                var allClients = repository.GetClients(clientSearch, true);
                var orders = repository.GetAllOrders();
            var rows = allClients.Clone();
            rows.Columns.Add("ClientType", typeof(string));
            rows.Columns.Add("LastOrder", typeof(DateTime));
            rows.Columns.Add("OrderCount", typeof(int));
            rows.Columns.Add("ClientStatus", typeof(string));
            foreach (DataRow client in allClients.Rows)
            {
                var clientId = IntValue(client, "ClientId");
                var count = 0;
                DateTime? lastOrder = null;
                foreach (DataRow order in orders.Rows)
                {
                    if (IntValue(order, "ClientId") != clientId) continue;
                    count++;
                    if (!order.IsNull("CreatedAt"))
                    {
                        var created = Convert.ToDateTime(order["CreatedAt"]);
                        if (!lastOrder.HasValue || created > lastOrder.Value) lastOrder = created;
                    }
                }
                var row = rows.NewRow();
                foreach (DataColumn column in allClients.Columns)
                    row[column.ColumnName] = client[column.ColumnName];
                row["ClientType"] = string.IsNullOrWhiteSpace(TextValue(client, "CompanyName")) ? "Individual" : "Business";
                row["LastOrder"] = lastOrder.HasValue ? (object)lastOrder.Value : DBNull.Value;
                row["OrderCount"] = count;
                row["ClientStatus"] = Convert.ToBoolean(client["IsActive"]) ? "Active" : "Archived";
                rows.Rows.Add(row);
            }
            DataTable visible = rows;
            if (clientDirectoryFilter.SelectedIndex < 2)
            {
                var isActive = clientDirectoryFilter.SelectedIndex == 0 ? "True" : "False";
                visible = new DataView(rows) { RowFilter = "IsActive = " + isActive }.ToTable();
            }
            gridDataSource = visible;
            loadingSelection = true;
            grid.SuspendLayout();
            try
            {
                grid.DataSource = visible;
                if (grid.Columns["ClientId"] != null) grid.Columns["ClientId"].Visible = false;
                foreach (var column in new[] { "FirstName", "MiddleName", "LastName", "FullName", "CompanyName", "ContactNumber", "Phone", "EmailAddress", "Email", "Address", "LoyaltyPoints", "IsActive", "CreatedAt", "ClientCode" })
                    if (grid.Columns[column] != null) grid.Columns[column].Visible = false;
                if (clientCountLabel != null) clientCountLabel.Text = visible.Rows.Count.ToString("N0") + " clients";
            }
            finally
            {
                grid.ResumeLayout(true);
                loadingSelection = false;
            }
            selectedId = 0;
            if (grid.Rows.Count > 0)
            {
                grid.Rows[0].Selected = true;
                ClientSelectionChanged(grid, EventArgs.Empty);
            }
                else { UpdateClientProfile(null); SetClientActionsEnabled(false); }
            }
            catch (Exception ex)
            {
                loadingSelection = false;
                MessageBox.Show(this, "Client records could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClientDirectoryCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var column = grid.Columns[e.ColumnIndex].Name;
            if (column == "Client" || column == "ClientStatus")
            {
                e.PaintBackground(e.CellBounds, true);
                var row = ((DataRowView)grid.Rows[e.RowIndex].DataBoundItem).Row;
                var isSelected = grid.Rows[e.RowIndex].Selected;
                if (column == "Client")
                {
                    var rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 14, 17);
                    using (var bold = new Font("Segoe UI", 7.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, TextValue(row, "DisplayName"), bold, rect, isSelected ? Blue : Color.FromArgb(30, 41, 59), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    rect.Y += 17;
                    using (var regular = new Font("Segoe UI", 6.5F)) TextRenderer.DrawText(e.Graphics, TextValue(row, "EmailAddress"), regular, rect, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    var text = TextValue(row, "ClientStatus");
                    var active = text == "Active";
                        var pill = new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + 10, Math.Min(e.CellBounds.Width - 10, 52), 20);
                        using (var path = RoundedPath(pill, 9))
                        using (var fill = new SolidBrush(active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249))) e.Graphics.FillPath(fill, path);
                        using (var statusFont = new Font("Segoe UI", 6.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, statusFont, pill, active ? Color.FromArgb(21, 128, 61) : Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                e.Handled = true;
            }
        }

        private Label clientCountLabel;
        private void OpenClientEditor(bool editing)
        {
            if (editing && selectedId == 0) { WarnSelectRow(); return; }
            var row = editing ? SelectedDataRow() : null;
            if (editing && row == null) return;
            if (editing) PopulateClientEditor(row);
            else
            {
                ResetEditorInputs(_editorFlow);
                if (clientPoints != null) clientPoints.Value = 0;
            }
            ShowClientEditorDialog(editing);
        }

        private void PopulateClientEditor(DataRow row)
        {
            if (row == null) return;
            clientFirst.Text = TextValue(row, "FirstName");
            clientMiddle.Text = TextValue(row, "MiddleName");
            clientLast.Text = TextValue(row, "LastName");
            clientCompany.Text = TextValue(row, "CompanyName");
            clientPhone.Text = TextValue(row, "ContactNumber");
            clientEmail.Text = TextValue(row, "EmailAddress");
            clientAddress.Text = TextValue(row, "Address");
            SetNumber(clientPoints, row, "LoyaltyPoints");
        }

        private void ShowClientEditorDialog(bool editing)
        {
            if (_editorFlow == null) return;
            var inputs = new Control[] { clientFirst, clientMiddle, clientLast, clientCompany, clientPhone, clientEmail, clientPoints, clientAddress };
            var fieldPanels = new Panel[inputs.Length];
            for (var index = 0; index < inputs.Length; index++)
                fieldPanels[index] = inputs[index].Parent as Panel;

            var title = editing ? "Edit client profile" : "Add client";
            using (var dialog = new Form { Text = title, ClientSize = new Size(740, 560), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Font = Font, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Font })
            {
                var heading = new Label { Text = title, AutoSize = true, Location = new Point(28, 22), ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent };
                var subtitle = new Label { Text = "Complete all required fields below to keep customer records accurate.", AutoSize = true, Location = new Point(28, 56), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent };
                var card = new RoundedPanel { Location = new Point(28, 92), Size = new Size(684, 392), Radius = 12, BackColor = Canvas, BorderColor = Border, Padding = Padding.Empty, AutoScroll = false };
                dialog.Controls.Add(heading);
                dialog.Controls.Add(subtitle);
                dialog.Controls.Add(card);

                ConfigureClientEditorField(clientFirst, "First Name *", 24, 20, 200);
                ConfigureClientEditorField(clientMiddle, "Middle Name", 242, 20, 200);
                ConfigureClientEditorField(clientLast, "Last Name *", 460, 20, 200);
                ConfigureClientEditorField(clientCompany, "Company Name *", 24, 104, 310);
                ConfigureClientEditorField(clientPhone, "Contact Number *", 350, 104, 310);
                ConfigureClientEditorField(clientEmail, "Email Address *", 24, 188, 310);
                ConfigureClientEditorField(clientPoints, "Loyalty Points *", 350, 188, 310);
                ConfigureClientEditorField(clientAddress, "Billing Address *", 24, 272, 636);
                foreach (Panel panel in fieldPanels)
                    if (panel != null) card.Controls.Add(panel);

                var cancelButton = ActionButton("Cancel", false);
                cancelButton.Location = new Point(472, 502);
                cancelButton.Size = new Size(104, 38);
                cancelButton.DialogResult = DialogResult.Cancel;
                var saveButton = ActionButton(editing ? "Save changes" : "Save client", true);
                saveButton.Location = new Point(588, 502);
                saveButton.Size = new Size(124, 38);
                saveButton.Click += delegate
                {
                    if (!ValidateClientInput(dialog)) return;
                    if (IsDuplicateClient(editing ? selectedId : 0))
                    {
                        MessageBox.Show(dialog, "A client with the same name, email, or contact number already exists.", "Duplicate Client Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    if (MessageBox.Show(dialog, "Are you sure you want to save this client profile?", "Confirm Save", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (editing ? UpdateClient() : AddClient())
                    {
                        MessageBox.Show(dialog, "The client profile was saved successfully.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                };
                dialog.Controls.Add(cancelButton);
                dialog.Controls.Add(saveButton);
                dialog.AcceptButton = saveButton;
                dialog.CancelButton = cancelButton;
                try { dialog.ShowDialog(this); }
                finally
                {
                    foreach (Panel panel in fieldPanels)
                    {
                        if (panel != null)
                        {
                            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
                            _editorFlow.Controls.Add(panel);
                        }
                    }
                }
            }
        }

        private void ConfigureClientEditorField(Control input, string labelText, int x, int y, int width)
        {
            var panel = input.Parent as Panel;
            if (panel == null) return;
            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, 58);
            panel.Margin = Padding.Empty;
            panel.Padding = Padding.Empty;
            panel.BackColor = Color.Transparent;
            foreach (Control child in panel.Controls)
            {
                var fieldLabel = child as Label;
                if (fieldLabel != null)
                {
                    fieldLabel.Text = labelText;
                    fieldLabel.Dock = DockStyle.None;
                    fieldLabel.Location = Point.Empty;
                    fieldLabel.Size = new Size(width, 18);
                    fieldLabel.ForeColor = Color.FromArgb(51, 65, 85);
                    fieldLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                }
            }
            input.Dock = DockStyle.None;
            input.Location = new Point(0, 22);
            var textBox = input as TextBox;
            if (textBox != null) textBox.AutoSize = false;
            input.Size = new Size(width, 34);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            input.Font = new Font("Segoe UI", 9.5F);
            input.BackColor = Color.White;
        }

        private void OpenEditorDialog(string title, string saveText, Func<bool> save)
        {
            if (_editorFlow == null) return;
            if (_editorFlow.Parent != null) _editorFlow.Parent.Controls.Remove(_editorFlow);
            using (var dialog = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(760, 410), Font = Font, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Font })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Padding = new Padding(18), Margin = Padding.Empty };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                layout.Controls.Add(SectionHeading(title, "Complete the details and save to keep customer operations up to date.", 15F, Blue), 0, 0);
                var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(14), Margin = Padding.Empty };
                _editorFlow.Dock = DockStyle.Fill;
                card.Controls.Add(_editorFlow);
                layout.Controls.Add(card, 0, 1);
                var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Canvas, Padding = new Padding(0, 8, 0, 0), Margin = Padding.Empty };
                _editorFlow.AutoScroll = false;
                var saveButton = ActionButton(saveText, true);
                saveButton.Size = new Size(148, 38);
                saveButton.Click += delegate
                {
                    var action = title.StartsWith("Create", StringComparison.OrdinalIgnoreCase) || title.StartsWith("New", StringComparison.OrdinalIgnoreCase) || title.StartsWith("Add", StringComparison.OrdinalIgnoreCase) ? "create" : "update";
                    if (MessageBox.Show(dialog, "Are you sure you want to " + action + " this record?", "Confirm " + action, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (save())
                    {
                        MessageBox.Show(dialog, "The record was saved successfully.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK;
                    }
                    if (dialog.DialogResult == DialogResult.OK) dialog.Close();
                };
                var cancelButton = ActionButton("Cancel", false);
                cancelButton.Size = new Size(92, 36);
                cancelButton.DialogResult = DialogResult.Cancel;
                actions.Controls.Add(saveButton);
                actions.Controls.Add(cancelButton);
                layout.Controls.Add(actions, 0, 2);
                dialog.Controls.Add(layout);
                dialog.AcceptButton = saveButton;
                dialog.CancelButton = cancelButton;
                try { dialog.ShowDialog(this); }
                finally
                {
                    card.Controls.Remove(_editorFlow);
                    _editorFlow.Dock = DockStyle.Fill;
                }
            }
        }

        private void UpdateClientProfile(DataRow row)
        {
            if (clientProfileName == null) return;
            if (row == null)
            {
                clientProfileName.Text = "Select a client";
                clientProfileCode.Text = "Choose a record from the directory";
                clientProfileType.Text = string.Empty;
                clientProfileStatus.Text = string.Empty;
                clientProfileSince.Text = "—"; clientProfileEmail.Text = "—"; clientProfilePhone.Text = "—"; clientProfileAddress.Text = "—"; clientProfileLoyalty.Text = "—";
                return;
            }
            clientProfileName.Text = string.IsNullOrWhiteSpace(TextValue(row, "CompanyName")) ? TextValue(row, "DisplayName") : TextValue(row, "CompanyName");
            clientProfileCode.Text = TextValue(row, "ClientCode") + "  ·  " + (string.IsNullOrWhiteSpace(TextValue(row, "CompanyName")) ? "Individual account" : "Business account");
            clientProfileType.Text = TextValue(row, "DisplayName");
            var active = Convert.ToBoolean(row["IsActive"]);
            clientProfileStatus.Text = active ? "Active" : "Archived";
            clientProfileStatus.ForeColor = active ? Color.FromArgb(22, 101, 52) : Muted;
            clientProfileStatus.BackColor = active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249);
            if (clientEditButton != null && !clientEditButton.IsDisposed && clientProfileStatus.Parent != null) clientProfileStatus.Left = Math.Max(0, clientEditButton.Left - clientProfileStatus.Width - 8);
            clientProfileSince.Text = row.IsNull("CreatedAt") ? "—" : "Customer since " + Convert.ToDateTime(row["CreatedAt"]).ToString("MMMM yyyy");
            clientProfileEmail.Text = string.IsNullOrWhiteSpace(TextValue(row, "EmailAddress")) ? "Not provided" : TextValue(row, "EmailAddress");
            clientProfilePhone.Text = string.IsNullOrWhiteSpace(TextValue(row, "ContactNumber")) ? "Not provided" : TextValue(row, "ContactNumber");
            clientProfileAddress.Text = string.IsNullOrWhiteSpace(TextValue(row, "Address")) ? "Not provided" : TextValue(row, "Address");
            clientProfileLoyalty.Text = IntValue(row, "LoyaltyPoints").ToString("N0") + " points";
            clientArchiveButton.Text = active ? "Archive profile" : "Restore profile";
        }

        private void SetClientActionsEnabled(bool enabled)
        {
            if (clientEditButton != null) clientEditButton.Enabled = enabled;
            if (clientArchiveButton != null) clientArchiveButton.Enabled = enabled;
            if (clientOrderButton != null) clientOrderButton.Enabled = enabled;
            if (clientHistoryButton != null) clientHistoryButton.Enabled = enabled;
        }

        private void ToggleSelectedClientArchive()
        {
            var row = SelectedDataRow();
            if (row == null || selectedId == 0) { WarnSelectRow(); return; }
            var archived = !Convert.ToBoolean(row["IsActive"]);
            var action = archived ? "restore" : "archive";
            if (MessageBox.Show("Are you sure you want to " + action + " this client profile? Client orders and history will be preserved.", "Confirm " + action, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            repository.SetClientArchived(selectedId, !archived);
            RefreshSelectors();
            LoadClientDirectory();
            MessageBox.Show(this, "The client profile was " + (archived ? "restored" : "archived") + " successfully.", "Profile updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void StartOrderForSelectedClient()
        {
            if (selectedId == 0) { WarnSelectRow(); return; }
            var selectedClient = SelectedDataRow();
            if (selectedClient == null || !Convert.ToBoolean(selectedClient["IsActive"])) return;
            var clientId = selectedId;
            preferredOrderClientId = clientId;
            Navigate(ShowOrders);
            if (grid != null) grid.ClearSelection();
            selectedId = 0;
            SelectValue(orderClient, clientId);
            orderWidth.Value = orderWidth.Minimum;
            orderHeight.Value = orderHeight.Minimum;
            orderQuantity.Value = orderQuantity.Minimum;
            orderArtwork.Clear();
            orderDiscount.Value = orderDiscount.Minimum;
            SelectText(orderStatus, "Pending");
            UpdateMaterialAvailability();
            UpdateOrderPrice();
            orderWidth.Focus();
        }

        private void ShowSelectedClientOrderHistory()
        {
            if (selectedId == 0) { WarnSelectRow(); return; }
            var row = SelectedDataRow();
            if (row == null) return;
            var clientId = selectedId;
            var orders = repository.GetAllOrders();
            var view = new DataView(orders) { RowFilter = "ClientId = " + clientId };
            var history = view.ToTable();
            using (var dialog = new Form { Text = "Order history · " + TextValue(row, "DisplayName"), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(900, 520), Font = Font, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Font })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Padding = new Padding(18), Margin = Padding.Empty };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                layout.Controls.Add(SectionHeading("Order history", TextValue(row, "DisplayName") + "  ·  " + history.Rows.Count.ToString("N0") + " orders", 16F, Blue), 0, 0);
                var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = Padding.Empty };
                var historyGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Vertical, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 46 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal };
                historyGrid.Columns.Clear();
                historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "ORDER TICKET", FillWeight = 18, MinimumWidth = 120 });
                historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductCategory", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 26, MinimumWidth = 150 });
                historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantity", DataPropertyName = "Quantity", HeaderText = "QTY", FillWeight = 8, MinimumWidth = 54, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter } });
                historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TotalAmount", DataPropertyName = "TotalAmount", HeaderText = "ORDER TOTAL", FillWeight = 16, MinimumWidth = 105, DefaultCellStyle = { Format = "'PHP' #,##0.00", Alignment = DataGridViewContentAlignment.MiddleRight } });
                historyGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 15, MinimumWidth = 90 });
                historyGrid.Columns.Add(new DataGridViewLinkColumn { Name = "HistoryDetails", HeaderText = "ACTION", Text = "View details →", UseColumnTextForLinkValue = true, FillWeight = 17, MinimumWidth = 110, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight, ForeColor = Blue, SelectionForeColor = Blue, BackColor = Color.White, SelectionBackColor = GridSelection, Padding = new Padding(4, 0, 12, 0), Font = new Font("Segoe UI", 9F, FontStyle.Bold) } });
                StyleGrid(historyGrid, false);
                historyGrid.RowTemplate.Height = 46;
                historyGrid.DataSource = history;
                historyGrid.CellClick += delegate(object sender, DataGridViewCellEventArgs e) { HandleDetailsActionClick(historyGrid, "HistoryDetails", "Order details", e); };
                historyGrid.CellPainting += OrderHistoryCellPainting;
                card.Controls.Add(historyGrid);
                layout.Controls.Add(card, 0, 1);
                var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Canvas, Padding = new Padding(0, 6, 0, 0), Margin = Padding.Empty };
                var close = ActionButton("Close", false);
                close.Size = new Size(104, 36);
                close.DialogResult = DialogResult.Cancel;
                footer.Controls.Add(close);
                layout.Controls.Add(footer, 0, 2);
                dialog.Controls.Add(layout);
                dialog.CancelButton = close;
                dialog.ShowDialog(this);
            }
        }

        private void ShowEnquiries()
        {
            ClearPage("Inquiries & Quotes");
            selectedEnquiry = null;
            inquiryListView = false;
            enquiryArchiveButton = null;
            enquiryUpdateButton = null;
            enquiryConvertButton = null;
            _editorFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
            enquiryClient = AddClientSelector("Client Name");
            enquiryCategory = AddComboField("Product Category", repository.GetActiveServiceCategories());
            enquiryMaterial = AddMaterialSelector("Material");
            enquirySpecifications = AddPresetSelector("Print Size / Finish", new[] { "A4 tri-fold · 170gsm gloss", "A5 · 250gsm matte", "A3 · 128gsm gloss", "12 x 18 in · standard finish", "24 x 36 in · outdoor finish", "Custom size · confirm with customer" });
            enquiryQuantity = AddPresetSelector("Quantity", new[] { "1 piece", "10 pieces", "50 pieces", "100 pieces", "250 pieces", "500 pieces", "1,000 pieces", "2,000 pieces", "Custom quantity" });
            enquiryCost = AddNumberField("Estimated Total (PHP)", 155, 0, 100000000, 2);
            enquiryStatus = AddComboField("Status", new[] { "New", "Quoted", "Follow-Up", "Converted" });
            enquiryFollowUp = AddDateField("Follow-Up Date");
            enquiryCategory.SelectedValueChanged += delegate { UpdateEnquiryEstimate(); };
            enquiryMaterial.SelectedValueChanged += delegate { UpdateEnquiryEstimate(); };
            enquiryQuantity.SelectedValueChanged += delegate { UpdateEnquiryEstimate(); };

            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(BuildInquiryHeader(), 0, 0);
            page.Controls.Add(BuildInquiryToolbar(), 0, 1);
            inquiryContentHost = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.Controls.Add(inquiryContentHost, 0, 2);
            contentPanel.Controls.Add(page);
            UpdateEnquiryEstimate();
            LoadEnquiries();
        }

        private Control BuildInquiryHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  INQUIRIES & QUOTES", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Inquiries & Quotes", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var add = ActionButton("＋  New inquiry", true);
            add.Size = new Size(148, 38);
            add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            add.Click += delegate { OpenInquiryEditor(null, false, null); };
            header.Controls.Add(add);
            header.Resize += delegate { add.Left = header.ClientSize.Width - add.Width; };
            return header;
        }

        private Control BuildInquiryMetrics()
        {
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 8) };
            for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            inquiryMetricValues = new Label[4];
            metrics.Controls.Add(InquiryMetric("Open inquiries", "Across active stages", 0), 0, 0);
            metrics.Controls.Add(InquiryMetric("Quotes sent this week", "Approved by clients", 1), 1, 0);
            metrics.Controls.Add(InquiryMetric("Awaiting follow-up", "Next contact due today", 2), 2, 0);
            metrics.Controls.Add(InquiryMetric("Open quoted value", "Awaiting a decision", 3), 3, 0);
            return metrics;
        }

        private Control InquiryMetric(string title, string detail, int index)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14) };
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(18, 14), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, UseMnemonic = false });
            AddKpiBadge(card, index == 2 ? "Urgent" : index == 1 ? "Complete" : "Pending");
            inquiryMetricValues[index] = new Label { Text = "0", AutoSize = true, Location = new Point(18, 40), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", index == 3 ? 13F : 17F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false };
            card.Controls.Add(inquiryMetricValues[index]);
            card.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(18, 82), ForeColor = index == 2 ? Color.FromArgb(185, 28, 28) : Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, UseMnemonic = false });
            return card;
        }

        private Control BuildInquiryToolbar()
        {
            var tools = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184F));
            tools.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = false, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0) };
            var searchContainer = new Panel { Size = new Size(340, 36), Location = new Point(0, 8), BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
            searchContainer.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchContainer.Width - 1, searchContainer.Height - 1); };
            inquirySearchBox = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), Location = new Point(12, 9), Width = 314, AccessibleName = "Search inquiries, quotes or clients" };
            SetPlaceholder(inquirySearchBox, "Search inquiry, quote, or client...");
            inquirySearchBox.TextChanged += delegate { LoadEnquiries(); };
            searchContainer.Controls.Add(inquirySearchBox);
            inquiryCategoryFilter = new ComboBox { Width = 140, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 0, 8, 0), AccessibleName = "Filter inquiries by product category" };
            inquiryCategoryFilter.DrawItem += InquiryFilterDrawItem;
            inquiryCategoryFilter.Items.AddRange(new object[] { "All categories", "Brochures", "Business cards", "Banner", "Event banners", "Flyers", "Product labels", "Stickers", "Tarpaulin", "T-Shirt", "T-Shirts" });
            inquiryCategoryFilter.SelectedIndex = 0;
            inquiryCategoryFilter.SelectedIndexChanged += delegate { LoadEnquiries(); };
            inquiryDateFilter = new ComboBox { Width = 130, Height = 36, DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 0, 8, 0), AccessibleName = "Filter inquiries by date" };
            inquiryDateFilter.DrawItem += InquiryFilterDrawItem;
            inquiryDateFilter.Items.AddRange(new object[] { "This month", "Last 30 days", "All time" });
            inquiryDateFilter.SelectedIndex = 0;
            inquiryDateFilter.SelectedIndexChanged += delegate { LoadEnquiries(); };
            enquiryArchiveView = new ComboBox { Width = 145, Height = 36, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = Padding.Empty, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Filter active and archived inquiries" };
            enquiryArchiveView.DrawItem += InquiryFilterDrawItem;
            enquiryArchiveView.Items.AddRange(new object[] { "Active inquiries", "Archived inquiries", "All inquiries" });
            enquiryArchiveView.SelectedIndex = 0;
            enquiryArchiveView.SelectedIndexChanged += delegate { LoadEnquiries(); };
            filters.Controls.Add(searchContainer);
            filters.Controls.Add(inquiryCategoryFilter);
            filters.Controls.Add(inquiryDateFilter);
            filters.Controls.Add(enquiryArchiveView);

            inquiryBoardButton = new Button { Text = "Board view", Size = new Size(92, 36), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty, Cursor = Cursors.Hand };
            inquiryListButton = new Button { Text = "List view", Size = new Size(92, 36), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 8.5F), Margin = Padding.Empty, Cursor = Cursors.Hand };
            inquiryBoardButton.FlatAppearance.BorderColor = Border;
            inquiryListButton.FlatAppearance.BorderColor = Border;
            inquiryBoardButton.Click += delegate { SetInquiryView(false); };
            inquiryListButton.Click += delegate { SetInquiryView(true); };
            var viewToggle = new TableLayoutPanel { Dock = DockStyle.Right, Size = new Size(184, 36), ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 4, 0, 0), Padding = Padding.Empty };
            viewToggle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            viewToggle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            viewToggle.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            viewToggle.Controls.Add(inquiryBoardButton, 0, 0);
            viewToggle.Controls.Add(inquiryListButton, 1, 0);
            tools.Controls.Add(filters, 0, 0);
            tools.Controls.Add(viewToggle, 1, 0);
            SetInquiryView(inquiryListView);
            return tools;
        }

        private void InquiryFilterDrawItem(object sender, DrawItemEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo == null || e.Index < -1) return;
            using (var background = new SolidBrush(Color.White)) e.Graphics.FillRectangle(background, e.Bounds);
            var text = e.Index < 0 ? combo.Text : combo.GetItemText(combo.Items[e.Index]);
            TextRenderer.DrawText(e.Graphics, text, combo.Font, e.Bounds, ColorTranslator.FromHtml("#1E293B"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }

        private void SetInquiryView(bool listView)
        {
            inquiryListView = listView;
            if (inquiryBoardButton != null)
            {
                inquiryBoardButton.BackColor = listView ? Color.White : ColorTranslator.FromHtml("#EFF6FF");
                inquiryBoardButton.ForeColor = listView ? Muted : Blue;
                inquiryBoardButton.Font = new Font("Segoe UI", 8.5F, listView ? FontStyle.Regular : FontStyle.Bold);
            }
            if (inquiryListButton != null)
            {
                inquiryListButton.BackColor = listView ? ColorTranslator.FromHtml("#EFF6FF") : Color.White;
                inquiryListButton.ForeColor = listView ? Blue : Muted;
                inquiryListButton.Font = new Font("Segoe UI", 8.5F, listView ? FontStyle.Bold : FontStyle.Regular);
            }
            RenderInquiryContent();
        }

        private void LoadEnquiries()
        {
            if (inquiryContentHost == null || inquiryContentHost.IsDisposed || enquiryArchiveView == null || enquiryArchiveView.IsDisposed) return;
            try
            {
                var archiveMode = enquiryArchiveView.SelectedIndex;
                var table = repository.GetEnquiries(inquirySearchBox == null ? string.Empty : inquirySearchBox.Text, archiveMode != 0);
                var filtered = table.Clone();
                var cutoff = inquiryDateFilter == null || inquiryDateFilter.SelectedIndex == 2 ? DateTime.MinValue : inquiryDateFilter.SelectedIndex == 1 ? DateTime.Today.AddDays(-30) : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                var category = inquiryCategoryFilter == null || inquiryCategoryFilter.SelectedIndex <= 0 ? string.Empty : Convert.ToString(inquiryCategoryFilter.SelectedItem);
                foreach (DataRow row in table.Rows)
                {
                    var archived = Convert.ToBoolean(row["IsArchived"]);
                    if (archiveMode == 0 && archived || archiveMode == 1 && !archived) continue;
                    if (!string.IsNullOrEmpty(category) && TextValue(row, "ProductCategory") != category) continue;
                    if (cutoff != DateTime.MinValue && !row.IsNull("CreatedAt") && Convert.ToDateTime(row["CreatedAt"]) < cutoff) continue;
                    filtered.ImportRow(row);
                }
                inquiryViewData = filtered;
                RenderInquiryContent();
                UpdateInquiryActions();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Inquiry and quote records could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateInquiryMetrics(DataTable rows)
        {
            if (rows == null || inquiryMetricValues == null) return;
            var open = 0;
            var quotedThisWeek = 0;
            var followUps = 0;
            decimal quotedValue = 0m;
            var today = DateTime.Today;
            var startOfWeek = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            foreach (DataRow row in rows.Rows)
            {
                if (Convert.ToBoolean(row["IsArchived"])) continue;
                var status = TextValue(row, "Status");
                if (!string.Equals(status, "Converted", StringComparison.OrdinalIgnoreCase)) open++;
                var isQuoted = string.Equals(status, "Quoted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase);
                var isFollowUp = string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "FollowedUp", StringComparison.OrdinalIgnoreCase);
                if ((isQuoted || isFollowUp) && !row.IsNull("CreatedAt") && Convert.ToDateTime(row["CreatedAt"]) >= startOfWeek) quotedThisWeek++;
                if (isFollowUp) followUps++;
                if (isQuoted || isFollowUp) quotedValue += DecimalValue(row, "EstimatedCost");
            }
            inquiryMetricValues[0].Text = open.ToString("N0");
            inquiryMetricValues[1].Text = quotedThisWeek.ToString("N0");
            inquiryMetricValues[2].Text = followUps.ToString("N0");
            inquiryMetricValues[3].Text = "PHP " + quotedValue.ToString("N2");
        }

        private void RenderInquiryContent()
        {
            if (inquiryContentHost == null || inquiryContentHost.IsDisposed) return;
            inquiryContentHost.SuspendLayout();
            try
            {
                while (inquiryContentHost.Controls.Count > 0)
                {
                    var old = inquiryContentHost.Controls[0];
                    inquiryContentHost.Controls.RemoveAt(0);
                    old.Dispose();
                }
                if (inquiryListView) RenderInquiryList();
                else RenderInquiryBoard();
            }
            finally { inquiryContentHost.ResumeLayout(true); }
        }

        private void RenderInquiryBoard()
        {
            grid = null;
            var board = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            for (var i = 0; i < 3; i++) board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
            board.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            board.Controls.Add(InquiryStageColumn("New inquiries", "New", 0), 0, 0);
            board.Controls.Add(InquiryStageColumn("Quoted", "Quoted", 1), 1, 0);
            board.Controls.Add(InquiryStageColumn("Follow-up", "Follow-Up", 2), 2, 0);
            inquiryContentHost.Controls.Add(board);
        }

        private Control InquiryStageColumn(string title, string stage, int index)
        {
            var column = new RoundedPanel { Dock = DockStyle.Fill, Radius = 10, BackColor = Color.FromArgb(241, 245, 249), BorderColor = Color.FromArgb(241, 245, 249), Padding = new Padding(9), Margin = new Padding(0, 0, index == 2 ? 0 : 12, 0) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.FromArgb(241, 245, 249), Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            var matches = new System.Collections.Generic.List<DataRow>();
            if (inquiryViewData != null)
                foreach (DataRow row in inquiryViewData.Rows)
                    if (InquiryStageMatches(TextValue(row, "Status"), stage)) matches.Add(row);
            var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(241, 245, 249) };
            heading.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(2, 5), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), UseMnemonic = false });
            var count = new Label { Text = matches.Count.ToString("N0"), AutoSize = true, Location = new Point(0, 3), Padding = new Padding(7, 2, 7, 2), BackColor = index == 1 ? Color.FromArgb(219, 234, 254) : Color.FromArgb(254, 243, 199), ForeColor = index == 1 ? Blue : Color.FromArgb(146, 64, 14), Font = new Font("Segoe UI", 7F, FontStyle.Bold) };
            heading.Controls.Add(count);
            heading.Resize += delegate { count.Left = heading.ClientSize.Width - count.Width - 2; };
            var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown, BackColor = Color.FromArgb(241, 245, 249), Padding = new Padding(0, 2, 3, 4), Margin = Padding.Empty };
            cards.SizeChanged += delegate { foreach (Control item in cards.Controls) item.Width = Math.Max(190, cards.ClientSize.Width - 16); };
            foreach (DataRow row in matches) cards.Controls.Add(InquiryCard(row, stage));
            var footer = new LinkLabel { Text = "Showing " + Math.Min(matches.Count, 4) + " of " + matches.Count + "  ·  View all →", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, LinkColor = Muted, ActiveLinkColor = Blue, Font = new Font("Segoe UI", 6.8F), BackColor = Color.FromArgb(241, 245, 249) };
            footer.LinkClicked += delegate { SetInquiryView(true); };
            layout.Controls.Add(heading, 0, 0); layout.Controls.Add(cards, 0, 1); layout.Controls.Add(footer, 0, 2);
            column.Controls.Add(layout);
            return column;
        }

        private static bool InquiryStageMatches(string status, string stage)
        {
            if (stage == "New") return string.IsNullOrWhiteSpace(status) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase);
            if (stage == "Quoted") return string.Equals(status, stage, StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase);
            if (stage == "Follow-Up") return string.Equals(status, stage, StringComparison.OrdinalIgnoreCase) || string.Equals(status, "FollowedUp", StringComparison.OrdinalIgnoreCase);
            return string.Equals(status, stage, StringComparison.OrdinalIgnoreCase);
        }

        private Control InquiryCard(DataRow row, string stage)
        {
            var card = new RoundedPanel { Width = 250, Height = 136, Radius = 8, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(9), Cursor = Cursors.Hand };
            card.Controls.Add(new Label { Text = TextValue(row, "EnquiryCode"), AutoSize = true, Location = new Point(9, 8), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F), UseMnemonic = false });
            var clientName = string.IsNullOrWhiteSpace(TextValue(row, "CompanyName")) ? TextValue(row, "DisplayName") : TextValue(row, "CompanyName");
            card.Controls.Add(new Label { Text = clientName, AutoSize = false, Location = new Point(9, 24), Size = new Size(215, 20), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 9F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            card.Controls.Add(new Label { Text = TextValue(row, "ProductCategory"), AutoSize = false, Location = new Point(9, 48), Size = new Size(215, 17), ForeColor = Navy, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            card.Controls.Add(new Label { Text = InquirySpecSummary(TextValue(row, "Specifications")), AutoSize = false, Location = new Point(9, 66), Size = new Size(215, 16), ForeColor = Muted, Font = new Font("Segoe UI", 6.8F), AutoEllipsis = true, UseMnemonic = false });
            var dateText = row.IsNull("CreatedAt") ? string.Empty : Convert.ToDateTime(row["CreatedAt"]).ToString("dd MMM, hh:mm tt");
            card.Controls.Add(new Label { Text = dateText, AutoSize = false, Location = new Point(9, 84), Size = new Size(215, 15), ForeColor = Muted, Font = new Font("Segoe UI", 6.5F), AutoEllipsis = true, UseMnemonic = false });
            var amount = DecimalValue(row, "EstimatedCost");
            var amountLabel = new Label { Text = amount > 0 ? "PHP " + amount.ToString("N2") : "Quote not prepared", AutoSize = false, Location = new Point(9, 103), Size = new Size(108, 18), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 7F, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false };
            card.Controls.Add(amountLabel);
            var archived = Convert.ToBoolean(row["IsArchived"]);
            var action = ActionButton(archived ? "Restore →" : stage == "New" ? "Prepare quote →" : stage == "Quoted" ? "View quote →" : "Log follow-up →", !archived);
            action.Size = new Size(108, 25); action.Font = new Font("Segoe UI", 6.5F, FontStyle.Bold); action.Location = new Point(card.ClientSize.Width - action.Width - 9, 99);
            card.Resize += delegate { action.Left = card.ClientSize.Width - action.Width - 9; amountLabel.Width = Math.Max(55, action.Left - amountLabel.Left - 6); };
            action.Click += delegate
            {
                SelectEnquiry(row);
                OpenInquiryEditor(row, true, stage == "New" && !archived ? "Quoted" : null);
            };
            card.Controls.Add(action);
            card.Click += delegate { SelectEnquiry(row); };
            return card;
        }

        private static string InquirySpecSummary(string value)
        {
            return string.Join(" · ", (value ?? string.Empty).Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries));
        }

        private void RenderInquiryList()
        {
            inquiryListGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Vertical, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 38, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 48 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            inquiryListGrid.Columns.Clear();
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EnquiryCode", DataPropertyName = "EnquiryCode", HeaderText = "INQUIRY / CLIENT", FillWeight = 24, MinimumWidth = 170 });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductCategory", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 24, MinimumWidth = 170 });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EstimatedCost", DataPropertyName = "EstimatedCost", HeaderText = "ESTIMATED TOTAL", FillWeight = 13, MinimumWidth = 112, DefaultCellStyle = { Format = "'PHP' #,##0.00", Alignment = DataGridViewContentAlignment.MiddleRight } });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "FollowUpDate", DataPropertyName = "FollowUpDate", HeaderText = "FOLLOW-UP DATE", FillWeight = 11, MinimumWidth = 100, DefaultCellStyle = { Format = "dd MMM yyyy" } });
            inquiryListGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "InquiryStatus", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 12, MinimumWidth = 88 });
            inquiryListGrid.Columns.Add(new DataGridViewLinkColumn { Name = "InquiryAction", HeaderText = "ACTION", Text = "View / Quote →", UseColumnTextForLinkValue = true, FillWeight = 16, MinimumWidth = 120, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft, ForeColor = Blue, SelectionForeColor = Blue, Padding = new Padding(8, 0, 4, 0), Font = new Font("Segoe UI", 8F, FontStyle.Bold) } });
            StyleGrid(inquiryListGrid, false);
            inquiryListGrid.RowTemplate.Height = 48;
            inquiryListGrid.DataSource = inquiryViewData;
            inquiryListGrid.CellFormatting += InquiryListCellFormatting;
            inquiryListGrid.CellClick += InquiryListCellClick;
            inquiryListGrid.CellPainting += InquiryListCellPainting;
            inquiryListGrid.SelectionChanged += InquiryListSelectionChanged;
            inquiryListGrid.CellDoubleClick += delegate { if (selectedEnquiry != null) OpenInquiryEditor(selectedEnquiry, true, null); };
            grid = inquiryListGrid;
            inquiryContentHost.Controls.Add(inquiryListGrid);
        }

        private void InquiryListCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (inquiryListGrid == null || e.RowIndex < 0 || e.ColumnIndex < 0 || inquiryListGrid.Columns[e.ColumnIndex].Name != "InquiryAction") return;
            var view = inquiryListGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var archived = Convert.ToBoolean(view.Row["IsArchived"]);
            var actionColor = archived ? Color.FromArgb(21, 128, 61) : Blue;
            e.Value = archived ? "Restore →" : "View / Quote →";
            e.CellStyle.ForeColor = actionColor;
            e.CellStyle.SelectionForeColor = actionColor;
            var linkCell = inquiryListGrid.Rows[e.RowIndex].Cells[e.ColumnIndex] as DataGridViewLinkCell;
            if (linkCell != null) { linkCell.LinkColor = actionColor; linkCell.ActiveLinkColor = actionColor; linkCell.VisitedLinkColor = actionColor; }
            e.FormattingApplied = true;
        }

        private void InquiryListCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (inquiryListGrid == null || e.RowIndex < 0 || e.ColumnIndex < 0 || inquiryListGrid.Columns[e.ColumnIndex].Name != "InquiryAction") return;
            var view = inquiryListGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            SelectEnquiry(row);
            if (Convert.ToBoolean(row["IsArchived"])) ArchiveSelectedEnquiry(this);
            else OpenInquiryEditor(row, true, null);
        }

        private void InquiryListCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (inquiryListGrid == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var view = inquiryListGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            var column = inquiryListGrid.Columns[e.ColumnIndex].Name;
            if (column == "EnquiryCode" || column == "ProductCategory")
            {
                e.PaintBackground(e.CellBounds, true);
                var primary = column == "EnquiryCode" ? TextValue(row, "EnquiryCode") : TextValue(row, "ProductCategory");
                var client = TextValue(row, "DisplayName");
                var company = TextValue(row, "CompanyName");
                var secondary = column == "EnquiryCode" ? client + (string.IsNullOrWhiteSpace(company) ? string.Empty : " · " + company) : InquirySpecSummary(TextValue(row, "Specifications"));
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 14, 18);
                using (var bold = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, primary, bold, bounds, Navy, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                bounds.Y += 18;
                using (var regular = new Font("Segoe UI", 7F)) TextRenderer.DrawText(e.Graphics, secondary, regular, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (column == "InquiryStatus")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = Convert.ToBoolean(row["IsArchived"]);
                var status = archived ? "Archived" : TextValue(row, "Status");
                Color fill;
                Color text;
                if (archived) { fill = ColorTranslator.FromHtml("#F1F5F9"); text = ColorTranslator.FromHtml("#64748B"); }
                else if (string.Equals(status, "New", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase)) { fill = ColorTranslator.FromHtml("#F1F5F9"); text = ColorTranslator.FromHtml("#475569"); }
                else if (string.Equals(status, "Quoted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase)) { fill = ColorTranslator.FromHtml("#DBEAFE"); text = ColorTranslator.FromHtml("#1D4ED8"); }
                else if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "FollowedUp", StringComparison.OrdinalIgnoreCase)) { fill = ColorTranslator.FromHtml("#FEF3C7"); text = ColorTranslator.FromHtml("#B45309"); }
                else { fill = ColorTranslator.FromHtml("#DCFCE7"); text = ColorTranslator.FromHtml("#15803D"); }
                var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + 13, Math.Min(e.CellBounds.Width - 12, 92), 22);
                using (var path = RoundedPath(pill, 10)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 7F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, status, font, pill, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void OrderHistoryCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var dgv = sender as DataGridView;
            if (dgv == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var view = dgv.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            var column = dgv.Columns[e.ColumnIndex].Name;
            if (column == "TicketNumber" || column == "ProductCategory")
            {
                e.PaintBackground(e.CellBounds, true);
                var primary = TextValue(row, column);
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 14, 18);
                if (column == "TicketNumber")
                {
                    using (var bold = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, primary, bold, bounds, Blue, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    var secondary = TextValue(row, "MaterialName") + " · " + DecimalValue(row, "WidthInches").ToString("0.##", CultureInfo.CurrentCulture) + "×" + DecimalValue(row, "HeightInches").ToString("0.##", CultureInfo.CurrentCulture) + " in";
                    using (var bold = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, primary, bold, bounds, Navy, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    bounds.Y += 18;
                    using (var regular = new Font("Segoe UI", 7F)) TextRenderer.DrawText(e.Graphics, secondary, regular, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                e.Handled = true;
            }
            else if (column == "Status")
            {
                e.PaintBackground(e.CellBounds, true);
                var status = TextValue(row, "Status");
                var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + 12, Math.Min(e.CellBounds.Width - 12, 86), 22);
                using (var path = RoundedPath(pill, 10)) using (var brush = new SolidBrush(StatusColor(status))) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 7F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, status, font, pill, StatusTextColor(status), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void InquiryListSelectionChanged(object sender, EventArgs e)
        {
            if (loadingSelection || inquiryListGrid == null || inquiryListGrid.SelectedRows.Count == 0) return;
            var view = inquiryListGrid.SelectedRows[0].DataBoundItem as DataRowView;
            if (view == null) return;
            SelectEnquiry(view.Row);
        }

        private void SelectEnquiry(DataRow row)
        {
            selectedEnquiry = row;
            selectedId = IntValue(row, "EnquiryId");
            if (enquiryClient != null) SelectValue(enquiryClient, IntValue(row, "ClientId"));
            if (enquiryCategory != null) SelectText(enquiryCategory, TextValue(row, "ProductCategory"));
            if (enquirySpecifications != null) SetEnquirySpecifications(TextValue(row, "Specifications"));
            SetNumber(enquiryCost, row, "EstimatedCost");
            if (enquiryStatus != null)
            {
                var status = TextValue(row, "Status");
                if (string.Equals(status, "Open", StringComparison.OrdinalIgnoreCase)) status = "Quoted";
                else if (string.Equals(status, "FollowedUp", StringComparison.OrdinalIgnoreCase)) status = "Follow-Up";
                SelectText(enquiryStatus, status);
            }
            if (enquiryFollowUp != null && !row.IsNull("FollowUpDate"))
            {
                var followUp = Convert.ToDateTime(row["FollowUpDate"]);
                if (followUp >= enquiryFollowUp.MinDate && followUp <= enquiryFollowUp.MaxDate) enquiryFollowUp.Value = followUp;
            }
            UpdateInquiryActions();
        }

        private void UpdateInquiryActions()
        {
            var row = selectedEnquiry;
            var enabled = row != null;
            var archived = enabled && Convert.ToBoolean(row["IsArchived"]);
            if (inquiryEditButton != null) inquiryEditButton.Enabled = enabled && !archived;
            if (inquiryConvertButton != null) inquiryConvertButton.Enabled = enabled && !archived && TextValue(row, "Status") != "Converted";
            if (inquiryArchiveButton != null) { inquiryArchiveButton.Enabled = enabled; inquiryArchiveButton.Text = archived ? "Restore" : "Archive"; }
            if (enquiryArchiveButton != null) { enquiryArchiveButton.Enabled = enabled; enquiryArchiveButton.Text = archived ? "Restore" : "Archive"; }
        }

        private void OpenInquiryEditor(DataRow row, bool editing, string forcedStatus)
        {
            if (_editorFlow == null) return;
            if (editing && row == null) { WarnSelectRow(); return; }
            if (!editing) { selectedId = 0; selectedEnquiry = null; ResetEditorInputs(_editorFlow); }
            else SelectEnquiry(row);
            if (!string.IsNullOrEmpty(forcedStatus)) SelectText(enquiryStatus, forcedStatus);
            if (!editing) UpdateEnquiryEstimate();
            ShowInquiryEditorDialog(editing);
        }

        private void ShowInquiryEditorDialog(bool editing)
        {
            if (_editorFlow == null) return;
            var inputs = new Control[] { enquiryClient, enquiryCategory, enquiryMaterial, enquirySpecifications, enquiryQuantity, enquiryCost, enquiryStatus, enquiryFollowUp };
            var fieldPanels = new Panel[inputs.Length];
            for (var index = 0; index < inputs.Length; index++) fieldPanels[index] = inputs[index].Parent as Panel;
            var title = editing ? "Prepare quote / edit inquiry" : "New customer inquiry";
            using (var dialog = new Form { Text = title, ClientSize = new Size(740, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Font = Font, BackColor = Color.White, AutoScroll = false, AutoScaleMode = AutoScaleMode.Font })
            {
                dialog.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(28, 22), ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent });
                dialog.Controls.Add(new Label { Text = "Complete the details and save to keep customer operations up to date.", AutoSize = true, Location = new Point(28, 56), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent });
                var card = new RoundedPanel { Location = new Point(28, 92), Size = new Size(684, 340), Radius = 12, BackColor = Canvas, BorderColor = Border, Padding = Padding.Empty, AutoScroll = false };
                dialog.Controls.Add(card);
                var labels = new[] { "Client *", "Product Category *", "Material *", "Print Size / Finish *", "Quantity *", "Estimated Total (PHP) *", "Status", "Follow-Up Date" };
                var positions = new[] { new Point(24, 16), new Point(350, 16), new Point(24, 94), new Point(350, 94), new Point(24, 172), new Point(350, 172), new Point(24, 250), new Point(350, 250) };
                for (var index = 0; index < inputs.Length; index++)
                {
                    ConfigureInquiryEditorField(inputs[index], labels[index], positions[index].X, positions[index].Y, 310);
                    if (fieldPanels[index] != null) card.Controls.Add(fieldPanels[index]);
                }

                Button cancelButton;
                Button saveButton;
                if (editing)
                {
                    var archived = Convert.ToBoolean(selectedEnquiry["IsArchived"]);
                    var archiveColor = archived ? ColorTranslator.FromHtml("#15803D") : ColorTranslator.FromHtml("#DC2626");
                    var archiveButton = new Button { Text = archived ? "Restore inquiry" : "Archive inquiry", Size = new Size(136, 38), Location = new Point(28, 452), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = archiveColor, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
                    archiveButton.FlatAppearance.BorderColor = archiveColor;
                    archiveButton.FlatAppearance.BorderSize = 1;
                    archiveButton.Click += delegate
                    {
                        if (ArchiveSelectedEnquiry(dialog))
                        {
                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                    };
                    dialog.Controls.Add(archiveButton);

                    cancelButton = new Button { Text = "Cancel", Size = new Size(94, 38), Location = new Point(280, 452), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
                    cancelButton.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1");
                    cancelButton.FlatAppearance.BorderSize = 1;
                    cancelButton.DialogResult = DialogResult.Cancel;
                    saveButton = new Button { Text = "Save changes", Size = new Size(126, 38), Location = new Point(386, 452), FlatStyle = FlatStyle.Flat, BackColor = Blue, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
                    saveButton.FlatAppearance.BorderColor = Blue;
                    saveButton.FlatAppearance.BorderSize = 0;
                    saveButton.Click += delegate
                    {
                        if (!ValidateInquiryInput(dialog)) return;
                        if (MessageBox.Show(dialog, "Are you sure you want to save this inquiry?", "Confirm Save", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                        if (SaveInquiry(true, dialog))
                        {
                            MessageBox.Show(dialog, "The inquiry was saved successfully.", "Inquiry saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                    };
                    var convertButton = new Button { Text = "Convert to Print Order →", Size = new Size(188, 38), Location = new Point(524, 452), FlatStyle = FlatStyle.Flat, BackColor = Orange, ForeColor = Color.White, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
                    convertButton.FlatAppearance.BorderColor = Orange;
                    convertButton.FlatAppearance.BorderSize = 0;
                    convertButton.Enabled = !archived && !string.Equals(TextValue(selectedEnquiry, "Status"), "Converted", StringComparison.OrdinalIgnoreCase);
                    convertButton.Click += delegate
                    {
                        if (ConvertSelectedEnquiry(dialog))
                        {
                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                    };
                    dialog.Controls.Add(cancelButton);
                    dialog.Controls.Add(saveButton);
                    dialog.Controls.Add(convertButton);
                }
                else
                {
                    cancelButton = ActionButton("Cancel", false);
                    cancelButton.Size = new Size(94, 38);
                    cancelButton.Location = new Point(480, 452);
                    cancelButton.DialogResult = DialogResult.Cancel;
                    saveButton = ActionButton("Create inquiry", true);
                    saveButton.Size = new Size(126, 38);
                    saveButton.Location = new Point(586, 452);
                    saveButton.BackColor = Blue;
                    saveButton.FlatAppearance.BorderColor = Blue;
                    saveButton.Click += delegate
                    {
                        if (!ValidateInquiryInput(dialog)) return;
                        if (MessageBox.Show(dialog, "Are you sure you want to save this inquiry?", "Confirm Save", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                        if (SaveInquiry(false, dialog))
                        {
                            MessageBox.Show(dialog, "The inquiry was saved successfully.", "Inquiry saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            dialog.DialogResult = DialogResult.OK;
                            dialog.Close();
                        }
                    };
                    dialog.Controls.Add(cancelButton);
                    dialog.Controls.Add(saveButton);
                }
                dialog.AcceptButton = saveButton;
                dialog.CancelButton = cancelButton;
                try { dialog.ShowDialog(this); }
                finally
                {
                    foreach (Panel panel in fieldPanels)
                    {
                        if (panel != null)
                        {
                            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
                            _editorFlow.Controls.Add(panel);
                        }
                    }
                }
            }
        }

        private void ConfigureInquiryEditorField(Control input, string labelText, int x, int y, int width)
        {
            var panel = input.Parent as Panel;
            if (panel == null) return;
            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, 62);
            panel.Margin = Padding.Empty;
            panel.Padding = Padding.Empty;
            panel.BackColor = Color.Transparent;
            foreach (Control child in panel.Controls)
            {
                var fieldLabel = child as Label;
                if (fieldLabel != null)
                {
                    fieldLabel.Text = labelText;
                    fieldLabel.Dock = DockStyle.None;
                    fieldLabel.Location = Point.Empty;
                    fieldLabel.Size = new Size(width, 20);
                    fieldLabel.ForeColor = Color.FromArgb(51, 65, 85);
                    fieldLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                }
            }
            input.Dock = DockStyle.None;
            input.Location = new Point(0, 25);
            input.Size = new Size(width, 32);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            input.Font = new Font("Segoe UI", 9F);
        }

        private bool ValidateInquiryInput(IWin32Window owner)
        {
            if (ComboInt(enquiryClient) <= 0)
            {
                MessageBox.Show(owner, "Select a client before saving the inquiry.", "Client required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                enquiryClient.Focus();
                return false;
            }
            if (string.IsNullOrWhiteSpace(ComboText(enquiryCategory)))
            {
                MessageBox.Show(owner, "Select a product category before saving the inquiry.", "Product category required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                enquiryCategory.Focus();
                return false;
            }
            if (ComboInt(enquiryMaterial) <= 0)
            {
                MessageBox.Show(owner, "Select a material before saving the inquiry.", "Material required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                enquiryMaterial.Focus();
                return false;
            }
            if (enquirySpecifications.SelectedIndex < 0 || string.IsNullOrWhiteSpace(ComboText(enquirySpecifications)))
            {
                MessageBox.Show(owner, "Select a print size or finish before saving the inquiry.", "Print size / finish required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                enquirySpecifications.Focus();
                return false;
            }
            if (enquiryQuantity.SelectedIndex < 0 || string.IsNullOrWhiteSpace(ComboText(enquiryQuantity)))
            {
                MessageBox.Show(owner, "Select a quantity before saving the inquiry.", "Quantity required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                enquiryQuantity.Focus();
                return false;
            }
            if (enquiryCost.Value <= 0)
            {
                MessageBox.Show(owner, "Enter an estimated total greater than zero.", "Estimated total required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                enquiryCost.Focus();
                return false;
            }
            return true;
        }

        private bool SaveInquiry(bool editing, IWin32Window owner = null)
        {
            if (owner == null) owner = this;
            var clientId = ComboInt(enquiryClient);
            if (!ValidateInquiryInput(owner)) return false;
            if (editing && selectedId <= 0) return false;
            var specifications = BuildEnquirySpecifications();
            foreach (DataRow existing in repository.GetEnquiries(string.Empty, true).Rows)
            {
                if (IntValue(existing, "EnquiryId") == (editing ? selectedId : 0) || Convert.ToBoolean(existing["IsArchived"]) || TextValue(existing, "Status") == "Converted") continue;
                var createdToday = !existing.IsNull("CreatedAt") && Convert.ToDateTime(existing["CreatedAt"]).Date == DateTime.Today;
                if (createdToday && IntValue(existing, "ClientId") == clientId && TextValue(existing, "ProductCategory") == ComboText(enquiryCategory) && TextValue(existing, "Specifications") == specifications)
                {
                    MessageBox.Show(owner, "An active inquiry with these client and print specifications already exists for today.", "Duplicate inquiry", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            if (editing) repository.UpdateEnquiry(selectedId, clientId, ComboText(enquiryCategory), specifications, enquiryCost.Value, ComboText(enquiryStatus), enquiryFollowUp.Value);
            else
            {
                repository.AddEnquiry(clientId, ComboText(enquiryCategory), specifications, enquiryCost.Value, ComboText(enquiryStatus), enquiryFollowUp.Value);
                if (enquiryArchiveView != null) enquiryArchiveView.SelectedIndex = 0;
                if (inquiryCategoryFilter != null) inquiryCategoryFilter.SelectedIndex = 0;
            }
            selectedId = 0;
            selectedEnquiry = null;
            LoadEnquiries();
            return true;
        }

        private void UpdateEnquiryArchiveButton()
        {
            UpdateInquiryActions();
            if (enquiryUpdateButton != null) enquiryUpdateButton.Enabled = selectedEnquiry != null && !Convert.ToBoolean(selectedEnquiry["IsArchived"]);
            if (enquiryConvertButton != null) enquiryConvertButton.Enabled = selectedEnquiry != null && !Convert.ToBoolean(selectedEnquiry["IsArchived"]) && TextValue(selectedEnquiry, "Status") != "Converted";
        }

        private ComboBox AddPresetSelector(string label, string[] choices)
        {
            var field = NewFieldPanel(label, 185);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 8.5F), DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false };
            combo.Items.AddRange(choices);
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            field.Controls.Add(combo);
            _editorFlow.Controls.Add(field);
            return combo;
        }

        private string BuildEnquirySpecifications()
        {
            return string.Join(" | ", new[] { ComboText(enquirySpecifications), ComboText(enquiryQuantity), ComboText(enquiryMaterial) });
        }

        private void SetEnquirySpecifications(string value)
        {
            var parts = (value ?? string.Empty).Split(new[] { " | " }, StringSplitOptions.None);
            SelectPreset(enquirySpecifications, parts.Length > 0 ? parts[0] : string.Empty);
            SelectPreset(enquiryQuantity, parts.Length > 1 ? parts[1] : string.Empty);
            SelectPreset(enquiryMaterial, parts.Length > 2 ? parts[2] : string.Empty);
            if (parts.Length <= 1 && !string.IsNullOrWhiteSpace(value)) SelectPreset(enquirySpecifications, value);
        }

        private static void SelectPreset(ComboBox combo, string value)
        {
            if (combo == null || string.IsNullOrWhiteSpace(value)) return;
            var index = combo.FindStringExact(value);
            if (index < 0)
            {
                if (combo.DataSource != null) return;
                combo.Items.Add(value);
                index = combo.Items.Count - 1;
            }
            combo.SelectedIndex = index;
        }

        private void UpdateEnquiryEstimate()
        {
            if (enquiryCost == null || enquiryMaterial == null || enquiryQuantity == null) return;
            var material = enquiryMaterial.SelectedItem as DataRowView;
            if (material == null) return;
            var quantityText = ComboText(enquiryQuantity).Split(' ')[0].Replace(",", string.Empty);
            int quantity;
            if (!int.TryParse(quantityText, out quantity)) return;
            var proposed = DecimalValue(material.Row, "UnitCost") * quantity;
            enquiryCost.Value = Math.Min(enquiryCost.Maximum, Math.Max(enquiryCost.Minimum, proposed));
        }

        private void ShowOrders()
        {
            ClearPage("Print Orders");
            selectedOrder = null;
            orderStatusFilter = "All orders";
            _editorFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(12), Margin = Padding.Empty };
            orderClient = AddClientSelector("Client");
            orderService = AddServiceSelector("Service");
            orderMaterial = AddMaterialSelector("Material");
            orderMaterial.SelectedValueChanged += delegate { UpdateMaterialAvailability(); UpdateOrderPrice(); };
            orderService.SelectedValueChanged += delegate { UpdateOrderPrice(); };
            orderStock = AddInlineStatusField("Material Stock Availability", "Choose a material to view stock.");
            orderWidth = AddNumberField("Width (in)", 105, 0, 10000, 2); orderHeight = AddNumberField("Height (in)", 105, 0, 10000, 2); orderQuantity = AddNumberField("Quantity", 105, 1, 100000, 0);
            orderArtwork = AddTextField("Artwork Notes", 260);
            SetPlaceholder(orderArtwork, "Enter artwork file name, size, or finishing notes...");
            orderStatus = AddComboField("Status", new[] { "Pending", "In Production", "Ready for Pickup", "Completed" });
            var dueDateField = NewFieldPanel("Due Date", 194);
            orderDueDate = new DateTimePicker { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(7) };
            dueDateField.Controls.Add(orderDueDate);
            _editorFlow.Controls.Add(dueDateField);
            orderSubtotal = AddInlineStatusField("Subtotal", "PHP 0.00"); orderDiscount = AddNumberField("Discount (PHP)", 125, 0, 100000000, 2); orderTotal = AddInlineStatusField("Total Amount", "PHP 0.00");
            orderWidth.ValueChanged += delegate { UpdateOrderPrice(); }; orderHeight.ValueChanged += delegate { UpdateOrderPrice(); }; orderQuantity.ValueChanged += delegate { UpdateOrderPrice(); }; orderDiscount.ValueChanged += delegate { UpdateOrderPrice(); };

            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(BuildOrderPageHeader(), 0, 0);
            page.Controls.Add(BuildOrderToolbar(), 0, 1);
            page.Controls.Add(BuildOrderQueueCard(), 0, 2);
            contentPanel.Controls.Add(page);
            UpdateMaterialAvailability(); UpdateOrderPrice();
            LoadOrderQueue();
        }

        private Control BuildOrderPageHeader()
        {
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  PRINT ORDERS", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Print Orders", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var create = ActionButton("＋  Create order", true); create.Size = new Size(148, 38); create.Anchor = AnchorStyles.Top | AnchorStyles.Right; create.Click += delegate { OpenOrderEditor(null, false); };
            header.Controls.Add(create); header.Resize += delegate { create.Left = header.ClientSize.Width - create.Width; };
            return header;
        }

        private Control BuildOrderMetrics()
        {
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 6) };
            for (var i = 0; i < 4; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            orderMetricValues = new Label[4];
            metrics.Controls.Add(OrderMetric("Queued orders", "Waiting for production", 0), 0, 0);
            metrics.Controls.Add(OrderMetric("In production", "Printing and finishing", 1), 1, 0);
            metrics.Controls.Add(OrderMetric("Ready for pickup", "Notify customers to collect", 2), 2, 0);
            metrics.Controls.Add(OrderMetric("Due today", "Prioritize customer handoff", 3), 3, 0);
            return metrics;
        }

        private Control OrderMetric(string title, string detail, int index)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14) };
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(18, 14), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, UseMnemonic = false });
            AddKpiBadge(card, index == 0 ? "Pending" : index == 1 ? "Printing" : index == 2 ? "Complete" : "Urgent");
            orderMetricValues[index] = new Label { Text = "0", AutoSize = true, Location = new Point(18, 40), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 17F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false };
            card.Controls.Add(orderMetricValues[index]);
            card.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(18, 82), ForeColor = index == 3 ? Color.FromArgb(185, 28, 28) : Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, UseMnemonic = false });
            return card;
        }

        private Control BuildOrderToolbar()
        {
            var tools = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145F));
            tools.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            var searchHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 3, 8, 3) };
            searchHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchHost.Width - 1, searchHost.Height - 1); };
            searchHost.Controls.Add(new Label { Text = "⌕", Size = new Size(18, 18), Location = new Point(12, 9), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, Font = new Font("Segoe UI", 12F), BackColor = Color.White, UseMnemonic = false });
            orderSearchBox = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), Location = new Point(36, 9), Size = new Size(392, 20), AutoSize = false, AccessibleName = "Search order ID, client or print job" };
            SetPlaceholder(orderSearchBox, "Search order ID, client, or print job...");
            orderSearchBox.TextChanged += delegate { LoadOrderQueue(); };
            searchHost.Resize += delegate { if (orderSearchBox != null) orderSearchBox.Width = Math.Max(100, searchHost.ClientSize.Width - 48); };
            searchHost.Controls.Add(orderSearchBox);
            orderServiceFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 3, 0, 3), AccessibleName = "Filter print orders by service" };
            orderServiceFilter.DrawItem += OrderFilterDrawItem;
            orderServiceFilter.Items.Add("All services");
            foreach (var category in repository.GetActiveServiceCategories()) orderServiceFilter.Items.Add(category);
            orderServiceFilter.SelectedIndex = 0; orderServiceFilter.SelectedIndexChanged += delegate { LoadOrderQueue(); };
            orderDueFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 3, 0, 3), AccessibleName = "Filter print orders by due date" };
            orderDueFilter.DrawItem += OrderFilterDrawItem;
            orderDueFilter.Items.AddRange(new object[] { "Any due date", "Due today", "Overdue", "Next 7 days" });
            orderDueFilter.SelectedIndex = 0; orderDueFilter.SelectedIndexChanged += delegate { LoadOrderQueue(); };
            tools.Controls.Add(searchHost, 0, 0); tools.Controls.Add(orderServiceFilter, 1, 0); tools.Controls.Add(orderDueFilter, 2, 0);
            return tools;
        }

        private Control BuildOrderQueueCard()
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = Padding.Empty };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            var labels = new[] { "All orders", "Queued", "Printing", "Complete", "Ready", "Archived" };
            orderStatusTabs = new Button[labels.Length];
            for (var i = 0; i < labels.Length; i++)
            {
                var status = labels[i]; var index = i;
                var tab = new Button { Text = status, Tag = status, Size = new Size(i == 0 ? 106 : status == "Archived" ? 90 : 82, 31), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Blue, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
                tab.FlatAppearance.BorderSize = 0; tab.Height = 34; tab.Click += delegate { SetOrderStatusFilter(status); };
                tab.Paint += delegate(object sender, PaintEventArgs e)
                {
                    var item = (Button)sender;
                    if (Convert.ToString(item.Tag) == orderStatusFilter)
                        using (var brush = new SolidBrush(Blue)) e.Graphics.FillRectangle(brush, 0, item.Height - 3, item.Width, 3);
                };
                orderStatusTabs[index] = tab; tabs.Controls.Add(tab);
            }
            orderQueueGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ScrollBars = ScrollBars.Vertical, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 32, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 54 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "ORDER / CLIENT", FillWeight = 122, MinimumWidth = 142 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ProductCategory", DataPropertyName = "ProductCategory", HeaderText = "PRINT JOB", FillWeight = 112, MinimumWidth = 105 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantity", DataPropertyName = "Quantity", HeaderText = "QTY", FillWeight = 50, MinimumWidth = 48 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "DueDate", DataPropertyName = "DueDate", HeaderText = "DUE DATE", FillWeight = 80, MinimumWidth = 78, DefaultCellStyle = { Format = "dd MMM yyyy" } });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TotalAmount", DataPropertyName = "TotalAmount", HeaderText = "ORDER TOTAL", FillWeight = 82, MinimumWidth = 90, DefaultCellStyle = { Format = "'PHP' #,##0.00" } });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", DataPropertyName = "Status", HeaderText = "STATUS", FillWeight = 74, MinimumWidth = 75 });
            orderQueueGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Action", DataPropertyName = "TicketNumber", HeaderText = "ACTION", FillWeight = 78, MinimumWidth = 82 });
            StyleGrid(orderQueueGrid, false);
            orderQueueGrid.RowTemplate.Height = 54;
            orderQueueGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            orderQueueGrid.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.Single;
            orderQueueGrid.CellPainting += OrderQueueCellPainting;
            orderQueueGrid.SelectionChanged += OrderQueueSelectionChanged;
            orderQueueGrid.CellDoubleClick += delegate { if (selectedOrder != null) OpenOrderEditor(selectedOrder, true); };
            orderQueueGrid.CellClick += OrderQueueCellClick;
            orderQueueHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            orderQueueHost.Controls.Add(orderQueueGrid);
            orderQueueFooter = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.White };
            layout.Controls.Add(tabs, 0, 0); layout.Controls.Add(orderQueueHost, 0, 1); layout.Controls.Add(orderQueueFooter, 0, 2);
            card.Controls.Add(layout);
            UpdateOrderTabStyles();
            return card;
        }

        private void SetOrderStatusFilter(string status)
        {
            orderStatusFilter = status;
            UpdateOrderTabStyles();
            ApplyOrderFilters();
        }

        private void UpdateOrderTabStyles()
        {
            if (orderStatusTabs == null) return;
            foreach (var tab in orderStatusTabs)
            {
                var active = Convert.ToString(tab.Tag) == orderStatusFilter;
                tab.ForeColor = active ? Blue : Muted;
                tab.BackColor = Color.White;
                tab.FlatAppearance.BorderColor = active ? Blue : Color.White;
            }
        }

        private void LoadOrderQueue()
        {
            if (orderQueueGrid == null || orderQueueGrid.IsDisposed) return;
            try
            {
                var search = orderSearchBox == null ? string.Empty : orderSearchBox.Text;
                var allOrders = repository.GetAllOrders();
                orderQueueData = string.IsNullOrWhiteSpace(search) ? allOrders : repository.SearchOrders(search);
                UpdateOrderTabCounts(allOrders);
                ApplyOrderFilters();
            }
            catch (Exception ex) { MessageBox.Show(this, "Print orders could not be loaded. " + ex.Message, "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void UpdateOrderTabCounts(DataTable orders)
        {
            if (orders == null || orderStatusTabs == null) return;
            var queued = 0; var printing = 0; var complete = 0; var archived = 0; var active = 0;
            foreach (DataRow row in orders.Rows)
            {
                if (IsOrderArchived(row)) { archived++; continue; }
                active++;
                var status = NormalizeOrderStatus(TextValue(row, "Status"));
                if (status == "Queued") queued++;
                else if (status == "Printing") printing++;
                else if (status == "Complete") complete++;
            }
            var ready = 0;
            foreach (DataRow row in orders.Rows)
                if (!IsOrderArchived(row) && IsReadyForPickup(TextValue(row, "Status"))) ready++;
            orderStatusTabs[0].Text = "All orders (" + active.ToString("N0") + ")";
            orderStatusTabs[1].Text = "Queued (" + queued.ToString("N0") + ")";
            orderStatusTabs[2].Text = "Printing (" + printing.ToString("N0") + ")";
            orderStatusTabs[3].Text = "Complete (" + complete.ToString("N0") + ")";
            orderStatusTabs[4].Text = "Ready (" + ready.ToString("N0") + ")";
            orderStatusTabs[5].Text = "Archived (" + archived.ToString("N0") + ")";
        }

        private void UpdateOrderMetrics(DataTable orders)
        {
            if (orders == null || orderMetricValues == null) return;
            var queued = 0; var printing = 0; var ready = 0; var dueToday = 0;
            foreach (DataRow row in orders.Rows)
            {
                if (IsOrderArchived(row)) continue;
                var rawStatus = TextValue(row, "Status");
                var status = NormalizeOrderStatus(rawStatus);
                if (status == "Queued") queued++;
                else if (status == "Printing") printing++;
                if (string.Equals(rawStatus, "Ready for Pickup", StringComparison.OrdinalIgnoreCase) || string.Equals(rawStatus, "ReadyForPickup", StringComparison.OrdinalIgnoreCase)) ready++;
                if (!row.IsNull("DueDate") && Convert.ToDateTime(row["DueDate"]).Date == DateTime.Today && !string.Equals(rawStatus, "Completed", StringComparison.OrdinalIgnoreCase)) dueToday++;
            }
            orderMetricValues[0].Text = queued.ToString("N0"); orderMetricValues[1].Text = printing.ToString("N0"); orderMetricValues[2].Text = ready.ToString("N0"); orderMetricValues[3].Text = dueToday.ToString("N0");
        }

        private static string NormalizeOrderStatus(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Queued";
            if (string.Equals(value, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "PrePress", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "OnHoldFileIssue", StringComparison.OrdinalIgnoreCase)) return "Queued";
            if (string.Equals(value, "In Production", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Printing", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "Pre-Press", StringComparison.OrdinalIgnoreCase)) return "Printing";
            if (IsReadyForPickup(value) || string.Equals(value, "Completed", StringComparison.OrdinalIgnoreCase)) return "Complete";
            return value;
        }

        private static bool IsReadyForPickup(string value)
        {
            return string.Equals(value, "Ready for Pickup", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "ReadyForPickup", StringComparison.OrdinalIgnoreCase);
        }

        private void ApplyOrderFilters()
        {
            if (orderQueueData == null || orderQueueGrid == null || orderQueueGrid.IsDisposed) return;
            var filtered = orderQueueData.Clone();
            var service = orderServiceFilter == null || orderServiceFilter.SelectedIndex <= 0 ? string.Empty : Convert.ToString(orderServiceFilter.SelectedItem);
            var dueMode = orderDueFilter == null ? 0 : orderDueFilter.SelectedIndex;
            foreach (DataRow row in orderQueueData.Rows)
            {
                var archived = IsOrderArchived(row);
                var status = NormalizeOrderStatus(OrderStatusValue(row));
                if (orderStatusFilter == "Archived" && !archived) continue;
                if (orderStatusFilter != "Archived" && archived) continue;
                if (orderStatusFilter == "Ready" && (!IsReadyForPickup(TextValue(row, "Status")) || archived)) continue;
                if (orderStatusFilter != "All orders" && orderStatusFilter != "Archived" && orderStatusFilter != "Ready" && (archived || status != orderStatusFilter)) continue;
                if (!string.IsNullOrEmpty(service) && !string.Equals(TextValue(row, "ProductCategory"), service, StringComparison.OrdinalIgnoreCase)) continue;
                var due = row.IsNull("DueDate") ? DateTime.MinValue : Convert.ToDateTime(row["DueDate"]).Date;
                if (dueMode == 1 && due != DateTime.Today) continue;
                if (dueMode == 2 && (due == DateTime.MinValue || due >= DateTime.Today)) continue;
                if (dueMode == 3 && (due < DateTime.Today || due > DateTime.Today.AddDays(7))) continue;
                filtered.ImportRow(row);
            }
            selectedOrder = null;
            selectedId = 0;
            loadingSelection = true;
            orderQueueGrid.DataSource = filtered;
            loadingSelection = false;
            orderQueueFooter.Text = "Showing " + filtered.Rows.Count.ToString("N0") + " orders";
            UpdateOrderActionState();
        }

        private void OrderQueueSelectionChanged(object sender, EventArgs e)
        {
            if (loadingSelection || orderQueueGrid == null || orderQueueGrid.SelectedRows.Count == 0) return;
            var view = orderQueueGrid.SelectedRows[0].DataBoundItem as DataRowView;
            if (view == null) return;
            selectedOrder = view.Row; selectedId = IntValue(selectedOrder, "PrintOrderId");
            UpdateOrderActionState();
        }

        private void UpdateOrderActionState()
        {
            if (orderQueueGrid != null) orderQueueGrid.Invalidate();
        }

        private void OrderQueueCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || orderQueueGrid.Columns[e.ColumnIndex].Name != "Action") return;
            var view = orderQueueGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            selectedOrder = view.Row;
            selectedId = IntValue(selectedOrder, "PrintOrderId");
            if (IsOrderArchived(selectedOrder))
            {
                if (MessageBox.Show(this, "Restore this print order to the active queue?", "Restore order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    SetOrderArchived(selectedOrder, false);
                return;
            }
            OpenOrderEditor(selectedOrder, true);
        }

        private void OrderQueueCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var column = orderQueueGrid.Columns[e.ColumnIndex].Name;
            var rowView = orderQueueGrid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (rowView == null) return;
            var row = rowView.Row;
            if (column == "DueDate")
            {
                e.PaintBackground(e.CellBounds, true);
                var dueDate = row.IsNull("DueDate") ? DateTime.MaxValue : Convert.ToDateTime(row["DueDate"]).Date;
                var urgent = dueDate <= DateTime.Today && !IsOrderArchived(row) && !string.Equals(OrderStatusValue(row), "Completed", StringComparison.OrdinalIgnoreCase);
                TextRenderer.DrawText(e.Graphics, dueDate == DateTime.MaxValue ? "" : dueDate.ToString("dd MMM yyyy"), orderQueueGrid.Font, e.CellBounds, urgent ? Color.FromArgb(194, 65, 12) : Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.LeftAndRightPadding);
                e.Handled = true;
                return;
            }
            if (column == "Status")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsOrderArchived(row);
                var status = NormalizeOrderStatus(OrderStatusValue(row));
                var fill = archived ? ColorTranslator.FromHtml("#F1F5F9") : status == "Complete" ? Color.FromArgb(220, 252, 231) : status == "Queued" ? Color.FromArgb(254, 243, 199) : Color.FromArgb(219, 234, 254);
                var fore = archived ? ColorTranslator.FromHtml("#64748B") : status == "Complete" ? Color.FromArgb(21, 128, 61) : status == "Queued" ? Color.FromArgb(180, 83, 9) : Color.FromArgb(29, 78, 216);
                var text = archived ? "Archived" : status == "Complete" ? "Complete" : status == "Queued" ? "Queued" : "Printing";
                var width = Math.Min(e.CellBounds.Width - 10, Math.Max(58, TextRenderer.MeasureText(text, orderQueueGrid.Font).Width + 18));
                var pill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 20) / 2, width, 20);
                using (var path = RoundedPath(pill, 9)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 7F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, text, font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
                return;
            }
            if (column == "TicketNumber" || column == "ProductCategory")
            {
                e.PaintBackground(e.CellBounds, true);
                var primary = column == "TicketNumber" ? TextValue(row, "TicketNumber") : TextValue(row, "ProductCategory");
                var secondary = column == "TicketNumber" ? TextValue(row, "ClientName") : TextValue(row, "MaterialName");
                if (column == "ProductCategory")
                {
                    var size = TextValue(row, "WidthInches") + " × " + TextValue(row, "HeightInches") + " in";
                    if (TextValue(row, "WidthInches") == "0" || TextValue(row, "HeightInches") == "0") size = string.Empty;
                    secondary = string.IsNullOrWhiteSpace(secondary) ? size : secondary + (string.IsNullOrWhiteSpace(size) ? string.Empty : " · " + size);
                }
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 8, e.CellBounds.Width - 14, 18);
                using (var bold = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, primary, bold, bounds, ColorTranslator.FromHtml("#0F172A"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                bounds.Y += 20;
                using (var regular = new Font("Segoe UI", 7F)) TextRenderer.DrawText(e.Graphics, secondary, regular, bounds, Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
                return;
            }
            if (column == "Action")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsOrderArchived(row);
                using (var font = new Font("Segoe UI", 7F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, archived ? "Restore →" : "View order →", font, e.CellBounds, archived ? ColorTranslator.FromHtml("#15803D") : Blue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void OpenOrderEditor(DataRow row, bool editing)
        {
            if (_editorFlow == null || orderQueueGrid == null) return;
            if (editing && row == null) { WarnSelectRow(); return; }
            if (editing)
            {
                selectedOrder = row;
                selectedId = IntValue(row, "PrintOrderId");
                SelectValue(orderClient, IntValue(row, "ClientId"));
                SelectValue(orderMaterial, IntValue(row, "MaterialId"));
                SelectServiceCategory(TextValue(row, "ProductCategory"));
                var status = OrderStatusValue(row);
                if (status == "Queued" || status == "PrePress" || status == "OnHoldFileIssue") status = "Pending";
                else if (status == "Printing" || status == "Pre-Press") status = "In Production";
                else if (status == "ReadyForPickup") status = "Ready for Pickup";
                SelectText(orderStatus, status);
                SetNumber(orderWidth, row, "WidthInches"); SetNumber(orderHeight, row, "HeightInches"); SetNumber(orderQuantity, row, "Quantity"); SetText(orderArtwork, row, "ArtworkNotes"); SetNumber(orderDiscount, row, "DiscountAmount");
            }
            else
            {
                selectedOrder = null; selectedId = 0;
                ResetEditorInputs(_editorFlow);
                orderDueDate.Value = DateTime.Today.AddDays(7);
                if (preferredOrderClientId > 0) SelectValue(orderClient, preferredOrderClientId);
                preferredOrderClientId = 0;
                SelectText(orderStatus, "Pending");
            }
            UpdateMaterialAvailability(); UpdateOrderPrice();
            if (editing) OpenEditOrderDialog(row);
            else OpenCreateOrderDialog();
        }

        private void OpenEditOrderDialog(DataRow row)
        {
            using (var dialog = new Form { Text = "View order · " + TextValue(row, "TicketNumber"), ClientSize = new Size(740, 560), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White, AutoScroll = false, AutoScaleMode = AutoScaleMode.Font })
            {
                var title = new Label { Text = "View order", Location = new Point(28, 22), Size = new Size(684, 30), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#1E3A8A"), Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent };
                var subtitle = new Label { Text = TextValue(row, "TicketNumber") + " · " + TextValue(row, "ClientName"), Location = new Point(28, 56), Size = new Size(684, 24), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9.5F), BackColor = Color.Transparent };
                var card = new Panel { Location = new Point(28, 92), Size = new Size(684, 392), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = Padding.Empty };
                card.Paint += delegate(object sender, PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (var pen = new Pen(Border)) using (var path = RoundedPath(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 12)) e.Graphics.DrawPath(pen, path); };
                var panels = new[] { orderClient.Parent as Panel, orderService.Parent as Panel, orderMaterial.Parent as Panel, orderStock.Parent as Panel, orderWidth.Parent as Panel, orderHeight.Parent as Panel, orderQuantity.Parent as Panel, orderDueDate.Parent as Panel, orderArtwork.Parent as Panel, orderStatus.Parent as Panel, orderDiscount.Parent as Panel, orderTotal.Parent as Panel };
                ConfigureOrderEditorField(card, orderClient, "Client *", 24, 20, 200);
                ConfigureOrderEditorField(card, orderService, "Service *", 242, 20, 200);
                ConfigureOrderEditorField(card, orderMaterial, "Material *", 460, 20, 200);
                ConfigureOrderEditorField(card, orderStock, "Material Stock Availability", 24, 106, 200);
                ConfigureOrderEditorField(card, orderWidth, "Width (in) *", 242, 106, 130);
                ConfigureOrderEditorField(card, orderHeight, "Height (in) *", 386, 106, 130);
                ConfigureOrderEditorField(card, orderQuantity, "Quantity *", 530, 106, 130);
                ConfigureOrderEditorField(card, orderDueDate, "Due Date *", 24, 192, 200);
                ConfigureOrderEditorField(card, orderArtwork, "Artwork Notes *", 242, 192, 268);
                ConfigureOrderEditorField(card, orderStatus, "Status *", 524, 192, 136);
                ConfigureOrderEditorField(card, orderDiscount, "Discount (PHP)", 24, 278, 310);
                ConfigureOrderEditorField(card, orderTotal, "Total Amount", 350, 278, 310);
                orderClient.Enabled = false;
                orderStock.Text = "Select material";
                orderStock.AutoEllipsis = false;
                orderStock.TextAlign = ContentAlignment.MiddleCenter;
                orderStock.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                orderArtwork.Height = 34; orderArtwork.Multiline = false; orderArtwork.Font = new Font("Segoe UI", 9.5F); orderArtwork.BorderStyle = BorderStyle.FixedSingle;
                orderTotal.Font = new Font("Segoe UI", 14F, FontStyle.Bold); orderTotal.ForeColor = ColorTranslator.FromHtml("#1E3A8A"); orderTotal.TextAlign = ContentAlignment.MiddleCenter;
                var archived = IsOrderArchived(row);
                var archive = new Button { Text = archived ? "Restore order" : "Archive order", Location = new Point(28, 502), Size = new Size(136, 38), BackColor = Color.White, ForeColor = archived ? ColorTranslator.FromHtml("#15803D") : ColorTranslator.FromHtml("#DC2626"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                archive.FlatAppearance.BorderColor = archive.ForeColor; archive.FlatAppearance.BorderSize = 1;
                archive.Click += delegate
                {
                    var prompt = archived ? "Restore this print order to the active queue?" : "Archive this print order?";
                    if (MessageBox.Show(dialog, prompt, archived ? "Restore order" : "Archive order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    SetOrderArchived(row, !archived);
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                var cancel = new Button { Text = "Cancel", Location = new Point(472, 502), Size = new Size(104, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand };
                cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1;
                var save = new Button { Text = "Save changes", Location = new Point(588, 502), Size = new Size(124, 38), BackColor = ColorTranslator.FromHtml("#F97316"), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                save.FlatAppearance.BorderSize = 0;
                save.Click += delegate
                {
                    if (!ValidateCreateOrder(dialog)) return;
                    if (MessageBox.Show(dialog, "Are you sure you want to save these order changes?", "Confirm changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (!SaveOrder(true)) return;
                    MessageBox.Show(dialog, "The print order was updated successfully.", "Order updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                dialog.Controls.Add(card); dialog.Controls.Add(title); dialog.Controls.Add(subtitle); dialog.Controls.Add(archive); dialog.Controls.Add(cancel); dialog.Controls.Add(save);
                dialog.AcceptButton = save; dialog.CancelButton = cancel;
                try { dialog.ShowDialog(this); }
                finally
                {
                    orderClient.Enabled = true;
                    foreach (var panel in panels)
                    {
                        if (panel == null) continue;
                        if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
                        panel.Location = Point.Empty;
                        _editorFlow.Controls.Add(panel);
                    }
                }
            }
        }

        private void OpenCreateOrderDialog()
        {
            if (_editorFlow == null || orderQueueGrid == null) return;
            using (var dialog = new Form { Text = "Create print order", ClientSize = new Size(740, 560), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White, AutoScroll = false, AutoScaleMode = AutoScaleMode.Font })
            {
                var title = new Label { Text = "Create print order", Location = new Point(28, 22), Size = new Size(684, 30), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#1E3A8A"), Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent };
                var subtitle = new Label { Text = "Complete the details and save to keep customer operations up to date.", Location = new Point(28, 56), Size = new Size(684, 24), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9.5F), BackColor = Color.Transparent };
                var card = new Panel { Location = new Point(28, 92), Size = new Size(684, 392), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = Padding.Empty };
                card.Paint += delegate(object sender, PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (var pen = new Pen(Border)) using (var path = RoundedPath(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 12)) e.Graphics.DrawPath(pen, path); };
                var panels = new[] { orderClient.Parent as Panel, orderService.Parent as Panel, orderMaterial.Parent as Panel, orderStock.Parent as Panel, orderWidth.Parent as Panel, orderHeight.Parent as Panel, orderQuantity.Parent as Panel, orderDueDate.Parent as Panel, orderArtwork.Parent as Panel, orderStatus.Parent as Panel, orderDiscount.Parent as Panel, orderTotal.Parent as Panel };
                ConfigureOrderEditorField(card, orderClient, "Client *", 24, 20, 200);
                ConfigureOrderEditorField(card, orderService, "Service *", 242, 20, 200);
                ConfigureOrderEditorField(card, orderMaterial, "Material *", 460, 20, 200);
                ConfigureOrderEditorField(card, orderStock, "Material Stock Availability", 24, 106, 200);
                ConfigureOrderEditorField(card, orderWidth, "Width (in) *", 242, 106, 130);
                ConfigureOrderEditorField(card, orderHeight, "Height (in) *", 386, 106, 130);
                ConfigureOrderEditorField(card, orderQuantity, "Quantity *", 530, 106, 130);
                ConfigureOrderEditorField(card, orderDueDate, "Due Date *", 24, 192, 200);
                ConfigureOrderEditorField(card, orderArtwork, "Artwork Notes *", 242, 192, 268);
                ConfigureOrderEditorField(card, orderStatus, "Initial Status *", 524, 192, 136);
                ConfigureOrderEditorField(card, orderDiscount, "Discount (PHP)", 24, 278, 310);
                ConfigureOrderEditorField(card, orderTotal, "Total Amount", 350, 278, 310);
                orderStock.Text = "Select material";
                orderStock.AutoEllipsis = false;
                orderStock.TextAlign = ContentAlignment.MiddleCenter;
                orderStock.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                orderStock.BackColor = ColorTranslator.FromHtml("#EFF6FF");
                orderTotal.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
                orderTotal.ForeColor = ColorTranslator.FromHtml("#1E3A8A");
                orderTotal.TextAlign = ContentAlignment.MiddleCenter;
                orderArtwork.Height = 34;
                orderArtwork.Multiline = false;
                orderArtwork.Font = new Font("Segoe UI", 9.5F);
                orderArtwork.BorderStyle = BorderStyle.FixedSingle;
                var cancel = new Button { Text = "Cancel", Location = new Point(480, 502), Size = new Size(96, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand };
                cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1");
                cancel.FlatAppearance.BorderSize = 1;
                var create = new Button { Text = "Create order", Location = new Point(588, 502), Size = new Size(124, 38), BackColor = ColorTranslator.FromHtml("#F97316"), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                create.FlatAppearance.BorderSize = 0;
                create.Click += delegate
                {
                    if (!ValidateCreateOrder(dialog)) return;
                    if (MessageBox.Show(dialog, "Are you sure you want to create this print order?", "Confirm order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (!SaveOrder(false)) return;
                    MessageBox.Show(dialog, "The print order was created successfully.", "Order created", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };
                dialog.Controls.Add(card);
                dialog.Controls.Add(title);
                dialog.Controls.Add(subtitle);
                dialog.Controls.Add(cancel);
                dialog.Controls.Add(create);
                dialog.AcceptButton = create;
                dialog.CancelButton = cancel;
                try { dialog.ShowDialog(this); }
                finally
                {
                    foreach (var panel in panels)
                    {
                        if (panel == null) continue;
                        if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
                        panel.Location = Point.Empty;
                        _editorFlow.Controls.Add(panel);
                    }
                }
            }
        }

        private void ConfigureOrderEditorField(Control parent, Control input, string labelText, int x, int y, int width)
        {
            var panel = input.Parent as Panel;
            if (panel == null) return;
            if (panel.Parent != null) panel.Parent.Controls.Remove(panel);
            panel.Location = new Point(x, y);
            panel.Size = new Size(width, 70);
            panel.Margin = Padding.Empty;
            panel.Padding = Padding.Empty;
            panel.BackColor = Color.Transparent;
            foreach (Control child in panel.Controls)
            {
                var fieldLabel = child as Label;
                if (fieldLabel == null || child == input) continue;
                fieldLabel.Text = labelText;
                fieldLabel.Dock = DockStyle.None;
                fieldLabel.Location = Point.Empty;
                fieldLabel.Size = new Size(width, 20);
                fieldLabel.ForeColor = ColorTranslator.FromHtml("#1E293B");
                fieldLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                fieldLabel.BackColor = Color.Transparent;
            }
            input.Dock = DockStyle.None;
            input.Location = new Point(0, 24);
            input.Size = new Size(width, 34);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            if (!(input is DateTimePicker)) input.Font = new Font("Segoe UI", 9.5F);
            var textBox = input as TextBox;
            if (textBox != null) textBox.AutoSize = false;
            var label = input as Label;
            if (label != null) { label.AutoSize = false; label.TextAlign = ContentAlignment.MiddleLeft; }
            parent.Controls.Add(panel);
        }

        private bool ValidateCreateOrder(IWin32Window owner)
        {
            if (ComboInt(orderClient) <= 0) { MessageBox.Show(owner, "Select a client before creating the order.", "Order details required", MessageBoxButtons.OK, MessageBoxIcon.Warning); orderClient.Focus(); return false; }
            if (ComboInt(orderService) <= 0) { MessageBox.Show(owner, "Select an active service before creating the order.", "Service required", MessageBoxButtons.OK, MessageBoxIcon.Warning); orderService.Focus(); return false; }
            if (ComboInt(orderMaterial) <= 0) { MessageBox.Show(owner, "Select a material before creating the order.", "Order details required", MessageBoxButtons.OK, MessageBoxIcon.Warning); orderMaterial.Focus(); return false; }
            if (orderWidth.Value <= 0 || orderHeight.Value <= 0) { MessageBox.Show(owner, "Enter a width and height greater than zero.", "Order dimensions required", MessageBoxButtons.OK, MessageBoxIcon.Warning); if (orderWidth.Value <= 0) orderWidth.Focus(); else orderHeight.Focus(); return false; }
            if (orderQuantity.Value < 1) { MessageBox.Show(owner, "Enter a quantity of at least one.", "Order quantity required", MessageBoxButtons.OK, MessageBoxIcon.Warning); orderQuantity.Focus(); return false; }
            if (string.IsNullOrWhiteSpace(orderArtwork.Text)) { MessageBox.Show(owner, "Enter artwork notes before creating the order.", "Artwork notes required", MessageBoxButtons.OK, MessageBoxIcon.Warning); orderArtwork.Focus(); return false; }
            if (CalculateOrderAmounts().Total <= 0) { MessageBox.Show(owner, "The total amount must be greater than zero.", "Order total required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            return true;
        }

        private bool SaveOrder(bool editing)
        {
            var clientId = ComboInt(orderClient); var materialId = ComboInt(orderMaterial); var serviceId = ComboInt(orderService);
            if (clientId <= 0 || materialId <= 0 || serviceId <= 0 || orderQuantity.Value < 1)
            {
                MessageBox.Show(this, "Select an active service, client, and material and enter a quantity of at least one.", "Order details required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (orderWidth.Value <= 0 || orderHeight.Value <= 0)
            {
                MessageBox.Show(this, "Enter a width and height greater than zero.", "Order dimensions required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                orderWidth.Focus();
                return false;
            }
            if (string.IsNullOrWhiteSpace(orderArtwork.Text))
            {
                MessageBox.Show(this, "Enter artwork notes before creating the order.", "Artwork notes required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                orderArtwork.Focus();
                return false;
            }
            var amounts = CalculateOrderAmounts();
            if (amounts.Total <= 0)
            {
                MessageBox.Show(this, "The total amount must be greater than zero.", "Order total required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            foreach (DataRow existing in repository.GetAllOrders().Rows)
            {
                if (IntValue(existing, "PrintOrderId") == (editing ? selectedId : 0) || IsOrderArchived(existing) || string.Equals(TextValue(existing, "Status"), "Completed", StringComparison.OrdinalIgnoreCase)) continue;
                var createdToday = !existing.IsNull("CreatedAt") && Convert.ToDateTime(existing["CreatedAt"]).Date == DateTime.Today;
                if (createdToday && IntValue(existing, "ClientId") == clientId && IntValue(existing, "MaterialId") == materialId && TextValue(existing, "ProductCategory") == MaterialCategory() && DecimalValue(existing, "WidthInches") == orderWidth.Value && DecimalValue(existing, "HeightInches") == orderHeight.Value && IntValue(existing, "Quantity") == (int)orderQuantity.Value)
                {
                    MessageBox.Show(this, "An active print order with the same client and specifications already exists for today.", "Duplicate order", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            var orderStatusValue = ComboText(orderStatus);
            if (editing && selectedOrder != null && IsOrderArchived(selectedOrder)) orderStatusValue = "Archived|" + orderStatusValue;
            if (editing && selectedId > 0) repository.UpdatePrintOrder(selectedId, clientId, MaterialCategory(), ComboText(orderMaterial), (double)orderWidth.Value, (double)orderHeight.Value, (int)orderQuantity.Value, orderArtwork.Text, orderStatusValue, amounts.Subtotal, orderDiscount.Value, amounts.Total, orderDueDate.Value.Date);
            else repository.AddPrintOrder(clientId, MaterialCategory(), ComboText(orderMaterial), (double)orderWidth.Value, (double)orderHeight.Value, (int)orderQuantity.Value, orderArtwork.Text, ComboText(orderStatus), amounts.Subtotal, orderDiscount.Value, amounts.Total, orderDueDate.Value.Date, currentStaffUserId);
            selectedOrder = null; selectedId = 0;
            RefreshOrderQueue(); RefreshSelectors();
            return true;
        }

        private void NotifySelectedOrder()
        {
            var row = selectedOrder;
            if (row == null) { WarnSelectRow(); return; }
            var clientId = IntValue(row, "ClientId");
            if (clientId <= 0) { MessageBox.Show(this, "The selected order has no valid client record.", "Email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var client = repository.GetAllClients().AsEnumerable().FirstOrDefault(candidate => IntValue(candidate, "ClientId") == clientId);
            var email = client == null ? string.Empty : TextValue(client, "EmailAddress");
            var ticket = TextValue(row, "TicketNumber");
            if (string.IsNullOrWhiteSpace(email)) { MessageBox.Show(this, "The selected client has no email address. Add an email address before sending a pickup update.", "Email address required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Send a pickup update to " + email + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var result = new EmailNotificationService(repository).SendCustomerEmail(IntValue(row, "PrintOrderId"), email, "Your PrintCraft order is ready for pickup", "Your print order " + ticket + " is ready for pickup. Please contact the front desk to arrange collection.", username, currentStaffUserId, true);
                MessageBox.Show(this, result.Delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo).", result.Delivered ? "Email sent" : "Email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "The pickup email could not be processed. " + ex.Message, "Email error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void RefreshOrderQueue()
        {
            if (orderQueueGrid == null || orderQueueGrid.IsDisposed) return;
            LoadOrderQueue();
        }

        private static bool IsOrderArchived(DataRow row)
        {
            return row != null && row.Table != null && row.Table.Columns.Contains("Status") && TextValue(row, "Status").StartsWith("Archived|", StringComparison.OrdinalIgnoreCase);
        }

        private static string OrderStatusValue(DataRow row)
        {
            var status = TextValue(row, "Status");
            return status.StartsWith("Archived|", StringComparison.OrdinalIgnoreCase) ? status.Substring("Archived|".Length) : status;
        }

        private void SetOrderArchived(DataRow row, bool archived)
        {
            if (row == null) return;
            var status = archived ? "Archived|" + OrderStatusValue(row) : OrderStatusValue(row);
            DateTime? dueDate = row.IsNull("DueDate") ? (DateTime?)null : Convert.ToDateTime(row["DueDate"]).Date;
            repository.UpdatePrintOrder(IntValue(row, "PrintOrderId"), IntValue(row, "ClientId"), TextValue(row, "ProductCategory"), TextValue(row, "MaterialType"), (double)DecimalValue(row, "WidthInches"), (double)DecimalValue(row, "HeightInches"), IntValue(row, "Quantity"), TextValue(row, "ArtworkNotes"), status, DecimalValue(row, "Subtotal"), DecimalValue(row, "DiscountAmount"), DecimalValue(row, "TotalAmount"), dueDate);
            selectedOrder = null; selectedId = 0;
            RefreshOrderQueue();
        }

        private void ShowPayments()
        {
            ClearPage("Invoices & Payments");

            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  INVOICES & PAYMENTS", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Invoices & Payments", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var createInvoice = ActionButton("＋  Create invoice", true); createInvoice.Name = "btnCreateInvoice"; createInvoice.Size = new Size(148, 38); createInvoice.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            createInvoice.Click += delegate { OpenCreateInvoiceModal(); };
            var requestReversal = ActionButton("Request Void / Refund", false); requestReversal.Name = "btnRequestVoidRefund"; requestReversal.Size = new Size(168, 38); requestReversal.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            requestReversal.Click += delegate { OpenVoidRefundRequestDialog(); };
            header.Controls.Add(requestReversal); header.Controls.Add(createInvoice);
            header.Resize += delegate { createInvoice.Left = header.ClientSize.Width - createInvoice.Width; requestReversal.Left = createInvoice.Left - requestReversal.Width - 8; };
            createInvoice.BringToFront(); requestReversal.BringToFront();
            page.Controls.Add(header, 0, 0);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var register = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = new Padding(0, 0, 10, 0) };
            var registerLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            registerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            registerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            registerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            registerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            var searchHost = new Panel { Location = new Point(16, 14), Size = new Size(340, 36), BackColor = Color.White };
            searchHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchHost.Width - 1, searchHost.Height - 1); };
            searchHost.Controls.Add(new Label { Text = "⌕", Size = new Size(18, 18), Location = new Point(12, 9), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, Font = new Font("Segoe UI", 12F), BackColor = Color.White, UseMnemonic = false });
            searchBox = new TextBox { Location = new Point(36, 9), Size = new Size(292, 20), AutoSize = false, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Search invoice number or client" };
            SetPlaceholder(searchBox, "Search invoice number or client...");
            searchHost.Controls.Add(searchBox);
            filterBox = new ComboBox { Location = new Point(368, 14), Size = new Size(155, 36), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Filter invoice status" };
            filterBox.DrawItem += OrderFilterDrawItem;
            filterBox.Items.AddRange(new object[] { "All statuses", "Paid", "Pending", "Unpaid", "Archived" }); filterBox.SelectedIndex = 0;
            toolbar.Controls.Add(searchHost); toolbar.Controls.Add(filterBox);
            registerLayout.Controls.Add(toolbar, 0, 0);

            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            var tabLabels = new[] { "All invoices", "Unpaid", "Pending", "Paid", "Unpaid / Partial", "Paid Today", "Archived" };
            foreach (var label in tabLabels)
            {
                var tab = new Button { Text = label, Tag = label, Size = new Size(label == "All invoices" ? 106 : label == "Archived" ? 104 : 82, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
                tab.FlatAppearance.BorderSize = 0;
                tab.Click += delegate { ApplyInvoiceTab(tab, tabs); }; tab.Paint += delegate(object sender, PaintEventArgs e) { var item = (Button)sender; if (Equals(item.Tag, tabs.Tag)) using (var brush = new SolidBrush(Blue)) e.Graphics.FillRectangle(brush, 0, item.Height - 3, item.Width, 3); };
                tabs.Controls.Add(tab);
            }
            tabs.Tag = "All invoices";
            invoiceStatusTabs = tabs;
            registerLayout.Controls.Add(tabs, 0, 1);

            gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            grid = CreateCrudGrid(); grid.SelectionChanged += PaymentSelectionChanged;
            grid.CellPainting += PaymentGridCellPainting;
            grid.CellClick += PaymentGridCellClick;
            gridHost.Controls.Add(grid);
            registerLayout.Controls.Add(gridHost, 0, 2);
            register.Controls.Add(registerLayout);
            body.Controls.Add(register, 0, 0);

            var paymentCard = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(18), Margin = Padding.Empty };
            var paymentLayout = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = false };
            paymentLayout.Controls.Add(new Label { Text = "Record a payment", Location = new Point(0, 16), Size = new Size(360, 20), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 12F, FontStyle.Bold), UseMnemonic = false });
            paymentLayout.Controls.Add(new Label { Text = "Apply a payment to the selected invoice.", Location = new Point(0, 38), Size = new Size(360, 16), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8.5F), UseMnemonic = false });

            var invoiceHeader = new Panel { Location = new Point(0, 56), Size = new Size(360, 52), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(10) };
            invoiceHeader.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) e.Graphics.DrawRectangle(pen, 0, 0, invoiceHeader.Width - 1, invoiceHeader.Height - 1); };
            paymentInvoiceCode = new Label { Location = new Point(10, 6), Size = new Size(190, 18), ForeColor = Blue, Font = new Font("Segoe UI", 10F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
            paymentInvoiceTicket = new Label { Location = new Point(10, 26), Size = new Size(320, 16), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, AutoEllipsis = true };
            paymentInvoiceStatus = new StatusPill("Pending", ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309")) { Location = new Point(260, 8), Size = new Size(72, 22), Font = new Font("Segoe UI", 8F, FontStyle.Bold), BackColor = Color.Transparent };
            invoiceHeader.Controls.Add(paymentInvoiceCode); invoiceHeader.Controls.Add(paymentInvoiceTicket); invoiceHeader.Controls.Add(paymentInvoiceStatus);
            paymentLayout.Controls.Add(invoiceHeader);

            paymentOrder = PaymentComboField(repository.GetAllOrders(), "TicketNumber", "PrintOrderId", "Print order"); paymentOrder.Dock = DockStyle.None; paymentOrder.Visible = false; paymentOrder.SelectedValueChanged += delegate { UpdatePaymentSummary(); };
            paymentLayout.Controls.Add(paymentOrder);

            paymentPromo = new TextBox { Visible = false, Tag = repository.GetAllPromos() };
            paymentPromo.TextChanged += delegate { UpdatePaymentSummary(); };
            paymentLayout.Controls.Add(paymentPromo);

            paymentLoyalty = new NumericUpDown { Visible = false, DecimalPlaces = 0, Maximum = 1000000, Font = new Font("Segoe UI", 9.5F), ThousandsSeparator = true }; paymentLoyalty.ValueChanged += delegate { UpdatePaymentSummary(); };
            paymentLayout.Controls.Add(paymentLoyalty);

            paymentLayout.Controls.Add(new Label { Text = "Amount received *", Location = new Point(0, 202), AutoSize = true, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });
            var amountHost = new Panel { Location = new Point(0, 220), Size = new Size(360, 34), BackColor = Color.White };
            amountHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, amountHost.Width - 1, amountHost.Height - 1); };
            amountHost.Controls.Add(new Label { Text = "PHP", Location = new Point(10, 7), Size = new Size(34, 20), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent });
            paymentAmount = new TextBox { Location = new Point(48, 7), Size = new Size(300, 20), Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.None, AutoSize = false };
            paymentAmount.TextChanged += delegate { UpdatePaymentSummary(); };
            amountHost.Controls.Add(paymentAmount); paymentLayout.Controls.Add(amountHost);

            paymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) }; paymentMethod.Items.AddRange(new object[] { "Cash", "GCash", "Bank transfer" }); paymentMethod.SelectedIndex = 0;
            paymentMethodButtons = new FlowLayoutPanel { Location = new Point(0, 282), Size = new Size(360, 32), FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = false, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(1) };
            paymentMethodButtons.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) e.Graphics.DrawRectangle(pen, 0, 0, paymentMethodButtons.Width - 1, paymentMethodButtons.Height - 1); };
            foreach (var method in new[] { "Cash", "GCash", "Bank transfer" })
            {
                var methodButton = ActionButton(method, false); methodButton.Tag = method; methodButton.Height = 28; methodButton.Width = 108; methodButton.Margin = new Padding(0, 0, 6, 0);
                methodButton.Click += delegate { SelectText(paymentMethod, Convert.ToString(methodButton.Tag)); UpdatePaymentMethodButtons(); };
                paymentMethodButtons.Controls.Add(methodButton);
            }
            paymentLayout.Controls.Add(new Label { Text = "Payment method *", Location = new Point(0, 264), AutoSize = true, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) }); paymentLayout.Controls.Add(paymentMethodButtons);
            UpdatePaymentMethodButtons();

            paymentNet = new Label { Text = "PHP 0.00", Location = new Point(180, 120), Size = new Size(180, 18), TextAlign = ContentAlignment.MiddleRight, ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            paymentAlreadyPaid = new Label { Text = "PHP 0.00", Location = new Point(180, 140), Size = new Size(180, 18), TextAlign = ContentAlignment.MiddleRight, ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            paymentLayout.Controls.Add(new Label { Text = "Invoice total", Location = new Point(0, 120), Size = new Size(170, 18), ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 8.5F) }); paymentLayout.Controls.Add(paymentNet);
            paymentLayout.Controls.Add(new Label { Text = "Already paid", Location = new Point(0, 140), Size = new Size(170, 18), ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 8.5F) }); paymentLayout.Controls.Add(paymentAlreadyPaid);
            var summaryDivider = new Panel { Location = new Point(0, 162), Size = new Size(360, 1), BackColor = ColorTranslator.FromHtml("#E2E8F0") };
            paymentLayout.Controls.Add(summaryDivider);
            paymentBalance = new Label { Text = "PHP 0.00", Location = new Point(180, 170), Size = new Size(180, 24), TextAlign = ContentAlignment.MiddleRight, ForeColor = Blue, Font = new Font("Segoe UI", 13F, FontStyle.Bold) };
            paymentLayout.Controls.Add(new Label { Text = "Balance due", Location = new Point(0, 170), Size = new Size(170, 24), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 10F, FontStyle.Bold) }); paymentLayout.Controls.Add(paymentBalance);

            paymentLayout.Controls.Add(new Label { Text = "Payment date: " + DateTime.Today.ToString("dd MMM yyyy", CultureInfo.CurrentCulture), Location = new Point(0, 322), Size = new Size(360, 18), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8F) });
            var record = ActionButton("Record payment", true); record.Location = new Point(0, 344); record.Size = new Size(360, 36); record.BackColor = Orange; record.ForeColor = Color.White; record.FlatAppearance.BorderColor = Orange; record.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold); record.Click += delegate { AddPayment(); };
            paymentLayout.Controls.Add(record);
            var clear = ActionButton("Clear", false); clear.Location = new Point(0, 386); clear.Size = new Size(360, 30); clear.Click += delegate { ClearPaymentEditor(); };
            clear.FlatStyle = FlatStyle.Flat; clear.BackColor = Color.White; clear.ForeColor = ColorTranslator.FromHtml("#475569"); clear.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); clear.FlatAppearance.BorderSize = 1;
            paymentLayout.Controls.Add(clear);

            paymentLayout.Resize += delegate
            {
                var width = Math.Max(0, paymentLayout.ClientSize.Width);
                invoiceHeader.Width = width;
                paymentInvoiceStatus.Left = width - paymentInvoiceStatus.Width - 10;
                paymentInvoiceTicket.Width = Math.Max(0, width - 20);
                paymentNet.Width = Math.Max(0, width - 180);
                paymentAlreadyPaid.Width = Math.Max(0, width - 180);
                paymentBalance.Width = Math.Max(0, width - 180);
                summaryDivider.Width = width;
                amountHost.Width = width;
                paymentAmount.Width = Math.Max(0, width - 58);
                paymentMethodButtons.Width = width;
                var methodIndex = 0;
                foreach (Control methodControl in paymentMethodButtons.Controls)
                {
                    methodControl.Width = Math.Max(1, (width - 16) / 3);
                    methodControl.Margin = new Padding(0, 0, methodIndex++ == 2 ? 0 : 6, 0);
                }
                record.Width = width;
                clear.Width = width;
            };
            paymentCard.Controls.Add(paymentLayout); body.Controls.Add(paymentCard, 1, 0);
            page.Controls.Add(body, 0, 1);
            contentPanel.Controls.Add(page);

            searchBox.TextChanged += delegate { LoadInvoiceRegister(tabLabels); };
            filterBox.SelectedIndexChanged += delegate { LoadInvoiceRegister(tabLabels); };
            LoadInvoiceRegister(tabLabels);
            UpdatePaymentSummary();
        }

        private void OpenVoidRefundRequestDialog()
        {
            var invoice = SelectedDataRow();
            if (invoice == null || IntValue(invoice, "PaymentId") <= 0) { WarnSelectRow(); return; }
            var paid = DecimalValue(invoice, "AmountPaid");
            var requestType = new ComboBox { Location = new Point(28, 94), Size = new Size(424, 32), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
            requestType.Items.Add(paid > 0m ? "Refund" : "Void");
            requestType.SelectedIndex = 0;
            var amount = new NumericUpDown { Location = new Point(28, 162), Size = new Size(424, 32), DecimalPlaces = 2, ThousandsSeparator = true, Minimum = 0m, Maximum = paid > 0m ? paid : Math.Max(0m, DecimalValue(invoice, "InvoiceTotal")), Value = paid > 0m ? paid : Math.Max(0m, DecimalValue(invoice, "InvoiceTotal")), Font = new Font("Segoe UI", 9.5F) };
            amount.Enabled = paid > 0m;
            var reason = new TextBox { Location = new Point(28, 230), Size = new Size(424, 78), Multiline = true, MaxLength = 250, Font = new Font("Segoe UI", 9F), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(reason, "Describe why this invoice should be voided or refunded...");
            using (var dialog = new Form { Text = "Request Void / Refund", ClientSize = new Size(480, 390), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White, Font = new Font("Segoe UI", 9F) })
            {
                dialog.Controls.Add(new Label { Text = "Request Void / Refund", Location = new Point(28, 22), Size = new Size(424, 32), ForeColor = Blue, Font = new Font("Segoe UI", 17F, FontStyle.Bold) });
                dialog.Controls.Add(new Label { Text = "REQUEST TYPE", Location = new Point(28, 70), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) }); dialog.Controls.Add(requestType);
                dialog.Controls.Add(new Label { Text = "REFUND AMOUNT (PHP)", Location = new Point(28, 138), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) }); dialog.Controls.Add(amount);
                dialog.Controls.Add(new Label { Text = "REASON *", Location = new Point(28, 206), AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) }); dialog.Controls.Add(reason);
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(240, 328); cancel.Size = new Size(96, 36); cancel.DialogResult = DialogResult.Cancel;
                var submit = ActionButton("Submit Request", true); submit.Location = new Point(344, 328); submit.Size = new Size(108, 36);
                submit.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(reason.Text)) { MessageBox.Show(dialog, "Enter a reason for the request.", "Reason required", MessageBoxButtons.OK, MessageBoxIcon.Warning); reason.Focus(); return; }
                    if (MessageBox.Show(dialog, "Submit this " + requestType.Text.ToLowerInvariant() + " request for invoice " + TextValue(invoice, "ReceiptNumber") + "?", "Confirm request", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        repository.RequestInvoiceVoidRefund(IntValue(invoice, "PaymentId"), requestType.Text, amount.Value, reason.Text, username);
                        LoadInvoiceRegister(new[] { "All invoices", "Unpaid", "Pending", "Paid", "Unpaid / Partial", "Paid Today", "Archived" });
                        MessageBox.Show(dialog, "The request was sent to the Branch Manager for review.", "Request submitted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK;
                    }
                    catch (Exception exception) { MessageBox.Show(dialog, "The request could not be submitted. " + exception.Message, "Request error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                dialog.Controls.Add(cancel); dialog.Controls.Add(submit); dialog.AcceptButton = submit; dialog.CancelButton = cancel;
                dialog.ShowDialog(this);
            }
        }

        private void OpenCreateInvoiceModal()
        {
            var orders = repository.GetAllOrders();
            if (!orders.Columns.Contains("InvoiceDisplay")) orders.Columns.Add("InvoiceDisplay", typeof(string));
            var invoices = repository.GetAllPayments();
            var available = orders.Clone();
            if (!available.Columns.Contains("InvoiceDisplay")) available.Columns.Add("InvoiceDisplay", typeof(string));
            foreach (DataRow order in orders.Rows)
            {
                if (IsOrderArchived(order) || string.Equals(TextValue(order, "Status"), "Completed", StringComparison.OrdinalIgnoreCase)) continue;
                var activeInvoice = false;
                foreach (DataRow invoice in invoices.Rows)
                    if (!IsInvoiceArchived(invoice) && IntValue(invoice, "PrintOrderId") == IntValue(order, "PrintOrderId")) { activeInvoice = true; break; }
                if (activeInvoice) continue;
                var item = available.NewRow();
                foreach (DataColumn column in orders.Columns)
                    if (column.ColumnName != "InvoiceDisplay") item[column.ColumnName] = order[column.ColumnName];
                item["InvoiceDisplay"] = TextValue(order, "TicketNumber") + " · " + TextValue(order, "ClientName");
                available.Rows.Add(item);
            }
            if (available.Rows.Count == 0)
            {
                MessageBox.Show(this, "There are no print orders without an active invoice.", "No eligible print orders", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new Form { Text = "Create invoice", ClientSize = new Size(720, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = false, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Font })
            {
                dialog.Controls.Add(new Label { Text = "Create invoice", Location = new Point(28, 22), Size = new Size(664, 30), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#1E3A8A"), Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent });
                dialog.Controls.Add(new Label { Text = "Eligible tier, promo, and loyalty offers are compared; only the highest discount applies.", Location = new Point(28, 56), Size = new Size(664, 22), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9.5F), BackColor = Color.Transparent });
                var card = new Panel { Location = new Point(28, 92), Size = new Size(664, 348), BackColor = ColorTranslator.FromHtml("#F8FAFC") };
                card.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) using (var path = RoundedPath(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 12)) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.DrawPath(pen, path); } };
                var orderSelect = new ComboBox { Location = new Point(24, 46), Size = new Size(300, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F), DataSource = available, DisplayMember = "InvoiceDisplay", ValueMember = "PrintOrderId", IntegralHeight = false };
                var clientName = new TextBox { Location = new Point(340, 46), Size = new Size(300, 34), ReadOnly = true, BackColor = Color.White, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle };
                var invoiceDate = new DateTimePicker { Location = new Point(24, 138), Size = new Size(200, 34), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Font = new Font("Segoe UI", 9.5F) };
                var dueDate = new DateTimePicker { Location = new Point(242, 138), Size = new Size(200, 34), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(7), Font = new Font("Segoe UI", 9.5F) };
                var initialStatus = new ComboBox { Location = new Point(460, 138), Size = new Size(180, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
                initialStatus.Items.AddRange(new object[] { "Unpaid", "Pending" }); initialStatus.SelectedIndex = 0;
                var promoCode = new TextBox { Location = new Point(24, 230), Size = new Size(280, 34), Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle, CharacterCasing = CharacterCasing.Upper };
                var rewardSelect = new ComboBox { Location = new Point(320, 230), Size = new Size(320, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F), IntegralHeight = false };
                var offerSummary = new Label { Location = new Point(24, 280), Size = new Size(420, 42), ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Text = "Choose an order to evaluate eligible offers.", AutoEllipsis = true };
                var total = new Label { Location = new Point(460, 276), Size = new Size(180, 50), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#1E3A8A") };
                card.Controls.Add(new Label { Text = "Select Print Order *", Location = new Point(24, 22), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(orderSelect);
                card.Controls.Add(new Label { Text = "Client Name", Location = new Point(340, 22), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(clientName);
                card.Controls.Add(new Label { Text = "Invoice Date *", Location = new Point(24, 114), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(invoiceDate);
                card.Controls.Add(new Label { Text = "Due Date *", Location = new Point(242, 114), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(dueDate);
                card.Controls.Add(new Label { Text = "Initial Status *", Location = new Point(460, 114), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(initialStatus);
                card.Controls.Add(new Label { Text = "Promo Code", Location = new Point(24, 206), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(promoCode);
                card.Controls.Add(new Label { Text = "Redeem Loyalty Reward", Location = new Point(320, 206), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(rewardSelect);
                card.Controls.Add(offerSummary); card.Controls.Add(new Label { Text = "Total Due", Location = new Point(460, 256), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#334155") }); card.Controls.Add(total);
                DataRow evaluatedOffer = null;
                bool updatingRewards = false;
                Action updateInvoicePreview = delegate
                {
                    var selected = orderSelect.SelectedItem as DataRowView;
                    if (selected == null) { clientName.Clear(); total.Text = Php(0m); evaluatedOffer = null; return; }
                    clientName.Text = TextValue(selected.Row, "ClientName");
                    try
                    {
                        int rewardId; if (!int.TryParse(Convert.ToString(rewardSelect.SelectedValue), out rewardId)) rewardId = 0;
                        var offers = repository.GetCheckoutOffers(IntValue(selected.Row, "ClientId"), IntValue(selected.Row, "BranchId"), DecimalValue(selected.Row, "TotalAmount"), promoCode.Text.Trim(), rewardId, TextValue(selected.Row, "ProductCategory"));
                        evaluatedOffer = offers.Rows.Count == 0 ? null : offers.Rows[0];
                        if (evaluatedOffer == null) { total.Text = Php(0m); offerSummary.Text = "Offers could not be evaluated for this order."; return; }
                        var discountSource = TextValue(evaluatedOffer, "DiscountSource");
                        var discountAmount = DecimalValue(evaluatedOffer, "BestDiscount");
                        total.Text = Php(Math.Max(0m, DecimalValue(selected.Row, "TotalAmount") - discountAmount));
                        if (!string.IsNullOrWhiteSpace(promoCode.Text) && !Convert.ToBoolean(evaluatedOffer["PromoEligible"])) offerSummary.Text = "Promo is ineligible (date, usage, minimum spend, or branch). Other offers do not stack.";
                        else if (discountSource == "Tier") offerSummary.Text = TextValue(evaluatedOffer, "TierName") + " tier saved " + Php(discountAmount) + ". Only the highest offer applies.";
                        else if (discountSource == "Promo") offerSummary.Text = "Promo " + TextValue(evaluatedOffer, "PromoCode") + " saved " + Php(discountAmount) + ". Only the highest offer applies.";
                        else if (discountSource == "Loyalty") offerSummary.Text = "Reward " + TextValue(evaluatedOffer, "RewardCode") + " saved " + Php(discountAmount) + ". Only the highest offer applies.";
                        else offerSummary.Text = "No eligible discount. Tier, promo, and loyalty offers do not stack.";
                    }
                    catch (Exception exception)
                    {
                        evaluatedOffer = null;
                        total.Text = Php(0m);
                        offerSummary.Text = "Offer lookup failed: " + exception.Message;
                    }
                };
                Action reloadRewards = delegate
                {
                    var selected = orderSelect.SelectedItem as DataRowView;
                    if (selected == null) return;
                    try
                    {
                        updatingRewards = true;
                        int previousRewardId; if (!int.TryParse(Convert.ToString(rewardSelect.SelectedValue), out previousRewardId)) previousRewardId = 0;
                        var rewards = repository.GetCheckoutRewards(IntValue(selected.Row, "ClientId"), DecimalValue(selected.Row, "TotalAmount"));
                        rewardSelect.DataSource = rewards;
                        rewardSelect.DisplayMember = "RewardLabel";
                        rewardSelect.ValueMember = "LoyaltyTierId";
                        if (previousRewardId > 0 && rewards.Select("LoyaltyTierId=" + previousRewardId.ToString()).Length > 0) rewardSelect.SelectedValue = previousRewardId;
                        else rewardSelect.SelectedValue = 0;
                    }
                    catch (Exception exception) { offerSummary.Text = "Loyalty rewards could not be loaded: " + exception.Message; }
                    finally { updatingRewards = false; }
                    updateInvoicePreview();
                };
                orderSelect.SelectedValueChanged += delegate { reloadRewards(); };
                rewardSelect.SelectedValueChanged += delegate { if (!updatingRewards) updateInvoicePreview(); };
                promoCode.Leave += delegate { updateInvoicePreview(); };
                orderSelect.SelectedValueChanged += delegate { clientName.Text = TextValue((orderSelect.SelectedItem as DataRowView).Row, "ClientName"); };
                reloadRewards();
                var cancel = new Button { Text = "Cancel", Location = new Point(460, 458), Size = new Size(96, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand };
                cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1;
                var generate = new Button { Text = "Generate invoice", Location = new Point(568, 458), Size = new Size(124, 38), BackColor = ColorTranslator.FromHtml("#F97316"), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                generate.FlatAppearance.BorderSize = 0;
                generate.Click += delegate
                {
                    updateInvoicePreview();
                    var selected = orderSelect.SelectedItem as DataRowView;
                    if (selected == null) { MessageBox.Show(dialog, "Select a print order before generating the invoice.", "Invoice details required", MessageBoxButtons.OK, MessageBoxIcon.Warning); orderSelect.Focus(); return; }
                    var orderId = IntValue(selected.Row, "PrintOrderId");
                    if (HasActiveInvoice(orderId)) { MessageBox.Show(dialog, "An invoice already exists for this print order.", "Duplicate invoice", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (evaluatedOffer == null) { MessageBox.Show(dialog, "Offers could not be evaluated. Correct the database or connection issue before creating the invoice.", "Offer evaluation failed", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                    var discountAmount = DecimalValue(evaluatedOffer, "BestDiscount");
                    var finalAmount = DecimalValue(selected.Row, "TotalAmount") - discountAmount;
                    if (finalAmount <= 0) { MessageBox.Show(dialog, "The total amount due must be greater than zero.", "Invalid invoice total", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (dueDate.Value.Date < invoiceDate.Value.Date) { MessageBox.Show(dialog, "The due date cannot be earlier than the invoice date.", "Invalid due date", MessageBoxButtons.OK, MessageBoxIcon.Warning); dueDate.Focus(); return; }
                    if (MessageBox.Show(dialog, "Generate an invoice for " + TextValue(selected.Row, "TicketNumber") + " totaling " + Php(finalAmount) + "?", "Confirm invoice", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    var source = TextValue(evaluatedOffer, "DiscountSource");
                    int? promoId = source == "Promo" && evaluatedOffer["PromoId"] != DBNull.Value ? (int?)Convert.ToInt32(evaluatedOffer["PromoId"]) : null;
                    int? rewardId = source == "Loyalty" && evaluatedOffer["RewardId"] != DBNull.Value ? (int?)Convert.ToInt32(evaluatedOffer["RewardId"]) : null;
                    var multiplier = evaluatedOffer["TierMultiplier"] == DBNull.Value ? 1m : Convert.ToDecimal(evaluatedOffer["TierMultiplier"]);
                    try { repository.CreateInvoice(orderId, discountAmount, invoiceDate.Value.Date, dueDate.Value.Date, Convert.ToString(initialStatus.SelectedItem), username, promoId, rewardId, source, multiplier); }
                    catch (Exception exception) { MessageBox.Show(dialog, "The invoice could not be created. " + exception.Message, "Invoice could not be created", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                    RefreshPayments(); RefreshSelectors(); RefreshOrderQueue();
                    MessageBox.Show(dialog, "The invoice was generated successfully.", "Invoice created", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                dialog.Controls.Add(card); dialog.Controls.Add(cancel); dialog.Controls.Add(generate); dialog.AcceptButton = generate; dialog.CancelButton = cancel; dialog.ShowDialog(this);
            }
        }

        private bool HasActiveInvoice(int printOrderId)
        {
            foreach (DataRow invoice in repository.GetAllPayments().Rows)
                if (!IsInvoiceArchived(invoice) && IntValue(invoice, "PrintOrderId") == printOrderId) return true;
            return false;
        }

        private static bool IsInvoiceArchived(DataRow row)
        {
            return row != null && row.Table != null && row.Table.Columns.Contains("IsArchived") && !row.IsNull("IsArchived") && Convert.ToBoolean(row["IsArchived"]);
        }

        private void OpenInvoiceEditor(DataRow row)
        {
            if (row == null) return;
            var invoiceId = IntValue(row, "PaymentId");
            var dueValue = row.IsNull("DueDate") ? DateTime.Today : Convert.ToDateTime(row["DueDate"]).Date;
            using (var dialog = new Form { Text = "Invoice Details & Edit", ClientSize = new Size(720, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = false, BackColor = Color.White, AutoScaleMode = AutoScaleMode.Font })
            {
                dialog.Controls.Add(new Label { Text = "Invoice Details & Edit", Location = new Point(28, 20), Size = new Size(664, 32), AutoSize = false, ForeColor = Blue, Font = new Font("Segoe UI", 18F, FontStyle.Bold), BackColor = Color.Transparent });
                var summary = new Panel { Location = new Point(28, 66), Size = new Size(664, 122), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(12) };
                summary.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(Border)) e.Graphics.DrawRectangle(pen, 0, 0, summary.Width - 1, summary.Height - 1); };
                AddInvoiceSummaryField(summary, "INVOICE #", TextValue(row, "ReceiptNumber"), 12, 12, 190);
                AddInvoiceSummaryField(summary, "PRINT ORDER", TextValue(row, "TicketNumber"), 230, 12, 190);
                AddInvoiceSummaryField(summary, "CLIENT", TextValue(row, "ClientName"), 448, 12, 190);
                AddInvoiceSummaryField(summary, "AMOUNT PAID", Php(DecimalValue(row, "AmountPaid")), 12, 66, 190);
                AddInvoiceSummaryField(summary, "REMAINING BALANCE", Php(DecimalValue(row, "BalanceRemaining")), 230, 66, 190);
                dialog.Controls.Add(summary);

                var dueDate = new DateTimePicker { Location = new Point(28, 228), Size = new Size(200, 34), Format = DateTimePickerFormat.Short, Value = dueValue, Font = new Font("Segoe UI", 9.5F) };
                var discount = new NumericUpDown { Location = new Point(246, 228), Size = new Size(200, 34), Minimum = 0, Maximum = Math.Max(0m, DecimalValue(row, "Subtotal")), DecimalPlaces = 2, ThousandsSeparator = true, Value = Math.Min(Math.Max(0m, DecimalValue(row, "DiscountApplied")), Math.Max(0m, DecimalValue(row, "Subtotal"))), Font = new Font("Segoe UI", 9.5F) };
                var status = new ComboBox { Location = new Point(464, 228), Size = new Size(200, 34), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
                status.Items.AddRange(new object[] { "Unpaid", "Pending", "Paid" });
                var currentStatus = TextValue(row, "PaymentStatus");
                SelectText(status, currentStatus == "Partial" ? "Pending" : currentStatus == "Overdue" ? "Unpaid" : currentStatus);
                var notes = new TextBox { Location = new Point(28, 304), Size = new Size(636, 112), Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 1000, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle, Text = TextValue(row, "BillingNotes") };
                dialog.Controls.Add(new Label { Text = "Due Date *", Location = new Point(28, 204), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#1E293B") }); dialog.Controls.Add(dueDate);
                dialog.Controls.Add(new Label { Text = "Discount (PHP)", Location = new Point(246, 204), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#1E293B") }); dialog.Controls.Add(discount);
                dialog.Controls.Add(new Label { Text = "Status *", Location = new Point(464, 204), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#1E293B") }); dialog.Controls.Add(status);
                dialog.Controls.Add(new Label { Text = "Billing Notes", Location = new Point(28, 280), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#1E293B") }); dialog.Controls.Add(notes);

                var archive = new Button { Text = "Archive invoice", Location = new Point(28, 458), Size = new Size(136, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#DC2626"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                archive.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#DC2626"); archive.FlatAppearance.BorderSize = 1;
                archive.Click += delegate
                {
                    if (MessageBox.Show(dialog, "Archive this invoice from the active register?", "Archive invoice", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    repository.UpdateInvoice(invoiceId, dueDate.Value.Date, discount.Value, Convert.ToString(status.SelectedItem), notes.Text.Trim(), true, username);
                    RefreshPayments(); dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                var cancel = new Button { Text = "Cancel", Location = new Point(472, 458), Size = new Size(96, 38), BackColor = Color.White, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Cursor = Cursors.Hand };
                cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1;
                var save = new Button { Text = "Save changes", Location = new Point(580, 458), Size = new Size(112, 38), BackColor = Orange, ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
                save.FlatAppearance.BorderSize = 0;
                save.Click += delegate
                {
                    var newTotal = DecimalValue(row, "Subtotal") - discount.Value;
                    if (newTotal <= 0 || newTotal < DecimalValue(row, "AmountPaid"))
                    {
                        MessageBox.Show(dialog, "The invoice total must be positive and cannot be less than the amount already paid.", "Invalid invoice total", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        discount.Focus(); return;
                    }
                    if (string.IsNullOrWhiteSpace(Convert.ToString(status.SelectedItem)))
                    {
                        MessageBox.Show(dialog, "Select an invoice status before saving.", "Invoice status required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        status.Focus(); return;
                    }
                    if (Convert.ToString(status.SelectedItem) == "Paid" && newTotal > DecimalValue(row, "AmountPaid"))
                    {
                        MessageBox.Show(dialog, "An invoice cannot be marked Paid until its balance has been collected.", "Invalid invoice status", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        status.Focus(); return;
                    }
                    if (MessageBox.Show(dialog, "Save changes to invoice " + TextValue(row, "ReceiptNumber") + "?", "Confirm invoice changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try { repository.UpdateInvoice(invoiceId, dueDate.Value.Date, discount.Value, Convert.ToString(status.SelectedItem), notes.Text.Trim(), false, username); }
                    catch (ArgumentException ex) { MessageBox.Show(dialog, ex.Message, "Invoice could not be updated", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    RefreshPayments(); MessageBox.Show(dialog, "Invoice changes were saved.", "Invoice updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                dialog.Controls.Add(archive); dialog.Controls.Add(cancel); dialog.Controls.Add(save); dialog.CancelButton = cancel;
                dialog.ShowDialog(this);
            }
        }

        private static void AddInvoiceSummaryField(Control parent, string labelText, string value, int x, int y, int width)
        {
            parent.Controls.Add(new Label { Text = labelText, Location = new Point(x, y), Size = new Size(width, 16), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8F, FontStyle.Bold), BackColor = Color.Transparent });
            parent.Controls.Add(new Label { Text = string.IsNullOrWhiteSpace(value) ? "N/A" : value, Location = new Point(x, y + 18), Size = new Size(width, 22), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), BackColor = Color.Transparent, AutoEllipsis = true });
        }

        private void ShowFeedback()
        {
            ClearPage("Feedback & Complaints");

            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = Padding.Empty };
            header.Controls.Add(new Label { Text = "WORKSPACE  /  FEEDBACK & COMPLAINTS", AutoSize = true, Location = new Point(0, 0), ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), UseMnemonic = false });
            header.Controls.Add(new Label { Text = "Feedback & Complaints", AutoSize = true, Location = new Point(0, 17), ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 18F, FontStyle.Bold), UseMnemonic = false });
            var logFeedback = ActionButton("＋  Log feedback", true); logFeedback.Size = new Size(148, 38); logFeedback.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            logFeedback.Click += delegate { OpenFeedbackEditor(); };
            header.Controls.Add(logFeedback); header.Resize += delegate { logFeedback.Left = header.ClientSize.Width - logFeedback.Width; };
            page.Controls.Add(header, 0, 0);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));

            var inbox = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(10), Margin = new Padding(0, 0, 10, 0) };
            var inboxLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            inboxLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F)); inboxLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            var searchHost = new Panel { Location = new Point(16, 14), Size = new Size(340, 36), BackColor = Color.White };
            searchHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, searchHost.Width - 1, searchHost.Height - 1); };
            searchHost.Controls.Add(new Label { Text = "⌕", Size = new Size(18, 18), Location = new Point(12, 9), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, Font = new Font("Segoe UI", 12F), BackColor = Color.White, UseMnemonic = false });
            searchBox = new TextBox { Location = new Point(36, 9), Size = new Size(292, 20), AutoSize = false, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Search case, client, or order" };
            SetPlaceholder(searchBox, "Search case, client, or order...");
            searchHost.Controls.Add(searchBox);
            filterBox = new ComboBox { Location = new Point(368, 14), Size = new Size(135, 36), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F), AccessibleName = "Filter feedback type" };
            filterBox.DrawItem += OrderFilterDrawItem;
            filterBox.Items.AddRange(new object[] { "All types", "Complaint", "Feedback" }); filterBox.SelectedIndex = 0;
            toolbar.Controls.Add(searchHost); toolbar.Controls.Add(filterBox);
            inboxLayout.Controls.Add(toolbar, 0, 0);

            var tabs = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            foreach (var label in new[] { "Open", "Resolved", "All feedback", "Archived" })
            {
                var tab = new Button { Text = label == "Archived" ? "Archived (0)" : label, Tag = label, Size = new Size(label == "All feedback" ? 104 : label == "Archived" ? 112 : 82, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Muted, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
                tab.FlatAppearance.BorderSize = 0;
                tab.Click += delegate { tabs.Tag = label; UpdateFeedbackTabStyles(tabs); LoadFeedbackInbox(); };
                tab.Paint += delegate(object sender, PaintEventArgs e) { var item = (Button)sender; if (Equals(item.Tag, tabs.Tag)) using (var brush = new SolidBrush(Blue)) e.Graphics.FillRectangle(brush, 0, item.Height - 3, item.Width, 3); };
                tabs.Controls.Add(tab);
            }
            tabs.Tag = "Open"; UpdateFeedbackTabStyles(tabs);
            inboxLayout.Controls.Add(tabs, 0, 1);

            gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            grid = CreateCrudGrid(); grid.SelectionChanged += FeedbackSelectionChanged;
            grid.CellClick += FeedbackGridCellClick;
            grid.CellPainting += FeedbackGridCellPainting;
            inboxLayout.Controls.Add(gridHost, 0, 2); inbox.Controls.Add(inboxLayout); gridHost.Controls.Add(grid); body.Controls.Add(inbox, 0, 0);

            var detail = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Color.White, BorderColor = Border, Padding = new Padding(12), Margin = Padding.Empty };
            var detailLayout = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty, AutoScroll = false };
            feedbackDetailCode = new Label { Location = new Point(0, 18), Size = new Size(220, 18), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            feedbackDetailStatus = new StatusPill("Pending", ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309")) { Location = new Point(0, 16), Size = new Size(78, 24), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            feedbackDetailSubject = new Label { Location = new Point(0, 46), Size = new Size(340, 24), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true };
            feedbackDetailMeta = new Label { Location = new Point(0, 74), Size = new Size(340, 20), ForeColor = ColorTranslator.FromHtml("#1E3A8A"), Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            var messagePanel = new Panel { Location = new Point(0, 104), Size = new Size(340, 82), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(8) };
            messagePanel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) e.Graphics.DrawRectangle(pen, 0, 0, messagePanel.Width - 1, messagePanel.Height - 1); };
            feedbackDetailMessage = new TextBox { Dock = DockStyle.Fill, ForeColor = ColorTranslator.FromHtml("#334155"), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Font = new Font("Segoe UI", 8.5F), Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical, WordWrap = true };
            messagePanel.Controls.Add(feedbackDetailMessage);
            var timelinePanel = new Panel { Location = new Point(0, 198), Size = new Size(340, 96), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Padding = new Padding(8) };
            timelinePanel.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"))) e.Graphics.DrawRectangle(pen, 0, 0, timelinePanel.Width - 1, timelinePanel.Height - 1); };
            timelinePanel.Controls.Add(new Label { Text = "CASE TIMELINE", Location = new Point(8, 6), Size = new Size(200, 16), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
            feedbackDetailConcern = new TextBox { Location = new Point(8, 24), Size = new Size(320, 62), ForeColor = ColorTranslator.FromHtml("#334155"), BackColor = ColorTranslator.FromHtml("#F8FAFC"), Font = new Font("Segoe UI", 8F), Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical, WordWrap = true };
            timelinePanel.Controls.Add(feedbackDetailConcern);
            var addNoteLabel = new Label { Text = "Add resolution note", Location = new Point(0, 306), Size = new Size(340, 18), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            var noteHost = new Panel { Location = new Point(0, 326), Size = new Size(340, 36), BackColor = Color.White };
            noteHost.Paint += delegate(object sender, PaintEventArgs e) { using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"))) e.Graphics.DrawRectangle(pen, 0, 0, noteHost.Width - 1, noteHost.Height - 1); };
            feedbackNote = new TextBox { Location = new Point(12, 9), Size = new Size(316, 20), BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), AutoSize = false };
            SetPlaceholder(feedbackNote, "Add a resolution note...");
            noteHost.Controls.Add(feedbackNote);
            var addNote = ActionButton("Add note", false); addNote.Location = new Point(0, 374); addNote.Size = new Size(150, 38); addNote.FlatStyle = FlatStyle.Flat; addNote.BackColor = Color.White; addNote.ForeColor = ColorTranslator.FromHtml("#475569"); addNote.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); addNote.FlatAppearance.BorderSize = 1; addNote.Click += delegate { AddFeedbackNote(); };
            var resolve = ActionButton("Mark as resolved", true); resolve.Location = new Point(160, 374); resolve.Size = new Size(180, 38); resolve.BackColor = Orange; resolve.ForeColor = Color.White; resolve.FlatAppearance.BorderColor = Orange; resolve.Click += delegate { ResolveFeedback(); };
            detailLayout.Controls.Add(feedbackDetailCode); detailLayout.Controls.Add(feedbackDetailStatus); detailLayout.Controls.Add(feedbackDetailSubject); detailLayout.Controls.Add(feedbackDetailMeta); detailLayout.Controls.Add(messagePanel); detailLayout.Controls.Add(timelinePanel); detailLayout.Controls.Add(addNoteLabel); detailLayout.Controls.Add(noteHost); detailLayout.Controls.Add(addNote); detailLayout.Controls.Add(resolve);
            detailLayout.Resize += delegate
            {
                var width = detailLayout.ClientSize.Width;
                feedbackDetailCode.Width = Math.Max(0, width - feedbackDetailStatus.Width - 12);
                feedbackDetailStatus.Left = Math.Max(0, width - feedbackDetailStatus.Width);
                feedbackDetailSubject.Width = width;
                feedbackDetailMeta.Width = width;
                messagePanel.Width = width;
                feedbackDetailConcern.Width = Math.Max(0, width - 16);
                noteHost.Width = width;
                feedbackNote.Width = Math.Max(0, width - 24);
                var leftWidth = Math.Max(90, (width - 10) / 2);
                addNote.Width = leftWidth;
                resolve.Left = leftWidth + 10;
                resolve.Width = Math.Max(90, width - resolve.Left);
            };
            detail.Controls.Add(detailLayout); body.Controls.Add(detail, 1, 0); page.Controls.Add(body, 0, 1); contentPanel.Controls.Add(page);

            searchBox.TextChanged += delegate { LoadFeedbackInbox(); }; filterBox.SelectedIndexChanged += delegate { LoadFeedbackInbox(); };
            feedbackClient = new ComboBox { DataSource = repository.GetAllClients(), DisplayMember = "DisplayName", ValueMember = "ClientId", DropDownStyle = ComboBoxStyle.DropDownList, Width = 1 };
            feedbackTicket = new ComboBox { DataSource = repository.GetAllOrders(), DisplayMember = "TicketNumber", ValueMember = "TicketNumber", DropDownStyle = ComboBoxStyle.DropDownList, Width = 1 };
            feedbackType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }; feedbackType.Items.AddRange(new object[] { "Feedback", "Complaint" }); feedbackType.SelectedIndex = 0;
            feedbackStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }; feedbackStatus.Items.AddRange(new object[] { "Pending", "In Progress", "Resolved" }); feedbackStatus.SelectedIndex = 0;
            feedbackSubject = new TextBox(); feedbackMessage = new TextBox();
            SetPlaceholder(feedbackSubject, "Enter a concise case subject...");
            SetPlaceholder(feedbackMessage, "Describe the customer feedback or issue...");

            LoadFeedbackInbox();
        }

        private Control FeedbackMetric(string title, string detail, int index)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14) };
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(18, 14), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, UseMnemonic = false });
            AddKpiBadge(card, index == 0 ? "Urgent" : index == 3 ? "In Progress" : "Complete");
            feedbackMetricValues[index] = new Label { Text = "0", AutoSize = true, Location = new Point(18, 40), ForeColor = index == 0 ? Color.FromArgb(30, 41, 59) : index == 2 ? Color.FromArgb(30, 41, 59) : Blue, Font = new Font("Segoe UI", 16F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false };
            card.Controls.Add(feedbackMetricValues[index]);
            card.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(18, 82), ForeColor = index == 0 ? Color.FromArgb(185, 28, 28) : Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, UseMnemonic = false });
            return card;
        }

        private void UpdateFeedbackTabStyles(FlowLayoutPanel tabs)
        {
            foreach (Button tab in tabs.Controls)
                tab.ForeColor = Equals(tab.Tag, tabs.Tag) ? Blue : Muted;
            tabs.Invalidate();
        }

        private void LoadFeedbackInbox()
        {
            if (grid == null) return;
            var allFeedback = repository.GetAllFeedback();
            var data = string.IsNullOrWhiteSpace(searchBox == null ? string.Empty : searchBox.Text) ? allFeedback : repository.SearchFeedback(searchBox.Text);
            var filtered = data.Clone();
            var activeTab = "Open";
            var archivedCount = 0;
            foreach (DataRow row in allFeedback.Rows) if (IsFeedbackArchived(row)) archivedCount++;
            if (grid.Parent != null)
            {
                foreach (Control control in grid.Parent.Parent.Controls)
                {
                    var tabs = control as FlowLayoutPanel;
                    if (tabs == null) continue;
                    if (tabs.Tag != null) activeTab = Convert.ToString(tabs.Tag);
                    foreach (Control tabControl in tabs.Controls)
                    {
                        var tab = tabControl as Button;
                        if (tab != null && Convert.ToString(tab.Tag) == "Archived") tab.Text = "Archived (" + archivedCount.ToString("N0") + ")";
                    }
                }
            }
            var type = filterBox == null || filterBox.SelectedIndex <= 0 ? string.Empty : Convert.ToString(filterBox.SelectedItem);
            foreach (DataRow row in data.Rows)
            {
                var archived = IsFeedbackArchived(row);
                var status = TextValue(row, "ResolutionStatus");
                if (activeTab == "Archived") { if (!archived) continue; }
                else
                {
                    if (archived) continue;
                    if (activeTab == "Open" && status == "Resolved") continue;
                    if (activeTab == "Resolved" && status != "Resolved") continue;
                }
                if (!string.IsNullOrEmpty(type) && !string.Equals(TextValue(row, "Type"), type, StringComparison.OrdinalIgnoreCase)) continue;
                filtered.ImportRow(row);
            }
            loadingSelection = true; grid.DataSource = filtered; loadingSelection = false;
            ConfigureFeedbackGrid();
            if (grid.Rows.Count > 0)
            {
                if (grid.SelectedRows.Count == 0)
                {
                    grid.Rows[0].Selected = true;
                    if (grid.CurrentCell == null && grid.Rows[0].Cells.Count > 0) grid.CurrentCell = grid.Rows[0].Cells[0];
                }
                FeedbackSelectionChanged(grid, EventArgs.Empty);
            }
            else ClearFeedbackDetails();
            foreach (Control control in grid.Parent.Parent.Controls)
            {
                var tabs = control as FlowLayoutPanel;
                if (tabs == null) continue;
                foreach (Control tabControl in tabs.Controls)
                {
                    var tab = tabControl as Button;
                    if (tab != null && Convert.ToString(tab.Tag) == "Archived") tab.Text = "Archived (" + archivedCount.ToString("N0") + ")";
                }
            }
        }

        private void ConfigureFeedbackGrid()
        {
            if (grid == null) return;
            var visibleColumns = new[] { "Type", "TicketNumber", "ClientName", "ResolutionStatus", "CreatedAt", "FeedbackDetails" };
            foreach (DataGridViewColumn column in grid.Columns) column.Visible = Array.IndexOf(visibleColumns, column.Name) >= 0;
            grid.AutoGenerateColumns = false;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.RowTemplate.Height = 46;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FAFC");
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
            foreach (DataGridViewRow row in grid.Rows) row.Height = 46;
            if (grid.Columns["Type"] != null) grid.Columns["Type"].HeaderText = "CASE";
            if (grid.Columns["TicketNumber"] != null) grid.Columns["TicketNumber"].HeaderText = "ORDER";
            if (grid.Columns["ClientName"] != null) { grid.Columns["ClientName"].HeaderText = "CUSTOMER"; grid.Columns["ClientName"].MinimumWidth = 140; grid.Columns["ClientName"].FillWeight = 130F; }
            if (grid.Columns["ResolutionStatus"] != null) grid.Columns["ResolutionStatus"].HeaderText = "STATUS";
            if (grid.Columns["CreatedAt"] != null) { grid.Columns["CreatedAt"].HeaderText = "RECEIVED"; grid.Columns["CreatedAt"].DefaultCellStyle.Format = "dd MMM yyyy"; }
            if (grid.Columns["ResolutionStatus"] != null) grid.Columns["ResolutionStatus"].MinimumWidth = 100;
            AddDetailsActionColumn(grid, "FeedbackDetails", "View details →", "Feedback case details");
            if (grid.Columns["FeedbackDetails"] != null)
            {
                grid.Columns["FeedbackDetails"].Visible = true;
                grid.Columns["FeedbackDetails"].HeaderText = "ACTION";
                grid.Columns["FeedbackDetails"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                grid.Columns["FeedbackDetails"].FillWeight = 16F;
            }
        }

        private void FeedbackGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (grid == null || e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "FeedbackDetails") return;
            var view = grid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            selectedId = IntValue(row, "FeedbackId");
            if (IsFeedbackArchived(row))
            {
                if (MessageBox.Show(this, "Restore this feedback case to the active list?", "Restore case", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                repository.ArchiveFeedback(selectedId, false);
                RefreshFeedback();
                return;
            }
            OpenFeedbackDetailsDialog(row);
        }

        private void FeedbackGridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (grid == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var view = grid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            var column = grid.Columns[e.ColumnIndex].Name;
            if (column == "ClientName")
            {
                e.PaintBackground(e.CellBounds, true);
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 4, e.CellBounds.Width - 14, e.CellBounds.Height - 8);
                using (var bold = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, TextValue(row, "ClientName"), bold, bounds, Navy, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (column == "ResolutionStatus")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsFeedbackArchived(row);
                var status = archived ? "Archived" : TextValue(row, "ResolutionStatus");
                var fill = archived ? ColorTranslator.FromHtml("#F1F5F9") : status == "Resolved" ? ColorTranslator.FromHtml("#DCFCE7") : status == "Pending" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#DBEAFE");
                var fore = archived ? ColorTranslator.FromHtml("#64748B") : status == "Resolved" ? ColorTranslator.FromHtml("#15803D") : status == "Pending" ? ColorTranslator.FromHtml("#B45309") : ColorTranslator.FromHtml("#1D4ED8");
                int pillY = e.CellBounds.Y + (e.CellBounds.Height - 24) / 2;
                var pill = new Rectangle(e.CellBounds.X + 6, pillY, 82, 24);
                using (var path = RoundedPath(pill, 12)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 7.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, status, font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (column == "FeedbackDetails")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsFeedbackArchived(row);
                using (var font = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, archived ? "Restore →" : "View details →", font, e.CellBounds, archived ? ColorTranslator.FromHtml("#15803D") : ColorTranslator.FromHtml("#1E3A8A"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void UpdateFeedbackMetrics(DataTable feedback)
        {
            if (feedbackMetricValues == null) return;
            var open = 0; var resolvedMonth = 0;
            foreach (DataRow row in feedback.Rows)
            {
                if (IsFeedbackArchived(row)) continue;
                var status = TextValue(row, "ResolutionStatus");
                if (status != "Resolved") open++;
                else
                {
                    var date = row.IsNull("CreatedAt") ? DateTime.MinValue : Convert.ToDateTime(row["CreatedAt"]);
                    if (date.Year == DateTime.Today.Year && date.Month == DateTime.Today.Month) resolvedMonth++;
                }
            }
            feedbackMetricValues[0].Text = open.ToString("N0");
            feedbackMetricValues[1].Text = resolvedMonth.ToString("N0");
            feedbackMetricValues[2].Text = "4.8 / 5";
            feedbackMetricValues[3].Text = "2h 15m";
        }

        private void FeedbackSelectionChanged(object sender, EventArgs e)
        {
            var row = SelectedDataRow(); if (row == null || loadingSelection) return;
            selectedId = IntValue(row, "FeedbackId");
            if (feedbackNote != null) feedbackNote.Clear();
            SelectValue(feedbackClient, IntValue(row, "ClientId")); SelectText(feedbackTicket, TextValue(row, "TicketNumber")); SelectText(feedbackType, TextValue(row, "Type")); SelectText(feedbackStatus, TextValue(row, "ResolutionStatus")); SetText(feedbackSubject, row, "Subject"); SetText(feedbackMessage, row, "Message");
            if (feedbackDetailCode != null)
            {
                var caseYear = row.IsNull("CreatedAt") ? DateTime.Today.Year : Convert.ToDateTime(row["CreatedAt"]).Year;
                feedbackDetailCode.Text = "CASE-" + caseYear.ToString(CultureInfo.InvariantCulture) + selectedId.ToString("D4") + " · " + TextValue(row, "Type");
            }
            if (feedbackDetailSubject != null) feedbackDetailSubject.Text = TextValue(row, "Subject");
            if (feedbackDetailMeta != null) feedbackDetailMeta.Text = TextValue(row, "ClientName") + (string.IsNullOrWhiteSpace(TextValue(row, "TicketNumber")) ? string.Empty : " · " + TextValue(row, "TicketNumber"));
            if (feedbackDetailStatus != null)
            {
                var archived = IsFeedbackArchived(row);
                var status = archived ? "Archived" : TextValue(row, "ResolutionStatus");
                feedbackDetailStatus.Text = status;
                feedbackDetailStatus.SetColors(archived ? ColorTranslator.FromHtml("#F1F5F9") : status == "Resolved" ? ColorTranslator.FromHtml("#DCFCE7") : status == "Pending" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#DBEAFE"), archived ? ColorTranslator.FromHtml("#64748B") : status == "Resolved" ? ColorTranslator.FromHtml("#15803D") : status == "Pending" ? ColorTranslator.FromHtml("#B45309") : ColorTranslator.FromHtml("#1D4ED8"));
            }
            if (feedbackDetailMessage != null) feedbackDetailMessage.Text = TextValue(row, "Message");
            if (feedbackDetailConcern != null)
            {
                var created = row.IsNull("CreatedAt") ? "Creation time unavailable" : "Created " + Convert.ToDateTime(row["CreatedAt"]).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture);
                var notes = TextValue(row, "ResolutionNotes");
                feedbackDetailConcern.Text = created + Environment.NewLine + (string.IsNullOrWhiteSpace(notes) ? "No resolution notes yet." : notes.Replace("\n", Environment.NewLine));
            }
        }

        private void ClearFeedbackDetails()
        {
            selectedId = 0;
            if (feedbackDetailCode != null) feedbackDetailCode.Text = "Select a feedback case";
            if (feedbackDetailSubject != null) feedbackDetailSubject.Text = string.Empty;
            if (feedbackDetailMeta != null) feedbackDetailMeta.Text = string.Empty;
            if (feedbackDetailMessage != null) feedbackDetailMessage.Text = string.Empty;
            if (feedbackDetailConcern != null) feedbackDetailConcern.Text = string.Empty;
            if (feedbackDetailStatus != null) { feedbackDetailStatus.Text = "Pending"; feedbackDetailStatus.SetColors(ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309")); }
            if (feedbackNote != null) feedbackNote.Clear();
        }

        private static bool IsFeedbackArchived(DataRow row)
        {
            if (row == null) return false;
            if (row.Table.Columns.Contains("IsArchived") && !row.IsNull("IsArchived")) return Convert.ToBoolean(row["IsArchived"]);
            return string.Equals(TextValue(row, "ResolutionStatus"), "Archived", StringComparison.OrdinalIgnoreCase);
        }

        private void AddFeedbackNote()
        {
            if (selectedId == 0) { WarnSelectRow(); return; }
            var row = SelectedDataRow();
            if (row == null || IsFeedbackArchived(row)) return;
            if (feedbackNote == null || string.IsNullOrWhiteSpace(feedbackNote.Text))
            {
                MessageBox.Show(this, "Enter a resolution note before adding it.", "Note required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show(this, "Add this note to the case timeline?", "Confirm note", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var note = DateTime.Now.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture) + " · " + staffName + ": " + feedbackNote.Text.Trim();
            repository.AddFeedbackResolutionNote(selectedId, note);
            if (TextValue(row, "ResolutionStatus") != "Resolved") repository.UpdateFeedback(selectedId, IntValue(row, "ClientId"), TextValue(row, "TicketNumber"), TextValue(row, "Type"), TextValue(row, "Subject"), TextValue(row, "Message"), "In Progress");
            feedbackNote.Clear();
            RefreshFeedback();
            MessageBox.Show(this, "The case note was added successfully.", "Note added", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ResolveFeedback()
        {
            if (selectedId == 0) { WarnSelectRow(); return; }
            var row = SelectedDataRow();
            if (row == null || IsFeedbackArchived(row)) return;
            if (MessageBox.Show(this, "Mark this customer case as resolved?", "Confirm resolution", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            repository.UpdateFeedback(selectedId, IntValue(row, "ClientId"), TextValue(row, "TicketNumber"), TextValue(row, "Type"), TextValue(row, "Subject"), TextValue(row, "Message"), "Resolved");
            RefreshFeedback();
            MessageBox.Show(this, "The customer case was marked as resolved.", "Case resolved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenFeedbackCreateDialog()
        {
            using (var dialog = new Form { Text = "Log feedback", ClientSize = new Size(720, 520), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = false, Font = Font, BackColor = Color.White })
            {
                dialog.Controls.Add(new Label { Text = "Log feedback", Location = new Point(28, 22), Size = new Size(664, 30), AutoSize = false, ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent });
                dialog.Controls.Add(new Label { Text = "Record customer feedback or service complaints and link to a print order.", Location = new Point(28, 56), Size = new Size(664, 20), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent });
                var card = new RoundedPanel { Location = new Point(28, 92), Size = new Size(664, 348), Radius = 12, BackColor = ColorTranslator.FromHtml("#F8FAFC"), BorderColor = ColorTranslator.FromHtml("#E2E8F0") };
                var client = new ComboBox { Location = new Point(24, 40), Size = new Size(300, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F), DataSource = repository.GetAllClients(), DisplayMember = "DisplayName", ValueMember = "ClientId" };
                var ticket = new ComboBox { Location = new Point(340, 40), Size = new Size(300, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F), DataSource = repository.GetAllOrders(), DisplayMember = "TicketNumber", ValueMember = "TicketNumber" };
                var type = new ComboBox { Location = new Point(24, 126), Size = new Size(200, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F) }; type.Items.AddRange(new object[] { "Feedback", "Complaint" }); type.SelectedIndex = 0;
                var status = new ComboBox { Location = new Point(242, 126), Size = new Size(200, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F) }; status.Items.AddRange(new object[] { "Pending", "In Progress" }); status.SelectedIndex = 0;
                var subject = new TextBox { Location = new Point(460, 126), Size = new Size(180, 34), Font = new Font("Segoe UI", 9.5F) };
                var message = new TextBox { Location = new Point(24, 212), Size = new Size(616, 96), Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9.5F), MaxLength = 1000 };
                foreach (var combo in new[] { client, ticket, type, status }) combo.DrawItem += OrderFilterDrawItem;
                SetPlaceholder(subject, "Enter concise subject..."); SetPlaceholder(message, "Describe the customer's feedback or issue...");
                card.Controls.Add(FeedbackFormLabel("Client *", 24, 20, 300)); card.Controls.Add(FeedbackFormLabel("Print Order Ticket *", 340, 20, 300));
                card.Controls.Add(FeedbackFormLabel("Type *", 24, 106, 200)); card.Controls.Add(FeedbackFormLabel("Resolution Status *", 242, 106, 200)); card.Controls.Add(FeedbackFormLabel("Subject *", 460, 106, 180));
                card.Controls.Add(FeedbackFormLabel("Customer Message / Concern *", 24, 192, 616));
                card.Controls.Add(client); card.Controls.Add(ticket); card.Controls.Add(type); card.Controls.Add(status); card.Controls.Add(subject); card.Controls.Add(message); dialog.Controls.Add(card);
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(460, 458); cancel.Size = new Size(96, 38); cancel.FlatStyle = FlatStyle.Flat; cancel.BackColor = Color.White; cancel.ForeColor = ColorTranslator.FromHtml("#475569"); cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1; cancel.DialogResult = DialogResult.Cancel;
                var create = ActionButton("Create case", true); create.Location = new Point(568, 458); create.Size = new Size(124, 38); create.BackColor = Orange; create.ForeColor = Color.White; create.FlatAppearance.BorderColor = Orange;
                create.Click += delegate
                {
                    if (client.SelectedValue == null || ticket.SelectedValue == null || type.SelectedItem == null || status.SelectedItem == null || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(message.Text)) { MessageBox.Show(dialog, "Please complete all required fields before creating the case.", "Feedback details required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    var clientId = Convert.ToInt32(client.SelectedValue); var ticketNumber = Convert.ToString(ticket.SelectedValue); var caseType = Convert.ToString(type.SelectedItem);
                    foreach (DataRow duplicate in repository.GetAllFeedback().Rows)
                        if (!IsFeedbackArchived(duplicate) && TextValue(duplicate, "ResolutionStatus") != "Resolved" && IntValue(duplicate, "ClientId") == clientId && TextValue(duplicate, "TicketNumber") == ticketNumber && TextValue(duplicate, "Type") == caseType && string.Equals(TextValue(duplicate, "Subject").Trim(), subject.Text.Trim(), StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(dialog, "An open case with this client, order, type, and subject already exists.", "Duplicate case", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (MessageBox.Show(dialog, "Are you sure you want to create this customer case?", "Confirm create", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    repository.AddFeedback(clientId, ticketNumber, caseType, subject.Text.Trim(), message.Text.Trim(), Convert.ToString(status.SelectedItem)); dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                dialog.Controls.Add(cancel); dialog.Controls.Add(create); dialog.CancelButton = cancel; dialog.AcceptButton = create;
                if (dialog.ShowDialog(this) == DialogResult.OK) RefreshFeedback();
            }
        }

        private static Label FeedbackFormLabel(string text, int x, int y, int width)
        {
            return new Label { Text = text, Location = new Point(x, y), Size = new Size(width, 16), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#1E293B"), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), BackColor = Color.Transparent };
        }

        private void OpenFeedbackDetailsDialog(DataRow row)
        {
            if (row == null) return;
            var feedbackId = IntValue(row, "FeedbackId");
            using (var dialog = new Form { Text = "Feedback case details", ClientSize = new Size(720, 600), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, AutoScroll = false, Font = Font, BackColor = Color.White })
            {
                dialog.Controls.Add(new Label { Text = "Feedback case details", Location = new Point(28, 22), Size = new Size(664, 30), AutoSize = false, ForeColor = Blue, Font = new Font("Segoe UI", 20F, FontStyle.Bold), BackColor = Color.Transparent });
                dialog.Controls.Add(new Label { Text = "Review case information and update the resolution details.", Location = new Point(28, 56), Size = new Size(664, 20), AutoSize = false, ForeColor = ColorTranslator.FromHtml("#475569"), Font = new Font("Segoe UI", 9F), BackColor = Color.Transparent });
                var card = new RoundedPanel { Location = new Point(28, 92), Size = new Size(664, 428), Radius = 12, BackColor = ColorTranslator.FromHtml("#F8FAFC"), BorderColor = ColorTranslator.FromHtml("#E2E8F0") };
                Func<string, int, int, int, TextBox> valueBox = delegate(string text, int x, int y, int width) { return new TextBox { Text = string.IsNullOrWhiteSpace(text) ? "N/A" : text, Location = new Point(x, y), Size = new Size(width, 30), ReadOnly = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Font = new Font("Segoe UI", 9F) }; };
                var client = valueBox(TextValue(row, "ClientName"), 24, 40, 300);
                var company = valueBox(TextValue(row, "CompanyName"), 340, 40, 300);
                var ticket = valueBox(TextValue(row, "TicketNumber"), 24, 104, 300);
                var created = valueBox(row.IsNull("CreatedAt") ? string.Empty : Convert.ToDateTime(row["CreatedAt"]).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture), 340, 104, 300);
                var type = new ComboBox { Location = new Point(24, 168), Size = new Size(200, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F) }; type.Items.AddRange(new object[] { "Feedback", "Complaint" }); SelectText(type, TextValue(row, "Type"));
                var status = new ComboBox { Location = new Point(242, 168), Size = new Size(200, 34), DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 28, Font = new Font("Segoe UI", 9.5F) }; status.Items.AddRange(new object[] { "Pending", "In Progress", "Resolved" }); SelectText(status, TextValue(row, "ResolutionStatus"));
                type.DrawItem += OrderFilterDrawItem; status.DrawItem += OrderFilterDrawItem;
                var subject = new TextBox { Text = TextValue(row, "Subject"), Location = new Point(24, 232), Size = new Size(616, 32), Font = new Font("Segoe UI", 9.5F) };
                var message = new TextBox { Text = TextValue(row, "Message"), Location = new Point(24, 298), Size = new Size(616, 108), Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 1000, Font = new Font("Segoe UI", 9.5F) };
                card.Controls.Add(FeedbackFormLabel("Client Name", 24, 20, 300)); card.Controls.Add(FeedbackFormLabel("Company", 340, 20, 300));
                card.Controls.Add(FeedbackFormLabel("Print Order", 24, 84, 300)); card.Controls.Add(FeedbackFormLabel("Created At", 340, 84, 300));
                card.Controls.Add(FeedbackFormLabel("Case Type *", 24, 148, 200)); card.Controls.Add(FeedbackFormLabel("Resolution Status *", 242, 148, 200));
                card.Controls.Add(FeedbackFormLabel("Subject *", 24, 212, 616)); card.Controls.Add(FeedbackFormLabel("Customer Message *", 24, 278, 616));
                card.Controls.Add(client); card.Controls.Add(company); card.Controls.Add(ticket); card.Controls.Add(created); card.Controls.Add(type); card.Controls.Add(status); card.Controls.Add(subject); card.Controls.Add(message); dialog.Controls.Add(card);
                var archive = ActionButton("Archive case", false); archive.Location = new Point(28, 548); archive.Size = new Size(136, 38); archive.FlatStyle = FlatStyle.Flat; archive.BackColor = Color.White; archive.ForeColor = ColorTranslator.FromHtml("#DC2626"); archive.Font = new Font("Segoe UI", 9F, FontStyle.Bold); archive.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#DC2626"); archive.FlatAppearance.BorderSize = 1;
                var cancel = ActionButton("Cancel", false); cancel.Location = new Point(460, 548); cancel.Size = new Size(96, 38); cancel.FlatStyle = FlatStyle.Flat; cancel.BackColor = Color.White; cancel.ForeColor = ColorTranslator.FromHtml("#475569"); cancel.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#CBD5E1"); cancel.FlatAppearance.BorderSize = 1; cancel.DialogResult = DialogResult.Cancel;
                var save = ActionButton("Save changes", true); save.Location = new Point(568, 548); save.Size = new Size(124, 38); save.BackColor = Orange; save.ForeColor = Color.White; save.FlatAppearance.BorderColor = Orange;
                archive.Click += delegate
                {
                    if (MessageBox.Show(dialog, "Archive this feedback case? It will remain available under Archived.", "Confirm archive", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    repository.ArchiveFeedback(feedbackId, true); dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                save.Click += delegate
                {
                    if (type.SelectedItem == null || status.SelectedItem == null || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(message.Text)) { MessageBox.Show(dialog, "Please complete all required fields before saving.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (MessageBox.Show(dialog, "Save changes to this feedback case?", "Confirm changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    repository.UpdateFeedback(feedbackId, IntValue(row, "ClientId"), TextValue(row, "TicketNumber"), Convert.ToString(type.SelectedItem), subject.Text.Trim(), message.Text.Trim(), Convert.ToString(status.SelectedItem)); dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                dialog.Controls.Add(archive); dialog.Controls.Add(cancel); dialog.Controls.Add(save); dialog.CancelButton = cancel; dialog.AcceptButton = save;
                if (dialog.ShowDialog(this) == DialogResult.OK) RefreshFeedback();
            }
        }

        private void OpenFeedbackEditor()
        {
            OpenFeedbackCreateDialog();
        }

        private void OpenFeedbackEditorLegacy(bool editing = false)
        {
            var existing = editing ? SelectedDataRow() : null;
            if (editing && existing == null) { WarnSelectRow(); return; }
            using (var dialog = new Form { Text = editing ? "Edit feedback case" : "Log feedback", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(500, 560), Font = Font, BackColor = Canvas })
            {
                var client = new ComboBox { Left = 22, Top = 42, Width = 445, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = repository.GetAllClients(), DisplayMember = "DisplayName", ValueMember = "ClientId" };
                var ticket = new ComboBox { Left = 22, Top = 105, Width = 445, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = repository.GetAllOrders(), DisplayMember = "TicketNumber", ValueMember = "TicketNumber" };
                var type = new ComboBox { Left = 22, Top = 168, Width = 445, DropDownStyle = ComboBoxStyle.DropDownList }; type.Items.AddRange(new object[] { "Feedback", "Complaint" }); type.SelectedIndex = 0;
                var status = new ComboBox { Left = 22, Top = 231, Width = 445, DropDownStyle = ComboBoxStyle.DropDownList }; status.Items.AddRange(new object[] { "Pending", "In Progress", "Resolved" }); status.SelectedIndex = 0;
                var subject = new TextBox { Left = 22, Top = 294, Width = 445, Height = 30 };
                var message = new TextBox { Left = 22, Top = 350, Width = 445, Height = 92, Multiline = true };
                SetPlaceholder(subject, "Enter a concise case subject...");
                SetPlaceholder(message, "Describe the customer's feedback or concern...");
                dialog.Controls.Add(new Label { Text = "Client", Left = 22, Top = 20, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(new Label { Text = "Print order ticket", Left = 22, Top = 82, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(new Label { Text = "Type", Left = 22, Top = 145, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(new Label { Text = "Resolution status", Left = 22, Top = 208, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(new Label { Text = "Subject", Left = 22, Top = 271, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(new Label { Text = "Message", Left = 22, Top = 328, AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 8F, FontStyle.Bold) });
                dialog.Controls.Add(client); dialog.Controls.Add(ticket); dialog.Controls.Add(type); dialog.Controls.Add(status); dialog.Controls.Add(subject); dialog.Controls.Add(message);
                if (existing != null)
                {
                    SelectValue(client, IntValue(existing, "ClientId")); SelectText(ticket, TextValue(existing, "TicketNumber")); SelectText(type, TextValue(existing, "Type")); SelectText(status, TextValue(existing, "ResolutionStatus"));
                    subject.Text = TextValue(existing, "Subject"); message.Text = TextValue(existing, "Message");
                }
                var save = ActionButton(editing ? "Save case" : "Create case", true); save.Left = 319; save.Top = 492; save.Width = 148;
                save.Click += delegate
                {
                    if (client.SelectedValue == null || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(message.Text)) { MessageBox.Show(this, "Select a client and enter a subject and message.", "Feedback details required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    var clientId = Convert.ToInt32(client.SelectedValue);
                    var ticketNumber = ticket.SelectedItem == null ? string.Empty : Convert.ToString(ticket.Text);
                    var caseType = Convert.ToString(type.SelectedItem);
                    foreach (DataRow duplicate in repository.GetAllFeedback().Rows)
                    {
                        if (IntValue(duplicate, "FeedbackId") != (editing ? selectedId : 0) && TextValue(duplicate, "ResolutionStatus") != "Resolved" && IntValue(duplicate, "ClientId") == clientId && TextValue(duplicate, "TicketNumber") == ticketNumber && TextValue(duplicate, "Type") == caseType && string.Equals(TextValue(duplicate, "Subject").Trim(), subject.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            MessageBox.Show(this, "An open case with this client, order, type, and subject already exists.", "Duplicate case", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                    var action = editing ? "update" : "create";
                    if (MessageBox.Show(dialog, "Are you sure you want to " + action + " this customer case?", "Confirm " + action, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    if (editing) repository.UpdateFeedback(selectedId, clientId, ticketNumber, caseType, subject.Text.Trim(), message.Text.Trim(), Convert.ToString(status.SelectedItem));
                    else repository.AddFeedback(clientId, ticketNumber, caseType, subject.Text.Trim(), message.Text.Trim(), Convert.ToString(status.SelectedItem));
                    MessageBox.Show(dialog, "The customer case was saved successfully.", "Case saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                };
                dialog.Controls.Add(save);
                if (dialog.ShowDialog(this) == DialogResult.OK) RefreshFeedback();
            }
        }

        private TextBox BuildModuleHeader(string title, string subtitle, EventHandler searchChanged, string filterColumn)
        {
            contentPanel.AutoScroll = false;
            var pageLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));
            pageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 224F));
            pageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            moduleHeader = (Panel)SectionHeading(title, subtitle, 18F, Blue);
            pageLayout.Controls.Add(moduleHeader, 0, 0);

            var editorCard = new RoundedPanel { Dock = DockStyle.Fill, BackColor = Color.White, BorderColor = Border, Radius = 12, Padding = new Padding(16), Margin = new Padding(0, 0, 0, 12) };
            var editorLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            _editorFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(0, 2, 0, 2), Margin = Padding.Empty };
            _editorActions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.White, Padding = new Padding(0, 3, 0, 0), Margin = Padding.Empty };
            editorLayout.Controls.Add(_editorFlow, 0, 0);
            editorLayout.Controls.Add(_editorActions, 0, 1);
            editorCard.Controls.Add(editorLayout);
            pageLayout.Controls.Add(editorCard, 0, 1);

            var recordsCard = new RoundedPanel { Dock = DockStyle.Fill, BackColor = Color.White, BorderColor = Border, Radius = 12, Padding = new Padding(12), Margin = Padding.Empty };
            var recordsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = Padding.Empty, Padding = Padding.Empty };
            recordsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            recordsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            recordsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            moduleToolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = true, BackColor = Color.White, Padding = Padding.Empty, Margin = Padding.Empty };
            var box = new TextBox { Width = 250, Height = 30, Font = new Font("Segoe UI", 9.5F), Margin = new Padding(0, 4, 10, 0), AccessibleName = "Search records" };
            box.TextChanged += searchChanged;
            moduleToolbar.Controls.Add(box);
            filterField = filterColumn;
            filterBox = new ComboBox { Width = 170, Height = 30, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 4, 10, 0), DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Filter records" };
            filterBox.Items.Add("All");
            filterBox.SelectedIndex = 0;
            filterBox.SelectedIndexChanged += delegate { if (!updatingFilter) ApplyGridFilter(); };
            moduleToolbar.Controls.Add(filterBox);
            recordsLayout.Controls.Add(moduleToolbar, 0, 0);
            gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
            recordsLayout.Controls.Add(gridHost, 0, 1);
            recordsCard.Controls.Add(recordsLayout);
            pageLayout.Controls.Add(recordsCard, 0, 2);
            contentPanel.Controls.Add(pageLayout);
            SetPlaceholder(box, "Search records...");
            searchBox = box;
            return box;
        }

        private FlowLayoutPanel _editorFlow;
        private FlowLayoutPanel _editorActions;
        private Panel gridHost;
        private Button enquiryUpdateButton;
        private Button enquiryConvertButton;

        private DataGridView CreateCrudGrid()
        {
            var result = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells, ScrollBars = ScrollBars.Both, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 36, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, RowTemplate = { Height = 32 }, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, Margin = Padding.Empty };
            StyleGrid(result, false);
            gridHost.Controls.Add(result);
            return result;
        }

        private void AddCrudActions(Action add, Action update, Action delete)
        {
            AddModuleAction("Save", true, add);
            AddModuleAction("Update", false, update);
            AddModuleAction("Delete", false, delete);
            AddModuleAction("Clear", false, ClearEditors);
        }

        private Button AddModuleAction(string text, bool primary, Action action)
        {
            var button = ActionButton(text, primary);
            var width = text == "Send Customer Notification" ? 200 : text == "Convert to Print Order" ? 170 : text.StartsWith("Add ", StringComparison.Ordinal) ? 128 : 94;
            button.Size = new Size(width, primary ? 38 : 36);
            button.Margin = new Padding(0, 2, 8, 0);
            button.Click += delegate { action(); };
            if (_editorActions != null) _editorActions.Controls.Add(button);
            return button;
        }

        private TextBox AddTextField(string label, int width)
        {
            var field = NewFieldPanel(label, width);
            var input = new TextBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), BorderStyle = BorderStyle.FixedSingle };
            SetPlaceholder(input, "Enter " + label.ToLowerInvariant() + "...");
            field.Controls.Add(input);
            _editorFlow.Controls.Add(field);
            return input;
        }

        private NumericUpDown AddNumberField(string label, int width, decimal minimum, decimal maximum, int decimals)
        {
            var field = NewFieldPanel(label, width);
            var input = new NumericUpDown { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), Minimum = minimum, Maximum = maximum, DecimalPlaces = decimals, ThousandsSeparator = true, BorderStyle = BorderStyle.FixedSingle };
            field.Controls.Add(input);
            _editorFlow.Controls.Add(field);
            return input;
        }

        private ComboBox AddComboField(string label, string[] items)
        {
            var field = NewFieldPanel(label, 185);
            var input = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, IntegralHeight = false };
            input.Items.AddRange(items);
            if (input.Items.Count > 0) input.SelectedIndex = 0;
            field.Controls.Add(input);
            _editorFlow.Controls.Add(field);
            return input;
        }

        private DateTimePicker AddDateField(string label)
        {
            var field = NewFieldPanel(label, 185);
            var input = new DateTimePicker { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), Format = DateTimePickerFormat.Short };
            field.Controls.Add(input);
            _editorFlow.Controls.Add(field);
            return input;
        }

        private Label AddInlineStatusField(string label, string initial)
        {
            var field = NewFieldPanel(label, 185);
            var value = new Label { Dock = DockStyle.Bottom, Height = 30, Text = initial, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Navy, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Padding = new Padding(8, 0, 4, 0), BackColor = Color.FromArgb(248, 250, 252), BorderStyle = BorderStyle.FixedSingle };
            field.Controls.Add(value);
            _editorFlow.Controls.Add(field);
            return value;
        }

        private static Panel NewFieldPanel(string label, int width)
        {
            var panel = new Panel { Width = width, Height = 62, Margin = new Padding(0, 0, 10, 8), BackColor = Color.White, Padding = new Padding(0, 0, 0, 2) };
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 23, ForeColor = Color.FromArgb(51, 65, 85), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
            return panel;
        }

        private ComboBox AddClientSelector(string label)
        {
            var field = NewFieldPanel(label, 205);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, DataSource = repository.GetAllClients(), DisplayMember = "DisplayName", ValueMember = "ClientId", IntegralHeight = false };
            field.Controls.Add(combo); _editorFlow.Controls.Add(field); return combo;
        }

        private ComboBox AddMaterialSelector(string label)
        {
            var field = NewFieldPanel(label, 225);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, DataSource = repository.GetAllMaterials(), DisplayMember = "MaterialName", ValueMember = "MaterialId", IntegralHeight = false };
            field.Controls.Add(combo); _editorFlow.Controls.Add(field); return combo;
        }

        private ComboBox AddServiceSelector(string label)
        {
            var field = NewFieldPanel(label, 225);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, DataSource = repository.GetActiveServices(), DisplayMember = "ServiceName", ValueMember = "ServiceId", IntegralHeight = false };
            field.Controls.Add(combo); _editorFlow.Controls.Add(field); return combo;
        }

        private ComboBox AddOrderSelector(string label)
        {
            var field = NewFieldPanel(label, 220);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, DataSource = repository.GetAllOrders(), DisplayMember = "TicketNumber", ValueMember = "PrintOrderId", IntegralHeight = false };
            field.Controls.Add(combo); _editorFlow.Controls.Add(field); return combo;
        }

        private ComboBox AddPromoSelector(string label)
        {
            var field = NewFieldPanel(label, 205);
            var combo = new ComboBox { Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5F), DropDownStyle = ComboBoxStyle.DropDownList, DataSource = repository.GetAllPromos(), DisplayMember = "PromoCode", ValueMember = "PromoId", IntegralHeight = false };
            field.Controls.Add(combo); _editorFlow.Controls.Add(field); return combo;
        }

        private void SetGrid(DataTable table)
        {
            if (grid == null) return;
            loadingSelection = true;
            gridDataSource = table;
            PopulateFilterOptions();
            grid.DataSource = table;
            foreach (var columnName in new[] { "ClientId", "PrintOrderId", "EnquiryId", "FeedbackId", "PaymentId", "MaterialId", "PromoId", "LoyaltyPoints", "Address" })
                if (grid.Columns[columnName] != null && columnName.EndsWith("Id", StringComparison.Ordinal)) grid.Columns[columnName].Visible = false;
            if (grid.Columns["DisplayName"] != null) grid.Columns["DisplayName"].HeaderText = "CLIENT";
            if (grid.Columns["FullName"] != null) grid.Columns["FullName"].HeaderText = "CLIENT";
            if (grid.Columns["ClientName"] != null) grid.Columns["ClientName"].HeaderText = "CLIENT";
            if (grid.Columns["CreatedAt"] != null) grid.Columns["CreatedAt"].DefaultCellStyle.Format = "MMM dd, yyyy";
            if (grid.Columns["PaidAt"] != null) grid.Columns["PaidAt"].DefaultCellStyle.Format = "MMM dd, yyyy";
            if (grid.Columns["FollowUpDate"] != null) grid.Columns["FollowUpDate"].DefaultCellStyle.Format = "MMM dd, yyyy";
            if (grid.Columns["IsArchived"] != null) grid.Columns["IsArchived"].HeaderText = "ARCHIVED";
            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.MinimumWidth = Math.Min(130, Math.Max(80, column.HeaderText.Length * 8));
                if (column.ValueType == typeof(decimal) || column.Name.IndexOf("Amount", StringComparison.OrdinalIgnoreCase) >= 0 || column.Name.IndexOf("Cost", StringComparison.OrdinalIgnoreCase) >= 0)
                    column.DefaultCellStyle.Format = "'PHP' #,##0.00";
            }
            loadingSelection = false;
            selectedId = 0;
            ApplyGridFilter();
        }

        private void PopulateFilterOptions()
        {
            if (filterBox == null || string.IsNullOrEmpty(filterField)) return;
            updatingFilter = true;
            filterBox.Items.Clear();
            filterBox.Items.Add("All");
            if (gridDataSource != null && !string.IsNullOrEmpty(filterField) && gridDataSource.Columns.Contains(filterField))
            {
                var values = new System.Collections.Generic.SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
                foreach (DataRow row in gridDataSource.Rows)
                    values.Add(row.IsNull(filterField) ? "(No company)" : Convert.ToString(row[filterField]));
                foreach (var value in values)
                    filterBox.Items.Add(value);
            }
            filterBox.SelectedIndex = 0;
            updatingFilter = false;
        }

        private void ApplyGridFilter()
        {
            if (grid == null || gridDataSource == null) return;
            var choice = filterBox == null ? "All" : Convert.ToString(filterBox.SelectedItem);
            if (string.IsNullOrEmpty(choice) || choice == "All" || string.IsNullOrEmpty(filterField) || !gridDataSource.Columns.Contains(filterField))
            {
                if (!ReferenceEquals(grid.DataSource, gridDataSource))
                {
                    loadingSelection = true;
                    grid.DataSource = gridDataSource;
                    loadingSelection = false;
                }
                selectedId = 0;
                return;
            }

            var view = new DataView(gridDataSource);
            var column = "[" + filterField.Replace("]", "]]" ) + "]";
            if (choice == "(No company)") view.RowFilter = column + " IS NULL OR " + column + " = ''";
            else view.RowFilter = column + " = '" + choice.Replace("'", "''") + "'";
            loadingSelection = true;
            grid.DataSource = view;
            loadingSelection = false;
            selectedId = 0;
        }

        private static void StyleGrid(DataGridView table, bool compact)
        {
            if (table == null) return;
            table.DataBindingComplete += delegate { ApplySaaSTableStyle(table); };
            ApplySaaSTableStyle(table);
            table.DefaultCellStyle.WrapMode = compact ? DataGridViewTriState.True : DataGridViewTriState.False;
        }

        private static void ApplySaaSTableStyle(DataGridView dgv)
        {
            if (dgv == null) return;
            dgv.EnableHeadersVisualStyles = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ScrollBars = ScrollBars.Vertical;
            dgv.ColumnHeadersHeight = 38;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            dgv.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            dgv.DefaultCellStyle.SelectionBackColor = GridSelection;
            dgv.DefaultCellStyle.SelectionForeColor = Navy;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgv.GridColor = GridDivider;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.RowTemplate.Height = 48;
            foreach (DataGridViewColumn column in dgv.Columns)
                if (!string.IsNullOrWhiteSpace(column.HeaderText)) column.HeaderText = column.HeaderText.ToUpperInvariant();
        }

        private static void SetPlaceholder(TextBox tb, string text)
        {
            PrintCraftCrm.UI.SaaSThemeHelper.SetPlaceholder(tb, text);
        }

        private static void AddKpiBadge(RoundedPanel card, string status)
        {
            Color fill;
            Color fore;
            if (status == "Pending" || status == "Queued") { fill = ColorTranslator.FromHtml("#FEF3C7"); fore = ColorTranslator.FromHtml("#B45309"); }
            else if (status == "Printing" || status == "In Progress") { fill = ColorTranslator.FromHtml("#DBEAFE"); fore = ColorTranslator.FromHtml("#1D4ED8"); }
            else if (status == "Complete" || status == "Active") { fill = ColorTranslator.FromHtml("#DCFCE7"); fore = ColorTranslator.FromHtml("#15803D"); }
            else { fill = ColorTranslator.FromHtml("#FEE2E2"); fore = ColorTranslator.FromHtml("#B91C1C"); }
            var badge = new StatusPill(status, fill, fore) { Size = new Size(76, 24), Location = new Point(0, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), BackColor = Color.Transparent };
            card.Controls.Add(badge);
            card.Resize += delegate { badge.Left = card.ClientSize.Width - badge.Width - 14; };
            badge.Left = Math.Max(0, card.ClientSize.Width - badge.Width - 14);
        }

        private static void OrderFilterDrawItem(object sender, DrawItemEventArgs e)
        {
            using (var background = new SolidBrush(Color.White)) e.Graphics.FillRectangle(background, e.Bounds);
            if (e.Index >= 0)
            {
                var combo = (ComboBox)sender;
                var text = combo.GetItemText(combo.Items[e.Index]);
                TextRenderer.DrawText(e.Graphics, text, combo.Font, e.Bounds, ColorTranslator.FromHtml("#1E293B"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.LeftAndRightPadding);
            }
            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus) e.DrawFocusRectangle();
        }

        private static string Php(decimal amount)
        {
            return "PHP " + amount.ToString("N2", CultureInfo.CurrentCulture);
        }

        private void AddDetailsActionColumn(DataGridView dgv, string columnName, string text, string title)
        {
            if (dgv == null || dgv.Columns.Contains(columnName)) return;
            var action = new DataGridViewLinkColumn { Name = columnName, HeaderText = "ACTION", Text = text, UseColumnTextForLinkValue = true, LinkBehavior = LinkBehavior.HoverUnderline, TrackVisitedState = false, FillWeight = 70, MinimumWidth = 105, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue };
            action.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            action.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            action.DefaultCellStyle.ForeColor = Blue;
            action.DefaultCellStyle.BackColor = Color.White;
            action.DefaultCellStyle.SelectionBackColor = GridSelection;
            action.DefaultCellStyle.SelectionForeColor = Blue;
            action.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            dgv.Columns.Add(action);
        }

        private void HandleDetailsActionClick(DataGridView dgv, string columnName, string title, DataGridViewCellEventArgs e)
        {
            if (dgv == null || e.RowIndex < 0 || e.ColumnIndex < 0 || dgv.Columns[e.ColumnIndex].Name != columnName) return;
            var view = dgv.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            ShowRecordDetails(title, view.Row, null, null);
        }

        private void ShowRecordDetails(string title, DataRow row, string actionText, Action action)
        {
            if (row == null || row.Table == null) return;
            var fieldsToShow = new System.Collections.Generic.List<KeyValuePair<string, string>>();
            var isClient = title.StartsWith("Client profile details", StringComparison.OrdinalIgnoreCase);
            var isOrder = title.StartsWith("Order details", StringComparison.OrdinalIgnoreCase);
            var isInvoice = title.StartsWith("Invoice details", StringComparison.OrdinalIgnoreCase);
            if (isClient)
            {
                fieldsToShow.Add(new KeyValuePair<string, string>("Client Code", "ClientCode"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Full Name", "DisplayName"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Company / Account", "CompanyName"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Account Type", "ClientType"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Email Address", "EmailAddress"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Mobile Number", "ContactNumber"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Billing Address", "Address"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Loyalty Points", "LoyaltyPoints"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Total Orders", "OrderCount"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Status", "ClientStatus"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Customer Since", "CreatedAt"));
            }
            else if (isInvoice)
            {
                fieldsToShow.Add(new KeyValuePair<string, string>("Invoice Number", "ReceiptNumber"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Client Name", "ClientName"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Order Ticket", "TicketNumber"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Subtotal", "Subtotal"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Promo Code", "PromoCode"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Discount", "DiscountApplied"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Loyalty Points Redeemed", "LoyaltyPointsRedeemed"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Invoice Total", "InvoiceTotal"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Amount Paid", "AmountPaid"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Change Due", "ChangeDue"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Balance Remaining", "BalanceRemaining"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Payment Method", "PaymentMethod"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Payment Status", "PaymentStatus"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Due Date", "DueDate"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Invoice Date", "CreatedAt"));
            }
            else if (isOrder)
            {
                fieldsToShow.Add(new KeyValuePair<string, string>("Order Ticket", "TicketNumber"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Client Name", "ClientName"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Product Category", "ProductCategory"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Material", "MaterialName"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Dimensions (W × H)", "Dimensions"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Quantity", "Quantity"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Subtotal", "Subtotal"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Discount", "DiscountAmount"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Total Amount", "TotalAmount"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Payment Status", "PaymentStatus"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Order Status", "Status"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Due Date", "DueDate"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Artwork Notes", "ArtworkNotes"));
                fieldsToShow.Add(new KeyValuePair<string, string>("Created Date", "CreatedAt"));
            }
            else
            {
                foreach (DataColumn column in row.Table.Columns)
                    fieldsToShow.Add(new KeyValuePair<string, string>(column.ColumnName.Replace('_', ' '), column.ColumnName));
            }

            using (var dialog = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, ClientSize = new Size(800, 640), Font = Font, BackColor = Canvas, AutoScaleMode = AutoScaleMode.Font })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Canvas, Padding = new Padding(18), Margin = Padding.Empty };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
                layout.Controls.Add(SectionHeading(title, "Complete record details and history", 16F, Blue), 0, 0);
                var card = new RoundedPanel { Dock = DockStyle.Fill, Radius = 12, BackColor = Canvas, BorderColor = Border, Padding = new Padding(24), Margin = Padding.Empty, AutoScroll = false };
                var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = (fieldsToShow.Count + 1) / 2, BackColor = Canvas, Margin = Padding.Empty, Padding = Padding.Empty };
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                for (var rowIndex = 0; rowIndex < fields.RowCount; rowIndex++)
                    fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / Math.Max(1, fields.RowCount)));
                for (var index = 0; index < fieldsToShow.Count; index++)
                {
                    var item = fieldsToShow[index];
                    string value;
                    if (item.Value == "Dimensions")
                    {
                        value = DecimalValue(row, "WidthInches").ToString("0.##", CultureInfo.CurrentCulture) + " × " + DecimalValue(row, "HeightInches").ToString("0.##", CultureInfo.CurrentCulture) + " in";
                    }
                    else if (!row.Table.Columns.Contains(item.Value) || row.IsNull(item.Value)) value = "N/A";
                    else
                    {
                        var dataColumn = row.Table.Columns[item.Value];
                        value = Convert.ToString(row[item.Value], CultureInfo.CurrentCulture);
                        if (dataColumn.DataType == typeof(decimal)) value = Php(Convert.ToDecimal(row[item.Value]));
                        else if (dataColumn.DataType == typeof(DateTime)) value = Convert.ToDateTime(row[item.Value]).ToString("dd MMM yyyy, hh:mm tt", CultureInfo.CurrentCulture);
                        else if (dataColumn.DataType == typeof(int) && item.Key == "Loyalty Points") value = Convert.ToInt32(row[item.Value]).ToString("N0", CultureInfo.CurrentCulture);
                    }
                    if (string.IsNullOrWhiteSpace(value)) value = "N/A";
                    var field = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4, 2, 8, 4), BackColor = Color.Transparent };
                    field.Controls.Add(new Label { Text = item.Key.ToUpperInvariant(), Location = Point.Empty, Size = new Size(320, 18), ForeColor = ColorTranslator.FromHtml("#64748B"), Font = new Font("Segoe UI", 8F, FontStyle.Bold), BackColor = Color.Transparent, AutoSize = false, AutoEllipsis = true });
                    field.Controls.Add(new Label { Text = value, Location = new Point(0, 20), Size = new Size(320, 24), ForeColor = ColorTranslator.FromHtml("#0F172A"), Font = new Font("Segoe UI", 10F, FontStyle.Bold), BackColor = Color.Transparent, AutoSize = false, AutoEllipsis = true });
                    fields.Controls.Add(field, index % 2, index / 2);
                }
                card.Controls.Add(fields);
                layout.Controls.Add(card, 0, 1);
                var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Canvas, Padding = new Padding(0, 6, 0, 0), Margin = Padding.Empty };
                var close = ActionButton("Close", false);
                close.Size = new Size(104, 36);
                close.DialogResult = DialogResult.Cancel;
                actions.Controls.Add(close);
                if (!string.IsNullOrWhiteSpace(actionText) && action != null)
                {
                    var primary = ActionButton(actionText, true);
                    primary.Size = new Size(148, 38);
                    primary.Click += delegate { dialog.DialogResult = DialogResult.OK; dialog.Close(); action(); };
                    actions.Controls.Add(primary);
                }
                layout.Controls.Add(actions, 0, 2);
                dialog.Controls.Add(layout);
                dialog.CancelButton = close;
                dialog.ShowDialog(this);
            }
        }

        private void ClientSelectionChanged(object sender, EventArgs e)
        {
            var row = SelectedDataRow();
            if (row == null || loadingSelection) return;
            selectedId = IntValue(row, "ClientId");
            SetText(clientFirst, row, "FirstName"); SetText(clientMiddle, row, "MiddleName"); SetText(clientLast, row, "LastName"); SetText(clientCompany, row, "CompanyName"); SetText(clientPhone, row, "ContactNumber"); SetText(clientEmail, row, "EmailAddress"); SetText(clientAddress, row, "Address"); SetNumber(clientPoints, row, "LoyaltyPoints");
            UpdateClientProfile(row);
            SetClientActionsEnabled(true);
            if (clientOrderButton != null) clientOrderButton.Enabled = Convert.ToBoolean(row["IsActive"]);
        }

        private void EnquirySelectionChanged(object sender, EventArgs e)
        {
            var row = SelectedDataRow();
            if (row == null || loadingSelection) { UpdateEnquiryArchiveButton(); return; }
            SelectEnquiry(row);
        }

        private void OrderSelectionChanged(object sender, EventArgs e)
        {
            var row = SelectedDataRow(); if (row == null || loadingSelection) return; selectedId = IntValue(row, "PrintOrderId"); SelectValue(orderClient, IntValue(row, "ClientId")); SelectValue(orderMaterial, IntValue(row, "MaterialId")); SelectServiceCategory(TextValue(row, "ProductCategory")); SelectText(orderStatus, TextValue(row, "Status")); SetNumber(orderWidth, row, "WidthInches"); SetNumber(orderHeight, row, "HeightInches"); SetNumber(orderQuantity, row, "Quantity"); SetText(orderArtwork, row, "ArtworkNotes"); SetNumber(orderDiscount, row, "DiscountAmount"); UpdateOrderPrice(); UpdateMaterialAvailability();
        }

        private void PaymentSelectionChanged(object sender, EventArgs e)
        {
            var row = SelectedDataRow(); if (row == null || loadingSelection) return;
            if (IsInvoiceArchived(row))
            {
                selectedId = 0;
                if (paymentOrder != null) { paymentOrder.SelectedIndex = -1; paymentOrder.Enabled = false; }
                if (paymentAmount != null) paymentAmount.Clear();
                if (paymentInvoiceStatus != null) { paymentInvoiceStatus.Text = "Archived"; paymentInvoiceStatus.SetColors(ColorTranslator.FromHtml("#F1F5F9"), ColorTranslator.FromHtml("#64748B")); }
                UpdatePaymentSummary();
                return;
            }
            selectedId = IntValue(row, "PaymentId");
            if (paymentOrder != null) paymentOrder.Enabled = false;
            SelectValue(paymentOrder, IntValue(row, "PrintOrderId")); if (paymentPromo != null) paymentPromo.Clear(); if (paymentAmount != null) paymentAmount.Clear();
            SetNumber(paymentLoyalty, row, "LoyaltyPointsRedeemed"); var storedMethod = TextValue(row, "PaymentMethod"); SelectText(paymentMethod, storedMethod == "Bank" || storedMethod == "BankTransfer" ? "Bank transfer" : storedMethod); UpdatePaymentMethodButtons();
            if (paymentInvoiceCode != null) paymentInvoiceCode.Text = TextValue(row, "ReceiptNumber");
            if (paymentInvoiceTicket != null) paymentInvoiceTicket.Text = TextValue(row, "ClientName") + " · " + TextValue(row, "TicketNumber");
            if (paymentInvoiceStatus != null)
            {
                var sourceStatus = TextValue(row, "PaymentStatus");
                var status = sourceStatus == "Partial" ? "Pending" : sourceStatus;
                if (status == "Overdue") status = "Unpaid";
                paymentInvoiceStatus.Text = status;
                paymentInvoiceStatus.SetColors(status == "Paid" ? ColorTranslator.FromHtml("#DCFCE7") : status == "Pending" ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#FEE2E2"), status == "Paid" ? ColorTranslator.FromHtml("#15803D") : status == "Pending" ? ColorTranslator.FromHtml("#B45309") : ColorTranslator.FromHtml("#B91C1C"));
            }
            UpdatePaymentSummary();
            if (paymentAmount != null) paymentAmount.Text = Math.Max(0m, Money(paymentBalance.Text.Replace("PHP ", string.Empty))).ToString("0.00", CultureInfo.CurrentCulture);
        }

        private DataRow SelectedDataRow()
        {
            return grid == null || grid.SelectedRows.Count == 0 || !(grid.SelectedRows[0].DataBoundItem is DataRowView) ? null : ((DataRowView)grid.SelectedRows[0].DataBoundItem).Row;
        }

        private bool AddClient()
        {
            repository.AddClient(clientFirst.Text, clientMiddle.Text, clientLast.Text, clientCompany.Text, clientPhone.Text, clientEmail.Text, clientAddress.Text, (int)clientPoints.Value);
            if (clientSearchBox != null) clientSearchBox.Clear();
            if (clientDirectoryFilter != null) clientDirectoryFilter.SelectedIndex = 0;
            RefreshClients();
            return true;
        }
        private bool UpdateClient()
        {
            if (selectedId == 0) { WarnSelectRow(); return false; }
            repository.UpdateClient(selectedId, clientFirst.Text, clientMiddle.Text, clientLast.Text, clientCompany.Text, clientPhone.Text, clientEmail.Text, clientAddress.Text, (int)clientPoints.Value);
            RefreshClients();
            return true;
        }
        private bool ValidateClientInput(IWin32Window owner)
        {
            var requiredInputs = new Control[] { clientFirst, clientLast, clientCompany, clientPhone, clientEmail, clientAddress, clientPoints };
            foreach (Control input in requiredInputs) input.BackColor = Color.White;
            foreach (Control input in requiredInputs)
            {
                var textBox = input as TextBox;
                var numberInput = input as NumericUpDown;
                var value = textBox != null ? textBox.Text : numberInput == null ? string.Empty : numberInput.Text;
                if (string.IsNullOrWhiteSpace(value))
                {
                    input.BackColor = Color.FromArgb(254, 226, 226);
                    input.Focus();
                    MessageBox.Show(owner, "Please fill in all required fields before saving.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            var email = clientEmail.Text.Trim();
            if (!Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            {
                clientEmail.BackColor = Color.FromArgb(254, 226, 226);
                clientEmail.Focus();
                MessageBox.Show(owner, "Please enter a valid email address.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            var phone = clientPhone.Text.Trim();
            if (!Regex.IsMatch(phone, @"^\+?\d{7,15}$"))
            {
                clientPhone.BackColor = Color.FromArgb(254, 226, 226);
                clientPhone.Focus();
                MessageBox.Show(owner, "Please enter a contact number containing 7 to 15 digits.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            int points;
            if (!int.TryParse(clientPoints.Text, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out points) || points < 0)
            {
                clientPoints.BackColor = Color.FromArgb(254, 226, 226);
                clientPoints.Focus();
                MessageBox.Show(owner, "Please enter a valid non-negative whole number of loyalty points.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private bool IsDuplicateClient(int ignoredId)
        {
            var fullName = clientFirst.Text.Trim() + " " + clientLast.Text.Trim();
            var email = clientEmail.Text.Trim();
            var phone = clientPhone.Text.Trim();
            foreach (DataRow row in repository.GetClients(string.Empty, true).Rows)
            {
                if (IntValue(row, "ClientId") == ignoredId) continue;
                var existingName = TextValue(row, "FirstName").Trim() + " " + TextValue(row, "LastName").Trim();
                if (string.Equals(existingName, fullName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(TextValue(row, "EmailAddress").Trim(), email, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(TextValue(row, "ContactNumber").Trim(), phone, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private void DeleteClient() { ToggleSelectedClientArchive(); }
        private void RefreshClients()
        {
            selectedId = 0;
            RefreshSelectors();
            LoadClientDirectory();
        }
        private void AddEnquiry() { if (SaveInquiry(false)) RefreshEnquiries(); }
        private void UpdateEnquiry() { if (selectedId == 0) { WarnSelectRow(); return; } if (SaveInquiry(true)) RefreshEnquiries(); }
        private bool ArchiveSelectedEnquiry(IWin32Window owner)
        {
            var row = selectedEnquiry;
            if (row == null || selectedId == 0) { WarnSelectRow(); return false; }
            var archived = Convert.ToBoolean(row["IsArchived"]);
            var action = archived ? "restore" : "archive";
            if (MessageBox.Show(owner, "Are you sure you want to " + action + " inquiry " + TextValue(row, "EnquiryCode") + "? The record and its history will be preserved.", "Confirm " + action, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            repository.ArchiveEnquiry(selectedId, !archived);
            selectedId = 0;
            selectedEnquiry = null;
            LoadEnquiries();
            MessageBox.Show(owner, "The inquiry was " + (archived ? "restored" : "archived") + " successfully.", "Inquiry updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }
        private void RefreshEnquiries() { selectedId = 0; selectedEnquiry = null; LoadEnquiries(); }
        private void AddOrder() { SaveOrder(false); }
        private void UpdateOrder() { if (selectedId == 0) { WarnSelectRow(); return; } SaveOrder(true); }
        private void DeleteOrder() { MessageBox.Show(this, "Print orders are retained for audit history. Update the order status instead of deleting it.", "Order history protected", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        private void RefreshOrders() { RefreshOrderQueue(); RefreshSelectors(); }
        private void AddPayment() { SavePayment(selectedId > 0); }
        private void UpdatePayment() { if (selectedId == 0) { WarnSelectRow(); return; } SavePayment(true); }
        private void DeletePayment() { if (selectedId == 0) { WarnSelectRow(); return; } var row = SelectedDataRow(); if (row == null) return; var orderId = IntValue(row, "PrintOrderId"); if (ConfirmDelete()) { repository.DeletePayment(selectedId, orderId, username); RefreshPayments(); } }
        private void RefreshPayments() { LoadInvoiceRegister(new[] { "All invoices", "Unpaid", "Pending", "Paid", "Archived" }); ClearPaymentEditor(); }
        private void AddFeedback() { repository.AddFeedback(ComboInt(feedbackClient), ComboText(feedbackTicket), ComboText(feedbackType), feedbackSubject.Text, feedbackMessage.Text, ComboText(feedbackStatus)); RefreshFeedback(); }
        private void UpdateFeedback() { if (selectedId == 0) { WarnSelectRow(); return; } repository.UpdateFeedback(selectedId, ComboInt(feedbackClient), ComboText(feedbackTicket), ComboText(feedbackType), feedbackSubject.Text, feedbackMessage.Text, ComboText(feedbackStatus)); RefreshFeedback(); }
        private void DeleteFeedback() { if (selectedId == 0) { WarnSelectRow(); return; } if (ConfirmDelete()) { repository.DeleteFeedback(selectedId); RefreshFeedback(); } }
        private void RefreshFeedback() { LoadFeedbackInbox(); }

        private void SavePayment(bool update)
        {
            if (selectedId <= 0) { MessageBox.Show(this, "Select an invoice from the register before recording a payment.", "Invoice required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var orderId = ComboInt(paymentOrder);
            if (orderId == 0) { MessageBox.Show(this, "The selected invoice has no associated print order.", "Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            var order = repository.GetOrderById(orderId);
            if (order.Rows.Count == 0) return;
            var promoCode = paymentPromo == null ? string.Empty : paymentPromo.Text.Trim();
            if (!string.IsNullOrWhiteSpace(promoCode) && FindPaymentPromo() == null)
            {
                MessageBox.Show(this, "Enter a valid active promo code or clear the promo field.", "Invalid promo code", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                paymentPromo.Focus();
                return;
            }
            var availablePoints = IntValue(order.Rows[0], "LoyaltyPoints");
            if (paymentLoyalty == null || paymentLoyalty.Value < 0 || paymentLoyalty.Value > availablePoints)
            {
                MessageBox.Show(this, "Redeemed loyalty points must be valid and cannot exceed the client's available points.", "Invalid loyalty points", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (paymentLoyalty != null) paymentLoyalty.Focus();
                return;
            }
            decimal paid;
            if (!decimal.TryParse(paymentAmount.Text, NumberStyles.Currency, CultureInfo.CurrentCulture, out paid) || paid <= 0)
            {
                MessageBox.Show(this, "Enter a valid amount greater than zero.", "Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                paymentAmount.Focus();
                return;
            }
            var summary = CalculatePayment();
            decimal alreadyPaid = 0m;
            decimal currentInvoicePaid = 0m;
            decimal currentInvoiceDiscount = 0m;
            int? currentInvoicePromoId = null;
            var currentInvoicePoints = 0;
            foreach (DataRow payment in repository.GetAllPayments().Rows)
            {
                if (IntValue(payment, "PrintOrderId") != orderId) continue;
                if (update && IntValue(payment, "PaymentId") == selectedId)
                {
                    currentInvoicePaid = DecimalValue(payment, "AmountPaid");
                    currentInvoiceDiscount = DecimalValue(payment, "DiscountApplied");
                    currentInvoicePromoId = NullableIntValue(payment, "PromoId");
                    currentInvoicePoints = IntValue(payment, "LoyaltyPointsRedeemed");
                }
                else alreadyPaid += DecimalValue(payment, "AmountPaid");
            }
            var remaining = Math.Max(0, summary.Net - alreadyPaid - currentInvoicePaid);
            if (paid > remaining)
            {
                MessageBox.Show(this, "The amount received exceeds the remaining invoice balance of " + Php(remaining) + ".", "Payment exceeds balance", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                paymentAmount.Focus();
                return;
            }
            if (MessageBox.Show(this, "Record this payment of " + Php(paid) + " for order " + TextValue(order.Rows[0], "TicketNumber") + "?", "Confirm payment", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var overpayment = Math.Max(0, paid - remaining);
            var balance = Math.Max(0, remaining - paid);
            var row = order.Rows[0];
            var promo = FindPaymentPromo();
            int? promoId = update ? currentInvoicePromoId : promo == null ? (int?)null : IntValue(promo, "PromoId");
            var method = ComboText(paymentMethod) == "Bank" ? "Bank transfer" : ComboText(paymentMethod);
            repository.RecordInvoicePayment(selectedId, orderId, paid, method, username);
            RefreshPayments();
            MessageBox.Show(this, "The payment was recorded successfully.", "Payment recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool ConvertSelectedEnquiry(IWin32Window owner)
        {
            if (selectedId == 0 || selectedEnquiry == null) { WarnSelectRow(); return false; }
            if (!ValidateInquiryInput(owner)) return false;
            var material = ComboInt(enquiryMaterial);
            if (MessageBox.Show(owner, "Convert inquiry " + TextValue(selectedEnquiry, "EnquiryCode") + " into a print order?", "Confirm conversion", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            var ticket = repository.ConvertEnquiryToOrder(selectedId, material, staffName);
            selectedId = 0;
            selectedEnquiry = null;
            LoadEnquiries();
            RefreshOrders();
            MessageBox.Show(owner, "Inquiry converted to print order " + ticket + ".", "Converted", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private void SendFeedbackNotification()
        {
            if (selectedId == 0) { WarnSelectRow(); return; }
            var row = SelectedDataRow();
            if (row == null) { WarnSelectRow(); return; }
            var orderId = IntValue(row, "PrintOrderId");
            var clientId = IntValue(row, "ClientId");
            var client = repository.GetAllClients().AsEnumerable().FirstOrDefault(candidate => IntValue(candidate, "ClientId") == clientId);
            var email = client == null ? string.Empty : TextValue(client, "EmailAddress");
            if (orderId <= 0 || string.IsNullOrWhiteSpace(email)) { MessageBox.Show(this, "This case needs a linked print order and customer email address before an email can be sent.", "Email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (MessageBox.Show(this, "Send a feedback update to " + email + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                var message = "Update on '" + TextValue(row, "Subject") + "': " + TextValue(row, "ResolutionStatus") + ".";
                var result = new EmailNotificationService(repository).SendCustomerEmail(orderId, email, "Update on your PrintCraft feedback case", message, username, currentStaffUserId, true);
                MessageBox.Show(this, result.Delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo).", result.Delivered ? "Email sent" : "Email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "The feedback email could not be processed. " + ex.Message, "Email error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowNotificationDialog()
        {
            using (var dialog = new Form { Text = "Send Customer Email", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false, ClientSize = new Size(420, 270), Font = Font })
            {
                var clients = repository.GetAllClients();
                var client = new ComboBox { Left = 22, Top = 45, Width = 370, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = clients, DisplayMember = "DisplayName", ValueMember = "ClientId" };
                var subject = new TextBox { Left = 22, Top = 100, Width = 370, Height = 30, Text = "An update from PrintCraft" };
                var message = new TextBox { Left = 22, Top = 142, Width = 370, Height = 55, Multiline = true, Text = "Thank you for choosing PrintCraft. Please contact our front desk if you need help with your order." };
                SetPlaceholder(message, "Enter an email message for the customer...");
                var label = new Label { Text = "Customer", Left = 22, Top = 20, AutoSize = true };
                var subjectLabel = new Label { Text = "Email subject", Left = 22, Top = 82, AutoSize = true };
                var messageLabel = new Label { Text = "Email message", Left = 22, Top = 124, AutoSize = true };
                var send = ActionButton("Send Email", true); send.Left = 252; send.Top = 218; send.Width = 140; send.Click += delegate
                {
                    if (client.SelectedValue == null || string.IsNullOrWhiteSpace(subject.Text) || string.IsNullOrWhiteSpace(message.Text))
                    {
                        MessageBox.Show(this, "Select a customer and enter an email subject and message.", "Email details required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    var clientId = Convert.ToInt32(client.SelectedValue);
                    var clientEmail = clients.AsEnumerable().Where(candidate => IntValue(candidate, "ClientId") == clientId).Select(candidate => TextValue(candidate, "EmailAddress")).FirstOrDefault();
                    var order = repository.GetAllOrders().AsEnumerable().FirstOrDefault(candidate => IntValue(candidate, "ClientId") == clientId && !IsOrderArchived(candidate));
                    if (string.IsNullOrWhiteSpace(clientEmail) || order == null)
                    {
                        MessageBox.Show(this, "The selected customer needs a valid email address and a linked print order before email can be sent.", "Email unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (MessageBox.Show(this, "Send this email to " + clientEmail + "?", "Confirm customer email", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        var result = new EmailNotificationService(repository).SendCustomerEmail(IntValue(order, "PrintOrderId"), clientEmail, subject.Text, message.Text, username, currentStaffUserId, true);
                        MessageBox.Show(dialog, result.Delivered ? "The customer email was sent successfully." : "SMTP delivery is unavailable. The email was recorded as Logged (Offline/Demo).", result.Delivered ? "Email sent" : "Email logged", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, "The customer email could not be processed. " + ex.Message, "Email error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                dialog.Controls.Add(label); dialog.Controls.Add(client); dialog.Controls.Add(subjectLabel); dialog.Controls.Add(subject); dialog.Controls.Add(messageLabel); dialog.Controls.Add(message); dialog.Controls.Add(send);
                dialog.ShowDialog(this);
            }
        }

        private void UpdateMaterialAvailability()
        {
            if (orderStock == null) return;
            var row = orderMaterial == null ? null : orderMaterial.SelectedItem as DataRowView;
            if (row == null)
            {
                orderStock.Text = "Select material";
                orderStock.ForeColor = ColorTranslator.FromHtml("#1D4ED8");
                orderStock.BackColor = ColorTranslator.FromHtml("#EFF6FF");
                return;
            }
            var stock = DecimalValue(row.Row, "QuantityOnHand");
            var reorder = DecimalValue(row.Row, "ReorderLevel");
            orderStock.Text = (stock <= reorder ? "Low stock · " : "In Stock · ") + stock.ToString("N0") + " " + TextValue(row.Row, "UnitOfMeasure");
            orderStock.ForeColor = stock <= reorder ? ColorTranslator.FromHtml("#B91C1C") : ColorTranslator.FromHtml("#15803D");
            orderStock.BackColor = stock <= reorder ? ColorTranslator.FromHtml("#FEF2F2") : ColorTranslator.FromHtml("#DCFCE7");
        }

        private void UpdateOrderPrice()
        {
            if (orderSubtotal == null || orderTotal == null) return;
            var amounts = CalculateOrderAmounts();
            orderSubtotal.Text = Php(amounts.Subtotal);
            orderTotal.Text = Php(amounts.Total);
        }

        private OrderAmounts CalculateOrderAmounts()
        {
            var material = orderMaterial == null ? null : orderMaterial.SelectedItem as DataRowView;
            var service = orderService == null ? null : orderService.SelectedItem as DataRowView;
            var unitPrice = service == null ? (material == null ? 0m : DecimalValue(material.Row, "UnitCost")) : DecimalValue(service.Row, "SellingPrice");
            var unit = service == null ? TextValue(material == null ? null : material.Row, "UnitOfMeasure") : TextValue(service.Row, "UnitOfMeasure");
            var quantity = orderQuantity == null ? 1m : orderQuantity.Value;
            var area = (orderWidth == null ? 0m : orderWidth.Value) * (orderHeight == null ? 0m : orderHeight.Value) / 144m;
            var subtotal = string.Equals(unit, "Piece", StringComparison.OrdinalIgnoreCase) || string.Equals(unit, "Each", StringComparison.OrdinalIgnoreCase) ? unitPrice * quantity : unitPrice * area * quantity;
            var discount = orderDiscount == null ? 0m : Math.Min(orderDiscount.Value, subtotal);
            return new OrderAmounts(Math.Round(subtotal, 2), Math.Round(Math.Max(0, subtotal - discount), 2));
        }

        private ComboBox PaymentComboField(DataTable data, string displayMember, string valueMember, string label)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = data, DisplayMember = displayMember, ValueMember = valueMember, IntegralHeight = false, Font = new Font("Segoe UI", 8.5F), Margin = new Padding(0, 0, 0, 2) };
            return combo;
        }

        private Control PaymentField(string label, Control input)
        {
            var host = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            host.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 15, ForeColor = Muted, Font = new Font("Segoe UI", 7F, FontStyle.Bold) });
            host.Controls.Add(input);
            input.Dock = DockStyle.Fill;
            return host;
        }

        private Control PaymentMetric(string title, string detail, int index)
        {
            var card = new RoundedPanel { Dock = DockStyle.Fill, Height = 116, Radius = 12, BackColor = Color.White, BorderColor = Border, Margin = new Padding(0, 0, 12, 0), Padding = new Padding(18, 14, 18, 14) };
            card.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(18, 14), ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI", 8F), BackColor = Color.Transparent, UseMnemonic = false });
            AddKpiBadge(card, index == 3 ? "Overdue" : index == 2 ? "Pending" : "Complete");
            paymentMetricValues[index] = new Label { Text = "PHP 0.00", AutoSize = true, Location = new Point(18, 40), ForeColor = index == 3 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 16F, FontStyle.Bold), BackColor = Color.Transparent, UseMnemonic = false };
            card.Controls.Add(paymentMetricValues[index]);
            card.Controls.Add(new Label { Text = detail, AutoSize = true, Location = new Point(18, 82), ForeColor = index == 3 ? Color.FromArgb(185, 28, 28) : Muted, Font = new Font("Segoe UI", 7F), BackColor = Color.Transparent, UseMnemonic = false });
            return card;
        }

        private void SelectInvoiceStatusTab(string tabName)
        {
            if (invoiceStatusTabs == null || invoiceStatusTabs.IsDisposed) return;
            invoiceStatusTabs.Tag = tabName;
            foreach (Control control in invoiceStatusTabs.Controls)
            {
                var tab = control as Button;
                if (tab == null || tab.IsDisposed) continue;
                tab.ForeColor = string.Equals(Convert.ToString(tab.Tag), tabName, StringComparison.Ordinal) ? Blue : Muted;
            }
            invoiceStatusTabs.Invalidate();
            LoadInvoiceRegister(new[] { "All invoices", "Unpaid", "Pending", "Paid", "Unpaid / Partial", "Paid Today", "Archived" });
        }

        private void ApplyInvoiceTab(Button tab, FlowLayoutPanel tabs)
        {
            tabs.Tag = Convert.ToString(tab.Tag);
            foreach (Button item in tabs.Controls)
            {
                item.ForeColor = Equals(item.Tag, tabs.Tag) ? Blue : Muted;
            }
            tabs.Invalidate();
            LoadInvoiceRegister(new[] { "All invoices", "Unpaid", "Pending", "Paid", "Archived" });
        }

        private void LoadInvoiceRegister(string[] labels)
        {
            if (grid == null) return;
            var data = string.IsNullOrWhiteSpace(searchBox == null ? string.Empty : searchBox.Text) ? repository.GetAllPayments() : repository.SearchPayments(searchBox.Text);
            if (!data.Columns.Contains("DueDate")) data.Columns.Add("DueDate", typeof(DateTime));
            if (!data.Columns.Contains("IsArchived"))
            {
                data.Columns.Add("IsArchived", typeof(bool));
                foreach (DataRow payment in data.Rows) payment["IsArchived"] = false;
            }
            if (!data.Columns.Contains("BillingNotes")) data.Columns.Add("BillingNotes", typeof(string));
            var orders = repository.GetAllOrders();
            foreach (DataRow payment in data.Rows)
            {
                foreach (DataRow order in orders.Rows)
                    if (IntValue(order, "PrintOrderId") == IntValue(payment, "PrintOrderId")) { payment["DueDate"] = order.IsNull("DueDate") ? (object)DBNull.Value : order["DueDate"]; break; }
            }
            var statusFilter = filterBox != null && filterBox.SelectedIndex > 0 ? Convert.ToString(filterBox.SelectedItem) : "All statuses";
            var activeTab = "All invoices";
            if (grid.Parent != null && grid.Parent.Parent != null) foreach (Control control in grid.Parent.Parent.Controls)
            {
                if (control is FlowLayoutPanel && control.Tag != null) activeTab = Convert.ToString(control.Tag);
            }
            var view = new DataView(data);
            var filters = new System.Collections.Generic.List<string>();
            var archivedCount = 0;
            foreach (DataRow row in data.Rows) if (IsInvoiceArchived(row)) archivedCount++;
            if (grid.Parent != null && grid.Parent.Parent != null)
                foreach (Control control in grid.Parent.Parent.Controls)
                {
                    var tabs = control as FlowLayoutPanel;
                    if (tabs == null || tabs.Tag == null) continue;
                    foreach (Control tabControl in tabs.Controls)
                    {
                        var tabButton = tabControl as Button;
                        if (tabButton != null && Convert.ToString(tabButton.Tag) == "Archived") tabButton.Text = "Archived (" + archivedCount.ToString("N0") + ")";
                    }
                }
            if (activeTab == "Archived" || statusFilter == "Archived") filters.Add("IsArchived = true");
            else
            {
                filters.Add("IsArchived = false");
                if (statusFilter == "Unpaid / Partial" || activeTab == "Unpaid / Partial") filters.Add("(PaymentStatus = 'Unpaid' OR PaymentStatus = 'Partial' OR PaymentStatus = 'Pending')");
                if (statusFilter == "Paid") filters.Add("PaymentStatus = 'Paid'");
                else if (statusFilter == "Pending") filters.Add("(PaymentStatus = 'Partial' OR PaymentStatus = 'Pending')");
                else if (statusFilter == "Unpaid") filters.Add("PaymentStatus = 'Unpaid'");
                if (activeTab == "Paid") filters.Add("PaymentStatus = 'Paid'");
                else if (activeTab == "Pending") filters.Add("(PaymentStatus = 'Partial' OR PaymentStatus = 'Pending')");
                else if (activeTab == "Unpaid") filters.Add("PaymentStatus = 'Unpaid'");
                else if (activeTab == "Paid Today") filters.Add("PaymentStatus = 'Paid' AND CreatedAt >= #" + DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "# AND CreatedAt < #" + DateTime.Today.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "#");
            }
            view.RowFilter = filters.Count == 0 ? string.Empty : string.Join(" AND ", filters.ToArray());
            loadingSelection = true; grid.DataSource = view.ToTable(); loadingSelection = false;
            ConfigurePaymentGrid();
        }

        private void ConfigurePaymentGrid()
        {
            if (grid == null) return;
            var visibleColumns = new[] { "ReceiptNumber", "InvoiceTotal", "BalanceRemaining", "PaymentStatus", "DueDate", "PaymentDetails" };
            var fillWeights = new[] { 23F, 14F, 14F, 14F, 16F, 19F };
            grid.AutoGenerateColumns = false;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.RowTemplate.Height = 50;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FAFC");
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
            foreach (DataGridViewRow row in grid.Rows) row.Height = 50;
            foreach (DataGridViewColumn column in grid.Columns) column.Visible = Array.IndexOf(visibleColumns, column.Name) >= 0;
            for (var i = 0; i < visibleColumns.Length; i++)
            {
                var column = grid.Columns[visibleColumns[i]];
                if (column == null) continue;
                column.Visible = true;
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.FillWeight = fillWeights[i];
                column.DisplayIndex = i;
            }
            if (grid.Columns["ReceiptNumber"] != null) grid.Columns["ReceiptNumber"].HeaderText = "INVOICE / CLIENT";
            if (grid.Columns["InvoiceTotal"] != null) { grid.Columns["InvoiceTotal"].HeaderText = "TOTAL"; grid.Columns["InvoiceTotal"].DefaultCellStyle.Format = "'PHP' #,##0.00"; grid.Columns["InvoiceTotal"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; }
            if (grid.Columns["BalanceRemaining"] != null) { grid.Columns["BalanceRemaining"].HeaderText = "BALANCE"; grid.Columns["BalanceRemaining"].DefaultCellStyle.Format = "'PHP' #,##0.00"; grid.Columns["BalanceRemaining"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; }
            if (grid.Columns["PaymentStatus"] != null) grid.Columns["PaymentStatus"].HeaderText = "STATUS";
            if (grid.Columns["DueDate"] != null) { grid.Columns["DueDate"].HeaderText = "DUE"; grid.Columns["DueDate"].DefaultCellStyle.Format = "dd MMM yyyy"; }
            AddDetailsActionColumn(grid, "PaymentDetails", "View details →", "Invoice details");
            if (grid.Columns["PaymentDetails"] != null)
            {
                grid.Columns["PaymentDetails"].HeaderText = "ACTION";
                grid.Columns["PaymentDetails"].Visible = true;
                grid.Columns["PaymentDetails"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                grid.Columns["PaymentDetails"].FillWeight = 19F;
                grid.Columns["PaymentDetails"].DisplayIndex = 5;
            }
        }

        private void PaymentGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (grid == null || e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "PaymentDetails") return;
            var view = grid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (view == null) return;
            var row = view.Row;
            selectedId = IntValue(row, "PaymentId");
            if (IsInvoiceArchived(row))
            {
                if (MessageBox.Show(this, "Restore this invoice to the active register?", "Restore invoice", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                repository.UpdateInvoice(selectedId, row.IsNull("DueDate") ? DateTime.Today : Convert.ToDateTime(row["DueDate"]), DecimalValue(row, "DiscountApplied"), TextValue(row, "PaymentStatus") == "Pending" ? "Pending" : "Unpaid", TextValue(row, "BillingNotes"), false, username);
                RefreshPayments();
                return;
            }
            OpenInvoiceEditor(row);
        }

        private void PaymentGridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (grid == null || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var rowView = grid.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (rowView == null) return;
            var row = rowView.Row;
            var column = grid.Columns[e.ColumnIndex].Name;
            if (column == "ReceiptNumber")
            {
                e.PaintBackground(e.CellBounds, true);
                var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 7, e.CellBounds.Width - 14, 18);
                using (var bold = new Font("Segoe UI", 8.5F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, TextValue(row, "ReceiptNumber"), bold, bounds, ColorTranslator.FromHtml("#0F172A"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                bounds.Y += 19;
                using (var regular = new Font("Segoe UI", 7.5F)) TextRenderer.DrawText(e.Graphics, TextValue(row, "ClientName"), regular, bounds, ColorTranslator.FromHtml("#64748B"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (column == "PaymentStatus")
            {
                e.PaintBackground(e.CellBounds, true);
                if (IsInvoiceArchived(row))
                {
                    var archivedPill = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 24) / 2, 76, 24);
                    using (var path = RoundedPath(archivedPill, 12)) using (var brush = new SolidBrush(ColorTranslator.FromHtml("#F1F5F9"))) e.Graphics.FillPath(brush, path);
                    using (var font = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, "Archived", font, archivedPill, ColorTranslator.FromHtml("#64748B"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    e.Handled = true;
                    return;
                }
                var sourceStatus = TextValue(row, "PaymentStatus");
                var status = sourceStatus == "Partial" ? "Pending" : sourceStatus;
                if (status == "Unpaid" && row.Table.Columns.Contains("DueDate") && !row.IsNull("DueDate") && Convert.ToDateTime(row["DueDate"]).Date < DateTime.Today) status = "Overdue";
                var paid = status == "Paid";
                var pending = status == "Pending";
                var fill = paid ? ColorTranslator.FromHtml("#DCFCE7") : pending ? ColorTranslator.FromHtml("#FEF3C7") : ColorTranslator.FromHtml("#FEE2E2");
                var fore = paid ? ColorTranslator.FromHtml("#15803D") : pending ? ColorTranslator.FromHtml("#B45309") : ColorTranslator.FromHtml("#B91C1C");
                int pillY = e.CellBounds.Y + (e.CellBounds.Height - 24) / 2;
                var pill = new Rectangle(e.CellBounds.X + 6, pillY, 76, 24);
                using (var path = RoundedPath(pill, 12)) using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                using (var font = new Font("Segoe UI", 8F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, status, font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
            }
            else if (column == "PaymentDetails")
            {
                e.PaintBackground(e.CellBounds, true);
                var archived = IsInvoiceArchived(row);
                using (var font = new Font("Segoe UI", 9F, FontStyle.Bold)) TextRenderer.DrawText(e.Graphics, archived ? "Restore →" : "View details →", font, e.CellBounds, archived ? ColorTranslator.FromHtml("#15803D") : Blue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        }

        private void UpdateInvoiceMetrics(DataTable payments, DataTable orders)
        {
            if (paymentMetricValues == null) return;
            decimal today = 0m, month = 0m, outstanding = 0m;
            var todayCount = 0;
            foreach (DataRow row in payments.Rows)
            {
                if (IsInvoiceArchived(row)) continue;
                var paid = DecimalValue(row, "AmountPaid"); var balance = DecimalValue(row, "BalanceRemaining"); var date = row.IsNull("CreatedAt") ? DateTime.MinValue : Convert.ToDateTime(row["CreatedAt"]);
                outstanding += Math.Max(0, balance);
                if (date.Date == DateTime.Today) { today += paid; todayCount++; }
                if (date.Year == DateTime.Today.Year && date.Month == DateTime.Today.Month) month += paid;
            }
            var overdue = 0;
            foreach (DataRow row in payments.Rows)
            {
                if (IsInvoiceArchived(row) || DecimalValue(row, "BalanceRemaining") <= 0) continue;
                foreach (DataRow order in orders.Rows)
                    if (IntValue(order, "PrintOrderId") == IntValue(row, "PrintOrderId") && !order.IsNull("DueDate") && Convert.ToDateTime(order["DueDate"]).Date < DateTime.Today) { overdue++; break; }
            }
            paymentMetricValues[0].Text = Php(today);
            paymentMetricValues[1].Text = Php(month);
            paymentMetricValues[2].Text = Php(outstanding);
            paymentMetricValues[3].Text = overdue.ToString("N0") ;
        }

        private void ClearPaymentEditor()
        {
            if (grid != null) grid.ClearSelection();
            selectedId = 0;
            if (paymentOrder != null) { paymentOrder.SelectedIndex = -1; paymentOrder.Enabled = false; }
            if (paymentPromo != null) paymentPromo.Clear();
            if (paymentLoyalty != null) paymentLoyalty.Value = 0;
            if (paymentAmount != null) paymentAmount.Clear();
            if (paymentMethod != null && paymentMethod.Items.Count > 0) paymentMethod.SelectedIndex = 0;
            UpdatePaymentMethodButtons();
            if (paymentInvoiceCode != null) paymentInvoiceCode.Text = "Select an invoice";
            if (paymentInvoiceTicket != null) paymentInvoiceTicket.Text = string.Empty;
            if (paymentInvoiceStatus != null) { paymentInvoiceStatus.Text = "Pending"; paymentInvoiceStatus.SetColors(ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309")); }
            UpdatePaymentSummary();
        }

        private void UpdatePaymentMethodButtons()
        {
            if (paymentMethodButtons == null || paymentMethod == null) return;
            foreach (Control control in paymentMethodButtons.Controls)
            {
                var button = control as Button;
                if (button == null) continue;
                var selected = string.Equals(Convert.ToString(button.Tag), ComboText(paymentMethod), StringComparison.OrdinalIgnoreCase);
                button.BackColor = selected ? ColorTranslator.FromHtml("#EFF6FF") : Color.White;
                button.ForeColor = selected ? Blue : ColorTranslator.FromHtml("#475569");
                button.FlatAppearance.BorderColor = selected ? Blue : SubtleBorder;
                button.FlatAppearance.BorderSize = 1;
            }
        }

        private void UpdatePaymentSummary()
        {
            if (paymentNet == null || paymentAlreadyPaid == null || paymentOrder == null || paymentBalance == null) return;
            var summary = CalculatePayment();
            paymentNet.Text = Php(summary.Net);
            decimal previousPayments = 0m;
            decimal currentInvoicePaid = 0m;
            var orderId = ComboInt(paymentOrder);
            if (orderId > 0) foreach (DataRow payment in repository.GetAllPayments().Rows)
            {
                if (IntValue(payment, "PrintOrderId") != orderId) continue;
                if (IntValue(payment, "PaymentId") == selectedId) currentInvoicePaid = DecimalValue(payment, "AmountPaid");
                else previousPayments += DecimalValue(payment, "AmountPaid");
            }
            paymentAlreadyPaid.Text = Php(previousPayments + currentInvoicePaid);
            paymentBalance.Text = Php(Math.Max(0, summary.Net - previousPayments - currentInvoicePaid));
        }

        private PaymentAmounts CalculatePayment()
        {
            if (selectedId > 0)
                foreach (DataRow invoice in repository.GetAllPayments().Rows)
                    if (IntValue(invoice, "PaymentId") == selectedId)
                    {
                        var invoiceTotal = DecimalValue(invoice, "InvoiceTotal");
                        return new PaymentAmounts(invoiceTotal, 0m, 0m, invoiceTotal);
                    }
            var orderId = ComboInt(paymentOrder);
            var order = orderId == 0 ? new DataTable() : repository.GetOrderById(orderId);
            if (order.Rows.Count == 0) return new PaymentAmounts(0, 0, 0, 0);
            var row = order.Rows[0];
            if (paymentClient != null) paymentClient.Text = TextValue(row, "ClientName");
            // paymentOrder logic remains unchanged for invoice details
            var subtotal = DecimalValue(row, "TotalAmount");
            var promoRate = 0m;
            var promo = FindPaymentPromo();
            if (promo != null) promoRate = DecimalValue(promo, "DiscountPercent") / 100m;
            var promoDiscount = Math.Round(subtotal * promoRate, 2);
            var available = IntValue(row, "LoyaltyPoints");
            if (paymentLoyalty != null) paymentLoyalty.Maximum = Math.Max(0, available);
            var loyaltyDiscount = Math.Min(paymentLoyalty == null ? 0 : paymentLoyalty.Value, Math.Max(0, subtotal - promoDiscount));
            var totalDiscount = promoDiscount + loyaltyDiscount;
            return new PaymentAmounts(subtotal, promoDiscount, loyaltyDiscount, Math.Max(0, subtotal - totalDiscount));
        }

        private DataRow FindPaymentPromo()
        {
            if (paymentPromo == null || string.IsNullOrWhiteSpace(paymentPromo.Text)) return null;
            var promos = paymentPromo.Tag as DataTable;
            if (promos == null) return null;
            foreach (DataRow promo in promos.Rows)
                if (string.Equals(TextValue(promo, "PromoCode"), paymentPromo.Text.Trim(), StringComparison.OrdinalIgnoreCase) && IntValue(promo, "PromoId") > 0) return promo;
            return null;
        }

        private void RefreshSelectors()
        {
            RefreshCombo(enquiryClient, repository.GetAllClients(), "DisplayName", "ClientId");
            RefreshCombo(orderClient, repository.GetAllClients(), "DisplayName", "ClientId");
            RefreshCombo(feedbackClient, repository.GetAllClients(), "DisplayName", "ClientId");
            RefreshCombo(orderMaterial, repository.GetAllMaterials(), "MaterialName", "MaterialId");
            RefreshCombo(orderService, repository.GetActiveServices(), "ServiceName", "ServiceId");
            RefreshCombo(paymentOrder, repository.GetAllOrders(), "TicketNumber", "PrintOrderId");
            RefreshCombo(feedbackTicket, repository.GetAllOrders(), "TicketNumber", "TicketNumber");
            if (paymentPromo != null) paymentPromo.Tag = repository.GetAllPromos();
        }

        private static void RefreshCombo(ComboBox combo, DataTable data, string display, string value)
        {
            if (combo == null) return;
            var selected = combo.SelectedValue;
            combo.DataSource = null;
            combo.DisplayMember = display;
            combo.ValueMember = value;
            combo.DataSource = data;
            if (selected != null) SelectValue(combo, selected);
        }

        private void ClearEditors()
        {
            if (grid != null && !grid.IsDisposed) grid.ClearSelection();
            selectedId = 0;
            selectedEnquiry = null;
            if (_editorFlow != null) ResetEditorInputs(_editorFlow);
            UpdatePaymentSummary();
            UpdateOrderPrice();
            UpdateEnquiryEstimate();
            UpdateEnquiryArchiveButton();
        }

        private static void ResetEditorInputs(Control parent)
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

        private void WarnSelectRow() { MessageBox.Show("Select a record from the table first.", "PrintCraft CRM", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        private bool ConfirmDelete() { return MessageBox.Show("Delete this record?", "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }
        private Button ActionButton(string text, bool primary)
        {
            var button = new Button { Text = text, Height = primary ? 38 : 36, FlatStyle = FlatStyle.Flat, BackColor = primary ? Orange : Color.White, ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", primary ? 9.5F : 8.5F, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false };
            button.FlatAppearance.BorderColor = primary ? Orange : SubtleBorder;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            return button;
        }
        private string MaterialCategory()
        {
            var service = orderService == null ? null : orderService.SelectedItem as DataRowView;
            if (service != null) return TextValue(service.Row, "Category");
            var material = orderMaterial == null ? null : orderMaterial.SelectedItem as DataRowView;
            return material == null ? string.Empty : TextValue(material.Row, "Category");
        }

        private void SelectServiceCategory(string category)
        {
            if (orderService == null || string.IsNullOrWhiteSpace(category)) return;
            var normalizedCategory = string.Equals(category, "T-Shirt", StringComparison.OrdinalIgnoreCase) ? "Apparel" : category;
            for (int index = 0; index < orderService.Items.Count; index++)
            {
                var item = orderService.Items[index] as DataRowView;
                if (item != null && string.Equals(TextValue(item.Row, "Category"), normalizedCategory, StringComparison.OrdinalIgnoreCase))
                {
                    orderService.SelectedIndex = index;
                    return;
                }
            }
        }
        private static string TextValue(DataRow row, string column) { return row == null || row.Table == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? string.Empty : Convert.ToString(row[column]); }
        private static void SetText(TextBox box, DataRow row, string column) { if (box != null) box.Text = TextValue(row, column); }
        private static void Clear(TextBox box) { if (box != null) box.Clear(); }
        private static int IntValue(DataRow row, string column) { return row == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0 : Convert.ToInt32(row[column]); }
        private static int? NullableIntValue(DataRow row, string column) { return row == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? (int?)null : Convert.ToInt32(row[column]); }
        private static decimal DecimalValue(DataRow row, string column) { return row == null || !row.Table.Columns.Contains(column) || row.IsNull(column) ? 0m : Convert.ToDecimal(row[column]); }
        private static void SetNumber(NumericUpDown control, DataRow row, string column) { if (control == null) return; var value = DecimalValue(row, column); control.Value = Math.Min(control.Maximum, Math.Max(control.Minimum, value)); }
        private static decimal Money(string value) { decimal result; return decimal.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out result) ? result : 0m; }
        private static string ComboText(ComboBox combo) { return combo == null || combo.SelectedItem == null ? string.Empty : combo.Text; }
        private static int ComboInt(ComboBox combo) { return combo == null || combo.SelectedValue == null || combo.SelectedValue is DataRowView ? 0 : Convert.ToInt32(combo.SelectedValue); }
        private static void SelectValue(ComboBox combo, object value) { if (combo == null || combo.DataSource == null || value == null) return; try { combo.SelectedValue = value; } catch (ArgumentException) { } }
        private static void SelectText(ComboBox combo, string value) { if (combo == null) return; var index = combo.FindStringExact(value); if (index >= 0) combo.SelectedIndex = index; }
        private static Color StatusColor(string status) { if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Converted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Complete", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(220, 252, 231); if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(254, 243, 199); if (string.Equals(status, "Urgent", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(254, 226, 226); return Color.FromArgb(219, 234, 254); }
        private static Color StatusTextColor(string status) { if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Converted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Complete", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(21, 128, 61); if (string.Equals(status, "Follow-Up", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "New", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(180, 83, 9); if (string.Equals(status, "Urgent", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase)) return Color.FromArgb(185, 28, 28); return Color.FromArgb(29, 78, 216); }
        private static GraphicsPath RoundedPath(Rectangle rect, int radius) { var path = new GraphicsPath(); var diameter = radius * 2; path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90); path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90); path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90); path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90); path.CloseFigure(); return path; }

        private struct OrderAmounts { public readonly decimal Subtotal; public readonly decimal Total; public OrderAmounts(decimal subtotal, decimal total) { Subtotal = subtotal; Total = total; } }
        private struct PaymentAmounts { public readonly decimal Subtotal; public readonly decimal PromoDiscount; public readonly decimal LoyaltyDiscount; public readonly decimal Net; public decimal Discount { get { return PromoDiscount + LoyaltyDiscount; } } public PaymentAmounts(decimal subtotal, decimal promoDiscount, decimal loyaltyDiscount, decimal net) { Subtotal = subtotal; PromoDiscount = promoDiscount; LoyaltyDiscount = loyaltyDiscount; Net = net; } }

        private sealed class StatusPill : Control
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
                PrintCraftCrm.UI.SaaSThemeHelper.DrawStatusPill(e.Graphics, bounds, Text, Font, fill, fore);
            }
        }

        private sealed class ManagerPillButton : Button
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
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                UseMnemonic = false;
                Cursor = Cursors.Hand;
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.Clear(Parent == null ? BackColor : Parent.BackColor);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
                using (var path = RoundedPath(bounds, 8))
                using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                TextRenderer.DrawText(e.Graphics, Text, Font, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private sealed class RoundedPanel : Panel
        {
            public int Radius { get; set; }
            public Color BorderColor { get; set; }
            public RoundedPanel() { Radius = 0; BorderColor = Border; BorderStyle = BorderStyle.FixedSingle; DoubleBuffered = true; }
            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(BorderColor, 1F))
                    e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
        }
    }

    internal sealed class BrandLogoMark : Control
    {
        private static readonly Color Navy = Color.FromArgb(30, 58, 138);
        private static readonly Color Orange = Color.FromArgb(249, 115, 22);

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
                using (var pFont = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var cFont = new Font("Segoe UI", size * 0.82F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var orange = new SolidBrush(Orange))
                using (var navy = new SolidBrush(Navy))
                {
                    e.Graphics.DrawString("P", pFont, orange, new PointF(Width * 0.08F, Height * 0.03F));
                    e.Graphics.DrawString("C", cFont, navy, new PointF(Width * 0.39F, Height * 0.22F));
                }
                e.Graphics.ResetClip();
            }
        }
    }
}
