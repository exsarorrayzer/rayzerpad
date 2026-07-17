using System.Windows.Media;

namespace RayzerPad.Models
{
    public class ThemeColors
    {
        public string Name { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public Color BgPrimary { get; set; }
        public Color BgSecondary { get; set; }
        public Color BgTertiary { get; set; }
        public Color TextPrimary { get; set; }
        public Color TextSecondary { get; set; }
        public Color Accent { get; set; }
        public Color Border { get; set; }
        public Color Hover { get; set; }
    }
}
