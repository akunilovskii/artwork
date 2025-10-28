using System.Drawing;

namespace Artwork.Win;

public partial class Form1
{
 private bool _scanRunning;

 // Applies visual state for disabled look without using Enabled=false
 private void SetButtonSoftDisabled(Button button, bool softDisabled)
 {
 // Determine base color from the styled helpers: if Tag contains original bg, use that; otherwise current BackColor
 var baseBg = (button.Tag is Dictionary<string, object?> bag && bag.TryGetValue("__orig_bg_static", out var staticBg) && staticBg is Color c)
 ? c
 : button.BackColor;

 // Compute derived colors using existing helpers in SettingsUI
 ComputeDisabledColors(baseBg, out var disabledBg, out var disabledFg);

 if (softDisabled)
 {
 button.Tag ??= new Dictionary<string, object?>();
 var tagBag = (Dictionary<string, object?>)button.Tag;
 if (!tagBag.ContainsKey("__orig_fg")) tagBag["__orig_fg"] = button.ForeColor;
 if (!tagBag.ContainsKey("__orig_bg")) tagBag["__orig_bg"] = button.BackColor;
 if (!tagBag.ContainsKey("__orig_bg_static")) tagBag["__orig_bg_static"] = baseBg; // remember themed base
 if (!tagBag.ContainsKey("__orig_hover")) tagBag["__orig_hover"] = button.FlatAppearance.MouseOverBackColor;
 if (!tagBag.ContainsKey("__orig_down")) tagBag["__orig_down"] = button.FlatAppearance.MouseDownBackColor;
 if (!tagBag.ContainsKey("__orig_tabstop")) tagBag["__orig_tabstop"] = button.TabStop;

 // Apply soft-disabled visuals and suppress hover/press highlights
 button.BackColor = disabledBg;
 button.ForeColor = disabledFg;
 button.FlatAppearance.MouseOverBackColor = disabledBg;
 button.FlatAppearance.MouseDownBackColor = disabledBg;

 // Keep enabled to avoid framework disabled rendering, but remove from tab order and show blocked cursor
 button.Enabled = true;
 button.TabStop = false;
 button.Cursor = Cursors.No;
 }
 else
 {
 if (button.Tag is Dictionary<string, object?> restore)
 {
 if (restore.TryGetValue("__orig_bg", out var ob) && ob is Color obc) button.BackColor = obc;
 if (restore.TryGetValue("__orig_fg", out var of) && of is Color ofc) button.ForeColor = ofc;
 if (restore.TryGetValue("__orig_hover", out var oh) && oh is Color ohc) button.FlatAppearance.MouseOverBackColor = ohc;
 if (restore.TryGetValue("__orig_down", out var od) && od is Color odc) button.FlatAppearance.MouseDownBackColor = odc;
 if (restore.TryGetValue("__orig_tabstop", out var ts) && ts is bool tsb) button.TabStop = tsb;
 }
 button.Cursor = Cursors.Default;
 ApplyVisualState(button);
 }
 }

 private void ApplyVisualState(Button button)
 {
 // Respect actual Enabled for final color choice
 var baseBg = (button.Tag is Dictionary<string, object?> bag && bag.TryGetValue("__orig_bg_static", out var staticBg) && staticBg is Color c)
 ? c
 : button.BackColor;
 if (!button.Enabled)
 {
 ComputeDisabledColors(baseBg, out var disabledBg, out var disabledFg);
 button.BackColor = disabledBg;
 button.ForeColor = disabledFg;
 // Ensure hover/press don't change appearance when actually disabled
 button.FlatAppearance.MouseOverBackColor = disabledBg;
 button.FlatAppearance.MouseDownBackColor = disabledBg;
 }
 else
 {
 // Ensure themed buttons keep white text when enabled
 if (baseBg != SystemColors.Control && baseBg != Color.White)
 {
 button.ForeColor = Color.White;
 }
 }
 }

 // Apply centralized styling for Scan screen action buttons
 private void ApplyScanButtonStyles()
 {
 // Left button: Report Only (Primary Blue)
 StyleDockFillButton(btnScanReportOnly, "Report Only", ColorPrimaryBlue, isLeftButton: true);

 // Right button: Scan + Embed (Deep Purple)
 StyleDockFillButton(btnScanStart, "Scan + Embed", ColorDeepPurple, isLeftButton: false);
 }
}
