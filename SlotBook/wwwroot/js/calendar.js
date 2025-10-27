// Calendar booking functionality - Module Pattern
const CalendarModule = (function () {
    'use strict';

    // Configuration
    const CONFIG = {
        apiEndpoints: {
            book: '/Calendar/Book',
            cancel: '/Calendar/Cancel',
            getSlotStatus: '/Calendar/GetSlotStatus'
        },
        httpStatus: {
            unauthorized: 401,
            conflict: 409,
            notFound: 404
        },
        toastDelay: 4000,
        reloadDelay: 2000,
        headers: {
            'Content-Type': 'application/json'
        }
    };

    // API Module - handles all HTTP requests
    const API = {
        async book(slotDateTime, idempotencyKey) {
            return fetch(CONFIG.apiEndpoints.book, {
                method: 'POST',
                headers: CONFIG.headers,
                body: JSON.stringify({ slotDateTime, idempotencyKey })
            });
        },

        async cancel(bookingId) {
            return fetch(CONFIG.apiEndpoints.cancel, {
                method: 'POST',
                headers: CONFIG.headers,
                body: JSON.stringify({ bookingId })
            });
        },

        async getSlotStatus(slotDateTime) {
            const params = new URLSearchParams({ slotDateTime });
            return fetch(`${CONFIG.apiEndpoints.getSlotStatus}?${params}`, {
                method: 'GET',
                headers: CONFIG.headers
            });
        }
    };

    // UI Module - handles all DOM manipulation
    const UI = {
        disableButton(button, loadingText) {
            button.disabled = true;
            button.dataset.originalContent = button.innerHTML;
            button.innerHTML = `<span class="spinner-border spinner-border-sm" role="status"></span> ${loadingText}`;
        },

        enableButton(button) {
            button.disabled = false;
            button.innerHTML = button.dataset.originalContent || button.innerHTML;
        },

        updateSlotAsBooked(cell, bookingId) {
            cell.classList.remove('available');
            cell.classList.add('my-booking');
            const dayName = cell.closest('td').getAttribute('aria-label')?.split(' ')[0] || '';
            const displayTime = cell.closest('tr').querySelector('.time-column').textContent.trim();

            cell.innerHTML = `<button class="btn btn-sm btn-success cancel-btn"
                                      data-booking-id="${bookingId}"
                                      aria-label="Cancel booking for ${dayName} ${displayTime}">
                                <i class="bi bi-trash"></i> Cancel
                              </button>`;
            cell.querySelector('.cancel-btn').focus();
        },

        updateSlotAsAvailable(cell, slotDateTime) {
            const isPast = new Date(slotDateTime).setHours(0,0,0,0) <= new Date().setHours(0,0,0,0);
            const dayName = cell.closest('td').getAttribute('aria-label')?.split(' ')[0] || '';
            const displayTime = cell.closest('tr').querySelector('.time-column').textContent.trim();

            cell.classList.remove('my-booking');

            if (isPast) {
                cell.classList.add('past-slot');
                cell.innerHTML = '<span class="text-muted" aria-label="Unavailable slot">Unavailable</span>';
            } else {
                cell.classList.add('available');
                cell.innerHTML = `<button class="btn btn-sm btn-outline-primary book-btn"
                                          data-datetime="${slotDateTime}"
                                          aria-label="Book slot for ${dayName} ${displayTime}">
                                    <i class="bi bi-plus-circle"></i> Book
                                  </button>`;
                cell.querySelector('.book-btn').focus();
            }
        },

        updateSlotAsTaken(cell) {
            cell.classList.remove('available', 'my-booking');
            cell.classList.add('taken');
            cell.innerHTML = '<span class="text-muted" aria-label="Slot taken by another user">Taken</span>';
        },

        showToast(message, type) {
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

            // Show toast using Bootstrap with custom event handlers to prevent premature hiding
            const toast = new bootstrap.Toast(toastElement, {
                autohide: false // Disable autohide initially
            });

            toast.show();

            // Manually control the hide after delay, ignoring mouse interactions
            setTimeout(() => {
                toast.hide();
            }, CONFIG.toastDelay);
        },

        showSessionExpiredModal() {
            const modal = new bootstrap.Modal(document.getElementById('sessionExpiredModal'));
            modal.show();
        }
    };

    // Response Handlers
    const ResponseHandler = {
        async handleResponse(response, slotDateTime = null, cell = null) {
            if (response.status === CONFIG.httpStatus.unauthorized) {
                UI.showSessionExpiredModal();
                return null;
            }

            if (response.status === CONFIG.httpStatus.conflict || response.status === CONFIG.httpStatus.notFound) {
                const data = await response.json();
                UI.showToast(data.message || 'Operation failed', 'error');

                // If we have slot info, refresh its state immediately
                if (slotDateTime && cell) {
                    try {
                        const statusResponse = await API.getSlotStatus(slotDateTime);
                        if (statusResponse.ok) {
                            const statusData = await statusResponse.json();
                            if (statusData.success) {
                                if (statusData.status === 'taken') {
                                    UI.updateSlotAsTaken(cell);
                                } else if (statusData.status === 'myBooking') {
                                    UI.updateSlotAsBooked(cell, statusData.bookingId);
                                }
                            }
                        }
                    } catch (err) {
                        console.error('Failed to refresh slot status:', err);
                    }
                }

                setTimeout(() => window.location.reload(), CONFIG.reloadDelay);
                return null;
            }

            return response.json();
        },

        handleError(error, button) {
            console.error('Error:', error);
            UI.showToast('Network error. Please check your connection and try again.', 'error');
            UI.enableButton(button);
        }
    };

    // Utility Functions
    function generateIdempotencyKey() {
        return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function(c) {
            const r = Math.random() * 16 | 0;
            const v = c === 'x' ? r : (r & 0x3 | 0x8);
            return v.toString(16);
        });
    }

    // Business Logic - Book Slot
    async function bookSlot(slotDateTime, button) {
        UI.disableButton(button, 'Booking...');
        const idempotencyKey = generateIdempotencyKey();
        const cell = button.closest('.slot-cell');

        try {
            const response = await API.book(slotDateTime, idempotencyKey);
            const data = await ResponseHandler.handleResponse(response, slotDateTime, cell);

            if (data && data.success) {
                UI.showToast(data.message, 'success');
                UI.updateSlotAsBooked(cell, data.bookingId);
            } else if (data) {
                UI.showToast(data.message, 'error');
                UI.enableButton(button);
                button.focus();
            }
        } catch (error) {
            ResponseHandler.handleError(error, button);
        }
    }

    // Business Logic - Cancel Booking
    async function cancelBooking(bookingId, button) {
        UI.disableButton(button, 'Cancelling...');

        try {
            const response = await API.cancel(bookingId);
            const data = await ResponseHandler.handleResponse(response);

            if (data && data.success) {
                UI.showToast(data.message, 'success');
                const cell = button.closest('.slot-cell');
                const slotDateTime = cell.getAttribute('data-datetime');
                UI.updateSlotAsAvailable(cell, slotDateTime);
            } else if (data) {
                UI.showToast(data.message, 'error');
                UI.enableButton(button);
                button.focus();
            }
        } catch (error) {
            ResponseHandler.handleError(error, button);
        }
    }

    // Event Delegation for better performance
    function attachEventListeners() {
        const calendarTable = document.querySelector('.calendar-table');
        if (calendarTable) {
            calendarTable.addEventListener('click', handleCalendarClick);
        }
    }

    function handleCalendarClick(event) {
        const target = event.target;

        // Handle book button clicks
        if (target.matches('.book-btn') || target.closest('.book-btn')) {
            const button = target.matches('.book-btn') ? target : target.closest('.book-btn');
            const slotDateTime = button.getAttribute('data-datetime');
            bookSlot(slotDateTime, button);
        }

        // Handle cancel button clicks
        if (target.matches('.cancel-btn') || target.closest('.cancel-btn')) {
            const button = target.matches('.cancel-btn') ? target : target.closest('.cancel-btn');
            const bookingId = parseInt(button.getAttribute('data-booking-id'));
            cancelBooking(bookingId, button);
        }
    }

    // Initialize module
    function init() {
        attachEventListeners();
    }

    // Public API
    return {
        init: init
    };
})();

// Initialize when DOM is ready
document.addEventListener('DOMContentLoaded', CalendarModule.init);
