namespace LrcSyncEditor
{
    partial class SignatureInfoForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblAuthor;
        private System.Windows.Forms.TextBox txtAuthor;
        private System.Windows.Forms.CheckBox chkRe;
        private System.Windows.Forms.CheckBox chkVe;
        private System.Windows.Forms.Button btnOk;
        private System.Windows.Forms.Button btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblAuthor = new System.Windows.Forms.Label();
            this.txtAuthor = new System.Windows.Forms.TextBox();
            this.chkRe = new System.Windows.Forms.CheckBox();
            this.chkVe = new System.Windows.Forms.CheckBox();
            this.btnOk = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // lblAuthor
            // 
            this.lblAuthor.AutoSize = true;
            this.lblAuthor.Location = new System.Drawing.Point(24, 28);
            this.lblAuthor.Name = "lblAuthor";
            this.lblAuthor.Size = new System.Drawing.Size(116, 32);
            this.lblAuthor.TabIndex = 0;
            this.lblAuthor.Text = "作者 [by:]";
            this.lblAuthor.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // txtAuthor
            // 
            this.txtAuthor.Location = new System.Drawing.Point(160, 24);
            this.txtAuthor.Name = "txtAuthor";
            this.txtAuthor.Size = new System.Drawing.Size(564, 39);
            this.txtAuthor.TabIndex = 1;
            // 
            // chkRe
            // 
            this.chkRe.AutoSize = true;
            this.chkRe.Checked = true;
            this.chkRe.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkRe.Location = new System.Drawing.Point(30, 96);
            this.chkRe.Name = "chkRe";
            this.chkRe.Size = new System.Drawing.Size(334, 36);
            this.chkRe.TabIndex = 2;
            this.chkRe.Text = "製作工具 [re:LrcSyncEditor]";
            this.chkRe.UseVisualStyleBackColor = true;
            // 
            // chkVe
            // 
            this.chkVe.AutoSize = true;
            this.chkVe.Checked = true;
            this.chkVe.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkVe.Location = new System.Drawing.Point(30, 140);
            this.chkVe.Name = "chkVe";
            this.chkVe.Size = new System.Drawing.Size(209, 36);
            this.chkVe.TabIndex = 3;
            this.chkVe.Text = "版本 [ve:0.5.64]";
            this.chkVe.UseVisualStyleBackColor = true;
            // 
            // btnOk
            // 
            this.btnOk.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.btnOk.Location = new System.Drawing.Point(380, 220);
            this.btnOk.Name = "btnOk";
            this.btnOk.Size = new System.Drawing.Size(172, 52);
            this.btnOk.TabIndex = 4;
            this.btnOk.Text = "確定";
            this.btnOk.UseVisualStyleBackColor = true;
            // 
            // btnCancel
            // 
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Location = new System.Drawing.Point(560, 220);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(172, 52);
            this.btnCancel.TabIndex = 5;
            this.btnCancel.Text = "取消";
            this.btnCancel.UseVisualStyleBackColor = true;
            // 
            // SignatureInfoForm
            // 
            this.AcceptButton = this.btnOk;
            this.AutoScaleDimensions = new System.Drawing.SizeF(192F, 192F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.SystemColors.ControlLightLight;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(754, 289);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnOk);
            this.Controls.Add(this.chkVe);
            this.Controls.Add(this.chkRe);
            this.Controls.Add(this.txtAuthor);
            this.Controls.Add(this.lblAuthor);
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SignatureInfoForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "設定資訊";
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}
