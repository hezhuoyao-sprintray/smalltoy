using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using SmallToy.WorldTime;

namespace SmallToy
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool firstInstance;
            using (var instance = new Mutex(true, @"Local\SmallToy.Tray", out firstInstance))
            {
                if (!firstInstance)
                    return;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var tray = new ToolTray())
                {
                    tray.AddTool("世界时钟", () => new ClockWindow(new ClockStore()));
                    Application.Run(tray);
                }
            }
        }
    }

    internal sealed class ToolTray : ApplicationContext
    {
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem exit;
        private readonly Icon icon;
        private readonly NotifyIcon notification;
        private readonly List<ToolStripMenuItem> tools = new List<ToolStripMenuItem>();
        private readonly List<Form> windows = new List<Form>();
        private Form activeWindow;

        public ToolTray()
        {
            menu.Items.Add(new ToolStripSeparator());
            exit = new ToolStripMenuItem("退出小工具", null, (sender, args) => ExitThread());
            menu.Items.Add(exit);

            icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            notification = new NotifyIcon
            {
                Icon = icon,
                Text = "小工具",
                ContextMenuStrip = menu,
                Visible = true
            };
            notification.MouseClick += (sender, args) =>
            {
                if (args.Button != MouseButtons.Left)
                    return;

                if (tools.Count == 1)
                    tools[0].PerformClick();
                else
                    menu.Show(Cursor.Position, ToolStripDropDownDirection.AboveLeft);
            };
        }

        public void AddTool(string title, Func<Form> createWindow)
        {
            Form window = null;
            var item = new ToolStripMenuItem(title);
            item.Click += (sender, args) =>
            {
                if (window == null)
                {
                    window = createWindow();
                    window.Icon = icon;
                    window.ShowInTaskbar = false;
                    window.StartPosition = FormStartPosition.Manual;
                    window.FormClosing += (form, closing) =>
                    {
                        if (closing.CloseReason == CloseReason.UserClosing)
                        {
                            closing.Cancel = true;
                            window.Hide();
                        }
                    };
                    windows.Add(window);
                }

                if (window.Visible)
                {
                    window.Hide();
                    return;
                }

                if (activeWindow != null)
                    activeWindow.Hide();

                var desktop = Screen.FromPoint(Cursor.Position).WorkingArea;
                window.Location = new Point(
                    Math.Max(desktop.Left, desktop.Right - window.Width - 12),
                    Math.Max(desktop.Top, desktop.Bottom - window.Height - 12));
                activeWindow = window;
                window.Show();
                window.Activate();
            };
            tools.Add(item);
            menu.Items.Insert(tools.Count - 1, item);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                notification.Visible = false;
                notification.Dispose();
                foreach (var window in windows)
                    window.Dispose();
                menu.Dispose();
                icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
