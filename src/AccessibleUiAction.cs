using System;
using System.Windows.Forms;

namespace VisioNAT
{
    internal static class AccessibleUiAction
    {
        internal static void Run(Control owner, Action action)
        {
            if (owner.IsDisposed || !owner.IsHandleCreated) return;
            if (owner.InvokeRequired)
            {
                try { owner.BeginInvoke((MethodInvoker)delegate { Run(owner, action); }); }
                catch (InvalidOperationException) { }
                return;
            }
            if (owner.Enabled && owner.Visible) action();
        }
    }
}
