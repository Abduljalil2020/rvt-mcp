using System;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RvtMcp.Plugin.Handlers
{
    public class DuplicateViewHandler : IRevitCommand
    {
        public string Name => "duplicate_view";
        public string Description => "Duplicate one view: plain, with detailing, or as a dependent view.";
        public string ParametersSchema => @"{
  ""type"": ""object"",
  ""properties"": {
    ""view_id"": { ""type"": ""integer"" },
    ""view_name"": { ""type"": ""string"" },
    ""mode"": { ""type"": ""string"", ""enum"": [""duplicate"", ""with_detailing"", ""as_dependent""], ""default"": ""duplicate"" },
    ""new_name"": { ""type"": ""string"" }
  }
}";

        public CommandResult Execute(UIApplication app, string paramsJson)
        {
            var doc = app.ActiveUIDocument?.Document;
            if (doc == null)
                return CommandResult.Fail("No document is open.");

            JObject request;
            try
            {
                request = string.IsNullOrWhiteSpace(paramsJson) ? new JObject() : JObject.Parse(paramsJson);
            }
            catch (JsonException ex)
            {
                return CommandResult.Fail("Parameters must be a JSON object: " + ex.Message);
            }

            var mode = (request.Value<string>("mode") ?? "duplicate").Trim().ToLowerInvariant();
            ViewDuplicateOption option;
            switch (mode)
            {
                case "duplicate": option = ViewDuplicateOption.Duplicate; break;
                case "with_detailing": option = ViewDuplicateOption.WithDetailing; break;
                case "as_dependent": option = ViewDuplicateOption.AsDependent; break;
                default: return CommandResult.Fail("mode must be one of: duplicate, with_detailing, as_dependent.");
            }

            var source = ResolveView(doc, request, out var error);
            if (source == null)
                return CommandResult.Fail(error);
            if (source.IsTemplate)
                return CommandResult.Fail("'" + source.Name + "' is a view template. Use revit_duplicate_view_template.");
            if (source is ViewSheet)
                return CommandResult.Fail("'" + source.Name + "' is a sheet. Use revit_duplicate_sheet.");
            if (!source.CanViewBeDuplicated(option))
                return CommandResult.Fail("Revit cannot duplicate the view '" + source.Name + "' (" + source.ViewType + ") with mode '" + mode + "'."
                    + (option == ViewDuplicateOption.AsDependent ? " A dependent view cannot have dependents of its own, and schedules, legends and 3D views have none." : ""));

            var newName = request.Value<string>("new_name")?.Trim();
            if (!string.IsNullOrEmpty(newName) && NameIsTaken(doc, source, newName))
                return CommandResult.Fail("A " + source.ViewType + " view named '" + newName + "' already exists. Choose another new_name.");

            View copy;
            using (var tx = new Transaction(doc, "Abduljalil MCP: duplicate view"))
            {
                tx.Start();
                try
                {
                    copy = doc.GetElement(source.Duplicate(option)) as View;
                    if (copy == null)
                        throw new InvalidOperationException("Revit returned no new view.");
                    if (!string.IsNullOrEmpty(newName))
                        copy.Name = newName;
                    if (tx.Commit() != TransactionStatus.Committed)
                        return CommandResult.Fail("Revit did not commit the transaction; model changes were not confirmed.");
                }
                catch (Exception ex)
                {
                    if (tx.HasStarted()) tx.RollBack();
                    return CommandResult.Fail("Failed to duplicate the view; nothing was changed: " + ex.Message);
                }
            }

            return CommandResult.Ok(new
            {
                view_id = RevitCompat.GetId(copy.Id),
                name = copy.Name,
                view_type = copy.ViewType.ToString(),
                mode,
                source_view_id = RevitCompat.GetId(source.Id),
                source_view_name = source.Name,
                primary_view_id = RevitCompat.GetIdOrNull(copy.GetPrimaryViewId()),
                view_template_id = RevitCompat.GetIdOrNull(copy.ViewTemplateId)
            });
        }

        private static View ResolveView(Document doc, JObject request, out string error)
        {
            error = null;
            var id = request.Value<long?>("view_id");
            var name = request.Value<string>("view_name");
            if (id.HasValue)
            {
                if (!RevitCompat.CanRepresentElementId(id.Value))
                {
                    error = RevitCompat.ElementIdRangeError(id.Value);
                    return null;
                }
                var view = doc.GetElement(RevitCompat.ToElementId(id.Value)) as View;
                if (view == null) error = "view_id " + id.Value + " is not a view.";
                return view;
            }
            if (!string.IsNullOrWhiteSpace(name))
            {
                var matches = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
                    .Where(v => !v.IsTemplate && !(v is ViewSheet) && string.Equals(v.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (matches.Count == 1) return matches[0];
                error = matches.Count == 0
                    ? "No view named '" + name + "' was found."
                    : "More than one view is named '" + name + "' (ids " + string.Join(", ", matches.Select(v => RevitCompat.GetId(v.Id))) + "). Pass view_id.";
                return null;
            }
            if (doc.ActiveView == null) error = "No active view; pass view_id or view_name.";
            return doc.ActiveView;
        }

        // Revit keeps view names unique within a view type.
        private static bool NameIsTaken(Document doc, View source, string name)
        {
            return new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
                .Any(v => !v.IsTemplate && v.ViewType == source.ViewType && string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
