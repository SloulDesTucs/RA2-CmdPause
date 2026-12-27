using System.Drawing;
using System.Linq;
using System.Windows.Forms;

sealed class ReassignDialog : Form
{
    public ReassignDialog(string newAction, string[] oldActions, string key)
    {
        Text = "Key already assigned";
        ClientSize = new Size(430, 220);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(35, 36, 40);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        Controls.Add(new Label { Text = "This key is already in use", AutoSize = true, Location = new Point(24, 20), ForeColor = Color.FromArgb(255, 224, 70), Font = new Font("Segoe UI", 15, FontStyle.Bold) });
        Label message = new Label
        {
            Text = "“" + key + "” is assigned to " + string.Join(", ", oldActions) + ".\r\n\r\nReassign it to " + newAction + "?",
            Location = new Point(26, 62),
            Size = new Size(380, 76),
            ForeColor = Color.FromArgb(230, 230, 230)
        };
        Controls.Add(message);

        Button cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        cancel.SetBounds(200, 160, 95, 36);
        Style(cancel, false);
        Controls.Add(cancel);
        Button reassign = new Button { Text = "Reassign", DialogResult = DialogResult.Yes };
        reassign.SetBounds(306, 160, 110, 36);
        Style(reassign, true);
        Controls.Add(reassign);
    }

    void Style(Button button, bool accent)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = accent ? Color.FromArgb(215, 55, 35) : Color.FromArgb(130, 130, 130);
        button.BackColor = accent ? Color.FromArgb(203, 43, 28) : Color.FromArgb(55, 55, 58);
        button.ForeColor = accent ? Color.FromArgb(255, 225, 86) : Color.White;
        button.Font = new Font("Segoe UI", 9, FontStyle.Bold);
    }
}
