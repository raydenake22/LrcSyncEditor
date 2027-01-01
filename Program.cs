using LrcSyncEditor.Core;
using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace LrcSyncEditor
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ReportException(e.Exception);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ReportException(e.ExceptionObject as Exception);
        }

        private static void ReportException(Exception exception)
        {
            if (exception == null) return;
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LrcSyncEditor.error.log");
                string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}\r\n\r\n";
                File.AppendAllText(logPath, entry);
            }
            catch
            {
                // 記錄失敗不掩蓋原始錯誤。
            }
            MessageBox.Show(Strings.Format("DialogErrorOccurredDetailsWereWrittenLrcSyncEditor", exception.Message), "LrcSyncEditor", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
