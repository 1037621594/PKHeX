using System;
using System.Windows.Forms;

namespace PKHeX.WinForms.Controls;

/// <summary>
/// ComboBox that hands the drop-down request and typed characters over to a richer picker.
/// </summary>
/// <remarks>
/// The native drop-down list and the native (prefix-only) auto-complete are suppressed, so that the owner can
/// show a picker supporting substring searching. Text edits are blocked to keep the data-bound value consistent;
/// navigation keys (arrows, Tab, Enter, Escape) still behave as usual.
/// Both events are only intercepted when a handler is attached; otherwise the control behaves like a regular <see cref="ComboBox"/>.
/// </remarks>
public class SearchComboBox : ComboBox
{
    private const int CB_SHOWDROPDOWN = 0x014F;

    /// <summary>
    /// Raised when the user requests to open the drop-down list.
    /// </summary>
    public event EventHandler? DropDownRequested;

    /// <summary>
    /// Raised when the user types a printable character; the picker should be opened with <see cref="SearchRequestedEventArgs.Text"/>.
    /// </summary>
    public event EventHandler<SearchRequestedEventArgs>? SearchRequested;

    protected override void WndProc(ref Message m)
    {
        // Swallow the request to show the native list; the handler shows a richer picker instead.
        if (m.Msg == CB_SHOWDROPDOWN && m.WParam != IntPtr.Zero && DropDownRequested is not null)
        {
            DropDownRequested.Invoke(this, EventArgs.Empty);
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (SearchRequested is null)
        {
            base.OnKeyPress(e);
            return;
        }

        // Backspace would edit the bound text; other control characters (Enter/Tab/Escape) do not modify it.
        var editsText = !char.IsControl(e.KeyChar) || e.KeyChar is '\b';
        if (!editsText)
        {
            base.OnKeyPress(e);
            return;
        }

        e.Handled = true;
        if (!char.IsControl(e.KeyChar))
            SearchRequested.Invoke(this, new SearchRequestedEventArgs(e.KeyChar.ToString()));
    }
}

/// <summary>
/// Text that the user typed into a <see cref="SearchComboBox"/>, to be forwarded into the picker's search box.
/// </summary>
public sealed class SearchRequestedEventArgs(string text) : EventArgs
{
    public string Text { get; } = text;
}
