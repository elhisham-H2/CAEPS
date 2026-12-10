# CAEPS — Campus Asset & Equipment Reservation & Custody Portal

**Course:** PROG30000 Enterprise Software Systems  
**Developer:** Hisham (H²) El-Shiraida  
**Tech Stack:** ASP.NET Core MVC (.NET 10), Entity Framework Core (SQLite), Bootstrap 5, MSTest

## Overview
CAEPS manages the end-to-end lifecycle of shared campus lab and media equipment—handling catalog visibility, policy-enforced reservations, desk custody check-out/check-in, overdue fee escalation, and maintenance routing.

## Domain Entities
1. **Asset:** Equipment items with unique tags, categories, daily late fees, and lifecycle states (`Available`, `Reserved`, `CheckedOut`, `UnderMaintenance`).
2. **UserAccount:** Campus borrowers (`Student`, `Faculty`, `LabStaff`) with role-based active loan caps, account hold flags, and unpaid fee balances.
3. **Reservation:** Time-bounded booking requests validated against availability, buffers, and borrower eligibility.
4. **CustodyLog:** Physical chain-of-custody records tracking checkout timestamps, due dates, return timestamps, and condition notes.
5. **MaintenanceLog:** Calibration and repair tickets opened automatically upon damaged returns or manually by lab staff.

## Core Non-CRUD Business Rules (`CAEPSPolicyService`)
* **Dynamic Conflict & 24-Hour Turnaround Buffer:** Prevents double-booking and enforces a mandatory 24-hour buffer before and after existing reservations or active custody loans, while blocking items under maintenance.
* **Lending Policy & Privilege Enforcement:** Caps Students at 2 active items and Faculty/LabStaff at 5 active items, and blocks bookings for users with active account holds, unpaid late fees, or overdue items.
* **Automated Lifecycle & Overdue Escalation:** Scans unreturned custody logs past their due date, places an automatic account hold, and accrues daily late fees.