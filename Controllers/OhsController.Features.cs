using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace NwptOhs.Controllers;

public partial class OhsController {
    string? CurSite => Data.Cur(Request);

    // ---------- Site switcher (stored in a cookie, applied to every page) ----------
    public IActionResult SetSite(string? site, string? returnUrl) {
        Response.Cookies.Append("ohs_site", site ?? "", new CookieOptions { MaxAge = TimeSpan.FromDays(365), HttpOnly = true });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }

    // ---------- Inspections: checklist, score, failed items become corrective actions ----------
    public async Task<IActionResult> Inspections(string? tpl) {
        var cs = CurSite; ViewBag.Tpl = tpl != null && Data.Checklists.ContainsKey(tpl) ? tpl : null;
        return View(await DB.Inspections.Where(i => cs == null || i.Site == cs).OrderByDescending(i => i.Date).Take(30).ToListAsync());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Inspections(string site, string tpl, string? owner, string? notes, IFormCollection f) {
        if (!Data.Checklists.TryGetValue(tpl, out var items)) return RedirectToAction(nameof(Inspections));
        var code = Next(await DB.Inspections.Select(x => x.Code).ToListAsync(), "INS"); var actCodes = await DB.Actions.Select(x => x.Code).ToListAsync();
        int pass = 0; var failed = new List<string>();
        for (int n = 0; n < items.Length; n++) { var r = f["r" + n].ToString(); if (r == "Pass") pass++; else if (r == "Fail") failed.Add(items[n]); }
        var ins = new Inspection { Code = code, Site = site, Template = tpl, Inspector = User.Identity?.Name ?? "", Date = DateTime.Now, Failed = failed.Count, Notes = notes ?? "",
            Score = pass + failed.Count == 0 ? 100 : pass * 100 / (pass + failed.Count) };
        DB.Inspections.Add(ins);
        foreach (var it in failed) {
            var crit = it.Contains("Fire") || it.Contains("exit") || it.Contains("Electrical"); var ac = Next(actCodes, "ACT"); actCodes.Add(ac);
            DB.Actions.Add(new ActionItem { Code = ac, Title = $"{code}: {it}", Owner = string.IsNullOrWhiteSpace(owner) ? "Facilities" : owner.Trim(), Priority = crit ? "High" : "Medium",
                Status = "Open", Due = DateTime.Today.AddDays(crit ? 7 : 14), Site = site, Source = "Inspection " + code });
        }
        await DB.SaveChangesAsync();
        TempData["msg"] = failed.Count == 0 ? $"Inspection {code} saved: all items passed ({ins.Score}%)." : $"Inspection {code} saved ({ins.Score}%). {failed.Count} corrective action(s) were created automatically.";
        return RedirectToAction(nameof(Inspections));
    }

    // ---------- Permits to work (contractors and high-risk work) ----------
    public async Task<IActionResult> Permits() { var cs = CurSite; ViewBag.Contractors = await DB.Contractors.OrderBy(c => c.Name).Select(c => c.Name).ToListAsync(); return View(await DB.Permits.Where(p => cs == null || p.Site == cs).OrderByDescending(p => p.ValidFrom).ToListAsync()); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Permits([Bind("Site,Contractor,Work,Controls,ValidFrom,ValidTo")] Permit p) {
        p.Code = Next(await DB.Permits.Select(x => x.Code).ToListAsync(), "PTW"); p.Status = "Requested"; p.RequestedBy = User.Identity?.Name ?? "";
        DB.Permits.Add(p); await DB.SaveChangesAsync();
        TempData["msg"] = $"Permit {p.Code} requested. An OHS officer or unit manager will review it."; return RedirectToAction(nameof(Permits));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PermitStatus(int id, string status) {
        if (!Mgr) return Deny();
        var p = await DB.Permits.FindAsync(id);
        if (p != null) {
            if (status == "Approved") {
                var c = await DB.Contractors.FirstOrDefaultAsync(x => x.Name == p.Contractor);
                if (c == null || !c.Ok) { TempData["err"] = $"{p.Contractor} cannot be approved yet: the contractor needs a valid COID letter, insurance, health and safety plan and induction."; return RedirectToAction(nameof(Contractors)); }
            }
            p.Status = status; await DB.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Permits));
    }

    // ---------- Meetings (OHS committee, toolbox talks) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMeeting([Bind("Site,Type,Date,Topic,Attendees,Minutes")] Meeting m) {
        if (!Mgr) return Deny();
        DB.Meetings.Add(m); await DB.SaveChangesAsync(); TempData["msg"] = "Meeting recorded."; return RedirectToAction(nameof(Training));
    }

    // ---------- Document library ----------
    public async Task<IActionResult> Documents(string? cat, string? q) {
        var cs = CurSite; var l = await DB.Docs.Where(d => cs == null || d.Site == "All sites" || d.Site == cs).OrderBy(d => d.Category).ThenBy(d => d.Title).ToListAsync();
        if (!string.IsNullOrEmpty(cat)) l = l.Where(d => d.Category == cat).ToList();
        if (!string.IsNullOrWhiteSpace(q)) l = l.Where(d => d.Title.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        ViewBag.Cat = cat; ViewBag.Q = q; ViewBag.Acks = await DB.Acks.ToListAsync(); ViewBag.Total = await DB.Users.CountAsync(); return View(l);
    }
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(60_000_000)]
    public async Task<IActionResult> Documents(string title, string category, string site, string? version, IFormFile? file) {
        if (!Mgr) return Deny();
        if (file == null || file.Length == 0) { TempData["err"] = "Choose a file to upload."; return RedirectToAction(nameof(Documents)); }
        var dir = Path.Combine(ENV.ContentRootPath, "App_Data", "docs"); Directory.CreateDirectory(dir);
        var stored = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
        using (var s = System.IO.File.Create(Path.Combine(dir, stored))) await file.CopyToAsync(s);
        DB.Docs.Add(new Doc { Title = title, Category = category, Site = site, Version = string.IsNullOrWhiteSpace(version) ? "1.0" : version, FileName = Path.GetFileName(file.FileName), Stored = stored, By = User.Identity?.Name ?? "", Uploaded = DateTime.Now });
        await DB.SaveChangesAsync(); TempData["msg"] = "Document uploaded."; return RedirectToAction(nameof(Documents));
    }
    public async Task<IActionResult> DownloadDoc(int id) {
        var d = await DB.Docs.FindAsync(id); if (d == null) return NotFound();
        var p = Path.Combine(ENV.ContentRootPath, "App_Data", "docs", d.Stored);
        return System.IO.File.Exists(p) ? PhysicalFile(p, "application/octet-stream", d.FileName) : NotFound();
    }

    // ---------- Risk assessment approval: a high residual risk creates a corrective action (non-conformance) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveHazard(int id) {
        if (!Mgr) return Deny();
        var h = await DB.Hazards.FindAsync(id); if (h == null) return RedirectToAction(nameof(Hazards));
        h.Approval = "Approved"; var msg = $"{h.Code} approved.";
        if (h.Level == "High" && (h.Residual == "–" || h.Residual == "High")) {
            var ac = Next(await DB.Actions.Select(x => x.Code).ToListAsync(), "ACT");
            DB.Actions.Add(new ActionItem { Code = ac, Title = $"Control high risk {h.Code}: {h.Name}", Owner = h.Owner, Priority = "High", Status = "Open", Due = DateTime.Today.AddDays(14), Site = h.Site, Source = "Risk " + h.Code });
            msg += $" The residual risk is still high, so corrective action {ac} was created.";
        }
        await DB.SaveChangesAsync(); TempData["msg"] = msg; return RedirectToAction(nameof(Hazards));
    }

    // ---------- Incident investigation and digital sign-off ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Investigate(int id, string? investigator, string? hazard, string? rootCause) {
        if (!Mgr) return Deny();
        var i = await DB.Incidents.FindAsync(id); if (i == null) return RedirectToAction(nameof(Incidents));
        i.Investigator = investigator ?? ""; i.HazardCode = hazard ?? ""; i.RootCause = rootCause ?? "";
        if (i.Status < 3 && i.Investigator != "") i.Status = 3;
        await DB.SaveChangesAsync(); TempData["msg"] = "Investigation saved."; return RedirectToAction(nameof(Incidents), new { id });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SignOff(int id) {
        if (!Mgr) return Deny();
        var i = await DB.Incidents.FindAsync(id); if (i == null) return RedirectToAction(nameof(Incidents));
        if (string.IsNullOrWhiteSpace(i.Investigator) || string.IsNullOrWhiteSpace(i.RootCause)) { TempData["err"] = "Assign an investigator and record a root cause before signing off."; return RedirectToAction(nameof(Incidents), new { id }); }
        i.Status = 7; i.SignedOffBy = User.Identity?.Name ?? ""; i.SignedOffAt = DateTime.Now; await DB.SaveChangesAsync();
        TempData["msg"] = $"{i.Code} signed off and closed."; return RedirectToAction(nameof(Incidents), new { id });
    }

    // ---------- Contractor safety files ----------
    public async Task<IActionResult> Contractors() => View(await DB.Contractors.OrderBy(c => c.Name).ToListAsync());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Contractors([Bind("Name,Contact,Coid,Insurance,Plan,Induction")] Contractor c) {
        if (!Mgr) return Deny();
        DB.Contractors.Add(c); await DB.SaveChangesAsync(); TempData["msg"] = $"{c.Name} registered."; return RedirectToAction(nameof(Contractors));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ContractorDoc(int id, string doc, DateTime? expiry) {
        if (!Mgr) return Deny();
        var c = await DB.Contractors.FindAsync(id);
        if (c != null) { switch (doc) { case "Coid": c.Coid = expiry; break; case "Insurance": c.Insurance = expiry; break; case "Plan": c.Plan = expiry; break; case "Induction": c.Induction = expiry; break; } await DB.SaveChangesAsync(); TempData["msg"] = "Document date updated."; }
        return RedirectToAction(nameof(Contractors));
    }

    // ---------- Policy acknowledgement (read and understood) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AckDoc(int id) {
        var uid = Data.Uid(User);
        if (!await DB.Acks.AnyAsync(a => a.DocId == id && a.UserId == uid)) { DB.Acks.Add(new DocAck { DocId = id, UserId = uid, At = DateTime.Now }); await DB.SaveChangesAsync(); }
        TempData["msg"] = "Thank you. Your acknowledgement was recorded."; return RedirectToAction(nameof(Documents));
    }
}
