using System;

namespace RvtMcp.Plugin.Handlers
{
    /// <summary>
    /// Places a grid or level bubble beside its line. Lengths are measured from the point where the leader leaves
    /// the line: along the line outwards, and sideways across it. API-free, shared with unit tests.
    /// </summary>
    public static class DatumElbowMath
    {
        /// <param name="elbowAlong">Outward length to the elbow that Revit gave the new leader.</param>
        /// <param name="endAlong">Outward length to the bubble that Revit gave the new leader.</param>
        /// <param name="sideways">Requested shift of the bubble; positive or negative.</param>
        /// <returns>Outward lengths of the elbow and the bubble. The elbow is always between the line and the bubble.</returns>
        public static (double ElbowAlong, double EndAlong) Along(double elbowAlong, double endAlong, double sideways)
        {
            // Revit's own lengths suit the view scale. They are replaced only when they do not run outwards.
            var end = endAlong > 1e-6 ? endAlong : Math.Max(Math.Abs(sideways) * 2, 1e-3);
            var elbow = elbowAlong > end * 0.05 && elbowAlong < end * 0.95 ? elbowAlong : end * 0.5;
            return (elbow, end);
        }

        /// <summary>
        /// +1 or -1 so that a positive shift moves the bubble to the right on screen, or up for a line drawn
        /// left to right. The arguments are the sideways direction's components along the view's right and up.
        /// </summary>
        public static int PositiveSign(double alongRight, double alongUp)
        {
            var main = Math.Abs(alongRight) >= Math.Abs(alongUp) ? alongRight : alongUp;
            return main < 0 ? -1 : 1;
        }
    }
}
