using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Artwork.Win;

public partial class Form1
{
 // Draws a crisp white checkmark centered in the button, independent of fonts
 private void DrawCheckmarkButton(object? sender, PaintEventArgs e)
 {
 var btn = sender as Button;
 if (btn == null) return;

 e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
 var r = btn.ClientRectangle;
 int pad =10;
 var x1 = r.Left + pad;
 var y1 = r.Top + r.Height /2;
 var x2 = r.Left + r.Width /2 -2;
 var y2 = r.Bottom - pad;
 var x3 = r.Right - pad;
 var y3 = r.Top + pad;

 using var pen = new Pen(Color.White,3.0f)
 {
 StartCap = LineCap.Round,
 EndCap = LineCap.Round,
 LineJoin = LineJoin.Round
 };

 e.Graphics.DrawLines(pen, new[] { new Point(x1, y1), new Point(x2, y2), new Point(x3, y3) });
 }
}
