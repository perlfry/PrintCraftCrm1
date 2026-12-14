using System;
using System.Data;
using PrintCraftCrm.Data;

namespace PrintCraftCrm.Forms
{
    public sealed class WorkspaceContext
    {
        public DataRow CurrentUser { get; private set; }
        public string StaffName { get; private set; }
        public string Username { get; private set; }
        public string Role { get; private set; }
        public int StaffUserId { get; private set; }
        public int BranchId { get; private set; }
        public string BranchName { get; private set; }
        public FrontDeskRepository Repository { get; private set; }
        public Action<string> NavigateToModule { get; private set; }

        public WorkspaceContext(DataRow currentUser, string staffName, string username, string role, int staffUserId, int branchId, string branchName, FrontDeskRepository repository, Action<string> navigateToModule)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            if (navigateToModule == null) throw new ArgumentNullException("navigateToModule");

            CurrentUser = currentUser;
            StaffName = staffName ?? string.Empty;
            Username = username ?? string.Empty;
            Role = role ?? string.Empty;
            StaffUserId = staffUserId;
            BranchId = branchId;
            BranchName = branchName ?? string.Empty;
            Repository = repository;
            NavigateToModule = navigateToModule;
        }
    }
}
