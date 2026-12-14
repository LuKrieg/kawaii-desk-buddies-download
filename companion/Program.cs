using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

namespace KawaiiCompanion
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\KawaiiDeskBuddiesCompanion_v1", out createdNew);
            if (!createdNew)
            {
                return;
            }

            try
            {
                Win32Interop.SetProcessDPIAware();
            }
            catch
            {
                // Non-fatal on older systems
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            CompanionConfig config = CompanionConfig.Load();
            BuddyTracker tracker = new BuddyTracker();
            EffectsWindow effects = new EffectsWindow();
            BoxWindow box = new BoxWindow(config, tracker, effects);

            Forms.NotifyIcon tray = CreateTrayIcon(app, box);

            app.Exit += delegate
            {
                try
                {
                    tray.Visible = false;
                    tray.Dispose();
                }
                catch { }
                try { effects.Close(); } catch { }
                try { box.Close(); } catch { }
            };

            effects.Show();
            box.Show();

            app.Run();
        }

        private static Forms.NotifyIcon CreateTrayIcon(Application app, BoxWindow box)
        {
            Forms.NotifyIcon tray = new Forms.NotifyIcon();
            tray.Text = "Kawaii Desk Buddies - Cajita Companion";
            tray.Icon = BuildTrayIconGraphic();
            tray.Visible = true;

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();

            Forms.ToolStripMenuItem openMenu = new Forms.ToolStripMenuItem("Abrir menú de la cajita");
            openMenu.Click += delegate
            {
                box.Dispatcher.BeginInvoke(new Action(delegate { box.ToggleMenu(); }));
            };
            menu.Items.Add(openMenu);

            Forms.ToolStripMenuItem customizeItem = new Forms.ToolStripMenuItem("Personalizar personaje");
            customizeItem.Click += delegate
            {
                box.Dispatcher.BeginInvoke(new Action(delegate { box.OpenBuddyCustomization(); }));
            };
            menu.Items.Add(customizeItem);

            Forms.ToolStripMenuItem feedItem = new Forms.ToolStripMenuItem("Dar de comer (Fresa)");
            feedItem.Click += delegate
            {
                box.Dispatcher.BeginInvoke(new Action(delegate { box.FeedBuddy(SnackType.Strawberry); }));
            };
            menu.Items.Add(feedItem);

            Forms.ToolStripMenuItem bubbleItem = new Forms.ToolStripMenuItem("Soplar burbujas");
            bubbleItem.Click += delegate
            {
                box.Dispatcher.BeginInvoke(new Action(delegate { box.TriggerBubbleBlower(); }));
            };
            menu.Items.Add(bubbleItem);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem sideItem = new Forms.ToolStripMenuItem("Cambiar lado de la cajita");
            sideItem.Click += delegate
            {
                box.Dispatcher.BeginInvoke(new Action(delegate { box.SwitchDockSide(); }));
            };
            menu.Items.Add(sideItem);

            Forms.ToolStripMenuItem resetItem = new Forms.ToolStripMenuItem("Restablecer posición");
            resetItem.Click += delegate
            {
                box.Dispatcher.BeginInvoke(new Action(delegate { box.ResetPosition(); }));
            };
            menu.Items.Add(resetItem);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem exitItem = new Forms.ToolStripMenuItem("Salir");
            exitItem.Click += delegate
            {
                app.Dispatcher.BeginInvoke(new Action(delegate { app.Shutdown(); }));
            };
            menu.Items.Add(exitItem);

            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate
            {
                box.Dispatcher.BeginInvoke(new Action(delegate { box.ToggleMenu(); }));
            };

            return tray;
        }

        private static Icon BuildTrayIconGraphic()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Pastel lavender box body
                using (SolidBrush body = new SolidBrush(Color.FromArgb(224, 198, 255)))
                using (Pen outline = new Pen(Color.FromArgb(74, 53, 92), 2.2f))
                {
                    g.FillRectangle(body, 5, 11, 22, 16);
                    g.DrawRectangle(outline, 5, 11, 22, 16);
                }

                // Pink lid
                using (SolidBrush lid = new SolidBrush(Color.FromArgb(255, 154, 200)))
                using (Pen outline = new Pen(Color.FromArgb(74, 53, 92), 2.2f))
                {
                    g.FillRectangle(lid, 3, 6, 26, 7);
                    g.DrawRectangle(outline, 3, 6, 26, 7);
                }

                // Golden bow dot
                using (SolidBrush bow = new SolidBrush(Color.FromArgb(255, 224, 110)))
                using (Pen outline = new Pen(Color.FromArgb(74, 53, 92), 1.6f))
                {
                    g.FillEllipse(bow, 11, 2, 10, 6);
                    g.DrawEllipse(outline, 11, 2, 10, 6);
                }

                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}
