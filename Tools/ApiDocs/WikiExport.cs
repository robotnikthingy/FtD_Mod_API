using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FtdModApiDocs
{
    /// <summary>
    /// Writes docs/ as GitHub wiki pages: flat page names, wiki links, a sidebar and a footer.
    /// Fails when a link has no target, or a page has something that belongs in the development notes. Never deletes a page; it lists the ones it didn't write.
    /// </summary>
    internal sealed class WikiExport
    {
        private const string Repo = "https://github.com/robotnikthingy/FtD_Mod_API";

        // Files in docs/ that stay out of the wiki: development notes.
        private static readonly string[] Skipped = { "catalog.md", "design.md", "roadmap.md" };

        // Must not reach the wiki: the project's private workspace, one person's test setup, folders of a real user, email addresses.
        private static readonly Regex Private = new Regex(@"claude\.ai|claude/ftd-|Mods_Example|test setup:|[a-z]:[\\/]Users[\\/]\w|[\w.+-]+@[\w-]+\.\w+", RegexOptions.IgnoreCase);

        // Sidebar order. (file in docs/, wiki page, sidebar text). The docs/api pages are added after these.
        private static readonly (string Group, (string File, string Page, string Text)[] Pages)[] Groups =
        {
            ("Guides", new[]
            {
                ("README.md", "Home", "Home"),
                ("getting-started.md", "Getting-Started", "Getting started"),
                ("blueprint-safety.md", "Blueprint-Safety", "Blueprint safety"),
                ("compatibility.md", "Compatibility", "Compatibility"),
                ("troubleshooting.md", "Troubleshooting", "Troubleshooting")
            }),
            ("Features", new[]
            {
                ("features/modifiers.md", "Modifiers", "Modifiers and priorities"),
                ("features/events.md", "Events", "Events"),
                ("features/tunables.md", "Tunables", "Tunables"),
                ("features/settings-menu.md", "Settings-Menu", "Settings menu"),
                ("features/content.md", "Content", "Content"),
                ("features/blocks.md", "Blocks", "Block health and armour"),
                ("features/aps.md", "APS", "APS"),
                ("features/cram.md", "CRAM-Pellets", "CRAM pellets"),
                ("features/missiles.md", "Missile-Parts", "Missile parts"),
                ("features/game-systems.md", "Game-Systems", "Game systems"),
                ("features/breadboards.md", "Breadboards", "Breadboard components"),
                ("features/craft-data.md", "Craft-Data", "Craft data and modules"),
                ("features/modnet.md", "ModNet", "ModNet"),
                ("features/logging.md", "Logging", "Logging"),
                ("features/feature-list.md", "Feature-List", "Feature list")
            }),
            ("The project", new[]
            {
                ("building-the-api.md", "Building-the-API", "Building the API"),
                ("testing-in-game.md", "Testing-in-Game", "Testing in game"),
                ("licence.md", "Licence", "Licence")
            })
        };

        private sealed class Doc
        {
            public string File, Page, Text, Title;
            public string[] Lines;
            public HashSet<string> Anchors = new HashSet<string>();
        }

        private readonly string _src, _branch;
        private readonly List<string> _problems = new List<string>();
        private int _links;

        public WikiExport(string src, string branch)
        {
            _src = Path.GetFullPath(src);
            _branch = branch;
        }

        public int Write(string output)
        {
            var docs = Path.Combine(_src, "docs");
            var pages = new Dictionary<string, Doc>(StringComparer.OrdinalIgnoreCase);
            var api = Directory.GetFiles(Path.Combine(docs, "api"), "*.md").Select(f => "api/" + Path.GetFileName(f)).OrderBy(f => f == "api/README.md" ? "" : f, StringComparer.Ordinal)
                .Select(f => (File: f, Page: f == "api/README.md" ? "API-Reference" : "API-" + TitleCase(Path.GetFileNameWithoutExtension(f)), Text: (string)null)).ToArray();
            foreach (var (file, page, text) in Groups.SelectMany(g => g.Pages).Concat(api)) pages.Add(file, Load(docs, file, page, text));

            foreach (var same in pages.Values.GroupBy(p => p.Page, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1)) _problems.Add("Two files make the page " + same.Key);
            foreach (var f in Directory.GetFiles(docs, "*.md", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(docs, f).Replace('\\', '/')))
                if (!pages.ContainsKey(f) && !Skipped.Contains(f)) _problems.Add($"docs/{f} has no wiki page: add it to WikiExport.Groups or Skipped");

            var files = pages.Values.ToDictionary(p => p.Page + ".md", p => Render(p, pages));
            files["_Sidebar.md"] = Sidebar(api.Select(a => pages[a.File]));
            files["_Footer.md"] = $"These pages are written from the [docs folder]({Repo}/tree/{_branch}/docs). Changes made here are overwritten; [open an issue]({Repo}/issues) instead.\n";

            foreach (var (name, text) in files)
                foreach (Match m in Private.Matches(text)) _problems.Add($"{name}: \"{m.Value}\" must not be in the wiki");

            if (_problems.Count > 0)
            {
                foreach (var p in _problems) Console.Error.WriteLine(p);
                Console.Error.WriteLine("Nothing was written.");
                return 1;
            }
            Directory.CreateDirectory(output);
            foreach (var (name, text) in files) File.WriteAllText(Path.Combine(output, name), text, new UTF8Encoding(false));
            foreach (var f in Directory.GetFiles(output, "*.md").Select(Path.GetFileName).Where(f => !files.ContainsKey(f))) Console.WriteLine("Not written by this tool, left alone: " + f);
            Console.WriteLine($"Wrote {pages.Count} wiki pages, a sidebar and a footer to {output}. {_links} links between pages and to the repository checked.");
            return 0;
        }

        private Doc Load(string docs, string file, string page, string text)
        {
            var lines = File.ReadAllText(Path.Combine(docs, file)).Replace("\r\n", "\n").TrimEnd('\n').Split('\n').ToList();
            lines.RemoveAll(l => l.StartsWith("<!--") && l.EndsWith("-->"));
            var doc = new Doc { File = file, Page = page };
            // GitHub shows the page name as the heading, so the file's own title is left out.
            int title = lines.FindIndex(l => l.StartsWith("# "));
            if (title < 0) _problems.Add($"docs/{file} has no title");
            else { doc.Title = lines[title].Substring(2); lines.RemoveRange(0, title + 1); }
            doc.Text = text ?? doc.Title;
            doc.Lines = lines.SkipWhile(string.IsNullOrWhiteSpace).ToArray();

            var seen = new Dictionary<string, int>();
            foreach (var (line, code) in WithCode(doc.Lines))
            {
                var m = code ? Match.Empty : Regex.Match(line, "^#{2,6} (.*)$");
                if (!m.Success) continue;
                var slug = Regex.Replace(Regex.Replace(m.Groups[1].Value, @"\[([^\]]*)\]\([^)]*\)", "$1").Trim().ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-');
                seen.TryGetValue(slug, out int n);
                seen[slug] = n + 1;
                doc.Anchors.Add(n == 0 ? slug : slug + "-" + n);
            }
            return doc;
        }

        private string Render(Doc doc, Dictionary<string, Doc> pages)
        {
            var sb = new StringBuilder();
            if (doc.Page == "Home" && _branch != "main")
                sb.Append($"> The code these pages describe is on the [{_branch}]({Repo}/tree/{_branch}) branch. It isn't in `main` yet, which has an older version.\n\n");
            foreach (var (line, code) in WithCode(doc.Lines))
            {
                var text = code
                    ? _branch == "main" ? line : line.Replace($"git clone {Repo}.git", $"git clone -b {_branch} {Repo}.git")
                    : Regex.Replace(line, @"\]\(([^)\s]+)\)", m => "](" + Link(doc, m.Groups[1].Value, pages) + ")");
                sb.Append(text).Append('\n');
            }
            return sb.ToString();
        }

        private string Link(Doc from, string target, Dictionary<string, Doc> pages)
        {
            if (Regex.IsMatch(target, "^[a-z]+:")) return target;
            _links++;
            int hash = target.IndexOf('#');
            var path = hash < 0 ? target : target.Substring(0, hash);
            var anchor = hash < 0 ? "" : target.Substring(hash + 1);

            var docs = Path.Combine(_src, "docs");
            var full = path == "" ? Path.Combine(docs, from.File) : Path.GetFullPath(Path.Combine(docs, Path.GetDirectoryName(from.File) ?? "", path));
            if (pages.TryGetValue(Path.GetRelativePath(docs, full).Replace('\\', '/'), out var page))
            {
                if (anchor != "" && !page.Anchors.Contains(anchor)) _problems.Add($"docs/{from.File}: no heading for {target}");
                return (path == "" ? "" : page.Page) + (anchor == "" ? "" : "#" + anchor);
            }
            var relative = Path.GetRelativePath(_src, full).Replace('\\', '/');
            if (relative.StartsWith("docs/") && Skipped.Contains(relative.Substring(5))) _problems.Add($"docs/{from.File}: {target} is a development note, which the wiki doesn't link to");
            if (relative.StartsWith("..") || !File.Exists(full) && !Directory.Exists(full)) _problems.Add($"docs/{from.File}: {target} doesn't exist");
            return $"{Repo}/{(Directory.Exists(full) ? "tree" : "blob")}/{_branch}/{relative}" + (anchor == "" ? "" : "#" + anchor);
        }

        private static string Sidebar(IEnumerable<Doc> api)
        {
            var sb = new StringBuilder();
            foreach (var (group, pages) in Groups.Take(2)) Section(sb, group, pages.Select(p => (p.Text, p.Page)));
            Section(sb, "API reference", api.Select(d => (d.Page == "API-Reference" ? "All types" : d.Title, d.Page)));
            foreach (var (group, pages) in Groups.Skip(2)) Section(sb, group, pages.Select(p => (p.Text, p.Page)));
            return sb.ToString();
        }

        private static void Section(StringBuilder sb, string title, IEnumerable<(string Text, string Page)> links)
        {
            sb.Append("**").Append(title).Append("**\n\n");
            foreach (var (text, page) in links) sb.Append($"- [{text}]({page})\n");
            sb.Append('\n');
        }

        private static IEnumerable<(string Line, bool Code)> WithCode(IEnumerable<string> lines)
        {
            bool code = false;
            foreach (var line in lines)
            {
                bool fence = line.TrimStart().StartsWith("```");
                yield return (line, code || fence);
                if (fence) code = !code;
            }
        }

        private static string TitleCase(string name) => name == "modnet" ? "ModNet" : string.Join("-", name.Split('-').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
    }
}
