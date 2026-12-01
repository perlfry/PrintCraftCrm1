using System.Data;

namespace PrintCraftCrm.Forms
{
    public sealed class MainAdminForm : RoleWorkspaceForm
    {
        public MainAdminForm(DataRow user) : base(user, "Admin") { }
    }
}
