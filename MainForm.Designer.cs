namespace LrcSyncEditor
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TableLayoutPanel rootLayout;
        private System.Windows.Forms.RichTextBox txtPreview;
        private System.Windows.Forms.CheckBox chkMagnet;
        private System.Windows.Forms.CheckBox chkVocal;
        private System.Windows.Forms.CheckBox chkAccompaniment;
        private System.Windows.Forms.CheckBox chkCurve;
        private System.Windows.Forms.CheckBox chkRiseBefore;
        private System.Windows.Forms.CheckBox chkRiseAfter;
        private System.Windows.Forms.RadioButton radAlignBefore;
        private System.Windows.Forms.RadioButton radAlignAfter;
        private System.Windows.Forms.RadioButton radAlignNearest;
        private System.Windows.Forms.TableLayoutPanel panelInspector;
        private System.Windows.Forms.Button btnTransportPrev;
        private System.Windows.Forms.Button btnTransportPlay;
        private System.Windows.Forms.Button btnTransportPause;
        private System.Windows.Forms.Button btnTransportStop;
        private System.Windows.Forms.Button btnTransportNext;
        private System.Windows.Forms.Panel panelSpacer;
        private System.Windows.Forms.Label lblSpectrogramContrast;
        private System.Windows.Forms.TrackBar trkSpectrogramContrast;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.TableLayoutPanel tableUpper;
        private System.Windows.Forms.Panel panelTimelineHost;
        private System.Windows.Forms.HScrollBar hScrollBar;
        private System.Windows.Forms.TableLayoutPanel tableLyricEditor;
        private System.Windows.Forms.Panel panelLyricOptions;
        private System.Windows.Forms.GroupBox groupSync;
        private System.Windows.Forms.Button btnSyncSelected;
        private System.Windows.Forms.CheckBox chkAutoSnap;
        private System.Windows.Forms.NumericUpDown numSnapTolerance;
        private System.Windows.Forms.Label lblSnapToleranceUnit;
        private System.Windows.Forms.Label lblEmptyEndThreshold;
        private System.Windows.Forms.NumericUpDown numEmptyEndThreshold;
        private System.Windows.Forms.Label lblNearestRange;
        private System.Windows.Forms.NumericUpDown numNearestRange;
        private System.Windows.Forms.Label lblNearestRangeUnit;
        private System.Windows.Forms.Button btnAutoAlignAll;
        private System.Windows.Forms.Button btnAutoAlignSelected;
        private System.Windows.Forms.GroupBox groupPlayback;
        private System.Windows.Forms.GroupBox groupOffset;
        private System.Windows.Forms.NumericUpDown numOffsetMs;
        private System.Windows.Forms.Label lblOffsetUnit;
        private System.Windows.Forms.Button btnOffsetPlus50;
        private System.Windows.Forms.Button btnOffsetPlus10;
        private System.Windows.Forms.Button btnOffsetMinus10;
        private System.Windows.Forms.Button btnOffsetMinus50;
        private System.Windows.Forms.Label lblPlaybackTimeCaption;
        private System.Windows.Forms.Label lblPlaybackTime;
        private System.Windows.Forms.Button btnLyricBack;
        private System.Windows.Forms.Button btnLyricPlay;
        private System.Windows.Forms.Button btnLyricForward;
        private System.Windows.Forms.TextBox txtLyricEditor;
        private System.Windows.Forms.FlowLayoutPanel panelLyricButtons;
        private System.Windows.Forms.Button btnExternalEditor;
        private System.Windows.Forms.Button btnSaveLyric;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblStatus;
        private System.Windows.Forms.ToolStripStatusLabel lblCursor;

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
            this.components = new System.ComponentModel.Container();
            this.rootLayout = new System.Windows.Forms.TableLayoutPanel();
            this.panelInspector = new System.Windows.Forms.TableLayoutPanel();
            this.btnTransportPrev = new System.Windows.Forms.Button();
            this.btnTransportPlay = new System.Windows.Forms.Button();
            this.btnTransportPause = new System.Windows.Forms.Button();
            this.btnTransportStop = new System.Windows.Forms.Button();
            this.btnTransportNext = new System.Windows.Forms.Button();
            this.panelSpacer = new System.Windows.Forms.Panel();
            this.chkVocal = new System.Windows.Forms.CheckBox();
            this.chkAccompaniment = new System.Windows.Forms.CheckBox();
            this.chkCurve = new System.Windows.Forms.CheckBox();
            this.chkRiseBefore = new System.Windows.Forms.CheckBox();
            this.chkRiseAfter = new System.Windows.Forms.CheckBox();
            this.chkMagnet = new System.Windows.Forms.CheckBox();
            this.lblSpectrogramContrast = new System.Windows.Forms.Label();
            this.trkSpectrogramContrast = new System.Windows.Forms.TrackBar();
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.tableUpper = new System.Windows.Forms.TableLayoutPanel();
            this.panelTimelineHost = new System.Windows.Forms.Panel();
            this.hScrollBar = new System.Windows.Forms.HScrollBar();
            this.tableLyricEditor = new System.Windows.Forms.TableLayoutPanel();
            this.panelLyricOptions = new System.Windows.Forms.Panel();
            this.groupSync = new System.Windows.Forms.GroupBox();
            this.btnSyncSelected = new System.Windows.Forms.Button();
            this.chkAutoSnap = new System.Windows.Forms.CheckBox();
            this.radAlignBefore = new System.Windows.Forms.RadioButton();
            this.radAlignAfter = new System.Windows.Forms.RadioButton();
            this.radAlignNearest = new System.Windows.Forms.RadioButton();
            this.numSnapTolerance = new System.Windows.Forms.NumericUpDown();
            this.lblSnapToleranceUnit = new System.Windows.Forms.Label();
            this.btnAutoAlignAll = new System.Windows.Forms.Button();
            this.btnAutoAlignSelected = new System.Windows.Forms.Button();
            this.lblEmptyEndThreshold = new System.Windows.Forms.Label();
            this.numEmptyEndThreshold = new System.Windows.Forms.NumericUpDown();
            this.lblNearestRange = new System.Windows.Forms.Label();
            this.numNearestRange = new System.Windows.Forms.NumericUpDown();
            this.lblNearestRangeUnit = new System.Windows.Forms.Label();
            this.groupOffset = new System.Windows.Forms.GroupBox();
            this.numOffsetMs = new System.Windows.Forms.NumericUpDown();
            this.lblOffsetUnit = new System.Windows.Forms.Label();
            this.btnOffsetPlus50 = new System.Windows.Forms.Button();
            this.btnOffsetPlus10 = new System.Windows.Forms.Button();
            this.btnOffsetMinus10 = new System.Windows.Forms.Button();
            this.btnOffsetMinus50 = new System.Windows.Forms.Button();
            this.groupPlayback = new System.Windows.Forms.GroupBox();
            this.lblPlaybackTimeCaption = new System.Windows.Forms.Label();
            this.lblPlaybackTime = new System.Windows.Forms.Label();
            this.btnLyricBack = new System.Windows.Forms.Button();
            this.btnLyricPlay = new System.Windows.Forms.Button();
            this.btnLyricForward = new System.Windows.Forms.Button();
            this.txtLyricEditor = new System.Windows.Forms.TextBox();
            this.panelLyricButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnSaveLyric = new System.Windows.Forms.Button();
            this.btnExternalEditor = new System.Windows.Forms.Button();
            this.txtPreview = new System.Windows.Forms.RichTextBox();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.lblStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblCursor = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
            this.toolTip2 = new System.Windows.Forms.ToolTip(this.components);
            this.rootLayout.SuspendLayout();
            this.panelInspector.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trkSpectrogramContrast)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.tableUpper.SuspendLayout();
            this.tableLyricEditor.SuspendLayout();
            this.panelLyricOptions.SuspendLayout();
            this.groupSync.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numSnapTolerance)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numEmptyEndThreshold)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numNearestRange)).BeginInit();
            this.groupOffset.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numOffsetMs)).BeginInit();
            this.groupPlayback.SuspendLayout();
            this.panelLyricButtons.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            // 
            // rootLayout
            // 
            this.rootLayout.ColumnCount = 1;
            this.rootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.Controls.Add(this.panelInspector, 0, 1);
            this.rootLayout.Controls.Add(this.splitMain, 0, 2);
            this.rootLayout.Controls.Add(this.statusStrip, 0, 3);
            this.rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rootLayout.Location = new System.Drawing.Point(0, 0);
            this.rootLayout.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.rootLayout.Name = "rootLayout";
            this.rootLayout.RowCount = 4;
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 60F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.rootLayout.Size = new System.Drawing.Size(2528, 1642);
            this.rootLayout.TabIndex = 0;
            // 
            // panelInspector
            // 
            this.panelInspector.ColumnCount = 14;
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.panelInspector.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 320F));
            this.panelInspector.Controls.Add(this.btnTransportPrev, 0, 0);
            this.panelInspector.Controls.Add(this.btnTransportPlay, 1, 0);
            this.panelInspector.Controls.Add(this.btnTransportPause, 2, 0);
            this.panelInspector.Controls.Add(this.btnTransportStop, 3, 0);
            this.panelInspector.Controls.Add(this.btnTransportNext, 4, 0);
            this.panelInspector.Controls.Add(this.panelSpacer, 7, 0);
            this.panelInspector.Controls.Add(this.chkVocal, 5, 0);
            this.panelInspector.Controls.Add(this.chkAccompaniment, 6, 0);
            this.panelInspector.Controls.Add(this.chkCurve, 8, 0);
            this.panelInspector.Controls.Add(this.chkRiseBefore, 9, 0);
            this.panelInspector.Controls.Add(this.chkRiseAfter, 10, 0);
            this.panelInspector.Controls.Add(this.chkMagnet, 11, 0);
            this.panelInspector.Controls.Add(this.lblSpectrogramContrast, 12, 0);
            this.panelInspector.Controls.Add(this.trkSpectrogramContrast, 13, 0);
            this.panelInspector.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelInspector.Location = new System.Drawing.Point(6, 4);
            this.panelInspector.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.panelInspector.Name = "panelInspector";
            this.panelInspector.RowCount = 1;
            this.panelInspector.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.panelInspector.Size = new System.Drawing.Size(2516, 52);
            this.panelInspector.TabIndex = 1;
            this.toolTip2.SetToolTip(this.panelInspector, "播放與顯示工具列\r\n傳輸控制與顯示切換區。包含上一行、播放、暫停、停止、下一行、人聲與伴奏分軌、MDX 曲線、句前線、句後線、磁石與聲譜對比。");
            // 
            // btnTransportPrev
            // 
            this.btnTransportPrev.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnTransportPrev.Location = new System.Drawing.Point(0, 4);
            this.btnTransportPrev.Margin = new System.Windows.Forms.Padding(0, 0, 2, 0);
            this.btnTransportPrev.Name = "btnTransportPrev";
            this.btnTransportPrev.Size = new System.Drawing.Size(48, 44);
            this.btnTransportPrev.TabIndex = 10;
            this.btnTransportPrev.TabStop = false;
            this.toolTip1.SetToolTip(this.btnTransportPrev, "移至上一行歌詞");
            this.toolTip2.SetToolTip(this.btnTransportPrev, "上一行\r\n播放游標移至目前位置之前的最近一行歌詞，沒有上一行時移動到音訊開頭。");
            this.btnTransportPrev.UseVisualStyleBackColor = true;
            // 
            // btnTransportPlay
            // 
            this.btnTransportPlay.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnTransportPlay.Location = new System.Drawing.Point(50, 4);
            this.btnTransportPlay.Margin = new System.Windows.Forms.Padding(0, 0, 2, 0);
            this.btnTransportPlay.Name = "btnTransportPlay";
            this.btnTransportPlay.Size = new System.Drawing.Size(48, 44);
            this.btnTransportPlay.TabIndex = 11;
            this.btnTransportPlay.TabStop = false;
            this.toolTip1.SetToolTip(this.btnTransportPlay, "播放");
            this.toolTip2.SetToolTip(this.btnTransportPlay, "播放\r\n從播放游標位置播放，暫停時則從暫停位置繼續，播放游標在結尾時從頭播放。");
            this.btnTransportPlay.UseVisualStyleBackColor = true;
            // 
            // btnTransportPause
            // 
            this.btnTransportPause.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnTransportPause.Location = new System.Drawing.Point(100, 4);
            this.btnTransportPause.Margin = new System.Windows.Forms.Padding(0, 0, 2, 0);
            this.btnTransportPause.Name = "btnTransportPause";
            this.btnTransportPause.Size = new System.Drawing.Size(48, 44);
            this.btnTransportPause.TabIndex = 12;
            this.btnTransportPause.TabStop = false;
            this.toolTip1.SetToolTip(this.btnTransportPause, "暫停");
            this.toolTip2.SetToolTip(this.btnTransportPause, "暫停\r\n停在目前位置，之後可從同一位置繼續播放。");
            this.btnTransportPause.UseVisualStyleBackColor = true;
            // 
            // btnTransportStop
            // 
            this.btnTransportStop.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnTransportStop.Location = new System.Drawing.Point(150, 4);
            this.btnTransportStop.Margin = new System.Windows.Forms.Padding(0, 0, 2, 0);
            this.btnTransportStop.Name = "btnTransportStop";
            this.btnTransportStop.Size = new System.Drawing.Size(48, 44);
            this.btnTransportStop.TabIndex = 13;
            this.btnTransportStop.TabStop = false;
            this.toolTip1.SetToolTip(this.btnTransportStop, "停止");
            this.toolTip2.SetToolTip(this.btnTransportStop, "停止\r\n停止播放，並把播放游標移動到音訊開頭。");
            this.btnTransportStop.UseVisualStyleBackColor = true;
            // 
            // btnTransportNext
            // 
            this.btnTransportNext.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnTransportNext.Location = new System.Drawing.Point(200, 4);
            this.btnTransportNext.Margin = new System.Windows.Forms.Padding(0, 0, 2, 0);
            this.btnTransportNext.Name = "btnTransportNext";
            this.btnTransportNext.Size = new System.Drawing.Size(48, 44);
            this.btnTransportNext.TabIndex = 14;
            this.btnTransportNext.TabStop = false;
            this.toolTip1.SetToolTip(this.btnTransportNext, "移至下一行歌詞");
            this.toolTip2.SetToolTip(this.btnTransportNext, "下一行\r\n播放游標移至目前位置之後的最近一行歌詞，沒有下一行時移至歌曲結尾。");
            this.btnTransportNext.UseVisualStyleBackColor = true;
            // 
            // panelSpacer
            // 
            this.panelSpacer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelSpacer.Location = new System.Drawing.Point(414, 0);
            this.panelSpacer.Margin = new System.Windows.Forms.Padding(0);
            this.panelSpacer.Name = "panelSpacer";
            this.panelSpacer.Size = new System.Drawing.Size(1169, 52);
            this.panelSpacer.TabIndex = 1;
            this.toolTip2.SetToolTip(this.panelSpacer, "空白位置\r\n這個是用來佔位的，您可以不用理會他。");
            // 
            // chkVocal
            // 
            this.chkVocal.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.chkVocal.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkVocal.AutoSize = true;
            this.chkVocal.Checked = true;
            this.chkVocal.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkVocal.Location = new System.Drawing.Point(254, 5);
            this.chkVocal.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.chkVocal.Name = "chkVocal";
            this.chkVocal.Size = new System.Drawing.Size(74, 42);
            this.chkVocal.TabIndex = 11;
            this.chkVocal.Text = "人聲";
            this.chkVocal.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.toolTip1.SetToolTip(this.chkVocal, "切換人聲分軌");
            this.toolTip2.SetToolTip(this.chkVocal, "人聲\r\n只啟用人聲時單獨播放分離後的人聲，人聲與伴奏都啟用時播放原始音訊，兩者都停用時靜音。");
            this.chkVocal.UseVisualStyleBackColor = true;
            // 
            // chkAccompaniment
            // 
            this.chkAccompaniment.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.chkAccompaniment.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkAccompaniment.AutoSize = true;
            this.chkAccompaniment.Checked = true;
            this.chkAccompaniment.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkAccompaniment.Location = new System.Drawing.Point(336, 5);
            this.chkAccompaniment.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.chkAccompaniment.Name = "chkAccompaniment";
            this.chkAccompaniment.Size = new System.Drawing.Size(74, 42);
            this.chkAccompaniment.TabIndex = 12;
            this.chkAccompaniment.Text = "伴奏";
            this.chkAccompaniment.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.toolTip1.SetToolTip(this.chkAccompaniment, "切換伴奏分軌");
            this.toolTip2.SetToolTip(this.chkAccompaniment, "伴奏\r\n只啟用伴奏時單獨播放移除人聲後的伴奏，人聲與伴奏都啟用時播放原始音訊，兩者都停用時靜音。");
            this.chkAccompaniment.UseVisualStyleBackColor = true;
            // 
            // chkCurve
            // 
            this.chkCurve.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.chkCurve.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkCurve.AutoSize = true;
            this.chkCurve.Checked = true;
            this.chkCurve.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkCurve.Location = new System.Drawing.Point(1587, 5);
            this.chkCurve.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.chkCurve.Name = "chkCurve";
            this.chkCurve.Size = new System.Drawing.Size(133, 42);
            this.chkCurve.TabIndex = 13;
            this.chkCurve.Text = "MDX 曲線";
            this.chkCurve.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.toolTip1.SetToolTip(this.chkCurve, "顯示或隱藏 MDX 人聲曲線");
            this.toolTip2.SetToolTip(this.chkCurve, "MDX 曲線\r\n綠色曲線表示 MDX 估計的人聲強度，上升位置通常接近歌詞開始發聲的位置。");
            this.chkCurve.UseVisualStyleBackColor = true;
            // 
            // chkRiseBefore
            // 
            this.chkRiseBefore.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.chkRiseBefore.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkRiseBefore.AutoSize = true;
            this.chkRiseBefore.Checked = true;
            this.chkRiseBefore.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkRiseBefore.Location = new System.Drawing.Point(1728, 5);
            this.chkRiseBefore.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.chkRiseBefore.Name = "chkRiseBefore";
            this.chkRiseBefore.Size = new System.Drawing.Size(99, 42);
            this.chkRiseBefore.TabIndex = 14;
            this.chkRiseBefore.Text = "句前線";
            this.chkRiseBefore.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.toolTip1.SetToolTip(this.chkRiseBefore, "顯示或隱藏句前線");
            this.toolTip2.SetToolTip(this.chkRiseBefore, "句前線\r\n句前線是每行時間碼之前，在「最接近搜尋範圍」設定範圍內找到的最後一個人聲上升點，搜尋範圍跟隨該設定。");
            this.chkRiseBefore.UseVisualStyleBackColor = true;
            // 
            // chkRiseAfter
            // 
            this.chkRiseAfter.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.chkRiseAfter.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkRiseAfter.AutoSize = true;
            this.chkRiseAfter.Checked = true;
            this.chkRiseAfter.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkRiseAfter.Location = new System.Drawing.Point(1835, 5);
            this.chkRiseAfter.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.chkRiseAfter.Name = "chkRiseAfter";
            this.chkRiseAfter.Size = new System.Drawing.Size(99, 42);
            this.chkRiseAfter.TabIndex = 15;
            this.chkRiseAfter.Text = "句後線";
            this.chkRiseAfter.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.toolTip1.SetToolTip(this.chkRiseAfter, "顯示或隱藏句後線");
            this.toolTip2.SetToolTip(this.chkRiseAfter, "句後線\r\n句後線是每行時間碼之後，在「最接近搜尋範圍」設定範圍內找到的第一個人聲上升點，搜尋範圍跟隨該設定。");
            this.chkRiseAfter.UseVisualStyleBackColor = true;
            // 
            // chkMagnet
            // 
            this.chkMagnet.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.chkMagnet.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkMagnet.AutoSize = true;
            this.chkMagnet.Checked = true;
            this.chkMagnet.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkMagnet.Location = new System.Drawing.Point(1942, 5);
            this.chkMagnet.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.chkMagnet.Name = "chkMagnet";
            this.chkMagnet.Size = new System.Drawing.Size(74, 42);
            this.chkMagnet.TabIndex = 10;
            this.chkMagnet.Text = "磁石";
            this.chkMagnet.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.toolTip1.SetToolTip(this.chkMagnet, "切換歌詞片段吸附效果");
            this.toolTip2.SetToolTip(this.chkMagnet, "磁石\r\n拖近播放游標、相鄰歌詞行或顯示中的句前線或句後線時，歌詞片段會貼齊該位置。");
            this.chkMagnet.UseVisualStyleBackColor = true;
            // 
            // lblSpectrogramContrast
            // 
            this.lblSpectrogramContrast.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.lblSpectrogramContrast.AutoSize = true;
            this.lblSpectrogramContrast.Location = new System.Drawing.Point(2026, 10);
            this.lblSpectrogramContrast.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblSpectrogramContrast.Name = "lblSpectrogramContrast";
            this.lblSpectrogramContrast.Size = new System.Drawing.Size(164, 32);
            this.lblSpectrogramContrast.TabIndex = 2;
            this.lblSpectrogramContrast.Text = "聲譜對比 (+2)";
            this.toolTip1.SetToolTip(this.lblSpectrogramContrast, "調整聲譜圖對比度");
            this.toolTip2.SetToolTip(this.lblSpectrogramContrast, "聲譜對比\r\n向右以提高對比度，弱訊號較不明顯並突出強訊號。向左降低對比對，較弱的聲音以清晰顯示。");
            // 
            // trkSpectrogramContrast
            // 
            this.trkSpectrogramContrast.Dock = System.Windows.Forms.DockStyle.Fill;
            this.trkSpectrogramContrast.LargeChange = 1;
            this.trkSpectrogramContrast.Location = new System.Drawing.Point(2202, 0);
            this.trkSpectrogramContrast.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.trkSpectrogramContrast.Maximum = 8;
            this.trkSpectrogramContrast.MinimumSize = new System.Drawing.Size(160, 44);
            this.trkSpectrogramContrast.Name = "trkSpectrogramContrast";
            this.trkSpectrogramContrast.Size = new System.Drawing.Size(308, 52);
            this.trkSpectrogramContrast.TabIndex = 3;
            this.trkSpectrogramContrast.Value = 3;
            // 
            // splitMain
            // 
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
            this.splitMain.Location = new System.Drawing.Point(6, 64);
            this.splitMain.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.splitMain.Name = "splitMain";
            this.splitMain.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // splitMain.Panel1
            // 
            this.splitMain.Panel1.Controls.Add(this.tableUpper);
            this.splitMain.Panel1MinSize = 240;
            // 
            // splitMain.Panel2
            // 
            this.splitMain.Panel2.Controls.Add(this.tableLyricEditor);
            this.splitMain.Panel2MinSize = 200;
            this.splitMain.Size = new System.Drawing.Size(2516, 1532);
            this.splitMain.SplitterDistance = 1126;
            this.splitMain.SplitterWidth = 10;
            this.splitMain.TabIndex = 2;
            // 
            // tableUpper
            // 
            this.tableUpper.ColumnCount = 1;
            this.tableUpper.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableUpper.Controls.Add(this.panelTimelineHost, 0, 0);
            this.tableUpper.Controls.Add(this.hScrollBar, 0, 1);
            this.tableUpper.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableUpper.Location = new System.Drawing.Point(0, 0);
            this.tableUpper.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.tableUpper.Name = "tableUpper";
            this.tableUpper.RowCount = 2;
            this.tableUpper.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableUpper.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableUpper.Size = new System.Drawing.Size(2516, 1126);
            this.tableUpper.TabIndex = 0;
            // 
            // panelTimelineHost
            // 
            this.panelTimelineHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelTimelineHost.Location = new System.Drawing.Point(6, 4);
            this.panelTimelineHost.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.panelTimelineHost.Name = "panelTimelineHost";
            this.panelTimelineHost.Size = new System.Drawing.Size(2504, 1101);
            this.panelTimelineHost.TabIndex = 0;
            this.toolTip2.SetToolTip(this.panelTimelineHost, "時間軸\r\n點選歌詞片段可同步選取編輯行。拖動片段時修改時間碼，點選或拖動聲譜圖區域可移動播放游標並試聽。");
            // 
            // hScrollBar
            // 
            this.hScrollBar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.hScrollBar.Location = new System.Drawing.Point(0, 1109);
            this.hScrollBar.Name = "hScrollBar";
            this.hScrollBar.Size = new System.Drawing.Size(2516, 17);
            this.hScrollBar.TabIndex = 1;
            this.toolTip2.SetToolTip(this.hScrollBar, "水平捲軸\r\n檢視音訊的其他位置，不變更播放游標，歌詞時間碼或縮放比例。");
            // 
            // tableLyricEditor
            // 
            this.tableLyricEditor.ColumnCount = 3;
            this.tableLyricEditor.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 720F));
            this.tableLyricEditor.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLyricEditor.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLyricEditor.Controls.Add(this.panelLyricOptions, 0, 0);
            this.tableLyricEditor.Controls.Add(this.txtLyricEditor, 1, 0);
            this.tableLyricEditor.Controls.Add(this.panelLyricButtons, 1, 1);
            this.tableLyricEditor.Controls.Add(this.txtPreview, 2, 0);
            this.tableLyricEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLyricEditor.Location = new System.Drawing.Point(0, 0);
            this.tableLyricEditor.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.tableLyricEditor.Name = "tableLyricEditor";
            this.tableLyricEditor.Padding = new System.Windows.Forms.Padding(16, 12, 16, 12);
            this.tableLyricEditor.RowCount = 2;
            this.tableLyricEditor.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLyricEditor.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 84F));
            this.tableLyricEditor.Size = new System.Drawing.Size(2516, 396);
            this.tableLyricEditor.TabIndex = 0;
            // 
            // panelLyricOptions
            // 
            this.panelLyricOptions.Controls.Add(this.groupSync);
            this.panelLyricOptions.Controls.Add(this.groupOffset);
            this.panelLyricOptions.Controls.Add(this.groupPlayback);
            this.panelLyricOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelLyricOptions.Location = new System.Drawing.Point(22, 16);
            this.panelLyricOptions.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.panelLyricOptions.Name = "panelLyricOptions";
            this.panelLyricOptions.Size = new System.Drawing.Size(708, 280);
            this.panelLyricOptions.TabIndex = 0;
            // 
            // groupSync
            // 
            this.groupSync.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupSync.Controls.Add(this.btnSyncSelected);
            this.groupSync.Controls.Add(this.chkAutoSnap);
            this.groupSync.Controls.Add(this.radAlignBefore);
            this.groupSync.Controls.Add(this.radAlignAfter);
            this.groupSync.Controls.Add(this.radAlignNearest);
            this.groupSync.Controls.Add(this.numSnapTolerance);
            this.groupSync.Controls.Add(this.lblSnapToleranceUnit);
            this.groupSync.Controls.Add(this.btnAutoAlignAll);
            this.groupSync.Controls.Add(this.btnAutoAlignSelected);
            this.groupSync.Controls.Add(this.lblEmptyEndThreshold);
            this.groupSync.Controls.Add(this.numEmptyEndThreshold);
            this.groupSync.Controls.Add(this.lblNearestRange);
            this.groupSync.Controls.Add(this.numNearestRange);
            this.groupSync.Controls.Add(this.lblNearestRangeUnit);
            this.groupSync.Location = new System.Drawing.Point(0, 0);
            this.groupSync.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.groupSync.Name = "groupSync";
            this.groupSync.Padding = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.groupSync.Size = new System.Drawing.Size(696, 344);
            this.groupSync.TabIndex = 0;
            this.groupSync.TabStop = false;
            this.groupSync.Text = "同步選項";
            this.toolTip2.SetToolTip(this.groupSync, "同步選項\r\n同步與自動對齊的設定區域。包含同步選取行、自動貼齊人聲、對齊模式、貼齊容許值、空行結束臨界值、最接近搜尋範圍與自動對齊按鈕。");
            // 
            // btnSyncSelected
            // 
            this.btnSyncSelected.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnSyncSelected.Location = new System.Drawing.Point(30, 44);
            this.btnSyncSelected.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnSyncSelected.Name = "btnSyncSelected";
            this.btnSyncSelected.Size = new System.Drawing.Size(440, 52);
            this.btnSyncSelected.TabIndex = 0;
            this.btnSyncSelected.Text = "同步選取行(&S)";
            this.toolTip1.SetToolTip(this.btnSyncSelected, "同步已選取的歌詞到目前播放時間");
            this.toolTip2.SetToolTip(this.btnSyncSelected, "同步選取行\r\n插入或更新游標所在行的時間碼，空行會寫入時間碼加一個空格作為截斷行，完成後自動切換到下一行。");
            this.btnSyncSelected.UseVisualStyleBackColor = true;
            // 
            // chkAutoSnap
            // 
            this.chkAutoSnap.AutoSize = true;
            this.chkAutoSnap.Location = new System.Drawing.Point(30, 118);
            this.chkAutoSnap.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.chkAutoSnap.Name = "chkAutoSnap";
            this.chkAutoSnap.Size = new System.Drawing.Size(225, 36);
            this.chkAutoSnap.TabIndex = 1;
            this.chkAutoSnap.Text = "自動貼齊人聲(&V)";
            this.toolTip1.SetToolTip(this.chkAutoSnap, "同步時自動修正到人聲位置");
            this.toolTip2.SetToolTip(this.chkAutoSnap, "自動貼齊人聲\r\n一般歌詞行貼齊選定模式的人聲上升點，空行貼齊人聲結束點。找不到合適位置時保留按下同步時的時間。");
            this.chkAutoSnap.UseVisualStyleBackColor = true;
            // 
            // radAlignBefore
            // 
            this.radAlignBefore.AutoSize = true;
            this.radAlignBefore.Location = new System.Drawing.Point(30, 292);
            this.radAlignBefore.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.radAlignBefore.Name = "radAlignBefore";
            this.radAlignBefore.Size = new System.Drawing.Size(170, 36);
            this.radAlignBefore.TabIndex = 7;
            this.radAlignBefore.Text = "對齊句前線";
            this.toolTip1.SetToolTip(this.radAlignBefore, "自動對齊時以句前線作為參考");
            this.toolTip2.SetToolTip(this.radAlignBefore, "對齊句前線\r\n每行只往前尋找人聲上升點，搜尋範圍跟隨「最接近搜尋範圍」設定。");
            this.radAlignBefore.UseVisualStyleBackColor = true;
            // 
            // radAlignAfter
            // 
            this.radAlignAfter.AutoSize = true;
            this.radAlignAfter.Location = new System.Drawing.Point(240, 292);
            this.radAlignAfter.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.radAlignAfter.Name = "radAlignAfter";
            this.radAlignAfter.Size = new System.Drawing.Size(170, 36);
            this.radAlignAfter.TabIndex = 8;
            this.radAlignAfter.Text = "對齊句後線";
            this.toolTip1.SetToolTip(this.radAlignAfter, "自動對齊時以句後線作為參考");
            this.toolTip2.SetToolTip(this.radAlignAfter, "對齊句後線\r\n每行只往後尋找人聲上升點，搜尋範圍跟隨「最接近搜尋範圍」設定。");
            this.radAlignAfter.UseVisualStyleBackColor = true;
            // 
            // radAlignNearest
            // 
            this.radAlignNearest.AutoSize = true;
            this.radAlignNearest.Checked = true;
            this.radAlignNearest.Location = new System.Drawing.Point(446, 292);
            this.radAlignNearest.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.radAlignNearest.Name = "radAlignNearest";
            this.radAlignNearest.Size = new System.Drawing.Size(220, 36);
            this.radAlignNearest.TabIndex = 9;
            this.radAlignNearest.TabStop = true;
            this.radAlignNearest.Text = "對齊最接近的線";
            this.toolTip1.SetToolTip(this.radAlignNearest, "自動對齊時以距離最近的參考線作為基準");
            this.toolTip2.SetToolTip(this.radAlignNearest, "對齊最接近的線\r\n在目前時間碼前後，於「最接近搜尋範圍」設定範圍內尋找人聲上升點，對齊距離最近的一條參考線。");
            this.radAlignNearest.UseVisualStyleBackColor = true;
            // 
            // numSnapTolerance
            // 
            this.numSnapTolerance.Increment = new decimal(new int[] {
            50,
            0,
            0,
            0});
            this.numSnapTolerance.Location = new System.Drawing.Point(278, 116);
            this.numSnapTolerance.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.numSnapTolerance.Maximum = new decimal(new int[] {
            2000,
            0,
            0,
            0});
            this.numSnapTolerance.Name = "numSnapTolerance";
            this.numSnapTolerance.Size = new System.Drawing.Size(120, 39);
            this.numSnapTolerance.TabIndex = 2;
            this.numSnapTolerance.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.toolTip2.SetToolTip(this.numSnapTolerance, "貼齊容許值\r\n單位毫秒。句前線或句後線模式下，上升點超過此距離就不移動。空行尋找人聲結束點時也在此範圍內搜尋。");
            this.numSnapTolerance.Value = new decimal(new int[] {
            300,
            0,
            0,
            0});
            // 
            // lblSnapToleranceUnit
            // 
            this.lblSnapToleranceUnit.AutoSize = true;
            this.lblSnapToleranceUnit.Location = new System.Drawing.Point(408, 118);
            this.lblSnapToleranceUnit.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblSnapToleranceUnit.Name = "lblSnapToleranceUnit";
            this.lblSnapToleranceUnit.Size = new System.Drawing.Size(45, 32);
            this.lblSnapToleranceUnit.TabIndex = 3;
            this.lblSnapToleranceUnit.Text = "ms";
            // 
            // btnAutoAlignAll
            // 
            this.btnAutoAlignAll.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAutoAlignAll.Location = new System.Drawing.Point(484, 112);
            this.btnAutoAlignAll.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnAutoAlignAll.Name = "btnAutoAlignAll";
            this.btnAutoAlignAll.Size = new System.Drawing.Size(194, 52);
            this.btnAutoAlignAll.TabIndex = 4;
            this.btnAutoAlignAll.Text = "全部對齊";
            this.toolTip1.SetToolTip(this.btnAutoAlignAll, "以選取的模式自動對齊所有歌詞");
            this.toolTip2.SetToolTip(this.btnAutoAlignAll, "全部對齊\r\n使用 MDX 曲線修正全部時間碼；找不到合適上升點、超過容許距離或會撞到相鄰行的項目會被跳過。");
            this.btnAutoAlignAll.UseVisualStyleBackColor = true;
            // 
            // btnAutoAlignSelected
            // 
            this.btnAutoAlignSelected.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAutoAlignSelected.Location = new System.Drawing.Point(484, 44);
            this.btnAutoAlignSelected.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnAutoAlignSelected.Name = "btnAutoAlignSelected";
            this.btnAutoAlignSelected.Size = new System.Drawing.Size(194, 52);
            this.btnAutoAlignSelected.TabIndex = 10;
            this.btnAutoAlignSelected.Text = "自動對齊";
            this.toolTip1.SetToolTip(this.btnAutoAlignSelected, "自動對齊目前選取的歌詞");
            this.toolTip2.SetToolTip(this.btnAutoAlignSelected, "自動對齊\r\n對框選或 Ctrl+點選的多行，或目前單一選取行，依目前模式使用 MDX 曲線修正時間碼。");
            this.btnAutoAlignSelected.UseVisualStyleBackColor = true;
            // 
            // lblEmptyEndThreshold
            // 
            this.lblEmptyEndThreshold.AutoSize = true;
            this.lblEmptyEndThreshold.Location = new System.Drawing.Point(30, 178);
            this.lblEmptyEndThreshold.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblEmptyEndThreshold.Name = "lblEmptyEndThreshold";
            this.lblEmptyEndThreshold.Size = new System.Drawing.Size(189, 32);
            this.lblEmptyEndThreshold.TabIndex = 5;
            this.lblEmptyEndThreshold.Text = "空行結束臨界值";
            this.toolTip2.SetToolTip(this.lblEmptyEndThreshold, "空行結束臨界值\r\n空行會對齊到曲線向下超過此值的位置，以結束上一行歌詞的顯示。");
            // 
            // numEmptyEndThreshold
            // 
            this.numEmptyEndThreshold.DecimalPlaces = 2;
            this.numEmptyEndThreshold.Increment = new decimal(new int[] {
            5,
            0,
            0,
            131072});
            this.numEmptyEndThreshold.Location = new System.Drawing.Point(278, 176);
            this.numEmptyEndThreshold.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.numEmptyEndThreshold.Maximum = new decimal(new int[] {
            95,
            0,
            0,
            131072});
            this.numEmptyEndThreshold.Minimum = new decimal(new int[] {
            5,
            0,
            0,
            131072});
            this.numEmptyEndThreshold.Name = "numEmptyEndThreshold";
            this.numEmptyEndThreshold.Size = new System.Drawing.Size(120, 39);
            this.numEmptyEndThreshold.TabIndex = 6;
            this.numEmptyEndThreshold.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.numEmptyEndThreshold.Value = new decimal(new int[] {
            30,
            0,
            0,
            131072});
            // 
            // lblNearestRange
            // 
            this.lblNearestRange.AutoSize = true;
            this.lblNearestRange.Location = new System.Drawing.Point(30, 238);
            this.lblNearestRange.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblNearestRange.Name = "lblNearestRange";
            this.lblNearestRange.Size = new System.Drawing.Size(189, 32);
            this.lblNearestRange.TabIndex = 7;
            this.lblNearestRange.Text = "最接近搜尋範圍";
            this.toolTip2.SetToolTip(this.lblNearestRange, "最接近搜尋範圍\r\n單位毫秒。決定句前線、句後線、磁石吸附與三種對齊模式可以距離原始時間碼多遠尋找上升點，顯示與對齊共用此搜尋範圍。");
            // 
            // numNearestRange
            // 
            this.numNearestRange.Increment = new decimal(new int[] {
            50,
            0,
            0,
            0});
            this.numNearestRange.Location = new System.Drawing.Point(278, 236);
            this.numNearestRange.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.numNearestRange.Maximum = new decimal(new int[] {
            2000,
            0,
            0,
            0});
            this.numNearestRange.Minimum = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.numNearestRange.Name = "numNearestRange";
            this.numNearestRange.Size = new System.Drawing.Size(120, 39);
            this.numNearestRange.TabIndex = 8;
            this.numNearestRange.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.numNearestRange.Value = new decimal(new int[] {
            600,
            0,
            0,
            0});
            // 
            // lblNearestRangeUnit
            // 
            this.lblNearestRangeUnit.AutoSize = true;
            this.lblNearestRangeUnit.Location = new System.Drawing.Point(408, 238);
            this.lblNearestRangeUnit.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblNearestRangeUnit.Name = "lblNearestRangeUnit";
            this.lblNearestRangeUnit.Size = new System.Drawing.Size(45, 32);
            this.lblNearestRangeUnit.TabIndex = 9;
            this.lblNearestRangeUnit.Text = "ms";
            // 
            // groupOffset
            // 
            this.groupOffset.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupOffset.Controls.Add(this.numOffsetMs);
            this.groupOffset.Controls.Add(this.lblOffsetUnit);
            this.groupOffset.Controls.Add(this.btnOffsetPlus50);
            this.groupOffset.Controls.Add(this.btnOffsetPlus10);
            this.groupOffset.Controls.Add(this.btnOffsetMinus10);
            this.groupOffset.Controls.Add(this.btnOffsetMinus50);
            this.groupOffset.Location = new System.Drawing.Point(0, 364);
            this.groupOffset.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.groupOffset.Name = "groupOffset";
            this.groupOffset.Padding = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.groupOffset.Size = new System.Drawing.Size(696, 112);
            this.groupOffset.TabIndex = 1;
            this.groupOffset.TabStop = false;
            this.groupOffset.Text = "位移";
            this.toolTip2.SetToolTip(this.groupOffset, "位移\r\nLRC 全域時間位移設定區。正數使歌詞提早顯示，負數使歌詞延後顯示。");
            // 
            // numOffsetMs
            // 
            this.numOffsetMs.Increment = new decimal(new int[] {
            10,
            0,
            0,
            0});
            this.numOffsetMs.Location = new System.Drawing.Point(30, 44);
            this.numOffsetMs.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.numOffsetMs.Maximum = new decimal(new int[] {
            2000,
            0,
            0,
            0});
            this.numOffsetMs.Minimum = new decimal(new int[] {
            2000,
            0,
            0,
            -2147483648});
            this.numOffsetMs.Name = "numOffsetMs";
            this.numOffsetMs.Size = new System.Drawing.Size(120, 39);
            this.numOffsetMs.TabIndex = 0;
            this.numOffsetMs.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.toolTip2.SetToolTip(this.numOffsetMs, "位移\r\n寫入 [offset:] 標籤，單位毫秒。正數使歌詞提早顯示，負數使歌詞延後顯示。");
            // 
            // lblOffsetUnit
            // 
            this.lblOffsetUnit.AutoSize = true;
            this.lblOffsetUnit.Location = new System.Drawing.Point(162, 50);
            this.lblOffsetUnit.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblOffsetUnit.Name = "lblOffsetUnit";
            this.lblOffsetUnit.Size = new System.Drawing.Size(45, 32);
            this.lblOffsetUnit.TabIndex = 1;
            this.lblOffsetUnit.Text = "ms";
            // 
            // btnOffsetPlus50
            // 
            this.btnOffsetPlus50.Location = new System.Drawing.Point(530, 44);
            this.btnOffsetPlus50.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnOffsetPlus50.Name = "btnOffsetPlus50";
            this.btnOffsetPlus50.Size = new System.Drawing.Size(84, 46);
            this.btnOffsetPlus50.TabIndex = 2;
            this.btnOffsetPlus50.Text = "+50";
            this.toolTip1.SetToolTip(this.btnOffsetPlus50, "提前 50ms");
            this.toolTip2.SetToolTip(this.btnOffsetPlus50, "提前 50ms\r\n歌詞整體提早 50 ms 顯示。");
            this.btnOffsetPlus50.UseVisualStyleBackColor = true;
            // 
            // btnOffsetPlus10
            // 
            this.btnOffsetPlus10.Location = new System.Drawing.Point(434, 44);
            this.btnOffsetPlus10.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnOffsetPlus10.Name = "btnOffsetPlus10";
            this.btnOffsetPlus10.Size = new System.Drawing.Size(84, 46);
            this.btnOffsetPlus10.TabIndex = 2;
            this.btnOffsetPlus10.Text = "+10";
            this.toolTip1.SetToolTip(this.btnOffsetPlus10, "提前 10ms");
            this.toolTip2.SetToolTip(this.btnOffsetPlus10, "提前 10ms\r\n歌詞整體提早 10 ms 顯示。");
            this.btnOffsetPlus10.UseVisualStyleBackColor = true;
            // 
            // btnOffsetMinus10
            // 
            this.btnOffsetMinus10.Location = new System.Drawing.Point(338, 44);
            this.btnOffsetMinus10.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnOffsetMinus10.Name = "btnOffsetMinus10";
            this.btnOffsetMinus10.Size = new System.Drawing.Size(84, 46);
            this.btnOffsetMinus10.TabIndex = 2;
            this.btnOffsetMinus10.Text = "-10";
            this.toolTip1.SetToolTip(this.btnOffsetMinus10, "延後 10ms");
            this.toolTip2.SetToolTip(this.btnOffsetMinus10, "延後 -10ms\r\n歌詞整體延後 10 ms 顯示。");
            this.btnOffsetMinus10.UseVisualStyleBackColor = true;
            // 
            // btnOffsetMinus50
            // 
            this.btnOffsetMinus50.Location = new System.Drawing.Point(242, 44);
            this.btnOffsetMinus50.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnOffsetMinus50.Name = "btnOffsetMinus50";
            this.btnOffsetMinus50.Size = new System.Drawing.Size(84, 46);
            this.btnOffsetMinus50.TabIndex = 2;
            this.btnOffsetMinus50.Text = "-50";
            this.toolTip1.SetToolTip(this.btnOffsetMinus50, "延後 50ms");
            this.toolTip2.SetToolTip(this.btnOffsetMinus50, "延後 -50ms\r\n歌詞整體延後 50 ms 顯示。");
            this.btnOffsetMinus50.UseVisualStyleBackColor = true;
            // 
            // groupPlayback
            // 
            this.groupPlayback.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupPlayback.Controls.Add(this.lblPlaybackTimeCaption);
            this.groupPlayback.Controls.Add(this.lblPlaybackTime);
            this.groupPlayback.Controls.Add(this.btnLyricBack);
            this.groupPlayback.Controls.Add(this.btnLyricPlay);
            this.groupPlayback.Controls.Add(this.btnLyricForward);
            this.groupPlayback.Location = new System.Drawing.Point(0, 494);
            this.groupPlayback.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.groupPlayback.Name = "groupPlayback";
            this.groupPlayback.Padding = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.groupPlayback.Size = new System.Drawing.Size(696, 204);
            this.groupPlayback.TabIndex = 1;
            this.groupPlayback.TabStop = false;
            this.groupPlayback.Text = "播放選項";
            this.toolTip2.SetToolTip(this.groupPlayback, "播放選項\r\n播放控制區。顯示目前播放時間，並提供倒退 5 秒，播放/暫停與快進 5 秒。");
            // 
            // lblPlaybackTimeCaption
            // 
            this.lblPlaybackTimeCaption.AutoSize = true;
            this.lblPlaybackTimeCaption.Location = new System.Drawing.Point(30, 52);
            this.lblPlaybackTimeCaption.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblPlaybackTimeCaption.Name = "lblPlaybackTimeCaption";
            this.lblPlaybackTimeCaption.Size = new System.Drawing.Size(126, 32);
            this.lblPlaybackTimeCaption.TabIndex = 0;
            this.lblPlaybackTimeCaption.Text = "播放時間: ";
            this.toolTip2.SetToolTip(this.lblPlaybackTimeCaption, "播放時間\r\n顯示目前播放位置。停止或暫停時顯示播放游標所在時間，格式為 分鐘:秒數.毫秒。");
            // 
            // lblPlaybackTime
            // 
            this.lblPlaybackTime.AutoSize = true;
            this.lblPlaybackTime.Location = new System.Drawing.Point(162, 52);
            this.lblPlaybackTime.Margin = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.lblPlaybackTime.Name = "lblPlaybackTime";
            this.lblPlaybackTime.Size = new System.Drawing.Size(115, 32);
            this.lblPlaybackTime.TabIndex = 1;
            this.lblPlaybackTime.Text = "00:00.000";
            // 
            // btnLyricBack
            // 
            this.btnLyricBack.Location = new System.Drawing.Point(30, 102);
            this.btnLyricBack.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnLyricBack.Name = "btnLyricBack";
            this.btnLyricBack.Size = new System.Drawing.Size(120, 52);
            this.btnLyricBack.TabIndex = 0;
            this.btnLyricBack.Text = "<<";
            this.toolTip1.SetToolTip(this.btnLyricBack, "往前 5 秒");
            this.toolTip2.SetToolTip(this.btnLyricBack, "往前 5 秒\r\n播放位置往前移 5 秒，並把該位置捲入時間軸可見範圍。");
            this.btnLyricBack.UseVisualStyleBackColor = true;
            // 
            // btnLyricPlay
            // 
            this.btnLyricPlay.Location = new System.Drawing.Point(172, 102);
            this.btnLyricPlay.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnLyricPlay.Name = "btnLyricPlay";
            this.btnLyricPlay.Size = new System.Drawing.Size(172, 52);
            this.btnLyricPlay.TabIndex = 1;
            this.btnLyricPlay.Text = "播放(&P)";
            this.toolTip1.SetToolTip(this.btnLyricPlay, "播放/暫停");
            this.toolTip2.SetToolTip(this.btnLyricPlay, "播放/暫停\r\n播放中按下會暫停，暫停或停止時按下會從播放游標位置播放，文字隨狀態切換。");
            this.btnLyricPlay.UseVisualStyleBackColor = true;
            // 
            // btnLyricForward
            // 
            this.btnLyricForward.Location = new System.Drawing.Point(366, 102);
            this.btnLyricForward.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.btnLyricForward.Name = "btnLyricForward";
            this.btnLyricForward.Size = new System.Drawing.Size(120, 52);
            this.btnLyricForward.TabIndex = 2;
            this.btnLyricForward.Text = ">>";
            this.toolTip1.SetToolTip(this.btnLyricForward, "向後 5 秒");
            this.toolTip2.SetToolTip(this.btnLyricForward, "向後 5 秒\r\n播放位置往後移 5 秒，並把該位置捲入時間軸可見範圍。");
            this.btnLyricForward.UseVisualStyleBackColor = true;
            // 
            // txtLyricEditor
            // 
            this.txtLyricEditor.AcceptsReturn = true;
            this.txtLyricEditor.AcceptsTab = true;
            this.txtLyricEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtLyricEditor.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.txtLyricEditor.Location = new System.Drawing.Point(752, 12);
            this.txtLyricEditor.Margin = new System.Windows.Forms.Padding(16, 0, 0, 0);
            this.txtLyricEditor.Multiline = true;
            this.txtLyricEditor.Name = "txtLyricEditor";
            this.txtLyricEditor.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLyricEditor.Size = new System.Drawing.Size(866, 288);
            this.txtLyricEditor.TabIndex = 1;
            this.toolTip2.SetToolTip(this.txtLyricEditor, "歌詞編輯視窗\r\n每行顯示一個時間碼與歌詞。點選歌詞片段或同步後，游標會移動到對應行。空白行寫成時間碼加一個空格以截斷上一行顯示。");
            this.txtLyricEditor.WordWrap = false;
            // 
            // panelLyricButtons
            // 
            this.panelLyricButtons.Controls.Add(this.btnSaveLyric);
            this.panelLyricButtons.Controls.Add(this.btnExternalEditor);
            this.panelLyricButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelLyricButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.panelLyricButtons.Location = new System.Drawing.Point(752, 300);
            this.panelLyricButtons.Margin = new System.Windows.Forms.Padding(16, 0, 0, 0);
            this.panelLyricButtons.Name = "panelLyricButtons";
            this.panelLyricButtons.Size = new System.Drawing.Size(866, 84);
            this.panelLyricButtons.TabIndex = 2;
            this.panelLyricButtons.WrapContents = false;
            // 
            // btnSaveLyric
            // 
            this.btnSaveLyric.Location = new System.Drawing.Point(694, 20);
            this.btnSaveLyric.Margin = new System.Windows.Forms.Padding(6, 20, 0, 6);
            this.btnSaveLyric.Name = "btnSaveLyric";
            this.btnSaveLyric.Size = new System.Drawing.Size(172, 52);
            this.btnSaveLyric.TabIndex = 2;
            this.btnSaveLyric.Text = "儲存";
            this.toolTip1.SetToolTip(this.btnSaveLyric, "儲存目前檔案");
            this.toolTip2.SetToolTip(this.btnSaveLyric, "儲存\r\n套用文字編輯視窗內容並寫回檔案。重複歌詞組合成多時間碼單行，簽名標籤依設定寫入。");
            this.btnSaveLyric.UseVisualStyleBackColor = true;
            // 
            // btnExternalEditor
            // 
            this.btnExternalEditor.Location = new System.Drawing.Point(402, 20);
            this.btnExternalEditor.Margin = new System.Windows.Forms.Padding(6, 20, 6, 6);
            this.btnExternalEditor.Name = "btnExternalEditor";
            this.btnExternalEditor.Size = new System.Drawing.Size(280, 52);
            this.btnExternalEditor.TabIndex = 1;
            this.btnExternalEditor.Text = "以外部編輯器開啟";
            this.toolTip1.SetToolTip(this.btnExternalEditor, "以記事本開啟目前檔案");
            this.toolTip2.SetToolTip(this.btnExternalEditor, "以外部編輯器開啟\r\n儲存未套用的變更，然後以 Windows 記事本開啟檔案，適合大量文字整理。");
            this.btnExternalEditor.UseVisualStyleBackColor = true;
            // 
            // txtPreview
            // 
            this.txtPreview.BackColor = System.Drawing.Color.White;
            this.txtPreview.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtPreview.Font = new System.Drawing.Font("Microsoft JhengHei UI", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.txtPreview.Location = new System.Drawing.Point(1634, 12);
            this.txtPreview.Margin = new System.Windows.Forms.Padding(16, 0, 0, 0);
            this.txtPreview.Name = "txtPreview";
            this.txtPreview.ReadOnly = true;
            this.tableLyricEditor.SetRowSpan(this.txtPreview, 2);
            this.txtPreview.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.None;
            this.txtPreview.Size = new System.Drawing.Size(866, 372);
            this.txtPreview.TabIndex = 3;
            this.txtPreview.TabStop = false;
            this.txtPreview.Text = "";
            this.toolTip2.SetToolTip(this.txtPreview, "預覽視窗\r\n目前歌詞置中並以醒目提示色彩顯示，位移設定會影響目前行的判定。此區域為唯讀。");
            this.txtPreview.WordWrap = false;
            // 
            // statusStrip
            // 
            this.statusStrip.BackColor = System.Drawing.SystemColors.Control;
            this.statusStrip.ImageScalingSize = new System.Drawing.Size(32, 32);
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblStatus,
            this.lblCursor});
            this.statusStrip.Location = new System.Drawing.Point(0, 1600);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Padding = new System.Windows.Forms.Padding(2, 0, 26, 0);
            this.statusStrip.Size = new System.Drawing.Size(2528, 42);
            this.statusStrip.TabIndex = 3;
            this.toolTip2.SetToolTip(this.statusStrip, "狀態列\r\n顯示目前狀態訊息，游標位置資訊與 MDX 計算進度等。");
            // 
            // lblStatus
            // 
            this.lblStatus.Margin = new System.Windows.Forms.Padding(0, 8, 0, 4);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(2500, 30);
            this.lblStatus.Spring = true;
            this.lblStatus.Text = "已就緒。";
            this.lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblCursor
            // 
            this.lblCursor.Name = "lblCursor";
            this.lblCursor.Size = new System.Drawing.Size(0, 32);
            // 
            // toolTip2
            // 
            this.toolTip2.Active = false;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(192F, 192F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.SystemColors.ControlLightLight;
            this.ClientSize = new System.Drawing.Size(2528, 1642);
            this.Controls.Add(this.rootLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.HelpButton = true;
            this.Margin = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.MinimumSize = new System.Drawing.Size(1934, 1369);
            this.Name = "MainForm";
            this.Text = "LRC 校對編輯器";
            this.toolTip2.SetToolTip(this, "這是什麼呢?\r\n您按到一個邊界，這是 LRC 校對編輯器的一部份。");
            this.rootLayout.ResumeLayout(false);
            this.rootLayout.PerformLayout();
            this.panelInspector.ResumeLayout(false);
            this.panelInspector.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trkSpectrogramContrast)).EndInit();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.tableUpper.ResumeLayout(false);
            this.tableLyricEditor.ResumeLayout(false);
            this.tableLyricEditor.PerformLayout();
            this.panelLyricOptions.ResumeLayout(false);
            this.groupSync.ResumeLayout(false);
            this.groupSync.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numSnapTolerance)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numEmptyEndThreshold)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numNearestRange)).EndInit();
            this.groupOffset.ResumeLayout(false);
            this.groupOffset.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numOffsetMs)).EndInit();
            this.groupPlayback.ResumeLayout(false);
            this.groupPlayback.PerformLayout();
            this.panelLyricButtons.ResumeLayout(false);
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);

        }

        private System.Windows.Forms.ToolTip toolTip1;
        private System.Windows.Forms.ToolTip toolTip2;
    }
}