#:property PublishAot=false
// PublishAot=false: a file-based app defaults to native AOT, which pulls in a
// compiler package with a known vulnerability (NU1903, an error here). We never
// publish this script, so AOT is not needed.

// Checks that every rule in docs/specs has at least one test, and that every
// test points to a rule that exists.
//
//   dotnet run --file scripts/SpecCoverage.cs
//
// A rule is a table row in a spec that starts with an ID:  | BOOK-07 | ... |
// A row marked **Removed** is skipped.
// A test covers a rule with:  [Trait("Spec", "BOOK-07")]
// Exit code 0 when everything is covered, 1 when something is missing or unknown.

using System.Text.RegularExpressions;

var root = FindRepositoryRoot(Directory.GetCurrentDirectory());
if (root is null)
{
    Console.Error.WriteLine("Could not find docs/specs in this folder or any parent.");
    return 2;
}

// 1. Collect the rules from the specs.
var ruleRow = new Regex(@"^\|\s*([A-Z]+-\d{2})\s*\|\s*(.*?)\s*\|");
var rules = new SortedDictionary<string, string>(StringComparer.Ordinal);

foreach (var specFile in Directory.GetFiles(Path.Combine(root, "docs", "specs"), "*.md"))
{
    foreach (var line in File.ReadLines(specFile))
    {
        var match = ruleRow.Match(line);
        if (match.Success && !line.Contains("**Removed**", StringComparison.Ordinal))
        {
            rules[match.Groups[1].Value] = match.Groups[2].Value;
        }
    }
}

// 2. Count the tests per rule.
var specTrait = new Regex(@"Trait\(\s*""Spec""\s*,\s*""([A-Z]+-\d{2})""\s*\)");
var testCounts = new Dictionary<string, int>(StringComparer.Ordinal);
var testsFolder = Path.Combine(root, "tests");
var testFiles = Directory.Exists(testsFolder)
    ? Directory.GetFiles(testsFolder, "*.cs", SearchOption.AllDirectories)
    : [];

foreach (var testFile in testFiles.Where(path => !IsBuildOutput(path)))
{
    foreach (Match match in specTrait.Matches(File.ReadAllText(testFile)))
    {
        var id = match.Groups[1].Value;
        testCounts[id] = testCounts.GetValueOrDefault(id) + 1;
    }
}

// 3. Report.
var missing = rules.Keys.Where(id => !testCounts.ContainsKey(id)).ToList();
var unknown = testCounts.Keys.Where(id => !rules.ContainsKey(id)).Order(StringComparer.Ordinal).ToList();

Console.WriteLine($"Rules: {rules.Count}   Covered: {rules.Count - missing.Count}   Missing: {missing.Count}");
Console.WriteLine();

foreach (var (id, text) in rules)
{
    var count = testCounts.GetValueOrDefault(id);
    var status = count > 0 ? $"{count} test(s)" : "MISSING";
    Console.WriteLine($"  {id,-10} {status,-11} {Shorten(text, 70)}");
}

if (unknown.Count > 0)
{
    Console.WriteLine();
    Console.WriteLine("Tests point to rules that do not exist in any spec:");
    foreach (var id in unknown)
    {
        Console.WriteLine($"  {id}");
    }
}

return missing.Count == 0 && unknown.Count == 0 ? 0 : 1;

static string? FindRepositoryRoot(string start)
{
    for (var folder = new DirectoryInfo(start); folder is not null; folder = folder.Parent)
    {
        if (Directory.Exists(Path.Combine(folder.FullName, "docs", "specs")))
        {
            return folder.FullName;
        }
    }

    return null;
}

static bool IsBuildOutput(string path)
{
    var parts = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    return parts.Contains("bin") || parts.Contains("obj");
}

static string Shorten(string text, int maxLength) =>
    text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "…");
