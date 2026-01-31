namespace Oroboros.Core.Models
{
    public class Command
    {
        public string Action { get; set; } = string.Empty;
        public int X { get; set; }
        public int Y { get; set; }
        public string Text { get; set; } = string.Empty; // For TYPE or KEY_COMBO
        public int Duration { get; set; } // For WAIT
        public string? Target { get; set; }
        public bool UseVision { get; set; }
    }
}
