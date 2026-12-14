using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PKHeX.Core;

namespace PKHeX.WinForms.Controls;

/// <summary>
/// Generic value picker shown in place of the native combo box drop-down list.
/// </summary>
/// <remarks>
/// Lists the values of a <see cref="ComboItem"/> collection, and supports substring searching and sorting.
/// </remarks>
public sealed class ComboPickerForm : Form
{
    private readonly TextBox TB_Search = new();
    private readonly ComboBox CB_Sort = new();
    private readonly CheckBox CHK_Descending = new();
    private readonly DataGridView DGV = new();

    private readonly List<ComboItem> Items;
    private readonly Func<int, string>? GetDescription;
    private List<ComboItem> Displayed = [];

    private bool updating;

    /// <summary>
    /// Value that was picked; only meaningful when the dialog result is <see cref="DialogResult.OK"/>.
    /// </summary>
    public int SelectedValue { get; private set; }

    public ComboPickerForm(IReadOnlyList<ComboItem> items, int current, string title, string initialSearch = "", Func<int, string>? getDescription = null)
    {
        SelectedValue = current;
        Items = new List<ComboItem>(items);
        GetDescription = getDescription;

        InitializeComponent(title);
        TB_Search.Text = initialSearch;
        ApplyFilter();
    }

    private void InitializeComponent(string title)
    {
        SuspendLayout();

        var hasDescription = GetDescription is not null;

        Text = title;
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        KeyPreview = true;
        ClientSize = new Size(hasDescription ? 900 : 420, 460);
        MinimumSize = new Size(hasDescription ? 620 : 300, 260);

        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 34,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(6, 6, 6, 4),
        };

        var lblSearch = new Label { Text = "搜索", AutoSize = true, Margin = new Padding(0, 4, 4, 0) };
        TB_Search.Width = 150;
        TB_Search.Margin = new Padding(0, 0, 12, 0);
        TB_Search.TextChanged += (_, _) => ApplyFilter();

        var lblSort = new Label { Text = "排序", AutoSize = true, Margin = new Padding(0, 4, 4, 0) };
        CB_Sort.DropDownStyle = ComboBoxStyle.DropDownList;
        CB_Sort.Width = 90;
        CB_Sort.Margin = new Padding(0, 0, 6, 0);
        CB_Sort.Items.AddRange(new object[] { "编号", "名称" });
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

        DGV.Columns.AddRange(
            new DataGridViewTextBoxColumn { HeaderText = "编号", Width = 70, SortMode = DataGridViewColumnSortMode.NotSortable });
        if (hasDescription)
        {
            DGV.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "名称", Width = 150, SortMode = DataGridViewColumnSortMode.NotSortable },
                new DataGridViewTextBoxColumn { HeaderText = "说明", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 300, SortMode = DataGridViewColumnSortMode.NotSortable });
        }
        else
        {
            DGV.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "名称", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 140, SortMode = DataGridViewColumnSortMode.NotSortable });
        }

        // The fill control is added first so that the docked edges claim their space before it.
        Controls.Add(DGV);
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

        updating = true;
        CHK_Descending.Checked = false;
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
        var list = new List<ComboItem>(Items.Count);
        foreach (var item in Items)
        {
            if (Matches(item, terms))
                list.Add(item);
        }

        var byName = CB_Sort.SelectedIndex == 1;
        var descending = CHK_Descending.Checked;
        list.Sort((a, b) =>
        {
            var result = byName ? string.CompareOrdinal(a.Text, b.Text) : a.Value.CompareTo(b.Value);
            if (result == 0)
                result = a.Value.CompareTo(b.Value);
            return descending ? -result : result;
        });

        Displayed = list;
        Populate();
    }

    private bool Matches(ComboItem item, string[] terms)
    {
        foreach (var term in terms)
        {
            if (!Matches(item, term))
                return false;
        }
        return true;
    }

    private bool Matches(ComboItem item, string term)
    {
        if (item.Text.Contains(term, StringComparison.OrdinalIgnoreCase) || item.Value.ToString().Contains(term, StringComparison.Ordinal))
            return true;
        var description = GetDescription?.Invoke(item.Value);
        return description is not null && description.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    private void Populate()
    {
        DGV.SuspendLayout();
        DGV.Rows.Clear();
        foreach (var item in Displayed)
        {
            var index = GetDescription is null
                ? DGV.Rows.Add(item.Value.ToString(), item.Text)
                : DGV.Rows.Add(item.Value.ToString(), item.Text, GetDescription(item.Value));
            DGV.Rows[index].Tag = item;
        }
        DGV.ResumeLayout();

        SelectValue(SelectedValue);
    }

    private void SelectValue(int value)
    {
        var index = Displayed.FindIndex(z => z.Value == value);
        if (index < 0 || index >= DGV.Rows.Count)
            return;

        var row = DGV.Rows[index];
        DGV.CurrentCell = row.Cells[0];
        row.Selected = true;
        DGV.FirstDisplayedScrollingRowIndex = Math.Max(0, index - 2);
    }

    private void DGV_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0)
            return;
        Confirm(e.RowIndex);
    }

    private void Confirm(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= DGV.Rows.Count)
            return;
        if (DGV.Rows[rowIndex].Tag is not ComboItem item)
            return;

        SelectedValue = item.Value;
        DialogResult = DialogResult.OK;
        Close();
    }
}
