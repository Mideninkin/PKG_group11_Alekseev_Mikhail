using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Lab6_3D
{
    public class MainForm : Form
    {
        private readonly LetterModel _model = new LetterModel();
        private Matrix4x4 _currentTransform = Matrix4x4.Identity();
        private float _viewZoom = 1.0f;

        private TextBox txtDx, txtDy, txtDz;
        private TextBox txtSx, txtSy, txtSz;
        private TextBox txtX1, txtY1, txtZ1;
        private TextBox txtX2, txtY2, txtZ2;
        private TextBox txtAngle;
        private TextBox txtMatrix;
        private DoubleBufferedPanel canvasPanel;

        public MainForm()
        {
            Text = "Лабораторная работа №6 — 3D-визуализация, преобразования и проекции (Буква А)";
            Width = 1420;
            Height = 860;
            StartPosition = FormStartPosition.CenterScreen;

            InitializeUI();
            UpdateMatrixDisplay();
        }

        private void InitializeUI()
        {
            var controlPanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 470,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(245, 246, 248),
                AutoScroll = true
            };

            int y = 10;
            int boxW = 435;

            // 1. Блок переноса
            var grpTranslate = CreateGroupBox("1. Перенос (Translation)", 10, ref y, boxW, 108);
            txtDx = AddLabeledInput(grpTranslate, "dX:", "30", 15, 28, 85);
            txtDy = AddLabeledInput(grpTranslate, "dY:", "20", 155, 28, 85);
            txtDz = AddLabeledInput(grpTranslate, "dZ:", "0", 295, 28, 85);
            var btnTranslate = CreateActionButton("Применить перенос", 15, 65, 400);
            btnTranslate.Click += (s, e) => ApplyTranslation();
            grpTranslate.Controls.Add(btnTranslate);
            controlPanel.Controls.Add(grpTranslate);

            // 2. Блок масштабирования
            var grpScale = CreateGroupBox("2. Масштабирование (Scale)", 10, ref y, boxW, 108);
            txtSx = AddLabeledInput(grpScale, "sX:", "1.2", 15, 28, 85);
            txtSy = AddLabeledInput(grpScale, "sY:", "1.2", 155, 28, 85);
            txtSz = AddLabeledInput(grpScale, "sZ:", "1.2", 295, 28, 85);
            var btnScale = CreateActionButton("Применить масштаб", 15, 65, 400);
            btnScale.Click += (s, e) => ApplyScale();
            grpScale.Controls.Add(btnScale);
            controlPanel.Controls.Add(grpScale);

            // 3. Блок вращения вокруг произвольной оси
            var grpRotate = CreateGroupBox("3. Вращение вокруг произвольной оси P1-P2", 10, ref y, boxW, 182);
            txtX1 = AddLabeledInput(grpRotate, "X1:", "0", 15, 28, 85);
            txtY1 = AddLabeledInput(grpRotate, "Y1:", "-80", 155, 28, 85);
            txtZ1 = AddLabeledInput(grpRotate, "Z1:", "0", 295, 28, 85);

            txtX2 = AddLabeledInput(grpRotate, "X2:", "50", 15, 64, 85);
            txtY2 = AddLabeledInput(grpRotate, "Y2:", "80", 155, 64, 85);
            txtZ2 = AddLabeledInput(grpRotate, "Z2:", "40", 295, 64, 85);

            txtAngle = AddLabeledInput(grpRotate, "Угол (°):", "30", 15, 100, 95, 65);

            var btnRotate = CreateActionButton("Повернуть вокруг оси", 15, 138, 400);
            btnRotate.Click += (s, e) => ApplyRotation();
            grpRotate.Controls.Add(btnRotate);
            controlPanel.Controls.Add(grpRotate);

            // Кнопка автозума
            var btnFit = new Button
            {
                Text = "Вписать объект в окна (автозум)",
                Location = new Point(10, y),
                Size = new Size(boxW, 36),
                BackColor = Color.FromArgb(40, 167, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnFit.Click += (s, e) => FitModelToView();
            controlPanel.Controls.Add(btnFit);
            y += 44;

            // Кнопка сброса
            var btnReset = new Button
            {
                Text = "Сбросить преобразования (I)",
                Location = new Point(10, y),
                Size = new Size(boxW, 36),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnReset.Click += (s, e) =>
            {
                _currentTransform = Matrix4x4.Identity();
                _viewZoom = 1.0f;
                UpdateMatrixDisplay();
                canvasPanel.Invalidate();
            };
            controlPanel.Controls.Add(btnReset);
            y += 46;

            // 4. Вывод итоговой матрицы преобразования
            var grpMatrix = CreateGroupBox("Итоговая матрица преобразования (4x4)", 10, ref y, boxW, 160);
            txtMatrix = new TextBox
            {
                Location = new Point(12, 26),
                Size = new Size(boxW - 24, 120),
                Multiline = true,
                ReadOnly = true,
                WordWrap = false,
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            grpMatrix.Controls.Add(txtMatrix);
            controlPanel.Controls.Add(grpMatrix);

            canvasPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            canvasPanel.Paint += CanvasPanel_Paint;
            canvasPanel.Resize += (s, e) => canvasPanel.Invalidate();

            Controls.Add(canvasPanel);
            Controls.Add(controlPanel);
        }

        private GroupBox CreateGroupBox(string title, int x, ref int y, int width, int height)
        {
            var gb = new GroupBox
            {
                Text = title,
                Location = new Point(x, y),
                Size = new Size(width, height),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            y += height + 10;
            return gb;
        }

        private TextBox AddLabeledInput(Control parent, string labelText, string defaultVal, int x, int y, int boxWidth, int labelWidth = 34)
        {
            var lbl = new Label
            {
                Text = labelText,
                Location = new Point(x, y + 3),
                Size = new Size(labelWidth, 22),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            parent.Controls.Add(lbl);

            var tb = new TextBox
            {
                Text = defaultVal,
                Location = new Point(x + labelWidth + 2, y),
                Width = boxWidth,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            parent.Controls.Add(tb);
            return tb;
        }

        private Button CreateActionButton(string text, int x, int y, int width)
        {
            return new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 32),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
        }

        private double ParseDouble(TextBox tb, double fallback = 0)
        {
            string val = tb.Text.Trim().Replace(',', '.');
            return double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out double res)
                ? res
                : fallback;
        }

        private void ApplyTranslation()
        {
            double dx = ParseDouble(txtDx);
            double dy = ParseDouble(txtDy);
            double dz = ParseDouble(txtDz);

            var m = Matrix4x4.CreateTranslation(dx, dy, dz);
            _currentTransform = Matrix4x4.Multiply(_currentTransform, m);

            UpdateMatrixDisplay();
            canvasPanel.Invalidate();
        }

        private void ApplyScale()
        {
            double sx = ParseDouble(txtSx, 1.0);
            double sy = ParseDouble(txtSy, 1.0);
            double sz = ParseDouble(txtSz, 1.0);

            var m = Matrix4x4.CreateScale(sx, sy, sz);
            _currentTransform = Matrix4x4.Multiply(_currentTransform, m);

            UpdateMatrixDisplay();
            canvasPanel.Invalidate();
        }

        private void ApplyRotation()
        {
            double x1 = ParseDouble(txtX1);
            double y1 = ParseDouble(txtY1);
            double z1 = ParseDouble(txtZ1);

            double x2 = ParseDouble(txtX2);
            double y2 = ParseDouble(txtY2);
            double z2 = ParseDouble(txtZ2);

            double angle = ParseDouble(txtAngle);

            var m = Matrix4x4.CreateRotationAroundAxis(x1, y1, z1, x2, y2, z2, angle);
            _currentTransform = Matrix4x4.Multiply(_currentTransform, m);

            UpdateMatrixDisplay();
            canvasPanel.Invalidate();
        }

        private void FitModelToView()
        {
            Vector4[] vertices = _model.GetTransformedVertices(_currentTransform);
            double maxCoord = vertices.Max(v => Math.Max(Math.Abs(v.X), Math.Max(Math.Abs(v.Y), Math.Abs(v.Z))));
            if (maxCoord > 1e-6)
            {
                float targetHalfSize = Math.Min(canvasPanel.ClientSize.Width, canvasPanel.ClientSize.Height) / 4f - 30f;
                _viewZoom = (float)(targetHalfSize / maxCoord);
            }
            canvasPanel.Invalidate();
        }

        private void UpdateMatrixDisplay()
        {
            var sb = new StringBuilder();
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    sb.Append($"{_currentTransform.M[r, c],8:F2} ");
                }
                if (r < 3) sb.AppendLine();
            }
            txtMatrix.Text = sb.ToString();
        }

        private void CanvasPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = canvasPanel.ClientSize.Width;
            int h = canvasPanel.ClientSize.Height;
            int halfW = w / 2;
            int halfH = h / 2;

            using (var borderPen = new Pen(Color.LightGray, 2))
            {
                g.DrawLine(borderPen, halfW, 0, halfW, h);
                g.DrawLine(borderPen, 0, halfH, w, halfH);
            }

            Vector4[] vertices = _model.GetTransformedVertices(_currentTransform);

            Vector4 axisP1 = new Vector4(ParseDouble(txtX1), ParseDouble(txtY1), ParseDouble(txtZ1));
            Vector4 axisP2 = new Vector4(ParseDouble(txtX2), ParseDouble(txtY2), ParseDouble(txtZ2));

            DrawViewport(g, new Rectangle(0, 0, halfW, halfH),
                $"3D-каркас буквы А (Изометрия) | Масштаб вида: {_viewZoom:F2}x", vertices, axisP1, axisP2, ProjectionType.Isometric3D);

            DrawViewport(g, new Rectangle(halfW, 0, halfW, halfH),
                "Ортографическая проекция Oxy", vertices, axisP1, axisP2, ProjectionType.Oxy);

            DrawViewport(g, new Rectangle(0, halfH, halfW, halfH),
                "Ортографическая проекция Oxz", vertices, axisP1, axisP2, ProjectionType.Oxz);

            DrawViewport(g, new Rectangle(halfW, halfH, halfW, halfH),
                "Ортографическая проекция Oyz", vertices, axisP1, axisP2, ProjectionType.Oyz);
        }

        private enum ProjectionType { Isometric3D, Oxy, Oxz, Oyz }

        private PointF ProjectPoint(Vector4 v, ProjectionType type, float cx, float cy)
        {
            double x = v.X * _viewZoom;
            double y = v.Y * _viewZoom;
            double z = v.Z * _viewZoom;

            switch (type)
            {
                case ProjectionType.Oxy:
                    return new PointF(cx + (float)x, cy - (float)y);

                case ProjectionType.Oxz:
                    return new PointF(cx + (float)x, cy - (float)z);

                case ProjectionType.Oyz:
                    return new PointF(cx + (float)y, cy - (float)z);

                case ProjectionType.Isometric3D:
                default:
                    double isoX = (x - z) * Math.Cos(Math.PI / 6.0);
                    double isoY = y + (x + z) * Math.Sin(Math.PI / 6.0);
                    return new PointF(cx + (float)isoX, cy - (float)isoY);
            }
        }

        private void DrawViewport(Graphics g, Rectangle rect, string title,
            Vector4[] vertices, Vector4 axisP1, Vector4 axisP2, ProjectionType type)
        {
            g.SetClip(rect);

            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            int axisLen = Math.Min(rect.Width, rect.Height) / 2 - 25;

            using (var titleFont = new Font("Segoe UI", 10f, FontStyle.Bold))
            {
                g.DrawString(title, titleFont, Brushes.Black, rect.X + 10, rect.Y + 8);
            }

            DrawAxes(g, type, cx, cy, axisLen);

            using (var axisPen = new Pen(Color.Crimson, 1.5f) { DashStyle = DashStyle.Dash })
            {
                PointF p1 = ProjectPoint(axisP1, type, cx, cy);
                PointF p2 = ProjectPoint(axisP2, type, cx, cy);
                g.DrawLine(axisPen, p1, p2);
                g.FillEllipse(Brushes.Crimson, p1.X - 3, p1.Y - 3, 6, 6);
                g.FillEllipse(Brushes.Crimson, p2.X - 3, p2.Y - 3, 6, 6);
            }

            using (var edgePen = new Pen(Color.FromArgb(20, 90, 180), 2.0f))
            {
                foreach (var edge in _model.Edges)
                {
                    PointF pStart = ProjectPoint(vertices[edge.Start], type, cx, cy);
                    PointF pEnd = ProjectPoint(vertices[edge.End], type, cx, cy);
                    g.DrawLine(edgePen, pStart, pEnd);
                }
            }

            foreach (var v in vertices)
            {
                PointF pt = ProjectPoint(v, type, cx, cy);
                g.FillEllipse(Brushes.DarkBlue, pt.X - 2.5f, pt.Y - 2.5f, 5, 5);
            }

            g.ResetClip();
        }

        private void DrawAxes(Graphics g, ProjectionType type, float cx, float cy, int len)
        {
            using (var font = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            {
                if (type == ProjectionType.Isometric3D)
                {
                    double cos30 = Math.Cos(Math.PI / 6.0);
                    double sin30 = Math.Sin(Math.PI / 6.0);

                    PointF xEnd = new PointF(cx + (float)(len * cos30), cy - (float)(len * sin30));
                    using (var penX = new Pen(Color.IndianRed, 1.5f))
                        g.DrawLine(penX, cx, cy, xEnd.X, xEnd.Y);
                    g.DrawString("X", font, Brushes.IndianRed, xEnd.X + 2, xEnd.Y);

                    PointF yEnd = new PointF(cx, cy - len);
                    using (var penY = new Pen(Color.SeaGreen, 1.5f))
                        g.DrawLine(penY, cx, cy, yEnd.X, yEnd.Y);
                    g.DrawString("Y", font, Brushes.SeaGreen, yEnd.X + 2, yEnd.Y - 12);

                    PointF zEnd = new PointF(cx - (float)(len * cos30), cy - (float)(len * sin30));
                    using (var penZ = new Pen(Color.RoyalBlue, 1.5f))
                        g.DrawLine(penZ, cx, cy, zEnd.X, zEnd.Y);
                    g.DrawString("Z", font, Brushes.RoyalBlue, zEnd.X - 14, zEnd.Y);
                }
                else
                {
                    string hLabel = type == ProjectionType.Oyz ? "Y" : "X";
                    string vLabel = type == ProjectionType.Oxy ? "Y" : "Z";

                    using (var gridPen = new Pen(Color.FromArgb(220, 220, 220), 1))
                    {
                        g.DrawLine(gridPen, cx - len, cy, cx + len, cy);
                        g.DrawLine(gridPen, cx, cy - len, cx, cy + len);
                    }

                    using (var axisPen = new Pen(Color.DimGray, 1.5f))
                    {
                        g.DrawLine(axisPen, cx, cy, cx + len, cy);
                        g.DrawLine(axisPen, cx, cy, cx, cy - len);
                    }

                    g.DrawString(hLabel, font, Brushes.DimGray, cx + len - 10, cy + 4);
                    g.DrawString(vLabel, font, Brushes.DimGray, cx + 6, cy - len);
                }
            }
        }
    }

    public class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
