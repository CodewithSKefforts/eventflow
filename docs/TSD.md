# Technical Specification Document (TSD) — EventFlow

| Item | Details |
| --- | --- |
| Project | Event Management System |
| Final Product Name | **EventFlow** |
| Client Organisation | **XYZ Events Pvt Ltd** |
| Ownership | Individual student project; repository, commits, workflows, and Azure resources owned by the student |
| Version / Date | 1.1 / 03 December 2026 |
| Status | Implemented Baseline |

## 1. Purpose & Problem Statement Alignment

XYZ Events Pvt Ltd manages conferences, internal training programmes, workshops, webinars, hackathons, and cultural events. Replacing manual Excel sheets, emails, and Teams messages, **EventFlow** eliminates:

- Duplicate registrations (enforced via service checks and filtered unique database indexes)
- Seat allocation & overbooking issues (transactional `SeatsBooked <= Capacity` validation)
- Lack of secure authentication and role separation (ASP.NET Identity + JWT Bearer tokens for `SuperAdmin`, `Organiser`, `Participant`)
- Difficulty tracking participants, attendance, and generating reports (dashboard summary & per-event attendance reports)

## 2. Finalized Design Decisions (Section 20 Resolution)

1. **Final Product & Organisation Name**: Product is **EventFlow**; client organisation is **XYZ Events Pvt Ltd**.
2. **Waitlist Policy**: Automatic FIFO promotion on cancellation — when an active booking is cancelled on a `Published` event, the earliest `Waiting` participant is automatically promoted to an `Active` booking and receives a `WaitlistPromoted` notification.
3. **Password Reset Flow**: Controlled ASP.NET Identity reset token workflow (`POST /api/auth/forgot-password` + `POST /api/auth/reset-password`) without external SMTP dependency; token exposure in API response is strictly gated by `Auth:ExposeResetTokenInResponse`.
4. **Attendance Tracking**: Manual status updates (`Pending`, `Attended`, `Absent`) by Event Organiser / Super Admin (`PUT /api/bookings/{id}/attendance`) and attendance reporting (`GET /api/reports/attendance`); QR check-in remains out of scope.
5. **Hosting & Persistence**: React production bundle (`web/dist`) served via ASP.NET Core `wwwroot/` on **Azure App Service (Free F1)** with SQLite stored on persistent App Service storage (`/home/data/eventflow.db` on Linux or `D:\home\data\eventflow.db` on Windows).
