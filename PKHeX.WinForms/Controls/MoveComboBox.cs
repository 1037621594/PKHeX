using System;
using System.Windows.Forms;

namespace PKHeX.WinForms.Controls;

/// <summary>
/// ComboBox that suppresses the native drop-down list, so that a richer picker can be shown instead.
/// </summary>
/// <remarks>
/// The native list is only suppressed when a <see cref="DropDownRequested"/> handler is attached;
/// otherwise the control behaves like a regular <see cref="ComboBox"/>.
/// </remarks>
public class MoveComboBox : ComboBox
{
    private const int CB_SHOWDROPDOWN = 0x014F;

    /// <summary>
    /// Raised when the user requests to open the drop-down list.
    /// </summary>
    public event EventHandler? DropDownRequested;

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
}
