using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class ChromeOSSignOut : Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] static extern bool ExitWindowsEx(uint uFlags, uint dwReason);

    Timer hideTimer = new Timer();
    Timer animTimer = new Timer();
    NotifyIcon trayIcon = new NotifyIcon();
    bool waitingForSecondPress = false;
    bool fadingIn = false;
    const double MaxOpacity = 0.88;

    public ChromeOSSignOut() {
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(14, 14, 18);
        this.Opacity = 0;
        this.ForeColor = Color.White;
        this.Size = new Size(460, 140);
        this.TopMost = true;
        this.ShowInTaskbar = false;

        Label msg = new Label() {
            Text = "Press Ctrl+Shift+Q twice to sign out.",
            Font = new Font("Segoe UI", 13.5f, FontStyle.Regular),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        this.Controls.Add(msg);

        // System tray icon with Exit option
        ContextMenu trayMenu = new ContextMenu();
        trayMenu.MenuItems.Add("Exit SignOut Shortcut", (s, e) => {
            trayIcon.Visible = false;
            Application.Exit();
        });
        trayIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        trayIcon.ContextMenu = trayMenu;
        trayIcon.Text = "Ctrl+Shift+Q Sign Out";
        trayIcon.Visible = true;

        // Smooth fade animation timer (60 FPS)
        animTimer.Interval = 15;
        animTimer.Tick += (s, e) => {
            if (fadingIn) {
                if (this.Opacity < MaxOpacity) {
                    this.Opacity = Math.Min(MaxOpacity, this.Opacity + 0.08);
                } else {
                    animTimer.Stop();
                }
            } else {
                if (this.Opacity > 0) {
                    this.Opacity = Math.Max(0, this.Opacity - 0.06);
                } else {
                    animTimer.Stop();
                    this.Hide();
                }
            }
        };

        // Wait 2.5 seconds before fading out
        hideTimer.Interval = 2500;
        hideTimer.Tick += (s, e) => {
            waitingForSecondPress = false;
            hideTimer.Stop();
            fadingIn = false;
            animTimer.Start();
        };

        RegisterHotKey(this.Handle, 1, 0x0002 | 0x0004, 0x51);
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x0312) {
            if (waitingForSecondPress) {
                ExitWindowsEx(0, 0);
            } else {
                waitingForSecondPress = true;
                this.Opacity = 0;
                this.Show();
                fadingIn = true;
                animTimer.Start();
                hideTimer.Start();
            }
        }
        base.WndProc(ref m);
    }

    protected override void SetVisibleCore(bool value) {
        if (!IsHandleCreated) {
            CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    static void Main() {
        Application.Run(new ChromeOSSignOut());
    }
}
