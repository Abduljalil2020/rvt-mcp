using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Mechanical;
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

            using (var tx = new Transaction(doc, "Abduljalil MCP: move tags"))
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
                    if (dryRun)
                    {
                        // Revit itself judges the move, so a preview never promises one that Revit refuses.
                        doc.Regenerate();
                        var preview = Results(plans, out var previewNotHeld);
                        tx.RollBack();
                        return Report(true, 0, preview, previewNotHeld);
                    }
                    if (tx.Commit() != TransactionStatus.Committed)
                        return CommandResult.Fail("Revit did not commit the transaction; model changes were not confirmed.");
                }
                catch (Exception ex)
                {
                    if (tx.HasStarted()) tx.RollBack();
                    return CommandResult.Fail("Tag " + current + " could not be changed, so nothing was changed: "
                        + (WhyRefused(ex, plans.First(p => p.Request.TagId == current)) ?? ex.Message));
                }
            }

            var tags = Results(plans, out var notHeld);
            return Report(false, plans.Count - notHeld.Count, tags, notHeld);
        }

        // Judged on what Revit holds after regeneration, not on the values that were sent.
        private static List<object> Results(List<Plan> plans, out List<long> notHeld)
        {
            notHeld = new List<long>();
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
            return tags;
        }

        private static CommandResult Report(bool dryRun, int movedCount, List<object> tags, List<long> notHeld)
            => CommandResult.Ok(new
            {
                dry_run = dryRun,
                moved_count = movedCount,
                units = "mm",
                tags = tags.ToArray(),
                not_at_requested_position = notHeld.ToArray(),
                note = notHeld.Count == 0 ? null
                    : dryRun ? "Revit would place these tags somewhere else, for example on the tag's own plane or alignment. Nothing was changed."
                    : "Revit placed these tags somewhere else, for example on the tag's own plane or alignment. Check them in the view, or use Revit Undo."
            });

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
            if (!plan.Target.IsAlmostEqualTo(plan.Before))
            {
                // Only a head without a leader has to stay inside its room or space.
                if (!spatial.HasLeader && move.Head?.Z == null) plan.Target = InsideHost(plan, plan.Target);
                spatial.TagHeadPosition = plan.Target;
            }
            if (move.LeaderEnd == null && move.Elbow == null) return;
            if (!spatial.HasLeader) throw new InvalidOperationException("The tag has no leader; add leader=true.");
            if (move.LeaderEnd != null)
            {
                var end = Merge(spatial.LeaderEnd, move.LeaderEnd);
                spatial.LeaderEnd = move.LeaderEnd.Z.HasValue ? end : InsideHost(plan, end);
            }
            if (move.Elbow != null) spatial.LeaderElbow = Merge(spatial.HasElbow ? spatial.LeaderElbow : plan.Target, move.Elbow);
        }

        /// <summary>
        /// Revit can store a plan tag at a height below its room's floor and then refuses to set that same height again.
        /// Height does not show in a plan, so the point is lifted into the room or space when that is all that is wrong.
        /// </summary>
        private static XYZ InsideHost(Plan plan, XYZ point)
        {
            var host = Host(plan.Tag);
            if (host == null || Math.Abs(plan.View.ViewDirection.Z) < 0.999 || Contains(host, point)) return point;
            var box = host.get_BoundingBox(null);
            if (box == null) return point;
            foreach (var z in TagMoveRequest.HeightsInside(box.Min.Z * FeetToMm, box.Max.Z * FeetToMm))
            {
                var lifted = new XYZ(point.X, point.Y, z / FeetToMm);
                if (Contains(host, lifted)) return lifted;
            }
            return point;
        }

        /// <summary>A plain reason for a refused room or space tag; null when Revit's own message has to do.</summary>
        private static string WhyRefused(Exception ex, Plan plan)
        {
            // Every other refusal already says what is wrong.
            if (!(ex is Autodesk.Revit.Exceptions.ArgumentException)) return null;
            var host = Host(plan.Tag);
            if (host == null) return null;
            if (host.Area <= 0) return "its room or space is not enclosed, so there is no inside where Revit accepts the tag.";
            if (!(plan.Request.Leader ?? HasLeader(plan.Tag)) && !Contains(host, plan.Target))
                return "the new position is outside its room or space, which needs leader=true (or a z_mm inside the room, if z_mm was given).";
            return null;
        }

        // The room or space in this document; null for area tags, linked rooms and tags that lost their room.
        private static SpatialElement Host(Element tag)
        {
            if (!(tag is SpatialElementTag spatial) || spatial.IsTaggingLink || spatial.IsOrphaned) return null;
            return tag is RoomTag roomTag ? roomTag.Room : (SpatialElement)(tag as SpaceTag)?.Space;
        }

        private static bool Contains(SpatialElement host, XYZ point)
            => host is Room room ? room.IsPointInRoom(point) : ((Space)host).IsPointInSpace(point);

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
