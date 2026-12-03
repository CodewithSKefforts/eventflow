# EventFlow — Assessment Demo Walkthrough (5–10 Minutes)

This script aligns with the capstone deliverables and acceptance test cases (`TC-01` through `TC-14`).

## 1. Repository & CI/CD Overview (1–2 min)

- Show personal GitHub repository (`main`, `develop`, feature branches/PRs, `.gitignore`, `README.md`, `docs/`).
- Show `.github/workflows/ci.yml` and `.github/workflows/deploy.yml` green runs (NuGet restore, Release build, unit tests, React production build, Azure deploy).

## 2. Live Application & Health Check (1 min)

- Open `/health` endpoint -> verify HTTP `200 OK`.
- Open the EventFlow web application -> highlight clean, static, accessible UI built for **XYZ Events Pvt Ltd**.

## 3. Participant Flow (2 min)

1. Register a new Participant account (`TC-01`) -> receives JWT and `Participant` role.
2. Browse `Published` events (`TC-04`) -> confirm `Draft` events are hidden.
3. Open an event and book a seat (`TC-05`) -> `SeatsBooked` increments, `BookingConfirmation` notification appears.
4. Attempt to book the same event again (`TC-06`) -> rejected as duplicate active booking.
5. Book a full event -> placed on waitlist (`TC-07`).
6. View `My Bookings`, cancel active booking (`TC-08`) -> `CancelledAt` saved, seat released, waitlisted participant auto-promoted and notified.

## 4. Organiser Flow (2 min)

1. Log in as an Event Organiser.
2. Create a new Draft event (`TC-03`), edit it, publish it.
3. View `Event Participants` and update attendance status (`Pending` -> `Attended`).
4. View `Dashboard` and `Attendance Report` filtered to own events only (`TC-12`).
5. Attempt to delete an event with active bookings -> blocked (`TC-11`); cancel the event instead -> affected participants receive `EventCancellation` notifications.

## 5. Super Admin Flow (1–2 min)

1. Log in as Super Admin.
2. Open `Admin Users` -> view all users and promote/change a user's role.
3. Open `Dashboard` -> verify organisation-wide totals and per-event attendance reports.
4. Open `Profile / Password Reset` -> demonstrate controlled Identity reset token flow.
