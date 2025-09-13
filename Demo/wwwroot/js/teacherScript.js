// ==================== Shared Helpers ====================

// Format date with specified options
function formatDate(date, options = {}) {
    return new Intl.DateTimeFormat('en-US', options).format(date);
}

// Get the start date (Sunday) of the week containing the given date
function getWeekStartDate(date) {
    const result = new Date(date);
    const day = result.getDay(); // 0 = Sunday, 1 = Monday, etc.
    result.setDate(result.getDate() - day); // Move to Sunday
    return result;
}

// Check if two dates are in the same week
function isSameWeek(date1, date2) {
    const week1Start = getWeekStartDate(date1);
    const week2Start = getWeekStartDate(date2);
    return week1Start.getTime() === week2Start.getTime();
}

// ==================== Page Initializers ====================

// Initialize teacher schedule view with week navigation
function initTeacherScheduleView() {
    console.log("Initializing teacher schedule view...");

    // Set up timetable container
    const timetableContainer = document.getElementById('timetableContainer');
    if (!timetableContainer) return;

    // Get teacher ID from data attribute
    const teacherId = timetableContainer.dataset.teacherId;
    let currentDate = new Date();

    // Initialize tooltips
    $('[data-bs-toggle="tooltip"]').tooltip();

    // Update the week display text
    function updateWeekDisplay(date) {
        const weekStart = getWeekStartDate(date);
        const weekEnd = new Date(weekStart);
        weekEnd.setDate(weekStart.getDate() + 6);

        // Format dates
        const formattedStart = formatDate(weekStart, { month: 'short', day: 'numeric' });
        const formattedEnd = formatDate(weekEnd, { month: 'short', day: 'numeric', year: 'numeric' });

        const currentWeekDisplay = document.getElementById('currentWeekDisplay');
        if (currentWeekDisplay) {
            const today = new Date();
            const todayStr = formatDate(today, { weekday: 'long', month: 'short', day: 'numeric' });
            const currentWeek = isSameWeek(today, date);

            if (currentWeek) {
                currentWeekDisplay.textContent = `Current Week (${todayStr})`;
                document.getElementById('resetWeekBtn').classList.add('d-none');
            } else {
                currentWeekDisplay.textContent = `Week of ${formattedStart}`;
                document.getElementById('resetWeekBtn').classList.remove('d-none');
            }
        }
    }

    // Load timetable for specific week
    function loadTimetableForTeacher(date) {
        // Show loading state
        $('#timetableContainer').html('<div class="text-center my-5"><div class="spinner-border text-primary"></div><p class="mt-3">Loading your schedule...</p></div>');

        const weekStart = getWeekStartDate(date);

        // AJAX call to get teacher timetable for the specific week
        $.ajax({
            url: '/Teacher/GetTimetableForWeek',
            type: 'GET',
            data: {
                teacherId: teacherId,
                weekStartDate: weekStart.toISOString().split('T')[0]
            },
            success: function (data) {
                $('#timetableContainer').html(data);

                // Also update the detailed schedule table
                $.ajax({
                    url: '/Teacher/GetScheduleDetails',
                    type: 'GET',
                    data: {
                        teacherId: teacherId,
                        weekStartDate: weekStart.toISOString().split('T')[0]
                    },
                    success: function (detailsData) {
                        $('#scheduleDetailsTable').html(detailsData);
                    }
                });

                // Initialize tooltips
                $('[data-bs-toggle="tooltip"]').tooltip();
            },
            error: function (xhr, status, error) {
                $('#timetableContainer').html(`
                    <div class="alert alert-danger">
                        <i class="fa fa-exclamation-circle me-2"></i>
                        Failed to load your schedule. Please try again or contact support.
                    </div>
                `);
            }
        });
    }

    // Initialize week display
    updateWeekDisplay(currentDate);

    // Previous week button
    document.getElementById('prevWeekBtn').addEventListener('click', () => {
        currentDate.setDate(currentDate.getDate() - 7);
        updateWeekDisplay(currentDate);
        loadTimetableForTeacher(currentDate);
    });

    // Next week button
    document.getElementById('nextWeekBtn').addEventListener('click', () => {
        currentDate.setDate(currentDate.getDate() + 7);
        updateWeekDisplay(currentDate);
        loadTimetableForTeacher(currentDate);
    });

    // Reset to current week
    document.getElementById('resetWeekBtn')?.addEventListener('click', () => {
        currentDate = new Date();
        updateWeekDisplay(currentDate);
        loadTimetableForTeacher(currentDate);
    });
}

// Function to initialize session attendance page
function initSessionAttendance() {
    console.log("Initializing session attendance...");

    // Get session data from hidden field
    var $sessionData = $('#sessionData');
    if ($sessionData.length === 0) return;

    // Fix: Parse the data attributes properly
    var sessionData = {
        hasActiveCode: $sessionData.data('has-active-code') === true || $sessionData.data('has-active-code') === "true",
        isCodeExpired: $sessionData.data('is-code-expired') === true || $sessionData.data('is-code-expired') === "true",
        codeExpirationTime: $sessionData.data('code-expiration-time')
    };

    console.log("Session data:", sessionData); // Add this line to debug

    // Declare these variables in the function scope so they're accessible everywhere
    var expiryTime;
    var timerInterval;
    
    // Define updateTimer function at function scope
    function updateTimer() {
        var now = new Date();
        var timeDiff = expiryTime - now;

        if (timeDiff <= 0) {
            clearInterval(timerInterval);
            $('#timer').text('Expired');
            $('#codeDisplay').text('EXPIRED');
            $('#generateCodeBtn').show().text('Generate New Code');
            return;
        }

        var minutes = Math.floor(timeDiff / (1000 * 60));
        var seconds = Math.floor((timeDiff % (1000 * 60)) / 1000);

        minutes = minutes < 10 ? '0' + minutes : minutes;
        seconds = seconds < 10 ? '0' + seconds : seconds;

        $('#timer').text(minutes + ':' + seconds);
    }

    // Set up expiration timer
    if (sessionData.hasActiveCode && !sessionData.isCodeExpired) {
        expiryTime = new Date(sessionData.codeExpirationTime);
        
        // Call immediately and then set interval
        updateTimer();
        timerInterval = setInterval(updateTimer, 1000);

        generateQRCode();
    }

    function generateQRCode() {
        // Get the code and session ID
        const code = $('#codeDisplay').text().trim();
        let sessionId = $('#generateCodeBtn').data('session-id');

        console.log("Generating QR code with:", { code, sessionId });

        if (!code || !sessionId) {
            console.error("Missing code or sessionId for QR generation");
            return;
        }

        // Clear previous QR code
        $('#qrcode').empty();

        // Generate a direct URL for the QR code 
        const qrUrl = `${window.location.origin}/Student/MarkAttendanceWithQR?sessionId=${sessionId}&code=${code}`;

        try {
            // Option 1: Use createCanvas method (recommended)
            const canvas = document.createElement('canvas');
            canvas.width = 180;
            canvas.height = 180;
            $('#qrcode').append(canvas);

            QRCode.toCanvas(canvas, qrUrl, {
                width: 180,
                margin: 1,
                color: {
                    dark: "#000000",
                    light: "#ffffff"
                }
            }, function (error) {
                if (error) {
                    console.error("QR code generation error:", error);
                } else {
                    console.log("QR code generated successfully");
                }
            });

        } catch (error) {
            console.error("QR code generation error:", error);

            // Fallback to constructor method if functional API fails
            try {
                new QRCode(document.getElementById("qrcode"), {
                    text: qrUrl,
                    width: 180,
                    height: 180,
                    colorDark: "#000000",
                    colorLight: "#ffffff"
                });
                console.log("QR code generated successfully (using constructor)");
            } catch (fallbackError) {
                console.error("Fallback QR code generation failed:", fallbackError);
            }
        }
    }
    
    // Update status color when changed - use on() instead of change()
    $(document).on('change', '.attendance-status', function () {
        var $this = $(this);
        var status = $this.val().toLowerCase();

        // Remove all status classes
        $this.removeClass('status-present status-late status-absent status-excused');
        // Add the new status class
        $this.addClass('status-' + status);

        // Update the text color by adding styles directly
        if (status === 'present') {
            $this.css('color', '#28a745'); // Green
        } else if (status === 'late') {
            $this.css('color', '#ffc107'); // Yellow
        } else if (status === 'absent') {
            $this.css('color', '#dc3545'); // Red
        } else if (status === 'excused') {
            $this.css('color', '#6c757d'); // Gray
        }
    });

    // Call the change handler once on page load to ensure colors are set initially
    $('.attendance-status').each(function () {
        $(this).trigger('change');
    });

    // Generate attendance code - use on() instead of click()
    $(document).on('click', '#generateCodeBtn', function () {
        var sessionId = $(this).data('session-id');

        $.ajax({
            url: '/Teacher/GenerateAttendanceCode',
            type: 'POST',
            data: { sessionId: sessionId },
            beforeSend: function () {
                $('#generateCodeBtn').prop('disabled', true).html('<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Generating...');
            },
            success: function (response) {
                if (response.success) {
                    // Update the UI with the new code
                    var codeHtml = `
                        <div class="row">
                            <div class="col-md-6">
                                <p>Students can use this code to mark themselves as present:</p>
                                <div class="code-display" id="codeDisplay">${response.code}</div>
                                <div class="code-expiry">
                                    Code expires in <span id="timer" data-expiration-time="${response.expirationTime}"></span>
                                </div>
                                <div class="mt-3 small">
                                    <i class="fas fa-info-circle me-1"></i>
                                    Share this code with your students to allow them to mark their attendance.
                                </div>
                            </div>
                            <div class="col-md-6 text-center">
                                <p>Or scan QR code:</p>
                                <div id="qrcode" class="mx-auto d-inline-block p-2 bg-white"></div>
                                <div class="mt-2 small text-muted">
                                    <i class="fas fa-qrcode me-1"></i>
                                    Students can scan this QR code to mark their attendance.
                                </div>
                            </div>
                        </div>
                    `;
                    $('.code-container').html(codeHtml);

                    // Set up new timer
                    expiryTime = new Date(response.expirationTime);
                    updateTimer();
                    timerInterval = setInterval(updateTimer, 1000);
                    
                    // Generate QR code
                    generateQRCode();
                } else {
                    alert('Error generating code: ' + response.message);
                    $('#generateCodeBtn').prop('disabled', false).html('<i class="fas fa-key me-2"></i>Generate Attendance Code');
                }
            },
            error: function () {
                alert('An error occurred while generating the code.');
                $('#generateCodeBtn').prop('disabled', false).html('<i class="fas fa-key me-2"></i>Generate Attendance Code');
            }
        });
    });

    // Real-time attendance status update - use on() instead of change()
    $(document).on('change', '.attendance-status, .attendance-reason', function () {
        var $this = $(this);
        var studentId = $this.data('student-id');
        var sessionId = $this.data('session-id');
        var $row = $this.closest('tr');
        var $statusSelect = $row.find('.attendance-status');
        var $reasonInput = $row.find('.attendance-reason');

        var status = $statusSelect.val();
        var remarks = $reasonInput.val();

        $.ajax({
            url: '/Teacher/UpdateAttendance',
            type: 'POST',
            data: {
                sessionId: sessionId,
                studentId: studentId,
                status: status,
                remarks: remarks
            },
            beforeSend: function () {
                $('#loadingOverlay').fadeIn(100);
            },
            success: function (response) {
                if (response.success) {
                    // Update time recorded
                    $row.find('.time-recorded').text(new Date().toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }));

                    // Visual indicator of success
                    $row.addClass('table-success');
                    setTimeout(function () {
                        $row.removeClass('table-success');
                    }, 1500);

                    // Update the summary counts
                    updateAttendanceSummary();
                } else {
                    alert('Error updating attendance: ' + response.message);
                }
            },
            error: function () {
                alert('An error occurred while updating attendance.');
            },
            complete: function () {
                $('#loadingOverlay').fadeOut(100);
            }
        });
    });

    // Mass attendance marking - use on() instead of click()
    $(document).on('click', '#markAllPresentBtn', function () {
        $('.attendance-status').val('Present').trigger('change');
    });

    $(document).on('click', '#markAllLateBtn', function () {
        $('.attendance-status').val('Late').trigger('change');
    });

    $(document).on('click', '#markAllAbsentBtn', function () {
        $('.attendance-status').val('Absent').trigger('change');
    });

    // Refresh attendance data - use on() instead of click()
    $(document).on('click', '#refreshAttendanceBtn', function () {
        $(this).prop('disabled', true);
        $(this).html('<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Refreshing...');

        location.reload();
    });

    function updateAttendanceSummary() {
        var presentCount = $('.attendance-status option[value="Present"]:selected').length;
        var lateCount = $('.attendance-status option[value="Late"]:selected').length;
        var absentCount = $('.attendance-status option[value="Absent"]:selected').length;
        var excusedCount = $('.attendance-status option[value="Excused"]:selected').length;

        $('.summary-stat:eq(0) .summary-number').text(presentCount);
        $('.summary-stat:eq(1) .summary-number').text(lateCount);
        $('.summary-stat:eq(2) .summary-number').text(absentCount);
        if ($('.summary-stat:eq(3) .summary-number').length) {
            $('.summary-stat:eq(3) .summary-number').text(excusedCount);
        }
    }
}

// Function to initialize attendance checking page
function initManageAttendance() {
    console.log("Initializing check attendance...");

    if (!$('#attendanceTable').length) return;

    // Date filter - Load today's records by default
    const today = new Date();
    const formattedDate = formatDateForAPI(today);

    // Set initial date in date picker
    $('#dateFilter').val(formattedDate);

    // Load initial data
    loadAttendanceRecordsByDate(today);
    updateSelectedDateDisplay(today);

    // Date filter change event
    $('#dateFilter').on('change', function () {
        const dateValue = $(this).val(); // Format will be YYYY-MM-DD

        // If date value is empty, load today's records
        if (!dateValue) {
            const today = new Date();
            loadAttendanceRecordsByDate(today);
            updateSelectedDateDisplay(today);
            return;
        }

        try {
            // Parse the date string (YYYY-MM-DD)
            const [year, month, day] = dateValue.split('-').map(Number);

            // Check if we have valid values before creating a date
            if (isNaN(year) || isNaN(month) || isNaN(day)) {
                throw new Error("Invalid date values");
            }

            // JavaScript months are 0-indexed, so subtract 1 from month
            const selectedDate = new Date(year, month - 1, day);

            // Validate the date object
            if (isNaN(selectedDate.getTime())) {
                throw new Error("Invalid date object");
            }

            loadAttendanceRecordsByDate(selectedDate);
            updateSelectedDateDisplay(selectedDate);
        } catch (error) {
            console.error("Date parsing error:", error);
            // Show error message to user
            alert("Invalid date format. Please select a valid date or leave empty for today's records.");

            // Reset to today
            const today = new Date();
            $(this).val(formatDateForAPI(today));
            loadAttendanceRecordsByDate(today);
            updateSelectedDateDisplay(today);
        }
    });

    // Class filter
    $('#classFilter').on('change', function () {
        const selectedClass = $(this).val();
        filterTableRows('class', selectedClass);
    });

    // Subject filter
    $('#subjectFilter').on('change', function () {
        const selectedSubject = $(this).val();
        filterTableRows('subject', selectedSubject);
    });

    // Attendance filter buttons
    $('.attendance-filter button').on('click', function () {
        $('.attendance-filter button').removeClass('active');
        $(this).addClass('active');

        const filter = $(this).data('filter');
        filterTableRows('attendance', filter);
    });

    function formatDateForAPI(date) {
        const year = date.getFullYear();
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const day = String(date.getDate()).padStart(2, '0');
        return `${year}-${month}-${day}`;
    }

    function updateSelectedDateDisplay(date) {
        const formattedDate = date.toLocaleDateString('en-US', {
            weekday: 'long',
            year: 'numeric',
            month: 'long',
            day: 'numeric'
        });
        $('#selectedDateDisplay').text(' - ' + formattedDate);
    }

    function loadAttendanceRecordsByDate(date) {
        // If date is null/undefined/invalid, load today's records
        if (!date || isNaN(date.getTime())) {
            date = new Date();
            // Update the date picker with today's date
            $('#dateFilter').val(formatDateForAPI(date));
        }

        const formattedDate = formatDateForAPI(date);
        console.log("Loading attendance for date:", formattedDate);

        $('#attendanceTableBody').html('<tr><td colspan="9" class="text-center"><i class="fas fa-spinner fa-spin me-2"></i>Loading attendance records...</td></tr>');

        $.ajax({
            url: '/Teacher/GetAttendanceByDate',
            type: 'GET',
            data: { date: formattedDate },
            success: function (response) {
                console.log("Server response:", response);
                if (response.success) {
                    if (response.sessions && response.sessions.length > 0) {
                        displayAttendanceTable(response.sessions);
                    } else {
                        $('#attendanceTableBody').html(
                            `<tr>
                                <td colspan="9" class="text-center">
                                    <div class="py-4">
                                        <p>No attendance records found for ${formattedDate}</p>
                                    </div>
                                </td>
                            </tr>`
                        );
                    }
                } else {
                    $('#attendanceTableBody').html(
                        `<tr>
                            <td colspan="9" class="text-center text-danger">
                                <div>
                                    <p class="mb-1"><strong>Error:</strong> ${response.message || 'Unknown error'}</p>
                                    <p class="small text-muted">Please try refreshing the page or contact support if this problem persists.</p>
                                </div>
                            </td>
                        </tr>`
                    );
                }
            },
            error: function (xhr, status, error) {
                console.error('Error loading attendance:', error);
                console.error('Status:', status);
                console.error('Response:', xhr.responseText);
                $('#attendanceTableBody').html(
                    `<tr>
                        <td colspan="9" class="text-center text-danger">
                            <div>
                                <p class="mb-1"><strong>Failed to load attendance data</strong></p>
                                <p class="small text-muted">Status: ${status}, Error: ${error}</p>
                            </div>
                        </td>
                    </tr>`
                );
            }
        });
    }

    // Function to display attendance table in ManageAttendance view
    function displayAttendanceTable(sessions) {
        try {
            let html = '';

            sessions.forEach(function (session) {
                // Add error checking for null or undefined values
                const statusClass = session.isCancelled ? 'text-danger' : '';

                // Determine status badge color based on status value
                let statusBadgeClass;
                const sessionStatus = session.status || (session.isCancelled ? 'Cancelled' : 'Unknown');

                switch (sessionStatus) {
                    case 'In Progress':
                        statusBadgeClass = 'bg-danger';
                        break;
                    case 'Today':
                        statusBadgeClass = 'bg-success';
                        break;
                    case 'Upcoming':
                        statusBadgeClass = 'bg-info';
                        break;
                    case 'Completed':
                    case 'Past':
                        statusBadgeClass = 'bg-secondary';
                        break;
                    case 'Cancelled':
                        statusBadgeClass = 'bg-danger';
                        break;
                    default:
                        statusBadgeClass = 'bg-secondary';
                }

                // Calculate if all students are accounted for (full attendance)
                const totalStudents = session.stats ? session.stats.total : 0;
                const attendedStudents = session.stats ? (session.stats.present + session.stats.late + session.stats.absent) : 0;
                const hasFullAttendance = totalStudents > 0 && attendedStudents >= totalStudents;

                html += `
                <tr data-class="${session.gradeCode || ''}" 
                    data-subject="${session.subjectName || ''}" 
                    data-attendance="${session.hasAttendanceRecords}"
                    class="${statusClass}">
                    <td>${session.date || ''}</td>
                    <td>${session.timeDisplay || ''}</td>
                    <td>${session.gradeCode || ''}</td>
                    <td>${session.subjectName || ''}</td>
                    <td><span class="badge ${statusBadgeClass}">${sessionStatus}</span></td>
                    <td>${(session.stats ? session.stats.present : 0)}/${(session.stats ? session.stats.total : 0)}</td>
                    <td>${session.stats ? session.stats.late : 0}</td>
                    <td>${session.stats ? session.stats.absent : 0}</td>
                    <td>                    
                        <a href="/Teacher/SessionAttendance/${session.sessionId}" class="btn btn-sm btn-outline-success ms-2">
                            <i class="fas fa-clipboard-check me-1"></i> View and Edit
                        </a>
                    </td>
                </tr>
                `;
            });

            $('#attendanceTableBody').html(html);
        } catch (error) {
            console.error('Error displaying attendance table:', error);
            $('#attendanceTableBody').html(
                `<tr>
                    <td colspan="9" class="text-center text-danger">
                        <div>
                            <p><strong>Error displaying data</strong></p>
                            <p class="small text-muted">${error.message}</p>
                        </div>
                    </td>
                </tr>`
            );
        }
    }

    function filterTableRows(filterType, value) {
        console.log(`Filtering by ${filterType}: ${value}`);

        if (value === 'all') {
            $('#attendanceTableBody tr').show();
            return;
        }

        $('#attendanceTableBody tr').each(function () {
            const $row = $(this);
            let show = false;

            switch (filterType) {
                case 'class':
                    show = $row.data('class') === value;
                    break;
                case 'subject':
                    show = $row.data('subject') === value;
                    break;
                case 'attendance':
                    if (value === 'with-attendance') {
                        show = $row.data('attendance') === true;
                    } else if (value === 'no-attendance') {
                        show = $row.data('attendance') === false;
                    }
                    break;
            }

            $row.toggle(show);
        });
    }

}



// ==================== Document Ready ====================

$(function () {
    // Initialize tooltips on elements with data-bs-toggle="tooltip"
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });

    // Filter handling for elements with data-filter attribute
    $(document).on('click', '[data-filter]', function () {
        const filterValue = $(this).data('filter');
        const targetSelector = $(this).data('filter-target');

        // Update active state
        $(this).addClass('active').siblings().removeClass('active');

        if (filterValue === 'all') {
            // Show all elements
            $(targetSelector).show();
        } else {
            // Hide all then show matching
            $(targetSelector).hide();
            $(targetSelector + filterValue).show();
        }
    });

    // Make attendance badges clickable
    $(document).on('click', '.attendance-badge', function () {
        const sessionId = $(this).data('session-id');
        if (sessionId) {
            window.location.href = '/Teacher/SessionAttendance/' + sessionId;
        }
    });

    // Initialize teacher schedule if we're on that page (check for timetableContainer)
    if ($('#timetableContainer').length && $('#prevWeekBtn').length) {
        initTeacherScheduleView();
    }

    // Initialize session attendance if we're on that page
    if ($('.code-container').length || $('#attendanceForm').length) {
        initSessionAttendance();
        renderSessionAttendanceChart();
    }

    // Initialize check attendance if we're on that page
    if ($('#attendanceTable').length && $('#dateFilter').length) {
        initManageAttendance();
    }

    // Handle go back button
    $(document).on('click', 'button[data-back]', function () {
        window.location.href = $(this).data('back');
    });

    console.log('Teacher features loaded');
});

// Function to format and display term dates
function initTermDatesDisplay() {
    console.log("Initializing term dates display...");

    // Look for term columns in the schedule table
    $('.term-column').each(function () {
        const termText = $(this).text().trim();

        // Check if the term text matches a pattern like 
        if (termText && termText.match(/\w+ \d{4}/)) {
            // Add the formatted date display element
            $(this).append('<br><small class="text-muted term-date-format"></small>');

            // Use AJAX to get term dates based on term name
            $.ajax({
                url: '/Teacher/GetTermDates',
                type: 'GET',
                data: { termName: termText },
                success: function (response) {
                    if (response && response.success) {
                        // Format: "Sep 1 - Dec 20, 2025"
                        const formattedDate = `${response.startDate} - ${response.endDate}`;
                        $(this).find('.term-date-format').text(formattedDate);
                    }
                }.bind(this),
                error: function () {
                    console.log("Failed to get term dates for", termText);
                }
            });
        }
    });
}

// ==================== Session Attendance Chart ====================

function renderSessionAttendanceChart() {
    if ($('#sessionAttendanceChart').length) {
        var chartDataTag = document.getElementById('session-attendance-chart-data');
        if (chartDataTag) {
            var chartData = JSON.parse(chartDataTag.textContent);

            var ctx = document.getElementById('sessionAttendanceChart').getContext('2d');
            new Chart(ctx, {
                type: 'doughnut',
                data: {
                    labels: chartData.labels,
                    datasets: [{
                        data: chartData.data,
                        backgroundColor: [
                            'rgba(40, 167, 69, 0.7)',   // Present - green
                            'rgba(255, 193, 7, 0.7)',   // Late - yellow
                            'rgba(220, 53, 69, 0.7)'    // Absent - red
                        ]
                    }]
                },
                options: {
                    responsive: true,
                    plugins: {
                        legend: { position: 'top' },
                        title: { display: true, text: 'Session Attendance Distribution' }
                    }
                }
            });
        }
    }
}









