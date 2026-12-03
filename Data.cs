using System.Security.Claims;
using Microsoft.AspNetCore.Html;
namespace NwptOhs;

public static class Data {
    public static string Email(ClaimsPrincipal u) => u.FindFirst("email")?.Value ?? "";
    public static string Unit(ClaimsPrincipal u) => u.FindFirst("unit")?.Value ?? "IT unit";
    public static int Uid(ClaimsPrincipal u) => int.TryParse(u.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var i) ? i : 0;
    public static bool Mgr(ClaimsPrincipal u) => u.IsInRole("OHSOfficer") || u.IsInRole("UnitManager");
    public static string RoleLabel(ClaimsPrincipal u) => u.IsInRole("OHSOfficer") ? "OHS officer" : u.IsInRole("UnitManager") ? "Unit manager" : "Employee";

    static readonly Dictionary<string, string> Icons = new() {
        ["dash"] = "M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z", ["haz"] = "M12 3 2 21h20zM12 10v5M12 18v.01", ["inc"] = "M5 21V4h11l-2 4 2 4H5",
        ["act"] = "M4 4h16v16H4zM8 12l3 3 5-6", ["leg"] = "M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6zM9 12l2 2 4-4", ["trn"] = "M2 9l10-5 10 5-10 5zM6 11v5c3 2 9 2 12 0v-5",
        ["bell"] = "M6 16v-5a6 6 0 0 1 12 0v5l2 2H4zM10 21h4", ["clock"] = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zM12 7v5l3 2", ["chk"] = "M9 4h6v3H9zM6 5h3M15 5h3v15H6V5h3M9 13l2 2 4-5", ["perm"] = "M6 3h9l4 4v14H6zM9 12h7M9 16h5", ["doc"] = "M3 6h7l2 2h9v11H3z", ["cont"] = "M4 20v-2a4 4 0 0 1 4-4h4a4 4 0 0 1 4 4v2M10 4a3 3 0 1 0 0 6 3 3 0 0 0 0-6z" };
    public static HtmlString Ic(string k) => new($"<svg class='ic' viewBox='0 0 24 24'><path d='{Icons[k]}'/></svg>");

    // Risk matrix: rows = likelihood 5..1, columns = severity 1..5 (g low, y medium, o/r high). Risk level and heat map both read from here.
    public static readonly string[] Heat = { "yorrr", "gyorr", "gyyor", "ggyyo", "ggggy" };
    public static string Level(int l, int s) { var c = Heat[Math.Clamp(5 - l, 0, 4)][Math.Clamp(s, 1, 5) - 1]; return c is 'r' or 'o' ? "High" : c == 'y' ? "Medium" : "Low"; }
    public static string Tag(string s) => s switch {
        "Valid" or "Compliant" or "Closed" or "Low" or "Controlled" or "Approved" => "ok", "Due soon" or "Review due" or "Medium" or "Open" or "Requested" => "warn",
        "Expired" or "Missing" or "High" or "Non-compliant" or "Rejected" => "bad", _ => "" };
    public static string DueText(ActionItem a) { if (a.Status == "Closed") return "Effectiveness verified"; var d = (a.Due.Date - DateTime.Today).Days; return d < 0 ? $"Overdue {-d} days" : d == 0 ? "Due today" : $"Due in {d} days"; }
    public static string Ago(DateTime t) { var s = DateTime.Now - t; return s.TotalHours < 1 ? $"{(int)s.TotalMinutes} min ago" : s.TotalHours < 48 ? $"{(int)s.TotalHours} hours ago" : $"{(int)s.TotalDays} days ago"; }

    public static readonly string[] Courses = { "OHS induction", "First aid", "Fire marshal", "Evacuation drill" };
    public static readonly (string, int)[] Clauses = { ("4 Context", 80), ("5 Leadership", 70), ("6 Planning", 65), ("7 Support", 55), ("8 Operation", 60), ("9 Evaluation", 40), ("10 Improvement", 45) };
    public static readonly (string, string)[] Steps = { ("Reported", "Submitted by a worker"), ("Triage", "OHS officer reviews the report"), ("Investigation", "Evidence and interviews"),
        ("Root cause", "Identify underlying causes"), ("Corrective action", "Assign and track actions"), ("Verify and close", "Check effectiveness") };
    public static readonly (string, string)[] Hierarchy = { ("1 Eliminate", "Remove the hazard"), ("2 Substitute", "Replace with a safer option"), ("3 Engineering", "Isolate people from the hazard"),
        ("4 Administrative", "Change how people work"), ("5 PPE", "Last line of defence") };

    // ---- Sites, checklists and helpers added for the multi-site version
    public static readonly string[] Sites = { "Garona Building", "United Building", "PIA", "LandBank" };
    public static readonly string[] DocCats = { "Policy", "Procedure", "Form / template", "Emergency plan", "Legal", "Training material" };
    public static string? Cur(HttpRequest r) => r.Cookies["ohs_site"] is string s && Sites.Contains(s) ? s : null;
    public static HtmlString SiteOpts(string? sel) => new(string.Join("", Sites.Select(s => $"<option{(s == sel ? " selected" : "")}>{s}</option>")));
    public static string DocState(DateTime? d) => d == null ? "Missing" : d.Value.Date < DateTime.Today ? "Expired" : d.Value.Date <= DateTime.Today.AddDays(30) ? "Due soon" : "Valid";
    public static string ScoreTag(int s) => s >= 90 ? "ok" : s >= 70 ? "warn" : "bad";
    public static readonly Dictionary<string, string[]> Checklists = new() {
        ["Office & fire safety"] = new[] { "Fire extinguishers present, serviced and accessible", "Emergency exits clear and signed", "Evacuation plan displayed and current", "First-aid box stocked and first aider named",
            "Electrical leads and plugs undamaged, no overloaded sockets", "Walkways and stairwells clear and non-slip", "Workstations set up ergonomically", "Lighting adequate", "Housekeeping acceptable, no trip hazards", "Fire marshals and assembly point known to staff" },
        ["Storeroom & warehouse"] = new[] { "Racking and stacking stable, load limits displayed", "Forklift operators licensed and pedestrian routes marked", "PPE available and used (boots, hi-vis)", "Fire extinguishers and exits clear",
            "Manual-handling aids available (trolleys)", "Flammables and chemicals stored correctly", "Floors dry, clean and free of obstructions", "Contractor induction records on file" } };
}
