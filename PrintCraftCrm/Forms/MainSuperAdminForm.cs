using System.Data;

namespace PrintCraftCrm.Forms
{
    public sealed class MainSuperAdminForm : RoleWorkspaceForm
    {
        public MainSuperAdminForm(DataRow user) : base(user, "Super Admin") { }
    }
}
