using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RemoteGuard
{
    public class DialogHeader : Control
    {
        private readonly string _title;
        private readonly string _subtitle;
        private readonly IconButton _closeButton;

        public event EventHandler CloseRequested;

        public DialogHeader(string title, string subtitle, bool showClose)
        {
            _title = title ?? string.Empty;
            _subtitle = subtitle ?? string.Empty;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Height = 76;
            if (showClose)
            {
                _closeButton = new IconButton();
                _closeButton.Glyph = Glyph.Close;
                _closeButton.CloseLook = true;
                _closeButton.Size = new Size(32, 32);
                _closeButton.Click += delegate
                {
                    EventHandler handler = CloseRequested;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                };
                Controls.Add(_closeButton);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_closeButton != null)
            {
                _closeButton.Location = new Point(Width - Ui.SI(20) - _closeButton.Width, Ui.SI(18));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Ui.BeginWindowDrag(this);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ui.DrawTextLeft(g, _title, Theme.FDialogTitle, Theme.Text, 26f, 13f, w - 88f, 30f);
            Ui.DrawTextLeft(g, _subtitle, Theme.FPageSub, Theme.Secondary, 27f, 42f, w - 88f, 20f);
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                g.DrawLine(pen, 0f, h - 1f, w, h - 1f);
            }
        }
    }

    public class ScanDialog : Form
    {
        private readonly ScanResult _result;
        private readonly List<CandidateRow> _rows = new List<CandidateRow>();
        private readonly DialogHeader _header;
        private readonly CardPanel _listCard;
        private readonly VerticalStackPanel _list;
        private readonly EmptyStatePanel _empty;
        private readonly Label _countLabel;
        private readonly RoundedButton _selectAllButton;
        private readonly RoundedButton _cancelButton;
        private readonly RoundedButton _addButton;
        private string[] _selectedPaths = new string[0];

        public string[] SelectedPaths
        {
            get { return _selectedPaths; }
        }

        public ScanDialog(ScanResult result)
        {
            _result = result ?? new ScanResult();
            int alreadyCount = 0;
            foreach (ScanCandidate candidate in _result.Items)
            {
                if (candidate.AlreadyAdded)
                {
                    alreadyCount++;
                }
            }
            string subtitle;
            if (_result.Items.Count == 0)
            {
                subtitle = "扫描用户桌面与公共桌面 · 未发现候选软件";
            }
            else
            {
                subtitle = string.Format("扫描用户桌面与公共桌面 · 发现 {0} 个候选，其中 {1} 个已在守护清单", _result.Items.Count, alreadyCount);
            }

            Text = "扫描桌面远控软件";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Card;
            Font = Theme.FBody;
            KeyPreview = true;
            DoubleBuffered = true;
            Size = new Size(780, 600);
            MinimumSize = new Size(680, 520);
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            _header = new DialogHeader("扫描桌面远控软件", subtitle, true);
            _header.CloseRequested += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(_header);

            _listCard = new CardPanel();
            _listCard.BackColor = Theme.CardAlt;
            _listCard.BorderColor = Theme.Border;
            _listCard.CornerRadius = 14;
            Controls.Add(_listCard);

            _list = new VerticalStackPanel();
            _list.BackColor = Theme.CardAlt;
            _list.Padding = new Padding(10, 8, 8, 8);
            _list.Dock = DockStyle.Fill;
            _listCard.Controls.Add(_list);

            foreach (ScanCandidate candidate in _result.Items)
            {
                CandidateRow row = new CandidateRow(candidate);
                row.CheckedChanged += delegate { UpdateSelectionState(); };
                _rows.Add(row);
                _list.AddRow(row);
            }

            _empty = null;
            if (_result.Items.Count == 0)
            {
                bool isError = !string.IsNullOrEmpty(_result.Error);
                string title = isError ? "桌面扫描未完成" : "桌面上没有发现远控软件";
                string line1 = isError
                    ? _result.Error
                    : string.Format("已检查 {0} 个快捷方式和 {1} 个可执行文件。", _result.ShortcutCount, _result.ExeCount);
                string line2 = "你可以关闭后把 .exe 拖入软件库手动添加，支持 ToDesk、向日葵、AnyDesk、TeamViewer、RustDesk、UU远程等。";
                _empty = new EmptyStatePanel(title, line1, line2, isError);
                _empty.Dock = DockStyle.Fill;
                _listCard.Controls.Add(_empty);
                _empty.BringToFront();
                _list.Visible = false;
            }

            _countLabel = new Label();
            _countLabel.AutoSize = false;
            _countLabel.BackColor = Color.Transparent;
            _countLabel.Font = Theme.FSmall;
            _countLabel.ForeColor = Theme.Secondary;
            _countLabel.TextAlign = ContentAlignment.MiddleLeft;
            _countLabel.Text = "已选择 0 项";
            Controls.Add(_countLabel);

            _selectAllButton = new RoundedButton();
            _selectAllButton.Kind = ButtonKind.Ghost;
            _selectAllButton.Font = Theme.FButtonSmall;
            _selectAllButton.Text = "全选";
            _selectAllButton.Size = new Size(72, 32);
            _selectAllButton.Click += SelectAllClicked;
            Controls.Add(_selectAllButton);

            _cancelButton = new RoundedButton();
            _cancelButton.Kind = ButtonKind.Outline;
            _cancelButton.Font = Theme.FButtonSmall;
            _cancelButton.Text = "取消";
            _cancelButton.Size = new Size(86, 36);
            _cancelButton.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(_cancelButton);

            _addButton = new RoundedButton();
            _addButton.Kind = ButtonKind.Primary;
            _addButton.Text = "添加所选";
            _addButton.Size = new Size(124, 36);
            _addButton.Enabled = false;
            _addButton.Click += AddClicked;
            Controls.Add(_addButton);
            AcceptButton = _addButton;
            CancelButton = _cancelButton;

            UpdateSelectionState();
            if (Math.Abs(Ui.Scale - 1f) > 0.0001f)
            {
                Scale(new SizeF(Ui.Scale, Ui.Scale));
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateShape();
            _list.LayoutRows();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateShape();
            if (_header == null)
            {
                return;
            }
            float lw = ClientSize.Width / Ui.Scale;
            float lh = ClientSize.Height / Ui.Scale;
            _header.SetBounds(0, 0, Ui.SI(lw), Ui.SI(76f));
            float listTop = 84f;
            float bottomY = lh - 66f;
            float listHeight = Math.Max(120f, bottomY - 16f - listTop);
            _listCard.SetBounds(Ui.SI(22f), Ui.SI(listTop), Ui.SI(lw - 44f), Ui.SI(listHeight));
            _countLabel.SetBounds(Ui.SI(26f), Ui.SI(bottomY), Ui.SI(152f), Ui.SI(36f));
            _selectAllButton.SetBounds(Ui.SI(184f), Ui.SI(bottomY + 2f), Ui.SI(72f), Ui.SI(32f));
            _addButton.Location = new Point(Ui.SI(lw - 22f) - _addButton.Width, Ui.SI(bottomY));
            _cancelButton.Location = new Point(_addButton.Left - Ui.SI(10f) - _cancelButton.Width, Ui.SI(bottomY));
            if (_list != null)
            {
                _list.LayoutRows();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.None)
            {
                DialogResult = DialogResult.Cancel;
            }
            base.OnFormClosing(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            float w, h;
            Ui.BeginPaint(g, this, out w, out h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Ui.RoundedPath(new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 16f))
            using (Pen pen = new Pen(Theme.BorderStrong, 1f))
            {
                g.DrawPath(pen, path);
            }
        }

        private void UpdateShape()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }
            Region old = Region;
            using (GraphicsPath path = Ui.RoundedPath(new RectangleF(0f, 0f, Width, Height), 16f * Ui.Scale))
            {
                Region = new Region(path);
            }
            if (old != null)
            {
                old.Dispose();
            }
        }

        private void SelectAllClicked(object sender, EventArgs e)
        {
            bool anyAddable = false;
            bool allChecked = true;
            foreach (CandidateRow row in _rows)
            {
                if (row.Candidate.AlreadyAdded)
                {
                    continue;
                }
                anyAddable = true;
                if (!row.Checked)
                {
                    allChecked = false;
                    break;
                }
            }
            if (!anyAddable)
            {
                return;
            }
            bool target = !allChecked;
            foreach (CandidateRow row in _rows)
            {
                if (!row.Candidate.AlreadyAdded)
                {
                    row.Checked = target;
                    row.Candidate.Selected = target;
                }
            }
            UpdateSelectionState();
        }

        private void AddClicked(object sender, EventArgs e)
        {
            List<string> selected = new List<string>();
            foreach (CandidateRow row in _rows)
            {
                if (row.Checked && !row.Candidate.AlreadyAdded)
                {
                    selected.Add(row.Candidate.Path);
                }
            }
            if (selected.Count == 0)
            {
                return;
            }
            _selectedPaths = selected.ToArray();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void UpdateSelectionState()
        {
            int selectedCount = 0;
            int addableCount = 0;
            bool allChecked = true;
            foreach (CandidateRow row in _rows)
            {
                if (row.Candidate.AlreadyAdded)
                {
                    continue;
                }
                addableCount++;
                if (row.Checked)
                {
                    selectedCount++;
                }
                else
                {
                    allChecked = false;
                }
            }
            _countLabel.Text = string.Format("已选择 {0} 项", selectedCount);
            _countLabel.ForeColor = selectedCount > 0 ? Theme.AccentDark : Theme.Secondary;
            _addButton.Text = selectedCount > 0 ? string.Format("添加所选 ({0})", selectedCount) : "添加所选";
            _addButton.Enabled = selectedCount > 0;
            _selectAllButton.Enabled = addableCount > 0;
            _selectAllButton.Text = (addableCount > 0 && allChecked) ? "取消全选" : "全选";
        }
    }
}
