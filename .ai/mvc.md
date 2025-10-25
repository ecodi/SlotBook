# Application - SlotBook (MVP)

## Main Problem

Users need a simple way to book appointments without having to call or send emails, where they can see available time slots in one place and independently manage their reservations.

## Minimum Feature Set

- Login via Google account
- Browse a weekly calendar with available slots
- Book a free slot (maximum 1 per day, future days only)
- Cancel own reservation
- Visual distinction: own reservations (green), free slots (white), taken by others (gray)
- Navigation between weeks (future and past)
- Configuration of slot length, working hours, and working days in a configuration file

## What is NOT in MVP Scope

- Admin panel and user management
- Blocking slots (vacation, holidays, breaks)
- Email notifications and reminders
- Cancellation restrictions (e.g., only X hours before appointment)
- Group appointments (multiple people per slot)
- Different types of appointments or services
- History export, statistics, and reports
- Integrations with external calendars (Google Calendar, Outlook)

## Success Criteria

- User logs in via Google and immediately sees available slots
- User can book and cancel appointments without contacting the administrator
- System prevents double booking of the same slot
