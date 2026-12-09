using System;

namespace Lab5_Clipping
{
    public static class LineClipping
    {
        public static bool ClipSutherlandCohen(in Segment2D seg, in ClipRect win, out Segment2D clipped, ref long mulDivOps)
        {
            clipped = default;

            if (!win.Intersects(in seg.AABB))
                return false;

            double x0 = seg.P1.X, y0 = seg.P1.Y;
            double x1 = seg.P2.X, y1 = seg.P2.Y;

            if (seg.IsDegeneratePoint)
            {
                if (win.ContainsPoint(seg.P1))
                {
                    clipped = seg;
                    return true;
                }
                return false;
            }

            byte outcode0 = win.ComputeOutCode(x0, y0);
            byte outcode1 = win.ComputeOutCode(x1, y1);

            int maxIter = 10;
            while (maxIter-- > 0)
            {
                if ((outcode0 | outcode1) == 0)
                {
                    clipped = new Segment2D(new Point2D(x0, y0), new Point2D(x1, y1));
                    return true;
                }
                if ((outcode0 & outcode1) != 0)
                {
                    return false;
                }

                byte outcodeOut = outcode0 != 0 ? outcode0 : outcode1;
                double x = 0, y = 0;
                double dx = x1 - x0;
                double dy = y1 - y0;

                if ((outcodeOut & 8) != 0)
                {
                    if (MathEps.IsZero(dy)) return false;
                    double invSlope = dx / dy;
                    x = x0 + invSlope * (win.YMax - y0);
                    y = win.YMax;
                    mulDivOps += 2;
                }
                else if ((outcodeOut & 4) != 0)
                {
                    if (MathEps.IsZero(dy)) return false;
                    double invSlope = dx / dy;
                    x = x0 + invSlope * (win.YMin - y0);
                    y = win.YMin;
                    mulDivOps += 2;
                }
                else if ((outcodeOut & 2) != 0)
                {
                    if (MathEps.IsZero(dx)) return false;
                    double slope = dy / dx;
                    y = y0 + slope * (win.XMax - x0);
                    x = win.XMax;
                    mulDivOps += 2;
                }
                else if ((outcodeOut & 1) != 0)
                {
                    if (MathEps.IsZero(dx)) return false;
                    double slope = dy / dx;
                    y = y0 + slope * (win.XMin - x0);
                    x = win.XMin;
                    mulDivOps += 2;
                }

                if (outcodeOut == outcode0)
                {
                    x0 = x; y0 = y;
                    outcode0 = win.ComputeOutCode(x0, y0);
                }
                else
                {
                    x1 = x; y1 = y;
                    outcode1 = win.ComputeOutCode(x1, y1);
                }
            }

            return false;
        }

        public static bool ClipLiangBarsky(in Segment2D seg, in ClipRect win, out Segment2D clipped, ref long mulDivOps)
        {
            clipped = default;

            if (!win.Intersects(in seg.AABB))
                return false;

            if (seg.IsDegeneratePoint)
            {
                if (win.ContainsPoint(seg.P1))
                {
                    clipped = seg;
                    return true;
                }
                return false;
            }

            double t0 = 0.0, t1 = 1.0;
            double dx = seg.P2.X - seg.P1.X;
            double dy = seg.P2.Y - seg.P1.Y;

            double[] p = { -dx, dx, -dy, dy };
            double[] q = { seg.P1.X - win.XMin, win.XMax - seg.P1.X, seg.P1.Y - win.YMin, win.YMax - seg.P1.Y };

            for (int i = 0; i < 4; i++)
            {
                if (MathEps.IsZero(p[i]))
                {
                    if (MathEps.Lt(q[i], 0))
                        return false;
                }
                else
                {
                    double r = q[i] / p[i];
                    mulDivOps += 1;

                    if (p[i] < 0)
                    {
                        if (MathEps.Gt(r, t1)) return false;
                        if (MathEps.Gt(r, t0)) t0 = r;
                    }
                    else
                    {
                        if (MathEps.Lt(r, t0)) return false;
                        if (MathEps.Lt(r, t1)) t1 = r;
                    }
                }
            }

            if (MathEps.Gt(t0, t1)) return false;

            double nx1 = seg.P1.X + t0 * dx;
            double ny1 = seg.P1.Y + t0 * dy;
            double nx2 = seg.P1.X + t1 * dx;
            double ny2 = seg.P1.Y + t1 * dy;
            mulDivOps += 4;

            clipped = new Segment2D(new Point2D(nx1, ny1), new Point2D(nx2, ny2));
            return true;
        }
    }
}
