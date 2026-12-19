using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

class SetupWizard : Form {
    int step = 0;
    Label titleLabel = new Label();
    Label descLabel = new Label();
    CheckBox startupCheck = new CheckBox();
    CheckBox launchCheck = new CheckBox();
    ProgressBar progressBar = new ProgressBar();
    Button backBtn = new Button();
    Button nextBtn = new Button();
    Button cancelBtn = new Button();

    string installDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SignOutShortcut"
    );

    public SetupWizard() {
        this.Text = "SignOut Shortcut Setup";
        this.Size = new Size(480, 340);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        Panel header = new Panel();
        header.BackColor = Color.White;
        header.Dock = DockStyle.Top;
        header.Height = 70;

        titleLabel.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        titleLabel.Location = new Point(20, 14);
        titleLabel.AutoSize = true;

        Label subTitle = new Label();
        subTitle.Text = "ChromeOS-style Ctrl+Shift+Q+Q Sign Out Utility";
        subTitle.Font = new Font("Segoe UI", 9);
        subTitle.ForeColor = Color.DimGray;
        subTitle.Location = new Point(22, 42);
        subTitle.AutoSize = true;

        header.Controls.Add(titleLabel);
        header.Controls.Add(subTitle);

        descLabel.Font = new Font("Segoe UI", 10);
        descLabel.Location = new Point(24, 90);
        descLabel.Size = new Size(415, 85);

        startupCheck.Text = "Start automatically when Windows starts";
        startupCheck.Font = new Font("Segoe UI", 9.5f);
        startupCheck.Location = new Point(26, 180);
        startupCheck.AutoSize = true;
        startupCheck.Checked = true;

        launchCheck.Text = "Launch SignOut Shortcut after setup finishes";
        launchCheck.Font = new Font("Segoe UI", 9.5f);
        launchCheck.Location = new Point(26, 208);
        launchCheck.AutoSize = true;
        launchCheck.Checked = true;

        progressBar.Location = new Point(24, 185);
        progressBar.Size = new Size(415, 24);
        progressBar.Style = ProgressBarStyle.Continuous;

        Panel footer = new Panel();
        footer.Dock = DockStyle.Bottom;
        footer.Height = 52;

        backBtn.Text = "< Back";
        backBtn.Size = new Size(80, 28);
        backBtn.Location = new Point(195, 12);
        backBtn.Click += delegate { step--; UpdateStep(); };

        nextBtn.Text = "Next >";
        nextBtn.Size = new Size(85, 28);
        nextBtn.Location = new Point(282, 12);
        nextBtn.Click += NextBtn_Click;

        cancelBtn.Text = "Cancel";
        cancelBtn.Size = new Size(80, 28);
        cancelBtn.Location = new Point(375, 12);
        cancelBtn.Click += delegate { Application.Exit(); };

        footer.Controls.Add(backBtn);
        footer.Controls.Add(nextBtn);
        footer.Controls.Add(cancelBtn);

        this.Controls.Add(header);
        this.Controls.Add(descLabel);
        this.Controls.Add(startupCheck);
        this.Controls.Add(launchCheck);
        this.Controls.Add(progressBar);
        this.Controls.Add(footer);

        UpdateStep();
    }

    void UpdateStep() {
        startupCheck.Visible = false;
        launchCheck.Visible = false;
        progressBar.Visible = false;

        if (step == 0) {
            titleLabel.Text = "Welcome to SignOut Shortcut Setup";
            descLabel.Text = "This wizard will install SignOut Shortcut on your computer.\n\nPressing Ctrl + Shift + Q twice quickly will display a ChromeOS-style overlay and sign you out of Windows.\n\nClick Next to continue.";
            backBtn.Enabled = false;
            nextBtn.Text = "Next >";
        } else if (step == 1) {
            titleLabel.Text = "Installation Options";
            descLabel.Text = "SignOut Shortcut will be installed to:\n" + installDir + "\n\nChoose your preferences below and click Install:";
            startupCheck.Visible = true;
            launchCheck.Visible = true;
            backBtn.Enabled = true;
            nextBtn.Text = "Install";
        } else if (step == 2) {
            titleLabel.Text = "Setup Complete";
            descLabel.Text = "SignOut Shortcut has been successfully installed!\n\nYou can close or exit the app anytime by right-clicking its icon in your bottom-right system tray.";
            backBtn.Visible = false;
            cancelBtn.Visible = false;
            nextBtn.Text = "Finish";
        }
    }

    void NextBtn_Click(object sender, EventArgs e) {
        if (step == 0) {
            step = 1;
            UpdateStep();
        } else if (step == 1) {
            RunInstall();
            step = 2;
            UpdateStep();
        } else {
            if (launchCheck.Checked) {
                Process.Start(Path.Combine(installDir, "SignOut.exe"));
            }
            Application.Exit();
        }
    }

    void RunInstall() {
        progressBar.Visible = true;
        progressBar.Value = 25;

        Process[] procs = Process.GetProcessesByName("SignOut");
        for (int i = 0; i < procs.Length; i++) {
            try { procs[i].Kill(); procs[i].WaitForExit(1000); } catch { }
        }

        Directory.CreateDirectory(installDir);
        string exePath = Path.Combine(installDir, "SignOut.exe");

        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SignOut.exe"))
        using (FileStream fs = new FileStream(exePath, FileMode.Create)) {
            s.CopyTo(fs);
        }
        progressBar.Value = 70;

        string startupLnk = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            "SignOutShortcut.lnk"
        );
        if (startupCheck.Checked) {
            string ps = "Set-Variable -Name s -Value ((New-Object -COM WScript.Shell).CreateShortcut('" + startupLnk + "')); $s.TargetPath='" + exePath + "'; $s.Save()";
            ProcessStartInfo psi = new ProcessStartInfo("powershell", "-NoProfile -Command \"" + ps + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            Process.Start(psi).WaitForExit();
        } else if (File.Exists(startupLnk)) {
            File.Delete(startupLnk);
        }

        progressBar.Value = 100;
    }

    [STAThread]
    static void Main() {
        Application.EnableVisualStyles();
        Application.Run(new SetupWizard());
    }
}
