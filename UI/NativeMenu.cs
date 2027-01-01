using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LrcSyncEditor.UI
{
    public sealed class NativeMenu
    {
        public const int MenuRecentBase = 1100;
        public const int MaxRecentItems = 10;

        private readonly Form _owner;
        private IntPtr _mainMenu;
        private IntPtr _recentMenu;

        public NativeMenu(Form owner)
        {
            _owner = owner;
        }

        public const int MenuNew = 1008;
        public const int MenuOpenAudio = 1001;
        public const int MenuOpenLrc = 1002;
        public const int MenuSave = 1003;
        public const int MenuSaveAs = 1004;
        public const int MenuExit = 1005;
        public const int MenuExportVocal = 1006;
        public const int MenuExportAccompaniment = 1007;
        public const int MenuUndo = 1011;
        public const int MenuRedo = 1012;
        public const int MenuSyncLine = 1013;
        public const int MenuVersionBackup = 1014;
        public const int MenuSignatureInfo = 1016;
        public const int MenuPlay = 1021;
        public const int MenuPause = 1022;
        public const int MenuStop = 1023;
        public const int MenuPrevLine = 1024;
        public const int MenuNextLine = 1025;
        public const int MenuBack5 = 1026;
        public const int MenuForward5 = 1027;
        public const int MenuAutoAlign = 1031;
        public const int MenuMagnet = 1035;
        public const int MenuFit = 1041;
        public const int MenuPreview = 1042;
        public const int MenuSpectrogramFollowStems = 1043;
        public const int MenuRefresh = 1044;
        public const int MenuAbout = 1051;
        public const int MenuWhatsThis = 1052;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateMenu();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreatePopupMenu();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool AppendMenu(IntPtr menu, uint flags, IntPtr idOrSubmenu, string text);

        [DllImport("user32.dll")]
        private static extern bool SetMenu(IntPtr window, IntPtr menu);

        [DllImport("user32.dll")]
        private static extern uint CheckMenuItem(IntPtr menu, uint id, uint flags);

        [DllImport("user32.dll")]
        private static extern bool DrawMenuBar(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool DeleteMenu(IntPtr menu, uint position, uint flags);

        [DllImport("user32.dll")]
        private static extern int GetMenuItemCount(IntPtr menu);


        public void Create()
        {
            const uint MF_STRING = 0x0000;
            const uint MF_POPUP = 0x0010;
            const uint MF_SEPARATOR = 0x0800;
            _mainMenu = CreateMenu();

            IntPtr file = CreatePopupMenu();
            AppendMenu(file, MF_STRING, (IntPtr)MenuNew, "開新檔案(&N)\tCtrl+N");
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuOpenAudio, "開啟音訊(&O)...");
            AppendMenu(file, MF_STRING, (IntPtr)MenuOpenLrc, "開啟 LRC(&L)...");
            _recentMenu = CreatePopupMenu();
            AppendMenu(file, MF_POPUP, _recentMenu, "最近使用的項目(&R)");
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuSave, "儲存(&S)\tCtrl+S");
            AppendMenu(file, MF_STRING, (IntPtr)MenuSaveAs, "另存新檔(&A)...");
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuExportVocal, "匯出人聲(&V)...");
            AppendMenu(file, MF_STRING, (IntPtr)MenuExportAccompaniment, "匯出伴奏(&I)...");
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuExit, "結束(&X)");
            AppendMenu(_mainMenu, MF_POPUP, file, "檔案(&F)");

            IntPtr edit = CreatePopupMenu();
            AppendMenu(edit, MF_STRING, (IntPtr)MenuUndo, "復原(&U)\tCtrl+Z");
            AppendMenu(edit, MF_STRING, (IntPtr)MenuRedo, "重做(&R)\tCtrl+Y");
            AppendMenu(edit, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(edit, MF_STRING, (IntPtr)MenuSyncLine, "同步選取行(&Y)");
            AppendMenu(edit, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(edit, MF_STRING, (IntPtr)MenuVersionBackup, "儲存版本備份(&B)");
            AppendMenu(edit, MF_STRING, (IntPtr)MenuSignatureInfo, "設定資訊(&I)...");
            AppendMenu(_mainMenu, MF_POPUP, edit, "編輯(&E)");

            IntPtr play = CreatePopupMenu();
            AppendMenu(play, MF_STRING, (IntPtr)MenuPlay, "播放(&P)");
            AppendMenu(play, MF_STRING, (IntPtr)MenuPause, "暫停(&A)");
            AppendMenu(play, MF_STRING, (IntPtr)MenuStop, "停止(&S)");
            AppendMenu(play, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(play, MF_STRING, (IntPtr)MenuPrevLine, "上一行歌詞(&B)");
            AppendMenu(play, MF_STRING, (IntPtr)MenuNextLine, "下一行歌詞(&N)");
            AppendMenu(play, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(play, MF_STRING, (IntPtr)MenuBack5, "倒退 5 秒(&J)");
            AppendMenu(play, MF_STRING, (IntPtr)MenuForward5, "前進 5 秒(&K)");
            AppendMenu(_mainMenu, MF_POPUP, play, "播放(&P)");

            IntPtr align = CreatePopupMenu();
            AppendMenu(align, MF_STRING, (IntPtr)MenuAutoAlign, "全部對齊(&A)");
            AppendMenu(align, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(align, MF_STRING, (IntPtr)MenuMagnet, "磁石(&M)");
            AppendMenu(_mainMenu, MF_POPUP, align, "對齊(&A)");

            IntPtr view = CreatePopupMenu();
            AppendMenu(view, MF_STRING, (IntPtr)MenuFit, "全曲顯示(&F)");
            AppendMenu(view, MF_STRING, (IntPtr)MenuPreview, "即時預覽(&P)");
            AppendMenu(view, MF_STRING, (IntPtr)MenuSpectrogramFollowStems, "聲譜圖跟隨分軌(&S)");
            AppendMenu(view, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(view, MF_STRING, (IntPtr)MenuRefresh, "重新整理(&R)\tF5");
            AppendMenu(_mainMenu, MF_POPUP, view, "檢視(&V)");

            IntPtr help = CreatePopupMenu();
            AppendMenu(help, MF_STRING, (IntPtr)MenuWhatsThis, "這是什麼說明(&W)");
            AppendMenu(help, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(help, MF_STRING, (IntPtr)MenuAbout, "關於 LrcSyncEditor(&A)...");
            AppendMenu(_mainMenu, MF_POPUP, help, "說明(&H)");

            SetMenu(_owner.Handle, _mainMenu);
        }

        public void UpdateChecks(bool versionBackup, bool magnet, bool preview, bool followStems, bool whatsThis)
        {
            if (_mainMenu == IntPtr.Zero) return;
            const uint MF_BYCOMMAND = 0x0000;
            const uint MF_CHECKED = 0x0008;
            const uint MF_UNCHECKED = 0x0000;
            CheckMenuItem(_mainMenu, MenuVersionBackup, MF_BYCOMMAND | (versionBackup ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuMagnet, MF_BYCOMMAND | (magnet ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuPreview, MF_BYCOMMAND | (preview ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuSpectrogramFollowStems, MF_BYCOMMAND | (followStems ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuWhatsThis, MF_BYCOMMAND | (whatsThis ? MF_CHECKED : MF_UNCHECKED));
            DrawMenuBar(_owner.Handle);
        }

        public void RebuildRecent(IList<string> recentItems)
        {
            if (_recentMenu == IntPtr.Zero) return;
            const uint MF_BYPOSITION = 0x0400;
            const uint MF_STRING = 0x0000;
            const uint MF_GRAYED = 0x0001;
            while (GetMenuItemCount(_recentMenu) > 0)
            {
                DeleteMenu(_recentMenu, 0, MF_BYPOSITION);
            }
            if (recentItems.Count == 0)
            {
                AppendMenu(_recentMenu, MF_STRING | MF_GRAYED, IntPtr.Zero, "(沒有記錄)");
                return;
            }
            for (int i = 0; i < recentItems.Count; i++)
            {
                string label = (i + 1) + " " + Path.GetFileName(recentItems[i]) + "\t" + Path.GetDirectoryName(recentItems[i]);
                AppendMenu(_recentMenu, MF_STRING, (IntPtr)(MenuRecentBase + i), label);
            }
        }
    }
}
