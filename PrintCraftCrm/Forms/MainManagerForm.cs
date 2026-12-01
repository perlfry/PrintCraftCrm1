using System.Data;

namespace PrintCraftCrm.Forms
{
    public sealed class MainManagerForm : RoleWorkspaceForm
    {
        public MainManagerForm(DataRow user) : base(user, "Manager") { }
    }
}
