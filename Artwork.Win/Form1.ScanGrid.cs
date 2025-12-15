using System.Drawing;
using System.Windows.Forms;

namespace Artwork.Win;

public partial class Form1
{
    private void ConfigureScanGrid()
    {
        // Configure the existing gridScanLog created by InitializeComponent()
        // Don't create a new instance
     
        // Define columns with correct fill weights per specification
        gridScanLog.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Number",
            HeaderText = "#",
            DataPropertyName = "Number",
            FillWeight = 5,
            MinimumWidth = 50,
            ReadOnly = true
        });

        gridScanLog.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Filename",
            HeaderText = "Filename",
            DataPropertyName = "Filename",
  FillWeight = 30
     });

        gridScanLog.Columns.Add(new DataGridViewTextBoxColumn
    {
            Name = "Artist",
      HeaderText = "Artist",
        DataPropertyName = "Artist",
      FillWeight = 20
        });

        gridScanLog.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "AlbumArtist",
            HeaderText = "Album Artist",
            DataPropertyName = "AlbumArtist",
            FillWeight = 15
        });

        gridScanLog.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Title",
    HeaderText = "Title",
            DataPropertyName = "Title",
  FillWeight = 20
        });

 gridScanLog.Columns.Add(new DataGridViewTextBoxColumn
    {
         Name = "Album",
   HeaderText = "Album",
 DataPropertyName = "Album",
            FillWeight = 15
     });

        gridScanLog.Columns.Add(new DataGridViewTextBoxColumn
   {
            Name = "Artwork",
    HeaderText = "Artwork",
   DataPropertyName = "Artwork",
            FillWeight = 15
   });

        // Style the grid per specification
 gridScanLog.EnableHeadersVisualStyles = false;
gridScanLog.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
    gridScanLog.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(50, 50, 50);
        gridScanLog.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        gridScanLog.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 240, 240);
        gridScanLog.DefaultCellStyle.SelectionBackColor = Color.FromArgb(33, 150, 243);
        gridScanLog.DefaultCellStyle.SelectionForeColor = Color.White;
  gridScanLog.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 250);
  
        // Row height per specification
     gridScanLog.RowTemplate.Height = 32;
        
        // Ensure the grid can handle large datasets efficiently
        // Virtual mode is not needed for hundreds of rows, but we ensure proper scrolling
        gridScanLog.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
    }

    private void AddScanLogEntry(string filename, string artist, string title, string album, string albumArtist, string artwork)
    {
if (gridScanLog == null || gridScanLog.IsDisposed) return;

        int rowNumber = gridScanLog.Rows.Count + 1;
        int rowIndex = gridScanLog.Rows.Add(rowNumber.ToString(), filename, artist, albumArtist, title, album, artwork);
    
        // Auto-scroll to latest entry
        if (gridScanLog.Rows.Count > 0)
 {
            gridScanLog.FirstDisplayedScrollingRowIndex = gridScanLog.Rows.Count - 1;
        }
  }

    private int FindScanLogEntry(string filename)
    {
      if (gridScanLog == null || gridScanLog.IsDisposed) return -1;

        for (int i = 0; i < gridScanLog.Rows.Count; i++)
        {
     var cell = gridScanLog.Rows[i].Cells["Filename"].Value;
 if (cell?.ToString() == filename)
            {
         return i;
     }
        }
        return -1;
}

    private void UpdateScanLogEntry(int rowIndex, string artwork)
    {
 if (gridScanLog == null || gridScanLog.IsDisposed) return;
if (rowIndex < 0 || rowIndex >= gridScanLog.Rows.Count) return;

        gridScanLog.Rows[rowIndex].Cells["Artwork"].Value = artwork;
      
        // Auto-scroll to the updated entry
     if (rowIndex < gridScanLog.Rows.Count)
    {
      gridScanLog.FirstDisplayedScrollingRowIndex = rowIndex;
        }
    }

    private void UpdateScanLogEntryAlbum(int rowIndex, string album)
    {
    if (gridScanLog == null || gridScanLog.IsDisposed) return;
    if (rowIndex < 0 || rowIndex >= gridScanLog.Rows.Count) return;

        gridScanLog.Rows[rowIndex].Cells["Album"].Value = album;
    }

    private void ClearScanLog()
    {
        if (gridScanLog == null || gridScanLog.IsDisposed) return;
        gridScanLog.Rows.Clear();
    }

    private void UpdateRowNumbers()
    {
        if (gridScanLog == null || gridScanLog.IsDisposed) return;
        
        for (int i = 0; i < gridScanLog.Rows.Count; i++)
        {
            if (!gridScanLog.Rows[i].IsNewRow)
            {
                gridScanLog.Rows[i].Cells["Number"].Value = (i + 1).ToString();
            }
        }
    }
}
