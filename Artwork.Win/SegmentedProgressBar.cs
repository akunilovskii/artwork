using System.ComponentModel;

namespace Artwork.Win;

/// <summary>
/// A custom segmented progress bar control that displays segments and fills them with green as progress increases.
/// Supports both determinate (value-based) and indeterminate (marquee) modes.
/// </summary>
public class SegmentedProgressBar : Control
{
  private const int SegmentCount = 20;
    private const int SegmentSpacing = 4;
    private const int MarqueeSpeed = 50; // milliseconds per frame
    private int _value = 0;
    private int _maximum = 100;
    private Color _fillColor = Color.FromArgb(76, 175, 80); // Green
    private Color _backgroundColor = Color.FromArgb(220, 220, 220); // Light grey
    private bool _isMarquee = false;
    private int _marqueeOffset = 0;
    private System.Windows.Forms.Timer? _marqueeTimer;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
   get => _value;
        set
        {
          if (_value != value)
     {
     _value = Math.Clamp(value, 0, _maximum);
        Invalidate();
  Update(); // Force immediate redraw
    }
      }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Maximum
    {
        get => _maximum;
        set
        {
            if (_maximum != value)
      {
         _maximum = Math.Max(value, 1);
        Invalidate();
      Update();
         }
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor
    {
        get => _fillColor;
        set
 {
      if (_fillColor != value)
 {
     _fillColor = value;
                Invalidate();
    Update();
      }
        }
  }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color SegmentBackColor
    {
   get => _backgroundColor;
        set
        {
            if (_backgroundColor != value)
         {
    _backgroundColor = value;
                Invalidate();
            Update();
         }
        }
    }

    /// <summary>
    /// Gets or sets whether the progress bar displays in marquee (indeterminate) mode
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsMarquee
    {
        get => _isMarquee;
   set
    {
            if (_isMarquee != value)
       {
            _isMarquee = value;
   if (_isMarquee)
         {
        StartMarquee();
      }
      else
     {
    StopMarquee();
          }
     Invalidate();
            }
 }
    }

    public SegmentedProgressBar()
    {
        DoubleBuffered = true;
        Height = 39; // Match scan screen height
        SetStyle(ControlStyles.AllPaintingInWmPaint | 
    ControlStyles.UserPaint | 
           ControlStyles.Opaque, true);
 }

    private void StartMarquee()
    {
        if (_marqueeTimer == null)
        {
            _marqueeTimer = new System.Windows.Forms.Timer();
_marqueeTimer.Interval = MarqueeSpeed;
  _marqueeTimer.Tick += MarqueeTimer_Tick;
        }
        _marqueeOffset = 0;
   _marqueeTimer.Start();
    }

    private void StopMarquee()
    {
        _marqueeTimer?.Stop();
        _marqueeOffset = 0;
    }

    private void MarqueeTimer_Tick(object? sender, EventArgs e)
    {
  _marqueeOffset = (_marqueeOffset + 1) % SegmentCount;
    Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        int controlWidth = Width;
        int controlHeight = Height;
        
        if (controlWidth <= 0 || controlHeight <= 0)
    return;

  // Calculate segment width and distribute remainder to avoid trailing space
        int totalSpacing = (SegmentCount - 1) * SegmentSpacing;  // 19 gaps for 20 segments
   int availableWidth = controlWidth - totalSpacing;
        int baseSegmentWidth = availableWidth / SegmentCount;
  int remainder = availableWidth % SegmentCount;  // Pixels left over from integer division
        
        if (baseSegmentWidth <= 0)
    baseSegmentWidth = 1;

        // Clear background
      e.Graphics.Clear(Color.White);

        if (_isMarquee)
        {
 // Marquee mode: show 5 moving segments
            int marqueeLength = 5;
            int currentX = 0;
            
    for (int i = 0; i < SegmentCount; i++)
        {
        // Distribute remainder pixels: first 'remainder' segments get +1 width
  int segmentWidth = baseSegmentWidth + (i < remainder ? 1 : 0);
   var segmentRect = new Rectangle(currentX, 0, segmentWidth, controlHeight);

  // Determine if this segment should be lit based on marquee position
      int distanceFromMarquee = (i - _marqueeOffset + SegmentCount) % SegmentCount;
         bool isLit = distanceFromMarquee < marqueeLength;

     Color segmentColor = isLit ? _fillColor : _backgroundColor;

                using (var brush = new SolidBrush(segmentColor))
          {
         e.Graphics.FillRectangle(brush, segmentRect);
        }

       // Draw border for each segment
            using var pen = new Pen(Color.FromArgb(180, 180, 180), 1);
          e.Graphics.DrawRectangle(pen, segmentRect);
      
         // Move to next position: segment width + spacing (except after last)
      currentX += segmentWidth;
                if (i < SegmentCount - 1)
  currentX += SegmentSpacing;
            }
        }
    else
        {
            // Normal mode: fill segments based on value
            double fillPercentage = _maximum > 0 ? (double)_value / _maximum : 0;
            int filledSegments = (int)Math.Round(fillPercentage * SegmentCount);

int currentX = 0;
  
  // Draw all segments
            for (int i = 0; i < SegmentCount; i++)
            {
              // Distribute remainder pixels: first 'remainder' segments get +1 width
                int segmentWidth = baseSegmentWidth + (i < remainder ? 1 : 0);
             var segmentRect = new Rectangle(currentX, 0, segmentWidth, controlHeight);

    // Choose color based on whether this segment should be filled
       Color segmentColor = i < filledSegments ? _fillColor : _backgroundColor;

                using (var brush = new SolidBrush(segmentColor))
           {
  e.Graphics.FillRectangle(brush, segmentRect);
  }

       // Draw border for each segment
         using var pen = new Pen(Color.FromArgb(180, 180, 180), 1);
   e.Graphics.DrawRectangle(pen, segmentRect);
        
              // Move to next position: segment width + spacing (except after last)
         currentX += segmentWidth;
 if (i < SegmentCount - 1)
            currentX += SegmentSpacing;
    }
        }
    }

    protected override void OnResize(EventArgs e)
    {
     base.OnResize(e);
        Invalidate();
 Update();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _marqueeTimer?.Stop();
       _marqueeTimer?.Dispose();
          _marqueeTimer = null;
        }
 base.Dispose(disposing);
    }
}