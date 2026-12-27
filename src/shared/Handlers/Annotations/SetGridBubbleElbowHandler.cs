using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RvtMcp.Plugin.Handlers
{
    public class SetGridBubbleElbowHandler : IRevitCommand
    {
        public string Name => "set_grid_bubble_elbow";
        public string Description => "Shift a grid or level bubble sideways in one view by adding or adjusting its elbow.";
        public string ParametersSchema => @"{
  ""type"": ""object"",
  ""required"": [""offset_mm""],
  ""properties"": {
    ""grid_id"": { ""type"": ""integer"" },
    ""grid_name"": { ""type"": ""string"" },
    ""view_id"": { ""type"": ""integer"" },
    ""end"": { ""type"": ""string"", ""enum"": [""visible"", ""end0"", ""end1""], ""default"": ""visible"" },
    ""offset_mm"": { ""type"": ""number"" }
  }
}";

        private const double FeetToMm = 304.8;
        private const double MaxOffsetMm = 200;
        private const int MaxSteps = 24;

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

            var offsetMm = request.Value<double?>("offset_mm");
            if (!offsetMm.HasValue || double.IsNaN(offsetMm.Value) || Math.Abs(offsetMm.Value) > MaxOffsetMm)
                return CommandResult.Fail("offset_mm is required: how far the bubble moves on paper, from -200 to 200 mm. Positive is right, or up for a line drawn left to right; 0 puts it back in line.");

            var datum = ResolveDatum(doc, request, out var error);
            if (datum == null) return CommandResult.Fail(error);

            var viewId = request.Value<long?>("view_id");
            if (viewId.HasValue && !RevitCompat.CanRepresentElementId(viewId.Value))
                return CommandResult.Fail(RevitCompat.ElementIdRangeError(viewId.Value));
            var view = viewId.HasValue ? doc.GetElement(RevitCompat.ToElementId(viewId.Value)) as View : doc.ActiveView;
            if (view == null) return CommandResult.Fail("view_id is not a view, or there is no active view.");
            if (view.IsTemplate || view is ViewSheet || view is ViewSchedule || view is View3D)
                return CommandResult.Fail("Grid bubbles can be shifted in a plan, section or elevation, not in '" + view.Name + "' (" + view.ViewType + ").");

            var endText = (request.Value<string>("end") ?? "visible").Trim().ToLowerInvariant();
            List<DatumEnds> ends;
            try
            {
                switch (endText)
                {
                    case "visible":
                        ends = new[] { DatumEnds.End0, DatumEnds.End1 }
                            .Where(e => datum.HasBubbleInView(e, view) && datum.IsBubbleVisibleInView(e, view)).ToList();
                        break;
                    case "end0": ends = new List<DatumEnds> { DatumEnds.End0 }; break;
                    case "end1": ends = new List<DatumEnds> { DatumEnds.End1 }; break;
                    default: return CommandResult.Fail("end must be one of: visible, end0, end1.");
                }
                if (ends.Count == 0 || ends.Any(e => !datum.IsBubbleVisibleInView(e, view)))
                    return CommandResult.Fail("'" + datum.Name + "' shows no bubble at " + (endText == "visible" ? "either end" : endText) + " in '" + view.Name + "'.");
            }
            catch (Exception ex)
            {
                return CommandResult.Fail("'" + datum.Name + "' is not shown in '" + view.Name + "': " + ex.Message);
            }

            var results = new List<object>();
            using (var tx = new Transaction(doc, "Abduljalil MCP: grid bubble elbow"))
            {
                tx.Start();
                try
                {
                    foreach (var end in ends)
                        results.Add(Shift(doc, datum, view, end, offsetMm.Value));
                    if (tx.Commit() != TransactionStatus.Committed)
                        return CommandResult.Fail("Revit did not commit the transaction; model changes were not confirmed.");
                }
                catch (Exception ex)
                {
                    if (tx.HasStarted()) tx.RollBack();
                    return CommandResult.Fail("The bubble of '" + datum.Name + "' could not be shifted; nothing was changed: " + ex.Message);
                }
            }

            return CommandResult.Ok(new
            {
                grid_id = RevitCompat.GetId(datum.Id),
                name = datum.Name,
                view_id = RevitCompat.GetId(view.Id),
                view_name = view.Name,
                offset_paper_mm = offsetMm.Value,
                offset_model_mm = Math.Round(offsetMm.Value * view.Scale, 1),
                bubbles = results.ToArray()
            });
        }

        private static object Shift(Document doc, DatumPlane datum, View view, DatumEnds end, double offsetMm)
        {
            var leader = datum.GetLeader(end, view);
            var added = leader == null;
            if (added)
            {
                datum.AddLeader(end, view);
                doc.Regenerate();
                leader = datum.GetLeader(end, view);
                if (leader == null) throw new InvalidOperationException("Revit did not add an elbow.");
            }

            var outward = OutwardDirection(datum, view, end);
            var side = view.ViewDirection.CrossProduct(outward).Normalize();
            side = side * DatumElbowMath.PositiveSign(side.DotProduct(view.RightDirection), side.DotProduct(view.UpDirection));

            var target = offsetMm * view.Scale / FeetToMm;
            var tolerance = Math.Max(0.5, view.Scale * 0.05) / FeetToMm;
            var linePoint = LineEnd(datum, view, end);

            // Revit accepts an elbow only between the leader's two points, and works out the bubble's own point from
            // the elbow. A large shift, or one to the other side, can therefore need several accepted steps.
            for (var i = 0; i < MaxSteps && Math.Abs(target - Sideways(leader, linePoint, side)) > tolerance; i++)
            {
                var from = Sideways(leader, linePoint, side);
                var accepted = false;
                for (var step = target - from; !accepted && Math.Abs(step) > tolerance / 2; step /= 2)
                    accepted = TrySet(datum, view, end, linePoint, outward, side, from + step);
                if (!accepted) break;
                doc.Regenerate();
                leader = datum.GetLeader(end, view);
            }

            if (Math.Abs(target - Sideways(leader, linePoint, side)) > tolerance)
                throw new InvalidOperationException("Revit does not allow this shift for the bubble. Try a smaller offset_mm.");
            return new
            {
                end = end == DatumEnds.End0 ? "end0" : "end1",
                elbow_added = added,
                elbow_mm = Point(leader.Elbow),
                bubble_mm = Point(BubbleIsAnchor(leader, linePoint, outward) ? leader.Anchor : leader.End)
            };
        }

        private static bool TrySet(DatumPlane datum, View view, DatumEnds end, XYZ linePoint, XYZ outward, XYZ side, double sideways)
        {
            // GetLeader returns a copy, so a refused attempt leaves the datum as it was.
            var leader = datum.GetLeader(end, view);
            var bubbleIsAnchor = BubbleIsAnchor(leader, linePoint, outward);
            var start = bubbleIsAnchor ? leader.End : leader.Anchor;
            var bubble = bubbleIsAnchor ? leader.Anchor : leader.End;
            var onLine = start - side * (start - linePoint).DotProduct(side);
            var along = DatumElbowMath.Along((leader.Elbow - onLine).DotProduct(outward), (bubble - onLine).DotProduct(outward), sideways);
            try
            {
                leader.Elbow = onLine + outward * along.ElbowAlong + side * sideways;
                if (!bubbleIsAnchor) leader.End = onLine + outward * along.EndAlong + side * sideways;
                if (!datum.IsLeaderValid(end, view, leader)) return false;
                datum.SetLeader(end, view, leader);
                return true;
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                return false;
            }
        }

        /// <summary>
        /// Revit documents the leader's End as the point on the datum line and its Anchor as the annotation side.
        /// The bubble is the point further out along the line, which holds even if a datum reports them the other way.
        /// </summary>
        private static bool BubbleIsAnchor(Leader leader, XYZ linePoint, XYZ outward)
            => (leader.Anchor - linePoint).DotProduct(outward) >= (leader.End - linePoint).DotProduct(outward);

        private static double Sideways(Leader leader, XYZ linePoint, XYZ side)
            => (leader.Elbow - linePoint).DotProduct(side);

        private static XYZ LineEnd(DatumPlane datum, View view, DatumEnds end)
        {
            var curve = CurveAt(datum, view, end);
            return curve.GetEndPoint(end == DatumEnds.End0 ? 0 : 1);
        }

        private static XYZ OutwardDirection(DatumPlane datum, View view, DatumEnds end)
        {
            var curve = CurveAt(datum, view, end);
            var tangent = curve.ComputeDerivatives(end == DatumEnds.End0 ? 0 : 1, true).BasisX.Normalize();
            return end == DatumEnds.End0 ? tangent.Negate() : tangent;
        }

        private static Curve CurveAt(DatumPlane datum, View view, DatumEnds end)
        {
            var curves = datum.GetCurvesInView(datum.GetDatumExtentTypeInView(end, view), view);
            if (curves == null || curves.Count == 0) throw new InvalidOperationException("Its line is not shown in this view.");
            return end == DatumEnds.End0 ? curves[0] : curves[curves.Count - 1];
        }

        private static DatumPlane ResolveDatum(Document doc, JObject request, out string error)
        {
            error = null;
            var id = request.Value<long?>("grid_id");
            var name = request.Value<string>("grid_name")?.Trim();
            if (id.HasValue)
            {
                if (!RevitCompat.CanRepresentElementId(id.Value))
                {
                    error = RevitCompat.ElementIdRangeError(id.Value);
                    return null;
                }
                var element = doc.GetElement(RevitCompat.ToElementId(id.Value));
                if (element is Grid || element is Level) return (DatumPlane)element;
                error = "grid_id " + id.Value + " is not a grid or a level.";
                return null;
            }
            if (string.IsNullOrEmpty(name))
            {
                error = "grid_id or grid_name is required.";
                return null;
            }
            var match = new FilteredElementCollector(doc).OfClass(typeof(Grid)).Cast<DatumPlane>()
                .Concat(new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<DatumPlane>())
                .FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));
            if (match == null) error = "No grid or level named '" + name + "' was found.";
            return match;
        }

        private static object Point(XYZ p)
            => new { x = Math.Round(p.X * FeetToMm, 1), y = Math.Round(p.Y * FeetToMm, 1), z = Math.Round(p.Z * FeetToMm, 1) };
    }
}
