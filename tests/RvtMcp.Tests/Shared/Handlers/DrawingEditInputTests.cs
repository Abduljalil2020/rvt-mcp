using Newtonsoft.Json.Linq;
using RvtMcp.Plugin.Handlers;
using Xunit;

namespace RvtMcp.Tests
{
    /// <summary>Input rules of move_tags, move_viewport, set_grid_bubble_elbow, create_callout_view and the schedule number format.</summary>
    public class DrawingEditInputTests
    {
        [Fact]
        public void Tag_moves_read_offsets_positions_and_leader_points()
        {
            var moves = JArray.Parse("[{'tag_id':1,'dx_mm':600},{'tag_id':2,'x_mm':10,'y_mm':20,'leader':true,'elbow':{'x_mm':5}}]");
            Assert.Null(TagMoveRequest.ParseAll(moves, out var parsed));
            Assert.Equal(600, parsed[0].Dx);
            Assert.Equal(0, parsed[0].Dy);
            Assert.Null(parsed[0].Head);
            Assert.Null(parsed[1].Dx);
            Assert.Equal(20, parsed[1].Head.Y);
            Assert.Null(parsed[1].Head.Z);
            Assert.True(parsed[1].Leader);
            Assert.Equal(5, parsed[1].Elbow.X);
        }

        [Theory]
        [InlineData("[]", "non-empty array")]
        [InlineData("[{'dx_mm':5}]", "tag_id must be an integer")]
        [InlineData("[{'tag_id':1}]", "nothing to change")]
        [InlineData("[{'tag_id':1,'dx':5}]", "unknown keys (dx)")]
        [InlineData("[{'tag_id':1,'dx_mm':5,'x_mm':5}]", "not both")]
        [InlineData("[{'tag_id':1,'dx_mm':'5'}]", "dx_mm must be a number")]
        [InlineData("[{'tag_id':1,'leader':false,'elbow':{'x_mm':1}}]", "leader=false")]
        [InlineData("[{'tag_id':1,'elbow':{}}]", "elbow is empty")]
        [InlineData("[{'tag_id':1,'dx_mm':5},{'tag_id':1,'dx_mm':6}]", "moves[1]: tag_id 1 is listed twice")]
        public void One_bad_tag_move_refuses_the_whole_list(string json, string reason)
        {
            Assert.Contains(reason, TagMoveRequest.ParseAll(JArray.Parse(json), out var parsed));
            Assert.Null(parsed);
        }

        [Theory]
        [InlineData(500, 3900, 600, 2200)]
        [InlineData(0, 80, 40, 40)]
        public void Tag_heights_to_try_are_inside_the_room(double bottom, double top, double first, double second)
        {
            Assert.Equal(new[] { first, second }, TagMoveRequest.HeightsInside(bottom, top));
        }

        [Theory]
        [InlineData("center", 20, 15)]
        [InlineData("TOP_LEFT", 10, 20)]
        [InlineData("top_right", 30, 20)]
        [InlineData("bottom_left", 10, 10)]
        [InlineData("bottom_right", 30, 10)]
        public void Viewport_anchor_picks_the_right_corner(string text, double x, double y)
        {
            Assert.True(ViewportLayoutMath.TryParseAnchor(text, out var anchor));
            Assert.Equal((x, y), ViewportLayoutMath.AnchorPoint(new SheetRect(10, 10, 30, 20), anchor));
        }

        [Fact]
        public void Unknown_viewport_anchor_is_refused() => Assert.False(ViewportLayoutMath.TryParseAnchor("middle", out _));

        [Theory]
        [InlineData(3, 10, 3, 10)]
        [InlineData(0, 10, 5, 10)]
        [InlineData(12, 10, 5, 10)]
        [InlineData(-1, -2, 4, 8)]
        public void Elbow_always_lies_between_the_line_and_the_bubble(double elbow, double end, double expectedElbow, double expectedEnd)
        {
            var result = DatumElbowMath.Along(elbow, end, 4);
            Assert.Equal(expectedElbow, result.ElbowAlong, 9);
            Assert.Equal(expectedEnd, result.EndAlong, 9);
        }

        [Theory]
        [InlineData(1, 0, 1)]
        [InlineData(-1, 0, -1)]
        [InlineData(0, -1, -1)]
        [InlineData(0.1, 0.9, 1)]
        public void Positive_bubble_shift_is_right_or_up(double right, double up, int sign)
            => Assert.Equal(sign, DatumElbowMath.PositiveSign(right, up));

        [Theory]
        [InlineData("FloorPlan", "FloorPlan", true)]
        [InlineData("StructuralPlan", "Detail", true)]
        [InlineData("StructuralPlan", "FloorPlan", false)]
        [InlineData("FloorPlan", "Section", false)]
        [InlineData("CeilingPlan", "Detail", false)]
        [InlineData("CeilingPlan", "CeilingPlan", true)]
        public void Callout_type_must_fit_the_parent(string parent, string callout, bool allowed)
            => Assert.Equal(allowed, CalloutViewRules.TypeAllowed(parent, callout));

        [Fact]
        public void Drafting_views_and_sheets_take_no_callout()
        {
            Assert.True(CalloutViewRules.SupportsCallouts("EngineeringPlan"));
            Assert.False(CalloutViewRules.SupportsCallouts("DraftingView"));
            Assert.False(CalloutViewRules.SupportsCallouts("DrawingSheet"));
        }

        [Fact]
        public void Number_format_turns_decimals_into_an_exact_step()
        {
            var json = JObject.Parse("{'unit':'cubicMeters','decimals':2,'symbol':'none','digitGrouping':true}");
            Assert.Null(ScheduleNumberFormatInput.Parse(json, out var format));
            Assert.Equal(0.01, format.Accuracy);
            Assert.Equal("", format.Symbol);
            Assert.True(format.DigitGrouping);
            Assert.Null(format.SuppressTrailingZeros);
            Assert.Null(ScheduleNumberFormatInput.Parse(JObject.Parse("{'decimals':0}"), out format));
            Assert.Equal(1, format.Accuracy);
        }

        [Theory]
        [InlineData("{}", "must be an object")]
        [InlineData("{'places':2}", "unknown keys (places)")]
        [InlineData("{'decimals':2,'accuracy':0.5}", "not both")]
        [InlineData("{'decimals':2.5}", "whole number")]
        [InlineData("{'accuracy':0}", "greater than zero")]
        [InlineData("{'useDefault':true,'decimals':2}", "cannot be combined")]
        [InlineData("{'digitGrouping':'yes'}", "true or false")]
        public void Bad_number_format_is_refused_with_the_reason(string json, string reason)
        {
            Assert.Contains(reason, ScheduleNumberFormatInput.Parse(JObject.Parse(json), out var format));
            Assert.Null(format);
        }

        [Theory]
        [InlineData("cubicMeters", true)]
        [InlineData("cubic meters", true)]
        [InlineData("autodesk.unit.unit:cubicMeters-1.0.1", true)]
        [InlineData("cubicFeet", false)]
        public void Units_are_matched_by_short_name_or_full_id(string name, bool matches)
            => Assert.Equal(matches, ScheduleNumberFormatInput.NamesForgeId(name, "autodesk.unit.unit:cubicMeters-1.0.1"));
    }
}
