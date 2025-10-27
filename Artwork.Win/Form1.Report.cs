using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Artwork.Core.Services;

namespace Artwork.Win;

public partial class Form1
{
 private async Task ShowEmbeddedReportAsync()
 {
 try
 {
 var report = _services.GetRequiredService<IReportService>();
 var reportData = report.GetReportData();
 var html = report.GenerateHtml(reportData);

 // Initialize WebView2 if not already done
 if (webViewReport == null)
 {
 webViewReport = new Microsoft.Web.WebView2.WinForms.WebView2
 {
 Dock = DockStyle.Fill
 };
 panelReport.Controls.Add(webViewReport);

 // Ensure CoreWebView2 is initialized asynchronously
 await webViewReport.EnsureCoreWebView2Async(null);
 }

 // Ensure CoreWebView2 is initialized before using it
 if (webViewReport.CoreWebView2 == null)
 {
 await webViewReport.EnsureCoreWebView2Async(null);
 }

 // Display HTML directly without saving to disk
 webViewReport.CoreWebView2.NavigateToString(html);
 }
 catch (Exception ex)
 {
 MessageBox.Show(this, $"Failed to load report: {ex.Message}", "Report", MessageBoxButtons.OK, MessageBoxIcon.Error);
 }
 }
}
