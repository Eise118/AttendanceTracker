// Initialize tooltips on elements with data-bs-toggle="tooltip"
$(document).ready(function() {
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
});

// Filter handling for elements with data-filter attribute
$(document).on('click', '[data-filter]', function() {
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
$(document).on('click', '.attendance-badge', function() {
    const sessionId = $(this).data('session-id');
    if (sessionId) {
        window.location.href = '/Teacher/SessionAttendance/' + sessionId;
    }
});

$(function () {
    console.log('Teacher features loaded');

    // Attendance management
    $('#attendanceDate').on('change', function () {
        loadClassAttendance();
    });

    $('#classSelector').on('change', function () {
        loadClassAttendance();
    });

    // Mark all buttons
    $('#markAllPresent').on('click', function () {
        $('.attendance-status-select').val('Present');
    });

    $('#markAllAbsent').on('click', function () {
        $('.attendance-status-select').val('Absent');
    });

    // Save attendance
    $('#saveAttendance').on('click', function () {
        $(this).prop('disabled', true).text('Saving...');

        const attendanceData = [];
        $('.student-attendance-row').each(function () {
            const $row = $(this);
            attendanceData.push({
                studentId: $row.data('student-id'),
                status: $row.find('.attendance-status-select').val(),
                notes: $row.find('.attendance-notes').val()
            });
        });

        $.ajax({
            url: '/Teacher/SaveAttendance',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({
                classId: $('#classSelector').val(),
                date: $('#attendanceDate').val(),
                records: attendanceData
            }),
            success: function (response) {
                $('#saveAttendance').prop('disabled', false).text('Save Attendance');
                showSuccessMessage('Attendance saved successfully!');
            },
            error: function (error) {
                $('#saveAttendance').prop('disabled', false).text('Save Attendance');
                showErrorMessage('Error saving attendance. Please try again.');
                console.error('Error saving attendance:', error);
            }
        });
    });

    // SessionAttendance functionality
    if ($('.code-container').length) {
        initSessionAttendance();
    }

    // CheckAttendance functionality
    if ($('#attendanceTable').length) {
        initCheckAttendance();
    }

    // CheckAttendanceDetails functionality
    if ($('.student-row').length) {
        initCheckAttendanceDetails();
    }

    // UpcomingClasses functionality
    if ($('.session-card').length) {
        initUpcomingClasses();
    }

    function initUpcomingClasses() {
        // Initialize tooltips
        var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
        var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
            return new bootstrap.Tooltip(tooltipTriggerEl);
        });

        // Attendance filter functionality
        $("#filterAll").click(function() {
            $(this).addClass("active").siblings().removeClass("active");
            $(".session-card").show();
        });

        $("#filterWithAttendance").click(function() {
            $(this).addClass("active").siblings().removeClass("active");
            $(".session-card").hide();
            $(".session-card.has-attendance").show();
        });

        $("#filterNoAttendance").click(function() {
            $(this).addClass("active").siblings().removeClass("active");
            $(".session-card").hide();
            $(".session-card:not(.has-attendance)").show();
        });

        // Make attendance badges clickable to show details
        $(".attendance-badge").click(function() {
            var sessionId = $(this).closest(".session-card").data("session-id");
            window.location.href = '/Teacher/SessionAttendance/' + sessionId;
        });
    }

    function initSessionAttendance() {

        if ($('#timer').length && $('#codeDisplay').length) {
            var codeExpirationTime = $('#timer').data('expiration-time');

            if (codeExpirationTime) {
                var expiryTime = new Date(codeExpirationTime);
                updateTimer();
                var timerInterval = setInterval(updateTimer, 1000);
            }
        }

        // Generate attendance code button
        $('#generateCodeBtn').on('click', function () {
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
                            <p>Students can use this code to mark themselves as present:</p>
                            <div class="code-display" id="codeDisplay">${response.code}</div>
                            <div class="code-expiry">
                                Code expires in <span id="timer" data-expiration-time="${response.expirationTime}"></span>
                            </div>
                        `;
                        $('.code-container').html(codeHtml);

                        // Set up new timer
                        expiryTime = new Date(response.expirationTime);
                        updateTimer();
                        timerInterval = setInterval(updateTimer, 1000);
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

        // Real-time attendance status update
        $('.attendance-status, .attendance-remarks').on('change', function () {
            var $this = $(this);
            var studentId = $this.data('student-id');
            var sessionId = $this.data('session-id');
            var $row = $this.closest('tr');
            var $statusSelect = $row.find('.attendance-status');
            var $remarksInput = $row.find('.attendance-remarks');

            var status = $statusSelect.val();
            var remarks = $remarksInput.val();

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
                        // Visual indicator of success
                        $row.addClass('table-success');
                        setTimeout(function () {
                            $row.removeClass('table-success');
                        }, 1500);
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

        // Mark all as present button
        $('#markAllPresentBtn').on('click', function () {
            $('.attendance-status').val('Present').trigger('change');
        });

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
    }

    function initCheckAttendance() {
        // Date filter - Load today's records by default or restore previous state
        let savedDate = sessionStorage.getItem('attendanceSelectedDate');
        let savedClass = sessionStorage.getItem('attendanceSelectedClass');
        let savedSubject = sessionStorage.getItem('attendanceSelectedSubject');
        let savedFilter = sessionStorage.getItem('attendanceSelectedFilter');
        
        const today = savedDate ? new Date(savedDate) : new Date();
        
        // Restore date filter
        if (savedDate) {
            $('#dateFilter').val(savedDate);
        } else {
            // Set to today's date in format YYYY-MM-DD
            const year = today.getFullYear();
            const month = String(today.getMonth() + 1).padStart(2, '0');
            const day = String(today.getDate()).padStart(2, '0');
            $('#dateFilter').val(`${year}-${month}-${day}`);
        }
        
        loadAttendanceRecordsByDate(today);
        updateSelectedDateDisplay(today);

        // Restore class filter
        if (savedClass) {
            $('#classFilter').val(savedClass);
        }
        
        // Restore subject filter
        if (savedSubject) {
            $('#subjectFilter').val(savedSubject);
        }
        
        // Restore attendance filter
        if (savedFilter) {
            $('.attendance-filter button').removeClass('active');
            $(`.attendance-filter button[data-filter="${savedFilter}"]`).addClass('active');
        }

        // Date filter change event
        $('#dateFilter').on('change', function () {
            // Create a Date object correctly from the input value
            const dateValue = $(this).val(); // This will be in format YYYY-MM-DD
            const [year, month, day] = dateValue.split('-');
            // JavaScript months are 0-indexed, so subtract 1 from month
            const selectedDate = new Date(year, month - 1, day);
            
            // Save state
            sessionStorage.setItem('attendanceSelectedDate', dateValue);
            
            loadAttendanceRecordsByDate(selectedDate);
            updateSelectedDateDisplay(selectedDate);
        });

        // Class filter for table view
        $('#classFilter').on('change', function () {
            var selectedClass = $(this).val();
            sessionStorage.setItem('attendanceSelectedClass', selectedClass);
            filterTableRows('class', selectedClass);
        });

        // Subject filter for table view
        $('#subjectFilter').on('change', function () {
            var selectedSubject = $(this).val();
            sessionStorage.setItem('attendanceSelectedSubject', selectedSubject);
            filterTableRows('subject', selectedSubject);
        });

        // Attendance filter buttons
        $('.attendance-filter button').on('click', function () {
            $('.attendance-filter button').removeClass('active');
            $(this).addClass('active');

            var filter = $(this).data('filter');
            sessionStorage.setItem('attendanceSelectedFilter', filter);
            filterTableRows('attendance', filter);
        });
    }

    function filterTableRows(filterType, value) {
        console.log(`Filtering by ${filterType}: ${value}`);
        
        // Do nothing if value is "all"
        if (value === 'all') {
            $('#attendanceTableBody tr').show();
            return;
        }

        $('#attendanceTableBody tr').each(function () {
            const $row = $(this);
            
            console.log(`Row data:`, {
                class: $row.data('class'),
                subject: $row.data('subject'),
                attendance: $row.data('attendance')
            });

            switch (filterType) {
                case 'class':
                    const rowClass = $row.data('class');
                    if (rowClass === value) {
                        $row.show();
                    } else {
                        $row.hide();
                    }
                    break;

                case 'subject':
                    const rowSubject = $row.data('subject');
                    if (rowSubject === value) {
                        $row.show();
                    } else {
                        $row.hide();
                    }
                    break;

                case 'attendance':
                    const hasAttendance = $row.data('attendance');
                    if ((value === 'with-attendance' && hasAttendance === true) ||
                        (value === 'no-attendance' && hasAttendance === false)) {
                        $row.show();
                    } else {
                        $row.hide();
                    }
                    break;
            }
        });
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
        // Format the date as yyyy-MM-dd for the API call
        const year = date.getFullYear();
        const month = String(date.getMonth() + 1).padStart(2, '0'); // months are 0-indexed
        const day = String(date.getDate()).padStart(2, '0');
        const formattedDate = `${year}-${month}-${day}`;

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
                        
                        // Apply any saved filters after loading data
                        setTimeout(() => {
                            const savedClass = sessionStorage.getItem('attendanceSelectedClass');
                            const savedSubject = sessionStorage.getItem('attendanceSelectedSubject');
                            const savedFilter = sessionStorage.getItem('attendanceSelectedFilter');
                            
                            if (savedClass && savedClass !== 'all') {
                                filterTableRows('class', savedClass);
                            }
                            
                            if (savedSubject && savedSubject !== 'all') {
                                filterTableRows('subject', savedSubject);
                            }
                            
                            if (savedFilter && savedFilter !== 'all') {
                                filterTableRows('attendance', savedFilter);
                            }
                        }, 100);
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
                        statusBadgeClass = 'bg-secondary';
                        break;
                    case 'Past':
                        statusBadgeClass = 'bg-secondary';
                        break;
                    case 'Cancelled':
                        statusBadgeClass = 'bg-danger';
                        break;
                    default:
                        statusBadgeClass = 'bg-secondary';
                }

                // Make sure to provide default values for all properties to prevent undefined errors
                html += `
                <tr data-class="${session.gradeCode || ''}" 
                    data-subject="${session.subjectName || ''}" 
                    data-attendance="${session.hasAttendanceRecords}"
                    class="${statusClass}">
                    <td>${session.dayOfWeek || ''}</td>
                    <td>${session.timeDisplay || ''}</td>
                    <td>${session.gradeCode || ''}</td>
                    <td>${session.subjectName || ''}</td>
                    <td><span class="badge ${statusBadgeClass}">${sessionStatus}</span></td>
                    <td>${(session.stats ? session.stats.present : 0)}/${(session.stats ? session.stats.total : 0)}</td>
                    <td>${session.stats ? session.stats.late : 0}</td>
                    <td>${session.stats ? session.stats.absent : 0}</td>
                    <td>
                        ${!session.hasAttendanceRecords ?
                    `<a href="/Teacher/SessionAttendance/${session.sessionId}" class="btn btn-sm btn-outline-success ms-2">
                            <i class="fas fa-clipboard-check me-1"></i> Edit
                        </a>` : ''}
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

    function initCheckAttendanceDetails() {
        $('#btnFilterAll').on('click', function () {
            $('.student-row').show();
        });

        $('#btnFilterPresent').on('click', function () {
            $('.student-row').hide();
            $('.student-row[data-status="present"]').show();
        });

        $('#btnFilterLate').on('click', function () {
            $('.student-row').hide();
            $('.student-row[data-status="late"]').show();
        });

        $('#btnFilterAbsent').on('click', function () {
            $('.student-row').hide();
            $('.student-row[data-status="absent"]').show();
        });

        // Export attendance data to CSV
        $('#btnExportAttendance').on('click', function () {
            var sessionId = $(this).data('session-id');
            window.location.href = '/Teacher/ExportAttendanceData?id=' + sessionId;
        });

        // Print attendance report
        $('#btnPrintAttendance').on('click', function () {
            window.print();
        });
    }

    function loadClassAttendance() {
        const classId = $('#classSelector').val();
        const date = $('#attendanceDate').val();

        if (!classId || !date) return;

        $('#attendanceTable').html('<tr><td colspan="4" class="text-center">Loading...</td></tr>');

        $.ajax({
            url: `/Teacher/GetClassAttendance?classId=${classId}&date=${date}`,
            type: 'GET',
            success: function (data) {
                displayAttendanceTable(data);
            },
            error: function (error) {
                $('#attendanceTable').html('<tr><td colspan="4" class="text-center text-danger">Error loading attendance data</td></tr>');
                console.error('Error loading attendance:', error);
            }
        });
    }

    function showSuccessMessage(message) {
        const $alert = $('<div class="alert alert-success alert-dismissible fade show" role="alert"></div>');
        $alert.html(`
            ${message}
            <button type="button" class="close" data-dismiss="alert" aria-label="Close">
                <span aria-hidden="true">&times;</span>
            </button>
        `);

        $('#alertContainer').append($alert);

        // Auto dismiss after 5 seconds
        setTimeout(function () {
            $alert.alert('close');
        }, 5000);
    }

    function showErrorMessage(message) {
        const $alert = $('<div class="alert alert-danger alert-dismissible fade show" role="alert"></div>');
        $alert.html(`
            ${message}
            <button type="button" class="close" data-dismiss="alert" aria-label="Close">
                <span aria-hidden="true">&times;</span>
            </button>
        `);

        $('#alertContainer').append($alert);
    }
});

// Apply saved filters after document is loaded
$(document).ready(function () {
    if ($('#attendanceTable').length) {
        setTimeout(() => {
            const savedClass = sessionStorage.getItem('attendanceSelectedClass');
            const savedSubject = sessionStorage.getItem('attendanceSelectedSubject');
            const savedFilter = sessionStorage.getItem('attendanceSelectedFilter');

            if (window.filterTableRows) {
                if (savedClass && savedClass !== 'all') {
                    window.filterTableRows('class', savedClass);
                }

                if (savedSubject && savedSubject !== 'all') {
                    window.filterTableRows('subject', savedSubject);
                }

                if (savedFilter && savedFilter !== 'all') {
                    window.filterTableRows('attendance', savedFilter);
                }
            }
        }, 500);
    }
});