using System;
using System.Windows.Forms;

namespace Artwork.Win;

public partial class Form1
{
 // Try to restore focus to the app and attract user attention
 private void BringAppToFront()
 {
 if (IsDisposed) return;

 try
 {
 if (WindowState == FormWindowState.Minimized)
 WindowState = FormWindowState.Normal;

 // Briefly toggle TopMost to jump in front without permanently staying on top
 var oldTopMost = TopMost;
 TopMost = true;
 Activate();
 BringToFront();
 Focus();
 TopMost = oldTopMost;

 // Flash the taskbar to draw attention in case Windows prevents foreground activation
 FlashWindow(this);
 }
 catch { }
 }

 private static void FlashWindow(Form form)
 {
 try
 {
 var fi = new FLASHWINFO
 {
 cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<FLASHWINFO>(),
 hwnd = form.Handle,
 dwFlags = FLASHW_ALL | FLASHW_TIMERNOFG,
 uCount =3,
 dwTimeout =0
 };
 FlashWindowEx(ref fi);
 }
 catch { }
 }
}
