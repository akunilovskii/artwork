using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Artwork.Core.Configuration;

namespace Artwork.Win;

public partial class Form1
{
    private Panel? currentSelectedPanel = null;

    private void InitializeNavButtons()
    {
        // Wire up header panels as navigation
        headerScan.Click += (s, e) => NavigateToView("Scan");
        lblHeaderScan.Click += (s, e) => NavigateToView("Scan");
    
        headerSpotify.Click += (s, e) => NavigateToView("Spotify");
        lblHeaderSpotify.Click += (s, e) => NavigateToView("Spotify");
        
        headerSettings.Click += (s, e) => NavigateToView("Settings");
        lblHeaderSettings.Click += (s, e) => NavigateToView("Settings");

        // Set initial active panel
        currentSelectedPanel = headerScan;
        SetPanelSelectedState(headerScan, lblHeaderScan);
    }

    private void NavigateToView(string view)
    {
        ResetHeaderStates();
  
        switch (view)
        {
            case "Scan":
                currentSelectedPanel = headerScan;
                SetPanelSelectedState(headerScan, lblHeaderScan);
                break;
            case "Spotify":
                currentSelectedPanel = headerSpotify;
                SetPanelSelectedState(headerSpotify, lblHeaderSpotify);
                // Playlists are already loaded at startup, no need to reload
                break;
            case "Settings":
                currentSelectedPanel = headerSettings;
                SetPanelSelectedState(headerSettings, lblHeaderSettings);
                break;
        }
  
        ShowView(view);
    }

    private void ResetHeaderStates()
    {
        // Reset Scan
        headerScan.BackColor = Color.FromArgb(240, 240, 240);
        lblHeaderScan.ForeColor = Color.FromArgb(60, 60, 60);
        lblHeaderScan.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
        
        // Reset Spotify
        headerSpotify.BackColor = Color.FromArgb(240, 240, 240);
        lblHeaderSpotify.ForeColor = Color.FromArgb(60, 60, 60);
        lblHeaderSpotify.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
   
        // Reset Settings
        headerSettings.BackColor = Color.FromArgb(240, 240, 240);
        lblHeaderSettings.ForeColor = Color.FromArgb(60, 60, 60);
        lblHeaderSettings.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
    }

    private void SetPanelSelectedState(Panel panel, Label label)
    {
        panel.BackColor = Color.FromArgb(0, 122, 204);
        label.ForeColor = Color.White;
        label.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
    }

    private void ShowView(string view)
    {
        panelScan.Visible = view == "Scan";
        panelSpotify.Visible = view == "Spotify";
        panelSettings.Visible = view == "Settings";
    }
}
