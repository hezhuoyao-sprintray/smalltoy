using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SmallToy.WorldTime
{
    internal static class Ui
    {
        private static readonly float Scale = ReadScale();

        private static float ReadScale()
        {
            using (var graphics = Graphics.FromHwnd(IntPtr.Zero))
                return graphics.DpiX / 96;
        }

        public static int Px(int logicalPixels)
        {
            return (int)Math.Round(logicalPixels * Scale);
        }
    }

    internal sealed class LocationDialog : Form
    {
        private sealed class ZoneOption
        {
            public readonly TimeZoneInfo Zone;
            public readonly string Name;
            private readonly string display;

            public ZoneOption(TimeZoneInfo zone)
            {
                Zone = zone;
                int prefixEnd = zone.DisplayName.IndexOf(") ", StringComparison.Ordinal);
                string alias;
                if (ClockLocation.KnownNames.TryGetValue(zone.Id, out alias))
                {
                    Name = alias;
                    display = alias + "  " + zone.DisplayName;
                }
                else
                {
                    Name = prefixEnd >= 0 ? zone.DisplayName.Substring(prefixEnd + 2) : zone.DisplayName;
                    display = zone.DisplayName;
                }
            }

            public bool Matches(string query)
            {
                return display.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || Zone.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || (Name == "北京" && "Beijing".IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (Name == "洛杉矶" && "Los Angeles".IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            public override string ToString()
            {
                return display;
            }
        }

        private readonly List<ZoneOption> options;
        private readonly TextBox search = new TextBox { AccessibleName = "搜索地区或时区", Dock = DockStyle.Fill };
        private readonly ListBox results = new ListBox
        {
            AccessibleName = "匹配的时区",
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            HorizontalScrollbar = true
        };
        private readonly TextBox name = new TextBox
        {
            AccessibleName = "显示名称（可选）",
            MaxLength = 64,
            Dock = DockStyle.Fill
        };
        private readonly Button add = new Button { Text = "添加", DialogResult = DialogResult.OK };

        public ClockLocation SelectedLocation { get; private set; }

        public LocationDialog()
        {
            options = TimeZoneInfo.GetSystemTimeZones().Select(zone => new ZoneOption(zone)).ToList();
            Text = "添加地区";
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Ui.Px(424), Ui.Px(338));

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Ui.Px(12)),
                ColumnCount = 1,
                RowCount = 6
            };
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.Px(22)));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.Px(32)));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.Px(22)));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.Px(30)));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Ui.Px(38)));
            body.Controls.Add(FieldLabel("搜索地区或时区"), 0, 0);
            body.Controls.Add(search, 0, 1);
            body.Controls.Add(results, 0, 2);
            body.Controls.Add(FieldLabel("显示名称（可选）"), 0, 3);
            body.Controls.Add(name, 0, 4);
            var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel };
            add.Size = cancel.Size = new Size(Ui.Px(78), Ui.Px(29));
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft
            };
            actions.Controls.Add(add);
            actions.Controls.Add(cancel);
            body.Controls.Add(actions, 0, 5);
            Controls.Add(body);
            AcceptButton = add;
            CancelButton = cancel;

            search.TextChanged += (sender, args) => Filter();
            results.SelectedIndexChanged += (sender, args) => add.Enabled = results.SelectedItem != null;
            results.DoubleClick += (sender, args) => add.PerformClick();
            add.Click += (sender, args) =>
            {
                var option = (ZoneOption)results.SelectedItem;
                var label = name.Text.Trim();
                SelectedLocation = new ClockLocation(label.Length == 0 ? option.Name : label, option.Zone);
            };
            Filter();
            ActiveControl = search;
        }

        private void Filter()
        {
            string query = search.Text.Trim();
            results.BeginUpdate();
            results.Items.Clear();
            results.Items.AddRange(options.Where(option => option.Matches(query)).ToArray());
            results.SelectedIndex = results.Items.Count == 0 ? -1 : 0;
            add.Enabled = results.SelectedIndex >= 0;
            results.EndUpdate();
        }

        private static Label FieldLabel(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft };
        }
    }
}
