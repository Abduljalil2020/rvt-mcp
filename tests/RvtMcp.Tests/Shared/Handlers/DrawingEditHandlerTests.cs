using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace RvtMcp.Tests;

/// <summary>
/// Runs set_grid_bubble_elbow and the schedule number format against a small stand-in for the Revit API. The leader
/// follows Revit's documented rules: its End is on the datum line, its Elbow lies between End and Anchor, and the
/// bubble side is worked out from the elbow. Real Revit behaviour still needs a check in Revit.
/// </summary>
public class DrawingEditHandlerTests
{
    private static readonly Lazy<Func<string, JObject>> Probe = new(() => HandlerProbe.Compile(Seam, new[]
    {
        "src/shared/Handlers/Annotations/SetGridBubbleElbowHandler.cs",
        "src/shared/Handlers/Annotations/DatumElbowMath.cs",
        "src/shared/Handlers/Schedules/ScheduleFieldFormat.cs",
        "src/shared/Handlers/Schedules/ScheduleNumberFormatInput.cs",
    }));

    private static JObject Shift(object request) => Probe.Value(new JObject { ["grid"] = JObject.FromObject(request) }.ToString());
    private static JObject Format(string json) => Probe.Value(new JObject { ["format"] = JObject.Parse(json) }.ToString());

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(-8)]
    [InlineData(60)]
    [InlineData(0)]
    public void Bubble_lands_on_the_requested_side_and_distance(double offset)
    {
        var result = Shift(new { grid_name = "c", offset_mm = offset });
        Assert.True(result.Value<bool>("success"), result.Value<string>("error"));
        var bubble = result["data"]!["bubbles"]!.Single();
        Assert.Equal("end1", bubble.Value<string>("end"));
        // The grid runs up at x = 1000 mm and the view scale is 1:100.
        Assert.InRange(bubble["bubble_mm"]!.Value<double>("x") - 1000, offset * 100 - 6, offset * 100 + 6);
        Assert.True(bubble["elbow_mm"]!.Value<double>("y") < bubble["bubble_mm"]!.Value<double>("y"));
    }

    [Fact]
    public void An_end_without_a_visible_bubble_is_refused()
    {
        var result = Shift(new { grid_name = "C", offset_mm = 8, end = "end0" });
        Assert.False(result.Value<bool>("success"));
        Assert.Contains("shows no bubble at end0", result.Value<string>("error"));
    }

    [Fact]
    public void Number_format_starts_from_project_units_and_keeps_what_was_not_changed()
    {
        var result = Format("{'decimals':2}");
        Assert.Null(result.Value<string>("reason"));
        Assert.Equal("cubicFeet", result["format"]!.Value<string>("unit"));
        Assert.Equal(0.01, result["format"]!.Value<double>("accuracy"));
        Assert.True(result["format"]!.Value<bool>("digitGrouping"));
    }

    [Fact]
    public void Number_format_changes_unit_and_symbol()
    {
        var result = Format("{'unit':'cubic meters','decimals':3,'symbol':'m³'}");
        Assert.Null(result.Value<string>("reason"));
        Assert.Equal("cubicMeters", result["format"]!.Value<string>("unit"));
        Assert.Equal("m³", result["format"]!.Value<string>("symbol"));
    }

    [Theory]
    [InlineData("{'unit':'millimeters'}", "Valid units: cubicFeet, cubicMeters")]
    [InlineData("{'unit':'cubicMeters','symbol':'kg'}", "or one of: m³")]
    public void Number_format_refusals_list_the_valid_choices(string json, string reason)
        => Assert.Contains(reason, Format(json).Value<string>("reason"));

    private const string Seam = """
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using RvtMcp.Plugin;
using RvtMcp.Plugin.Handlers;

public static class Probe {
 public static string Run(string scenario) {
  var json = JObject.Parse(scenario);
  if (json["grid"] != null) {
   var doc = new Document(); doc.ActiveView = new View { Document = doc };
   var app = new UIApplication { ActiveUIDocument = new UIDocument { Document = doc } };
   var r = new SetGridBubbleElbowHandler().Execute(app, json["grid"].ToString());
   return JObject.FromObject(new { success = r.Success, error = r.Error, data = r.Data }).ToString();
  }
  var field = new ScheduleField();
  var reason = ScheduleFieldFormat.Apply(field, json["format"]);
  return JObject.FromObject(new { reason, format = ScheduleFieldFormat.Read(field) }).ToString();
 }
}
namespace Autodesk.Revit.Exceptions { public class ArgumentException : Exception { public ArgumentException(string m) : base(m) { } } }
namespace Autodesk.Revit.UI {
 public class UIApplication { public UIDocument ActiveUIDocument; }
 public class UIDocument { public Document Document; }
}
namespace RvtMcp.Plugin {
 public interface IRevitCommand { }
 public class CommandResult {
  public bool Success; public string Error; public object Data;
  public static CommandResult Ok(object d) => new CommandResult { Success = true, Data = d };
  public static CommandResult Fail(string e) => new CommandResult { Error = e };
 }
 public static class RevitCompat {
  public static long GetId(ElementId id) => id.Value; public static ElementId ToElementId(long id) => new ElementId { Value = id };
  public static bool CanRepresentElementId(long id) => true; public static string ElementIdRangeError(long id) => "";
 }
}
namespace Autodesk.Revit.DB {
 public class ElementId { public long Value; }
 public class Element { public ElementId Id = new ElementId { Value = 1 }; public string Name = "C"; public Document Document; }
 public class Document {
  public View ActiveView; public Grid Grid = new Grid();
  public Element GetElement(ElementId id) => Grid; public void Regenerate() { }
  public Units GetUnits() => new Units();
 }
 public class FilteredElementCollector : IEnumerable<Element> {
  private readonly Document doc; private Type type;
  public FilteredElementCollector(Document d) { doc = d; }
  public FilteredElementCollector OfClass(Type t) { type = t; return this; }
  public IEnumerator<Element> GetEnumerator() => (type == typeof(Grid) ? new Element[] { doc.Grid } : new Element[0]).AsEnumerable().GetEnumerator();
  IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
 }
 public enum TransactionStatus { Committed, RolledBack }
 public class Transaction : IDisposable { public Transaction(Document d, string n) { } public void Start() { } public bool HasStarted() => true; public TransactionStatus Commit() => TransactionStatus.Committed; public void RollBack() { } public void Dispose() { } }
 public class XYZ {
  public double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
  public static XYZ operator +(XYZ a, XYZ b) => new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
  public static XYZ operator -(XYZ a, XYZ b) => new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
  public static XYZ operator *(XYZ a, double s) => new XYZ(a.X * s, a.Y * s, a.Z * s);
  public double DotProduct(XYZ b) => X * b.X + Y * b.Y + Z * b.Z;
  public XYZ CrossProduct(XYZ b) => new XYZ(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
  public XYZ Normalize() => this * (1 / Math.Sqrt(DotProduct(this))); public XYZ Negate() => this * -1;
 }
 public class Transform { public XYZ BasisX; }
 public class Curve { public XYZ A, B; public XYZ GetEndPoint(int i) => i == 0 ? A : B; public Transform ComputeDerivatives(double p, bool n) => new Transform { BasisX = B - A }; }
 public enum ViewType { FloorPlan }
 public class View : Element { public bool IsTemplate; public int Scale = 100; public ViewType ViewType; public XYZ RightDirection = new XYZ(1, 0, 0), UpDirection = new XYZ(0, 1, 0), ViewDirection = new XYZ(0, 0, 1); }
 public class ViewSheet : View { } public class ViewSchedule : View { } public class View3D : View { }
 public enum DatumEnds { End0, End1 } public enum DatumExtentType { Model }
 public class Leader { public XYZ End, Elbow; public XYZ Anchor { get; internal set; } }
 public class DatumPlane : Element {
  private Leader leader; private static readonly double Mm = 1 / 304.8;
  private readonly Curve curve = new Curve { A = new XYZ(1000 * Mm, 0, 0), B = new XYZ(1000 * Mm, 20000 * Mm, 0) };
  public bool HasBubbleInView(DatumEnds e, View v) => true; public bool IsBubbleVisibleInView(DatumEnds e, View v) => e == DatumEnds.End1;
  public DatumExtentType GetDatumExtentTypeInView(DatumEnds e, View v) => DatumExtentType.Model;
  public IList<Curve> GetCurvesInView(DatumExtentType t, View v) => new[] { curve };
  public Leader GetLeader(DatumEnds e, View v) => leader == null ? null : new Leader { End = leader.End, Elbow = leader.Elbow, Anchor = leader.Anchor };
  public void AddLeader(DatumEnds e, View v) { SetLeader(e, v, new Leader { End = curve.B, Elbow = curve.B + new XYZ(800 * Mm, 800 * Mm, 0) }); }
  public bool IsLeaderValid(DatumEnds e, View v, Leader l) {
   var axis = l.Anchor - l.End; var t = (l.Elbow - l.End).DotProduct(axis) / axis.DotProduct(axis);
   return Math.Abs(l.End.X - curve.B.X) < 1e-9 && t > 0 && t < 1;
  }
  public void SetLeader(DatumEnds e, View v, Leader l) { leader = new Leader { End = l.End, Elbow = l.Elbow, Anchor = new XYZ(l.Elbow.X, curve.B.Y + 2400 * Mm, 0) }; }
 }
 public class Grid : DatumPlane { } public class Level : DatumPlane { }
 public class ForgeTypeId {
  public string TypeId; public ForgeTypeId() { TypeId = ""; } public ForgeTypeId(string t) { TypeId = t; }
  public static bool operator ==(ForgeTypeId a, ForgeTypeId b) => a?.TypeId == b?.TypeId; public static bool operator !=(ForgeTypeId a, ForgeTypeId b) => !(a == b);
  public override bool Equals(object o) => o is ForgeTypeId f && f == this; public override int GetHashCode() => TypeId.GetHashCode();
 }
 public class FormatOptions {
  private ForgeTypeId unit, symbol = new ForgeTypeId(); public bool UseDefault; public double Accuracy = 1; public bool UseDigitGrouping, SuppressTrailingZeros;
  public FormatOptions() { UseDefault = true; } public FormatOptions(ForgeTypeId u) { unit = u; }
  public FormatOptions(FormatOptions o) { unit = o.unit; symbol = o.symbol; UseDefault = o.UseDefault; Accuracy = o.Accuracy; UseDigitGrouping = o.UseDigitGrouping; SuppressTrailingZeros = o.SuppressTrailingZeros; }
  public ForgeTypeId GetUnitTypeId() => unit; public bool IsValidAccuracy(double a) => true; public bool CanSuppressTrailingZeros() => true;
  public bool CanHaveSymbol() => true; public IList<ForgeTypeId> GetValidSymbols() => new[] { new ForgeTypeId(), new ForgeTypeId("autodesk.unit.symbol:mSup3-1.0.1") };
  public void SetSymbolTypeId(ForgeTypeId s) { symbol = s; } public ForgeTypeId GetSymbolTypeId() => symbol;
 }
 public class Units { public FormatOptions GetFormatOptions(ForgeTypeId s) => new FormatOptions(new ForgeTypeId("autodesk.unit.unit:cubicFeet-1.0.1")) { UseDigitGrouping = true }; }
 public class ScheduleField {
  private FormatOptions options = new FormatOptions(); public ViewSchedule Schedule = new ViewSchedule { Document = new Document() };
  public ForgeTypeId GetSpecTypeId() => new ForgeTypeId("autodesk.spec.aec:volume-2.0.0"); public FormatOptions GetFormatOptions() => options; public void SetFormatOptions(FormatOptions o) { options = o; }
 }
 public static class UnitUtils { public static bool IsMeasurableSpec(ForgeTypeId s) => true; public static IList<ForgeTypeId> GetValidUnits(ForgeTypeId s) => new[] { new ForgeTypeId("autodesk.unit.unit:cubicMeters-1.0.1"), new ForgeTypeId("autodesk.unit.unit:cubicFeet-1.0.1") }; }
 public static class LabelUtils { public static string GetLabelForSymbol(ForgeTypeId s) => "m³"; }
}
""";
}
