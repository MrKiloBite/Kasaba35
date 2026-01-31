using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Oroboros.Core.Services
{
    public static class Eye
    {
        public static string CaptureScreen()
        {
            // Acquire primary screen bounds
            Rectangle bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);

            // 1. Capture Full Screen
            using (Bitmap fullScreen = new Bitmap(bounds.Width, bounds.Height))
            {
                using (Graphics g = Graphics.FromImage(fullScreen))
                {
                    g.CopyFromScreen(Point.Empty, Point.Empty, bounds.Size);
                }

                // 2. Resize to 1024x576 (16:9 aspect ratio assumed target)
                // Use strict disposal to manage memory on 7.6GB / AMD E1
                using (Bitmap resized = new Bitmap(1024, 576))
                {
                    using (Graphics gResized = Graphics.FromImage(resized))
                    {
                        // Draw with default quality for speed
                        gResized.DrawImage(fullScreen, 0, 0, 1024, 576);
                    }

                    // 3. Compress JPEG Q60
                    ImageCodecInfo jpgEncoder = GetEncoder(ImageFormat.Jpeg);

                    // EncoderParameters is IDisposable? No, but it encapsulates unmanaged memory sometimes.
                    // documentation says EncoderParameters does not implement IDisposable but checking...
                    // Actually EncoderParameters DOES implement IDisposable in .NET Core / 5+ / 8.
                    using (EncoderParameters myEncoderParameters = new EncoderParameters(1))
                    using (EncoderParameter myEncoderParameter = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 60L))
                    {
                        myEncoderParameters.Param[0] = myEncoderParameter;

                        using (MemoryStream ms = new MemoryStream())
                        {
                            resized.Save(ms, jpgEncoder, myEncoderParameters);
                            byte[] byteImage = ms.ToArray();
                            return Convert.ToBase64String(byteImage);
                        }
                    }
                }
            }
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageDecoders();
            foreach (ImageCodecInfo codec in codecs)
            {
                if (codec.FormatID == format.Guid)
                {
                    return codec;
                }
            }
            throw new InvalidOperationException("JPEG Codec not found.");
        }
    }
}
