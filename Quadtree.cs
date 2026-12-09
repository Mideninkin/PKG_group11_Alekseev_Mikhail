using System.Collections.Generic;

namespace Lab5_Clipping
{
    public class Quadtree
    {
        private class Node
        {
            public ClipRect Bounds;
            public List<int> SegmentIndices = new List<int>();
            public Node[]? Children;
            public int Depth;

            public Node(ClipRect bounds, int depth)
            {
                Bounds = bounds;
                Depth = depth;
            }
        }

        private readonly Node _root;
        private readonly Segment2D[] _segments;
        private readonly int _maxDepth;
        private readonly int _capacity;

        public Quadtree(Segment2D[] segments, ClipRect worldBounds, int maxDepth = 7, int capacity = 64)
        {
            _segments = segments;
            _maxDepth = maxDepth;
            _capacity = capacity;
            _root = new Node(worldBounds, 0);

            for (int i = 0; i < segments.Length; i++)
            {
                Insert(_root, i);
            }
        }

        private void Insert(Node node, int segIndex)
        {
            if (!node.Bounds.Intersects(in _segments[segIndex].AABB))
                return;

            if (node.Children == null)
            {
                node.SegmentIndices.Add(segIndex);
                if (node.SegmentIndices.Count > _capacity && node.Depth < _maxDepth)
                {
                    Subdivide(node);
                }
                return;
            }

            foreach (var child in node.Children)
            {
                Insert(child, segIndex);
            }
        }

        private void Subdivide(Node node)
        {
            double midX = 0.5 * (node.Bounds.XMin + node.Bounds.XMax);
            double midY = 0.5 * (node.Bounds.YMin + node.Bounds.YMax);
            int nextDepth = node.Depth + 1;

            node.Children = new[]
            {
                new Node(new ClipRect(node.Bounds.XMin, midY, midX, node.Bounds.YMax), nextDepth),
                new Node(new ClipRect(midX, midY, node.Bounds.XMax, node.Bounds.YMax), nextDepth),
                new Node(new ClipRect(node.Bounds.XMin, node.Bounds.YMin, midX, midY), nextDepth),
                new Node(new ClipRect(midX, node.Bounds.YMin, node.Bounds.XMax, midY), nextDepth)
            };

            foreach (int idx in node.SegmentIndices)
            {
                foreach (var child in node.Children)
                {
                    Insert(child, idx);
                }
            }
            node.SegmentIndices.Clear();
        }

        public void Query(in ClipRect queryRect, HashSet<int> candidateIndices)
        {
            QueryNode(_root, in queryRect, candidateIndices);
        }

        private void QueryNode(Node node, in ClipRect queryRect, HashSet<int> candidateIndices)
        {
            if (!node.Bounds.Intersects(in queryRect))
                return;

            if (node.Children == null)
            {
                for (int i = 0; i < node.SegmentIndices.Count; i++)
                {
                    candidateIndices.Add(node.SegmentIndices[i]);
                }
                return;
            }

            foreach (var child in node.Children)
            {
                QueryNode(child, in queryRect, candidateIndices);
            }
        }
    }
}
