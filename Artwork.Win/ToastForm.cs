using System;
using System.Drawing;
using System.Windows.Forms;

namespace Artwork.Win
{
    public class ToastForm : Form
    {
        private readonly System.Windows.Forms.Timer _countdownTimer;
        private int _remainingDurationMs;
        private readonly Label _countdownLabel;

        public ToastForm(string message, string title, int duration, Form? parent)
        {
            _remainingDurationMs = duration;

            // --- Form Properties ---
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = SystemColors.Control;
            ControlBox = false; // Hide close, minimize, maximize buttons

            // Size to content automatically
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            MinimumSize = new Size(280, 120);

            // Compute a reasonable max width based on screen working area
            var screen = parent != null ? Screen.FromControl(parent) : Screen.PrimaryScreen;
            int maxWidth = Math.Max(320, Math.Min(600, screen?.WorkingArea.Width - 200 ?? 560));

            // --- Layout Panel ---
            var tableLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 0,
                Padding = new Padding(12),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            tableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Controls.Add(tableLayout);

            // Message row
            tableLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // --- Message Label ---
            var lblMessage = new Label
            {
                Text = message,
                Font = new Font("Segoe UI", 9F),
                ForeColor = SystemColors.ControlText,
                AutoSize = true,
                TextAlign = ContentAlignment.TopLeft,
                Margin = new Padding(0, 0, 0, 8),
                // Limit width so long messages wrap and form grows vertically
                MaximumSize = new Size(maxWidth, 0)
            };
            tableLayout.Controls.Add(lblMessage, 0, 0);

            // Countdown row
            tableLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // --- Countdown Label Panel ---
            var countdownPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            tableLayout.Controls.Add(countdownPanel, 0, 1);

            // --- Countdown Label ---
            _countdownLabel = new Label
            {
                Font = new Font("Segoe UI", 9F),
                ForeColor = SystemColors.ControlDark,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 0, 0, 0)
            };
            countdownPanel.Controls.Add(_countdownLabel);
            UpdateCountdownText(); // Set initial text

            // --- Timer ---
            _countdownTimer = new System.Windows.Forms.Timer
            {
                Interval = 1000
            };
            _countdownTimer.Tick += CountdownTimer_Tick;
        }

        private void UpdateCountdownText()
        {
            var seconds = (_remainingDurationMs + 999) / 1000; // Round up
            _countdownLabel.Text = $"Closing in {seconds}s...";
        }

        private void CountdownTimer_Tick(object? sender, EventArgs e)
        {
            _remainingDurationMs -= 1000;
            if (_remainingDurationMs <= 0)
            {
                Close();
            }
            else
            {
                UpdateCountdownText();
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _countdownTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _countdownTimer?.Dispose();
            }
            base.Dispose(disposing);
        }

        public static void ShowToast(IWin32Window owner, string message, string title, int duration = 2000)
        {
            using var toast = new ToastForm(message, title, duration, owner as Form ?? Form.ActiveForm);
            toast.ShowDialog(owner);
        }
    }
}
