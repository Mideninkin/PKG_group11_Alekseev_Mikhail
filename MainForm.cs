using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Lab5_Clipping
{
    public class MainForm : Form
    {
        private Segment2D[] _segments = Array.Empty<Segment2D>();
        private List<List<Point2D>> _polygons = new List<List<Point2D>>();
        private ClipRect _clipWindow = new ClipRect(-150, -100, 150, 100);
        private Quadtree? _quadtree;
        private bool _useQuadtree = true;
        private bool _useLiangBarsky = false;

        private readonly List<Segment2D> _clippedSegments = new List<Segment2D>();
        private List<List<Point2D>> _clippedPolygons = new List<List<Point2D>>();
        private readonly ClipStats _scStats = new ClipStats();
        private readonly ClipStats _lbStats = new ClipStats();

        private double _scale = 1.5;
        private PointF _panOffset = new PointF(450, 320);

        private bool _isDraggingWindow = false;
        private bool _isPanning = false;
        private Point _lastMousePos;

        private int _dragSegIndex = -1;
        private int _dragEndpoint = 0;
        private Bitmap? _bgCache;
        private bool _bgDirty = true;

        private PictureBox _canvas = null!;
        private Label _lblStats = null!;
        private CheckBox _chkQuadtree = null!;
        private RadioButton _rbSC = null!;
        private RadioButton _rbLB = null!;
        private NumericUpDown _numTreeDepth = null!;

        public MainForm()
        {
            Text = "Лабораторная работа 5 — Вариант 1";
            Width = 1280;
            Height = 820;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;

            InitializeUI();
            LoadCornerCasesAndDemo();
        }

        private void InitializeUI()
        {
            var panelRight = new Panel
            {
                Dock = DockStyle.Right,
                Width = 420,
                BackColor = Color.FromArgb(245, 247, 250),
                Padding = new Padding(12),
                AutoScroll = true
            };

            int y = 10;
            Button AddBtn(string text, EventHandler onClick)
            {
                var btn = new Button
                {
                    Text = text,
                    Left = 12,
                    Top = y,
                    Width = 390,
                    Height = 40,
                    FlatStyle = FlatStyle.System
                };
                btn.Click += onClick;
                panelRight.Controls.Add(btn);
                y += 45;
                return btn;
            }

            AddBtn("Загрузить из файла (.txt)", BtnLoadFile_Click);
            AddBtn("Тест вырожденных случаев + Вогнутый полигон", (s, e) => LoadCornerCasesAndDemo());
            AddBtn("Сгенерировать 500 000 отрезков (Big Data)", (s, e) => GenerateBigData(500_000));
            AddBtn("Сравнить Сазерленда-Коэна и Лианга-Барски", (s, e) => RunComparisonBenchmark());
            AddBtn("Экспорт аналитики в CSV (глубина / плотность)", (s, e) => RunAnalyticsExport());

            y += 4;
            var grpAlgo = new GroupBox
            {
                Text = "Алгоритм отсечения отрезков",
                Left = 12,
                Top = y,
                Width = 390,
                Height = 86
            };
            _rbSC = new RadioButton { Text = "Сазерленд-Коэн (Вариант 1)", Left = 12, Top = 24, Width = 360, Height = 24, Checked = true };
            _rbLB = new RadioButton { Text = "Лианг-Барски (Параметрический)", Left = 12, Top = 52, Width = 360, Height = 24 };
            _rbSC.CheckedChanged += (s, e) => { _useLiangBarsky = _rbLB.Checked; UpdateClipping(); };
            grpAlgo.Controls.Add(_rbSC);
            grpAlgo.Controls.Add(_rbLB);
            panelRight.Controls.Add(grpAlgo);
            y += 94;

            _chkQuadtree = new CheckBox
            {
                Text = "Использовать Quadtree O(log N)",
                Left = 12,
                Top = y,
                Width = 390,
                Height = 24,
                Checked = true
            };
            _chkQuadtree.CheckedChanged += (s, e) => { _useQuadtree = _chkQuadtree.Checked; UpdateClipping(); };
            panelRight.Controls.Add(_chkQuadtree);
            y += 30;

            var lblDepth = new Label { Text = "Глубина Quadtree:", Left = 12, Top = y + 4, Width = 175, Height = 24 };
            _numTreeDepth = new NumericUpDown { Left = 195, Top = y, Width = 70, Minimum = 1, Maximum = 10, Value = 7 };
            _numTreeDepth.ValueChanged += (s, e) => { RebuildQuadtree(); UpdateClipping(); };
            panelRight.Controls.Add(lblDepth);
            panelRight.Controls.Add(_numTreeDepth);
            y += 36;

            _lblStats = new Label
            {
                Left = 12,
                Top = y,
                Width = 390,
                Height = 410,
                Font = new Font("Consolas", 9.2f),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(8)
            };
            panelRight.Controls.Add(_lblStats);

            _canvas = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            _canvas.Paint += Canvas_Paint;
            _canvas.Resize += (s, e) => { _bgDirty = true; _canvas.Invalidate(); };
            _canvas.MouseDown += Canvas_MouseDown;
            _canvas.MouseMove += Canvas_MouseMove;
            _canvas.MouseUp += Canvas_MouseUp;
            _canvas.MouseWheel += Canvas_MouseWheel;

            Controls.Add(_canvas);
            Controls.Add(panelRight);
        }

        private void LoadCornerCasesAndDemo()
        {
            _clipWindow = new ClipRect(-150, -100, 150, 100);
            _segments = new[]
            {
                new Segment2D(new Point2D(-220, -140), new Point2D(210, 130)),
                new Segment2D(new Point2D(-180, 80), new Point2D(190, -120)),
                new Segment2D(new Point2D(-150, 100), new Point2D(150, 100)),
                new Segment2D(new Point2D(150, -160), new Point2D(150, 160)),
                new Segment2D(new Point2D(-150, -100), new Point2D(-150, -100)),
                new Segment2D(new Point2D(200, 200), new Point2D(200, 200)),
                new Segment2D(new Point2D(-300, -200), new Point2D(300, 200))
            };

            _polygons = new List<List<Point2D>>
            {
                new List<Point2D>
                {
                    new Point2D(-120, -140),
                    new Point2D(-40, -140),
                    new Point2D(-40, 40),
                    new Point2D(40, 40),
                    new Point2D(40, -140),
                    new Point2D(120, -140),
                    new Point2D(120, 130),
                    new Point2D(-120, 130)
                },
                new List<Point2D>
                {
                    new Point2D(50, 100),
                    new Point2D(150, 100),
                    new Point2D(150, 0),
                    new Point2D(200, 50),
                    new Point2D(100, 150)
                }
            };

            _bgDirty = true;
            RebuildQuadtree();
            UpdateClipping();
        }

        private void GenerateBigData(int count)
        {
            var rnd = new Random(42);
            _segments = new Segment2D[count];
            for (int i = 0; i < count; i++)
            {
                double cx = (rnd.NextDouble() - 0.5) * 2000;
                double cy = (rnd.NextDouble() - 0.5) * 2000;
                double dx = (rnd.NextDouble() - 0.5) * 80;
                double dy = (rnd.NextDouble() - 0.5) * 80;
                _segments[i] = new Segment2D(new Point2D(cx, cy), new Point2D(cx + dx, cy + dy));
            }
            _polygons.Clear();
            _bgDirty = true;
            RebuildQuadtree();
            UpdateClipping();
        }

        private void RebuildQuadtree()
        {
            if (_segments.Length == 0)
            {
                _quadtree = null;
                return;
            }
            var world = new ClipRect(-1500, -1500, 1500, 1500);
            _quadtree = new Quadtree(_segments, world, (int)_numTreeDepth.Value, 64);
        }
        
        private void BtnLoadFile_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            try
            {
                var lines = File.ReadAllLines(ofd.FileName)
                                .Select(l => l.Trim())
                                .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("#"))
                                .ToList();

                int n = int.Parse(lines[0], CultureInfo.InvariantCulture);
                var segs = new List<Segment2D>(n);

                for (int i = 1; i <= n; i++)
                {
                    var p = lines[i].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(s => double.Parse(s, CultureInfo.InvariantCulture))
                                    .ToArray();
                    segs.Add(new Segment2D(new Point2D(p[0], p[1]), new Point2D(p[2], p[3])));
                }

                var w = lines[n + 1].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(s => double.Parse(s, CultureInfo.InvariantCulture))
                                    .ToArray();
                _clipWindow = new ClipRect(w[0], w[1], w[2], w[3]);

                _polygons.Clear();
                if (lines.Count > n + 2)
                {
                    int m = int.Parse(lines[n + 2], CultureInfo.InvariantCulture);
                    var poly = new List<Point2D>(m);
                    for (int i = 0; i < m; i++)
                    {
                        var vp = lines[n + 3 + i].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                                                 .Select(s => double.Parse(s, CultureInfo.InvariantCulture))
                                                 .ToArray();
                        poly.Add(new Point2D(vp[0], vp[1]));
                    }
                    _polygons.Add(poly);
                }

                _segments = segs.ToArray();
                _bgDirty = true;
                RebuildQuadtree();
                UpdateClipping();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка чтения файла: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateClipping()
        {
            _clippedSegments.Clear();
            var activeStats = _useLiangBarsky ? _lbStats : _scStats;
            activeStats.Reset();

            var sw = Stopwatch.StartNew();

            IEnumerable<int> indicesToCheck;
            if (_useQuadtree && _quadtree != null && _segments.Length > 100)
            {
                var candidates = new HashSet<int>();
                _quadtree.Query(in _clipWindow, candidates);
                indicesToCheck = candidates;
                activeStats.RejectedByAABB = _segments.Length - candidates.Count;
            }
            else
            {
                indicesToCheck = Enumerable.Range(0, _segments.Length);
            }

            long ops = 0;
            foreach (int idx in indicesToCheck)
            {
                bool ok = _useLiangBarsky
                    ? LineClipping.ClipLiangBarsky(in _segments[idx], in _clipWindow, out Segment2D res, ref ops)
                    : LineClipping.ClipSutherlandCohen(in _segments[idx], in _clipWindow, out res, ref ops);

                if (ok)
                {
                    _clippedSegments.Add(res);
                    activeStats.AcceptedCount++;
                }
            }

            _clippedPolygons.Clear();
            foreach (var poly in _polygons)
            {
                var parts = PolygonClipping.ClipWeilerAtherton(poly, in _clipWindow);
                _clippedPolygons.AddRange(parts);
            }

            sw.Stop();
            activeStats.MulDivCount = ops;
            activeStats.ElapsedMs = sw.Elapsed.TotalMilliseconds;

            UpdateStatsText(activeStats);
            _canvas.Invalidate();
        }

        private void RunComparisonBenchmark()
        {
            if (_segments.Length == 0) return;

            var sw = Stopwatch.StartNew();
            long scOps = 0; int scAcc = 0;
            for (int i = 0; i < _segments.Length; i++)
                if (LineClipping.ClipSutherlandCohen(in _segments[i], in _clipWindow, out _, ref scOps)) scAcc++;
            sw.Stop();
            double scTime = sw.Elapsed.TotalMilliseconds;

            sw.Restart();
            long lbOps = 0; int lbAcc = 0;
            for (int i = 0; i < _segments.Length; i++)
                if (LineClipping.ClipLiangBarsky(in _segments[i], in _clipWindow, out _, ref lbOps)) lbAcc++;
            sw.Stop();
            double lbTime = sw.Elapsed.TotalMilliseconds;

            MessageBox.Show(
                $"Сравнение на {_segments.Length:N0} отрезках (полный перебор + AABB):\n\n" +
                $"1. Сазерленд-Коэн (Вариант 1):\n" +
                $"   Время: {scTime:F3} мс | Mul/Div: {scOps:N0} | Видимых: {scAcc:N0}\n\n" +
                $"2. Лианг-Барски (Параметрический):\n" +
                $"   Время: {lbTime:F3} мс | Mul/Div: {lbOps:N0} | Видимых: {lbAcc:N0}",
                "Аналитика производительности", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RunAnalyticsExport()
        {
            using var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "benchmark_report.csv" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            var sb = new StringBuilder();
            sb.AppendLine("TestType;ParamValue;SegmentsCount;SC_TimeMs;LB_TimeMs;SC_Ops;LB_Ops");

            var rnd = new Random(42);
            var maxSegs = new Segment2D[500_000];
            for (int i = 0; i < maxSegs.Length; i++)
            {
                double cx = (rnd.NextDouble() - 0.5) * 2000;
                double cy = (rnd.NextDouble() - 0.5) * 2000;
                double dx = (rnd.NextDouble() - 0.5) * 80;
                double dy = (rnd.NextDouble() - 0.5) * 80;
                maxSegs[i] = new Segment2D(new Point2D(cx, cy), new Point2D(cx + dx, cy + dy));
            }

            var world = new ClipRect(-1500, -1500, 1500, 1500);
            var win = new ClipRect(-150, -100, 150, 100);

            for (int depth = 1; depth <= 10; depth++)
            {
                var qt = new Quadtree(maxSegs, world, depth, 64);
                var cands = new HashSet<int>();
                var sw = Stopwatch.StartNew();
                qt.Query(in win, cands);
                long scOps = 0;
                foreach (int idx in cands)
                    LineClipping.ClipSutherlandCohen(in maxSegs[idx], in win, out _, ref scOps);
                sw.Stop();
                double scMs = sw.Elapsed.TotalMilliseconds;

                cands.Clear();
                sw.Restart();
                qt.Query(in win, cands);
                long lbOps = 0;
                foreach (int idx in cands)
                    LineClipping.ClipLiangBarsky(in maxSegs[idx], in win, out _, ref lbOps);
                sw.Stop();
                double lbMs = sw.Elapsed.TotalMilliseconds;

                sb.AppendLine($"TreeDepth;{depth};500000;{scMs:F4};{lbMs:F4};{scOps};{lbOps}");
            }

            int[] sizes = { 10_000, 50_000, 100_000, 250_000, 500_000 };
            foreach (int sz in sizes)
            {
                var sub = maxSegs.Take(sz).ToArray();
                var qt = new Quadtree(sub, world, 7, 64);
                var cands = new HashSet<int>();

                var sw = Stopwatch.StartNew();
                qt.Query(in win, cands);
                long scOps = 0;
                foreach (int idx in cands)
                    LineClipping.ClipSutherlandCohen(in sub[idx], in win, out _, ref scOps);
                sw.Stop();
                double scMs = sw.Elapsed.TotalMilliseconds;

                cands.Clear();
                sw.Restart();
                qt.Query(in win, cands);
                long lbOps = 0;
                foreach (int idx in cands)
                    LineClipping.ClipLiangBarsky(in sub[idx], in win, out _, ref lbOps);
                sw.Stop();
                double lbMs = sw.Elapsed.TotalMilliseconds;

                sb.AppendLine($"DataDensity;{sz};{sz};{scMs:F4};{lbMs:F4};{scOps};{lbOps}");
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Данные для графиков отчета успешно сохранены в CSV.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void UpdateStatsText(ClipStats stats)
        {
            string algoName = _useLiangBarsky ? "Лианг-Барски" : "Сазерленд-Коэн";
            _lblStats.Text =
                $"Алгоритм: {algoName}\n" +
                $"Всего отрезков: {_segments.Length:N0}\n" +
                $"Отброшено Quadtree: {stats.RejectedByAABB:N0}\n" +
                $"Видимых отрезков: {stats.AcceptedCount:N0}\n" +
                $"Операций Mul/Div: {stats.MulDivCount:N0}\n" +
                $"Время отсечения: {stats.ElapsedMs:F3} мс\n" +
                $"Контуров полигона: {_clippedPolygons.Count}\n\n" +
                $"Окно отсечения:\n" +
                $"X: [{_clipWindow.XMin:F1} .. {_clipWindow.XMax:F1}]\n" +
                $"Y: [{_clipWindow.YMin:F1} .. {_clipWindow.YMax:F1}]\n\n" +
                $"Управление:\n" +
                $"• ЛКМ по вершине отрезка — двигать отрезок\n" +
                $"• ЛКМ внутри окна — двигать окно\n" +
                $"• ПКМ — двигать координатную сетку\n" +
                $"• Колесо мыши — масштаб ({_scale:F2}x)";
        }

                private PointF WorldToScreen(double wx, double wy)
        {
            return new PointF(
                (float)(_panOffset.X + wx * _scale),
                (float)(_panOffset.Y - wy * _scale)
            );
        }

        private Point2D ScreenToWorld(int sx, int sy)
        {
            return new Point2D(
                (sx - _panOffset.X) / _scale,
                (_panOffset.Y - sy) / _scale
            );
        }

        private void RebuildBackgroundCache()
        {
            if (_canvas.Width <= 0 || _canvas.Height <= 0) return;
            _bgCache?.Dispose();
            _bgCache = new Bitmap(_canvas.Width, _canvas.Height);

            using var g = Graphics.FromImage(_bgCache);
            g.Clear(Color.White);
            g.SmoothingMode = _segments.Length > 5000 ? SmoothingMode.None : SmoothingMode.AntiAlias;

            DrawCoordinateGrid(g);

            using (var penPolyOrig = new Pen(Color.Gray, 1.5f) { DashStyle = DashStyle.Dash })
            {
                foreach (var poly in _polygons)
                {
                    if (poly.Count < 2) continue;
                    var pts = poly.Select(p => WorldToScreen(p.X, p.Y)).ToArray();
                    g.DrawPolygon(penPolyOrig, pts);
                }
            }

            int drawLimit = Math.Min(_segments.Length, 15000);
            using (var penOrig = new Pen(Color.FromArgb(130, 231, 76, 60), 1f))
            using (var brushEnd = new SolidBrush(Color.FromArgb(180, 192, 57, 43)))
            {
                for (int i = 0; i < drawLimit; i++)
                {
                    var s = _segments[i];
                    var p1 = WorldToScreen(s.P1.X, s.P1.Y);
                    var p2 = WorldToScreen(s.P2.X, s.P2.Y);
                    g.DrawLine(penOrig, p1, p2);
                    if (_segments.Length <= 200)
                    {
                        g.FillEllipse(brushEnd, p1.X - 3, p1.Y - 3, 6, 6);
                        g.FillEllipse(brushEnd, p2.X - 3, p2.Y - 3, 6, 6);
                    }
                }
            }

            _bgDirty = false;
        }

        private void Canvas_Paint(object? sender, PaintEventArgs e)
        {
            if (_bgDirty || _bgCache == null)
                RebuildBackgroundCache();

            var g = e.Graphics;
            if (_bgCache != null)
                g.DrawImageUnscaled(_bgCache, 0, 0);

            g.SmoothingMode = _segments.Length > 5000 ? SmoothingMode.None : SmoothingMode.AntiAlias;

            if (_clippedPolygons.Count > 0)
            {
                using var path = new GraphicsPath(FillMode.Alternate);
                using var brushPolyClip = new SolidBrush(Color.FromArgb(90, 46, 204, 113));
                using var penPolyClip = new Pen(Color.FromArgb(39, 174, 96), 2.5f);

                foreach (var poly in _clippedPolygons)
                {
                    if (poly.Count < 3) continue;
                    var pts = poly.Select(p => WorldToScreen(p.X, p.Y)).ToArray();
                    path.AddPolygon(pts);
                }

                g.FillPath(brushPolyClip, path);
                g.DrawPath(penPolyClip, path);
            }

            using (var penClip = new Pen(Color.FromArgb(0, 180, 60), _segments.Length > 5000 ? 1.5f : 2.5f))
            using (var brushDot = new SolidBrush(Color.DarkGreen))
            {
                foreach (var s in _clippedSegments)
                {
                    var p1 = WorldToScreen(s.P1.X, s.P1.Y);
                    var p2 = WorldToScreen(s.P2.X, s.P2.Y);
                    if (s.IsDegeneratePoint)
                        g.FillEllipse(brushDot, p1.X - 4, p1.Y - 4, 8, 8);
                    else
                        g.DrawLine(penClip, p1, p2);
                }
            }

            var topLeft = WorldToScreen(_clipWindow.XMin, _clipWindow.YMax);
            var botRight = WorldToScreen(_clipWindow.XMax, _clipWindow.YMin);
            using (var penWin = new Pen(Color.RoyalBlue, 2.5f))
            {
                g.DrawRectangle(penWin, topLeft.X, topLeft.Y, botRight.X - topLeft.X, botRight.Y - topLeft.Y);
            }
        }

        private void DrawCoordinateGrid(Graphics g)
        {
            double step = 50;
            if (_scale < 0.5) step = 200;
            else if (_scale > 3.0) step = 20;

            using var penGrid = new Pen(Color.FromArgb(235, 235, 235), 1f);
            using var penAxis = new Pen(Color.Black, 1.5f);
            using var font = new Font("Segoe UI", 8f);
            using var brush = new SolidBrush(Color.DimGray);

            var topLeft = ScreenToWorld(0, 0);
            var botRight = ScreenToWorld(_canvas.Width, _canvas.Height);

            double startX = Math.Floor(topLeft.X / step) * step;
            for (double x = startX; x <= botRight.X; x += step)
            {
                float sx = WorldToScreen(x, 0).X;
                g.DrawLine(penGrid, sx, 0, sx, _canvas.Height);
                if (!MathEps.IsZero(x))
                    g.DrawString(x.ToString("0"), font, brush, sx + 2, _panOffset.Y + 2);
            }

            double startY = Math.Floor(botRight.Y / step) * step;
            for (double y = startY; y <= topLeft.Y; y += step)
            {
                float sy = WorldToScreen(0, y).Y;
                g.DrawLine(penGrid, 0, sy, _canvas.Width, sy);
                if (!MathEps.IsZero(y))
                    g.DrawString(y.ToString("0"), font, brush, _panOffset.X + 4, sy - 14);
            }

            g.DrawLine(penAxis, 0, _panOffset.Y, _canvas.Width, _panOffset.Y);
            g.DrawLine(penAxis, _panOffset.X, 0, _panOffset.X, _canvas.Height);
        }

        private void Canvas_MouseDown(object? sender, MouseEventArgs e)
        {
            _lastMousePos = e.Location;
            if (e.Button == MouseButtons.Left)
            {
                if (_segments.Length <= 500)
                {
                    for (int i = 0; i < _segments.Length; i++)
                    {
                        var sp1 = WorldToScreen(_segments[i].P1.X, _segments[i].P1.Y);
                        double dx1 = sp1.X - e.X, dy1 = sp1.Y - e.Y;
                        if (dx1 * dx1 + dy1 * dy1 <= 64.0)
                        {
                            _dragSegIndex = i;
                            _dragEndpoint = 1;
                            return;
                        }
                        var sp2 = WorldToScreen(_segments[i].P2.X, _segments[i].P2.Y);
                        double dx2 = sp2.X - e.X, dy2 = sp2.Y - e.Y;
                        if (dx2 * dx2 + dy2 * dy2 <= 64.0)
                        {
                            _dragSegIndex = i;
                            _dragEndpoint = 2;
                            return;
                        }
                    }
                }

                var wp = ScreenToWorld(e.X, e.Y);
                if (_clipWindow.ContainsPoint(wp))
                    _isDraggingWindow = true;
            }
            else if (e.Button == MouseButtons.Right)
            {
                _isPanning = true;
            }
        }

        private void Canvas_MouseMove(object? sender, MouseEventArgs e)
        {
            if (_dragSegIndex >= 0)
            {
                var wp = ScreenToWorld(e.X, e.Y);
                var seg = _segments[_dragSegIndex];
                _segments[_dragSegIndex] = _dragEndpoint == 1
                    ? new Segment2D(wp, seg.P2)
                    : new Segment2D(seg.P1, wp);
                _bgDirty = true;
                RebuildQuadtree();
                UpdateClipping();
            }
            else if (_isDraggingWindow)
            {
                double dx = (e.X - _lastMousePos.X) / _scale;
                double dy = -(e.Y - _lastMousePos.Y) / _scale;
                _clipWindow = new ClipRect(
                    _clipWindow.XMin + dx,
                    _clipWindow.YMin + dy,
                    _clipWindow.XMax + dx,
                    _clipWindow.YMax + dy
                );
                _lastMousePos = e.Location;
                UpdateClipping();
            }
            else if (_isPanning)
            {
                _panOffset.X += e.X - _lastMousePos.X;
                _panOffset.Y += e.Y - _lastMousePos.Y;
                _lastMousePos = e.Location;
                _bgDirty = true;
                _canvas.Invalidate();
            }
        }

        private void Canvas_MouseUp(object? sender, MouseEventArgs e)
        {
            _dragSegIndex = -1;
            _dragEndpoint = 0;
            _isDraggingWindow = false;
            _isPanning = false;
        }

        private void Canvas_MouseWheel(object? sender, MouseEventArgs e)
        {
            double factor = e.Delta > 0 ? 1.15 : 1.0 / 1.15;
            _scale = Math.Clamp(_scale * factor, 0.1, 20.0);
            _bgDirty = true;
            _canvas.Invalidate();
        }
    }
}
