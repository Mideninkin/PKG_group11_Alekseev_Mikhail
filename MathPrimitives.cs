using System;
using System.Runtime.CompilerServices;

namespace Lab5_Clipping
{
    public static class MathEps
    {
        public const double Eps = 1e-7;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsZero(double val) => Math.Abs(val) <= Eps;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Eq(double a, double b) => Math.Abs(a - b) <= Eps;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Lt(double a, double b) => a < b - Eps;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Le(double a, double b) => a <= b + Eps;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Gt(double a, double b) => a > b + Eps;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Ge(double a, double b) => a >= b - Eps;
    }

    public struct Point2D : IEquatable<Point2D>
    {
        public double X;
        public double Y;

        public Point2D(double x, double y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(Point2D other) => MathEps.Eq(X, other.X) && MathEps.Eq(Y, other.Y);
        public override bool Equals(object? obj) => obj is Point2D p && Equals(p);
        public override int GetHashCode() => HashCode.Combine(Math.Round(X, 6), Math.Round(Y, 6));
        public override string ToString() => $"({X:F2}; {Y:F2})";
    }

    public struct ClipRect
    {
        public double XMin;
        public double YMin;
        public double XMax;
        public double YMax;

        public ClipRect(double x1, double y1, double x2, double y2)
        {
            XMin = Math.Min(x1, x2);
            XMax = Math.Max(x1, x2);
            YMin = Math.Min(y1, y2);
            YMax = Math.Max(y1, y2);
        }

        public double Width => XMax - XMin;
        public double Height => YMax - YMin;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ContainsPoint(Point2D p)
        {
            return MathEps.Ge(p.X, XMin) && MathEps.Le(p.X, XMax) &&
                   MathEps.Ge(p.Y, YMin) && MathEps.Le(p.Y, YMax);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        
        public bool StrictContainsPoint(Point2D p)
        {
            return MathEps.Gt(p.X, XMin) && MathEps.Lt(p.X, XMax) &&
                MathEps.Gt(p.Y, YMin) && MathEps.Lt(p.Y, YMax);
        }

        public bool Intersects(in ClipRect other)
        {
            byte c1 = ComputeOutCode(other.XMin, other.YMin);
            byte c2 = ComputeOutCode(other.XMax, other.YMin);
            byte c3 = ComputeOutCode(other.XMax, other.YMax);
            byte c4 = ComputeOutCode(other.XMin, other.YMax);
            return (c1 & c2 & c3 & c4) == 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]

        public byte ComputeOutCode(double x, double y)
        {
            byte code = 0;
            if (MathEps.Lt(x, XMin)) code |= 1;
            else if (MathEps.Gt(x, XMax)) code |= 2;
            if (MathEps.Lt(y, YMin)) code |= 4;
            else if (MathEps.Gt(y, YMax)) code |= 8;
            return code;
        }
    }

    public struct Segment2D
    {
        public Point2D P1;
        public Point2D P2;
        public ClipRect AABB;

        public Segment2D(Point2D p1, Point2D p2)
        {
            P1 = p1;
            P2 = p2;
            AABB = new ClipRect(p1.X, p1.Y, p2.X, p2.Y);
        }

        public bool IsDegeneratePoint => MathEps.Eq(P1.X, P2.X) && MathEps.Eq(P1.Y, P2.Y);
    }

    public class ClipStats
    {
        public long MulDivCount;
        public long AcceptedCount;
        public long RejectedByAABB;
        public double ElapsedMs;

        public void Reset()
        {
            MulDivCount = 0;
            AcceptedCount = 0;
            RejectedByAABB = 0;
            ElapsedMs = 0;
        }
    }
}
