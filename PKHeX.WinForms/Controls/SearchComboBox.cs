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

    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_LBUTTONDBLCLK = 0x0203;

    protected override void WndProc(ref Message m)
    {
        if (DropDownRequested is not null)
        {
            // A mouse click on the arrow button opens the list inside the native control without sending CB_SHOWDROPDOWN,
            // so it has to be intercepted here. For the editable style, clicks on the text area go to the child edit window
            // and never reach this procedure, so any click seen here is on the button.
            if (m.Msg is WM_LBUTTONDOWN or WM_LBUTTONDBLCLK)
            {
                Focus();
                RequestDropDown();
                return;
            }

            // Swallow programmatic requests to show the native list as well (e.g. DroppedDown = true).
            if (m.Msg == CB_SHOWDROPDOWN && m.WParam != IntPtr.Zero)
            {
                RequestDropDown();
                return;
            }
        }
        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // F4 and Alt+Down open the native list.
        if (DropDownRequested is not null && keyData is Keys.F4 or (Keys.Alt | Keys.Down))
        {
            RequestDropDown();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void RequestDropDown()
    {
        // Deferred so that the picker does not open (modally) in the middle of the mouse button / key message.
        if (IsHandleCreated)
            BeginInvoke(() => DropDownRequested?.Invoke(this, EventArgs.Empty));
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
