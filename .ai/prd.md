# Product Requirements Document (PRD) - SlotBook

## 1. Product Overview

SlotBook is a lightweight, self-service appointment booking system designed to eliminate the friction of manual appointment scheduling through phone calls and emails. The system provides a simple, intuitive interface where users can authenticate via Google OAuth, view available time slots in a weekly calendar format, and independently manage their reservations.

The MVP is built with simplicity as the core principle, targeting scenarios with up to 10 concurrent users who need to book appointments within a 12-week window. The system operates in a single timezone (UTC) and enforces a one-booking-per-day rule to ensure fair access to available slots.

Key characteristics:
- Authentication: Google OAuth only
- Booking window: 12 weeks into the future
- User capacity: Up to 10 concurrent users
- Timezone: Single timezone (UTC) for all operations
- Configuration: File-based with application restart for changes
- Conflict resolution: Optimistic locking with clear error messaging

## 2. User Problem

Users currently face significant friction when trying to book appointments:

- They must contact administrators via phone or email to check availability
- No real-time visibility into available time slots
- Manual back-and-forth communication to find mutually available times
- Inability to independently manage (cancel/reschedule) their own bookings
- No transparency on whether slots are available or already taken

This leads to:
- Wasted time for both users and administrators
- Booking errors and double-booking scenarios
- Poor user experience and reduced appointment uptake
- Administrative overhead in managing simple booking requests

SlotBook solves these problems by providing a self-service platform where users can instantly view availability, book appointments with a single click, and manage their reservations independently without administrative intervention.

## 3. Functional Requirements

### 3.1 Authentication and Access

- FR-001: System shall provide authentication via Google OAuth
- FR-002: System shall not provide alternative authentication methods in MVP
- FR-003: System shall assume Google OAuth is always available (no fallback mechanism)
- FR-004: Users must have a Google account to access the system
- FR-005: System shall automatically redirect authenticated users to the weekly calendar view

### 3.2 Calendar Display

- FR-006: System shall display a weekly calendar view as the primary interface
- FR-007: System shall use color coding for slot status:
  - Green: User's own reservations
  - White: Available slots
  - Gray: Slots taken by other users
- FR-008: System shall allow navigation between past and future weeks
- FR-009: System shall display slots within working hours and working days as defined in configuration
- FR-010: System shall show bookings up to 12 weeks into the future
- FR-011: System shall mark current day and past days as read-only
- FR-012: Calendar time display format (12-hour or 24-hour) shall be configurable in appsettings file

### 3.3 Booking Management

- FR-013: System shall allow users to book available slots with a single click
- FR-014: System shall immediately confirm bookings without intermediate steps
- FR-015: System shall enforce a maximum of 1 booking per day per user
- FR-016: System shall only allow bookings for future days (starting from tomorrow)
- FR-017: System shall prevent bookings beyond the 12-week window
- FR-018: System shall use idempotency keys to prevent duplicate bookings
- FR-019: System shall prevent double-booking of the same slot
- FR-020: System shall handle concurrent booking attempts with optimistic locking
- FR-021: System shall validate slot bookings are within configured working hours
- FR-022: System shall validate slot bookings are on configured working days

### 3.4 Cancellation

- FR-023: System shall allow users to cancel their own reservations with a single click
- FR-024: System shall immediately free up canceled slots for other users
- FR-025: System shall not impose time-based cancellation restrictions in MVP
- FR-026: System shall not allow cancellation of past bookings

### 3.5 Configuration

- FR-027: System shall read slot length from configuration file
- FR-028: System shall read working hours from configuration file
- FR-029: System shall read working days from configuration file
- FR-030: System shall validate configuration on startup
- FR-031: System shall require application restart for configuration changes to take effect
- FR-032: System shall display error messages for invalid configuration

### 3.6 UI Feedback and Error Handling

- FR-033: System shall provide immediate visual feedback on all user actions (disabled buttons, loading indicators)
- FR-034: System shall display clear error messages when booking conflicts occur
- FR-035: System shall refresh calendar view after conflict errors to show current slot status
- FR-036: System shall handle race conditions gracefully with user-friendly error messages

### 3.7 Data and Compliance

- FR-037: System shall store booking data indefinitely (no automatic cleanup in MVP)
- FR-038: System shall not provide user account deletion functionality in MVP
- FR-039: Future versions (out of scope of MVP) shall support marking users as "Deactivated" for GDPR compliance

### 3.8 Technical Constraints

- FR-040: System shall support up to 10 concurrent users
- FR-041: System shall use a simple database without queueing mechanisms
- FR-042: System shall operate in UTC timezone for all users and operations
- FR-043: System shall be compatible with modern browsers
- FR-044: System shall be desktop-first with responsive design as a nice-to-have
- FR-045: System shall not provide admin access via UI in MVP
- FR-046: System shall not include error logging and monitoring mechanisms in MVP

## 4. Product Boundaries

### 4.1 In Scope for MVP

- Google OAuth authentication
- Weekly calendar view with color-coded slots
- One-click booking for available slots
- One-click cancellation of own bookings
- Week-by-week navigation (past and future)
- Configuration of slot length, working hours, and working days
- Prevention of double-booking
- Handling of concurrent booking conflicts
- Enforcement of 1 booking per day per user rule
- 12-week booking window
- Read-only view of current and past days

### 4.2 Out of Scope for MVP

- Admin panel and user management UI
- User roles and permissions
- Blocking slots for vacation, holidays, or breaks
- Email notifications and reminders
- Time-based cancellation restrictions
- Group appointments (multiple people per slot)
- Different types of appointments or services
- History export, statistics, and reports
- Integration with external calendars (Google Calendar, Outlook)
- User account deletion or deactivation
- Automatic data retention and cleanup policies
- Error logging and monitoring systems
- Backup and recovery mechanisms
- Multiple timezone support
- Alternative authentication methods
- Mobile-specific optimizations (though responsive design is desirable)

## 5. User Stories

### Authentication

US-001
Title: First-time user Google login
Description: As a new user, I want to log in with my Google account so that I can access the booking system without creating a new account
Acceptance Criteria:
- Given I am on the application landing page
- When I click "Login with Google" button
- Then I am redirected to Google OAuth consent screen
- And after approving, I am redirected back to the weekly calendar view
- And I can see the current week's available slots

US-002
Title: Returning user automatic authentication
Description: As a returning user, I want to be automatically logged in if my session is still valid so that I don't have to re-authenticate every time
Acceptance Criteria:
- Given I have previously logged in with Google
- And my session is still valid
- When I navigate to the application URL
- Then I am automatically directed to the weekly calendar view
- And I can see my existing bookings highlighted in green

US-003
Title: Session expiration handling
Description: As a user whose session has expired, I want to be prompted to log in again so that I can continue using the system securely
Acceptance Criteria:
- Given my session has expired
- When I try to interact with the calendar (booking or canceling)
- Then I am redirected to the login page
- And I see a message indicating my session has expired
- And I can log in again with Google

### Calendar Navigation and Display

US-004
Title: View current week calendar
Description: As a user, I want to see the current week's calendar immediately after login so that I can quickly assess availability
Acceptance Criteria:
- Given I am logged in
- When I land on the calendar view
- Then I see the current week displayed
- And all slots within working hours are visible
- And slots are color-coded: green (my bookings), white (available), gray (taken by others)
- And current day and past days are displayed as read-only

US-005
Title: Navigate to future weeks
Description: As a user, I want to navigate forward through future weeks so that I can find and book appointments well in advance
Acceptance Criteria:
- Given I am viewing the calendar
- When I click the "Next Week" button
- Then I see the following week's calendar
- And I can continue navigating up to 12 weeks into the future
- And the navigation stops at the 12-week limit with a clear indication

US-006
Title: Navigate to past weeks
Description: As a user, I want to navigate backward to view past weeks so that I can review my booking history
Acceptance Criteria:
- Given I am viewing any week
- When I click the "Previous Week" button
- Then I see the previous week's calendar
- And all slots in past weeks are read-only
- And I can see which slots I had booked in the past

US-007
Title: Visual slot status differentiation
Description: As a user, I want to clearly see which slots are mine, which are available, and which are taken so that I can quickly identify booking opportunities
Acceptance Criteria:
- Given I am viewing the calendar
- Then my own bookings are displayed in green
- And available slots are displayed in white
- And slots booked by others are displayed in gray
- And the color distinction is clear and accessible

### Booking Slots

US-008
Title: Book an available slot
Description: As a user, I want to book an available slot with a single click so that I can quickly secure my appointment
Acceptance Criteria:
- Given I am viewing the calendar
- And I see a white (available) slot
- And I do not already have a booking on that day
- When I click on the slot
- Then the slot immediately turns green
- And a confirmation message appears
- And the booking is saved in the system
- And other users now see this slot as gray (taken)

US-009
Title: Prevent booking multiple slots per day
Description: As a user who already has a booking on a specific day, I want the system to prevent me from booking another slot on the same day so that I follow the one-booking-per-day rule
Acceptance Criteria:
- Given I have already booked a slot on a specific day
- When I attempt to click another available slot on the same day
- Then the available slots on that day are visually disabled or not clickable
- And if I somehow trigger a booking request, I receive an error message: "You already have a booking on this day"
- And my existing booking remains unchanged

US-010
Title: Book slots only in the future
Description: As a user, I want to be prevented from booking slots on current or past days so that all bookings are for future appointments
Acceptance Criteria:
- Given I am viewing the calendar
- When I see slots on the current day or past days
- Then those slots are displayed as read-only (not clickable)
- And there is a visual indication that these slots cannot be booked
- And only slots starting from tomorrow are interactive

US-011
Title: Book within 12-week window
Description: As a user, I want to book slots within the next 12 weeks so that I can plan appointments within a reasonable timeframe
Acceptance Criteria:
- Given I am viewing the calendar
- When I navigate to weeks beyond 12 weeks from today
- Then I cannot navigate further
- Or slots beyond 12 weeks are not displayed
- And there is a clear indication of the booking window limit

US-012
Title: Immediate booking confirmation
Description: As a user, I want to receive immediate visual feedback when my booking is confirmed so that I know my action was successful
Acceptance Criteria:
- Given I click on an available slot
- When the booking is successfully processed
- Then the slot immediately turns green
- And a confirmation message appears (e.g., "Booking confirmed!")
- And the button/slot enters a disabled state to prevent double-clicking
- And the confirmation persists until I navigate away or perform another action

US-013
Title: Prevent duplicate bookings from double-clicking
Description: As a user who accidentally double-clicks a slot, I want the system to process only one booking so that I don't create duplicate entries
Acceptance Criteria:
- Given I click on an available slot
- When I accidentally double-click or the network is slow
- Then only one booking request is processed due to idempotency keys
- And I see only one confirmation message
- And the database contains only one booking record

### Handling Booking Conflicts

US-014
Title: Handle concurrent booking attempts
Description: As a user attempting to book a slot that another user books simultaneously, I want to receive a clear error message so that I understand the conflict and can choose another slot
Acceptance Criteria:
- Given I am viewing an available (white) slot
- And another user is also viewing the same slot
- When both of us click the slot at nearly the same time
- Then only one of us successfully books the slot
- And the other user receives an error message: "This slot was just booked by another user"
- And the calendar automatically refreshes showing the slot as gray (taken)
- And I can immediately select a different slot

US-015
Title: Optimistic UI with rollback on error
Description: As a user, I want to see immediate visual feedback when I click a slot, with rollback if the booking fails, so that the interface feels responsive
Acceptance Criteria:
- Given I click on an available slot
- Then the slot immediately appears as loading or temporarily booked
- When the server confirms the booking
- Then the slot turns green with confirmation message
- When the server returns an error (e.g., slot taken)
- Then the slot reverts to gray (taken by another user)
- And I see the appropriate error message
- And the calendar refreshes to show accurate current state

### Canceling Bookings

US-016
Title: Cancel own booking
Description: As a user, I want to cancel my own booking with a single click so that I can free up the slot if my plans change
Acceptance Criteria:
- Given I have a booking displayed in green
- When I click on my green slot
- Then I see a cancellation confirmation prompt (e.g., "Cancel this booking?")
- And when I confirm
- Then the slot immediately turns white (available)
- And a confirmation message appears: "Booking canceled"
- And the slot becomes available to other users

US-017
Title: Cannot cancel past bookings
Description: As a user, I want to be prevented from canceling bookings in the past so that the booking history remains accurate
Acceptance Criteria:
- Given I have a booking on a past date
- When I view that booking in the calendar
- Then the slot is displayed as read-only (not clickable for cancellation)
- And there is a visual indication that past bookings cannot be canceled

US-018
Title: Immediate slot availability after cancellation
Description: As a user who cancels a booking, I want the slot to become immediately available to others so that it can be rebooked without delay
Acceptance Criteria:
- Given I cancel my booking
- When the cancellation is processed
- Then the slot immediately turns white in my view
- And other users viewing the same calendar see the slot turn from gray to white
- And the slot can be immediately booked by any user

### Configuration and Validation

US-019
Title: Display slots according to configured working hours
Description: As a system administrator, I want slots to be generated only during configured working hours so that bookings align with business operations
Acceptance Criteria:
- Given working hours are configured as 9:00 AM to 5:00 PM in the configuration file
- When users view the calendar
- Then only slots between 9:00 AM and 5:00 PM are displayed
- And slots outside these hours are not visible or bookable

US-020
Title: Display slots only on configured working days
Description: As a system administrator, I want slots to be generated only on configured working days so that users cannot book on non-working days
Acceptance Criteria:
- Given working days are configured as Monday through Friday
- When users view the calendar
- Then only Monday through Friday display bookable slots
- And Saturday and Sunday show no slots or are marked as non-working days

US-021
Title: Generate slots based on configured slot length
Description: As a system administrator, I want slot length to be configurable so that appointment duration matches business needs
Acceptance Criteria:
- Given slot length is configured as 30 minutes in the configuration file
- When the calendar is displayed
- Then each time slot spans exactly 30 minutes
- And slots are evenly distributed throughout working hours

US-022
Title: Validate configuration on startup
Description: As a system administrator, I want the application to validate configuration on startup so that invalid settings are caught early
Acceptance Criteria:
- Given the configuration file contains invalid data (e.g., negative slot length, invalid time format)
- When the application starts
- Then startup fails with a clear error message indicating the configuration problem
- And the application does not run until configuration is corrected

US-023
Title: Apply configuration changes after restart
Description: As a system administrator, I want configuration changes to take effect after restarting the application so that I can update settings when needed
Acceptance Criteria:
- Given I have modified the configuration file (e.g., changed working hours)
- When I restart the application
- Then the new configuration is loaded and validated
- And users see the updated working hours/slot lengths in the calendar

### Error Handling and Edge Cases

US-024
Title: Handle booking attempt outside working hours
Description: As a user attempting to book outside configured working hours, I want to be prevented by the system so that invalid bookings are not created
Acceptance Criteria:
- Given working hours are 9:00 AM to 5:00 PM
- When a user somehow attempts to book a slot at 8:00 AM (e.g., through API manipulation)
- Then the server rejects the booking with an error message
- And the slot is not created in the database

US-025
Title: Handle booking attempt on non-working days
Description: As a user attempting to book on non-working days, I want to be prevented by the system so that invalid bookings are not created
Acceptance Criteria:
- Given working days are Monday through Friday
- When a user somehow attempts to book a slot on Saturday
- Then the server rejects the booking with an error message
- And the slot is not created in the database

US-026
Title: Handle multi-tab booking attempts
Description: As a user with multiple browser tabs open, I want the one-booking-per-day rule enforced consistently so that I cannot accidentally create multiple bookings on the same day
Acceptance Criteria:
- Given I have the application open in two browser tabs
- And I attempt to book two different slots on the same day from different tabs
- Then the first booking succeeds
- And the second booking fails with error message: "You already have a booking on this day"
- And the second tab's UI updates to show the first successful booking

US-027
Title: Handle network failures during booking
Description: As a user experiencing network issues, I want to receive clear feedback if my booking fails so that I know to try again
Acceptance Criteria:
- Given I click on an available slot
- And the network request fails or times out
- Then I see an error message: "Booking failed due to network error. Please try again."
- And the slot reverts to its previous state (white/available)
- And I can attempt to book again

US-028
Title: Handle Google OAuth failures
Description: As a user experiencing Google OAuth issues, I want to receive clear feedback so that I understand the login problem
Acceptance Criteria:
- Given Google OAuth service is temporarily unavailable
- When I attempt to log in
- Then I see an error message: "Unable to log in with Google. Please try again later."
- And the application does not crash or show generic errors

### System Limits and Boundaries

US-029
Title: Support concurrent user interactions
Description: As one of multiple simultaneous users, I want the system to handle up to 10 concurrent users without performance degradation so that my experience is smooth
Acceptance Criteria:
- Given up to 10 users are using the system simultaneously
- When I perform any action (booking, canceling, navigating)
- Then the response time is acceptable (< 2 seconds)
- And I do not experience errors due to concurrent load

US-030
Title: Single timezone display
Description: As a user, I want all times displayed in UTC so that there is no confusion about appointment times
Acceptance Criteria:
- Given the system operates in UTC timezone
- When I view the calendar
- Then all times are displayed in UTC
- And there is a clear indication that times are in UTC (e.g., "All times in UTC")

## 6. Success Metrics

### Functional Success Metrics

- Authentication success rate: 100% of users with valid Google accounts can log in successfully
- Booking completion rate: 95%+ of booking attempts result in successful bookings (excluding legitimate conflicts)
- Zero overbooking: 0% double-booking incidents for the same slot
- Cancellation success rate: 100% of cancellation attempts on valid future bookings succeed
- Configuration validation: 100% of invalid configurations caught on startup before application runs
- One-booking-per-day enforcement: 100% compliance with the rule, 0% scenarios where users have multiple bookings on the same day
- Booking window compliance: 100% of bookings fall within the 12-week future window
- Working hours compliance: 100% of bookings fall within configured working hours
- Working days compliance: 100% of bookings occur on configured working days

### User Experience Metrics

- Time to first booking: < 10 seconds from landing page to confirmed booking for new users
- Time to complete booking: < 3 seconds from clicking slot to confirmation for returning users
- UI responsiveness: Immediate visual feedback (< 100ms) on all button clicks and interactions
- Conflict recovery time: < 5 seconds for users to select and book an alternative slot after receiving a conflict error
- Calendar navigation speed: < 1 second to load and display a different week
- Error clarity: 90%+ of users understand error messages without additional help

### Technical Performance Metrics

- Concurrent user support: System handles 10 simultaneous users without performance degradation or errors
- Response time: 95% of API requests complete in < 2 seconds under normal load
- Idempotency effectiveness: 0% duplicate bookings from double-clicks or network retries
- Optimistic locking effectiveness: 100% of concurrent booking conflicts resolved correctly
- Database consistency: 100% data integrity maintained across all operations
- Configuration update success: 100% of valid configuration changes take effect after restart

### Edge Case and Error Handling Metrics

- Race condition handling: 100% of simultaneous booking attempts resolved with clear winner and loser
- Multi-tab consistency: 100% enforcement of booking rules across multiple tabs from same user
- Network failure recovery: 95%+ of users successfully complete bookings after initial network failures
- Invalid configuration detection: 100% of configuration errors caught before application becomes available to users
