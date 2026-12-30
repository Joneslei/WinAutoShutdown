using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ComponentModel;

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
        private static string lastError = "";

        public string getLastError(string dummy)
        {
            return lastError;
        }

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
                psi.FileName = Path.Combine(Environment.SystemDirectory, file + ".exe");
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
                if (exitCode != 0)
                    lastError = file + " (退出代码 " + exitCode + ")\n" +
                        (String.IsNullOrWhiteSpace(err) ? output.Trim() : err.Trim());
                return output;
            }
            catch (Exception ex) { lastError = file + ": " + ex.Message; exitCode = -1; return ""; }
        }

        private static dynamic TaskFolder()
        {
            Type type = Type.GetTypeFromProgID("Schedule.Service", true);
            dynamic service = Activator.CreateInstance(type);
            service.Connect();
            return service.GetFolder("\\");
        }

        private static void RecordTaskError(Exception ex)
        {
            lastError = "任务计划程序 (0x" + ex.HResult.ToString("X8") + ")\n" + ex.Message;
        }

        // 返回 "on|下次运行时间" 或 "off"
        public string status(string dummy)
        {
            try
            {
                dynamic folder = TaskFolder();
                dynamic task = folder.GetTask("AutoShutdown");
                if (!(bool)task.Enabled) return "off";
                DateTime next = (DateTime)task.NextRunTime;
                return "on|" + next.ToString("yyyy-MM-dd HH:mm");
            }
            catch { return "off"; }
        }

        // arg 格式: "HH|MM|DELAY"
        public string setTask(string arg)
        {
            string[] a = arg.Split('|');
            if (a.Length != 3) return "fail";
            int hh, mm, delay;
            if (!int.TryParse(a[0], out hh) || !int.TryParse(a[1], out mm)
                || !int.TryParse(a[2], out delay) || hh < 0 || hh > 23
                || mm < 0 || mm > 59 || delay < 0 || delay > 315360000)
                return "fail";
            try
            {
                Type type = Type.GetTypeFromProgID("Schedule.Service", true);
                dynamic service = Activator.CreateInstance(type);
                service.Connect();
                dynamic folder = service.GetFolder("\\");
                dynamic task = service.NewTask(0);
                task.RegistrationInfo.Description = "每日定时关机";
                string user = WindowsIdentity.GetCurrent().Name;
                task.Principal.UserId = user;
                task.Principal.LogonType = 3; // Interactive token
                task.Principal.RunLevel = 1; // Highest available
                task.Settings.Enabled = true;
                task.Settings.DisallowStartIfOnBatteries = false;
                task.Settings.StopIfGoingOnBatteries = false;
                dynamic trigger = task.Triggers.Create(2); // Daily
                trigger.StartBoundary = DateTime.Today.AddHours(hh).AddMinutes(mm).ToString("yyyy-MM-dd'T'HH:mm:ss");
                trigger.DaysInterval = (short)1;
                dynamic action = task.Actions.Create(0); // Exec
                action.Path = Path.Combine(Environment.SystemDirectory, "shutdown.exe");
                action.Arguments = "/s /t " + delay;
                folder.RegisterTaskDefinition("AutoShutdown", task, 6, user, null, 3, null);
                return "ok";
            }
            catch (Exception ex) { RecordTaskError(ex); return "fail"; }
        }

        public string cancelTask(string dummy)
        {
            try
            {
                dynamic folder = TaskFolder();
                folder.DeleteTask("AutoShutdown", 0);
                return "ok";
            }
            catch (Exception ex) { RecordTaskError(ex); return "fail"; }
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
            if (!int.TryParse(minutes, out m) || m <= 0 || m > 5256000) return "fail";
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

        private static DateTime ReadOnceEnd()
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
            return end;
        }

        public string onceStatus(string dummy)
        {
            DateTime end = ReadOnceEnd();
            if (end > DateTime.Now)
                return "on|" + end.ToString("M月d日 HH:mm");
            return "off";
        }

        private static long UnixMilliseconds(DateTime value)
        {
            if (value <= DateTime.Now) return 0;
            return (long)(value.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        // 供界面显示下一次计划时间，0 表示未开启
        public string getScheduleTimes(string dummy)
        {
            long once = UnixMilliseconds(ReadOnceEnd());
            long daily = 0;
            try
            {
                dynamic folder = TaskFolder();
                dynamic task = folder.GetTask("AutoShutdown");
                if ((bool)task.Enabled)
                    daily = UnixMilliseconds((DateTime)task.NextRunTime);
            }
            catch { }
            return once.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
                daily.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public string getDailySettings(string dummy)
        {
            try
            {
                dynamic folder = TaskFolder();
                dynamic task = folder.GetTask("AutoShutdown");
                dynamic definition = task.Definition;
                dynamic trigger = definition.Triggers.Item(1);
                dynamic action = definition.Actions.Item(1);
                DateTime start = DateTime.Parse((string)trigger.StartBoundary,
                    System.Globalization.CultureInfo.InvariantCulture);
                string[] args = ((string)action.Arguments).Split(' ');
                int delay;
                if (args.Length < 3 || !int.TryParse(args[args.Length - 1], out delay)) return "";
                return start.Hour.ToString("D2") + "|" + start.Minute.ToString("D2") + "|" + delay;
            }
            catch { return ""; }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                if (!principal.IsInRole(WindowsBuiltInRole.Administrator))
                {
                    try
                    {
                        ProcessStartInfo elevate = new ProcessStartInfo(Application.ExecutablePath);
                        elevate.UseShellExecute = true;
                        elevate.Verb = "runas";
                        Process.Start(elevate);
                    }
                    catch (Win32Exception ex)
                    {
                        MessageBox.Show(ex.NativeErrorCode == 1223
                            ? "已取消管理员授权，无法继续运行。"
                            : "无法获取管理员权限：" + ex.Message, "定时关机");
                    }
                    return;
                }
            }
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
            this.ShowIcon = true;
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AutoScaleMode = AutoScaleMode.None;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            System.Drawing.Rectangle area = Screen.PrimaryScreen.WorkingArea;
            const double goldenRatio = 1.61803398875;
            int height = Math.Min(810, Math.Max(240, area.Height - 24));
            int width = (int)Math.Round(height / goldenRatio);
            if (width > area.Width - 24)
            {
                width = Math.Max(160, area.Width - 24);
                height = (int)Math.Round(width * goldenRatio);
            }
            this.Size = new System.Drawing.Size(width, height);
            this.BackColor = System.Drawing.Color.FromArgb(243, 244, 248);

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
