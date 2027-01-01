using LrcSyncEditor.Core;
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
        public const int MenuLanguageAuto = 1061;
        public const int MenuLanguageChinese = 1062;
        public const int MenuLanguageEnglish = 1063;
        public const int MenuLanguageSimplifiedChinese = 1064;
        public const int MenuLanguageJapanese = 1065;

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
        private static extern bool DestroyMenu(IntPtr menu);

        [DllImport("user32.dll")]
        private static extern bool DeleteMenu(IntPtr menu, uint position, uint flags);

        [DllImport("user32.dll")]
        private static extern int GetMenuItemCount(IntPtr menu);


        public void Create()
        {
            const uint MF_STRING = 0x0000;
            const uint MF_POPUP = 0x0010;
            const uint MF_SEPARATOR = 0x0800;
            if (_mainMenu != IntPtr.Zero) DestroyMenu(_mainMenu);
            _mainMenu = CreateMenu();

            IntPtr file = CreatePopupMenu();
            AppendMenu(file, MF_STRING, (IntPtr)MenuNew, Strings.T("MenuNewNTCtrlN"));
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuOpenAudio, Strings.T("MenuOpenAudioO"));
            AppendMenu(file, MF_STRING, (IntPtr)MenuOpenLrc, Strings.T("MenuOpenLRCL"));
            _recentMenu = CreatePopupMenu();
            AppendMenu(file, MF_POPUP, _recentMenu, Strings.T("MenuRecentItemsR"));
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuSave, Strings.T("MenuSaveSTCtrlS"));
            AppendMenu(file, MF_STRING, (IntPtr)MenuSaveAs, Strings.T("MenuSaveAs"));
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuExportVocal, Strings.T("MenuExportVocalsV"));
            AppendMenu(file, MF_STRING, (IntPtr)MenuExportAccompaniment, Strings.T("MenuExportAccompanimentI"));
            AppendMenu(file, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(file, MF_STRING, (IntPtr)MenuExit, Strings.T("MenuExitX"));
            AppendMenu(_mainMenu, MF_POPUP, file, Strings.T("MenuFileF"));

            IntPtr edit = CreatePopupMenu();
            AppendMenu(edit, MF_STRING, (IntPtr)MenuUndo, Strings.T("MenuUndoUTCtrlZ"));
            AppendMenu(edit, MF_STRING, (IntPtr)MenuRedo, Strings.T("MenuRedoRTCtrlY"));
            AppendMenu(edit, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(edit, MF_STRING, (IntPtr)MenuSyncLine, Strings.T("MenuSyncSelectedLineY"));
            AppendMenu(edit, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(edit, MF_STRING, (IntPtr)MenuVersionBackup, Strings.T("MenuVersionBackupSaveB"));
            AppendMenu(edit, MF_STRING, (IntPtr)MenuSignatureInfo, Strings.T("MenuSignatureInformationI"));
            AppendMenu(_mainMenu, MF_POPUP, edit, Strings.T("MenuEditE"));

            IntPtr play = CreatePopupMenu();
            AppendMenu(play, MF_STRING, (IntPtr)MenuPlay, Strings.T("MenuPlayP"));
            AppendMenu(play, MF_STRING, (IntPtr)MenuPause, Strings.T("MenuPause"));
            AppendMenu(play, MF_STRING, (IntPtr)MenuStop, Strings.T("MenuStopS"));
            AppendMenu(play, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(play, MF_STRING, (IntPtr)MenuPrevLine, Strings.T("MenuPreviousLyricLineB"));
            AppendMenu(play, MF_STRING, (IntPtr)MenuNextLine, Strings.T("MenuNextLyricLineN"));
            AppendMenu(play, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(play, MF_STRING, (IntPtr)MenuBack5, Strings.T("MenuBack5SecondsJ"));
            AppendMenu(play, MF_STRING, (IntPtr)MenuForward5, Strings.T("MenuForward5SecondsK"));
            AppendMenu(_mainMenu, MF_POPUP, play, Strings.T("MenuPlayP"));

            IntPtr align = CreatePopupMenu();
            AppendMenu(align, MF_STRING, (IntPtr)MenuAutoAlign, Strings.T("MenuAlignAll"));
            AppendMenu(align, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(align, MF_STRING, (IntPtr)MenuMagnet, Strings.T("MenuMagnetM"));
            AppendMenu(_mainMenu, MF_POPUP, align, Strings.T("MenuAlign"));

            IntPtr view = CreatePopupMenu();
            AppendMenu(view, MF_STRING, (IntPtr)MenuFit, Strings.T("MenuFitWindowF"));
            AppendMenu(view, MF_STRING, (IntPtr)MenuSpectrogramFollowStems, Strings.T("MenuSpectrogramFollowsStemsS"));
            AppendMenu(view, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(view, MF_STRING, (IntPtr)MenuPreview, Strings.T("MenuLivePreviewP"));
            AppendMenu(view, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(view, MF_STRING, (IntPtr)MenuRefresh, Strings.T("MenuRefreshRTF5"));
            AppendMenu(_mainMenu, MF_POPUP, view, Strings.T("MenuViewV"));

            IntPtr help = CreatePopupMenu();
            IntPtr language = CreatePopupMenu();
            AppendMenu(language, MF_STRING, (IntPtr)MenuLanguageAuto, "自動 (Auto)");
            AppendMenu(language, MF_STRING, (IntPtr)MenuLanguageChinese, "繁體中文");
            AppendMenu(language, MF_STRING, (IntPtr)MenuLanguageEnglish, "English");
            AppendMenu(language, MF_STRING, (IntPtr)MenuLanguageSimplifiedChinese, "简体中文");
            AppendMenu(language, MF_STRING, (IntPtr)MenuLanguageJapanese, "日本語");
            AppendMenu(help, MF_POPUP, language, "語言 / Language");
            AppendMenu(help, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(help, MF_STRING, (IntPtr)MenuWhatsThis, Strings.T("MenuWhatSW"));
            AppendMenu(help, MF_SEPARATOR, IntPtr.Zero, null);
            AppendMenu(help, MF_STRING, (IntPtr)MenuAbout, Strings.T("MenuAboutLrcSyncEditor"));
            AppendMenu(_mainMenu, MF_POPUP, help, Strings.T("MenuHelpH"));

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
            CheckMenuItem(_mainMenu, MenuLanguageAuto, MF_BYCOMMAND | (Strings.Selection == "auto" ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuLanguageChinese, MF_BYCOMMAND | (Strings.Selection == "zh" ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuLanguageEnglish, MF_BYCOMMAND | (Strings.Selection == "en" ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuLanguageSimplifiedChinese, MF_BYCOMMAND | (Strings.Selection == "zh-cn" ? MF_CHECKED : MF_UNCHECKED));
            CheckMenuItem(_mainMenu, MenuLanguageJapanese, MF_BYCOMMAND | (Strings.Selection == "ja" ? MF_CHECKED : MF_UNCHECKED));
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
                AppendMenu(_recentMenu, MF_STRING | MF_GRAYED, IntPtr.Zero, Strings.T("MenuRecentItems"));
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
