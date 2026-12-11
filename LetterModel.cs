using System.Collections.Generic;

namespace Lab6_3D
{
    public class LetterModel
    {
        public double[,] BaseVertices { get; } = new double[,]
        {
            { -60, -80,  20, 1 },
            { -35, -80,  20, 1 },
            { -22, -35,  20, 1 },
            {  22, -35,  20, 1 },
            {  35, -80,  20, 1 },
            {  60, -80,  20, 1 },
            {  12,  80,  20, 1 },
            { -12,  80,  20, 1 },
            { -15, -12,  20, 1 },
            {  15, -12,  20, 1 },
            {   0,  45,  20, 1 },

            { -60, -80, -20, 1 },
            { -35, -80, -20, 1 },
            { -22, -35, -20, 1 },
            {  22, -35, -20, 1 },
            {  35, -80, -20, 1 },
            {  60, -80, -20, 1 },
            {  12,  80, -20, 1 },
            { -12,  80, -20, 1 },
            { -15, -12, -20, 1 },
            {  15, -12, -20, 1 },
            {   0,  45, -20, 1 }
        };

        public List<(int Start, int End)> Edges { get; } = new List<(int, int)>();

        public LetterModel()
        {
            int[] frontOuter = { 0, 1, 2, 3, 4, 5, 6, 7 };
            for (int i = 0; i < frontOuter.Length; i++)
                Edges.Add((frontOuter[i], frontOuter[(i + 1) % frontOuter.Length]));

            Edges.Add((8, 9));
            Edges.Add((9, 10));
            Edges.Add((10, 8));

            int[] backOuter = { 11, 12, 13, 14, 15, 16, 17, 18 };
            for (int i = 0; i < backOuter.Length; i++)
                Edges.Add((backOuter[i], backOuter[(i + 1) % backOuter.Length]));

            Edges.Add((19, 20));
            Edges.Add((20, 21));
            Edges.Add((21, 19));

            for (int i = 0; i < 11; i++)
                Edges.Add((i, i + 11));
        }

        public Vector4[] GetTransformedVertices(Matrix4x4 transform)
        {
            int count = BaseVertices.GetLength(0);
            var result = new Vector4[count];
            for (int i = 0; i < count; i++)
            {
                var v = new Vector4(
                    BaseVertices[i, 0],
                    BaseVertices[i, 1],
                    BaseVertices[i, 2],
                    BaseVertices[i, 3]);
                result[i] = transform.Transform(v);
            }
            return result;
        }
    }
}
