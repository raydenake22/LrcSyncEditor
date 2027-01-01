using System;
using System.Windows.Forms;

namespace LrcSyncEditor.UI
{
    /// <summary>
    /// 「這是什麼」說明模式。開啟後點選任意控制項，顯示該控制項的詳細說明並將該次事件標記為完成。
    /// 詳細說明存放在設計器的 toolTip2 (第一行標題，其餘為說明)，toolTip2 本身停用顯示。
    /// 以 IMessageFilter 在 Form 層統一攔截，不在各控制項散布事件。
    /// </summary>
    public sealed class WhatsThisHelp : IMessageFilter
    {
        private readonly Form _owner;
        private readonly ToolTip _details;
        private bool _active;

        public event Action<bool> ActiveChanged;

        public WhatsThisHelp(Form owner, ToolTip details)
        {
            _owner = owner;
            _details = details;
        }

        public bool Active
        {
            get { return _active; }
        }

        public void Toggle()
        {
            SetActive(!_active);
        }

        public void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            if (_active) Application.AddMessageFilter(this);
            else Application.RemoveMessageFilter(this);
            _owner.Cursor = _active ? Cursors.Help : Cursors.Default;
            ActiveChanged?.Invoke(_active);
        }

        public bool PreFilterMessage(ref Message message)
        {
            const int WM_LBUTTONDOWN = 0x0201;
            const int WM_LBUTTONDBLCLK = 0x0203;
            const int WM_KEYDOWN = 0x0100;
            const int VK_ESCAPE = 0x1B;
            if (!_active) return false;
            if (message.Msg == WM_KEYDOWN && message.WParam.ToInt64() == VK_ESCAPE)
            {
                SetActive(false);
                return true;
            }
            if (message.Msg != WM_LBUTTONDOWN && message.Msg != WM_LBUTTONDBLCLK) return false;
            Control control = Control.FromHandle(message.HWnd);
            string[] help = FindHelp(control);
            SetActive(false);
            if (help != null) MessageBox.Show(_owner, help[1], help[0], MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private string[] FindHelp(Control control)
        {
            while (control != null)
            {
                string text = _details.GetToolTip(control);
                if (!string.IsNullOrEmpty(text))
                {
                    int split = text.IndexOf('\n');
                    if (split < 0) return new string[] { control.Name, text };
                    return new string[] { text.Substring(0, split).TrimEnd('\r'), text.Substring(split + 1) };
                }
                control = control.Parent;
            }
            return null;
        }
    }
}
