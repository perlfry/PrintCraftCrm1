using System.Data;

namespace PrintCraftCrm.Forms
{
    public sealed class MainProductionForm : RoleWorkspaceForm
    {
        public MainProductionForm(DataRow user) : base(user, "Production") { }
    }
}
