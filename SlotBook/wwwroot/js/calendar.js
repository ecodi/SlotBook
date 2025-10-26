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

// Book a slot
function bookSlot(slotDateTime, buttonElement) {
    // Disable button to prevent double-click
    buttonElement.disabled = true;
    buttonElement.innerHTML = '<span class="spinner-border spinner-border-sm" role="status"></span> Booking...';

    fetch('/Calendar/Book', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
        },
        body: JSON.stringify({
            slotDateTime: slotDateTime
        })
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                showToast(data.message, 'success');
                // Update UI: Change cell to "My Booking"
                const cell = buttonElement.closest('.slot-cell');
                cell.classList.remove('available');
                cell.classList.add('my-booking');
                cell.innerHTML = `<button class="btn btn-sm btn-success cancel-btn" data-booking-id="${data.bookingId}">
                                    <i class="bi bi-check-circle"></i> My Booking
                                  </button>`;
                // Re-attach cancel event listener
                cell.querySelector('.cancel-btn').addEventListener('click', function () {
                    cancelBooking(data.bookingId, this);
                });
            } else {
                showToast(data.message, 'error');
                // Re-enable button on failure
                buttonElement.disabled = false;
                buttonElement.innerHTML = 'Book';
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showToast('An error occurred. Please try again.', 'error');
            buttonElement.disabled = false;
            buttonElement.innerHTML = 'Book';
        });
}

// Cancel a booking
function cancelBooking(bookingId, buttonElement) {
    // Disable button to prevent double-click
    buttonElement.disabled = true;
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
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                showToast(data.message, 'success');
                // Update UI: Change cell back to "Available"
                const cell = buttonElement.closest('.slot-cell');
                const slotDateTime = cell.getAttribute('data-datetime');
                const isPast = new Date(slotDateTime).setHours(0,0,0,0) <= new Date().setHours(0,0,0,0);

                if (isPast) {
                    // If it's past/today, show disabled state
                    cell.classList.remove('my-booking');
                    cell.classList.add('past-slot');
                    cell.innerHTML = '<span class="text-muted">-</span>';
                } else {
                    // Otherwise make it available
                    cell.classList.remove('my-booking');
                    cell.classList.add('available');
                    cell.innerHTML = `<button class="btn btn-sm btn-outline-primary book-btn" data-datetime="${slotDateTime}">Book</button>`;
                    // Re-attach book event listener
                    cell.querySelector('.book-btn').addEventListener('click', function () {
                        bookSlot(slotDateTime, this);
                    });
                }
            } else {
                showToast(data.message, 'error');
                // Re-enable button on failure
                buttonElement.disabled = false;
                buttonElement.innerHTML = '<i class="bi bi-check-circle"></i> My Booking';
            }
        })
        .catch(error => {
            console.error('Error:', error);
            showToast('An error occurred. Please try again.', 'error');
            buttonElement.disabled = false;
            buttonElement.innerHTML = '<i class="bi bi-check-circle"></i> My Booking';
        });
}

// Show toast notification
function showToast(message, type) {
    const toastElement = document.getElementById('toast');
    const toastMessage = document.getElementById('toast-message');

    // Set message
    toastMessage.textContent = message;

    // Set color based on type
    toastElement.classList.remove('bg-success', 'bg-danger', 'text-white');
    if (type === 'success') {
        toastElement.classList.add('bg-success', 'text-white');
    } else {
        toastElement.classList.add('bg-danger', 'text-white');
    }

    // Show toast using Bootstrap
    const toast = new bootstrap.Toast(toastElement, {
        autohide: true,
        delay: 3000
    });
    toast.show();
}
