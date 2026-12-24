using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GlanceFold;

// Session restore (v1.11.0): open tabs with per-tab current path, sort and
// type filter, plus the active tab and card/details view.
// Stored as session.txt, written atomically via Settings.Write:
//   line 1:  1<TAB>activeIndex<TAB>details(0/1)   (activeIndex -1 = All)
//   others:  origin<TAB>current<TAB>sort<TAB>typeFilter
// Paths cannot contain TAB on Windows, so no escaping is needed.
// Precedence: a non-empty session.txt wins over folders.txt at startup;
// folders.txt keeps being written with the same tab origins so downgrading
// to an older version still opens the same folders (without sub-paths).
// Bookmarks (bookmarks.txt) are independent and untouched. Corrupt lines
// are skipped individually; a missing/garbage file means "no session".
internal sealed class SessionTab
{
    internal string Origin, Current;
    internal int Sort, TypeFilter;
}

internal sealed class SessionData
{
    internal int Active = -1;
    internal bool Details;
    internal readonly List<SessionTab> Tabs = new();

    internal string Encode()
    {
        var lines = new List<string>
        {
            "1\t" + Active.ToString(CultureInfo.InvariantCulture) + "\t" + (Details ? "1" : "0")
        };
        lines.AddRange(Tabs.Select(t => string.Join("\t", t.Origin, t.Current,
            t.Sort.ToString(CultureInfo.InvariantCulture),
            t.TypeFilter.ToString(CultureInfo.InvariantCulture))));
        return string.Join(Environment.NewLine, lines);
    }

    internal static SessionData Parse(IEnumerable<string> lines)
    {
        var data = new SessionData();
        if (lines == null) return data;
        bool header = false;
        var seen = new HashSet<string>(Paths.Compare);
        foreach (string raw in lines)
        {
            string line = raw?.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split('\t');
            if (!header)
            {
                header = true;
                if (parts.Length != 3 || parts[0] != "1"
                    || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int active))
                    return new SessionData();
                data.Active = active;
                data.Details = parts[2] == "1";
                continue;
            }
            if (parts.Length != 4) continue;
            string origin = Paths.Normalize(parts[0]);
            string current = Paths.Normalize(parts[1]);
            if (origin == null || current == null || !seen.Add(origin)) continue;
            int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sort);
            int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int filter);
            data.Tabs.Add(new SessionTab
            {
                Origin = origin,
                Current = current,
                Sort = Math.Max(0, Math.Min(8, sort)),
                TypeFilter = Math.Max(0, Math.Min(5, filter))
            });
        }
        if (data.Active >= data.Tabs.Count) data.Active = data.Tabs.Count - 1;
        return data;
    }

    // Snapshot of the live tabs. Temporary tabs (opened from a command-line
    // argument) are excluded; if one is active the session restores to All.
    internal static SessionData Capture(IEnumerable<Tab> tabs, Tab active, bool details)
    {
        var data = new SessionData { Details = details };
        foreach (var tab in tabs)
        {
            if (tab.Temporary || tab.Origin == null) continue;
            if (tab == active) data.Active = data.Tabs.Count;
            data.Tabs.Add(new SessionTab
            {
                Origin = tab.Origin,
                Current = tab.Current ?? tab.Origin,
                Sort = tab.Sort,
                TypeFilter = tab.TypeFilter
            });
        }
        return data;
    }
}
