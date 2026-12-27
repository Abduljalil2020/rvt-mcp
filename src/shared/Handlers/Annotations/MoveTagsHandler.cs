using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RvtMcp.Plugin.Handlers
{
    public class MoveTagsHandler : IRevitCommand
    {
        public string Name => "move_tags";
        public string Description => "Move existing tags, and optionally set their leader, elbow and leader end.";
        public string ParametersSchema => @"{
  ""type"": ""object"",
  ""required"": [""moves""],
  ""properties"": {
    ""moves"": {
      ""type"": ""array"", ""minItems"": 1, ""maxItems"": 200,
      ""items"": {
        ""type"": ""object"", ""required"": [""tag_id""],
        ""properties"": {
          ""tag_id"": { ""type"": ""integer"" },
          ""dx_mm"": { ""type"": ""number"" }, ""dy_mm"": { ""type"": ""number"" },
          ""x_mm"": { ""type"": ""number"" }, ""y_mm"": { ""type"": ""number"" }, ""z_mm"": { ""type"": ""number"" },
          ""leader"": { ""type"": ""boolean"" },
          ""elbow"": { ""type"": ""object"" },
          ""leader_end"": { ""type"": ""object"" }
        }
      }
    },
    ""dry_run"": { ""type"": ""boolean"", ""default"": false }
  }
}";

        private const double FeetToMm = 304.8;
        private const double VerifyToleranceMm = 0.1;

        private sealed class Plan
        {
            public TagMoveRequest Request;
            public Element Tag;
            public View View;
            public XYZ Before;
            public XYZ Target;
        }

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

            var parseError = TagMoveRequest.ParseAll(request["moves"], out var moves);
            if (parseError != null)
                return CommandResult.Fail(parseError + " Nothing was changed.");
            var dryRun = request.Value<bool?>("dry_run") ?? false;

            var plans = new List<Plan>();
            var problems = new List<string>();
            foreach (var move in moves)
            {
                var problem = TryPlan(doc, move, out var plan);
                if (problem == null) plans.Add(plan);
                else problems.Add(move.TagId + ": " + problem);
            }
            if (problems.Count > 0)
                return CommandResult.Fail("Nothing was changed. Fix or leave out these tags: " + string.Join("; ", problems) + ".");

            if (dryRun)
                return CommandResult.Ok(new
                {
                    dry_run = true,
                    moved_count = 0,
                    units = "mm",
                    tags = plans.Select(p => new { tag_id = p.Request.TagId, view_id = RevitCompat.GetId(p.View.Id), head_before_mm = Point(p.Before), head_after_mm = Point(p.Target) }).ToArray()
                });

            using (var tx = new Transaction(doc, "RvtMcp: move tags"))
            {
                tx.Start();
                var current = moves[0].TagId;
                try
                {
                    foreach (var plan in plans)
                    {
                        current = plan.Request.TagId;
                        Apply(plan);
                    }
                    if (tx.Commit() != TransactionStatus.Committed)
                        return CommandResult.Fail("Revit did not commit the transaction; model changes were not confirmed.");
                }
                catch (Exception ex)
                {
                    if (tx.HasStarted()) tx.RollBack();
                    return CommandResult.Fail("Tag " + current + " could not be changed, so nothing was changed: " + ex.Message);
                }
            }

            // Judged on what Revit holds after regeneration, not on the values that were sent.
            var notHeld = new List<long>();
            var tags = new List<object>();
            foreach (var plan in plans)
            {
                var after = Head(plan.Tag);
                var held = after.DistanceTo(plan.Target) * FeetToMm <= VerifyToleranceMm;
                if (!held) notHeld.Add(plan.Request.TagId);
                tags.Add(new
                {
                    tag_id = plan.Request.TagId,
                    view_id = RevitCompat.GetId(plan.View.Id),
                    head_before_mm = Point(plan.Before),
                    head_after_mm = Point(after),
                    leader = HasLeader(plan.Tag),
                    at_requested_position = held
                });
            }
            return CommandResult.Ok(new
            {
                dry_run = false,
                moved_count = plans.Count - notHeld.Count,
                units = "mm",
                tags = tags.ToArray(),
                not_at_requested_position = notHeld.ToArray(),
                note = notHeld.Count == 0 ? null
                    : "Revit placed these tags somewhere else, for example on the tag's own plane or alignment. Check them in the view, or use Revit Undo."
            });
        }

        private static string TryPlan(Document doc, TagMoveRequest move, out Plan plan)
        {
            plan = null;
            if (!RevitCompat.CanRepresentElementId(move.TagId)) return RevitCompat.ElementIdRangeError(move.TagId);
            var tag = doc.GetElement(RevitCompat.ToElementId(move.TagId));
            if (tag == null) return "not found";
            if (!(tag is IndependentTag) && !(tag is SpatialElementTag)) return "is not a tag (" + (tag.Category?.Name ?? tag.GetType().Name) + ")";
            if (tag.Pinned) return "is pinned; unpin it in Revit first";
            var view = doc.GetElement(tag.OwnerViewId) as View;
            if (view == null) return "has no owner view";

            var before = Head(tag);
            var target = before;
            if (move.Dx.HasValue)
                target = before + view.RightDirection * (move.Dx.Value / FeetToMm) + view.UpDirection * (move.Dy.Value / FeetToMm);
            else if (move.Head != null)
                target = Merge(before, move.Head);
            plan = new Plan { Request = move, Tag = tag, View = view, Before = before, Target = target };
            return null;
        }

        private static void Apply(Plan plan)
        {
            var move = plan.Request;
            // The leader comes first: a room tag may leave its room only with a leader.
            if (plan.Tag is IndependentTag tag)
            {
                if (move.Leader.HasValue && tag.HasLeader != move.Leader.Value) tag.HasLeader = move.Leader.Value;
                if (!plan.Target.IsAlmostEqualTo(plan.Before)) tag.TagHeadPosition = plan.Target;
                if (move.LeaderEnd == null && move.Elbow == null) return;
                if (!tag.HasLeader) throw new InvalidOperationException("The tag has no leader; add leader=true.");
                if (move.LeaderEnd != null && tag.LeaderEndCondition != LeaderEndCondition.Free)
                {
                    if (!tag.CanLeaderEndConditionBeAssigned(LeaderEndCondition.Free))
                        throw new InvalidOperationException("This tag's leader end cannot be moved.");
                    tag.LeaderEndCondition = LeaderEndCondition.Free;
                }
                plan.Tag.Document.Regenerate();
                foreach (var reference in tag.GetTaggedReferences())
                {
                    if (move.LeaderEnd != null)
                        tag.SetLeaderEnd(reference, Merge(tag.GetLeaderEnd(reference), move.LeaderEnd));
                    if (move.Elbow != null)
                        tag.SetLeaderElbow(reference, Merge(tag.HasLeaderElbow(reference) ? tag.GetLeaderElbow(reference) : plan.Target, move.Elbow));
                }
                return;
            }

            var spatial = (SpatialElementTag)plan.Tag;
            if (move.Leader.HasValue && spatial.HasLeader != move.Leader.Value) spatial.HasLeader = move.Leader.Value;
            if (!plan.Target.IsAlmostEqualTo(plan.Before)) spatial.TagHeadPosition = plan.Target;
            if (move.LeaderEnd == null && move.Elbow == null) return;
            if (!spatial.HasLeader) throw new InvalidOperationException("The tag has no leader; add leader=true.");
            if (move.LeaderEnd != null) spatial.LeaderEnd = Merge(spatial.LeaderEnd, move.LeaderEnd);
            if (move.Elbow != null) spatial.LeaderElbow = Merge(spatial.HasElbow ? spatial.LeaderElbow : plan.Target, move.Elbow);
        }

        private static XYZ Head(Element tag)
            => tag is IndependentTag independent ? independent.TagHeadPosition : ((SpatialElementTag)tag).TagHeadPosition;

        private static bool HasLeader(Element tag)
            => tag is IndependentTag independent ? independent.HasLeader : ((SpatialElementTag)tag).HasLeader;

        private static XYZ Merge(XYZ current, TagPointMm point)
            => new XYZ(
                point.X.HasValue ? point.X.Value / FeetToMm : current.X,
                point.Y.HasValue ? point.Y.Value / FeetToMm : current.Y,
                point.Z.HasValue ? point.Z.Value / FeetToMm : current.Z);

        private static object Point(XYZ p)
            => new { x = Math.Round(p.X * FeetToMm, 1), y = Math.Round(p.Y * FeetToMm, 1), z = Math.Round(p.Z * FeetToMm, 1) };
    }
}
