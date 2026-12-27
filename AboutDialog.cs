using System.Drawing;
using System.Windows.Forms;

sealed class AboutDialog : Form
{
    public AboutDialog()
    {
        Text = "About RA2 - CmdPause";
        ClientSize = new Size(560, 650);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(35, 36, 40);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        Panel banner = new Panel { Bounds = new Rectangle(0, 0, 560, 112), BackColor = Color.FromArgb(17, 17, 19) };
        Controls.Add(banner);
        Panel redRule = new Panel { Bounds = new Rectangle(0, 0, 560, 5), BackColor = Color.FromArgb(205, 44, 30) };
        banner.Controls.Add(redRule);
        banner.Controls.Add(new Label { Text = "Command & Conquer", UseMnemonic = false, AutoSize = true, Location = new Point(28, 20), ForeColor = Color.Silver, Font = new Font("Segoe UI", 9, FontStyle.Bold) });
        banner.Controls.Add(new Label { Text = "RA2 - CmdPause", AutoSize = true, Location = new Point(26, 55), ForeColor = Color.FromArgb(255, 224, 70), Font = new Font("Segoe UI", 24, FontStyle.Bold) });

        Controls.Add(new Label { Text = "MOD AUTHOR", AutoSize = true, Location = new Point(30, 135), ForeColor = Color.FromArgb(255, 210, 70), Font = new Font("Segoe UI", 10, FontStyle.Bold) });
        Controls.Add(new Label { Text = "Sloul Des Tucs", AutoSize = true, Location = new Point(30, 163), ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Regular) });

        Controls.Add(new Label { Text = "CREDITS", AutoSize = true, Location = new Point(30, 204), ForeColor = Color.FromArgb(255, 210, 70), Font = new Font("Segoe UI", 10, FontStyle.Bold) });
        Label credits = new Label { Text = "Includes contributions adapted from cnc-ddraw by FunkyFr3sh and contributors.\r\nDeveloped with assistance from OpenAI Codex.\r\nSee Read me.txt and the Licenses folder for full credits and licence notices.", Location = new Point(30, 232), Size = new Size(500, 70), ForeColor = Color.FromArgb(225, 225, 225) };
        Controls.Add(credits);
        LinkLabel cncLink = new LinkLabel { Text = "cnc-ddraw project", AutoSize = true, Location = new Point(30, 305), LinkColor = Color.FromArgb(0, 210, 230), ActiveLinkColor = Color.FromArgb(255, 224, 70), VisitedLinkColor = Color.FromArgb(0, 210, 230) };
        cncLink.LinkClicked += (s, e) => System.Diagnostics.Process.Start("https://github.com/FunkyFr3sh/cnc-ddraw");
        Controls.Add(cncLink);

        Controls.Add(new Label { Text = "DISCLAIMER", AutoSize = true, Location = new Point(30, 344), ForeColor = Color.FromArgb(255, 210, 70), Font = new Font("Segoe UI", 10, FontStyle.Bold) });
        Label disclaimer = new Label
        {
            Text = "RA2 - CmdPause is an unofficial fan-made utility. It is not affiliated with or endorsed by Electronic Arts or Westwood Studios. Command & Conquer, Red Alert 2, and Yuri’s Revenge are trademarks of their respective owners. No game assets are included. Intended for single-player campaign and skirmish; multiplayer use is unsupported.",
            Location = new Point(30, 372),
            Size = new Size(500, 104),
            ForeColor = Color.FromArgb(225, 225, 225)
        };
        Controls.Add(disclaimer);

        Controls.Add(new Label { Text = "Join us !", AutoSize = true, Location = new Point(30, 484), ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold) });
        Controls.Add(new Label { Text = "Join us at Pause Tacticality for more games and RTS featuring tactical pause:", AutoSize = true, Location = new Point(30, 518), ForeColor = Color.FromArgb(225, 225, 225), Font = new Font("Segoe UI", 9.5f) });
        LinkLabel groupLink = new LinkLabel { Text = "https://steamcommunity.com/groups/pausetacticality", AutoSize = true, Location = new Point(30, 542), LinkColor = Color.FromArgb(0, 210, 230), ActiveLinkColor = Color.FromArgb(255, 224, 70), VisitedLinkColor = Color.FromArgb(0, 210, 230), Font = new Font("Segoe UI", 9.5f) };
        groupLink.LinkClicked += (s, e) => System.Diagnostics.Process.Start("https://steamcommunity.com/groups/pausetacticality");
        Controls.Add(groupLink);

        Button close = new Button { Text = "Close", DialogResult = DialogResult.Cancel };
        close.SetBounds(420, 596, 110, 36);
        close.FlatStyle = FlatStyle.Flat;
        close.FlatAppearance.BorderColor = Color.FromArgb(135, 135, 135);
        close.BackColor = Color.FromArgb(55, 55, 58);
        close.ForeColor = Color.White;
        close.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        Controls.Add(close);
    }
}
