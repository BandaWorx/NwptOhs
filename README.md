# NWPT OHS (ISO 45001) – ASP.NET Core 8 MVC prototype
Run: install the .NET 8 SDK, then `dotnet run` in this folder and open the URL it prints.
- No Azure/Entra needed. Local cookie sign-in; demo accounts (password `Ohs@2026`): tshireletsob@nwpg.gov.za (OHS officer), manager@demo.local (Unit manager), employee@demo.local (Employee).
- Sites: Garona Building, United Building, PIA and LandBank. Use the site selector in the header to filter every page; the dashboard has a cross-site overview.
- Modules: dashboard, hazards and risks, incidents, inspections (failed items auto-create actions), permits to work, actions, compliance and audits, training and OHS meetings, document library with read-and-understood acknowledgement, contractor safety files (permits are blocked until a contractor's documents are valid), risk assessments with legal reference, residual risk and approval (a high residual risk creates an action), incident investigation with root cause and digital sign-off, "needs attention" bell.
- Data: SQLite file `ohs.db` is created and seeded on first run. An older prototype `ohs.db` is rebuilt automatically (its test data is lost). Uploads go to `App_Data/`.
- Roles: OHS officer and Unit manager manage everything (approve permits, move incidents, upload documents); Employees report incidents, request permits and do inspections.
