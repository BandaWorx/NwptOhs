using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace NwptOhs.Controllers;

[Authorize]
public partial class OhsController(Db db, IWebHostEnvironment env) : Controller {
    bool Mgr => Data.Mgr(User);
    Db DB => db; IWebHostEnvironment ENV => env;
    string Unit => Data.Unit(User);
    IActionResult Deny() { TempData["err"] = "Only OHS officers and unit managers can do that."; return RedirectToAction(nameof(Dashboard)); }
    static string Next(IEnumerable<string> codes, string p) => $"{p}-{codes.Select(c => int.Parse(c[(p.Length + 1)..])).DefaultIfEmpty(0).Max() + 1:000}";
    static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

    public async Task<IActionResult> Dashboard(string scope = "unit") {
        var all = scope == "all"; var u = Unit; var today = DateTime.Today; var cs = CurSite;
        var inc = await db.Incidents.Where(x => (all || x.Unit == u) && (cs == null || x.Site == cs)).ToListAsync();
        var haz = await db.Hazards.Where(x => (all || x.Unit == u) && (cs == null || x.Site == cs)).ToListAsync();
        var acts = await db.Actions.Where(x => cs == null || x.Site == cs).ToListAsync(); var aud = await db.Audits.Where(x => cs == null || x.Site == cs).ToListAsync();
        var tr = await db.Training.Where(x => x.Status != "Not required").ToListAsync();
        var d = new Dash { All = all };
        d.Open = inc.Count(x => x.Status < 7); d.Investigating = inc.Count(x => x.Status == 3);
        var od = acts.Where(x => x.Status != "Closed" && x.Due.Date < today).ToList(); d.Overdue = od.Count; d.OverdueHigh = od.Count(x => x.Priority == "High");
        d.TrainPct = tr.Count == 0 ? 0 : tr.Count(x => x.Status == "Valid") * 100 / tr.Count;
        d.Findings = aud.Sum(x => x.Findings); d.AuditsSoon = aud.Count(x => x.Date >= today && x.Date <= today.AddDays(30));
        var first = new DateTime(today.Year, today.Month, 1);
        for (int n = 0; n < 12; n++) {
            var m = first.AddMonths(n - 11); d.Months[n] = m.ToString("MMM")[..1];
            d.Near[n] = inc.Count(x => x.Type == "Near miss" && x.When.Year == m.Year && x.When.Month == m.Month);
            d.Inc[n] = inc.Count(x => x.Type != "Near miss" && x.When.Year == m.Year && x.When.Month == m.Month);
        }
        foreach (var h in haz) { var k = $"{6 - h.L},{h.S}"; d.Heat[k] = d.Heat.GetValueOrDefault(k) + 1; }
        var li = inc.OrderByDescending(x => x.Created).FirstOrDefault();
        if (li != null) d.Recent.Add(new[] { li.Code, $"{li.Type} reported at {li.Location}", Data.Ago(li.Created) });
        var oa = acts.Where(x => x.Status != "Closed").OrderBy(x => x.Due).FirstOrDefault();
        if (oa != null) d.Recent.Add(new[] { oa.Code, oa.Due.Date < today ? "Corrective action overdue" : "Next corrective action due", $"{oa.Owner} · {Math.Abs((oa.Due.Date - today).Days)} days" });
        var na = aud.Where(x => x.Date >= today).OrderBy(x => x.Date).FirstOrDefault();
        if (na != null) d.Recent.Add(new[] { na.Code, "Internal audit scheduled", $"{na.Title} · {na.Date:MMM yyyy}" });
        foreach (var s in Data.Sites) {   // cross-site overview, ignores the site filter
            var si = await db.Incidents.CountAsync(x => x.Site == s && x.Status < 7); var sa = await db.Actions.CountAsync(x => x.Site == s && x.Status != "Closed" && x.Due < today);
            var ins = await db.Inspections.Where(x => x.Site == s).OrderByDescending(x => x.Date).FirstOrDefaultAsync(); var sp = await db.Permits.CountAsync(x => x.Site == s && x.Status == "Approved" && x.ValidTo >= today);
            d.Sites.Add(new[] { s, si.ToString(), sa.ToString(), ins == null ? "–" : ins.Score + "%", sp.ToString() });
        }
        return View(d);
    }

    // ---------- Hazards ----------
    public async Task<IActionResult> Hazards(string? q, string? level, string? status, string unit = "mine") {
        var u = Unit; var cs = CurSite; var l = await db.Hazards.Where(h => (unit == "all" || h.Unit == u) && (cs == null || h.Site == cs)).ToListAsync();
        if (!string.IsNullOrWhiteSpace(q)) l = l.Where(h => h.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || h.Loc.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrEmpty(level)) l = l.Where(h => h.Level == level).ToList();
        if (!string.IsNullOrEmpty(status)) l = l.Where(h => h.Status == status).ToList();
        ViewBag.Reqs = await db.Requirements.Select(r => r.Name).ToListAsync(); ViewBag.Q = q; ViewBag.Level = level; ViewBag.St = status; ViewBag.UnitSel = unit;
        return View(l.OrderBy(h => h.Code).ToList());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddHazard([Bind("Name,Site,Loc,L,S,ResL,ResS,Legal,Control,Owner,Review")] Hazard h) {
        if (!Mgr) return Deny();
        h.Code = Next(await db.Hazards.Select(x => x.Code).ToListAsync(), "HZ"); h.Unit = Unit; h.Approval = "Draft"; db.Hazards.Add(h); await db.SaveChangesAsync();
        TempData["msg"] = $"Hazard {h.Code} added as a draft. Approve it to make it active."; return RedirectToAction(nameof(Hazards));
    }
    public async Task<IActionResult> ExportHazards() {
        var sb = new StringBuilder("ID,Hazard,Location,L,S,Risk,Control,Owner,Review,Status\n");
        foreach (var h in await db.Hazards.OrderBy(x => x.Code).ToListAsync()) sb.AppendLine(string.Join(",", Q(h.Code), Q(h.Name), Q(h.Loc), h.L, h.S, Q(h.Level), Q(h.Control), Q(h.Owner), Q(h.Review), Q(h.Status)));
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "hazard-register.csv");
    }

    // ---------- Incidents ----------
    public async Task<IActionResult> Incidents(int? id) {
        var uid = Data.Uid(User); var mgr = Mgr;
        var cs = CurSite; var list = await db.Incidents.Where(i => (mgr || i.ReporterId == uid) && (cs == null || i.Site == cs)).OrderByDescending(i => i.Created).Take(15).ToListAsync();
        ViewBag.Investigators = await db.Users.Where(u => u.Role != "Employee").Select(u => u.Name).ToListAsync(); ViewBag.Haz = await db.Hazards.Where(h => h.Approval == "Approved").OrderBy(h => h.Code).Select(h => h.Code + " " + h.Name).ToListAsync(); ViewBag.List = list; ViewBag.Sel = id.HasValue ? list.FirstOrDefault(i => i.Id == id) : list.FirstOrDefault();
        return View(new IncidentForm());
    }
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(60_000_000)]
    public async Task<IActionResult> Incidents(IncidentForm form, List<IFormFile> files) {
        var code = Next(await db.Incidents.Select(x => x.Code).ToListAsync(), "INC");
        var dir = Path.Combine(env.ContentRootPath, "App_Data", "uploads"); Directory.CreateDirectory(dir);
        var names = new List<string>();
        foreach (var f in files.Where(x => x.Length > 0)) {
            var nm = $"{code}_{Path.GetFileName(f.FileName)}"; using var s = System.IO.File.Create(Path.Combine(dir, nm)); await f.CopyToAsync(s); names.Add(nm);
        }
        var inc = new Incident { Code = code, Type = form.Type, When = form.When ?? DateTime.Now, Location = form.Location ?? "", Unit = Unit, Site = form.Site ?? CurSite ?? Data.Sites[0], What = form.What ?? "", People = form.People ?? "",
            Immediate = form.Immediate ?? "", Statutory = form.Statutory, Anonymous = form.Anonymous, ReporterId = Data.Uid(User), Reporter = form.Anonymous ? "Anonymous" : User.Identity?.Name ?? "",
            Files = string.Join("|", names), Created = DateTime.Now };
        db.Incidents.Add(inc); await db.SaveChangesAsync();
        TempData["msg"] = $"Report {code} submitted to the OHS officer."; return RedirectToAction(nameof(Incidents), new { id = inc.Id });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Advance(int id) {
        if (!Mgr) return Deny();
        var i = await db.Incidents.FindAsync(id); if (i != null) { if (i.Status >= 6) TempData["err"] = "Use Sign off and close on the report to finish it."; else { i.Status++; await db.SaveChangesAsync(); } }
        return RedirectToAction(nameof(Incidents), new { id });
    }
    public async Task<IActionResult> Download(string name) {
        name = Path.GetFileName(name); var mgr = Mgr; var uid = Data.Uid(User);
        var ok = await db.Incidents.AnyAsync(i => i.Files.Contains(name) && (mgr || i.ReporterId == uid));
        var p = Path.Combine(env.ContentRootPath, "App_Data", "uploads", name);
        return ok && System.IO.File.Exists(p) ? PhysicalFile(p, "application/octet-stream", name) : NotFound();
    }

    // ---------- Actions ----------
    public async Task<IActionResult> Actions(bool overdue = false) {
        var cs = CurSite; var l = await db.Actions.Where(a => cs == null || a.Site == cs).OrderBy(a => a.Due).ToListAsync();
        if (overdue) l = l.Where(a => a.Status != "Closed" && a.Due.Date < DateTime.Today).ToList();
        ViewBag.Overdue = overdue; return View(l);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAction([Bind("Title,Site,Owner,Priority,Due")] ActionItem a) {
        if (!Mgr) return Deny();
        a.Code = Next(await db.Actions.Select(x => x.Code).ToListAsync(), "ACT"); a.Status = "Open"; db.Actions.Add(a); await db.SaveChangesAsync();
        TempData["msg"] = $"Action {a.Code} created."; return RedirectToAction(nameof(Actions));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, string op) {
        if (!Mgr) return Deny();
        var a = await db.Actions.FindAsync(id);
        if (a != null) {
            if (op == "start") { a.Status = "InProgress"; a.Progress = 10; } else if (op == "more") a.Progress = Math.Min(100, a.Progress + 25); else if (op == "close") { a.Status = "Closed"; a.Progress = 100; }
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Actions));
    }

    // ---------- Compliance & audits ----------
    public async Task<IActionResult> Compliance() {
        var cs = CurSite; var req = await db.Requirements.OrderBy(r => r.Id).ToListAsync(); var aud = await db.Audits.Where(a => cs == null || a.Site == cs).OrderBy(a => a.Date).ToListAsync();
        var inc = await db.Incidents.ToListAsync(); var tr = await db.Training.Where(t => t.Status != "Not required").ToListAsync();
        var pct = req.Count == 0 ? 0 : req.Count(r => r.Status == "Compliant") * 100 / req.Count; var tp = tr.Count == 0 ? 0 : tr.Count(t => t.Status == "Valid") * 100 / tr.Count;
        ViewBag.Audits = aud;
        ViewBag.Agenda = new List<string> { $"Audit results: {aud.Sum(a => a.Findings)} open findings across {aud.Count} audits",
            $"Incident trends: {inc.Count(i => i.Created > DateTime.Now.AddDays(-90))} reports in the last 90 days, {inc.Count(i => i.Status < 7)} still open",
            $"Objectives progress: training compliance {tp}% against a 95% target", $"Legal compliance: {pct}% of requirements compliant" };
        return View(req);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAudit([Bind("Title,Site,Date,Findings")] Audit a) {
        if (!Mgr) return Deny();
        a.Code = Next(await db.Audits.Select(x => x.Code).ToListAsync(), "AUD"); db.Audits.Add(a); await db.SaveChangesAsync();
        TempData["msg"] = $"Audit {a.Code} scheduled."; return RedirectToAction(nameof(Compliance));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(string kind, int id, string status) {
        if (!Mgr) return Deny();
        if (kind == "hazard") { var h = await db.Hazards.FindAsync(id); if (h != null) h.Status = status; }
        else { var r = await db.Requirements.FindAsync(id); if (r != null) r.Status = status; }
        await db.SaveChangesAsync(); return RedirectToAction(kind == "hazard" ? nameof(Hazards) : nameof(Compliance));
    }

    // ---------- Training ----------
    public async Task<IActionResult> Training() { var cs = CurSite; ViewBag.Meetings = await db.Meetings.Where(m => cs == null || m.Site == cs).OrderByDescending(m => m.Date).Take(6).ToListAsync(); return View(await db.Training.OrderBy(t => t.Id).ToListAsync()); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTraining(string role, string course, string status) {
        if (!Mgr) return Deny();
        var r = await db.Training.FirstOrDefaultAsync(t => t.Role == role && t.Course == course);
        if (r == null) db.Training.Add(new TrainingRecord { Role = role.Trim(), Course = course, Status = status }); else r.Status = status;
        await db.SaveChangesAsync(); TempData["msg"] = $"{course} for {role}: {status}."; return RedirectToAction(nameof(Training));
    }
    public async Task<IActionResult> ExportTraining() {
        var sb = new StringBuilder("Role,Course,Status\n");
        foreach (var t in await db.Training.OrderBy(x => x.Id).ToListAsync()) sb.AppendLine(string.Join(",", Q(t.Role), Q(t.Course), Q(t.Status)));
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "competence-matrix.csv");
    }

    // ---------- Search ----------
    public async Task<IActionResult> Search(string? q) {
        q = (q ?? "").Trim(); ViewBag.Q = q; var like = $"%{q}%"; var mgr = Mgr; var uid = Data.Uid(User);
        ViewBag.H = await db.Hazards.Where(h => EF.Functions.Like(h.Name, like) || EF.Functions.Like(h.Loc, like) || EF.Functions.Like(h.Code, like)).ToListAsync();
        ViewBag.I = await db.Incidents.Where(i => (mgr || i.ReporterId == uid) && (EF.Functions.Like(i.What, like) || EF.Functions.Like(i.Location, like) || EF.Functions.Like(i.Code, like))).OrderByDescending(i => i.Created).Take(20).ToListAsync();
        ViewBag.A = await db.Actions.Where(a => EF.Functions.Like(a.Title, like) || EF.Functions.Like(a.Code, like)).ToListAsync();
        return View();
    }
}
