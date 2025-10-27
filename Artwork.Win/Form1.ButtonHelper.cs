using System.Drawing.Drawing2D;

namespace Artwork.Win;

public partial class Form1
{
    /// <summary>
    /// Applies rounded corners to a button using a GraphicsPath region.
    /// </summary>
    /// <param name="btn">The button to round</param>
    /// <param name="radius">The corner radius in pixels (default: 8)</param>
    private static void SetRoundedButtonRegion(Button btn, int radius = 8)
    {
        // Subscribe to the resize event to update the region when size changes
        btn.Resize += (s, e) =>
      {
      if (btn.Width > 0 && btn.Height > 0)
         {
             btn.Region = GetRoundedRegion(btn.Width, btn.Height, radius);
    }
        };

        // Set initial region
    if (btn.Width > 0 && btn.Height > 0)
    {
    btn.Region = GetRoundedRegion(btn.Width, btn.Height, radius);
  }
    }

    /// <summary>
    /// Creates a rounded rectangle region using GraphicsPath.
    /// </summary>
    private static Region GetRoundedRegion(int width, int height, int radius)
    {
        var path = new GraphicsPath();
        float diameter = radius * 2f;

        // Top-left corner
     path.AddArc(0, 0, diameter, diameter, 180, 90);
        // Top-right corner
        path.AddArc(width - diameter, 0, diameter, diameter, 270, 90);
      // Bottom-right corner
    path.AddArc(width - diameter, height - diameter, diameter, diameter, 0, 90);
        // Bottom-left corner
        path.AddArc(0, height - diameter, diameter, diameter, 90, 90);

        path.CloseFigure();
        return new Region(path);
    }

    /// <summary>
    /// Applies rounded corners to all action buttons in the form.
    /// </summary>
  private void ApplyRoundedCornersToButtons()
    {
     // Scan page buttons
        SetRoundedButtonRegion(btnScanStart, 8);
     SetRoundedButtonRegion(btnScanReportOnly, 8);

        // Settings page buttons
  SetRoundedButtonRegion(btnSaveSettings, 8);
        SetRoundedButtonRegion(btnTestSpotify, 8);

      // Spotify page buttons
     SetRoundedButtonRegion(btnSpotifyDiscover, 8);
        SetRoundedButtonRegion(btnSpotifyAddSelected, 8);
    }
}
