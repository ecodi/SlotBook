# SlotBook MVP - PRD Planning Summary

## Decisions

1. **Target audience**: No specific target domain - keep the system as simple and generic as possible
2. **Cancellation policies**: No specific cancellation policies; current day and past days are read-only
3. **Concurrent users**: Maximum 10 concurrent users
4. **Database architecture**: Simple database without queueing mechanisms
5. **Timezone handling**: Single timezone (UTC) for all users and operations
6. **Race condition handling**: Display error message when slot has just been taken by another user
7. **Booking timeframe**: Only future days (starting from tomorrow)
8. **Booking window**: 12 weeks into the future
9. **Authentication fallback**: No fallback - assume Google OAuth is always available
10. **Booking flow**: One-step booking - user clicks on free slot and it's immediately booked
11. **UI feedback**: Implement immediate UI state changes (disable buttons, loading indicators)
12. **Backend protection**: Use idempotency keys to prevent duplicate bookings
13. **Configuration updates**: Require application restart for configuration changes

## Matched Recommendations

1. **Timezone simplification**: Implement single timezone (UTC) for MVP to reduce complexity and avoid timezone conversion issues
2. **Race condition handling**: Implement optimistic locking with clear error messaging when slots are taken simultaneously
3. **Booking window limitation**: Set 12-week booking window to prevent calendar spam and manage capacity predictably
4. **One-step booking**: Simplified booking flow without temporary holds - immediate confirmation to enhance user experience
5. **Idempotency protection**: Use idempotency keys on backend to prevent duplicate bookings from double-clicks or network issues
6. **UI state management**: Implement immediate visual feedback (disabled buttons, loading spinners) during booking/cancellation operations
7. **Configuration management**: Require application restart for configuration changes to keep MVP implementation simple
8. **No authentication fallback**: Keep MVP simple by assuming Google OAuth availability without backup authentication methods

## PRD Planning Summary

### Product Overview
SlotBook is a lightweight appointment booking system designed for simplicity and ease of use. The product solves the problem of manual appointment scheduling by providing users with a self-service platform where they can view available time slots and manage their bookings independently.

### Main Functional Requirements

**Authentication & Access**
- Google OAuth-based authentication (no alternative login methods in MVP)
- Single timezone operation (UTC) for all users
- No user roles or permissions in MVP (single user type)

**Booking Management**
- View weekly calendar with visual slot status indicators:
  - Green: User's own reservations
  - White: Available slots
  - Gray: Slots taken by others
- One-click booking for available slots (immediate confirmation)
- Maximum 1 booking per day per user
- Booking window: 12 weeks into the future
- Only future days are bookable (current day and past are read-only)
- Cancel own reservations with one click

**Calendar Navigation**
- Navigate between weeks (past and future)
- Visual distinction between different slot states
- Real-time updates on slot availability

**Technical Constraints**
- Support for up to 10 concurrent users
- Simple database without queueing mechanisms
- Configuration via file (slot length, working hours, working days)
- Application restart required for configuration changes
- Idempotency keys for preventing duplicate bookings
- Optimistic locking for race condition handling

### Key User Stories

1. **First-time user login**: As a new user, I want to log in with my Google account and immediately see available appointment slots so that I can quickly book without registration friction.

2. **Booking an appointment**: As a user, I want to click on an available slot and have it immediately booked so that I can secure my appointment without multiple steps.

3. **Viewing my bookings**: As a user, I want to see my booked slots highlighted in green so that I can easily identify my scheduled appointments.

4. **Canceling an appointment**: As a user, I want to cancel my booking with one click so that I can free up the slot if my plans change.

5. **Browsing future availability**: As a user, I want to navigate through the next 12 weeks so that I can plan appointments well in advance.

6. **Handling booking conflicts**: As a user, if someone books a slot just before I do, I want to see a clear error message so that I understand why my booking failed and can choose another time.

### Success Criteria

**Functional Success Metrics**
- User successfully logs in via Google OAuth on first attempt
- Available slots are visible immediately upon login
- User can book an appointment with a single click
- Specific user can only book one slot per day
- UI is designed to allow booking slots only within the booking window
- Server side has validation to prevent booking outside of working hours
- Server side has validation to prevent booking on non-working days
- User can cancel their own appointments without admin intervention
- System prevents double booking of the same slot (0% overbooking rate)
- Race conditions are handled gracefully with clear error messages

**User Experience Metrics**
- Booking completion time: < 10 seconds from login to confirmed booking
- UI responsiveness: Immediate visual feedback on all user actions
- Error recovery: Users can successfully book alternative slots after receiving conflict errors

**Technical Performance Metrics**
- System handles 10 concurrent users without performance degradation
- Zero duplicate bookings due to double-clicks or network issues (via idempotency)
- Configuration changes take effect after application restart

### Usage Paths

**Primary Path: New User First Booking**
1. User navigates to application URL
2. User clicks "Login with Google"
3. Google OAuth flow completes
4. User is redirected to weekly calendar view (current week + 12 weeks forward)
5. User clicks on available (white) slot
6. Slot immediately turns green, confirmation displayed
7. User can now cancel or book another slot (different day)

**Secondary Path: Returning User Managing Bookings**
1. User logs in with Google
2. Calendar displays with user's existing bookings in green
3. User navigates to future weeks to find additional slots
4. User books another slot (on a different day)
5. User decides to cancel previous booking
6. User clicks on their green slot and confirms cancellation
7. Slot turns white and becomes available to others

**Edge Case Path: Booking Conflict**
1. User views calendar with available slot
2. User clicks on white slot to book
3. Another user books the same slot simultaneously
4. System detects conflict via optimistic locking
5. Error message displays: "This slot was just booked by another user"
6. Calendar refreshes showing slot as gray (taken)
7. User selects different slot and successfully books

### Design & Technical Constraints

**Authentication Constraints**
- Dependency on Google OAuth availability (no fallback mechanism)
- Users must have Google accounts to use the system

**Booking Constraints**
- One booking per day per user (business rule enforced by backend)
- 12-week booking window (configurable in future versions)
- Read-only access to current and past dates

**Scalability Constraints**
- Maximum 10 concurrent users
- Simple database design without advanced queuing
- Configuration changes require downtime (application restart)

**UI/UX Constraints**
- Must work in modern browsers with JavaScript enabled
- Responsive design not explicitly required in MVP
- Single timezone display (UTC) may require user adaptation

## Unresolved Issues

1. **Data retention policy**: How long should past appointment data be retained? Should there be automatic cleanup of old bookings?

2. **User deletion/GDPR compliance**: What happens when a user wants to delete their account? How should personal data be handled?

3. **System administrator access**: While admin panel is out of scope, who manages the configuration file? How are configuration errors handled?

4. **Slot validation**: What happens if the configuration file contains invalid working hours or slot lengths? Should there be validation on startup?

5. **Concurrent booking limit enforcement**: How is the "1 booking per day" rule enforced if a user opens multiple browser tabs?

6. **Calendar display format**: Should the calendar show time in 12-hour or 24-hour format? Should this be user-configurable?

7. **Error logging and monitoring**: What error logging mechanism should be in place for production issues?

8. **Backup and recovery**: What is the backup strategy for the booking database?

9. **Browser compatibility**: Which browsers and versions should be officially supported?

10. **Mobile experience**: While not explicitly required, should the MVP be mobile-friendly or desktop-only?
