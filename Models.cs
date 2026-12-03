using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace NwptOhs;

public class User { public int Id { get; set; } public string Email { get; set; } = ""; public string Name { get; set; } = ""; public string Unit { get; set; } = "IT unit"; public string Role { get; set; } = "Employee"; public string Hash { get; set; } = ""; }
public class Hazard { public int Id { get; set; } public string Code { get; set; } = ""; public string Name { get; set; } = ""; public string Loc { get; set; } = ""; public int L { get; set; } = 1; public int S { get; set; } = 1;
    public string Control { get; set; } = ""; public string Owner { get; set; } = ""; public string Review { get; set; } = "Annual"; public string Unit { get; set; } = "IT unit"; public string Site { get; set; } = "Garona Building"; public string Status { get; set; } = "Open";
    public int ResL { get; set; } public int ResS { get; set; } public string Legal { get; set; } = ""; public string Approval { get; set; } = "Draft";
    public string Level => Data.Level(L, S); public string Residual => ResL == 0 ? "–" : Data.Level(ResL, ResS); }
public class Incident { public int Id { get; set; } public string Code { get; set; } = ""; public string Type { get; set; } = ""; public DateTime When { get; set; } public string Location { get; set; } = ""; public string Unit { get; set; } = ""; public string Site { get; set; } = "Garona Building";
    public string What { get; set; } = ""; public string People { get; set; } = ""; public string Immediate { get; set; } = ""; public bool Statutory { get; set; } public bool Anonymous { get; set; }
    public string Investigator { get; set; } = ""; public string RootCause { get; set; } = ""; public string HazardCode { get; set; } = ""; public string SignedOffBy { get; set; } = ""; public DateTime? SignedOffAt { get; set; }
    public int? ReporterId { get; set; } public string Reporter { get; set; } = ""; public int Status { get; set; } = 1; public string Files { get; set; } = ""; public DateTime Created { get; set; } }
public class ActionItem { public int Id { get; set; } public string Code { get; set; } = ""; public string Title { get; set; } = ""; public string Owner { get; set; } = ""; public string Site { get; set; } = "Garona Building"; public string Source { get; set; } = "Manual"; public string Priority { get; set; } = "Medium";
    public string Status { get; set; } = "Open"; public DateTime Due { get; set; } public int Progress { get; set; } }
public class Requirement { public int Id { get; set; } public string Name { get; set; } = ""; public string AppliesTo { get; set; } = ""; public string Status { get; set; } = "Compliant"; public string Review { get; set; } = "Annual"; }
public class Audit { public int Id { get; set; } public string Code { get; set; } = ""; public string Title { get; set; } = ""; public string Site { get; set; } = "Garona Building"; public DateTime Date { get; set; } public int Findings { get; set; } }
public class TrainingRecord { public int Id { get; set; } public string Role { get; set; } = ""; public string Course { get; set; } = ""; public string Status { get; set; } = "Valid"; }

public class IncidentForm { public string Type { get; set; } = "Near miss"; public DateTime? When { get; set; } public string? Location { get; set; } public string? Site { get; set; } public string? What { get; set; }
    public string? People { get; set; } public string? Immediate { get; set; } public bool Statutory { get; set; } public bool Anonymous { get; set; } }
public class Dash { public bool All; public int Open, Investigating, Overdue, OverdueHigh, TrainPct, Findings, AuditsSoon;
    public int[] Near = new int[12], Inc = new int[12]; public string[] Months = new string[12]; public Dictionary<string, int> Heat = new(); public List<string[]> Recent = new(); public List<string[]> Sites = new(); }

public class Db(DbContextOptions<Db> o) : DbContext(o) {
    public DbSet<User> Users => Set<User>(); public DbSet<Hazard> Hazards => Set<Hazard>(); public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<ActionItem> Actions => Set<ActionItem>(); public DbSet<Requirement> Requirements => Set<Requirement>(); public DbSet<Audit> Audits => Set<Audit>();
    public DbSet<TrainingRecord> Training => Set<TrainingRecord>(); public DbSet<Inspection> Inspections => Set<Inspection>(); public DbSet<Permit> Permits => Set<Permit>(); public DbSet<Meeting> Meetings => Set<Meeting>(); public DbSet<Doc> Docs => Set<Doc>(); public DbSet<Contractor> Contractors => Set<Contractor>(); public DbSet<DocAck> Acks => Set<DocAck>();
}

public static class Seed {
    public static void Run(Db db) {
        db.Database.EnsureCreated();
        try { db.Contractors.Any(); db.Acks.Any(); } catch { db.Database.EnsureDeleted(); db.Database.EnsureCreated(); }  // old prototype database: rebuild with the new tables
        foreach (var tb in new[] { "Hazards", "Incidents", "Actions", "Audits", "Inspections", "Permits", "Meetings", "Docs" })   // site renamed in an earlier version
            db.Database.ExecuteSqlRaw($"UPDATE {tb} SET Site = 'PIA' WHERE Site = 'PSCM Industrial Site (PIA)'");
        if (db.Users.Any()) return;
        var ph = new PasswordHasher<User>();
        User U(string e, string n, string r) { var u = new User { Email = e, Name = n, Role = r }; u.Hash = ph.HashPassword(u, "Ohs@2026"); return u; }
        db.Users.AddRange(U("tshireletsob@nwpg.gov.za", "Tshireletso B", "OHSOfficer"), U("manager@demo.local", "Unit Manager", "UnitManager"), U("employee@demo.local", "Employee", "Employee"));
        Hazard H(string c, string n, string loc, int l, int s, string ctl, string o, string r, string st) => new() { Code = c, Name = n, Loc = loc, L = l, S = s, Control = ctl, Owner = o, Review = r, Status = st };
        db.Hazards.AddRange(H("HZ-001", "Slips, trips and falls on stairwells", "Head office", 4, 4, "Engineering: anti-slip treads", "Facilities", "Quarterly", "Open"),
            H("HZ-002", "Poor workstation ergonomics", "Open-plan offices", 3, 3, "Administrative: assessments", "OHS Officer", "Annual", "Controlled"),
            H("HZ-003", "Blocked fire exits", "Corridors", 3, 5, "Eliminate: keep routes clear", "Facilities", "Monthly", "Open"),
            H("HZ-004", "Contractor activity on site", "Building works", 2, 4, "Administrative: permit to work", "Supply Chain", "Per project", "Controlled"),
            H("HZ-005", "Electrical overload at workstations", "Server room", 2, 5, "Engineering: circuit protection", "ICT", "Annual", "Open"),
            H("HZ-006", "Manual handling of records", "Registry", 3, 2, "Substitute: trolleys", "Records", "Annual", "Controlled"));
        var t = DateTime.Today;
        ActionItem A(string c, string p, string title, string o, string st, int due, int pg) => new() { Code = c, Priority = p, Title = title, Owner = o, Status = st, Due = t.AddDays(due), Progress = pg };
        db.Actions.AddRange(A("ACT-021", "High", "Install anti-slip treads on stairwell B", "Facilities", "Open", 3, 0), A("ACT-022", "Medium", "Update evacuation plan for the third floor", "OHS Officer", "Open", 9, 0),
            A("ACT-023", "High", "Replace damaged extension leads in the server room", "ICT", "Open", -2, 0), A("ACT-018", "Medium", "Fire marshal refresher training", "HR", "InProgress", 6, 60),
            A("ACT-019", "Low", "Review contractor induction checklist", "Supply Chain", "InProgress", 14, 30), A("ACT-012", "Closed", "Ergonomic assessments completed", "OHS Officer", "Closed", -10, 100),
            A("ACT-009", "Closed", "Fire extinguishers serviced", "Facilities", "Closed", -20, 100));
        Requirement R(string n, string a, string s, string r) => new() { Name = n, AppliesTo = a, Status = s, Review = r };
        db.Requirements.AddRange(R("Occupational Health and Safety Act 85 of 1993", "Whole department", "Compliant", "Annual"), R("Compensation for Occupational Injuries and Diseases Act 130 of 1993", "HR", "Review due", "Quarterly"),
            R("General Safety Regulations", "All offices", "Compliant", "Annual"), R("Facilities Regulations", "Buildings", "Compliant", "Annual"), R("Ergonomics Regulations", "Workstations", "Review due", "Annual"));
        db.Audits.AddRange(new Audit { Code = "AUD-007", Title = "Fire safety and emergency preparedness", Date = new DateTime(2026, 12, 15), Findings = 3 },
            new Audit { Code = "AUD-008", Title = "Contractor management", Date = new DateTime(2027, 2, 15), Findings = 2 }, new Audit { Code = "AUD-009", Title = "Training and competence", Date = new DateTime(2027, 4, 15), Findings = 1 });
        foreach (var r in new[] { "Facilities Officer|Valid|Valid|Valid|Due soon", "Registry Clerk|Valid|Due soon|Not required|Valid", "ICT Technician|Valid|Expired|Due soon|Valid",
                                  "Supply Chain Officer|Expired|Valid|Not required|Valid", "Receptionist|Valid|Valid|Expired|Valid", "Admin Assistant|Valid|Due soon|Not required|Due soon" }) {
            var p = r.Split('|'); for (int i = 0; i < 4; i++) db.Training.Add(new TrainingRecord { Role = p[0], Course = Data.Courses[i], Status = p[i + 1] }); }
        // 12 months of history so the dashboard chart has data; the three newest reports are still open.
        int[] near = { 7, 6, 8, 5, 7, 6, 5, 6, 4, 5, 4, 3 }, inj = { 4, 3, 5, 2, 4, 3, 2, 3, 2, 1, 2, 1 };
        var now = DateTime.Now; var first = new DateTime(now.Year, now.Month, 1); var locs = new[] { "Head office", "Server room", "Registry", "Corridors" }; int c = 0;
        for (int m = 0; m < 12; m++) for (int k = 0; k < near[m] + inj[m]; k++) {
            c++; bool live = m == 11 && k < 3; var when = m == 11 ? now.AddHours(-2 - k * 7) : first.AddMonths(m - 11).AddDays(k * 2 % 27 + 1).AddHours(9);
            db.Incidents.Add(new Incident { Code = $"INC-{c:000}", Type = k < near[m] ? "Near miss" : "Injury", When = when, Created = when, Location = live && k == 0 ? "Stairwell B" : locs[k % 4], Unit = "IT unit", Site = live && k == 0 ? Data.Sites[0] : Data.Sites[(m + k) % 4],
                What = live && k == 0 ? "Near miss at stairwell B" : "Sample report", Reporter = "Sample", Investigator = live && k == 0 ? "Tshireletso B" : "", RootCause = live ? "" : "Sample root cause", SignedOffBy = live ? "" : "Tshireletso B", Status = live ? new[] { 3, 2, 1 }[k] : 7 }); }
        string sG = Data.Sites[0], sU = Data.Sites[1], sP = Data.Sites[2], sL = Data.Sites[3];
        Hazard X(string c, string n, string loc, int l, int s, string ctl, string o) => new() { Code = c, Name = n, Loc = loc, L = l, S = s, Control = ctl, Owner = o, Review = "Quarterly" };
        db.Hazards.AddRange(X("HZ-007", "Forklift and pedestrian interaction", "Warehouse floor", 3, 4, "Engineering: marked walkways", "Supply Chain"),
            X("HZ-008", "Unstable stacking in the storeroom", "Storeroom", 3, 3, "Administrative: stacking limits", "Supply Chain"), X("HZ-009", "Evacuating visitors from reception", "Reception", 2, 4, "Administrative: visitor sign-in and marshals", "Facilities"));
        db.Hazards.AddRange(X("HZ-010", "Lift breakdown with people inside", "Passenger lifts", 2, 4, "Engineering: emergency phone and rescue procedure", "Facilities"),
            X("HZ-011", "Vehicles and pedestrians in basement parking", "Basement parking", 3, 3, "Engineering: marked walkways and speed humps", "Facilities"));
        var hs = new Dictionary<string, string> { ["HZ-002"] = sL, ["HZ-004"] = sP, ["HZ-006"] = sL, ["HZ-007"] = sP, ["HZ-008"] = sP, ["HZ-009"] = sL, ["HZ-010"] = sU, ["HZ-011"] = sU };
        foreach (var h in db.Hazards.Local) {
            h.Site = hs.GetValueOrDefault(h.Code, sG); h.Approval = h.Code == "HZ-011" ? "Draft" : "Approved"; h.ResL = Math.Max(1, h.L - 1); h.ResS = h.S; h.Legal = "Occupational Health and Safety Act 85 of 1993";
        }
        var xs = new Dictionary<string, string> { ["ACT-018"] = sL, ["ACT-019"] = sP };
        foreach (var a in db.Actions.Local) a.Site = xs.GetValueOrDefault(a.Code, sG);
        var us = new Dictionary<string, string> { ["AUD-008"] = sP, ["AUD-009"] = sL };
        foreach (var a in db.Audits.Local) a.Site = us.GetValueOrDefault(a.Code, sG);
        db.Actions.Add(new ActionItem { Code = "ACT-024", Title = "Service the lift emergency phone and display the rescue procedure", Owner = "Facilities", Priority = "Medium", Status = "Open", Due = t.AddDays(11), Site = sU });
        db.Inspections.AddRange(new Inspection { Code = "INS-004", Site = sU, Template = "Office & fire safety", Inspector = "Unit Manager", Date = t.AddDays(-8), Score = 80, Failed = 2 }, new Inspection { Code = "INS-001", Site = sG, Template = "Office & fire safety", Inspector = "Tshireletso B", Date = t.AddDays(-12), Score = 90, Failed = 1 },
            new Inspection { Code = "INS-002", Site = sP, Template = "Storeroom & warehouse", Inspector = "Unit Manager", Date = t.AddDays(-35), Score = 75, Failed = 2 },
            new Inspection { Code = "INS-003", Site = sL, Template = "Office & fire safety", Inspector = "Tshireletso B", Date = t.AddDays(-5), Score = 100, Failed = 0 });
        var td = DateTime.Today;
        db.Contractors.AddRange(new Contractor { Name = "Rooftech (Pty) Ltd", Contact = "Sample contact", Coid = td.AddDays(200), Insurance = td.AddDays(120), Plan = td.AddDays(90), Induction = td.AddDays(300) },
            new Contractor { Name = "Voltline Electrical", Contact = "Sample contact", Coid = td.AddDays(150), Insurance = td.AddDays(-12), Plan = td.AddDays(60), Induction = td.AddDays(20) });
        db.Permits.AddRange(new Permit { Code = "PTW-001", Site = sP, Contractor = "Rooftech (Pty) Ltd", Work = "Roof sheeting repairs on the warehouse", Controls = "Fall protection, hot-work ban, spotter", ValidFrom = t.AddDays(-2), ValidTo = t.AddDays(5), Status = "Approved", RequestedBy = "Unit Manager" },
            new Permit { Code = "PTW-002", Site = sG, Contractor = "Voltline Electrical", Work = "Distribution board upgrade, 2nd floor", Controls = "Isolate and lock out, after-hours work", ValidFrom = t.AddDays(3), ValidTo = t.AddDays(4), Status = "Requested", RequestedBy = "Employee" });
        db.Meetings.AddRange(new Meeting { Site = sG, Type = "OHS committee", Date = t.AddDays(-40), Topic = "Quarterly review: stairwell incidents and fire drill", Attendees = 7, Minutes = "Agreed anti-slip treads on stairwell B." },
            new Meeting { Site = sP, Type = "Toolbox talk", Date = t.AddDays(-9), Topic = "Safe stacking and forklift routes", Attendees = 12, Minutes = "" });
        db.SaveChanges();
    }
}

public class Inspection { public int Id { get; set; } public string Code { get; set; } = ""; public string Site { get; set; } = ""; public string Template { get; set; } = ""; public string Inspector { get; set; } = ""; public DateTime Date { get; set; } public int Score { get; set; } public int Failed { get; set; } public string Notes { get; set; } = ""; }
public class Permit { public int Id { get; set; } public string Code { get; set; } = ""; public string Site { get; set; } = ""; public string Contractor { get; set; } = ""; public string Work { get; set; } = ""; public string Controls { get; set; } = "";
    public DateTime ValidFrom { get; set; } public DateTime ValidTo { get; set; } public string Status { get; set; } = "Requested"; public string RequestedBy { get; set; } = ""; }
public class Meeting { public int Id { get; set; } public string Site { get; set; } = ""; public string Type { get; set; } = "OHS committee"; public DateTime Date { get; set; } public string Topic { get; set; } = ""; public int Attendees { get; set; } public string? Minutes { get; set; } }
public class Doc { public int Id { get; set; } public string Title { get; set; } = ""; public string Category { get; set; } = ""; public string Site { get; set; } = "All sites"; public string Version { get; set; } = "1.0"; public string FileName { get; set; } = ""; public string Stored { get; set; } = ""; public string By { get; set; } = ""; public DateTime Uploaded { get; set; } }

public class Contractor { public int Id { get; set; } public string Name { get; set; } = ""; public string Contact { get; set; } = ""; public DateTime? Coid { get; set; } public DateTime? Insurance { get; set; } public DateTime? Plan { get; set; } public DateTime? Induction { get; set; }
    public bool Ok => new[] { Coid, Insurance, Plan, Induction }.All(d => Data.DocState(d) is "Valid" or "Due soon"); }
public class DocAck { public int Id { get; set; } public int DocId { get; set; } public int UserId { get; set; } public DateTime At { get; set; } }
