// Calendar booking functionality

document.addEventListener('DOMContentLoaded', function () {
    // Book button click handler
    document.querySelectorAll('.book-btn').forEach(button => {
        button.addEventListener('click', function () {
            const slotDateTime = this.getAttribute('data-datetime');
            bookSlot(slotDateTime, this);
        });
    });

    // Cancel button click handler
    document.querySelectorAll('.cancel-btn').forEach(button => {
        button.addEventListener('click', function () {
            const bookingId = parseInt(this.getAttribute('data-booking-id'));
            cancelBooking(bookingId, this);
        });
    });
});

// Generate a unique idempotency key (GUID)
function generateIdempotencyKey() {
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function(c) {
        const r = Math.random() * 16 | 0;
        const v = c === 'x' ? r : (r & 0x3 | 0x8);
        return v.toString(16);
    });
}

// Book a slot
function bookSlot(slotDateTime, buttonElement) {
    // Disable button to prevent double-click
    buttonElement.disabled = true;
    const originalContent = buttonElement.innerHTML;
    buttonElement.innerHTML = '<span class="spinner-border spinner-border-sm" role="status"></span> Booking...';

    // Store original button reference for focus restoration
    const originalButton = buttonElement;

    // Generate idempotency key
    const idempotencyKey = generateIdempotencyKey();

    fetch('/Calendar/Book', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
        },
        body: JSON.stringify({
            slotDateTime: slotDateTime,
            idempotencyKey: idempotencyKey
        })
    })
        .then(response => {
            // Check for 401 Unauthorized (session expired)
            if (response.status === 401) {
                showSessionExpiredModal();
                return null;
            }

            // Check for 409 Conflict
            if (response.status === 409) {
                return response.json().then(data => {
                    showToast(data.message || 'This slot was just booked by another user', 'error');
                    // Auto-refresh calendar after conflict
                    setTimeout(() => {
                        window.location.reload();
                    }, 2000);
                    return null;
                });
            }

            return response.json();
        })
        .then(data => {
            if (data && data.success) {
                showToast(data.message, 'success');
                // Update UI: Change cell to "My Booking"
                const cell = buttonElement.closest('.slot-cell');
                cell.classList.remove('available');
                cell.classList.add('my-booking');
                const dayName = cell.closest('td').getAttribute('aria-label')?.split(' ')[0] || '';
                const displayTime = cell.closest('tr').querySelector('.time-column').textContent.trim();

                cell.innerHTML = `<button class="btn btn-sm btn-success cancel-btn"
                                          data-booking-id="${data.bookingId}"
                                          aria-label="Cancel booking for ${dayName} ${displayTime}">
                                    <i class="bi bi-trash"></i> Cancel
                                  </button>`;
                // Re-attach cancel event listener
                const newButton = cell.querySelector('.cancel-btn');
                newButton.addEventListener('click', function () {
                    cancelBooking(data.bookingId, this);
                });
                // Restore focus to new button
                newButton.focus();
            } else if (data) {
                showToast(data.message, 'error');
                // Re-enable button on failure
                buttonElement.disabled = false;
                buttonElement.innerHTML = originalContent;
                buttonElement.focus();
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showToast('Network error. Please check your connection and try again.', 'error');
            buttonElement.disabled = false;
            buttonElement.innerHTML = originalContent;
            buttonElement.focus();
        });
}

// Cancel a booking
function cancelBooking(bookingId, buttonElement) {
    // Disable button to prevent double-click
    buttonElement.disabled = true;
    const originalContent = buttonElement.innerHTML;
    buttonElement.innerHTML = '<span class="spinner-border spinner-border-sm" role="status"></span> Cancelling...';

    fetch('/Calendar/Cancel', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
        },
        body: JSON.stringify({
            bookingId: bookingId
        })
    })
        .then(response => {
            // Check for 401 Unauthorized (session expired)
            if (response.status === 401) {
                showSessionExpiredModal();
                return null;
            }

            // Check for 409 Conflict or 404 Not Found
            if (response.status === 409 || response.status === 404) {
                return response.json().then(data => {
                    showToast(data.message || 'Booking no longer exists', 'error');
                    // Refresh calendar to show current state
                    setTimeout(() => {
                        window.location.reload();
                    }, 2000);
                    return null;
                });
            }

            return response.json();
        })
        .then(data => {
            if (data && data.success) {
                showToast(data.message, 'success');
                // Update UI: Change cell back to "Available"
                const cell = buttonElement.closest('.slot-cell');
                const slotDateTime = cell.getAttribute('data-datetime');
                const isPast = new Date(slotDateTime).setHours(0,0,0,0) <= new Date().setHours(0,0,0,0);
                const dayName = cell.closest('td').getAttribute('aria-label')?.split(' ')[0] || '';
                const displayTime = cell.closest('tr').querySelector('.time-column').textContent.trim();

                if (isPast) {
                    // If it's past/today, show disabled state
                    cell.classList.remove('my-booking');
                    cell.classList.add('past-slot');
                    cell.innerHTML = '<span class="text-muted" aria-label="Unavailable slot">Unavailable</span>';
                } else {
                    // Otherwise make it available
                    cell.classList.remove('my-booking');
                    cell.classList.add('available');
                    cell.innerHTML = `<button class="btn btn-sm btn-outline-primary book-btn"
                                              data-datetime="${slotDateTime}"
                                              aria-label="Book slot for ${dayName} ${displayTime}">
                                        <i class="bi bi-plus-circle"></i> Book
                                      </button>`;
                    // Re-attach book event listener
                    const newButton = cell.querySelector('.book-btn');
                    newButton.addEventListener('click', function () {
                        bookSlot(slotDateTime, this);
                    });
                    // Restore focus to new button
                    newButton.focus();
                }
            } else if (data) {
                showToast(data.message, 'error');
                // Re-enable button on failure
                buttonElement.disabled = false;
                buttonElement.innerHTML = originalContent;
                buttonElement.focus();
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showToast('Network error. Please check your connection and try again.', 'error');
            buttonElement.disabled = false;
            buttonElement.innerHTML = originalContent;
            buttonElement.focus();
        });
}

// Show toast notification
function showToast(message, type) {
    const toastElement = document.getElementById('toast');
    const toastMessage = document.getElementById('toast-message');

    // Hide any existing toast first
    const existingToast = bootstrap.Toast.getInstance(toastElement);
    if (existingToast) {
        existingToast.hide();
    }

    // Set message
    toastMessage.textContent = message;

    // Set color based on type
    toastElement.classList.remove('bg-success', 'bg-danger', 'bg-warning', 'text-white');
    if (type === 'success') {
        toastElement.classList.add('bg-success', 'text-white');
    } else if (type === 'warning') {
        toastElement.classList.add('bg-warning', 'text-white');
    } else {
        toastElement.classList.add('bg-danger', 'text-white');
    }

    // Show toast using Bootstrap
    const toast = new bootstrap.Toast(toastElement, {
        autohide: true,
        delay: 4000
    });
    toast.show();
}

// Show session expired modal
function showSessionExpiredModal() {
    const modal = new bootstrap.Modal(document.getElementById('sessionExpiredModal'));
    modal.show();
}

// Show loading overlay
function showLoadingOverlay() {
    document.getElementById('loading-overlay').classList.remove('d-none');
}

// Hide loading overlay
function hideLoadingOverlay() {
    document.getElementById('loading-overlay').classList.add('d-none');
}
