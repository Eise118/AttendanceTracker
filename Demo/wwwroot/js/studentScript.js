/**
 * Student Features JavaScript
 * Handles attendance, timetables, and filtering
 */
$(function() {
    console.log('Student features loaded');

    // Check if the QrScanner library is available
    const isQrScannerAvailable = typeof QrScanner !== 'undefined';
    
    if (!isQrScannerAvailable) {
        console.warn('QrScanner library not found. QR scanner will be disabled.');
    }

    // Initialize all components
    initAttendanceCode();
    initAttendanceFilters();
    initReasonToggle();
    initTimetable();
    initClassroomFilter();
    initAttendancePagination();
    initAttendanceChart();
    if (isQrScannerAvailable) {
        initQRScanner();
    } else {
        disableQRScanner();
    }

    /**
     * Disable QR scanner with a message
     */
    function disableQRScanner() {
        const $scannerToggleBtn = $('#toggle-qr-scanner');
        const $qrScannerContainer = $('#qr-scanner-container');
        
        if (!$scannerToggleBtn.length) return;
        
        $scannerToggleBtn.prop('disabled', true)
            .attr('title', 'QR scanner is currently unavailable')
            .append(' <small>(unavailable)</small>');
            
        $scannerToggleBtn.on('click', function(e) {
            e.preventDefault();
            
            if ($qrScannerContainer.length) {
                $qrScannerContainer.html(`
                    <div class="alert alert-warning">
                        <i class="fas fa-exclamation-triangle me-2"></i>
                        QR scanner is not available in your browser. Please use the code input method instead.
                    </div>
                `).show();
                
                setTimeout(() => {
                    $qrScannerContainer.fadeOut(500);
                }, 3000);
            }
        });
    }

    /**
     * QR Code Scanner for attendance using QrScanner library
     */
    function initQRScanner() {
        const $qrScannerContainer = $('#qr-scanner-container');
        const $scannerToggleBtn = $('#toggle-qr-scanner');
        
        if (!$qrScannerContainer.length) return;

        let qrScanner;
        let isScanning = false;
        let videoElement;

        // Toggle QR scanner
        $scannerToggleBtn.on('click', function() {
            if (isScanning) {
                stopScanner();
            } else {
                startScanner();
            }
        });

        function startScanner() {
            if (isScanning) return;
            
            // Clear container and create video element
            $qrScannerContainer.empty();
            $qrScannerContainer.show();
            
            // Create video element
            videoElement = document.createElement('video');
            videoElement.style.width = '100%';
            videoElement.style.height = '300px';
            videoElement.style.objectFit = 'cover';
            $qrScannerContainer.append(videoElement);
            
            try {
                // Update button text
                $scannerToggleBtn.html('<i class="fas fa-times"></i> Close Scanner');
                $scannerToggleBtn.removeClass('btn-primary').addClass('btn-danger');
                
                // Create QR scanner instance
                qrScanner = new QrScanner(
                    videoElement,
                    result => onScanSuccess(result.data),
                    {
                        returnDetailedScanResult: true,
                        highlightScanRegion: true,
                        highlightCodeOutline: true,
                    }
                );
                
                // Start scanning
                qrScanner.start()
                .then(() => {
                    isScanning = true;
                    console.log("QR Scanner started");
                })
                .catch(err => {
                    console.error("Error starting scanner:", err);
                    showScanError("Could not access camera. Please check camera permissions and try again.");
                });
                
            } catch (err) {
                console.error("Error initializing scanner:", err);
                showScanError("Could not initialize QR scanner. Please make sure your browser supports camera access.");
                resetButton();
            }
        }

        function stopScanner() {
            if (qrScanner && isScanning) {
                qrScanner.stop();
                qrScanner.destroy();
                qrScanner = null;
                isScanning = false;
                console.log("QR Scanner stopped");
                $qrScannerContainer.hide();
                resetButton();
            }
        }

        function resetButton() {
            $scannerToggleBtn.html('<i class="fas fa-qrcode"></i> Scan QR Code');
            $scannerToggleBtn.removeClass('btn-danger').addClass('btn-primary');
        }

        function onScanSuccess(decodedText) {
            console.log("QR Code scanned successfully:", decodedText);
            processQRCode(decodedText);
            
            // Stop scanner after successful scan
            stopScanner();
        }

        function showScanError(message) {
            const errorHtml = `
                <div class="alert alert-danger">
                    <i class="fas fa-exclamation-triangle me-2"></i> ${message}
                </div>
            `;
            $qrScannerContainer.html(errorHtml);
            resetButton();
        }

        function processQRCode(qrData) {
            try {
                // First, try to parse as URL
                if (qrData.includes('sessionId=') && qrData.includes('code=')) {
                    // URL format
                    const url = new URL(qrData);
                    const sessionId = url.searchParams.get('sessionId');
                    const code = url.searchParams.get('code');
                    
                    if (sessionId && code) {
                        submitAttendance(sessionId, code);
                        return;
                    }
                }
                
                // Try to parse as JSON
                try {
                    const jsonData = JSON.parse(qrData);
                    if (jsonData.sessionId && jsonData.code) {
                        submitAttendance(jsonData.sessionId, jsonData.code);
                        return;
                    }
                } catch (jsonErr) {
                    // Not JSON, continue to other formats
                }
                
                // Try direct URL parameters
                if (qrData.includes('?')) {
                    const params = new URLSearchParams(qrData.split('?')[1]);
                    const sessionId = params.get('sessionId');
                    const code = params.get('code');
                    
                    if (sessionId && code) {
                        submitAttendance(sessionId, code);
                        return;
                    }
                }
                
                // None of the above formats matched
                showScanError("Invalid QR code format. Please scan a valid attendance QR code.");
                
            } catch (error) {
                console.error("Error processing QR code:", error);
                showScanError("Error processing QR code. Please try again.");
            }
        }

        function submitAttendance(sessionId, code) {
            // Show loading overlay
            showLoadingOverlay("Marking attendance...");
            
            // Redirect to the attendance processing endpoint
            window.location.href = `/Student/MarkAttendanceWithQR?sessionId=${sessionId}&code=${code}`;
        }

        function showLoadingOverlay(message) {
            const overlay = $('<div>').addClass('loading-overlay')
                .css({
                    'position': 'fixed',
                    'top': 0,
                    'left': 0,
                    'right': 0,
                    'bottom': 0,
                    'background': 'rgba(0,0,0,0.7)',
                    'color': '#fff',
                    'display': 'flex',
                    'flex-direction': 'column',
                    'justify-content': 'center',
                    'align-items': 'center',
                    'z-index': 9999
                });
                
            const spinner = $('<div>').addClass('spinner-border text-light').attr('role', 'status')
                .append($('<span>').addClass('visually-hidden').text('Loading...'));
                
            const messageEl = $('<p>').addClass('mt-3').text(message);
            
            overlay.append(spinner, messageEl);
            $('body').append(overlay);
        }
    }

    /**
     * Attendance code input and validation
     */
    function initAttendanceCode() {
        const $codeInput = $('#AttendanceCode');
        const $form = $('#markAttendanceForm');

        if (!$codeInput.length) return;

        // Format input as numbers only
        $codeInput.on('input', function () {
            const $this = $(this);
            // Keep only numbers
            let value = $this.val().replace(/[^0-9]/g, '');

            // Limit to 6 digits
            if (value.length > 6) {
                value = value.substring(0, 6);
            }

            $this.val(value);
        });

        // Validate form on submit
        $form.on('submit', function (e) {
            const code = $codeInput.val().trim();

            // Check if code is exactly 6 digits
            if (code.length !== 6 || !/^\d{6}$/.test(code)) {
                e.preventDefault();

                // Use Bootstrap alert if available, otherwise use alert()
                if ($.fn.toast) {
                    $.toast({
                        heading: 'Invalid Code',
                        text: 'Please enter a 6-digit attendance code',
                        icon: 'error',
                        position: 'top-right'
                    });
                } else {
                    alert('Please enter a 6-digit attendance code');
                }

                return false;
            }

            return true;
        });
    }

    /**
     * Attendance filtering
     */
    function initAttendanceFilters() {
        // Set up filter event handlers
        $('#filterStatus, #filterSubject').on('change', function () {
            filterAttendanceRecords();
        });

        // Run initial filtering
        filterAttendanceRecords();

        // Filter attendance records based on selected values
        function filterAttendanceRecords() {
            const statusFilter = $('#filterStatus').val();
            const subjectFilter = $('#filterSubject').val();
            let visibleCount = 0;

            $('.attendance-record').each(function () {
                const $record = $(this);
                const statusMatch = statusFilter === 'all' || $record.data('status') === statusFilter;
                const subjectMatch = subjectFilter === 'all' || $record.data('subject') === subjectFilter;

                if (statusMatch && subjectMatch) {
                    $record.show();
                    visibleCount++;
                } else {
                    $record.hide();
                }
            });

            // Show or hide "no records" message
            $('#noRecordsMessage').toggleClass('d-none', visibleCount > 0);
        }
    }

    /**
     * Toggle reason field based on attendance status
     */
    function initReasonToggle() {
        const $statusInputs = $('input[name="status"]');

        if (!$statusInputs.length) return;

        $statusInputs.on('change', function () {
            const status = $(this).val();
            const $reasonField = $('#reasonField');
            const $reasonInput = $('#reason');

            const needsReason = (status === 'Absent' || status === 'Late');
            $reasonField.toggle(needsReason);
            $reasonInput.prop('required', needsReason);
        });

        // Initialize status field (in case of page reload)
        $statusInputs.filter(':checked').trigger('change');
    }

    /**
     * Timetable functionality
     */
    function initTimetable() {
        const $timetableContainer = $('#timetableContainer');

        if (!$timetableContainer.length) return;

        let currentDisplayDate = new Date();
        const studentId = $timetableContainer.data('student-id');

        // Initialize with current week
        const today = new Date();
        currentDisplayDate = new Date(today);
        currentDisplayDate.setDate(today.getDate() - today.getDay()); // Get Sunday

        // Set up week navigation buttons
        $('#prevWeekBtn').on('click', function () {
            currentDisplayDate.setDate(currentDisplayDate.getDate() - 7);
            updateTimetable(currentDisplayDate);
        });

        $('#nextWeekBtn').on('click', function () {
            currentDisplayDate.setDate(currentDisplayDate.getDate() + 7);
            updateTimetable(currentDisplayDate);
        });

        $('#resetWeekBtn').on('click', function () {
            const today = new Date();
            currentDisplayDate = new Date(today);
            currentDisplayDate.setDate(today.getDate() - today.getDay()); // Get Sunday
            updateTimetable(currentDisplayDate);
        });

        // Load initial timetable
        updateTimetable(currentDisplayDate);

        // Update timetable for the given week
        function updateTimetable(weekStartDate) {
            const dateStr = formatDateForApi(weekStartDate);

            // Show loading indicator
            $timetableContainer.html(`
                <div class="text-center py-5">
                    <div class="spinner-border text-primary" role="status"></div>
                    <p class="mt-2">Loading timetable...</p>
                </div>
            `);

            // Make AJAX request to get timetable
            $.ajax({
                url: '/Student/GetTimetableForWeek',
                type: 'GET',
                data: {
                    studentId: studentId,
                    weekStartDate: dateStr
                },
                success: function (html) {
                    $timetableContainer.html(html);

                    // Update UI elements
                    updateUIForWeek(weekStartDate);

                    // Update schedule details
                    updateScheduleDetails(dateStr);
                },
                error: function (xhr, status, error) {
                    $timetableContainer.html(`
                        <div class="alert alert-danger">
                            <i class="fas fa-exclamation-circle me-2"></i>
                            Error loading timetable: ${error}
                        </div>
                    `);
                }
            });
        }

        // Update UI to reflect the currently displayed week
        function updateUIForWeek(weekStartDate) {
            // Get current week start for comparison
            const today = new Date();
            const currentWeekStart = new Date(today);
            currentWeekStart.setDate(today.getDate() - today.getDay());
            currentWeekStart.setHours(0, 0, 0, 0);

            // Check if displayed week is current week
            const isCurrentWeek =
                weekStartDate.getFullYear() === currentWeekStart.getFullYear() &&
                weekStartDate.getMonth() === currentWeekStart.getMonth() &&
                weekStartDate.getDate() === currentWeekStart.getDate();

            // Toggle reset button visibility
            $('#resetWeekBtn').toggleClass('d-none', isCurrentWeek);

            // Update week display text
            const weekEndDate = new Date(weekStartDate);
            weekEndDate.setDate(weekStartDate.getDate() + 6);

            const options = { month: 'short', day: 'numeric' };
            const weekEndOptions = { month: 'short', day: 'numeric', year: 'numeric' };

            const weekStartStr = weekStartDate.toLocaleDateString('en-US', options);
            const weekEndStr = weekEndDate.toLocaleDateString('en-US', weekEndOptions);
            const weekRangeStr = `${weekStartStr} - ${weekEndStr}`;

            // Update display text based on whether it's current week
            $('#currentWeekDisplay').text(isCurrentWeek ? 'Current Week' : weekRangeStr);
        }

        // Update schedule details table
        function updateScheduleDetails(weekStartDate) {
            $.ajax({
                url: '/Student/GetScheduleDetails',
                type: 'GET',
                data: {
                    studentId: studentId,
                    weekStartDate: weekStartDate
                },
                success: function (html) {
                    $('#scheduleDetailsTable').html(html);

                    // Re-initialize tooltips
                    initializeTooltips();
                },
                error: function (xhr, status, error) {
                    console.error('Error updating schedule details:', error);
                }
            });
        }
    }

    /**
     * Classroom filter functionality
     */
    function initClassroomFilter() {
        const $classroomFilter = $('#classroomFilter');

        if (!$classroomFilter.length) return;

        // Initial setup - show only the first classroom's schedules
        const firstClassroomId = $('.class-item.active').data('classroom-id');
        if (firstClassroomId) {
            filterScheduleRows(firstClassroomId);
        }

        // Handle classroom filter dropdown change
        $classroomFilter.on('change', function () {
            const selectedClassroomId = $(this).val();

            // Update active class in the list
            $('.class-item').removeClass('active');
            if (selectedClassroomId !== 'all') {
                $(`.class-item[data-classroom-id="${selectedClassroomId}"]`).addClass('active');
            }

            filterScheduleRows(selectedClassroomId);
        });

        // Handle class item click
        $('.class-item').on('click', function (e) {
            e.preventDefault();

            // Update active class
            $('.class-item').removeClass('active');
            $(this).addClass('active');

            // Get classroom ID
            const classroomId = $(this).data('classroom-id');

            // Update dropdown
            $classroomFilter.val(classroomId);

            // Filter rows
            filterScheduleRows(classroomId);
        });

        // Filter schedule rows
        function filterScheduleRows(classroomId) {
            if (classroomId === 'all') {
                // Show all schedules
                $('.schedule-row').show();
                $('#noSchedulesMessage').remove();
            } else {
                // Show only selected classroom schedules
                $('.schedule-row').hide();
                const $matchingRows = $(`.schedule-row[data-classroom-id="${classroomId}"]`);
                $matchingRows.show();

                // Show message if no schedules
                if ($matchingRows.length === 0) {
                    if ($('#noSchedulesMessage').length === 0) {
                        $('#scheduleDetailsTable').append(`
                            <tr id="noSchedulesMessage">
                                <td colspan="5" class="text-center py-3">
                                    No schedule details available for this class.
                                </td>
                            </tr>
                        `);
                    }
                } else {
                    $('#noSchedulesMessage').remove();
                }
            }
        }
    }

    /**
     * Attendance pagination functionality
     */
    function initAttendancePagination() {
        if (!$('#attendanceRecordsTable').length) return;

        // Settings
        const recordsPerPage = 10;
        let currentPage = 1;
        let filteredRecords = [];

        // Initialize date and filters
        initializeAttendanceFilters();

        function initializeAttendanceFilters() {
            // Set today's date by default
            const today = new Date();
            const formattedDate = formatDateForInput(today);
            $('#dateFilter').val(formattedDate);

            // Apply initial filtering
            applyAttendanceFilters();

            // Set up event handlers for filters
            $('#dateFilter, #filterSubject, #filterStatus').on('change', function () {
                currentPage = 1; // Reset to first page when filters change
                applyAttendanceFilters();
            });

            // Clear date filter
            $('#clearDateFilter').on('click', function () {
                $('#dateFilter').val('');
                applyAttendanceFilters();
            });
        }

        function applyAttendanceFilters() {
            const dateFilter = $('#dateFilter').val();
            const subjectFilter = $('#filterSubject').val();
            const statusFilter = $('#filterStatus').val();

            // Get all attendance records
            const $allRecords = $('.attendance-record');

            // Apply filters
            filteredRecords = $allRecords.filter(function () {
                const $record = $(this);
                const recordDate = $record.data('date');
                const recordSubject = $record.data('subject');
                const recordStatus = $record.data('status');

                // Apply date filter if selected
                const dateMatch = !dateFilter || recordDate === dateFilter;

                // Apply subject filter
                const subjectMatch = subjectFilter === 'all' || recordSubject === subjectFilter;

                // Apply status filter
                const statusMatch = statusFilter === 'all' || recordStatus === statusFilter;

                // Record matches if it passes all active filters
                return dateMatch && subjectMatch && statusMatch;
            }).get(); // Convert to array

            // Display message if no records found
            $('#noRecordsMessage').toggleClass('d-none', filteredRecords.length > 0);

            // Apply pagination to filtered records
            updatePagination();
        }

        function updatePagination() {
            // Hide all records first
            $('.attendance-record').hide();

            // Calculate pages
            const totalPages = Math.ceil(filteredRecords.length / recordsPerPage);

            // Ensure current page is valid
            if (currentPage > totalPages) {
                currentPage = totalPages > 0 ? totalPages : 1;
            }

            // Calculate which records to show
            const startIdx = (currentPage - 1) * recordsPerPage;
            const endIdx = Math.min(startIdx + recordsPerPage, filteredRecords.length);

            // Show only records for current page
            $(filteredRecords.slice(startIdx, endIdx)).show();

            // Update pagination UI
            renderPaginationControls(totalPages);
        }

        function renderPaginationControls(totalPages) {
            // Don't show pagination if only one page or no pages
            if (totalPages <= 1) {
                $('#paginationContainer').empty();
                return;
            }

            const $pagination = $('<nav>', {
                'aria-label': 'Attendance records pagination'
            }).append(
                $('<ul>', {
                    class: 'pagination pagination-sm justify-content-center mb-0'
                })
            );

            // Previous button
            $pagination.find('ul').append(
                $('<li>', {
                    class: `page-item ${currentPage === 1 ? 'disabled' : ''}`
                }).append(
                    $('<a>', {
                        class: 'page-link',
                        href: '#',
                        'data-page': currentPage - 1,
                        'aria-label': 'Previous',
                        html: '<span aria-hidden="true">&laquo;</span>'
                    })
                )
            );

            // Calculate page range to display
            const maxPages = 5;
            let startPage = Math.max(1, currentPage - Math.floor(maxPages / 2));
            let endPage = Math.min(totalPages, startPage + maxPages - 1);

            // Adjust if we're showing fewer than maxPages
            if (endPage - startPage + 1 < maxPages) {
                startPage = Math.max(1, endPage - maxPages + 1);
            }

            // First page and ellipsis if needed
            if (startPage > 1) {
                $pagination.find('ul').append(
                    $('<li>', { class: 'page-item' }).append(
                        $('<a>', { class: 'page-link', href: '#', 'data-page': 1, text: '1' })
                    )
                );

                if (startPage > 2) {
                    $pagination.find('ul').append(
                        $('<li>', { class: 'page-item disabled' }).append(
                            $('<a>', { class: 'page-link', href: '#', text: '...' })
                        )
                    );
                }
            }

            // Page numbers
            for (let i = startPage; i <= endPage; i++) {
                $pagination.find('ul').append(
                    $('<li>', { class: `page-item ${i === currentPage ? 'active' : ''}` }).append(
                        $('<a>', { class: 'page-link', href: '#', 'data-page': i, text: i })
                    )
                );
            }

            // Last page and ellipsis if needed
            if (endPage < totalPages) {
                if (endPage < totalPages - 1) {
                    $pagination.find('ul').append(
                        $('<li>', { class: 'page-item disabled' }).append(
                            $('<a>', { class: 'page-link', href: '#', text: '...' })
                        )
                    );
                }

                $pagination.find('ul').append(
                    $('<li>', { class: 'page-item' }).append(
                        $('<a>', { class: 'page-link', href: '#', 'data-page': totalPages, text: totalPages })
                    )
                );
            }

            // Next button
            $pagination.find('ul').append(
                $('<li>', {
                    class: `page-item ${currentPage === totalPages ? 'disabled' : ''}`
                }).append(
                    $('<a>', {
                        class: 'page-link',
                        href: '#',
                        'data-page': currentPage + 1,
                        'aria-label': 'Next',
                        html: '<span aria-hidden="true">&raquo;</span>'
                    })
                )
            );

            // Add to DOM
            $('#paginationContainer').html($pagination);

            // Add event listeners to pagination controls
            $('.page-link').on('click', function (e) {
                e.preventDefault();
                const page = $(this).data('page');
                if (page && page !== currentPage) {
                    currentPage = page;
                    updatePagination();

                    // Scroll to top of table
                    $('html, body').animate({
                        scrollTop: $("#attendanceRecordsTable").offset().top - 100
                    }, 200);
                }
            });
        }
    }

    /**
     * Initialize attendance chart
     */
    function initAttendanceChart() {
        if (!$('#attendanceChart').length) return;

        const $chartDataTag = $('#attendance-chart-data');
        if (!$chartDataTag.length) return;

        try {
            const chartData = JSON.parse($chartDataTag.text());
            const ctx = $('#attendanceChart')[0].getContext('2d');

            new Chart(ctx, {
                type: 'bar',
                data: {
                    labels: chartData.labels,
                    datasets: [
                        {
                            label: 'Present',
                            data: chartData.present,
                            backgroundColor: 'rgba(40, 167, 69, 0.7)'
                        },
                        {
                            label: 'Late',
                            data: chartData.late,
                            backgroundColor: 'rgba(255, 193, 7, 0.7)'
                        },
                        {
                            label: 'Absent',
                            data: chartData.absent,
                            backgroundColor: 'rgba(220, 53, 69, 0.7)'
                        }
                    ]
                },
                options: {
                    responsive: true,
                    plugins: {
                        legend: { position: 'top' },
                        title: { display: true, text: 'Attendance by Class' }
                    },
                    scales: {
                        y: { beginAtZero: true }
                    }
                }
            });
        } catch (e) {
            console.error('Error initializing attendance chart:', e);
        }
    }

    /**
     * Initialize Bootstrap tooltips
     */
    function initializeTooltips() {
        if ($.fn.tooltip) {
            $('[data-bs-toggle="tooltip"]').tooltip();
        }
    }

    /**
     * Helper function to format date for API calls
     */
    function formatDateForApi(date) {
        return $.map([
            date.getFullYear(),
            date.getMonth() + 1,
            date.getDate()
        ], function (val, i) {
            return i > 0 ? String(val).padStart(2, '0') : val;
        }).join('-');
    }

    /**
     * Helper function to format date for input fields
     */
    function formatDateForInput(date) {
        return [
            date.getFullYear(),
            String(date.getMonth() + 1).padStart(2, '0'),
            String(date.getDate()).padStart(2, '0')
        ].join('-');
    }
});