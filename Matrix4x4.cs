using System;

namespace Lab6_3D
{
    public struct Vector4
    {
        public double X, Y, Z, W;

        public Vector4(double x, double y, double z, double w = 1.0)
        {
            X = x; Y = y; Z = z; W = w;
        }
    }

    public class Matrix4x4
    {
        public double[,] M = new double[4, 4];

        public static Matrix4x4 Identity()
        {
            var res = new Matrix4x4();
            for (int i = 0; i < 4; i++)
                res.M[i, i] = 1.0;
            return res;
        }

        public static Matrix4x4 Multiply(Matrix4x4 a, Matrix4x4 b)
        {
            var res = new Matrix4x4();
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    double sum = 0;
                    for (int k = 0; k < 4; k++)
                        sum += a.M[row, k] * b.M[k, col];
                    res.M[row, col] = sum;
                }
            }
            return res;
        }

        public Vector4 Transform(Vector4 v)
        {
            double x = v.X * M[0, 0] + v.Y * M[1, 0] + v.Z * M[2, 0] + v.W * M[3, 0];
            double y = v.X * M[0, 1] + v.Y * M[1, 1] + v.Z * M[2, 1] + v.W * M[3, 1];
            double z = v.X * M[0, 2] + v.Y * M[1, 2] + v.Z * M[2, 2] + v.W * M[3, 2];
            double w = v.X * M[0, 3] + v.Y * M[1, 3] + v.Z * M[2, 3] + v.W * M[3, 3];

            if (Math.Abs(w) > 1e-9 && Math.Abs(w - 1.0) > 1e-9)
            {
                x /= w; y /= w; z /= w; w = 1.0;
            }
            return new Vector4(x, y, z, w);
        }

        public static Matrix4x4 CreateTranslation(double dx, double dy, double dz)
        {
            var res = Identity();
            res.M[3, 0] = dx;
            res.M[3, 1] = dy;
            res.M[3, 2] = dz;
            return res;
        }

        public static Matrix4x4 CreateScale(double sx, double sy, double sz)
        {
            var res = Identity();
            res.M[0, 0] = sx;
            res.M[1, 1] = sy;
            res.M[2, 2] = sz;
            return res;
        }

        public static Matrix4x4 CreateRotationAroundAxis(
            double x1, double y1, double z1,
            double x2, double y2, double z2,
            double angleDeg)
        {
            double vx = x2 - x1;
            double vy = y2 - y1;
            double vz = z2 - z1;
            double len = Math.Sqrt(vx * vx + vy * vy + vz * vz);

            if (len < 1e-9)
                return Identity();

            double ux = vx / len;
            double uy = vy / len;
            double uz = vz / len;

            double rad = angleDeg * Math.PI / 180.0;
            double c = Math.Cos(rad);
            double s = Math.Sin(rad);
            double t = 1.0 - c;

            var rot = Identity();
            rot.M[0, 0] = t * ux * ux + c;
            rot.M[0, 1] = t * ux * uy + s * uz;
            rot.M[0, 2] = t * ux * uz - s * uy;

            rot.M[1, 0] = t * ux * uy - s * uz;
            rot.M[1, 1] = t * uy * uy + c;
            rot.M[1, 2] = t * uy * uz + s * ux;

            rot.M[2, 0] = t * ux * uz + s * uy;
            rot.M[2, 1] = t * uy * uz - s * ux;
            rot.M[2, 2] = t * uz * uz + c;

            var tToOrigin = CreateTranslation(-x1, -y1, -z1);
            var tBack = CreateTranslation(x1, y1, z1);

            return Multiply(Multiply(tToOrigin, rot), tBack);
        }
    }
}
