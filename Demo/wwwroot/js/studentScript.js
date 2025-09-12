$(document).ready(function () {
    console.log('Student features loaded');

    // Attendance code formatting and validation
    $('#AttendanceCode').on('input', function () {
        // Keep only numbers
        $(this).val($(this).val().replace(/[^0-9]/g, ''));

        // Limit to 6 digits
        if ($(this).val().length > 6) {
            $(this).val($(this).val().substring(0, 6));
        }
    });

    $('#markAttendanceForm').on('submit', function (e) {
        const code = $('#AttendanceCode').val().trim();

        // Check if code is exactly 6 digits
        if (code.length !== 6 || !/^\d{6}$/.test(code)) {
            e.preventDefault();
            alert('Please enter a 6-digit attendance code');
            return false;
        }

        // Form is valid, let the server handle the rest
        return true;
    });

    // Attendance history filter for status
    $('#filterStatus').on('change', function () {
        filterAttendanceRecords();
    });

    // Attendance history filter for subject
    $('#filterSubject').on('change', function () {
        filterAttendanceRecords();
    });

    // Combined filtering function
    function filterAttendanceRecords() {
        const statusFilter = $('#filterStatus').val();
        const subjectFilter = $('#filterSubject').val();
        let visibleCount = 0;

        $('.attendance-record').each(function () {
            const statusMatch = statusFilter === 'all' || $(this).data('status') === statusFilter;
            const subjectMatch = subjectFilter === 'all' || $(this).data('subject') === subjectFilter;

            if (statusMatch && subjectMatch) {
                $(this).show();
                visibleCount++;
            } else {
                $(this).hide();
            }
        });

        // Show or hide "no records" message
        if (visibleCount === 0) {
            $('#noRecordsMessage').removeClass('d-none');
        } else {
            $('#noRecordsMessage').addClass('d-none');
        }
    }

    // Calendar view for attendance history
    if ($('#attendanceCalendar').length) {
        initializeAttendanceCalendar();
    }

    // Toggle reason field based on status
    $('input[name="status"]').on('change', function () {
        const status = $(this).val();
        const $reasonField = $('#reasonField');

        if (status === 'Absent' || status === 'Late') {
            $reasonField.show();
            $('#reason').attr('required', true);
        } else {
            $reasonField.hide();
            $('#reason').attr('required', false);
        }
    });

    // Initialize status field (in case of page reload)
    $('input[name="status"]:checked').trigger('change');

    // Run initial filtering in case there are pre-selected values
    filterAttendanceRecords();

    // ==========================================
    // TIMETABLE FUNCTIONALITY FROM VIEWCLASSES.CSHTML
    // ==========================================
    
    // Initialize timetable if the timetable container exists
    if ($('#timetableContainer').length) {
        initializeTimetable();
    }

    function initializeTimetable() {
        // Variables to track week navigation
        let currentDisplayDate = new Date();
        const studentId = $('#timetableContainer').data('student-id');

        // Initialize with current week
        const today = new Date();
        currentDisplayDate = new Date(today);
        currentDisplayDate.setDate(today.getDate() - today.getDay()); // Get Sunday

        // Load timetable when page loads to ensure special sessions are shown
        updateTimetable(currentDisplayDate);

        // Button event handlers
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
    }

    // Function to update timetable for a given week
    function updateTimetable(weekStartDate) {
        const studentId = $('#timetableContainer').data('student-id');
        const dateStr = formatDateForApi(weekStartDate);

        // Show loading indicator
        $('#timetableContainer').html('<div class="text-center py-5"><div class="spinner-border text-primary" role="status"></div><p class="mt-2">Loading timetable...</p></div>');

        // Make AJAX request to get timetable
        $.ajax({
            url: '/Student/GetTimetableForWeek',
            type: 'GET',
            data: {
                studentId: studentId,
                weekStartDate: dateStr
            },
            success: function(html) {
                $('#timetableContainer').html(html);

                // Show reset button if not on current week
                const today = new Date();
                const currentWeekStart = new Date(today);
                currentWeekStart.setDate(today.getDate() - today.getDay()); // Get Sunday

                const isCurrentWeek = 
                    weekStartDate.getFullYear() === currentWeekStart.getFullYear() && 
                    weekStartDate.getMonth() === currentWeekStart.getMonth() && 
                    weekStartDate.getDate() === currentWeekStart.getDate();

                $('#resetWeekBtn').toggleClass('d-none', isCurrentWeek);

                // Update week display
                const weekEndDate = new Date(weekStartDate);
                weekEndDate.setDate(weekStartDate.getDate() + 6);

                const options = { month: 'short', day: 'numeric' };
                const weekDisplayText = `${weekStartDate.toLocaleDateString('en-US', options)} - ${weekEndDate.toLocaleDateString('en-US', options)}`;
                $('#currentWeekDisplay').text(weekDisplayText);

                // Update schedule details table to include special sessions
                updateScheduleDetails(dateStr);
            },
            error: function(xhr, status, error) {
                $('#timetableContainer').html(`<div class="alert alert-danger">Error loading timetable: ${error}</div>`);
            }
        });
    }

    // Function to update schedule details
    function updateScheduleDetails(weekStartDate) {
        const studentId = $('#timetableContainer').data('student-id');
        
        // Make AJAX request to get schedule details (including special sessions)
        $.ajax({
            url: '/Student/GetScheduleDetails',
            type: 'GET',
            data: {
                studentId: studentId,
                weekStartDate: weekStartDate
            },
            success: function(html) {
                $('#scheduleDetailsTable').html(html);
            },
            error: function(xhr, status, error) {
                console.error('Error updating schedule details:', error);
            }
        });
    }

    // Variables to track week navigation
    let currentWeekStart = new Date();
    currentWeekStart.setDate(currentWeekStart.getDate() - currentWeekStart.getDay()); // Set to Sunday
    currentWeekStart.setHours(0, 0, 0, 0); // Reset time part

    // Handle previous week button
    $('#prevWeekBtn').on('click', function () {
        navigateWeek(-7);
    });

    // Handle next week button
    $('#nextWeekBtn').on('click', function () {
        navigateWeek(7);
    });

    // Handle reset to current week button
    $('#resetWeekBtn').on('click', function () {
        resetToCurrentWeek();
    });

    // Handle class item selection
    $('.class-item').on('click', function (e) {
        e.preventDefault();
        $('.class-item').removeClass('active');
        $(this).addClass('active');
    });

    // Function to navigate between weeks
    function navigateWeek(dayOffset) {
        const studentId = $('#timetableContainer').data('student-id');
        const newWeekStart = new Date(currentWeekStart);
        newWeekStart.setDate(newWeekStart.getDate() + dayOffset);

        // Update current week start date
        currentWeekStart = newWeekStart;

        // Format date for API call
        const formattedDate = formatDateForApi(newWeekStart);

        // Show loading indicator
        $('#timetableContainer').html('<div class="text-center py-4"><div class="spinner-border text-primary" role="status"><span class="visually-hidden">Loading...</span></div></div>');

        // Make AJAX call to get timetable for new week
        $.ajax({
            url: '/Student/GetTimetableForWeek',
            type: 'GET',
            data: {
                studentId: studentId,
                weekStartDate: formattedDate
            },
            success: function (response) {
                $('#timetableContainer').html(response);

                // Update the week display
                updateWeekDisplay(newWeekStart);

                // Show reset button if not on current week
                const today = new Date();
                const currentWeekStartForComparison = new Date(today);
                currentWeekStartForComparison.setDate(today.getDate() - today.getDay());
                currentWeekStartForComparison.setHours(0, 0, 0, 0);

                if (currentWeekStart.getTime() !== currentWeekStartForComparison.getTime()) {
                    $('#resetWeekBtn').removeClass('d-none');
                } else {
                    $('#resetWeekBtn').addClass('d-none');
                }

                // Update schedule details to include special sessions
                updateScheduleDetails(formattedDate);

                // Initialize tooltips
                $('[data-bs-toggle="tooltip"]').tooltip();
            },
            error: function (xhr, status, error) {
                $('#timetableContainer').html('<div class="alert alert-danger">Error loading timetable: ' + error + '</div>');
            }
        });
    }

    // Function to reset to current week
    function resetToCurrentWeek() {
        const today = new Date();
        const currentWeekStartDate = new Date(today);
        currentWeekStartDate.setDate(today.getDate() - today.getDay());
        currentWeekStartDate.setHours(0, 0, 0, 0);

        // Calculate days difference
        const daysDiff = Math.floor((currentWeekStartDate - currentWeekStart) / (1000 * 60 * 60 * 24));
        navigateWeek(daysDiff);

        // Hide reset button
        $('#resetWeekBtn').addClass('d-none');
    }

    // Function to update week display
    function updateWeekDisplay(weekStart) {
        const weekEnd = new Date(weekStart);
        weekEnd.setDate(weekStart.getDate() + 6);

        const options = { month: 'short', day: 'numeric' };
        const weekStartStr = weekStart.toLocaleDateString('en-US', options);

        const weekEndOptions = { month: 'short', day: 'numeric', year: 'numeric' };
        const weekEndStr = weekEnd.toLocaleDateString('en-US', weekEndOptions);

        const weekRangeStr = `${weekStartStr} - ${weekEndStr}`;
        $('#weekRangeDisplay').text(weekRangeStr);

        // Update current week display
        const today = new Date();
        const currentWeekStartDate = new Date(today);
        currentWeekStartDate.setDate(today.getDate() - today.getDay());
        currentWeekStartDate.setHours(0, 0, 0, 0);

        if (weekStart.getTime() === currentWeekStartDate.getTime()) {
            $('#currentWeekDisplay').text('Current Week');
        } else {
            $('#currentWeekDisplay').text(weekRangeStr);
        }
    }

    // Helper function to format date for API
    function formatDateForApi(date) {
        const year = date.getFullYear();
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const day = String(date.getDate()).padStart(2, '0');
        return `${year}-${month}-${day}`;
    }

    // Class filtering in ViewClasses.cshtml
    // Initial setup - show only the first classroom's schedules
    if ($('#classroomFilter').length) {
        const firstClassroomId = $('.class-item.active').data('classroom-id');
        if (firstClassroomId) {
            filterScheduleRows(firstClassroomId);
        }
    }

    // Handle classroom filter dropdown change
    $('#classroomFilter').on('change', function () {
        const selectedClassroomId = $(this).val();

        // Update active class in the list
        $('.class-item').removeClass('active');
        if (selectedClassroomId !== 'all') {
            $(`.class-item[data-classroom-id="${selectedClassroomId}"]`).addClass('active');
        }

        filterScheduleRows(selectedClassroomId);
    });

    // Handle class item click
    $('.class-item').on('click', function () {
        // Update active class
        $('.class-item').removeClass('active');
        $(this).addClass('active');

        // Get classroom ID
        const classroomId = $(this).data('classroom-id');

        // Update dropdown
        $('#classroomFilter').val(classroomId);

        // Filter rows
        filterScheduleRows(classroomId);
    });

    // Function to filter schedule rows
    function filterScheduleRows(classroomId) {
        if (classroomId === 'all') {
            // Show all schedules
            $('.schedule-row').show();
        } else {
            // Show only selected classroom schedules
            $('.schedule-row').hide();
            $(`.schedule-row[data-classroom-id="${classroomId}"]`).show();

            // Show message if no schedules
            if ($(`.schedule-row[data-classroom-id="${classroomId}"]`).length === 0) {
                if ($('#noSchedulesMessage').length === 0) {
                    $('#scheduleDetailsTable').append('<tr id="noSchedulesMessage"><td colspan="5" class="text-center py-3">No schedule details available for this class.</td></tr>');
                }
            } else {
                $('#noSchedulesMessage').remove();
            }
        }
    }

    // Initialize tooltips
    $('[data-bs-toggle="tooltip"]').tooltip();

    // Attendance Record Filtering and Pagination
    $(document).ready(function() {
        // Settings
        const recordsPerPage = 10;
        let currentPage = 1;
        let filteredRecords = [];
        
        // Initialize date and filters
        initializeAttendanceFilters();
        
        function initializeAttendanceFilters() {
            if ($('#attendanceRecordsTable').length) {
                // Set today's date by default
                const today = new Date();
                const formattedDate = formatDateForInput(today);
                $('#dateFilter').val(formattedDate);
                
                // Apply initial filtering
                applyAttendanceFilters();
                
                // Set up event handlers for filters
                $('#dateFilter, #filterSubject, #filterStatus').on('change', function() {
                    currentPage = 1; // Reset to first page when filters change
                    applyAttendanceFilters();
                });
                
                // Clear date filter
                $('#clearDateFilter').on('click', function() {
                    $('#dateFilter').val('');
                    applyAttendanceFilters();
                });
            }
        }
        
        function formatDateForInput(date) {
            const year = date.getFullYear();
            const month = String(date.getMonth() + 1).padStart(2, '0');
            const day = String(date.getDate()).padStart(2, '0');
            return `${year}-${month}-${day}`;
        }
        
        function applyAttendanceFilters() {
            const dateFilter = $('#dateFilter').val();
            const subjectFilter = $('#filterSubject').val();
            const statusFilter = $('#filterStatus').val();
            
            // Get all attendance records
            const allRecords = $('.attendance-record');
            
            // Apply filters
            filteredRecords = allRecords.filter(function() {
                const recordDate = $(this).data('date');
                const recordSubject = $(this).data('subject');
                const recordStatus = $(this).data('status');
                
                // Apply date filter if selected
                const dateMatch = !dateFilter || recordDate === dateFilter;
                
                // Apply subject filter
                const subjectMatch = subjectFilter === 'all' || recordSubject === subjectFilter;
                
                // Apply status filter
                const statusMatch = statusFilter === 'all' || recordStatus === statusFilter;
                
                // Record matches if it passes all active filters
                return dateMatch && subjectMatch && statusMatch;
            });
            
            // Display message if no records found
            if (filteredRecords.length === 0) {
                $('#noRecordsMessage').removeClass('d-none');
            } else {
                $('#noRecordsMessage').addClass('d-none');
            }
            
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
            filteredRecords.slice(startIdx, endIdx).show();
            
            // Update pagination UI
            renderPaginationControls(totalPages);
        }
        
        function renderPaginationControls(totalPages) {
            // Don't show pagination if only one page or no pages
            if (totalPages <= 1) {
                $('#paginationContainer').empty();
                return;
            }
            
            // Create pagination HTML
            let paginationHTML = '<nav aria-label="Attendance records pagination"><ul class="pagination pagination-sm justify-content-center mb-0">';
            
            // Previous button
            paginationHTML += `
                <li class="page-item ${currentPage === 1 ? 'disabled' : ''}">
                    <a class="page-link" href="#" data-page="${currentPage - 1}" aria-label="Previous">
                        <span aria-hidden="true">&laquo;</span>
                    </a>
                </li>
            `;
            
            // Show at most 5 page numbers, with ellipses if needed
            const maxPages = 5;
            let startPage = Math.max(1, currentPage - Math.floor(maxPages / 2));
            let endPage = Math.min(totalPages, startPage + maxPages - 1);
            
            // Adjust if we're showing fewer than maxPages
            if (endPage - startPage + 1 < maxPages) {
                startPage = Math.max(1, endPage - maxPages + 1);
            }
            
            // First page and ellipsis if needed
            if (startPage > 1) {
                paginationHTML += `<li class="page-item"><a class="page-link" href="#" data-page="1">1</a></li>`;
                if (startPage > 2) {
                    paginationHTML += `<li class="page-item disabled"><a class="page-link" href="#">...</a></li>`;
                }
            }
            
            // Page numbers
            for (let i = startPage; i <= endPage; i++) {
                paginationHTML += `
                    <li class="page-item ${i === currentPage ? 'active' : ''}">
                        <a class="page-link" href="#" data-page="${i}">${i}</a>
                    </li>
                `;
            }
            
            // Last page and ellipsis if needed
            if (endPage < totalPages) {
                if (endPage < totalPages - 1) {
                    paginationHTML += `<li class="page-item disabled"><a class="page-link" href="#">...</a></li>`;
                }
                paginationHTML += `<li class="page-item"><a class="page-link" href="#" data-page="${totalPages}">${totalPages}</a></li>`;
            }
            
            // Next button
            paginationHTML += `
                <li class="page-item ${currentPage === totalPages ? 'disabled' : ''}">
                    <a class="page-link" href="#" data-page="${currentPage + 1}" aria-label="Next">
                        <span aria-hidden="true">&raquo;</span>
                    </a>
                </li>
            `;
            
            paginationHTML += '</ul></nav>';
            
            // Add to DOM
            $('#paginationContainer').html(paginationHTML);
            
            // Add event listeners to pagination controls
            $('.page-link').on('click', function(e) {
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
    });

     //Attendance Chart Rendering
    if ($('#attendanceChart').length) {
        // Read JSON data from the hidden script tag
        var chartDataTag = document.getElementById('attendance-chart-data');
        if (chartDataTag) {
            var chartData = JSON.parse(chartDataTag.textContent);

            var ctx = document.getElementById('attendanceChart').getContext('2d');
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
        }
    }
});
