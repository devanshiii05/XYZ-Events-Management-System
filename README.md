# XYZ Events — Event Management System

Capstone project built with ASP.NET Core 10 Web API, EF Core SQLite, JWT authentication and React + Vite.

## Roles
- **SuperAdmin**: global dashboard, user/role management, all events, all bookings and reports.
- **Organiser**: separate dashboard; can create and manage only events assigned to their account, see those bookings and view scoped reports.
- **Participant**: browse published upcoming events, book seats, cancel bookings and view booking history.

Public registration always creates a Participant. Only a SuperAdmin can create Organiser accounts or change Participant/Organiser roles.

## Features
- Secure password hashing with PBKDF2 and JWT role claims.
- Event create/edit/publish/unpublish/cancel/delete.
- Capacity checks, waitlist fallback, duplicate active-booking prevention and waitlist promotion after confirmed booking cancellation.
- Role-scoped booking management and event reports.
- Dashboard statistics, attendance table and CSV report export.
- Swagger, health endpoint and xUnit project.

## Run locally
See `START_HERE.txt` for exact Windows PowerShell commands. Prerequisites: .NET 10 SDK and Node.js 20+.

Development SuperAdmin: `admin@xyzevents.local` / `ChangeThisAdmin!2026`. Development only; change before sharing/deployment.

## Production checklist
Replace development secrets, use HTTPS and a production database, configure CORS, add email verification/password reset, audit logging, pagination, robust integration/concurrency tests, monitoring and deployment configuration. Never commit real secrets.
