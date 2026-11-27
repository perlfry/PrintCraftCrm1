using System;
using System.Data;
using System.Data.SqlClient;

namespace PrintCraftCrm.Data
{
    public class FrontDeskRepository
    {
        public const string ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=PrintCraft_Local;Trusted_Connection=True;TrustServerCertificate=True;";
        private const string MasterConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

        public static void EnsureDatabaseAndSeed()
        {
            using (var connection = new SqlConnection(MasterConnectionString))
            {
                connection.Open();
                using (var command = new SqlCommand("IF DB_ID(N'PrintCraft_Local') IS NULL CREATE DATABASE [PrintCraft_Local];", connection))
                {
                    command.ExecuteNonQuery();
                }
            }

            using (var connection = OpenConnection())
            {
                ExecuteSchema(connection);
                using (var command = new SqlCommand("SELECT COUNT(1) FROM PrintOrders", connection))
                {
                    if (Convert.ToInt32(command.ExecuteScalar()) == 0)
                    {
                        Seed(connection);
                    }
                }
            }
        }

        public DataTable GetStaffUser(string username, string password)
        {
            return Query("SELECT TOP 1 StaffUserId, FullName, Username, Role FROM StaffUsers WHERE Username = @Username AND PasswordHash = @PasswordHash", P("@Username", username), P("@PasswordHash", password));
        }

        public DataTable GetAllClients()
        {
            return Query("SELECT ClientId, FullName, CompanyName, Phone, Email, LoyaltyPoints, CreatedAt FROM Clients ORDER BY FullName");
        }

        public DataTable SearchClients(string search)
        {
            return Query("SELECT ClientId, FullName, CompanyName, Phone, Email, LoyaltyPoints, CreatedAt FROM Clients WHERE FullName LIKE @Search OR CompanyName LIKE @Search OR Phone LIKE @Search OR Email LIKE @Search ORDER BY FullName", P("@Search", "%" + (search ?? string.Empty) + "%"));
        }

        public DataTable AddClient(string fullName, string companyName, string phone, string email, int loyaltyPoints)
        {
            Execute("INSERT INTO Clients (FullName, CompanyName, Phone, Email, LoyaltyPoints, CreatedAt) VALUES (@FullName, @CompanyName, @Phone, @Email, @LoyaltyPoints, GETDATE())", P("@FullName", fullName), P("@CompanyName", companyName), P("@Phone", phone), P("@Email", email), P("@LoyaltyPoints", loyaltyPoints));
            return GetAllClients();
        }

        public DataTable UpdateClient(int id, string fullName, string companyName, string phone, string email, int loyaltyPoints)
        {
            Execute("UPDATE Clients SET FullName=@FullName, CompanyName=@CompanyName, Phone=@Phone, Email=@Email, LoyaltyPoints=@LoyaltyPoints WHERE ClientId=@ClientId", P("@FullName", fullName), P("@CompanyName", companyName), P("@Phone", phone), P("@Email", email), P("@LoyaltyPoints", loyaltyPoints), P("@ClientId", id));
            return GetAllClients();
        }

        public DataTable DeleteClient(int id)
        {
            Execute("DELETE FROM Clients WHERE ClientId=@ClientId", P("@ClientId", id));
            return GetAllClients();
        }

        public DataTable GetAllEnquiries()
        {
            return Query("SELECT e.EnquiryId, e.ClientId, c.FullName AS ClientName, e.ProductCategory, e.Specifications, e.EstimatedCost, e.Status, e.FollowUpDate, e.CreatedAt FROM Enquiries e LEFT JOIN Clients c ON c.ClientId=e.ClientId ORDER BY e.CreatedAt DESC");
        }

        public DataTable SearchEnquiries(string search)
        {
            return Query("SELECT e.EnquiryId, e.ClientId, c.FullName AS ClientName, e.ProductCategory, e.Specifications, e.EstimatedCost, e.Status, e.FollowUpDate, e.CreatedAt FROM Enquiries e LEFT JOIN Clients c ON c.ClientId=e.ClientId WHERE c.FullName LIKE @Search OR e.ProductCategory LIKE @Search OR e.Status LIKE @Search OR e.Specifications LIKE @Search ORDER BY e.CreatedAt DESC", P("@Search", "%" + (search ?? string.Empty) + "%"));
        }

        public DataTable AddEnquiry(int clientId, string category, string specifications, decimal estimatedCost, string status, DateTime? followUpDate)
        {
            Execute("INSERT INTO Enquiries (ClientId, ProductCategory, Specifications, EstimatedCost, Status, FollowUpDate, CreatedAt) VALUES (@ClientId,@ProductCategory,@Specifications,@EstimatedCost,@Status,@FollowUpDate,GETDATE())", P("@ClientId", clientId), P("@ProductCategory", category), P("@Specifications", specifications), P("@EstimatedCost", estimatedCost), P("@Status", status), P("@FollowUpDate", followUpDate.HasValue ? (object)followUpDate.Value : DBNull.Value));
            return GetAllEnquiries();
        }

        public DataTable UpdateEnquiry(int id, int clientId, string category, string specifications, decimal estimatedCost, string status, DateTime? followUpDate)
        {
            Execute("UPDATE Enquiries SET ClientId=@ClientId, ProductCategory=@ProductCategory, Specifications=@Specifications, EstimatedCost=@EstimatedCost, Status=@Status, FollowUpDate=@FollowUpDate WHERE EnquiryId=@EnquiryId", P("@ClientId", clientId), P("@ProductCategory", category), P("@Specifications", specifications), P("@EstimatedCost", estimatedCost), P("@Status", status), P("@FollowUpDate", followUpDate.HasValue ? (object)followUpDate.Value : DBNull.Value), P("@EnquiryId", id));
            return GetAllEnquiries();
        }

        public DataTable DeleteEnquiry(int id)
        {
            Execute("DELETE FROM Enquiries WHERE EnquiryId=@EnquiryId", P("@EnquiryId", id));
            return GetAllEnquiries();
        }

        public DataTable GetAllOrders()
        {
            return Query("SELECT o.PrintOrderId, o.TicketNumber, o.ClientId, c.FullName AS ClientName, o.ProductCategory, o.MaterialType, o.WidthInches, o.HeightInches, o.Quantity, o.ArtworkNotes, o.Status, o.Subtotal, o.DiscountAmount, o.TotalAmount, o.PaymentStatus, o.CreatedAt FROM PrintOrders o LEFT JOIN Clients c ON c.ClientId=o.ClientId ORDER BY o.CreatedAt DESC");
        }

        public DataTable SearchOrders(string search)
        {
            return Query("SELECT o.PrintOrderId, o.TicketNumber, o.ClientId, c.FullName AS ClientName, o.ProductCategory, o.MaterialType, o.WidthInches, o.HeightInches, o.Quantity, o.ArtworkNotes, o.Status, o.Subtotal, o.DiscountAmount, o.TotalAmount, o.PaymentStatus, o.CreatedAt FROM PrintOrders o LEFT JOIN Clients c ON c.ClientId=o.ClientId WHERE o.TicketNumber LIKE @Search OR c.FullName LIKE @Search OR o.ProductCategory LIKE @Search OR o.Status LIKE @Search ORDER BY o.CreatedAt DESC", P("@Search", "%" + (search ?? string.Empty) + "%"));
        }

        public DataTable AddPrintOrder(int clientId, string category, string materialType, double width, double height, int quantity, string artworkNotes, string status, decimal subtotal, decimal discountAmount, decimal totalAmount)
        {
            var ticket = "PC-" + DateTime.Now.ToString("yyyyMMddHHmmssfff");
            Execute("INSERT INTO PrintOrders (TicketNumber, ClientId, ProductCategory, MaterialType, WidthInches, HeightInches, Quantity, ArtworkNotes, Status, Subtotal, DiscountAmount, TotalAmount, PaymentStatus, CreatedAt) VALUES (@TicketNumber,@ClientId,@ProductCategory,@MaterialType,@WidthInches,@HeightInches,@Quantity,@ArtworkNotes,@Status,@Subtotal,@DiscountAmount,@TotalAmount,'Unpaid',GETDATE())", P("@TicketNumber", ticket), P("@ClientId", clientId), P("@ProductCategory", category), P("@MaterialType", materialType), P("@WidthInches", width), P("@HeightInches", height), P("@Quantity", quantity), P("@ArtworkNotes", artworkNotes), P("@Status", status), P("@Subtotal", subtotal), P("@DiscountAmount", discountAmount), P("@TotalAmount", totalAmount));
            return GetAllOrders();
        }

        public DataTable UpdatePrintOrder(int id, int clientId, string category, string materialType, double width, double height, int quantity, string artworkNotes, string status, decimal subtotal, decimal discountAmount, decimal totalAmount)
        {
            Execute("UPDATE PrintOrders SET ClientId=@ClientId, ProductCategory=@ProductCategory, MaterialType=@MaterialType, WidthInches=@WidthInches, HeightInches=@HeightInches, Quantity=@Quantity, ArtworkNotes=@ArtworkNotes, Status=@Status, Subtotal=@Subtotal, DiscountAmount=@DiscountAmount, TotalAmount=@TotalAmount WHERE PrintOrderId=@PrintOrderId", P("@ClientId", clientId), P("@ProductCategory", category), P("@MaterialType", materialType), P("@WidthInches", width), P("@HeightInches", height), P("@Quantity", quantity), P("@ArtworkNotes", artworkNotes), P("@Status", status), P("@Subtotal", subtotal), P("@DiscountAmount", discountAmount), P("@TotalAmount", totalAmount), P("@PrintOrderId", id));
            SyncPaymentStatus(id);
            return GetAllOrders();
        }

        public DataTable DeletePrintOrder(int id)
        {
            Execute("DELETE FROM PaymentTransactions WHERE PrintOrderId=@PrintOrderId; DELETE FROM PrintOrders WHERE PrintOrderId=@PrintOrderId", P("@PrintOrderId", id));
            return GetAllOrders();
        }

        public DataTable GetAllPayments()
        {
            return Query("SELECT PaymentId, ReceiptNumber, PrintOrderId, TicketNumber, ClientName, InvoiceTotal, DiscountApplied, LoyaltyPointsUsed, AmountPaid, ChangeDue, BalanceRemaining, PaymentMethod, ReferenceNo, PaymentStatus, ProcessedBy, CreatedAt FROM PaymentTransactions ORDER BY CreatedAt DESC");
        }

        public DataTable SearchPayments(string search)
        {
            return Query("SELECT PaymentId, ReceiptNumber, PrintOrderId, TicketNumber, ClientName, InvoiceTotal, DiscountApplied, LoyaltyPointsUsed, AmountPaid, ChangeDue, BalanceRemaining, PaymentMethod, ReferenceNo, PaymentStatus, ProcessedBy, CreatedAt FROM PaymentTransactions WHERE ReceiptNumber LIKE @Search OR TicketNumber LIKE @Search OR ClientName LIKE @Search OR PaymentMethod LIKE @Search ORDER BY CreatedAt DESC", P("@Search", "%" + (search ?? string.Empty) + "%"));
        }

        public DataTable AddPayment(int printOrderId, string ticketNumber, string clientName, decimal invoiceTotal, decimal discountApplied, int loyaltyPointsUsed, decimal amountPaid, decimal changeDue, decimal balanceRemaining, string paymentMethod, string referenceNo, string processedBy)
        {
            var receipt = "RC-" + DateTime.Now.ToString("yyyyMMddHHmmssfff");
            var status = balanceRemaining <= 0 ? "Paid" : "Partial";
            Execute("INSERT INTO PaymentTransactions (ReceiptNumber, PrintOrderId, TicketNumber, ClientName, InvoiceTotal, DiscountApplied, LoyaltyPointsUsed, AmountPaid, ChangeDue, BalanceRemaining, PaymentMethod, ReferenceNo, PaymentStatus, ProcessedBy, CreatedAt) VALUES (@ReceiptNumber,@PrintOrderId,@TicketNumber,@ClientName,@InvoiceTotal,@DiscountApplied,@LoyaltyPointsUsed,@AmountPaid,@ChangeDue,@BalanceRemaining,@PaymentMethod,@ReferenceNo,@PaymentStatus,@ProcessedBy,GETDATE())", P("@ReceiptNumber", receipt), P("@PrintOrderId", printOrderId), P("@TicketNumber", ticketNumber), P("@ClientName", clientName), P("@InvoiceTotal", invoiceTotal), P("@DiscountApplied", discountApplied), P("@LoyaltyPointsUsed", loyaltyPointsUsed), P("@AmountPaid", amountPaid), P("@ChangeDue", changeDue), P("@BalanceRemaining", balanceRemaining), P("@PaymentMethod", paymentMethod), P("@ReferenceNo", referenceNo), P("@PaymentStatus", status), P("@ProcessedBy", processedBy));
            SyncPaymentStatus(printOrderId);
            return GetAllPayments();
        }

        public DataTable UpdatePayment(int id, int printOrderId, string ticketNumber, string clientName, decimal invoiceTotal, decimal discountApplied, int loyaltyPointsUsed, decimal amountPaid, decimal changeDue, decimal balanceRemaining, string paymentMethod, string referenceNo, string processedBy)
        {
            var status = balanceRemaining <= 0 ? "Paid" : "Partial";
            Execute("UPDATE PaymentTransactions SET PrintOrderId=@PrintOrderId, TicketNumber=@TicketNumber, ClientName=@ClientName, InvoiceTotal=@InvoiceTotal, DiscountApplied=@DiscountApplied, LoyaltyPointsUsed=@LoyaltyPointsUsed, AmountPaid=@AmountPaid, ChangeDue=@ChangeDue, BalanceRemaining=@BalanceRemaining, PaymentMethod=@PaymentMethod, ReferenceNo=@ReferenceNo, PaymentStatus=@PaymentStatus, ProcessedBy=@ProcessedBy WHERE PaymentId=@PaymentId", P("@PrintOrderId", printOrderId), P("@TicketNumber", ticketNumber), P("@ClientName", clientName), P("@InvoiceTotal", invoiceTotal), P("@DiscountApplied", discountApplied), P("@LoyaltyPointsUsed", loyaltyPointsUsed), P("@AmountPaid", amountPaid), P("@ChangeDue", changeDue), P("@BalanceRemaining", balanceRemaining), P("@PaymentMethod", paymentMethod), P("@ReferenceNo", referenceNo), P("@PaymentStatus", status), P("@ProcessedBy", processedBy), P("@PaymentId", id));
            SyncPaymentStatus(printOrderId);
            return GetAllPayments();
        }

        public DataTable DeletePayment(int id, int printOrderId)
        {
            Execute("DELETE FROM PaymentTransactions WHERE PaymentId=@PaymentId", P("@PaymentId", id));
            SyncPaymentStatus(printOrderId);
            return GetAllPayments();
        }

        public DataTable GetAllFeedback()
        {
            return Query("SELECT f.FeedbackId, f.ClientId, c.FullName AS ClientName, f.TicketNumber, f.Type, f.Message, f.ResolutionStatus, f.CreatedAt FROM FeedbackComplaints f LEFT JOIN Clients c ON c.ClientId=f.ClientId ORDER BY f.CreatedAt DESC");
        }

        public DataTable SearchFeedback(string search)
        {
            return Query("SELECT f.FeedbackId, f.ClientId, c.FullName AS ClientName, f.TicketNumber, f.Type, f.Message, f.ResolutionStatus, f.CreatedAt FROM FeedbackComplaints f LEFT JOIN Clients c ON c.ClientId=f.ClientId WHERE c.FullName LIKE @Search OR f.TicketNumber LIKE @Search OR f.Type LIKE @Search OR f.ResolutionStatus LIKE @Search OR f.Message LIKE @Search ORDER BY f.CreatedAt DESC", P("@Search", "%" + (search ?? string.Empty) + "%"));
        }

        public DataTable AddFeedback(int clientId, string ticketNumber, string type, string message, string resolutionStatus)
        {
            Execute("INSERT INTO FeedbackComplaints (ClientId, TicketNumber, Type, Message, ResolutionStatus, CreatedAt) VALUES (@ClientId,@TicketNumber,@Type,@Message,@ResolutionStatus,GETDATE())", P("@ClientId", clientId), P("@TicketNumber", ticketNumber), P("@Type", type), P("@Message", message), P("@ResolutionStatus", resolutionStatus));
            return GetAllFeedback();
        }

        public DataTable UpdateFeedback(int id, int clientId, string ticketNumber, string type, string message, string resolutionStatus)
        {
            Execute("UPDATE FeedbackComplaints SET ClientId=@ClientId, TicketNumber=@TicketNumber, Type=@Type, Message=@Message, ResolutionStatus=@ResolutionStatus WHERE FeedbackId=@FeedbackId", P("@ClientId", clientId), P("@TicketNumber", ticketNumber), P("@Type", type), P("@Message", message), P("@ResolutionStatus", resolutionStatus), P("@FeedbackId", id));
            return GetAllFeedback();
        }

        public DataTable DeleteFeedback(int id)
        {
            Execute("DELETE FROM FeedbackComplaints WHERE FeedbackId=@FeedbackId", P("@FeedbackId", id));
            return GetAllFeedback();
        }

        public int TotalOrders()
        {
            return ScalarInt("SELECT COUNT(1) FROM PrintOrders");
        }

        public decimal TotalRevenue()
        {
            return ScalarDecimal("SELECT ISNULL(SUM(AmountPaid),0) FROM PaymentTransactions");
        }

        public int PendingEnquiries()
        {
            return ScalarInt("SELECT COUNT(1) FROM Enquiries WHERE Status IN ('Open','FollowedUp')");
        }

        public int OpenComplaints()
        {
            return ScalarInt("SELECT COUNT(1) FROM FeedbackComplaints WHERE Type='Complaint' AND ResolutionStatus='Open'");
        }

        public DataTable GetRecentOrdersAndPayments()
        {
            return Query("SELECT TOP 15 TicketNumber AS Reference, ClientName, PaymentStatus AS Status, AmountPaid AS Amount, CreatedAt FROM PaymentTransactions UNION ALL SELECT TOP 15 TicketNumber, c.FullName, Status, TotalAmount, o.CreatedAt FROM PrintOrders o LEFT JOIN Clients c ON c.ClientId=o.ClientId ORDER BY CreatedAt DESC");
        }

        public DataTable GetOrderByTicket(string ticketNumber)
        {
            return Query("SELECT TOP 1 o.PrintOrderId, o.TicketNumber, o.ClientId, c.FullName AS ClientName, o.Subtotal, o.DiscountAmount, o.TotalAmount, o.PaymentStatus FROM PrintOrders o LEFT JOIN Clients c ON c.ClientId=o.ClientId WHERE o.TicketNumber=@TicketNumber", P("@TicketNumber", ticketNumber));
        }

        private void SyncPaymentStatus(int printOrderId)
        {
            Execute("UPDATE PrintOrders SET PaymentStatus = CASE WHEN ISNULL((SELECT SUM(AmountPaid) FROM PaymentTransactions WHERE PrintOrderId=@PrintOrderId),0) >= TotalAmount THEN 'Paid' WHEN ISNULL((SELECT SUM(AmountPaid) FROM PaymentTransactions WHERE PrintOrderId=@PrintOrderId),0) > 0 THEN 'Partial' ELSE 'Unpaid' END WHERE PrintOrderId=@PrintOrderId", P("@PrintOrderId", printOrderId));
        }

        private static void ExecuteSchema(SqlConnection connection)
        {
            var statements = new[]
            {
                "IF OBJECT_ID(N'dbo.StaffUsers', N'U') IS NULL CREATE TABLE StaffUsers (StaffUserId INT IDENTITY(1,1) PRIMARY KEY, FullName NVARCHAR(100) NOT NULL, Username NVARCHAR(50) NOT NULL, PasswordHash NVARCHAR(100) NOT NULL, Role NVARCHAR(30) NOT NULL);",
                "IF OBJECT_ID(N'dbo.Clients', N'U') IS NULL CREATE TABLE Clients (ClientId INT IDENTITY(1,1) PRIMARY KEY, FullName NVARCHAR(150) NOT NULL, CompanyName NVARCHAR(150) NOT NULL, Phone NVARCHAR(50) NOT NULL, Email NVARCHAR(100) NOT NULL, LoyaltyPoints INT NOT NULL, CreatedAt DATETIME NOT NULL);",
                "IF OBJECT_ID(N'dbo.Enquiries', N'U') IS NULL CREATE TABLE Enquiries (EnquiryId INT IDENTITY(1,1) PRIMARY KEY, ClientId INT NOT NULL, ProductCategory NVARCHAR(50) NOT NULL, Specifications NVARCHAR(300) NOT NULL, EstimatedCost DECIMAL(18,2) NOT NULL, Status NVARCHAR(30) NOT NULL, FollowUpDate DATETIME NULL, CreatedAt DATETIME NOT NULL);",
                "IF OBJECT_ID(N'dbo.PrintOrders', N'U') IS NULL CREATE TABLE PrintOrders (PrintOrderId INT IDENTITY(1,1) PRIMARY KEY, TicketNumber NVARCHAR(30) NOT NULL, ClientId INT NOT NULL, ProductCategory NVARCHAR(50) NOT NULL, MaterialType NVARCHAR(80) NOT NULL, WidthInches FLOAT NOT NULL, HeightInches FLOAT NOT NULL, Quantity INT NOT NULL, ArtworkNotes NVARCHAR(300) NOT NULL, Status NVARCHAR(30) NOT NULL, Subtotal DECIMAL(18,2) NOT NULL, DiscountAmount DECIMAL(18,2) NOT NULL, TotalAmount DECIMAL(18,2) NOT NULL, PaymentStatus NVARCHAR(20) NOT NULL, CreatedAt DATETIME NOT NULL);",
                "IF OBJECT_ID(N'dbo.PaymentTransactions', N'U') IS NULL CREATE TABLE PaymentTransactions (PaymentId INT IDENTITY(1,1) PRIMARY KEY, ReceiptNumber NVARCHAR(30) NOT NULL, PrintOrderId INT NOT NULL, TicketNumber NVARCHAR(30) NOT NULL, ClientName NVARCHAR(150) NOT NULL, InvoiceTotal DECIMAL(18,2) NOT NULL, DiscountApplied DECIMAL(18,2) NOT NULL, LoyaltyPointsUsed INT NOT NULL, AmountPaid DECIMAL(18,2) NOT NULL, ChangeDue DECIMAL(18,2) NOT NULL, BalanceRemaining DECIMAL(18,2) NOT NULL, PaymentMethod NVARCHAR(30) NOT NULL, ReferenceNo NVARCHAR(100) NOT NULL, PaymentStatus NVARCHAR(20) NOT NULL, ProcessedBy NVARCHAR(100) NOT NULL, CreatedAt DATETIME NOT NULL);",
                "IF OBJECT_ID(N'dbo.FeedbackComplaints', N'U') IS NULL CREATE TABLE FeedbackComplaints (FeedbackId INT IDENTITY(1,1) PRIMARY KEY, ClientId INT NOT NULL, TicketNumber NVARCHAR(30) NOT NULL, Type NVARCHAR(30) NOT NULL, Message NVARCHAR(500) NOT NULL, ResolutionStatus NVARCHAR(30) NOT NULL, CreatedAt DATETIME NOT NULL);",
                "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_StaffUsers_Username' AND object_id=OBJECT_ID('StaffUsers')) CREATE UNIQUE INDEX UX_StaffUsers_Username ON StaffUsers(Username);",
                "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_PrintOrders_TicketNumber' AND object_id=OBJECT_ID('PrintOrders')) CREATE UNIQUE INDEX UX_PrintOrders_TicketNumber ON PrintOrders(TicketNumber);"
            };
            foreach (var statement in statements)
            {
                using (var command = new SqlCommand(statement, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private static void Seed(SqlConnection connection)
        {
            ExecuteSeed(connection, "INSERT INTO StaffUsers (FullName, Username, PasswordHash, Role) VALUES ('Front Desk Demo','frontdesk','1234','Front Desk'),('System Administrator','admin','1234','Admin')");
            var clients = new[] { "Alicia Santos|Santos Cafe|09171234567|alicia@santoscafe.test", "Miguel Reyes|Reyes Construction|09181234568|miguel@reyes.test", "Bea Cruz|Cruz Events|09191234569|bea@cruzevents.test", "Carlo Mendoza|Mendoza Realty|09201234570|carlo@mendoza.test", "Diana Flores|Flores Boutique|09211234571|diana@flores.test", "Ethan Garcia|Garcia School|09221234572|ethan@garcia.test", "Faith Navarro|Navarro Church|09231234573|faith@navarro.test", "Gino Ramos|Ramos Sports|09241234574|gino@ramos.test", "Hana Lim|Lim Marketing|09251234575|hana@lim.test", "Ivan Torres|Torres Hardware|09261234576|ivan@torres.test", "Jessa Aquino|Aquino Bakery|09271234577|jessa@aquino.test", "Ken Bautista|Bautista Auto|09281234578|ken@bautista.test", "Lara Villanueva|Villanueva Dental|09291234579|lara@villanueva.test", "Marco Dela Cruz|Dela Cruz Printing|09301234580|marco@delacruz.test", "Nina Tan|Tan Travel|09311234581|nina@tan.test", "Owen Castillo|Castillo Fitness|09321234582|owen@castillo.test", "Paolo Rivera|Rivera Music|09331234583|paolo@rivera.test", "Quinn Mercado|Mercado Pharmacy|09341234584|quinn@mercado.test", "Ria Salazar|Salazar Law|09351234585|ria@salazar.test", "Sam Chua|Chua Trading|09361234586|sam@chua.test", "Tina Valdez|Valdez Florist|09371234587|tina@valdez.test", "Uri Velasco|Velasco Media|09381234588|uri@velasco.test", "Vina Ong|Ong Interiors|09391234589|vina@ong.test", "Will Santos|Santos Basketball|09401234590|will@santos.test", "Zara Gomez|Gomez Apparel|09411234591|zara@gomez.test" };
            for (var i = 0; i < clients.Length; i++)
            {
                var parts = clients[i].Split('|');
                ExecuteSeed(connection, "INSERT INTO Clients (FullName, CompanyName, Phone, Email, LoyaltyPoints, CreatedAt) VALUES (@FullName,@CompanyName,@Phone,@Email,@LoyaltyPoints,DATEADD(day,-@Days,GETDATE()))", P("@FullName", parts[0]), P("@CompanyName", parts[1]), P("@Phone", parts[2]), P("@Email", parts[3]), P("@LoyaltyPoints", (i + 1) * 12), P("@Days", i));
            }
            for (var i = 1; i <= 30; i++)
            {
                ExecuteSeed(connection, "INSERT INTO Enquiries (ClientId, ProductCategory, Specifications, EstimatedCost, Status, FollowUpDate, CreatedAt) VALUES (@ClientId,@Category,@Specifications,@Cost,@Status,DATEADD(day,@FollowUp,GETDATE()),DATEADD(day,-@Days,GETDATE()))", P("@ClientId", ((i - 1) % 25) + 1), P("@Category", Category(i)), P("@Specifications", "Request for " + Category(i) + " print package, customer requested a quotation."), P("@Cost", 450m + i * 27.5m), P("@Status", i % 4 == 0 ? "Converted" : (i % 3 == 0 ? "FollowedUp" : "Open")), P("@FollowUp", i % 5), P("@Days", i));
            }
            for (var i = 1; i <= 20; i++)
            {
                ExecuteSeed(connection, "INSERT INTO FeedbackComplaints (ClientId, TicketNumber, Type, Message, ResolutionStatus, CreatedAt) VALUES (@ClientId,@TicketNumber,@Type,@Message,@ResolutionStatus,DATEADD(day,-@Days,GETDATE()))", P("@ClientId", ((i - 1) % 25) + 1), P("@TicketNumber", "PC-2025" + i.ToString("0000")), P("@Type", i % 3 == 0 ? "Complaint" : "Feedback"), P("@Message", i % 3 == 0 ? "Customer requested a review of the production timeline." : "Customer liked the print quality and service."), P("@ResolutionStatus", i % 4 == 0 ? "Resolved" : "Open"), P("@Days", i));
            }
            var random = new Random(41);
            for (var i = 1; i <= 200; i++)
            {
                var category = Category(i);
                var width = category == "T-Shirt" ? 12 + (i % 5) : 24 + (i % 12);
                var height = category == "T-Shirt" ? 14 + (i % 6) : 18 + (i % 15);
                var quantity = 1 + (i % 30);
                var unitPrice = category == "T-Shirt" ? 180m : (category == "Tarpaulin" ? 75m : 65m);
                var subtotal = Math.Round((decimal)width * (decimal)height * unitPrice / (category == "T-Shirt" ? 100m : 144m) * quantity, 2);
                var discount = i % 10 == 0 ? Math.Round(subtotal * .10m, 2) : 0m;
                var total = subtotal - discount;
                var ticket = "PC-2025" + i.ToString("0000");
                var status = new[] { "Queued", "PrePress", "Printing", "ReadyForPickup", "Completed" }[i % 5];
                ExecuteSeed(connection, "INSERT INTO PrintOrders (TicketNumber, ClientId, ProductCategory, MaterialType, WidthInches, HeightInches, Quantity, ArtworkNotes, Status, Subtotal, DiscountAmount, TotalAmount, PaymentStatus, CreatedAt) VALUES (@TicketNumber,@ClientId,@Category,@Material,@Width,@Height,@Quantity,@Notes,@Status,@Subtotal,@Discount,@Total,'Paid',DATEADD(day,-@Days,GETDATE()))", P("@TicketNumber", ticket), P("@ClientId", ((i - 1) % 25) + 1), P("@Category", category), P("@Material", Material(i)), P("@Width", width), P("@Height", height), P("@Quantity", quantity), P("@Notes", "Artwork approved for production batch " + i), P("@Status", status), P("@Subtotal", subtotal), P("@Discount", discount), P("@Total", total), P("@Days", i % 90));
                var orderId = Convert.ToInt32(Scalar(connection, "SELECT PrintOrderId FROM PrintOrders WHERE TicketNumber=@TicketNumber", P("@TicketNumber", ticket)));
                var method = new[] { "Cash", "GCash", "BankTransfer", "B2BCredit" }[random.Next(4)];
                ExecuteSeed(connection, "INSERT INTO PaymentTransactions (ReceiptNumber, PrintOrderId, TicketNumber, ClientName, InvoiceTotal, DiscountApplied, LoyaltyPointsUsed, AmountPaid, ChangeDue, BalanceRemaining, PaymentMethod, ReferenceNo, PaymentStatus, ProcessedBy, CreatedAt) SELECT @ReceiptNumber,@PrintOrderId,@TicketNumber,FullName,@Total,@Discount,@Points,@Total,0,0,@Method,@Reference,'Paid','Front Desk Demo',CreatedAt FROM Clients WHERE ClientId=@ClientId", P("@ReceiptNumber", "RC-2025" + i.ToString("0000")), P("@PrintOrderId", orderId), P("@TicketNumber", ticket), P("@Total", total), P("@Discount", discount), P("@Points", i % 10), P("@Method", method), P("@Reference", method == "Cash" ? string.Empty : "REF-" + i.ToString("000000")), P("@ClientId", ((i - 1) % 25) + 1));
            }
        }

        private static string Category(int index)
        {
            return new[] { "T-Shirt", "Tarpaulin", "Banner" }[index % 3];
        }

        private static string Material(int index)
        {
            return new[] { "Cotton 180gsm", "Vinyl Tarpaulin 13oz", "Flex Banner 440gsm", "Premium Cotton", "Matte Vinyl" }[index % 5];
        }

        private static SqlConnection OpenConnection()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        private DataTable Query(string sql, params SqlParameter[] parameters)
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(sql, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.AddRange(parameters);
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private void Execute(string sql, params SqlParameter[] parameters)
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                command.ExecuteNonQuery();
            }
        }

        private static void ExecuteSeed(SqlConnection connection, string sql, params SqlParameter[] parameters)
        {
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                command.ExecuteNonQuery();
            }
        }

        private int ScalarInt(string sql)
        {
            return Convert.ToInt32(Scalar(sql));
        }

        private decimal ScalarDecimal(string sql)
        {
            return Convert.ToDecimal(Scalar(sql));
        }

        private object Scalar(string sql, params SqlParameter[] parameters)
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return command.ExecuteScalar();
            }
        }

        private static object Scalar(SqlConnection connection, string sql, params SqlParameter[] parameters)
        {
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return command.ExecuteScalar();
            }
        }

        private static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }
    }
}
