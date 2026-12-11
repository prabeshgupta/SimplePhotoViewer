// Simple Photo Viewer - C# / WinForms
// - No network access, no file writes, no registry changes. Only reads image files.
// - Formats: JPG, PNG, BMP, GIF (first frame), TIFF, ICO
// - Written in C# 5 so the compiler built into Windows (.NET Framework 4.x) can build it.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Simple Photo Viewer")]
[assembly: System.Reflection.AssemblyProduct("Simple Photo Viewer")]

class PhotoViewer : Form
{
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    static extern int StrCmpLogicalW(string a, string b);

    static readonly string[] Exts = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".ico" };

    List<string> files = new List<string>();
    int index = -1;
    Bitmap img;
    bool fit = true;
    double zoom = 1.0, scale = 1.0;
    bool drag, full;
    Point last;

    ToolStrip tool;
    StatusStrip status;
    ToolStripStatusLabel statusLabel;
    Panel panel;
    PictureBox pb;
    string startPath;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new PhotoViewer(args.Length > 0 ? args[0] : null));
    }

    PhotoViewer(string path)
    {
        startPath = path;
        Text = "Simple Photo Viewer";
        Size = new Size(1000, 700);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;

        Color dark = Color.FromArgb(30, 30, 30);

        panel = new Panel();
        panel.Dock = DockStyle.Fill;
        panel.AutoScroll = true;
        panel.BackColor = dark;

        pb = new PictureBox();
        pb.SizeMode = PictureBoxSizeMode.StretchImage;
        pb.BackColor = dark;
        panel.Controls.Add(pb);

        tool = new ToolStrip();
        tool.GripStyle = ToolStripGripStyle.Hidden;
        AddButton("Open", delegate { OpenDialog(); });
        AddButton("< Prev", delegate { ShowIndex(index - 1); });
        AddButton("Next >", delegate { ShowIndex(index + 1); });
        AddButton("Fit", delegate { SetFit(); });
        AddButton("100%", delegate { SetZoom(1.0); });
        AddButton("Zoom +", delegate { SetZoom(scale * 1.25); });
        AddButton("Zoom -", delegate { SetZoom(scale / 1.25); });
        AddButton("Rotate L", delegate { RotateImage(false); });
        AddButton("Rotate R", delegate { RotateImage(true); });
        AddButton("Fullscreen", delegate { ToggleFullscreen(); });

        status = new StatusStrip();
        statusLabel = new ToolStripStatusLabel("Open a picture (Ctrl+O) or drag one onto this window");
        status.Items.Add(statusLabel);

        // Order matters for docking: Fill first, then the bars
        Controls.Add(panel);
        Controls.Add(tool);
        Controls.Add(status);

        MouseWheel += new MouseEventHandler(OnWheel);
        panel.MouseWheel += new MouseEventHandler(OnWheel);
        pb.MouseWheel += new MouseEventHandler(OnWheel);

        pb.MouseDown += delegate(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { drag = true; last = Cursor.Position; }
        };
        pb.MouseMove += delegate
        {
            if (!drag) return;
            Point p = Cursor.Position;
            int dx = p.X - last.X, dy = p.Y - last.Y;
            last = p;
            Point cur = panel.AutoScrollPosition;
            panel.AutoScrollPosition = new Point(-cur.X - dx, -cur.Y - dy);
        };
        pb.MouseUp += delegate { drag = false; };
        pb.DoubleClick += delegate { ToggleFullscreen(); };

        panel.Resize += delegate { if (fit) UpdateView(); };

        DragEnter += delegate(object s, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        };
        DragDrop += delegate(object s, DragEventArgs e)
        {
            string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped != null && dropped.Length > 0) OpenPath(dropped[0]);
        };

        Shown += delegate { if (!string.IsNullOrEmpty(startPath)) OpenPath(startPath); };
        FormClosed += delegate { if (img != null) img.Dispose(); };
    }

    void AddButton(string text, EventHandler action)
    {
        ToolStripButton b = new ToolStripButton(text);
        b.DisplayStyle = ToolStripItemDisplayStyle.Text;
        b.Click += action;
        tool.Items.Add(b);
    }

    void OnWheel(object s, MouseEventArgs e)
    {
        if (img != null)
        {
            if (e.Delta > 0) SetZoom(scale * 1.15); else SetZoom(scale / 1.15);
        }
        HandledMouseEventArgs h = e as HandledMouseEventArgs;
        if (h != null) h.Handled = true;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Right: case Keys.Space: case Keys.PageDown: ShowIndex(index + 1); return true;
            case Keys.Left: case Keys.Back: case Keys.PageUp: ShowIndex(index - 1); return true;
            case Keys.Home: ShowIndex(0); return true;
            case Keys.End: ShowIndex(files.Count - 1); return true;
            case Keys.F: SetFit(); return true;
            case Keys.D1: SetZoom(1.0); return true;
            case Keys.Add: case Keys.Oemplus: case Keys.Oemplus | Keys.Shift: SetZoom(scale * 1.25); return true;
            case Keys.Subtract: case Keys.OemMinus: SetZoom(scale / 1.25); return true;
            case Keys.R: RotateImage(true); return true;
            case Keys.L: RotateImage(false); return true;
            case Keys.F11: ToggleFullscreen(); return true;
            case Keys.Escape:
                if (full) ToggleFullscreen(); else Close();
                return true;
            case Keys.Control | Keys.O: OpenDialog(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------- Viewing ----------
    void UpdateStatus()
    {
        if (img == null) return;
        string name = Path.GetFileName(files[index]);
        statusLabel.Text = string.Format("{0}   |   {1} of {2}   |   {3} x {4}   |   {5}%",
            name, index + 1, files.Count, img.Width, img.Height, (int)Math.Round(scale * 100));
        Text = name + " - Simple Photo Viewer";
    }

    void UpdateView()
    {
        if (img == null) { pb.Image = null; return; }
        int pw = panel.ClientSize.Width, ph = panel.ClientSize.Height;
        if (pw < 1 || ph < 1) return;

        double s = fit
            ? Math.Min(1.0, Math.Min((double)pw / img.Width, (double)ph / img.Height))
            : zoom;
        scale = s;

        int w = Math.Max(1, (int)(img.Width * s));
        int h = Math.Max(1, (int)(img.Height * s));
        pb.Size = new Size(w, h);
        pb.Location = new Point(Math.Max(0, (pw - w) / 2), Math.Max(0, (ph - h) / 2));
        pb.Image = img;
        UpdateStatus();
    }

    void SetZoom(double z)
    {
        if (img == null) return;
        zoom = Math.Max(0.02, Math.Min(16.0, z));
        fit = false;
        UpdateView();
    }

    void SetFit() { fit = true; UpdateView(); }

    Bitmap LoadImage(string file)
    {
        try
        {
            // Read into memory so the file is never locked
            byte[] bytes = File.ReadAllBytes(file);
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image tmp = Image.FromStream(ms))
            {
                Bitmap bmp = new Bitmap(tmp);
                // Respect phone-camera rotation (EXIF orientation)
                if (Array.IndexOf(tmp.PropertyIdList, 274) >= 0)
                {
                    int o = tmp.GetPropertyItem(274).Value[0];
                    if (o == 3) bmp.RotateFlip(RotateFlipType.Rotate180FlipNone);
                    else if (o == 6) bmp.RotateFlip(RotateFlipType.Rotate90FlipNone);
                    else if (o == 8) bmp.RotateFlip(RotateFlipType.Rotate270FlipNone);
                }
                return bmp;
            }
        }
        catch
        {
            MessageBox.Show("Cannot open this file:\n" + file, "Photo Viewer");
            return null;
        }
    }

    void ShowIndex(int i)
    {
        if (files.Count == 0) return;
        if (i < 0) i = files.Count - 1;
        if (i >= files.Count) i = 0;

        Bitmap bmp = LoadImage(files[i]);
        if (bmp == null) return;

        Bitmap old = img;
        img = bmp;
        index = i;
        fit = true;
        pb.Image = null;
        if (old != null) old.Dispose();
        panel.AutoScrollPosition = new Point(0, 0);
        UpdateView();
    }

    void OpenPath(string p)
    {
        if (string.IsNullOrEmpty(p)) return;
        string dir, sel = null;
        if (Directory.Exists(p)) dir = Path.GetFullPath(p);
        else if (File.Exists(p)) { sel = Path.GetFullPath(p); dir = Path.GetDirectoryName(sel); }
        else return;

        List<string> list = new List<string>();
        foreach (string f in Directory.GetFiles(dir))
        {
            if (Array.IndexOf(Exts, Path.GetExtension(f).ToLowerInvariant()) >= 0) list.Add(f);
        }
        if (list.Count == 0)
        {
            MessageBox.Show("No pictures found in:\n" + dir, "Photo Viewer");
            return;
        }
        list.Sort(delegate(string a, string b)
        {
            return StrCmpLogicalW(Path.GetFileName(a), Path.GetFileName(b));
        });
        files = list;

        int start = 0;
        if (sel != null)
        {
            for (int k = 0; k < list.Count; k++)
            {
                if (string.Equals(list[k], sel, StringComparison.OrdinalIgnoreCase)) { start = k; break; }
            }
        }
        ShowIndex(start);
    }

    void OpenDialog()
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Filter = "Pictures|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.ico|All files|*.*";
            if (dlg.ShowDialog(this) == DialogResult.OK) OpenPath(dlg.FileName);
        }
    }

    void RotateImage(bool right)
    {
        if (img == null) return;
        img.RotateFlip(right ? RotateFlipType.Rotate90FlipNone : RotateFlipType.Rotate270FlipNone);
        UpdateView();
        pb.Refresh();
    }

    void ToggleFullscreen()
    {
        if (!full)
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal;
            WindowState = FormWindowState.Maximized;
            tool.Visible = false;
            status.Visible = false;
            full = true;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = FormWindowState.Normal;
            tool.Visible = true;
            status.Visible = true;
            full = false;
        }
        UpdateView();
    }
}
