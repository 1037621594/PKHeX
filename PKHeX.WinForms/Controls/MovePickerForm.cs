using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PKHeX.Core;
using PKHeX.Drawing.Misc;

namespace PKHeX.WinForms.Controls;

/// <summary>
/// Move picker shown in place of the native combo box drop-down list.
/// </summary>
/// <remarks>
/// Displays extra move information (type, category, power, accuracy, PP and description), and supports searching and sorting.
/// </remarks>
public sealed class MovePickerForm : Form
{
    private readonly TextBox TB_Search = new();
    private readonly ComboBox CB_Sort = new();
    private readonly CheckBox CHK_Descending = new();
    private readonly DataGridView DGV = new();
    private readonly Label L_Detail = new();

    private readonly List<Entry> Entries;
    private readonly Dictionary<byte, Bitmap?> TypeIcons = [];
    private List<Entry> Displayed = [];

    private bool updating;

    /// <summary>
    /// Move ID that was picked; only meaningful when the dialog result is <see cref="DialogResult.OK"/>.
    /// </summary>
    public ushort SelectedMove { get; private set; }

    private sealed record Entry(ushort Move, string Name, byte Type, MoveDetail? Detail, bool Legal);

    public MovePickerForm(IReadOnlyList<ComboItem> moves, ushort current, EntityContext context, Func<ushort, bool>? isLegal = null, string initialSearch = "")
    {
        SelectedMove = current;
        Entries = new List<Entry>(moves.Count);
        foreach (var item in moves)
        {
            var move = (ushort)item.Value;
            var legal = isLegal?.Invoke(move) ?? true;
            Entries.Add(new Entry(move, item.Text, MoveDetails.GetMoveType(move, context), MoveDetails.Get(move), legal));
        }

        InitializeComponent();
        TB_Search.Text = initialSearch;
        ApplyFilter();
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "选择招式";
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        KeyPreview = true;
        ClientSize = new Size(820, 480);
        MinimumSize = new Size(560, 320);

        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 34,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(6, 6, 6, 4),
        };

        var lblSearch = new Label { Text = "搜索", AutoSize = true, Margin = new Padding(0, 4, 4, 0) };
        TB_Search.Width = 240;
        TB_Search.Margin = new Padding(0, 0, 12, 0);
        TB_Search.TextChanged += (_, _) => ApplyFilter();

        var lblSort = new Label { Text = "排序", AutoSize = true, Margin = new Padding(0, 4, 4, 0) };
        CB_Sort.DropDownStyle = ComboBoxStyle.DropDownList;
        CB_Sort.Width = 110;
        CB_Sort.Margin = new Padding(0, 0, 6, 0);
        CB_Sort.Items.AddRange(new object[] { "编号", "威力", "命中", "PP", "名称", "分类" });
        CB_Sort.SelectedIndex = 0;
        CB_Sort.SelectedIndexChanged += CB_Sort_SelectedIndexChanged;

        CHK_Descending.Text = "降序";
        CHK_Descending.AutoSize = true;
        CHK_Descending.Margin = new Padding(0, 3, 12, 0);
        CHK_Descending.CheckedChanged += CHK_Descending_CheckedChanged;

        var lblHint = new Label
        {
            Text = "单击选择 · 回车确认 · Esc 取消",
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 0),
            ForeColor = SystemColors.GrayText,
        };

        top.Controls.AddRange(new Control[] { lblSearch, TB_Search, lblSort, CB_Sort, CHK_Descending, lblHint });

        DGV.Dock = DockStyle.Fill;
        DGV.ReadOnly = true;
        DGV.AllowUserToAddRows = false;
        DGV.AllowUserToDeleteRows = false;
        DGV.AllowUserToResizeRows = false;
        DGV.RowHeadersVisible = false;
        DGV.MultiSelect = false;
        DGV.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        DGV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        DGV.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        DGV.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        DGV.CellClick += DGV_CellClick;
        DGV.CellMouseEnter += DGV_CellMouseEnter;
        DGV.SelectionChanged += (_, _) => UpdateDetailFromCurrentRow();

        DGV.Columns.AddRange(
            new DataGridViewTextBoxColumn { HeaderText = "编号", Width = 52, SortMode = DataGridViewColumnSortMode.NotSortable },
            new DataGridViewImageColumn { HeaderText = "属性", Width = 44, ImageLayout = DataGridViewImageCellLayout.Zoom, SortMode = DataGridViewColumnSortMode.NotSortable },
            new DataGridViewTextBoxColumn { HeaderText = "名称", Width = 132, SortMode = DataGridViewColumnSortMode.NotSortable },
            new DataGridViewTextBoxColumn { HeaderText = "分类", Width = 50, SortMode = DataGridViewColumnSortMode.NotSortable },
            new DataGridViewTextBoxColumn { HeaderText = "威力", Width = 50, SortMode = DataGridViewColumnSortMode.NotSortable },
            new DataGridViewTextBoxColumn { HeaderText = "命中", Width = 50, SortMode = DataGridViewColumnSortMode.NotSortable },
            new DataGridViewTextBoxColumn { HeaderText = "PP", Width = 44, SortMode = DataGridViewColumnSortMode.NotSortable },
            new DataGridViewTextBoxColumn { HeaderText = "说明", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 180, SortMode = DataGridViewColumnSortMode.NotSortable });

        L_Detail.Dock = DockStyle.Bottom;
        L_Detail.Height = 84;
        L_Detail.Padding = new Padding(8, 4, 8, 4);
        L_Detail.AutoSize = false;
        L_Detail.TextAlign = ContentAlignment.TopLeft;

        // The fill control is added first so that the docked edges claim their space before it.
        Controls.Add(DGV);
        Controls.Add(L_Detail);
        Controls.Add(top);

        ResumeLayout(false);
    }

    /// <summary>
    /// Positions the picker right below the <paramref name="anchor"/> control, clamped to the screen.
    /// </summary>
    public void ShowAt(Control anchor)
    {
        var rect = anchor.RectangleToScreen(anchor.ClientRectangle);
        var area = Screen.FromControl(anchor).WorkingArea;

        var x = Math.Max(area.Left, Math.Min(rect.Left, area.Right - Width));
        var y = rect.Bottom;
        if (y + Height > area.Bottom)
            y = Math.Max(area.Top, rect.Top - Height);
        Location = new Point(x, y);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        TB_Search.Focus();
        TB_Search.SelectionStart = TB_Search.Text.Length;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Enter:
                Confirm(DGV.CurrentRow?.Index ?? -1);
                return true;
            case Keys.Escape:
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void CB_Sort_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (updating)
            return;

        // Damaging stats are most useful when the strongest value is shown first.
        updating = true;
        CHK_Descending.Checked = CB_Sort.SelectedIndex is 1 or 2;
        updating = false;

        ApplyFilter();
    }

    private void CHK_Descending_CheckedChanged(object? sender, EventArgs e)
    {
        if (updating)
            return;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var terms = TB_Search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var list = new List<Entry>(Entries.Count);
        foreach (var entry in Entries)
        {
            if (Matches(entry, terms))
                list.Add(entry);
        }

        var sort = CB_Sort.SelectedIndex;
        var descending = CHK_Descending.Checked;
        list.Sort((a, b) =>
        {
            var result = Compare(a, b, sort);
            if (result == 0)
                result = a.Move.CompareTo(b.Move);
            return descending ? -result : result;
        });

        Displayed = list;
        Populate();
    }

    private static int Compare(Entry a, Entry b, int sort) => sort switch
    {
        1 => (a.Detail?.PowerValue ?? 0).CompareTo(b.Detail?.PowerValue ?? 0),
        2 => (a.Detail?.AccuracyValue ?? 0).CompareTo(b.Detail?.AccuracyValue ?? 0),
        3 => (a.Detail?.PPValue ?? 0).CompareTo(b.Detail?.PPValue ?? 0),
        4 => string.CompareOrdinal(a.Name, b.Name),
        5 => (a.Detail?.CategoryOrder ?? 9).CompareTo(b.Detail?.CategoryOrder ?? 9),
        _ => a.Move.CompareTo(b.Move),
    };

    private static bool Matches(Entry entry, string[] terms)
    {
        foreach (var term in terms)
        {
            if (!Matches(entry, term))
                return false;
        }
        return true;
    }

    private static bool Matches(Entry entry, string term)
    {
        if (entry.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            return true;
        if (entry.Move.ToString().Contains(term, StringComparison.Ordinal))
            return true;

        var detail = entry.Detail;
        if (detail is null)
            return false;

        return detail.EnglishName.Contains(term, StringComparison.OrdinalIgnoreCase)
               || detail.Category.Contains(term, StringComparison.Ordinal)
               || detail.Description.Contains(term, StringComparison.Ordinal);
    }

    private void Populate()
    {
        DGV.SuspendLayout();
        DGV.Rows.Clear();
        foreach (var entry in Displayed)
        {
            var detail = entry.Detail;
            var index = DGV.Rows.Add(
                entry.Move.ToString("000"),
                GetTypeIcon(entry.Type),
                entry.Name,
                detail?.Category ?? string.Empty,
                detail?.Power ?? string.Empty,
                detail?.Accuracy ?? string.Empty,
                detail?.PP ?? string.Empty,
                detail?.Description ?? string.Empty);

            var row = DGV.Rows[index];
            row.Tag = entry;
            if (entry.Legal)
                row.DefaultCellStyle.BackColor = WinFormsUtil.ColorValid;
        }
        DGV.ResumeLayout();

        SelectMove(SelectedMove);
    }

    private Bitmap? GetTypeIcon(byte type)
    {
        if (TypeIcons.TryGetValue(type, out var icon))
            return icon;
        icon = TypeSpriteUtil.GetTypeSpriteIconSmall(type);
        TypeIcons[type] = icon;
        return icon;
    }

    private void SelectMove(ushort move)
    {
        var index = Displayed.FindIndex(z => z.Move == move);
        if (index < 0 || index >= DGV.Rows.Count)
        {
            UpdateDetail(null);
            return;
        }

        var row = DGV.Rows[index];
        DGV.CurrentCell = row.Cells[0];
        row.Selected = true;
        DGV.FirstDisplayedScrollingRowIndex = Math.Max(0, index - 2);
    }

    private void UpdateDetailFromCurrentRow() => UpdateDetail(DGV.CurrentRow?.Tag as Entry);

    private void UpdateDetail(Entry? entry)
    {
        if (entry is null)
        {
            L_Detail.Text = string.Empty;
            return;
        }

        var types = GameInfo.Strings.Types;
        var typeName = entry.Type < types.Count ? types[entry.Type] : string.Empty;
        var head = $"{entry.Name}  #{entry.Move:000}  [{typeName}]";

        var detail = entry.Detail;
        if (detail is null)
        {
            L_Detail.Text = head + Environment.NewLine + "（暂无该招式的详细数据）";
            return;
        }

        L_Detail.Text = string.Join(Environment.NewLine,
            $"{head}  {detail.EnglishName}",
            $"分类: {detail.Category}    威力: {detail.Power}    命中: {detail.Accuracy}    PP: {detail.PP}",
            detail.Description);
    }

    private void DGV_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0)
            return;
        Confirm(e.RowIndex);
    }

    private void DGV_CellMouseEnter(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= DGV.Rows.Count)
            return;
        UpdateDetail(DGV.Rows[e.RowIndex].Tag as Entry);
    }

    private void Confirm(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= DGV.Rows.Count)
            return;
        if (DGV.Rows[rowIndex].Tag is not Entry entry)
            return;

        SelectedMove = entry.Move;
        DialogResult = DialogResult.OK;
        Close();
    }
}
