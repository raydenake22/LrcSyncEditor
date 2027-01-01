using System.Windows.Forms;

namespace LrcSyncEditor
{
    public partial class SignatureInfoForm : Form
    {
        public SignatureInfoForm(string author, bool reEnabled,            string reValue, bool veEnabled, string veValue)
        {
            InitializeComponent();
            txtAuthor.Text = author ?? string.Empty;
            chkRe.Checked = reEnabled;
            chkRe.Text = "製作工具 [re:" + reValue + "]";
            chkVe.Checked = veEnabled;
            chkVe.Text = "版本 [ve:" + veValue + "]";
        }

        public string Author
        {
            get { return txtAuthor.Text.Trim(); }
        }

        /// <summary>
        /// 是否寫入製作工具 [re:]。
        /// </summary>
        public bool ReEnabled
        {
            get { return chkRe.Checked; }
        }

        /// <summary>
        /// 是否寫入版本 [ve:]。
        /// </summary>
        public bool VeEnabled
        {
            get { return chkVe.Checked; }
        }
    }
}
