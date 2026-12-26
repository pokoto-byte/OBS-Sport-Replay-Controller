using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace OBS_Sport_Replay_Controller
{
    public class SourceStatusIndicator : Panel
    {
        private Color indicatorColor = Color.Gray;

        public SourceStatusIndicator()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        [Category("Appearance"), DefaultValue(typeof(Color), "Gray")]
        public Color IndicatorColor
        {
            get => indicatorColor;
            set
            {
                if (indicatorColor != value)
                {
                    indicatorColor = value;
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float diameter = Math.Min(12F * DeviceDpi / 96F, Math.Min(ClientSize.Width, ClientSize.Height) - 2F);
            if (diameter <= 0) return;
            using SolidBrush brush = new(indicatorColor);
            e.Graphics.FillEllipse(brush, (ClientSize.Width - diameter) / 2F, (ClientSize.Height - diameter) / 2F, diameter, diameter);
        }
    }
}
