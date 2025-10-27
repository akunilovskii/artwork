using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Artwork.Core.Configuration;

namespace Artwork.Win;

public partial class Form1
{
    private void InitializeNavButtons()
    {
// Wire up and style nav buttons
        StyleNavButton(btnScan, "Scan");
        btnScan.Dock = DockStyle.Top;
        btnScan.Click += (s, e) =>
        {
   ResetNavButtonStates();
       currentSelectedButton = btnScan;
   SetButtonSelectedState(btnScan);
  ShowView("Scan");
        };

 StyleNavButton(btnReport, "Report");
   btnReport.Dock = DockStyle.Top;
 btnReport.Click += (s, e) =>
        {
   ResetNavButtonStates();
          currentSelectedButton = btnReport;
    SetButtonSelectedState(btnReport);
            ShowView("Report");
  };

        StyleNavButton(btnSpotify, "Spotify");
        btnSpotify.Dock = DockStyle.Top;
        btnSpotify.Click += (s, e) =>
     {
            ResetNavButtonStates();
  currentSelectedButton = btnSpotify;
            SetButtonSelectedState(btnSpotify);
 ShowView("Spotify");
        };

        StyleNavButton(btnSettings, "Settings");
        btnSettings.Dock = DockStyle.Top;
        btnSettings.Click += (s, e) =>
        {
  ResetNavButtonStates();
 currentSelectedButton = btnSettings;
          SetButtonSelectedState(btnSettings);
   ShowView("Settings");
        };

        // Set initial active button
     currentSelectedButton = btnScan;
        SetButtonSelectedState(btnScan);
    }

    private void StyleNavButton(Button btn, string text)
    {
        btn.Text = text;
        btn.FlatStyle = FlatStyle.Flat;
      btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = Color.FromArgb(45, 45, 48);
        btn.ForeColor = Color.FromArgb(200, 200, 200);
    btn.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        btn.TextAlign = ContentAlignment.MiddleLeft;
    btn.Padding = new Padding(20, 0, 0, 0);
   btn.Height = 40;
    }

    private void ResetNavButtonStates()
    {
        btnScan.BackColor = Color.FromArgb(45, 45, 48);
        btnScan.ForeColor = Color.FromArgb(200, 200, 200);
 btnReport.BackColor = Color.FromArgb(45, 45, 48);
    btnReport.ForeColor = Color.FromArgb(200, 200, 200);
        btnSpotify.BackColor = Color.FromArgb(45, 45, 48);
        btnSpotify.ForeColor = Color.FromArgb(200, 200, 200);
        btnSettings.BackColor = Color.FromArgb(45, 45, 48);
        btnSettings.ForeColor = Color.FromArgb(200, 200, 200);
    }

    private void SetButtonSelectedState(Button btn)
    {
        btn.BackColor = Color.FromArgb(0, 122, 204);
        btn.ForeColor = Color.White;
        btn.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
    }

    private void ShowView(string view)
 {
        panelScan.Visible = view == "Scan";
    panelReport.Visible = view == "Report";
        panelSpotify.Visible = view == "Spotify";
        panelSettings.Visible = view == "Settings";

        lblTitle.Text = view switch
        {
            "Report" => "Report",
 "Spotify" => "Spotify Sync",
    "Settings" => "Settings",
 _ => "Scan"
    };

        if (view == "Report")
        {
            _ = ShowEmbeddedReportAsync();
        }
        
        // Removed: Don't reload playlists on navigation - loaded once at startup
    }
}
