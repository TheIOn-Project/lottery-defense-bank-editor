using System.Drawing;
using System.Windows.Forms;

namespace StarBank.LotteryDefence
{
    /// <summary>Shared game-styled palette and control helpers for the recovery UI.</summary>
    internal static class LotteryTheme
    {
        public static readonly Color Back = ColorTranslator.FromHtml("#081019");
        public static readonly Color Panel = ColorTranslator.FromHtml("#0D1B2A");
        public static readonly Color PanelEdge = ColorTranslator.FromHtml("#1B4965");
        public static readonly Color Cyan = ColorTranslator.FromHtml("#3BD6FF");
        public static readonly Color Text = ColorTranslator.FromHtml("#C9D8E4");
        public static readonly Color Dim = ColorTranslator.FromHtml("#6E8598");
        public static readonly Color Gold = ColorTranslator.FromHtml("#F4C95D");
        public static readonly Color Green = ColorTranslator.FromHtml("#37E27B");
        public static readonly Color Red = ColorTranslator.FromHtml("#FF5964");

        public static Panel MakePanel(Rectangle bounds)
        {
            var panel = new Panel { Bounds = bounds, BackColor = Panel };
            panel.Paint += (s, e) =>
            {
                using var pen = new Pen(PanelEdge, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            return panel;
        }

        public static Button MakeButton(string text, Rectangle bounds, Color accent)
        {
            var button = new Button
            {
                Text = text,
                Bounds = bounds,
                FlatStyle = FlatStyle.Flat,
                BackColor = Panel,
                ForeColor = accent,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TabStop = false,
            };
            button.FlatAppearance.BorderColor = accent;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = PanelEdge;
            return button;
        }

        public static Label MakeTitle(string text, Point location)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Gold,
                AutoSize = true,
                Location = location,
                BackColor = Color.Transparent,
            };
        }
    }
}
