using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace OBS_Sport_Replay_Controller
{
    public enum ReplaySymbol { None, PlayPause, Restart, PreviousFrame, NextFrame, JumpBack, Minus, Plus, Setup }

    public class RoundedReplayButton : Button
    {
        private Color borderColor = Color.Silver;
        private int borderThickness = 2;
        private int cornerRadius = 9;
        private ReplaySymbol symbol;
        private bool pressed;
        private bool hovered;

        public RoundedReplayButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(38, 43, 50);
            ForeColor = Color.White;
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
        }

        [Category("Appearance"), DefaultValue(typeof(Color), "Silver")]
        public Color BorderColor { get => borderColor; set { if (borderColor != value) { borderColor = value; Invalidate(); } } }

        [Category("Appearance"), DefaultValue(2)]
        public int BorderThickness { get => borderThickness; set { int next = Math.Clamp(value, 0, 20); if (borderThickness != next) { borderThickness = next; Invalidate(); } } }

        [Category("Appearance"), DefaultValue(9)]
        public int CornerRadius { get => cornerRadius; set { int next = Math.Clamp(value, 0, 100); if (cornerRadius != next) { cornerRadius = next; Invalidate(); } } }

        [Category("Appearance"), DefaultValue(ReplaySymbol.None)]
        public ReplaySymbol Symbol { get => symbol; set { if (symbol != value) { symbol = value; Invalidate(); } } }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width < 2 || ClientSize.Height < 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = DeviceDpi / 96F;
            float thickness = Math.Min(borderThickness * scale, Math.Min(Width, Height) / 3F);
            float inset = Math.Max(0.5F, thickness / 2F);
            RectangleF bounds = new(inset, inset, Math.Max(1, Width - 2 * inset - 1), Math.Max(1, Height - 2 * inset - 1));
            float radius = Math.Min(cornerRadius * scale, Math.Min(bounds.Width, bounds.Height) / 2F);
            using GraphicsPath path = new();
            if (radius < 1) path.AddRectangle(bounds);
            else
            {
                float d = radius * 2;
                path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
                path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
                path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
            }
            Color fill = !Enabled ? SystemColors.ControlDarkDark : pressed ? ControlPaint.Dark(BackColor) : hovered ? ControlPaint.Light(BackColor, 0.18F) : BackColor;
            using SolidBrush background = new(fill);
            g.FillPath(background, path);
            if (thickness > 0) { using Pen outline = new(borderColor, thickness); g.DrawPath(outline, path); }

            int iconSize = Math.Max(8, (int)Math.Min(26 * scale, Math.Min(Width * 0.32F, Height * 0.42F)));
            int textHeight = Math.Max(1, TextRenderer.MeasureText(g, Text, Font, new Size(Math.Max(1, Width - 8), Height), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Height);
            int top = Math.Max(2, (Height - iconSize - textHeight - (int)(2 * scale)) / 2);
            if (symbol != ReplaySymbol.None)
            {
                DrawSymbol(g, new Rectangle((Width - iconSize) / 2, top, iconSize, iconSize));
            }
            else iconSize = 0;
            Rectangle textBounds = new(3, top + iconSize, Math.Max(1, Width - 6), Math.Max(1, Height - top - iconSize - 2));
            TextRenderer.DrawText(g, Text, Font, textBounds, Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -4, -4));
        }

        private void DrawSymbol(Graphics g, Rectangle rect)
        {
            var state = g.Save();
            g.TranslateTransform(rect.X, rect.Y);
            g.ScaleTransform(rect.Width / 28F, rect.Height / 28F);
            using Pen pen = new(Enabled ? ForeColor : SystemColors.GrayText, 2.4F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            using SolidBrush brush = new(pen.Color);
            switch (symbol)
            {
                case ReplaySymbol.PlayPause:
                    g.FillPolygon(brush, new[] { new PointF(3, 5), new PointF(3, 23), new PointF(15, 14) });
                    g.FillRectangle(brush, 18, 5, 3, 18); g.FillRectangle(brush, 23, 5, 3, 18); break;
                case ReplaySymbol.Restart:
                case ReplaySymbol.JumpBack:
                    g.DrawArc(pen, 5, 5, 18, 18, -70, 300);
                    g.DrawLines(pen, new[] { new PointF(4, 4), new PointF(5, 11), new PointF(11, 9) });
                    if (symbol == ReplaySymbol.JumpBack) g.DrawLine(pen, 10, 15, 18, 15);
                    break;
                case ReplaySymbol.PreviousFrame:
                    g.DrawLine(pen, 5, 6, 5, 22); g.FillPolygon(brush, new[] { new PointF(8, 14), new PointF(22, 5), new PointF(22, 23) }); break;
                case ReplaySymbol.NextFrame:
                    g.DrawLine(pen, 23, 6, 23, 22); g.FillPolygon(brush, new[] { new PointF(20, 14), new PointF(6, 5), new PointF(6, 23) }); break;
                case ReplaySymbol.Minus: g.DrawLine(pen, 5, 14, 23, 14); break;
                case ReplaySymbol.Plus: g.DrawLine(pen, 5, 14, 23, 14); g.DrawLine(pen, 14, 5, 14, 23); break;
                case ReplaySymbol.Setup:
                    g.DrawEllipse(pen, 7, 7, 14, 14); g.DrawEllipse(pen, 11, 11, 6, 6);
                    for (int i = 0; i < 8; i++) { double angle = i * Math.PI / 4; g.DrawLine(pen, 14 + (float)Math.Cos(angle) * 9, 14 + (float)Math.Sin(angle) * 9, 14 + (float)Math.Cos(angle) * 12, 14 + (float)Math.Sin(angle) * 12); }
                    break;
            }
            g.Restore(state);
        }
    }
}
