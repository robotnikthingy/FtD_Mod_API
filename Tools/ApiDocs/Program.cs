using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace FtdModApiDocs
{
    /// <summary>
    /// Writes docs/api/*.md: every public type and member of FtdModApi with its XML comment, and a table of every event.
    /// Usage: FtdModApi.ApiDocs [--managed "path\to\From_The_Depths_Data\Managed"] [--src folder] [--check]
    /// Or, to write docs/ as GitHub wiki pages (see WikiExport): --wiki folder [--branch name]
    /// </summary>
    internal static class Program
    {
        private const string DefaultManaged = @"C:\Program Files (x86)\Steam\steamapps\common\From The Depths\From_The_Depths_Data\Managed";

        private static string _managed;

        private static int Main(string[] args)
        {
            string managed = null, src = null, wiki = null, branch = "main";
            bool check = false;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--managed" when i + 1 < args.Length: managed = args[++i]; break;
                    case "--src" when i + 1 < args.Length: src = args[++i]; break;
                    case "--check": check = true; break;
                    case "--wiki" when i + 1 < args.Length: wiki = args[++i]; break;
                    case "--branch" when i + 1 < args.Length: branch = args[++i]; break;
                    default:
                        Console.Error.WriteLine("Unknown option: " + args[i] + " (use --managed <folder>, --src <folder>, --check, --wiki <folder>, --branch <name>)");
                        return 2;
                }
            }

            src ??= typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "SourceRoot").Value;
            if (wiki != null) return new WikiExport(src, branch).Write(wiki);

            _managed = managed ?? Environment.GetEnvironmentVariable("FTD_MANAGED") ?? DefaultManaged;
            if (!File.Exists(Path.Combine(_managed, "Ftd.dll")))
            {
                Console.Error.WriteLine($"Ftd.dll was not found in \"{_managed}\". Pass the game's Managed folder with --managed.");
                return 2;
            }
            AssemblyLoadContext.Default.Resolving += (context, name) =>
            {
                if (name.Name == "mscorlib" || name.Name == "netstandard") return null;
                var path = Path.Combine(_managed, name.Name + ".dll");
                return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
            };
            try
            {
                return Run(src, check);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("The API docs could not be written: " + e);
                return 2;
            }
        }

        // Kept separate so FtdModApi (and through it the game's assemblies) only load after the resolver is in place.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Run(string src, bool check)
        {
            var assembly = typeof(global::FtdModApi.FtdApi).Assembly;
            return new Generator(assembly, src).Write(check);
        }
    }

    internal sealed class Generator
    {
        private sealed class Page
        {
            public string File, Title, Intro;
            public string[] Folders;
        }

        // One page per source folder (or a few). A type lands on the page of the folder its source file is in.
        private static readonly Page[] Pages =
        {
            new Page { File = "core", Title = "Core", Folders = new[] { "", "Core", "Pipelines" }, Intro = "Entry point, feature checks, logging, and the modifier pipelines everything else uses." },
            new Page { File = "damage", Title = "Damage", Folders = new[] { "Damage" }, Intro = "Change projectiles, explosions and the damage blocks take." },
            new Page { File = "blocks", Title = "Blocks", Folders = new[] { "Blocks" }, Intro = "Block health, armour class and stopping power." },
            new Page { File = "tunables", Title = "Tunables and settings", Folders = new[] { "Tunables", "Settings" }, Intro = "The game's balance values, your mod's own values, and the in-game settings menu." },
            new Page { File = "content", Title = "Content", Folders = new[] { "Content" }, Intro = "Hide or replace blocks, stable content ids, and new APS shell parts." },
            new Page { File = "weapons", Title = "APS, CRAM and missiles", Folders = new[] { "Aps", "Cram", "Missiles" }, Intro = "Shell stats, loaders, gauge cap, payloads, CRAM pellets, and missile parts." },
            new Page { File = "systems", Title = "Game systems", Folders = new[] { "Systems" }, Intro = "Hacking, walkers, smoke, detection, supply lines and the Problems tab." },
            new Page { File = "events", Title = "Events", Folders = new[] { "Events" }, Intro = "Every event, and the object each one gives your handler." },
            new Page { File = "craft-data", Title = "Craft data and modules", Folders = new[] { "Craft" }, Intro = "Keep your mod's data on a craft." },
            new Page { File = "breadboards-lua-input", Title = "Breadboards, Lua and keybinds", Folders = new[] { "Breadboards", "Lua", "Input" }, Intro = "Breadboard components, Lua functions and rebindable keys." },
            new Page { File = "modnet", Title = "ModNet", Folders = new[] { "Net" }, Intro = "Messages between the host and clients in multiplayer." },
            new Page { File = "tooling", Title = "Tooling", Folders = new[] { "Patching" }, Intro = "The patch checker. Most mods never need this page." }
        };

        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private readonly Assembly _assembly;
        private readonly string _src;
        private readonly Dictionary<string, XElement> _docs;
        private readonly Dictionary<Type, Page> _pageOf = new Dictionary<Type, Page>();
        private readonly Dictionary<Type, List<string>> _givenBy = new Dictionary<Type, List<string>>();
        private readonly List<string> _undocumented = new List<string>();
        private int _members;

        public Generator(Assembly assembly, string src)
        {
            _assembly = assembly;
            _src = src;
            _docs = XDocument.Load(Path.ChangeExtension(assembly.Location, ".xml"), LoadOptions.PreserveWhitespace)
                .Descendants("member").GroupBy(m => (string)m.Attribute("name")).ToDictionary(g => g.Key, g => g.First());
        }

        public int Write(bool check)
        {
            MapTypesToPages();
            var files = new Dictionary<string, string>();
            foreach (var page in Pages) files["docs/api/" + page.File + ".md"] = Render(page);
            files["docs/api/README.md"] = RenderIndex();

            int stale = 0;
            foreach (var (name, text) in files)
            {
                var path = Path.Combine(_src, name);
                var old = File.Exists(path) ? File.ReadAllText(path).Replace("\r\n", "\n") : null;
                if (old == text) continue;
                stale++;
                Console.WriteLine((check ? "Out of date: " : "Wrote ") + name);
                if (check) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, text, new UTF8Encoding(false));
            }

            Console.WriteLine($"{_pageOf.Count} public types, {_members} members, {_undocumented.Count} without a comment of their own.");
            foreach (var m in _undocumented) Console.WriteLine("  no comment: " + m);
            return check && stale > 0 ? 1 : 0;
        }

        private void MapTypesToPages()
        {
            var root = Path.Combine(_src, "FtdModApi");
            var folderOf = new Dictionary<string, string>();
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
            {
                var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                if (relative.StartsWith("obj/") || relative.StartsWith("bin/")) continue;
                var folder = relative.Contains('/') ? relative.Substring(0, relative.IndexOf('/')) : "";
                foreach (Match m in Regex.Matches(File.ReadAllText(file), @"^\s*public (?:(?:static|sealed|abstract|partial|readonly) )*(?:class|enum|struct|interface) (\w+)", RegexOptions.Multiline))
                {
                    var name = m.Groups[1].Value;
                    if (name == "Events") folder = "Events"; // partial, in several folders
                    if (!folderOf.ContainsKey(name)) folderOf.Add(name, folder);
                }
            }
            foreach (var type in _assembly.GetExportedTypes())
            {
                var outer = type;
                while (outer.DeclaringType != null) outer = outer.DeclaringType;
                if (!folderOf.TryGetValue(PlainName(outer), out var folder)) throw new InvalidOperationException("No source file found for " + type.FullName);
                if (IsEventArea(type))
                    foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(p => p.PropertyType.IsGenericType).OrderBy(p => p.MetadataToken))
                    {
                        var arg = p.PropertyType.GetGenericArguments()[0];
                        if (!_givenBy.TryGetValue(arg, out var list)) _givenBy[arg] = list = new List<string>();
                        list.Add(NameOf(type) + "." + p.Name);
                    }
                _pageOf[type] = Pages.FirstOrDefault(p => p.Folders.Contains(folder)) ?? throw new InvalidOperationException($"Folder {folder} has no page (add it to Pages): {type.FullName}");
            }
        }

        // ---- pages ---------------------------------------------------------------------------------------

        private const string Generated = "<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->\n\n";

        private string RenderIndex()
        {
            var sb = new StringBuilder(Generated);
            sb.Append("# API reference\n\n");
            sb.Append($"Every public type and member of FtdModApi {Version()}. New to the API? Start with [Getting started](../getting-started.md).\n\n");
            sb.Append("| Page | What is in it |\n|---|---|\n");
            foreach (var p in Pages) sb.Append($"| [{p.Title}]({p.File}.md) | {p.Intro} |\n");
            sb.Append("\n## All types\n\n| Type | Page | Summary |\n|---|---|---|\n");
            foreach (var t in _pageOf.Keys.Where(t => !IsEventArea(t)).OrderBy(NameOf, StringComparer.OrdinalIgnoreCase))
                sb.Append($"| [`{NameOf(t)}`]({_pageOf[t].File}.md#{Anchor(t)}) | {_pageOf[t].Title} | {Cell(FirstSentence(Summary(Id(t))))} |\n");
            return sb.ToString();
        }

        private string Version() => _assembly.GetName().Version.ToString(3);

        private string Render(Page page)
        {
            var types = _pageOf.Where(p => p.Value == page).Select(p => p.Key)
                .OrderBy(t => t.IsAbstract && t.IsSealed ? 0 : 1).ThenBy(NameOf, StringComparer.OrdinalIgnoreCase).ToList();
            var areas = types.Where(IsEventArea).ToList();
            types = types.Except(areas).ToList();

            var sb = new StringBuilder(Generated);
            sb.Append($"# {page.Title}\n\n{page.Intro}\n\n[All pages](README.md)\n\n");
            if (areas.Count > 0) EventTables(sb, areas);
            sb.Append("## Types on this page\n\n");
            foreach (var t in types) sb.Append($"- [`{NameOf(t)}`](#{Anchor(t)})\n");
            sb.Append('\n');
            foreach (var t in types) RenderType(sb, t);
            return sb.ToString().TrimEnd('\n') + "\n";
        }

        private static bool IsEventArea(Type t) => t.DeclaringType == typeof(global::FtdModApi.Events) && !t.IsEnum && t.IsAbstract && t.IsSealed;

        private void EventTables(StringBuilder sb, List<Type> areas)
        {
            sb.Append("## All events\n\nSubscribe with `Events.<Area>.<Event>.Subscribe(\"MyMod\", e => ...)`.\n\n"
                      + "- **Side** says which machines raise it: `Host`, `All`, or `Local` (the player who did it).\n"
                      + "- **Thread** `Any` means your handler can run on a worker thread, several at once. `Main` is always the main thread.\n"
                      + "- **Cancel** `yes` means `e.Cancel()` stops the action.\n\n");
            foreach (var area in areas.OrderBy(NameOf, StringComparer.Ordinal))
            {
                sb.Append($"### {NameOf(area)}\n\n");
                var summary = Summary(Id(area));
                if (summary.Length > 0) sb.Append(summary).Append("\n\n");
                sb.Append("| Event | Gives you | Side | Thread | Cancel | When |\n|---|---|---|---|---|---|\n");
                foreach (var p in area.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(p => p.MetadataToken))
                {
                    if (!p.PropertyType.IsGenericType || p.PropertyType.GetGenericTypeDefinition() != typeof(global::FtdModApi.EventChannel<>))
                        throw new InvalidOperationException($"{area.Name}.{p.Name} is not an event");
                    _members++;
                    var channel = p.GetValue(null);
                    object Get(string name) => p.PropertyType.GetProperty(name).GetValue(channel);
                    var arg = p.PropertyType.GetGenericArguments()[0];
                    var when = Summary(Id(p));
                    if (when.Length == 0) when = (string)Get("Description");
                    sb.Append($"| `{p.Name}` | {Link(arg)} | {Get("Side")} | {Get("Thread")} | {((bool)Get("IsCancellable") ? "yes" : "")} | {Cell(when)} |\n");
                }
                sb.Append('\n');
            }
        }

        private string Link(Type t) => _pageOf.TryGetValue(t, out var page) ? $"[`{NameOf(t)}`]({page.File}.md#{Anchor(t)})" : $"`{NameOf(t)}`";

        private void RenderType(StringBuilder sb, Type t)
        {
            sb.Append($"## {NameOf(t).Replace("<", "\\<")}\n\n```csharp\n{Declaration(t)}\n```\n\n");
            if (t.Namespace != "FtdModApi") sb.Append($"Namespace `{t.Namespace}`.\n\n");
            Text(sb, Id(t), NameOf(t));
            if (_givenBy.TryGetValue(t, out var channels)) sb.Append($"Given by {string.Join(", ", channels.Select(c => "`" + c + "`"))}.\n\n");

            if (t.IsEnum)
            {
                sb.Append("| Value | Number | Meaning |\n|---|---|---|\n");
                foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy(f => f.MetadataToken))
                {
                    _members++;
                    sb.Append($"| `{f.Name}` | {Convert.ToInt64(f.GetRawConstantValue())} | {Cell(Summary(Id(f)))} |\n");
                }
                sb.Append('\n');
                return;
            }

            var ctors = t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Where(c => Visible(c) && c.GetParameters().Length > 0).Cast<MemberInfo>();
            var fields = t.GetFields(Declared).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).Cast<MemberInfo>();
            var properties = t.GetProperties(Declared).Where(p => Accessor(p) != null).Cast<MemberInfo>();
            var events = t.GetEvents(Declared).Where(e => Visible(e.AddMethod)).Cast<MemberInfo>();
            var methods = t.GetMethods(Declared).Where(m => Visible(m) && !m.IsSpecialName && !IsObjectOverride(m)).Cast<MemberInfo>();
            Members(sb, "Constructors", ctors, t);
            Members(sb, "Fields", fields, t);
            Members(sb, "Properties", properties, t);
            Members(sb, "Events", events, t);
            Members(sb, "Methods", methods, t);
            if (t.BaseType != null && _pageOf.ContainsKey(Definition(t.BaseType))) sb.Append($"Also has everything from {Link(Definition(t.BaseType))}.\n\n");
        }

        private static Type Definition(Type t) => t.IsGenericType ? t.GetGenericTypeDefinition() : t;

        private void Members(StringBuilder sb, string title, IEnumerable<MemberInfo> members, Type t)
        {
            var list = members.OrderBy(m => m.MetadataToken).ToList();
            if (list.Count == 0) return;
            sb.Append($"**{title}**\n\n");
            foreach (var m in list)
            {
                _members++;
                sb.Append($"- `{Declaration(m)}`");
                var block = new StringBuilder();
                Text(block, Id(m), NameOf(t) + "." + m.Name);
                var body = block.ToString().Trim('\n');
                if (body.Length > 0) sb.Append("  \n  ").Append(body.Replace("\n", "\n  ").Replace("\n  \n", "\n\n"));
                sb.Append('\n');
            }
            sb.Append('\n');
        }

        // ---- comments ------------------------------------------------------------------------------------

        private string Summary(string id) => _docs.TryGetValue(id, out var d) && d.Element("summary") != null ? Markdown(d.Element("summary")) : "";

        private void Text(StringBuilder sb, string id, string name)
        {
            if (!_docs.TryGetValue(id, out var doc) || doc.Element("summary") == null) _undocumented.Add(name);
            if (doc == null) return;
            foreach (var part in new[] { "summary", "remarks" })
                foreach (var e in doc.Elements(part))
                {
                    var text = Markdown(e);
                    if (text.Length > 0) sb.Append(text).Append("\n\n");
                }
            var parameters = doc.Elements("param").Concat(doc.Elements("typeparam")).Select(p => (Name: (string)p.Attribute("name"), Text: Markdown(p))).Where(p => p.Text.Length > 0).ToList();
            foreach (var p in parameters) sb.Append($"- `{p.Name}`: {p.Text.Replace("\n\n", " ")}\n");
            if (parameters.Count > 0) sb.Append('\n');
            var returns = doc.Element("returns") == null ? "" : Markdown(doc.Element("returns"));
            if (returns.Length > 0) sb.Append($"Returns: {returns}\n\n");
            foreach (var e in doc.Elements("example"))
            {
                var text = Markdown(e);
                if (text.Length > 0) sb.Append(text).Append("\n\n");
            }
        }

        private static string Markdown(XElement e)
        {
            var sb = new StringBuilder();
            foreach (var node in e.Nodes())
            {
                switch (node)
                {
                    case XText t: sb.Append(Regex.Replace(t.Value, @"\s+", " ").Replace("<", "\\<")); break;
                    case XElement c:
                        switch (c.Name.LocalName)
                        {
                            case "c": sb.Append('`').Append(c.Value.Trim()).Append('`'); break;
                            case "code": sb.Append("\n\n```csharp\n").Append(Unindent(c.Value)).Append("\n```\n\n"); break;
                            case "see":
                            case "seealso":
                                var cref = (string)c.Attribute("cref");
                                sb.Append(cref != null ? "`" + ShortCref(cref) + "`" : "`" + ((string)c.Attribute("langword") ?? c.Value) + "`");
                                break;
                            case "paramref":
                            case "typeparamref": sb.Append('`').Append((string)c.Attribute("name")).Append('`'); break;
                            case "para": sb.Append("\n\n").Append(Markdown(c)).Append("\n\n"); break;
                            case "list":
                                sb.Append("\n\n");
                                int n = 0;
                                foreach (var item in c.Elements("item"))
                                    sb.Append((string)c.Attribute("type") == "number" ? $"{++n}. " : "- ").Append(Markdown(item).Replace("\n\n", " ")).Append('\n');
                                sb.Append('\n');
                                break;
                            default: sb.Append(Markdown(c)); break;
                        }
                        break;
                }
            }
            var text = Regex.Replace(sb.ToString(), @"[ ]*\n[ ]?(?=\n)", "\n");
            return Regex.Replace(text, @"\n{3,}", "\n\n").Trim();
        }

        private static string Unindent(string code)
        {
            var lines = code.Replace("\r\n", "\n").Trim('\n').TrimEnd().Split('\n');
            int indent = lines.Where(l => l.Trim().Length > 0).Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
            return string.Join("\n", lines.Select(l => l.Length >= indent ? l.Substring(indent).TrimEnd() : l.Trim()));
        }

        private static string ShortCref(string cref)
        {
            var kind = cref[0];
            var name = cref.Substring(2);
            int paren = name.IndexOf('(');
            if (paren >= 0) name = name.Substring(0, paren);
            name = Regex.Replace(name, @"`+\d+|\{[^}]*\}", "");
            var parts = name.Split('.');
            return kind == 'T' || parts.Length < 2 ? parts[^1] : parts[^2] + "." + parts[^1];
        }

        private static string FirstSentence(string text)
        {
            text = Regex.Replace(text.Split("\n\n")[0], @"\s+", " ");
            var m = Regex.Match(text, @"^.*?[^.][.](?=\s+[A-Z`]|$)(?<!e\.g\.)(?<!i\.e\.)");
            return m.Success ? m.Value : text;
        }

        private static string Cell(string text) => Regex.Replace(text, @"\s*\n\s*", " ").Replace("|", "\\|");

        // ---- names ---------------------------------------------------------------------------------------

        private static string PlainName(Type t) => t.Name.Split('`')[0];

        private static string NameOf(Type t)
        {
            var name = PlainName(t);
            if (t.IsGenericType)
            {
                var own = t.GetGenericArguments().Skip(t.DeclaringType?.GetGenericArguments().Length ?? 0).ToList();
                if (own.Count > 0) name += "<" + string.Join(", ", own.Select(TypeName)) + ">";
            }
            return t.DeclaringType != null && !t.IsGenericParameter ? NameOf(t.DeclaringType) + "." + name : name;
        }

        // GitHub's own rule for heading links: lower case, punctuation removed, spaces to dashes.
        private static string Anchor(Type t) => Regex.Replace(NameOf(t).ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-');

        private static readonly Dictionary<Type, string> Keywords = new Dictionary<Type, string>
        {
            [typeof(void)] = "void", [typeof(bool)] = "bool", [typeof(byte)] = "byte", [typeof(sbyte)] = "sbyte", [typeof(short)] = "short",
            [typeof(ushort)] = "ushort", [typeof(int)] = "int", [typeof(uint)] = "uint", [typeof(long)] = "long", [typeof(ulong)] = "ulong",
            [typeof(float)] = "float", [typeof(double)] = "double", [typeof(decimal)] = "decimal", [typeof(string)] = "string", [typeof(object)] = "object"
        };

        private static string TypeName(Type t)
        {
            if (t.IsByRef) return TypeName(t.GetElementType());
            if (t.IsArray) return TypeName(t.GetElementType()) + "[" + new string(',', t.GetArrayRank() - 1) + "]";
            if (Nullable.GetUnderlyingType(t) is Type inner) return TypeName(inner) + "?";
            return Keywords.TryGetValue(t, out var keyword) ? keyword : t.IsGenericParameter ? t.Name : NameOf(t);
        }

        private static bool Visible(MethodBase m) => m != null && (m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly);

        private static MethodInfo Accessor(PropertyInfo p) => Visible(p.GetMethod) ? p.GetMethod : Visible(p.SetMethod) ? p.SetMethod : null;

        private static bool IsObjectOverride(MethodInfo m) => m.GetBaseDefinition().DeclaringType == typeof(object) || (m.Name == "Equals" && m.GetParameters().Length == 1);

        private string Declaration(Type t)
        {
            if (t.IsEnum) return (t.IsDefined(typeof(FlagsAttribute)) ? "[Flags] " : "") + "public enum " + NameOf(t);
            var kind = t.IsInterface ? "interface" : t.IsValueType ? "struct" : t.IsAbstract && t.IsSealed ? "static class" : t.IsAbstract ? "abstract class" : t.IsSealed ? "sealed class" : "class";
            var bases = new List<string>();
            if (t.BaseType != null && t.BaseType != typeof(object) && t.BaseType != typeof(ValueType)) bases.Add(TypeName(t.BaseType));
            var inherited = t.BaseType?.GetInterfaces() ?? Type.EmptyTypes;
            bases.AddRange(t.GetInterfaces().Where(i => i.IsVisible && !inherited.Contains(i)).Select(TypeName));
            return $"public {kind} {NameOf(t)}" + (bases.Count > 0 ? " : " + string.Join(", ", bases) : "") + Constraints(t.IsGenericType ? t.GetGenericArguments() : Type.EmptyTypes);
        }

        private static string Constraints(Type[] arguments)
        {
            var sb = new StringBuilder();
            foreach (var a in arguments)
            {
                var parts = new List<string>();
                if (a.GenericParameterAttributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint)) parts.Add("class");
                bool isStruct = a.GenericParameterAttributes.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint);
                if (isStruct) parts.Add("struct");
                parts.AddRange(a.GetGenericParameterConstraints().Where(c => c != typeof(ValueType)).Select(TypeName));
                if (!isStruct && a.GenericParameterAttributes.HasFlag(GenericParameterAttributes.DefaultConstructorConstraint)) parts.Add("new()");
                if (parts.Count > 0) sb.Append($" where {a.Name} : {string.Join(", ", parts)}");
            }
            return sb.ToString();
        }

        private static string Modifiers(MethodBase m)
        {
            var text = m.IsPublic ? "" : "protected ";
            if (m.IsStatic) text += "static ";
            else if (m.DeclaringType.IsInterface) { }
            else if (m.IsAbstract) text += "abstract ";
            else if (m is MethodInfo i && i.IsVirtual && i.GetBaseDefinition() != i) text += "override ";
            else if (m.IsVirtual && !m.IsFinal) text += "virtual ";
            return text;
        }

        private static string Declaration(MemberInfo member)
        {
            switch (member)
            {
                case ConstructorInfo c: return $"{Modifiers(c)}{PlainName(c.DeclaringType)}({Parameters(c)})";
                case FieldInfo f:
                    var start = (f.IsPublic ? "" : "protected ") + (f.IsLiteral ? "const " : (f.IsStatic ? "static " : "") + (f.IsInitOnly ? "readonly " : ""));
                    return $"{start}{TypeName(f.FieldType)} {f.Name}" + (f.IsLiteral ? " = " + Literal(f.GetRawConstantValue(), f.FieldType) : "");
                case PropertyInfo p:
                    var name = p.GetIndexParameters().Length > 0 ? "this[" + string.Join(", ", p.GetIndexParameters().Select(Parameter)) + "]" : p.Name;
                    return $"{Modifiers(Accessor(p))}{TypeName(p.PropertyType)} {name} {{ {(Visible(p.GetMethod) ? "get; " : "")}{(Visible(p.SetMethod) ? "set; " : "")}}}";
                case EventInfo e: return $"{Modifiers(e.AddMethod)}event {TypeName(e.EventHandlerType)} {e.Name}";
                case MethodInfo m:
                    var generic = m.IsGenericMethod ? "<" + string.Join(", ", m.GetGenericArguments().Select(a => a.Name)) + ">" : "";
                    return $"{Modifiers(m)}{TypeName(m.ReturnType)} {m.Name}{generic}({Parameters(m)})" + (m.IsGenericMethod ? Constraints(m.GetGenericArguments()) : "");
                default: throw new NotSupportedException(member.ToString());
            }
        }

        private static string Parameters(MethodBase m)
            => (m.IsDefined(typeof(ExtensionAttribute)) ? "this " : "") + string.Join(", ", m.GetParameters().Select(Parameter));

        private static string Parameter(ParameterInfo p)
        {
            var prefix = p.ParameterType.IsByRef ? (p.IsOut ? "out " : p.IsIn ? "in " : "ref ") : p.IsDefined(typeof(ParamArrayAttribute)) ? "params " : "";
            return $"{prefix}{TypeName(p.ParameterType)} {p.Name}" + (p.HasDefaultValue ? " = " + Literal(p.RawDefaultValue, p.ParameterType) : "");
        }

        private static string Literal(object value, Type type)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            type = Nullable.GetUnderlyingType(type) ?? type;
            switch (value)
            {
                case null: return type.IsValueType ? "default" : "null";
                case string s: return "\"" + s + "\"";
                case bool b: return b ? "true" : "false";
                case float f: return float.IsNaN(f) ? "float.NaN" : float.IsPositiveInfinity(f) ? "float.PositiveInfinity" : float.IsNegativeInfinity(f) ? "float.NegativeInfinity"
                    : f == float.MaxValue ? "float.MaxValue" : f == float.MinValue ? "float.MinValue" : f.ToString(culture) + "f";
            }
            if (type.IsEnum)
            {
                var name = Enum.ToObject(type, value).ToString();
                return char.IsLetter(name[0]) ? string.Join(" | ", name.Split(", ").Select(n => NameOf(type) + "." + n)) : name;
            }
            return Convert.ToString(value, culture);
        }

        // ---- XML comment ids -----------------------------------------------------------------------------

        private static string Id(Type t) => "T:" + t.FullName.Replace('+', '.');

        private static string Id(MemberInfo m)
        {
            var owner = m.DeclaringType.FullName.Replace('+', '.') + "." + m.Name.Replace('.', '#');
            switch (m)
            {
                case Type t: return Id(t);
                case FieldInfo _: return "F:" + owner;
                case EventInfo _: return "E:" + owner;
                case PropertyInfo p: return "P:" + owner + IdParameters(p.GetIndexParameters());
                case MethodBase b: return "M:" + owner + (b.IsGenericMethod ? "``" + b.GetGenericArguments().Length : "") + IdParameters(b.GetParameters());
                default: throw new NotSupportedException(m.ToString());
            }
        }

        private static string IdParameters(ParameterInfo[] parameters) => parameters.Length == 0 ? "" : "(" + string.Join(",", parameters.Select(p => IdType(p.ParameterType))) + ")";

        private static string IdType(Type t)
        {
            if (t.IsByRef) return IdType(t.GetElementType()) + "@";
            if (t.IsArray) return IdType(t.GetElementType()) + "[" + (t.GetArrayRank() == 1 ? "" : string.Join(",", Enumerable.Repeat("0:", t.GetArrayRank()))) + "]";
            if (t.IsGenericParameter) return (t.DeclaringMethod != null ? "``" : "`") + t.GenericParameterPosition;
            if (!t.IsGenericType) return t.FullName.Replace('+', '.');
            var definition = t.GetGenericTypeDefinition().FullName.Replace('+', '.');
            return Regex.Replace(definition, @"`\d+", "") + "{" + string.Join(",", t.GetGenericArguments().Select(IdType)) + "}";
        }
    }
}
