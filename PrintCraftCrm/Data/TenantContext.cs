using System;
using System.Data.SqlClient;

namespace PrintCraftCrm.Data
{
    public static class TenantContext
    {
        private static string currentTenantId = "TenantA";

        public static string CurrentTenantId
        {
            get { return currentTenantId; }
            set { SetCurrentTenant(value); }
        }

        public static string CurrentTenantName
        {
            get
            {
                if (currentTenantId == "TenantA") return "Tenant A";
                if (currentTenantId == "TenantB") return "Tenant B";
                if (currentTenantId == "TenantC") return "Tenant C";
                return "Master";
            }
        }

        public static string CurrentDatabaseName
        {
            get
            {
                if (currentTenantId == "TenantB") return "tenantB_local";
                if (currentTenantId == "TenantC") return "tenantC_local";
                return "tenantA_local";
            }
        }

        public static void SetCurrentTenant(string tenantId)
        {
            if (string.IsNullOrWhiteSpace(tenantId)) throw new ArgumentException("A tenant ID is required.", "tenantId");
            switch (tenantId.Trim())
            {
                case "TenantA":
                case "TenantB":
                case "TenantC":
                case "Master":
                    currentTenantId = tenantId.Trim();
                    return;
                default:
                    throw new ArgumentOutOfRangeException("tenantId", "The tenant ID must be TenantA, TenantB, TenantC, or Master.");
            }
        }
    }

    public static class DbConnectionFactory
    {
        private const string ServerConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

        public static SqlConnection CreateConnection()
        {
            return CreateConnectionForTenant(TenantContext.CurrentDatabaseName);
        }

        public static SqlConnection CreateConnectionForTenant(string databaseName)
        {
            if (string.IsNullOrWhiteSpace(databaseName)) throw new ArgumentException("A database name is required.", "databaseName");
            if (!string.Equals(databaseName, "tenantA_local", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(databaseName, "tenantB_local", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(databaseName, "tenantC_local", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(databaseName, "PrintCraft_Local", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentOutOfRangeException("databaseName", "Only the configured PrintCraft local databases can be opened.");

            var builder = new SqlConnectionStringBuilder(ServerConnectionString)
            {
                InitialCatalog = databaseName
            };
            return new SqlConnection(builder.ConnectionString);
        }
    }
}
