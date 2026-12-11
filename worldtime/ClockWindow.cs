using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace SmallToy.WorldTime
{
    internal sealed class ClockWindow : Form
    {
        private static readonly Color Background = Color.FromArgb(242, 246, 248);
        private static readonly Color Ink = Color.FromArgb(22, 39, 50);
        private static readonly Color Secondary = Color.FromArgb(73, 93, 107);
        private static readonly Color Accent = Color.FromArgb(0, 104, 98);
        private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");

        private readonly ClockStore store;
        private readonly List<ClockRow> rows = new List<ClockRow>();
        private readonly Panel scroll;
        private readonly TableLayoutPanel list;
        private readonly Timer timer = new Timer { Interval = 250 };
        private List<ClockLocation> locations;

        public ClockWindow(ClockStore store)
        {
            this.store = store;
            string loadError = null;
            try
            {
                locations = store.Load();
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is XmlException
                    || error is InvalidDataException || error is UnauthorizedAccessException))
                    throw;
                locations = ClockStore.Defaults(TimeZoneInfo.GetSystemTimeZones().ToDictionary(zone => zone.Id));
                loadError = "时区列表读取失败，已显示默认地区。";
            }

            Text = "世界时钟";
            BackColor = Background;
            ForeColor = Ink;
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            KeyPreview = true;
            ClientSize = new Size(Ui.Px(394), Ui.Px(245));

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = Ui.Px(65),
                Padding = new Padding(Ui.Px(14), Ui.Px(13), Ui.Px(14), Ui.Px(13))
            };
            var add = new Button
            {
                Dock = DockStyle.Right,
                Width = Ui.Px(106),
                Text = "+ 添加地区",
                ForeColor = Color.White,
                BackColor = Accent,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false
            };
            add.FlatAppearance.BorderSize = 0;
            add.Click += (sender, args) => AddLocation();

            // The window title identifies the tool. The header only contains actions.
            if (loadError != null)
            {
                var message = new Label
                {
                    Dock = DockStyle.Fill,
                    ForeColor = Secondary,
                    Text = loadError,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                header.Controls.Add(message);
            }
            header.Controls.Add(add);

            scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(Ui.Px(14), 0, Ui.Px(14), 0)
            };
            list = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1
            };
            list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            scroll.Controls.Add(list);
            Controls.Add(scroll);
            Controls.Add(header);

            timer.Tick += (sender, args) => RefreshTimes();
            VisibleChanged += (sender, args) =>
            {
                if (Visible)
                    RefreshTimes();
                timer.Enabled = Visible;
            };
            RebuildRows();
        }

        private void AddLocation()
        {
            using (var chooser = new LocationDialog())
            {
                if (chooser.ShowDialog(this) != DialogResult.OK)
                    return;

                var choice = chooser.SelectedLocation;
                if (locations.Any(location => location.Zone.Id == choice.Zone.Id
                    && string.Equals(location.Name, choice.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show(this, "这个地区已经在列表中。", Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                SaveLocations(locations.Concat(new[] { choice }).ToList());
            }
        }

        private void SaveLocations(List<ClockLocation> updated)
        {
            try
            {
                store.Save(updated);
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException))
                    throw;
                MessageBox.Show(this, "无法保存时区列表。", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            locations = updated;
            int bottom = Bottom;
            RebuildRows();
            if (Visible)
                Top = Math.Max(Screen.FromControl(this).WorkingArea.Top, bottom - Height);
        }

        private void RebuildRows()
        {
            list.SuspendLayout();
            while (list.Controls.Count != 0)
                list.Controls[0].Dispose();
            list.RowStyles.Clear();
            rows.Clear();
            list.RowCount = Math.Max(1, locations.Count);

            foreach (var location in locations)
            {
                var row = new ClockRow(location,
                    () => SaveLocations(locations.Where(item => item != location).ToList()));
                list.Controls.Add(row, 0, rows.Count);
                rows.Add(row);
            }
            if (rows.Count == 0)
            {
                list.Controls.Add(new Label
                {
                    Text = "还没有地区，点击「添加地区」开始。",
                    ForeColor = Secondary,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill,
                    Height = Ui.Px(68)
                }, 0, 0);
            }
            list.ResumeLayout(true);

            int limit = Math.Min(Ui.Px(522), Screen.FromPoint(Cursor.Position).WorkingArea.Height - Ui.Px(60));
            ClientSize = new Size(ClientSize.Width,
                Math.Min(Ui.Px(76 + Math.Max(1, rows.Count) * 82), limit));
            RefreshTimes();
        }

        private void RefreshTimes()
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var row in rows)
                row.RefreshTime(now);
        }

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            if (key != Keys.Escape)
                return base.ProcessCmdKey(ref message, key);
            Hide();
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                timer.Dispose();
            base.Dispose(disposing);
        }

        private sealed class ClockRow : TableLayoutPanel
        {
            private static readonly Font NameFont = new Font("Segoe UI", 13, FontStyle.Bold);
            private static readonly Font TimeFont = new Font("Consolas", 21);
            private readonly ClockLocation location;
            private readonly Label date;
            private readonly Label time;
            private readonly Label offset;
            private DateTimeOffset? previousTime;

            public ClockRow(ClockLocation location, Action remove)
            {
                this.location = location;
                Dock = DockStyle.Top;
                Height = Ui.Px(74);
                Margin = new Padding(0, 0, 0, Ui.Px(8));
                Padding = new Padding(Ui.Px(11), Ui.Px(7), Ui.Px(5), Ui.Px(7));
                BackColor = Color.White;
                ColumnCount = 3;
                RowCount = 2;
                ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.Px(151)));
                ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.Px(28)));
                RowStyles.Add(new RowStyle(SizeType.Percent, 65));
                RowStyles.Add(new RowStyle(SizeType.Percent, 35));

                var name = RowLabel(location.Name, ContentAlignment.MiddleLeft, Ink);
                name.AccessibleName = location.Name;
                name.AutoEllipsis = true;
                name.Font = NameFont;
                date = RowLabel("", ContentAlignment.MiddleLeft, Secondary);
                time = RowLabel("", ContentAlignment.MiddleRight, Ink);
                time.Font = TimeFont;
                offset = RowLabel("", ContentAlignment.MiddleRight, Secondary);

                var delete = new Button
                {
                    AccessibleName = "移除 " + location.Name,
                    Text = "×",
                    Dock = DockStyle.Fill,
                    Margin = new Padding(Ui.Px(3), 0, 0, 0),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Secondary
                };
                delete.FlatAppearance.BorderSize = 0;
                delete.Click += (sender, args) => remove();
                Controls.Add(name, 0, 0);
                Controls.Add(date, 0, 1);
                Controls.Add(time, 1, 0);
                Controls.Add(offset, 1, 1);
                Controls.Add(delete, 2, 0);
            }

            public void RefreshTime(DateTimeOffset now)
            {
                var current = location.At(now);
                if (!previousTime.HasValue || previousTime.Value.Second != current.Second
                    || previousTime.Value.Minute != current.Minute || previousTime.Value.Hour != current.Hour)
                    time.Text = current.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                if (!previousTime.HasValue || previousTime.Value.Date != current.Date)
                    date.Text = current.ToString("yyyy-MM-dd ddd", Chinese);
                if (!previousTime.HasValue || previousTime.Value.Offset != current.Offset)
                    offset.Text = ClockLocation.FormatOffset(current.Offset);
                previousTime = current;
            }

            private static Label RowLabel(string text, ContentAlignment align, Color color)
            {
                return new Label
                {
                    Text = text,
                    TextAlign = align,
                    ForeColor = color,
                    Dock = DockStyle.Fill,
                    Margin = Padding.Empty
                };
            }
        }
    }
}
