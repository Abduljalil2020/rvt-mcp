using System;
using System.Globalization;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RvtMcp.Plugin.Handlers
{
    public class MoveViewportHandler : IRevitCommand
    {
        public string Name => "move_viewport";
        public string Description => "Move one viewport so that a chosen point of it lands on an exact sheet position in millimetres.";
        public string ParametersSchema => @"{
  ""type"": ""object"",
  ""required"": [""viewport_id"", ""x_mm"", ""y_mm""],
  ""properties"": {
    ""viewport_id"": { ""type"": ""integer"" },
    ""x_mm"": { ""type"": ""number"" },
    ""y_mm"": { ""type"": ""number"" },
    ""anchor"": { ""type"": ""string"", ""enum"": [""center"", ""top_left"", ""top_right"", ""bottom_left"", ""bottom_right""], ""default"": ""center"" },
    ""dry_run"": { ""type"": ""boolean"", ""default"": false }
  }
}";

        // Same read-back tolerance as align_viewports.
        private const double VerifyToleranceMm = 0.01;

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

            var id = request.Value<long?>("viewport_id");
            var xMm = request.Value<double?>("x_mm");
            var yMm = request.Value<double?>("y_mm");
            if (!id.HasValue || !xMm.HasValue || !yMm.HasValue)
                return CommandResult.Fail("viewport_id, x_mm and y_mm are required.");
            if (!IsFinite(xMm.Value) || !IsFinite(yMm.Value))
                return CommandResult.Fail("x_mm and y_mm must be finite numbers.");
            var anchorText = request.Value<string>("anchor") ?? "center";
            if (!ViewportLayoutMath.TryParseAnchor(anchorText, out var anchor))
                return CommandResult.Fail("anchor must be one of: center, top_left, top_right, bottom_left, bottom_right.");
            var dryRun = request.Value<bool?>("dry_run") ?? false;

            if (!RevitCompat.CanRepresentElementId(id.Value))
                return CommandResult.Fail(RevitCompat.ElementIdRangeError(id.Value));
            var viewport = doc.GetElement(RevitCompat.ToElementId(id.Value)) as Viewport;
            if (viewport == null)
                return CommandResult.Fail("viewport_id " + id.Value + " is not a viewport. Read viewport ids with revit_get_viewport_geometry.");

            var before = ViewportSheetSupport.Read(doc, viewport);
            if (before.Pinned)
                return CommandResult.Fail("Viewport " + id.Value + " is pinned. Unpin it in Revit first. Nothing was changed.");
            if (before.SavedPosition != null)
                return CommandResult.Fail("Viewport " + id.Value + " is bound to saved position '" + before.SavedPosition
                    + "', and Revit puts it back there. Clear the saved position in Revit first. Nothing was changed.");
            // A rotated or perspective viewport has no readable rectangle, but its box centre is still exact.
            if (!before.Used.HasValue && anchor != ViewportAnchor.Center)
                return CommandResult.Fail("Viewport " + id.Value + " has no usable rectangle (" + string.Join(", ", before.Warnings)
                    + "), so only anchor 'center' can be used. Nothing was changed.");

            var from = AnchorPoint(before, anchor);
            var dx = xMm.Value / ViewportSheetSupport.FeetToMm - from.X;
            var dy = yMm.Value / ViewportSheetSupport.FeetToMm - from.Y;

            var after = before;
            double errorMm = 0;
            if (!dryRun)
            {
                using (var tx = new Transaction(doc, "Abduljalil MCP: move viewport"))
                {
                    tx.Start();
                    try
                    {
                        var center = viewport.GetBoxCenter();
                        viewport.SetBoxCenter(new XYZ(center.X + dx, center.Y + dy, center.Z));
                        if (tx.Commit() != TransactionStatus.Committed)
                            return CommandResult.Fail("Revit did not commit the transaction; model changes were not confirmed.");
                    }
                    catch (Exception ex)
                    {
                        if (tx.HasStarted()) tx.RollBack();
                        return CommandResult.Fail("Could not move the viewport; nothing was changed: " + ex.Message);
                    }
                }

                after = ViewportSheetSupport.Read(doc, viewport);
                var landed = AnchorPoint(after, anchor);
                errorMm = Math.Max(Math.Abs(landed.X * ViewportSheetSupport.FeetToMm - xMm.Value),
                    Math.Abs(landed.Y * ViewportSheetSupport.FeetToMm - yMm.Value));
                if (errorMm > VerifyToleranceMm)
                    return CommandResult.Fail("Revit did not keep the viewport at the requested point (it is "
                        + Math.Round(errorMm, 3).ToString(CultureInfo.InvariantCulture) + " mm off). Check the sheet, and use Revit Undo if the new position is wrong.");
            }

            var end = AnchorPoint(after, anchor);
            return CommandResult.Ok(new
            {
                dry_run = dryRun,
                moved = !dryRun,
                viewport_id = id.Value,
                view_id = before.ViewId,
                view_name = before.ViewName,
                anchor = anchorText.Trim().ToLowerInvariant(),
                anchor_source = before.Used.HasValue ? before.RectSource : "box_center",
                units = "mm",
                coordinate_frame = ViewportSheetSupport.CoordinateFrame,
                delta_sheet_mm = new { x = ViewportSheetSupport.Mm(dx), y = ViewportSheetSupport.Mm(dy) },
                from_sheet_mm = new { x = ViewportSheetSupport.Mm(from.X), y = ViewportSheetSupport.Mm(from.Y) },
                to_sheet_mm = dryRun ? new { x = xMm.Value, y = yMm.Value } : new { x = ViewportSheetSupport.Mm(end.X), y = ViewportSheetSupport.Mm(end.Y) },
                rect_after_sheet_mm = ViewportSheetSupport.RectDto(dryRun ? before.Used?.Translated(dx, dy) : after.Used),
                warnings = after.Warnings
            });
        }

        private static (double X, double Y) AnchorPoint(ViewportSnapshot snapshot, ViewportAnchor anchor)
            => snapshot.Used.HasValue
                ? ViewportLayoutMath.AnchorPoint(snapshot.Used.Value, anchor)
                : (snapshot.BoxCenterX, snapshot.BoxCenterY);

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
