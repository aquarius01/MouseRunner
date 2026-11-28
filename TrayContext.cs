using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MouseRunner
{
    internal sealed class TrayContext : ApplicationContext
    {
        private const string SettingsKey = @"Software\MouseRunner";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "MouseRunner";

        private static readonly int[] Intervals = { 30, 60, 120, 240 };

        private readonly NotifyIcon _tray;
        private readonly Timer _checkTimer;
        private readonly Timer _animTimer;
        private Icon[] _activeFrames;
        private Icon _pausedIcon;
        private bool _darkTaskbar;

        private readonly ToolStripMenuItem _enabledItem;
        private readonly ToolStripMenuItem _displayItem;
        private readonly ToolStripMenuItem _autostartItem;
        private readonly ToolStripMenuItem _intervalMenu;

        private bool _enabled;
        private bool _keepDisplay;
        private int _intervalSec;
        private int _frame;
        private int _nudges;

        public TrayContext()
        {
            LoadSettings();

            BuildIcons(IconFactory.IsDarkTaskbar());

            _enabledItem = new ToolStripMenuItem("Aktywny", null, delegate { SetEnabled(!_enabled); });
            _enabledItem.Font = new Font(_enabledItem.Font, FontStyle.Bold);

            _intervalMenu = new ToolStripMenuItem("Poruszaj po bezczynności");
            foreach (int sec in Intervals)
            {
                int s = sec;
                var item = new ToolStripMenuItem(FormatInterval(s), null, delegate { SetInterval(s); });
                item.Tag = s;
                _intervalMenu.DropDownItems.Add(item);
            }

            _displayItem = new ToolStripMenuItem("Nie wygaszaj ekranu", null, delegate
            {
                _keepDisplay = !_keepDisplay;
                SaveSettings();
                ApplyState();
            });

            _autostartItem = new ToolStripMenuItem("Uruchamiaj z Windows", null, delegate
            {
                SetAutostart(!IsAutostart());
                RefreshMenu();
            });

            var menu = new ContextMenuStrip();
            menu.Items.Add(_enabledItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_intervalMenu);
            menu.Items.Add(_displayItem);
            menu.Items.Add(_autostartItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Zakończ", null, delegate { ExitThread(); }));
            menu.Opening += delegate { RefreshMenu(); };

            _tray = new NotifyIcon();
            _tray.ContextMenuStrip = menu;
            _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) SetEnabled(!_enabled); };
            _tray.Visible = true;

            _checkTimer = new Timer { Interval = 1000 };
            _checkTimer.Tick += delegate { CheckIdle(); };
            _checkTimer.Start();

            _animTimer = new Timer { Interval = 160 };
            _animTimer.Tick += delegate
            {
                _frame = (_frame + 1) % _activeFrames.Length;
                _tray.Icon = _activeFrames[_frame];
            };

            ApplyState();
            _tray.ShowBalloonTip(2500, AppName,
                "Działam w tle. Kliknij ikonę, aby włączyć/wyłączyć. Prawy przycisk – opcje.",
                ToolTipIcon.Info);
        }

        private void BuildIcons(bool dark)
        {
            Icon[] oldFrames = _activeFrames;
            Icon oldPaused = _pausedIcon;

            // Największy rozmiar, jaki Windows wyświetla w zasobniku przy bieżącym skalowaniu DPI
            int size = SystemInformation.SmallIconSize.Width;
            _darkTaskbar = dark;
            _activeFrames = new Icon[IconFactory.FrameCount];
            for (int i = 0; i < _activeFrames.Length; i++)
                _activeFrames[i] = IconFactory.CreateIcon(size, i, true, dark);
            _pausedIcon = IconFactory.CreateIcon(size, 0, false, dark);

            if (_tray != null)
                _tray.Icon = _enabled ? _activeFrames[_frame % _activeFrames.Length] : _pausedIcon;
            if (oldFrames != null) foreach (var ic in oldFrames) ic.Dispose();
            if (oldPaused != null) oldPaused.Dispose();
        }

        private void CheckIdle()
        {
            // Przełączenie motywu jasny/ciemny – przerysuj ikonę
            bool dark = IconFactory.IsDarkTaskbar();
            if (dark != _darkTaskbar) BuildIcons(dark);

            if (!_enabled) return;
            if (Native.IdleTime().TotalSeconds >= _intervalSec)
            {
                Native.Nudge();
                _nudges++;
                UpdateTooltip();
            }
        }

        private void SetEnabled(bool on)
        {
            _enabled = on;
            SaveSettings();
            ApplyState();
        }

        private void SetInterval(int sec)
        {
            _intervalSec = sec;
            SaveSettings();
            ApplyState();
        }

        private void ApplyState()
        {
            Native.KeepAwake(_enabled, _keepDisplay);
            if (_enabled)
            {
                _animTimer.Start();
                _tray.Icon = _activeFrames[_frame];
            }
            else
            {
                _animTimer.Stop();
                _tray.Icon = _pausedIcon;
            }
            UpdateTooltip();
            RefreshMenu();
        }

        private void UpdateTooltip()
        {
            string text = _enabled
                ? string.Format("{0}: aktywny (po {1})\nRuchów: {2}", AppName, FormatInterval(_intervalSec), _nudges)
                : AppName + ": wstrzymany";
            _tray.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        private void RefreshMenu()
        {
            _enabledItem.Checked = _enabled;
            _enabledItem.Text = _enabled ? "Aktywny (kliknij, by wstrzymać)" : "Wstrzymany (kliknij, by włączyć)";
            _displayItem.Checked = _keepDisplay;
            _autostartItem.Checked = IsAutostart();
            foreach (ToolStripMenuItem item in _intervalMenu.DropDownItems)
                item.Checked = (int)item.Tag == _intervalSec;
        }

        private static string FormatInterval(int sec)
        {
            return sec < 60 ? sec + " s" : (sec / 60) + " min";
        }

        // ---------- Ustawienia (HKCU) ----------

        private void LoadSettings()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(SettingsKey))
            {
                _enabled = Convert.ToInt32(key.GetValue("Enabled", 1)) != 0;
                _keepDisplay = Convert.ToInt32(key.GetValue("KeepDisplayOn", 1)) != 0;
                _intervalSec = Convert.ToInt32(key.GetValue("IntervalSeconds", 60));
            }
            if (Array.IndexOf(Intervals, _intervalSec) < 0) _intervalSec = 60;
        }

        private void SaveSettings()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(SettingsKey))
            {
                key.SetValue("Enabled", _enabled ? 1 : 0, RegistryValueKind.DWord);
                key.SetValue("KeepDisplayOn", _keepDisplay ? 1 : 0, RegistryValueKind.DWord);
                key.SetValue("IntervalSeconds", _intervalSec, RegistryValueKind.DWord);
            }
        }

        private static bool IsAutostart()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key != null && key.GetValue(AppName) != null;
        }

        private static void SetAutostart(bool on)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) key.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                else key.DeleteValue(AppName, false);
            }
        }

        // ---------- Sprzątanie ----------

        protected override void ExitThreadCore()
        {
            _checkTimer.Stop();
            _animTimer.Stop();
            Native.KeepAwake(false, false);
            _tray.Visible = false;
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tray.Dispose();
                _checkTimer.Dispose();
                _animTimer.Dispose();
                foreach (var ic in _activeFrames) ic.Dispose();
                _pausedIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
