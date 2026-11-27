using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace PrintCraftCrm.Data
{
    public class CloudSyncService
    {
        private const string LocalConnectionString = FrontDeskRepository.ConnectionString;
        private const string CloudConnectionString = "Server=db82243.public.databaseasp.net,1433;Database=db82243;User Id=db82243;Password=Tc6-k_H4W5!f;Encrypt=True;TrustServerCertificate=True;";

        public int SyncFromLocal()
        {
            using (var local = new SqlConnection(LocalConnectionString))
            using (var cloud = new SqlConnection(CloudConnectionString))
            {
                local.Open();
                cloud.Open();
                using (var transaction = cloud.BeginTransaction())
                {
                    try
                    {
                        var companyId = GetOrCreateCompany(cloud, transaction);
                        var branchId = GetOrCreateBranch(cloud, transaction, companyId);
                        var staffId = GetOrCreateStaff(cloud, transaction, companyId, branchId, "Front Desk Demo", "frontdesk", "Front Desk");
                        GetOrCreateStaff(cloud, transaction, companyId, branchId, "System Administrator", "admin", "Admin");
                        var services = GetOrCreateServices(cloud, transaction, companyId);
                        var clients = SyncClients(local, cloud, transaction, companyId);
                        SyncEnquiries(local, cloud, transaction, companyId, branchId, staffId, clients);
                        var orders = SyncOrders(local, cloud, transaction, companyId, branchId, services, clients);
                        SyncPayments(local, cloud, transaction, companyId, branchId, staffId, orders);
                        SyncFeedback(local, cloud, transaction, companyId, branchId, staffId, clients, orders);
                        transaction.Commit();
                        return orders.Count;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private static int GetOrCreateCompany(SqlConnection cloud, SqlTransaction transaction)
        {
            var id = Scalar(cloud, transaction, "SELECT TOP 1 CompanyId FROM Companies WHERE CompanyCode=@CompanyCode", P("@CompanyCode", "PRINTCRAFT"));
            if (id != null && id != DBNull.Value) return Convert.ToInt32(id);
            return Convert.ToInt32(Scalar(cloud, transaction, "INSERT INTO Companies (CompanyCode, CompanyName, IsActive, CreatedAt) OUTPUT INSERTED.CompanyId VALUES (@CompanyCode,@CompanyName,1,GETDATE())", P("@CompanyCode", "PRINTCRAFT"), P("@CompanyName", "PrintCraft CRM")));
        }

        private static int GetOrCreateBranch(SqlConnection cloud, SqlTransaction transaction, int companyId)
        {
            var id = Scalar(cloud, transaction, "SELECT TOP 1 BranchId FROM Branches WHERE CompanyId=@CompanyId AND BranchCode=@BranchCode", P("@CompanyId", companyId), P("@BranchCode", "MAIN"));
            if (id != null && id != DBNull.Value) return Convert.ToInt32(id);
            return Convert.ToInt32(Scalar(cloud, transaction, "INSERT INTO Branches (BranchCode, BranchName, Address, IsActive, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) OUTPUT INSERTED.BranchId VALUES ('MAIN','Main Branch','PrintCraft Main Branch',1,@SyncId,@CompanyId,GETDATE(),GETDATE(),1,0)", P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId)));
        }

        private static int GetOrCreateStaff(SqlConnection cloud, SqlTransaction transaction, int companyId, int branchId, string fullName, string username, string role)
        {
            var id = Scalar(cloud, transaction, "SELECT TOP 1 StaffUserId FROM StaffUsers WHERE CompanyId=@CompanyId AND Username=@Username", P("@CompanyId", companyId), P("@Username", username));
            if (id != null && id != DBNull.Value) return Convert.ToInt32(id);
            return Convert.ToInt32(Scalar(cloud, transaction, "INSERT INTO StaffUsers (BranchId, FullName, Username, PasswordHash, Role, IsActive, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) OUTPUT INSERTED.StaffUserId VALUES (@BranchId,@FullName,@Username,'1234',@Role,1,@SyncId,@CompanyId,GETDATE(),GETDATE(),1,0)", P("@BranchId", branchId), P("@FullName", fullName), P("@Username", username), P("@Role", role), P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId)));
        }

        private static Dictionary<string, int> GetOrCreateServices(SqlConnection cloud, SqlTransaction transaction, int companyId)
        {
            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var categories = new[] { "T-Shirt", "Tarpaulin", "Banner" };
            foreach (var category in categories)
            {
                var id = Scalar(cloud, transaction, "SELECT TOP 1 ServiceCatalogId FROM ServiceCatalogs WHERE CompanyId=@CompanyId AND ProductCategory=@ProductCategory", P("@CompanyId", companyId), P("@ProductCategory", category));
                if (id == null || id == DBNull.Value)
                {
                    var price = category == "T-Shirt" ? 180m : (category == "Tarpaulin" ? 75m : 65m);
                    id = Scalar(cloud, transaction, "INSERT INTO ServiceCatalogs (ServiceName, ProductCategory, PricingUnit, BaseUnitPrice, IsActive, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) OUTPUT INSERTED.ServiceCatalogId VALUES (@ServiceName,@ProductCategory,@PricingUnit,@BaseUnitPrice,1,@SyncId,@CompanyId,GETDATE(),GETDATE(),1,0)", P("@ServiceName", category + " Printing"), P("@ProductCategory", category), P("@PricingUnit", category == "T-Shirt" ? "PerPiece" : "PerSqFt"), P("@BaseUnitPrice", price), P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId));
                }
                result[category] = Convert.ToInt32(id);
            }
            return result;
        }

        private static Dictionary<int, int> SyncClients(SqlConnection local, SqlConnection cloud, SqlTransaction transaction, int companyId)
        {
            var result = new Dictionary<int, int>();
            var clients = LocalQuery(local, "SELECT ClientId, FullName, CompanyName, Phone, Email, LoyaltyPoints, CreatedAt FROM Clients ORDER BY ClientId");
            foreach (DataRow row in clients.Rows)
            {
                var localId = Convert.ToInt32(row["ClientId"]);
                var cloudId = Scalar(cloud, transaction, "SELECT TOP 1 ClientId FROM Clients WHERE CompanyId=@CompanyId AND FullName=@FullName AND Email=@Email", P("@CompanyId", companyId), P("@FullName", row["FullName"]), P("@Email", row["Email"]));
                if (cloudId == null || cloudId == DBNull.Value)
                {
                    cloudId = Scalar(cloud, transaction, "INSERT INTO Clients (FullName, CompanyName, Phone, Email, LoyaltyPoints, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) OUTPUT INSERTED.ClientId VALUES (@FullName,@CompanyName,@Phone,@Email,@LoyaltyPoints,@SyncId,@CompanyId,@CreatedAt,GETDATE(),1,0)", P("@FullName", row["FullName"]), P("@CompanyName", row["CompanyName"]), P("@Phone", row["Phone"]), P("@Email", row["Email"]), P("@LoyaltyPoints", row["LoyaltyPoints"]), P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId), P("@CreatedAt", row["CreatedAt"]));
                }
                result[localId] = Convert.ToInt32(cloudId);
            }
            return result;
        }

        private static void SyncEnquiries(SqlConnection local, SqlConnection cloud, SqlTransaction transaction, int companyId, int branchId, int staffId, Dictionary<int, int> clients)
        {
            var enquiries = LocalQuery(local, "SELECT EnquiryId, ClientId, ProductCategory, Specifications, EstimatedCost, Status, FollowUpDate, CreatedAt FROM Enquiries ORDER BY EnquiryId");
            foreach (DataRow row in enquiries.Rows)
            {
                var clientId = Convert.ToInt32(row["ClientId"]);
                if (!clients.ContainsKey(clientId)) continue;
                var exists = Scalar(cloud, transaction, "SELECT TOP 1 EnquiryId FROM Enquiries WHERE CompanyId=@CompanyId AND ClientId=@ClientId AND SpecificationsJson=@SpecificationsJson AND CreatedAt=@CreatedAt", P("@CompanyId", companyId), P("@ClientId", clients[clientId]), P("@SpecificationsJson", row["Specifications"]), P("@CreatedAt", row["CreatedAt"]));
                if (exists != null && exists != DBNull.Value) continue;
                Execute(cloud, transaction, "INSERT INTO Enquiries (BranchId, ClientId, CreatedByStaffId, SpecificationsJson, EstimatedCost, Status, FollowUpDate, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) VALUES (@BranchId,@ClientId,@CreatedByStaffId,@SpecificationsJson,@EstimatedCost,@Status,@FollowUpDate,@SyncId,@CompanyId,@CreatedAt,GETDATE(),1,0)", P("@BranchId", branchId), P("@ClientId", clients[clientId]), P("@CreatedByStaffId", staffId), P("@SpecificationsJson", row["ProductCategory"] + ": " + row["Specifications"]), P("@EstimatedCost", row["EstimatedCost"]), P("@Status", row["Status"]), P("@FollowUpDate", row["FollowUpDate"]), P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId), P("@CreatedAt", row["CreatedAt"]));
            }
        }

        private static Dictionary<string, int> SyncOrders(SqlConnection local, SqlConnection cloud, SqlTransaction transaction, int companyId, int branchId, Dictionary<string, int> services, Dictionary<int, int> clients)
        {
            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var orders = LocalQuery(local, "SELECT PrintOrderId, TicketNumber, ClientId, ProductCategory, MaterialType, WidthInches, HeightInches, Quantity, ArtworkNotes, Status, Subtotal, DiscountAmount, TotalAmount, CreatedAt FROM PrintOrders ORDER BY PrintOrderId");
            foreach (DataRow row in orders.Rows)
            {
                var ticket = row["TicketNumber"].ToString();
                var clientId = Convert.ToInt32(row["ClientId"]);
                if (!clients.ContainsKey(clientId) || !services.ContainsKey(row["ProductCategory"].ToString())) continue;
                var cloudId = Scalar(cloud, transaction, "SELECT TOP 1 PrintOrderId FROM PrintOrders WHERE CompanyId=@CompanyId AND TicketNumber=@TicketNumber", P("@CompanyId", companyId), P("@TicketNumber", ticket));
                if (cloudId == null || cloudId == DBNull.Value)
                {
                    cloudId = Scalar(cloud, transaction, "INSERT INTO PrintOrders (BranchId, TicketNumber, ClientId, ServiceCatalogId, PromoId, AssignedStaffId, PrintEquipmentId, MaterialType, WidthInches, HeightInches, Quantity, ArtworkFilePath, Status, FileIssueNote, Subtotal, DiscountAmount, LoyaltyPointsUsed, TotalAmount, DueDate, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) OUTPUT INSERTED.PrintOrderId VALUES (@BranchId,@TicketNumber,@ClientId,@ServiceCatalogId,NULL,NULL,NULL,@MaterialType,@WidthInches,@HeightInches,@Quantity,@ArtworkFilePath,@Status,NULL,@Subtotal,@DiscountAmount,0,@TotalAmount,DATEADD(day,7,@CreatedAt),@SyncId,@CompanyId,@CreatedAt,GETDATE(),1,0)", P("@BranchId", branchId), P("@TicketNumber", ticket), P("@ClientId", clients[clientId]), P("@ServiceCatalogId", services[row["ProductCategory"].ToString()]), P("@MaterialType", row["MaterialType"]), P("@WidthInches", row["WidthInches"]), P("@HeightInches", row["HeightInches"]), P("@Quantity", row["Quantity"]), P("@ArtworkFilePath", row["ArtworkNotes"]), P("@Status", row["Status"]), P("@Subtotal", row["Subtotal"]), P("@DiscountAmount", row["DiscountAmount"]), P("@TotalAmount", row["TotalAmount"]), P("@CreatedAt", row["CreatedAt"]), P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId));
                }
                result[ticket] = Convert.ToInt32(cloudId);
            }
            return result;
        }

        private static void SyncPayments(SqlConnection local, SqlConnection cloud, SqlTransaction transaction, int companyId, int branchId, int staffId, Dictionary<string, int> orders)
        {
            var payments = LocalQuery(local, "SELECT PaymentId, PrintOrderId, TicketNumber, InvoiceTotal, AmountPaid, PaymentMethod, CreatedAt FROM PaymentTransactions ORDER BY PaymentId");
            foreach (DataRow row in payments.Rows)
            {
                var ticket = row["TicketNumber"].ToString();
                if (!orders.ContainsKey(ticket)) continue;
                var exists = Scalar(cloud, transaction, "SELECT TOP 1 PaymentTransactionId FROM PaymentTransactions WHERE CompanyId=@CompanyId AND PrintOrderId=@PrintOrderId AND TransactionType='Payment' AND Amount=@Amount", P("@CompanyId", companyId), P("@PrintOrderId", orders[ticket]), P("@Amount", row["AmountPaid"]));
                if (exists != null && exists != DBNull.Value) continue;
                Execute(cloud, transaction, "INSERT INTO PaymentTransactions (BranchId, PrintOrderId, ProcessedByStaffId, Amount, PaymentMethod, TransactionType, IsApproved, ApprovedByManagerId, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) VALUES (@BranchId,@PrintOrderId,@ProcessedByStaffId,@Amount,@PaymentMethod,'Payment',1,NULL,@SyncId,@CompanyId,@CreatedAt,GETDATE(),1,0)", P("@BranchId", branchId), P("@PrintOrderId", orders[ticket]), P("@ProcessedByStaffId", staffId), P("@Amount", row["AmountPaid"]), P("@PaymentMethod", row["PaymentMethod"]), P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId), P("@CreatedAt", row["CreatedAt"]));
            }
        }

        private static void SyncFeedback(SqlConnection local, SqlConnection cloud, SqlTransaction transaction, int companyId, int branchId, int staffId, Dictionary<int, int> clients, Dictionary<string, int> orders)
        {
            var feedback = LocalQuery(local, "SELECT FeedbackId, ClientId, TicketNumber, Type, Message, ResolutionStatus, CreatedAt FROM FeedbackComplaints ORDER BY FeedbackId");
            foreach (DataRow row in feedback.Rows)
            {
                var clientId = Convert.ToInt32(row["ClientId"]);
                if (!clients.ContainsKey(clientId)) continue;
                var ticket = row["TicketNumber"].ToString();
                var printOrder = orders.ContainsKey(ticket) ? (object)orders[ticket] : DBNull.Value;
                var exists = Scalar(cloud, transaction, "SELECT TOP 1 FeedbackComplaintId FROM FeedbackComplaints WHERE CompanyId=@CompanyId AND ClientId=@ClientId AND Message=@Message AND CreatedAt=@CreatedAt", P("@CompanyId", companyId), P("@ClientId", clients[clientId]), P("@Message", row["Message"]), P("@CreatedAt", row["CreatedAt"]));
                if (exists != null && exists != DBNull.Value) continue;
                Execute(cloud, transaction, "INSERT INTO FeedbackComplaints (BranchId, ClientId, PrintOrderId, LoggedByStaffId, Type, Message, ResolutionStatus, SyncId, CompanyId, CreatedAt, UpdatedAt, IsSynced, IsDeleted) VALUES (@BranchId,@ClientId,@PrintOrderId,@LoggedByStaffId,@Type,@Message,@ResolutionStatus,@SyncId,@CompanyId,@CreatedAt,GETDATE(),1,0)", P("@BranchId", branchId), P("@ClientId", clients[clientId]), P("@PrintOrderId", printOrder), P("@LoggedByStaffId", staffId), P("@Type", row["Type"]), P("@Message", row["Message"]), P("@ResolutionStatus", row["ResolutionStatus"]), P("@SyncId", Guid.NewGuid()), P("@CompanyId", companyId), P("@CreatedAt", row["CreatedAt"]));
            }
        }

        private static DataTable LocalQuery(SqlConnection connection, string sql)
        {
            using (var command = new SqlCommand(sql, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private static object Scalar(SqlConnection connection, SqlTransaction transaction, string sql, params SqlParameter[] parameters)
        {
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddRange(parameters);
                return command.ExecuteScalar();
            }
        }

        private static void Execute(SqlConnection connection, SqlTransaction transaction, string sql, params SqlParameter[] parameters)
        {
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddRange(parameters);
                command.ExecuteNonQuery();
            }
        }

        private static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }
    }
}
