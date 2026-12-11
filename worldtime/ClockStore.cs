using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace SmallToy.WorldTime
{
    internal sealed class ClockLocation
    {
        public static readonly Dictionary<string, string> KnownNames = new Dictionary<string, string>
        {
            { "China Standard Time", "北京" },
            { "Pacific Standard Time", "洛杉矶" }
        };

        public readonly string Name;
        public readonly TimeZoneInfo Zone;

        public ClockLocation(string name, TimeZoneInfo zone)
        {
            Name = name;
            Zone = zone;
        }

        public DateTimeOffset At(DateTimeOffset instant)
        {
            return TimeZoneInfo.ConvertTime(instant, Zone);
        }

        public static string FormatOffset(TimeSpan offset)
        {
            return "UTC" + (offset < TimeSpan.Zero ? "−" : "+")
                + offset.Duration().ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }
    }

    internal sealed class ClockStore
    {
        private readonly string path;

        public ClockStore() : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SmallToy", "worldtime", "locations.xml"))
        {
        }

        internal ClockStore(string path)
        {
            this.path = path;
        }

        public List<ClockLocation> Load()
        {
            var zones = TimeZoneInfo.GetSystemTimeZones().ToDictionary(zone => zone.Id);
            if (!File.Exists(path))
                return Defaults(zones);

            var root = XElement.Load(path);
            if (root.Name != "locations")
                throw new InvalidDataException();

            var locations = new List<ClockLocation>();
            foreach (var item in root.Elements("location"))
            {
                string name = (string)item.Attribute("name");
                string id = (string)item.Attribute("zone");
                TimeZoneInfo zone;
                if (!string.IsNullOrWhiteSpace(name) && id != null && zones.TryGetValue(id, out zone))
                    locations.Add(new ClockLocation(name, zone));
            }
            return locations;
        }

        internal static List<ClockLocation> Defaults(IDictionary<string, TimeZoneInfo> zones)
        {
            return new[] { "China Standard Time", "Pacific Standard Time" }
                .Where(zones.ContainsKey)
                .Select(id => new ClockLocation(ClockLocation.KnownNames[id], zones[id]))
                .ToList();
        }

        public void Save(IEnumerable<ClockLocation> locations)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + ".tmp";
            new XElement("locations", locations.Select(location => new XElement("location",
                new XAttribute("name", location.Name), new XAttribute("zone", location.Zone.Id))))
                .Save(temporary);

            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }
    }
}
