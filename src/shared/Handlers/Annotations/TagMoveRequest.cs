using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace RvtMcp.Plugin.Handlers
{
    /// <summary>A model point in mm; a coordinate that was not given is null and keeps its current value.</summary>
    public sealed class TagPointMm
    {
        public double? X { get; set; }
        public double? Y { get; set; }
        public double? Z { get; set; }
    }

    /// <summary>One entry of move_tags. API-free, shared with unit tests.</summary>
    public sealed class TagMoveRequest
    {
        public const int MaxMoves = 200;
        private static readonly string[] Keys = { "tag_id", "dx_mm", "dy_mm", "x_mm", "y_mm", "z_mm", "leader", "elbow", "leader_end" };
        private static readonly string[] PointKeys = { "x_mm", "y_mm", "z_mm" };

        public long TagId { get; private set; }
        /// <summary>Offset along the view's right and up directions; null when the head is not moved by an offset.</summary>
        public double? Dx { get; private set; }
        public double? Dy { get; private set; }
        /// <summary>Absolute model position of the tag head; null when not given.</summary>
        public TagPointMm Head { get; private set; }
        public bool? Leader { get; private set; }
        public TagPointMm Elbow { get; private set; }
        public TagPointMm LeaderEnd { get; private set; }

        /// <summary>Returns an error, or null with every entry parsed. One bad entry refuses the whole list.</summary>
        public static string ParseAll(JToken token, out List<TagMoveRequest> moves)
        {
            moves = null;
            if (!(token is JArray array) || array.Count == 0)
                return "moves must be a non-empty array, e.g. [{\"tag_id\":123,\"dx_mm\":500,\"dy_mm\":0}].";
            if (array.Count > MaxMoves)
                return "moves has " + array.Count + " entries; the limit is " + MaxMoves + " per call.";

            var result = new List<TagMoveRequest>();
            var seen = new HashSet<long>();
            for (var i = 0; i < array.Count; i++)
            {
                var error = ParseOne(array[i], out var move);
                if (error != null) return "moves[" + i + "]: " + error;
                if (!seen.Add(move.TagId)) return "moves[" + i + "]: tag_id " + move.TagId + " is listed twice.";
                result.Add(move);
            }
            moves = result;
            return null;
        }

        /// <summary>Heights to try for a point that must be inside a room: just above its floor, then its middle.</summary>
        public static double[] HeightsInside(double bottomMm, double topMm)
        {
            var middle = (bottomMm + topMm) / 2;
            return new[] { System.Math.Min(bottomMm + 100, middle), middle };
        }

        private static string ParseOne(JToken token, out TagMoveRequest move)
        {
            move = null;
            if (!(token is JObject json)) return "expected an object.";
            var unknown = json.Properties().Select(p => p.Name).Where(k => !Keys.Contains(k)).ToList();
            if (unknown.Count > 0) return "unknown keys (" + string.Join(", ", unknown) + "); use " + string.Join(", ", Keys) + ".";
            if (json["tag_id"]?.Type != JTokenType.Integer) return "tag_id must be an integer.";

            var result = new TagMoveRequest { TagId = json.Value<long>("tag_id") };
            string error;
            double? dx, dy;
            if ((error = ReadNumber(json, "dx_mm", out dx)) != null || (error = ReadNumber(json, "dy_mm", out dy)) != null) return error;
            if (dx.HasValue || dy.HasValue)
            {
                result.Dx = dx ?? 0;
                result.Dy = dy ?? 0;
            }
            if ((error = ReadPoint(json, "", out var head)) != null) return error;
            if (head != null && result.Dx.HasValue) return "give an offset (dx_mm, dy_mm) or a position (x_mm, y_mm, z_mm), not both.";
            result.Head = head;

            if (json["leader"] != null)
            {
                if (json["leader"].Type != JTokenType.Boolean) return "leader must be true or false.";
                result.Leader = json.Value<bool>("leader");
            }
            foreach (var key in new[] { "elbow", "leader_end" })
            {
                if (json[key] == null) continue;
                if (!(json[key] is JObject point)) return key + " must be an object with x_mm, y_mm and optionally z_mm.";
                var extra = point.Properties().Select(p => p.Name).Where(k => !PointKeys.Contains(k)).ToList();
                if (extra.Count > 0) return key + " has unknown keys (" + string.Join(", ", extra) + ").";
                if ((error = ReadPoint(point, key + ".", out var parsed)) != null) return error;
                if (parsed == null) return key + " is empty.";
                if (key == "elbow") result.Elbow = parsed; else result.LeaderEnd = parsed;
            }
            if (result.Leader == false && (result.Elbow != null || result.LeaderEnd != null))
                return "leader=false cannot be combined with elbow or leader_end.";
            if (!result.Dx.HasValue && head == null && !result.Leader.HasValue && result.Elbow == null && result.LeaderEnd == null)
                return "nothing to change; give an offset, a position, leader, elbow or leader_end.";

            move = result;
            return null;
        }

        private static string ReadPoint(JObject json, string prefix, out TagPointMm point)
        {
            point = null;
            double? x, y, z;
            string error;
            if ((error = ReadNumber(json, "x_mm", out x)) != null
                || (error = ReadNumber(json, "y_mm", out y)) != null
                || (error = ReadNumber(json, "z_mm", out z)) != null) return prefix + error;
            if (x.HasValue || y.HasValue || z.HasValue)
                point = new TagPointMm { X = x, Y = y, Z = z };
            return null;
        }

        private static string ReadNumber(JObject json, string key, out double? value)
        {
            value = null;
            var token = json[key];
            if (token == null) return null;
            var number = token.Type == JTokenType.Integer || token.Type == JTokenType.Float ? token.Value<double>() : double.NaN;
            if (double.IsNaN(number) || double.IsInfinity(number)) return key + " must be a number (mm).";
            value = number;
            return null;
        }
    }
}
