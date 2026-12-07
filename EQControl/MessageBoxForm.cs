using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace EQControl;

public class MessageBoxForm : Form
{
    private IContainer components = null;

    private GroupBox groupBox1;

    private StatusStrip statusStrip1;

    private Button button2;

    private Button button1;

    private Panel panel1;

    private Label label1;

    public MessageBoxForm()
    {
        InitializeComponent();
        UIStyle.ApplyTheme(this);
        ApplyAppIcon();
    }

    public MessageBoxForm(string message, string button1text, string button2text)
    {
        InitializeComponent();
        UIStyle.ApplyTheme(this);
        ApplyAppIcon();
        button1.BackColor = UIStyle.Accent;
        label1.ForeColor = UIStyle.TextPrimary;
        label1.Text = message;
        label1.Left = (panel1.Width - label1.Width) / 2;
        label1.Top = (panel1.Height - label1.Height) / 2;
        button1.Text = button1text;
        button1.AccessibleName = button1.Text;
        if (button2text == "")
        {
            button2.Visible = false;
            button1.Left = (Width - button1.Width) / 2;
        }
        else
        {
            button2.Text = button2text;
            button2.AccessibleName = button2.Text;
        }
    }

    private void ApplyAppIcon()
    {
        AppIcon.Apply(this);
    }

    public static DialogResult Show(string message, string button1text, string button2text)
    {
        MessageBoxForm messageBoxForm = new MessageBoxForm(message, button1text, button2text);
        return messageBoxForm.ShowDialog();
    }

    private void button1_Click(object sender, EventArgs e)
    {
        Close();
    }

    private void button2_Click(object sender, EventArgs e)
    {
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.groupBox1 = new System.Windows.Forms.GroupBox();
        this.statusStrip1 = new System.Windows.Forms.StatusStrip();
        this.button2 = new System.Windows.Forms.Button();
        this.button1 = new System.Windows.Forms.Button();
        this.panel1 = new System.Windows.Forms.Panel();
        this.label1 = new System.Windows.Forms.Label();
        this.groupBox1.SuspendLayout();
        this.panel1.SuspendLayout();
        base.SuspendLayout();
        this.groupBox1.Controls.Add(this.statusStrip1);
        this.groupBox1.Controls.Add(this.button2);
        this.groupBox1.Controls.Add(this.button1);
        this.groupBox1.Controls.Add(this.panel1);
        this.groupBox1.Dock = System.Windows.Forms.DockStyle.Fill;
        this.groupBox1.Location = new System.Drawing.Point(0, 0);
        this.groupBox1.Name = "groupBox1";
        this.groupBox1.Size = new System.Drawing.Size(375, 207);
        this.groupBox1.TabIndex = 2;
        this.groupBox1.TabStop = false;
        this.statusStrip1.Location = new System.Drawing.Point(3, 182);
        this.statusStrip1.Name = "statusStrip1";
        this.statusStrip1.Size = new System.Drawing.Size(369, 22);
        this.statusStrip1.TabIndex = 3;
        this.statusStrip1.Text = "statusStrip1";
        this.button2.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this.button2.Font = UIStyle.FontBold;
        this.button2.ImeMode = System.Windows.Forms.ImeMode.NoControl;
        this.button2.AccessibleName = button2.Text;
        this.button2.Location = new System.Drawing.Point(208, 123);
        this.button2.Name = "button2";
        this.button2.Size = new System.Drawing.Size(90, 36);
        this.button2.TabIndex = 2;
        this.button2.Text = "button2";
        this.button2.UseVisualStyleBackColor = true;
        this.button1.DialogResult = System.Windows.Forms.DialogResult.OK;
        this.button1.Font = UIStyle.FontBold;
        this.button1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
        this.button1.AccessibleName = button1.Text;
        this.button1.Location = new System.Drawing.Point(82, 123);
        this.button1.Name = "button1";
        this.button1.Size = new System.Drawing.Size(90, 36);
        this.button1.TabIndex = 1;
        this.button1.Text = "button1";
        this.button1.UseVisualStyleBackColor = true;
        this.panel1.Controls.Add(this.label1);
        this.panel1.Font = UIStyle.FontBase;
        this.panel1.Location = new System.Drawing.Point(24, 13);
        this.panel1.Name = "panel1";
        this.panel1.Size = new System.Drawing.Size(330, 104);
        this.panel1.TabIndex = 0;
        this.label1.Dock = System.Windows.Forms.DockStyle.Fill;
        this.label1.Font = UIStyle.FontTitle;
        this.label1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
        this.label1.AccessibleName = label1.Text;
        this.label1.Location = new System.Drawing.Point(0, 0);
        this.label1.Name = "label1";
        this.label1.Size = new System.Drawing.Size(330, 104);
        this.label1.TabIndex = 0;
        this.label1.Text = "label1";
        this.label1.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
        base.AutoScaleDimensions = new System.Drawing.SizeF(96f, 96f);
        base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        base.ClientSize = new System.Drawing.Size(375, 207);
        base.Controls.Add(this.groupBox1);
        base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
        base.AcceptButton = this.button1;
        base.CancelButton = this.button2;
        base.MaximizeBox = false;
        base.MinimizeBox = false;
        base.Name = "MessageBoxForm";
        base.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Messaggio";
        this.groupBox1.ResumeLayout(false);
        this.groupBox1.PerformLayout();
        this.panel1.ResumeLayout(false);
        base.ResumeLayout(false);
    }
}
