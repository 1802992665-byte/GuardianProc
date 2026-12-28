using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal static class DragSource
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        if (args.Length < 2)
        {
            return;
        }
        string file = args[0];
        string resultFile = args[1];
        Form form = new Form();
        form.Text = "DragSource";
        form.FormBorderStyle = FormBorderStyle.None;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(40, 300);
        form.Size = new Size(240, 120);
        form.TopMost = true;
        form.BackColor = Color.FromArgb(47, 128, 237);
        Label label = new Label();
        label.Dock = DockStyle.Fill;
        label.Text = "拖我到右侧窗口";
        label.ForeColor = Color.White;
        label.TextAlign = ContentAlignment.MiddleCenter;
        label.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
        label.BackColor = Color.Transparent;
        label.MouseDown += delegate(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            try
            {
                DataObject data = new DataObject();
                data.SetData(DataFormats.FileDrop, new string[] { file });
                DragDropEffects effect = label.DoDragDrop(data, DragDropEffects.Copy);
                File.WriteAllText(resultFile, effect.ToString());
            }
            catch (Exception ex)
            {
                File.WriteAllText(resultFile, "ERROR: " + ex.Message);
            }
            form.Close();
        };
        form.Controls.Add(label);
        Application.Run(form);
    }
}
