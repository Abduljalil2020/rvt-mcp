namespace RvtMcp.Plugin.Handlers
{
    /// <summary>Which views take a callout, and of which view family (ViewSection.CreateCallout). API-free, shared with unit tests.</summary>
    public static class CalloutViewRules
    {
        /// <param name="parentViewType">Revit ViewType name.</param>
        public static bool SupportsCallouts(string parentViewType)
        {
            switch (parentViewType)
            {
                case "FloorPlan":
                case "CeilingPlan":
                case "EngineeringPlan":
                case "Section":
                case "Elevation":
                case "Detail":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The parent's own family always works; Detail works everywhere except in a ceiling plan.</summary>
        public static bool TypeAllowed(string parentFamily, string calloutFamily)
            => parentFamily == calloutFamily || (calloutFamily == "Detail" && parentFamily != "CeilingPlan");
    }
}
