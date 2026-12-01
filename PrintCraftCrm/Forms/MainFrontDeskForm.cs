using System.Data;

namespace PrintCraftCrm.Forms
{
    public sealed class MainFrontDeskForm : RoleWorkspaceForm
    {
        public MainFrontDeskForm(DataRow user) : base(user, "Front Desk") { }
        public MainFrontDeskForm(string staffName) : base(staffName, "frontdesk", "Front Desk") { }
    }
}
