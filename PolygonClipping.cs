using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab5_Clipping
{
    public static class PolygonClipping
    {
        private class VertexNode
        {
            public Point2D Pt;
            public bool IsIntersection;
            public bool IsEntry;
            public bool Visited;
            public VertexNode? Next;
            public VertexNode? Neighbor;
            public double Alpha;
        }

        private static List<Point2D> EnsureCCW(List<Point2D> poly)
        {
            double area = 0;
            for (int i = 0; i < poly.Count; i++)
            {
                Point2D p1 = poly[i];
                Point2D p2 = poly[(i + 1) % poly.Count];
                area += (p2.X - p1.X) * (p2.Y + p1.Y);
            }
            if (area > 0)
            {
                var rev = new List<Point2D>(poly);
                rev.Reverse();
                return rev;
            }
            return new List<Point2D>(poly);
        }

        private static bool SegmentIntersect(Point2D a1, Point2D a2, Point2D b1, Point2D b2,
                                             out Point2D pt, out double tA, out double tB)
        {
            pt = default; tA = 0; tB = 0;
            double dax = a2.X - a1.X, day = a2.Y - a1.Y;
            double dbx = b2.X - b1.X, dby = b2.Y - b1.Y;

            double denom = dax * dby - day * dbx;
            if (MathEps.IsZero(denom)) return false;

            double dx = b1.X - a1.X;
            double dy = b1.Y - a1.Y;

            tA = (dx * dby - dy * dbx) / denom;
            tB = (dx * day - dy * dax) / denom;

            if (MathEps.Ge(tA, 0.0) && MathEps.Le(tA, 1.0) &&
                MathEps.Ge(tB, 0.0) && MathEps.Le(tB, 1.0))
            {
                tA = Math.Clamp(tA, 0.0, 1.0);
                tB = Math.Clamp(tB, 0.0, 1.0);
                pt = new Point2D(a1.X + tA * dax, a1.Y + tA * day);
                return true;
            }
            return false;
        }

        private static bool IsPointInsidePolygon(Point2D p, List<Point2D> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Point2D pi = poly[i], pj = poly[j];
                if (MathEps.Eq(pi.X, p.X) && MathEps.Eq(pi.Y, p.Y)) return true;

                bool intersect = ((pi.Y > p.Y) != (pj.Y > p.Y)) &&
                                 (p.X < (pj.X - pi.X) * (p.Y - pi.Y) / (pj.Y - pi.Y + 1e-18) + pi.X);
                if (intersect) inside = !inside;
            }
            return inside;
        }

        public static List<List<Point2D>> ClipWeilerAtherton(List<Point2D> subjectInput, in ClipRect win)
        {
            ClipRect rect = win;
            var resultPolygons = new List<List<Point2D>>();
            if (subjectInput.Count < 3) return resultPolygons;

            var subj = new List<Point2D>();
            foreach (var p in subjectInput)
            {
                if (subj.Count == 0 || !subj[^1].Equals(p))
                    subj.Add(p);
            }
            if (subj.Count > 1 && subj[0].Equals(subj[^1])) subj.RemoveAt(subj.Count - 1);
            if (subj.Count < 3) return resultPolygons;
            subj = EnsureCCW(subj);

            var clip = new List<Point2D>
            {
                new Point2D(win.XMin, win.YMin),
                new Point2D(win.XMax, win.YMin),
                new Point2D(win.XMax, win.YMax),
                new Point2D(win.XMin, win.YMax)
            };

            var subjNodes = subj.Select(p => new VertexNode { Pt = p }).ToList();
            var clipNodes = clip.Select(p => new VertexNode { Pt = p }).ToList();

            var subjEdgeInters = new List<VertexNode>[subj.Count];
            var clipEdgeInters = new List<VertexNode>[clip.Count];
            for (int i = 0; i < subj.Count; i++) subjEdgeInters[i] = new List<VertexNode>();
            for (int i = 0; i < clip.Count; i++) clipEdgeInters[i] = new List<VertexNode>();

            bool hasAnyIntersection = false;

            for (int i = 0; i < subj.Count; i++)
            {
                Point2D s1 = subj[i];
                Point2D s2 = subj[(i + 1) % subj.Count];

                for (int j = 0; j < clip.Count; j++)
                {
                    Point2D c1 = clip[j];
                    Point2D c2 = clip[(j + 1) % clip.Count];

                    if (SegmentIntersect(s1, s2, c1, c2, out Point2D pt, out double tS, out double tC))
                    {
                        if (subjEdgeInters[i].Any(n => n.Pt.Equals(pt))) continue;

                        hasAnyIntersection = true;
                        var nodeS = new VertexNode { Pt = pt, IsIntersection = true, Alpha = tS };
                        var nodeC = new VertexNode { Pt = pt, IsIntersection = true, Alpha = tC };
                        nodeS.Neighbor = nodeC;
                        nodeC.Neighbor = nodeS;

                        subjEdgeInters[i].Add(nodeS);
                        clipEdgeInters[j].Add(nodeC);
                    }
                }
            }

            if (!hasAnyIntersection)
            {
                if (subj.All(p => rect.ContainsPoint(p)))
                {
                    resultPolygons.Add(subj);
                }
                else if (clip.All(c => IsPointInsidePolygon(c, subj)))
                {
                    resultPolygons.Add(clip);
                }
                return resultPolygons;
            }

            List<VertexNode> fullSubj = BuildRing(subjNodes, subjEdgeInters);
            List<VertexNode> fullClip = BuildRing(clipNodes, clipEdgeInters);

            var entryNodes = new List<VertexNode>();
            foreach (var node in fullSubj)
            {
                if (!node.IsIntersection) continue;
                Point2D mid = new Point2D(
                    0.5 * (node.Pt.X + node.Next!.Pt.X),
                    0.5 * (node.Pt.Y + node.Next!.Pt.Y)
                );
                node.IsEntry = win.StrictContainsPoint(mid);
                if (node.IsEntry) entryNodes.Add(node);
            }

            if (entryNodes.Count == 0)
            {
                if (subj.All(p => rect.ContainsPoint(p))) resultPolygons.Add(subj);
                else if (clip.All(c => IsPointInsidePolygon(c, subj))) resultPolygons.Add(clip);
                return resultPolygons;
            }

            foreach (var startNode in entryNodes)
            {
                if (startNode.Visited) continue;

                var poly = new List<Point2D>();
                VertexNode curr = startNode;
                bool onSubject = true;
                int safetyCounter = 0;

                do
                {
                    if (safetyCounter++ > 5000) break;
                    curr.Visited = true;
                    if (curr.Neighbor != null) curr.Neighbor.Visited = true;

                    if (poly.Count == 0 || !poly[^1].Equals(curr.Pt))
                        poly.Add(curr.Pt);

                    if (curr.IsIntersection)
                    {
                        if (onSubject && !curr.IsEntry)
                        {
                            curr = curr.Neighbor!.Next!;
                            onSubject = false;
                        }
                        else if (!onSubject && curr.Neighbor!.IsEntry)
                        {
                            curr = curr.Neighbor!.Next!;
                            onSubject = true;
                        }
                        else
                        {
                            curr = curr.Next!;
                        }
                    }
                    else
                    {
                        curr = curr.Next!;
                    }

                } while (!curr.Pt.Equals(startNode.Pt));

                if (poly.Count >= 3)
                    resultPolygons.Add(poly);
            }

            return resultPolygons;
        }

        private static List<VertexNode> BuildRing(List<VertexNode> baseNodes, List<VertexNode>[] inters)
        {
            var ring = new List<VertexNode>();
            for (int i = 0; i < baseNodes.Count; i++)
            {
                ring.Add(baseNodes[i]);
                var sorted = inters[i].OrderBy(n => n.Alpha).ToList();
                foreach (var inter in sorted)
                {
                    if (!ring[^1].Pt.Equals(inter.Pt))
                        ring.Add(inter);
                }
            }
            for (int i = 0; i < ring.Count; i++)
            {
                ring[i].Next = ring[(i + 1) % ring.Count];
            }
            return ring;
        }
    }
}
