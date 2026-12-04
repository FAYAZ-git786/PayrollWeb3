# PayrollPro - Employee Payroll System (ASP.NET Core 8 + PostgreSQL)

## Features
- Dashboard with charts (employee types, department pay, payroll trend), dark mode, live search/sort/filter
- Employees (Full-Time / Part-Time / Contract) with live salary preview, loan/advance deduction
- Attendance (present / absent / leave) with monthly summary; absences reduce full-time pay in payroll runs
- Monthly payroll run (preview -> confirm), payroll history, Excel-compatible CSV export, print / save payslip as PDF
- Roles: Admin, HR, Employee (own payslip only), audit log

## Run locally
    dotnet run
Open http://localhost:5000 (the port is shown in the terminal).
On first start, an initial Admin account is created from `ADMIN_USERNAME` / `ADMIN_PASSWORD` (defaults locally to `admin` / `admin123` if not set).
Data is stored in `payroll.db` (SQLite).

## Deploy on Render
1. Push this folder to a GitHub repository.
2. Render dashboard > New > Blueprint > select the repository (uses `render.yaml`).
3. Enter `ADMIN_PASSWORD` when asked, then Apply.
Tables are created automatically on first start. The initial Admin account is created from
`ADMIN_USERNAME` / `ADMIN_PASSWORD`.
