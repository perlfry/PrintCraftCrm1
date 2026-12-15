using System;

namespace PrintCraftCrm.Data
{
    public static class SubscriptionFeatureGate
    {
        private static string currentPlanName = "Starter";

        public static string CurrentPlanName { get { return currentPlanName; } }
        public static bool CanUseActions { get { return IsGrowthOrEnterprise; } }
        public static bool CanUseBusinessIntelligence { get { return IsGrowthOrEnterprise; } }
        public static bool CanUseBranching { get { return string.Equals(currentPlanName, "Enterprise", StringComparison.OrdinalIgnoreCase); } }

        private static bool IsGrowthOrEnterprise
        {
            get
            {
                return string.Equals(currentPlanName, "Growth", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(currentPlanName, "Enterprise", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void Initialize(string planName)
        {
            if (string.Equals(planName, "Growth", StringComparison.OrdinalIgnoreCase)) currentPlanName = "Growth";
            else if (string.Equals(planName, "Enterprise", StringComparison.OrdinalIgnoreCase)) currentPlanName = "Enterprise";
            else currentPlanName = "Starter";
        }
    }
}
