using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace AutoShutdownApp
{
    // 供网页 JavaScript 调用的桥接对象
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.AutoDual)]
    public class Bridge
    {
        private const string OnceKey = @"HKEY_CURRENT_USER\Software\AutoShutdownTool";
        private const string OnceValue = "OnceEndTicks";
        private static DateTime onceEnd = DateTime.MinValue;

        private static string Run(string file, string args)
        {
            int code;
            return Run(file, args, out code);
        }

        private static string Run(string file, string args, out int exitCode)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = file;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                Process p = Process.Start(psi);
                string output = p.StandardOutput.ReadToEnd();
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                exitCode = p.ExitCode;
                return output;
            }
            catch { exitCode = -1; return ""; }
        }

        // 返回 "on|下次运行时间" 或 "off"
        public string status(string dummy)
        {
            string output = Run("schtasks", "/Query /TN AutoShutdown /FO CSV /NH");
            if (output.IndexOf("AutoShutdown") >= 0)
            {
                string next = "";
                string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length > 0)
                {
                    string[] cols = lines[0].Split(',');
                    if (cols.Length > 1) next = cols[1].Trim().Trim('"');
                }
                return "on|" + next;
            }
            return "off";
        }

        // arg 格式: "HH|MM|DELAY"
        public string setTask(string arg)
        {
            string[] a = arg.Split('|');
            if (a.Length != 3) return "fail";
            string hh = a[0], mm = a[1], delay = a[2];
            string tr = "\"shutdown /s /t " + delay + "\"";
            string args = "/Create /TN AutoShutdown /TR " + tr + " /SC DAILY /ST " + hh + ":" + mm + " /F";
            Run("schtasks", args);
            return status("").StartsWith("on|") ? "ok" : "fail";
        }

        public string cancelTask(string dummy)
        {
            Run("schtasks", "/Delete /TN AutoShutdown /F");
            return "ok";
        }

        public string now(string dummy)
        {
            Run("shutdown", "/s /t 60");
            return "ok";
        }

        // 单次定时快捷时长：minutes 分钟后关机
        public string setOnce(string minutes)
        {
            int m;
            if (!int.TryParse(minutes, out m) || m <= 0) return "fail";
            int code;
            Run("shutdown", "/s /t " + (m * 60), out code);
            if (code != 0) return "fail";
            DateTime end = DateTime.Now.AddMinutes(m);
            onceEnd = end;
            try { Registry.SetValue(OnceKey, OnceValue, end.Ticks.ToString()); }
            catch { }
            return "ok|" + end.ToString("M月d日 HH:mm");
        }

        // 单次定时：arg 格式 "HH|MM"，指定今天该时刻关机，若已过则顺延到明天
        public string setOnceAt(string arg)
        {
            string[] a = arg.Split('|');
            int hh, mm;
            if (a.Length != 2 || !int.TryParse(a[0], out hh) || !int.TryParse(a[1], out mm)
                || hh < 0 || hh > 23 || mm < 0 || mm > 59) return "fail";
            DateTime now = DateTime.Now;
            DateTime target = new DateTime(now.Year, now.Month, now.Day, hh, mm, 0);
            if (target <= now) target = target.AddDays(1);
            int secs = (int)Math.Ceiling((target - now).TotalSeconds);
            int code;
            Run("shutdown", "/s /t " + secs, out code);
            if (code != 0) return "fail";
            onceEnd = target;
            try { Registry.SetValue(OnceKey, OnceValue, target.Ticks.ToString()); }
            catch { }
            return "ok|" + target.ToString("M月d日 HH:mm");
        }

        public string cancelOnce(string dummy)
        {
            int code;
            Run("shutdown", "/a", out code);
            onceEnd = DateTime.MinValue;
            try { Registry.SetValue(OnceKey, OnceValue, ""); }
            catch { }
            return code == 0 ? "ok" : "fail";
        }

        // 返回 "on|预计关机时间 HH:mm" 或 "off"
        public string onceStatus(string dummy)
        {
            DateTime end = onceEnd;
            if (end == DateTime.MinValue)
            {
                try
                {
                    object v = Registry.GetValue(OnceKey, OnceValue, "");
                    long ticks;
                    if (v != null && long.TryParse(v.ToString(), out ticks))
                        end = new DateTime(ticks);
                }
                catch { }
            }
            if (end > DateTime.Now)
                return "on|" + end.ToString("M月d日 HH:mm");
            return "off";
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            // 让内嵌 WebBrowser 使用 IE11 渲染模式
            try
            {
                string exe = Path.GetFileName(Application.ExecutablePath);
                Registry.SetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_BROWSER_EMULATION",
                    exe, 11001, RegistryValueKind.DWord);
            }
            catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class MainForm : Form
    {
        public MainForm()
        {
            this.Text = "定时关机";
            this.Width = 480;
            this.Height = 900;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MaximizeBox = false;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.BackColor = System.Drawing.Color.FromArgb(242, 242, 247);

            WebBrowser wb = new WebBrowser();
            wb.Dock = DockStyle.Fill;
            wb.ObjectForScripting = new Bridge();
            wb.ScrollBarsEnabled = false;
            wb.DocumentCompleted += delegate(object s, WebBrowserDocumentCompletedEventArgs e) {
                try { wb.Document.InvokeScript("refresh"); } catch { }
            };
            this.Controls.Add(wb);

            string html = Encoding.UTF8.GetString(Convert.FromBase64String("__HTML_B64__"));
            wb.DocumentText = html;
        }
    }
}
