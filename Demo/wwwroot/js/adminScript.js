// ==================== Shared Helpers ====================

// Calculate grade based on age
function calculateGrade(age) {
    age = parseInt(age);
    let grade = age - 6;
    if (grade < 7) grade = 7;
    if (grade > 12) grade = 12;
    return grade;
}

// Generic student search filter
function bindStudentSearch(inputSelector, itemSelector) {
    $(document).on('keyup', inputSelector, function () {
        const searchTerm = $(this).val().toLowerCase();
        $(itemSelector).each(function () {
            $(this).toggle($(this).text().toLowerCase().includes(searchTerm));
        });
    });
}

// Generic grade-code change handler
function bindGradeCodeChange(inputSelector, callback) {
    $(document).on('change keyup', inputSelector, function (e) {
        if (e.type === "keyup" && e.key !== "Enter") return;
        const gradeCode = $(this).val().trim();
        if (gradeCode.length >= 2) callback(gradeCode);
    });
}

// Notification helper
function showNotification(message, type = 'info') {
    const notificationId = 'notification-' + Date.now();
    const notification = `
        <div id="${notificationId}" class="alert alert-${type} alert-dismissible fade show position-fixed top-0 end-0 m-3" style="z-index:1051">
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        </div>`;
    $('body').append(notification);
    setTimeout(() => $(`#${notificationId}`).alert('close'), 5000);
}

// Show error message
//function showErrorMessage(message) {
//    const alertHtml = `
//        <div class="alert alert-danger alert-dismissible fade show" role="alert">
//            ${message}
//            <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
//        </div>
//    `;

//    $('#alertContainer').html(alertHtml);
//}

// Load students via AJAX
function loadStudentsByGradeAndStream(grade, stream, gradeCode, usePartialView = true) {
    console.log(`Loading students: grade=${grade}, stream=${stream}, gradeCode=${gradeCode}`);

    $('#studentList').html('<div class="loading">Loading students...</div>').show();
    $('#gradePrompt').hide();

    let url = '';
    if (gradeCode) {
        url = `/Admin/GetStudentsByGrade?gradeCode=${encodeURIComponent(gradeCode)}`;
    } else if (grade && stream) {
        url = `/Admin/GetStudentsByGrade?grade=${encodeURIComponent(grade)}&stream=${encodeURIComponent(stream)}`;
    } else {
        $('#studentList').html('<div class="alert alert-warning">Invalid grade information</div>');
        return;
    }

    if (usePartialView) url += '&usePartialView=true';

    $.ajax({
        url: url,
        type: 'GET',
        success: function (data) {
            $('#studentList').html(data);
        },
        error: function (jqXHR, textStatus, errorThrown) {
            $('#studentList').html(`
                <div class="alert alert-danger">
                    <strong>Error loading students:</strong> ${textStatus}<br>${errorThrown || ''}
                </div>
            `);
        }
    });
}

// Time validation for class scheduling
function validateClassTimes() {
    const startTimeInput = document.querySelector('input[type="time"][name="StartTime"]');
    const endTimeInput = document.querySelector('input[type="time"][name="EndTime"]');

    if (!startTimeInput || !endTimeInput) return;

    function validateTimes() {
        const startTime = startTimeInput.value;
        const endTime = endTimeInput.value;

        if (!startTime || !endTime) return;

        // Convert to minutes for easy comparison
        const startMinutes = convertTimeToMinutes(startTime);
        const endMinutes = convertTimeToMinutes(endTime);

        // Check if start time is before 8 AM
        if (startMinutes < 480) { // 8:00 AM = 8*60 = 480 minutes
            alert('Classes must start at or after 8:00 AM');
            startTimeInput.value = '08:00';
            return false;
        }

        // Check if end time is after 6 PM
        if (endMinutes > 1080) { // 6:00 PM = 18*60 = 1080 minutes
            alert('Classes must end at or before 6:00 PM');
            endTimeInput.value = '18:00';
            return false;
        }

        // Check if duration is less than 30 minutes
        if (endMinutes - startMinutes < 30) {
            alert('Class duration must be at least 30 minutes, ensure the order or start and end is valid');
            return false;
        }

        return true;
    }

    function convertTimeToMinutes(timeString) {
        const [hours, minutes] = timeString.split(':').map(Number);
        return hours * 60 + minutes;
    }

    // Add event listeners
    startTimeInput.addEventListener('change', validateTimes);
    endTimeInput.addEventListener('change', validateTimes);

    // Initial validation
    validateTimes();

    // Add form submit validation
    const form = startTimeInput.closest('form');
    if (form) {
        form.addEventListener('submit', function (e) {
            if (!validateTimes()) {
                e.preventDefault();
            }
        });
    }
}

// Utilities for table filtering
function filterTable(tableId, searchTerm) {
    const searchTermLower = searchTerm.toLowerCase();

    $(`#${tableId} tbody tr`).each(function () {
        const rowText = $(this).text().toLowerCase();
        $(this).toggle(rowText.indexOf(searchTermLower) > -1);
    });
}

// ==================== Page Initialisers ====================

// Student Registration Page
function initStudentRegistration() {
    if (!$('#ageInput').length || !$('#gradeInput').length) return;

    $('#ageInput').on('input change', function () {
        const age = parseInt($(this).val()) || 0;
        if (age > 0) {
            $('#gradeInput').val(calculateGrade(age));
        }
    });

    // Initialize on page load if age already has a value
    if ($('#ageInput').val()) {
        $('#ageInput').trigger('change');
    } else {
        // Default grade if no age is set
        $('#gradeInput').val(7);
    }
}

// SignUp Student Page
function initSignUpStudentPage() {
    if (!$('#ageInput').length || !$('#gradeInput').length) return;

    // Handle age changes to calculate grade automatically
    $('#ageInput').on('input change', function () {
        const age = parseInt($(this).val()) || 0;
        if (age > 0) {
            const grade = calculateGrade(age);
            $('#gradeInput').val(grade);
            console.log(`Age changed to ${age}, calculated grade: ${grade}`);
        }
    });

    // Initialize on page load
    if ($('#ageInput').val()) {
        $('#ageInput').trigger('change');
    } else {
        $('#gradeInput').val(7); // Default minimum grade
    }
}

/// Add Students to Classroom Page
function initAddStudentsPage() {
    if (!$('#addStudentsForm').length) return;

    console.log('Initializing Add Students page');

    // Variable to hold timeout for search debouncing
    //let searchTimeout;

    // Function to load students with current filters
    function loadFilteredStudents() {
        const grade = $('#gradeFilter').val();
        const classroomId = $('input[name="ClassroomId"]').val();
        const search = $('#studentSearch').val();

        // Show loading indicator
        $('#studentList').html('<div class="text-center py-4"><div class="spinner-border text-primary"></div><p class="mt-3">Filtering students...</p></div>');

        // Make AJAX request to filter students
        $.ajax({
            url: '/Admin/FilterStudents',
            type: 'GET',
            data: {
                classroomId: classroomId,
                grade: grade,
                search: search
            },
            success: function (data) {
                $('#studentList').html(data);
                updateSelectedCount();
            },
            error: function (xhr, status, error) {
                $('#studentList').html(`
                    <div class="alert alert-danger">
                        <i class="fa fa-exclamation-circle me-2"></i>
                        Error filtering students: ${error || 'Unknown error'}
                    </div>
                `);
            }
        });
    }

    // Debounced search input handling
    //$('#studentSearch').on('keyup', function () {
    //    clearTimeout(searchTimeout);
    //    searchTimeout = setTimeout(loadFilteredStudents, 300); // Wait 300ms before searching
    //});

    // Grade filter change triggers immediate search
    $('#gradeFilter').on('change', loadFilteredStudents);

    // Select/deselect all
    $('#selectAll').on('click', function () {
        $('.student-checkbox').prop('checked', true).trigger('change');
    });

    $('#deselectAll').on('click', function () {
        $('.student-checkbox').prop('checked', false).trigger('change');
    });

    // Function to update the selected count display
    function updateSelectedCount() {
        $('#selectedCount').text($('.student-checkbox:checked').length + ' students selected');
    }

    // Bind change event to checkboxes for dynamic counting
    $(document).on('change', '.student-checkbox', updateSelectedCount);

    // Initialize with initial data load and counter
    loadFilteredStudents();
    updateSelectedCount();
}

// Classroom Page
function initClassroomPage() {
    if (!$('.classroom-table').length) return;

    // Filtering
    $('.schedule-filter').on('change', function () {
        const dayFilter = $('#dayFilter').val();
        const subjectFilter = $('#subjectFilter').val();

        $('.classroom-row').each(function () {
            const $row = $(this);
            let show = true;

            if (dayFilter && dayFilter !== 'all') {
                show = show && $row.find('.schedule-day').toArray().some(el =>
                    $(el).text().toLowerCase() === dayFilter.toLowerCase()
                );
            }
            if (subjectFilter && subjectFilter !== 'all') {
                show = show && $row.find('.schedule-subject').toArray().some(el =>
                    $(el).text().toLowerCase().includes(subjectFilter.toLowerCase())
                );
            }
            $row.toggle(show);
        });

        updateFilteredCount();
    });

    $('#classroomSearch').on('input', function () {
        const searchTerm = $(this).val().toLowerCase();
        $('.classroom-row').each(function () {
            const gradeCode = $(this).find('td').eq(0).text().toLowerCase();
            $(this).toggle(gradeCode.includes(searchTerm));
        });
        updateFilteredCount();
    });

    function updateFilteredCount() {
        const total = $('.classroom-row').length;
        const visible = $('.classroom-row:visible').length;
        $('#filteredCount').text(`Showing ${visible} of ${total} classrooms`);
    }

    // Tooltips
    if (typeof $().tooltip === 'function') {
        $('[data-bs-toggle="tooltip"]').tooltip();
        $('[data-bs-toggle="popover"]').popover();
    }

    // Toggle schedules
    $('.toggle-schedules').on('click', function (e) {
        e.preventDefault();
        const targetId = $(this).data('target');
        $(targetId).slideToggle();

        const $icon = $(this).find('i');
        $icon.toggleClass('fa-chevron-down fa-chevron-up');
    });

    //// Export CSV
    //$('#exportClassrooms').on('click', function () {
    //    const csv = [];
    //    $('.classroom-table tr:visible').each(function () {
    //        const row = [];
    //        $(this).find('td, th').each(function () {
    //            let text = $(this).text().replace(/,/g, ' ').replace(/\n/g, ' ');
    //            row.push('"' + text + '"');
    //        });
    //        csv.push(row.join(','));
    //    });
    //    const blob = new Blob([csv.join('\n')], { type: 'text/csv' });
    //    const link = document.createElement('a');
    //    link.href = URL.createObjectURL(blob);
    //    link.download = 'classrooms.csv';
    //    document.body.appendChild(link);
    //    link.click();
    //    document.body.removeChild(link);
    //});
}

// Teacher Search
function initTeacherSearch() {
    if (!$('#teacherSearch').length) return;

    $('#searchTeacherBtn').on('click', searchTeachers);
    $('#teacherSearch').on('keypress', function (e) {
        if (e.which === 13) {
            e.preventDefault();
            searchTeachers();
        }
    });

    function searchTeachers() {
        const $input = $('#teacherSearch');
        const $results = $('#teacherSearchResults');

        if ($input.val().length < 2) {
            $results.html('<p class="text-warning">Please enter at least 2 characters</p>');
            return;
        }

        $results.html('<div class="loading">Searching...</div>');

        $.ajax({
            url: `/Admin/SearchTeachers?term=${encodeURIComponent($input.val())}`,
            type: 'GET',
            dataType: 'json',
            success: function (data) {
                if (!data.length) {
                    $results.html('<p class="text-info">No teachers found</p>');
                } else {
                    let html = '<ul style="list-style:none;padding:0">';
                    $.each(data, function (_, t) {
                        html += `<li class="teacher-result" data-id="${t.id}" data-name="${t.name}"
                                    style="padding:8px;margin:4px 0;border:1px solid #ddd;cursor:pointer;border-radius:4px;">
                                    ${t.name} (${t.id})</li>`;
                    });
                    html += '</ul>';
                    $results.html(html);

                    $('.teacher-result').on('click', function () {
                        $('#selectedTeacherId').val($(this).data('id'));
                        $('#selectedTeacherName').text($(this).data('name'));
                        $('#selectedTeacherId_display').text(` (${$(this).data('id')})`);
                        $('#selectedTeacherInfo').show();
                        $results.empty();
                        $input.val('');
                    });
                }
            },
            error: function () {
                $results.html('<p class="text-danger">Error searching teachers</p>');
            }
        });
    }
}

// ==================== Timetable Management ====================

// Initialize timetable weekly pagination
function initTimetablePagination() {
    const timetableContainer = document.getElementById('timetableContainer');
    if (!timetableContainer) return;

    // Get classroom ID from data attribute
    const classroomId = timetableContainer.dataset.classroomId;

    let currentDate = new Date();

    // Initialize week display
    updateWeekDisplay(currentDate);

    // Previous week button
    document.getElementById('prevWeekBtn')?.addEventListener('click', () => {
        currentDate.setDate(currentDate.getDate() - 7);
        updateWeekDisplay(currentDate);
        loadTimetableForWeek(currentDate, classroomId);
    });

    // Next week button
    document.getElementById('nextWeekBtn')?.addEventListener('click', () => {
        currentDate.setDate(currentDate.getDate() + 7);
        updateWeekDisplay(currentDate);
        loadTimetableForWeek(currentDate, classroomId);
    });

    // Reset to current week
    document.getElementById('resetWeekBtn')?.addEventListener('click', () => {
        currentDate = new Date();
        updateWeekDisplay(currentDate);
        loadTimetableForWeek(currentDate, classroomId);
    });

    // Enable tooltips for timetable classes
    initTimetableTooltips();


    function updateWeekDisplay(date) {
        const weekStart = getWeekStartDate(date);
        const weekEnd = new Date(weekStart);
        weekEnd.setDate(weekStart.getDate() + 6);

        // Format dates
        const formattedStart = formatDate(weekStart, { month: 'short', day: 'numeric' });
        const formattedEnd = formatDate(weekEnd, { month: 'short', day: 'numeric', year: 'numeric' });

        // Update displays
        const weekRangeDisplay = document.getElementById('weekRangeDisplay');
        if (weekRangeDisplay) {
            weekRangeDisplay.textContent = `${formattedStart} - ${formattedEnd}`;
        }

        const currentWeekDisplay = document.getElementById('currentWeekDisplay');
        if (currentWeekDisplay) {
            const today = new Date();
            const todayStr = formatDate(today, { weekday: 'long', month: 'short', day: 'numeric' });

            // Compare if we're viewing the current week or another week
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

    function getWeekStartDate(date) {
        const result = new Date(date);
        const day = result.getDay(); // 0 = Sunday, 1 = Monday, 2 = Tuesday, etc.
        result.setDate(result.getDate() - day); // Move to Sunday
        return result;
    }

    function isSameWeek(date1, date2) {
        const week1Start = getWeekStartDate(date1);
        const week2Start = getWeekStartDate(date2);
        return week1Start.getTime() === week2Start.getTime();
    }

    function formatDate(date, options = {}) {
        return new Intl.DateTimeFormat('en-US', options).format(date);
    }

    // Function to load timetable for a specific week
    function loadTimetableForWeek(date, classroomId) {
        // Show loading state
        $('#timetableContainer').html('<div class="text-center my-5"><div class="spinner-border text-primary"></div><p class="mt-3">Loading timetable...</p></div>');

        const weekStart = getWeekStartDate(date);

        // AJAX call to get timetable for the specific week
        $.ajax({
            url: '/Admin/GetTimetableForWeek',
            type: 'GET',
            data: {
                classroomId: classroomId,
                weekStartDate: weekStart.toISOString().split('T')[0]
            },
            success: function (data) {
                $('#timetableContainer').html(data);
                initTimetableTooltips();

                // After loading the timetable, update schedule details to match the selected week
                loadScheduleDetailsForWeek(date, classroomId);
            },
            error: function (xhr, status, error) {
                console.error('Error loading timetable:', error);
                console.error('Response:', xhr.responseText);
                $('#timetableContainer').html(`
                <div class="alert alert-danger">
                    <i class="fa fa-exclamation-circle me-2"></i>
                    Failed to load timetable. Please try again or contact support.
                </div>
            `);
            }
        });
    }

    // Function to load schedule details for the specific week
    function loadScheduleDetailsForWeek(date, classroomId) {
        if (!$('#scheduleDetailsTable').length) return;

        const weekStart = getWeekStartDate(date);

        // Make an AJAX request to get schedules for this week
        $.ajax({
            url: '/Admin/GetClassroomSchedulesForWeek',
            type: 'GET',
            data: {
                classroomId: classroomId,
                weekStartDate: weekStart.toISOString().split('T')[0]
            },
            success: function (data) {
                // Replace the schedule details content
                $('#scheduleDetailsTable').html(data);

                // Re-attach event handlers for the delete buttons
                $('.delete-schedule').on('click', function () {
                    const scheduleId = $(this).data('id');
                    const classroomId = $(this).data('classroom-id');
                    const dayText = $(this).closest('tr').find('td:first').text();
                    const timeText = $(this).closest('tr').find('td:eq(1)').text();
                    const subjectText = $(this).closest('tr').find('td:eq(2)').text();

                    // Store data for form submission
                    $('#deleteScheduleModal').data('schedule-id', scheduleId);
                    $('#deleteScheduleModal').data('classroom-id', classroomId);

                    // Display schedule info in the modal
                    $('#scheduleInfoText').text(`${dayText} at ${timeText} - ${subjectText}`);
                });
            },
            error: function (xhr, status, error) {
                console.error('Error updating schedule details:', error);
            }
        });
    }
    // Initialize tooltips for timetable elements
    function initTimetableTooltips() {
        // Remove any existing tooltips first
        const tooltips = document.querySelectorAll('.tooltip');
        tooltips.forEach(tooltip => tooltip.remove());

        // Initialize tooltips on timetable classes
        const timetableClasses = document.querySelectorAll('.timetable-class');
        if (timetableClasses.length > 0 && typeof bootstrap !== 'undefined') {
            timetableClasses.forEach(element => {
                new bootstrap.Tooltip(element);
            });
        }

        // Set up hover behavior for short duration classes
        const shortClasses = document.querySelectorAll('.timetable-class[data-duration="short"]');
        shortClasses.forEach(element => {
            element.addEventListener('mouseenter', function () {
                this.style.height = 'auto';
                this.style.zIndex = '100';
            });

            element.addEventListener('mouseleave', function () {
                this.style.height = '';
                this.style.zIndex = '';
            });
        });
    }

}

// ==================== Subject Management ====================

function initSubjectManagement() {
    if (!$('#subjectForm').length) return;

    console.log('Initializing subject management');

    // Form validation setup
    const form = document.getElementById('subjectForm');
    if (form) {
        form.addEventListener('submit', function(e) {
            // Check required fields
            const subjectName = document.getElementById('subjectName');
            const departmentId = document.getElementById('departmentId');
            let isValid = true;
            
            // Clear previous error messages
            $('.validation-error').remove();
            
            // Validate subject name
            if (!subjectName.value || subjectName.value.length < 3) {
                isValid = false;
                // Display error message
                $('<div class="validation-error text-danger mt-1">Subject name must be at least 3 characters</div>')
                    .insertAfter(subjectName);
            }
            
            // Validate department
            if (!departmentId.value) {
                isValid = false;
                // Display error message
                $('<div class="validation-error text-danger mt-1">Please select a department</div>')
                    .insertAfter(departmentId);
            }
            
            if (!isValid) {
                e.preventDefault(); // Prevent form submission
                // Show notification
                showNotification('Please fix the validation errors', 'danger');
            }
        });
    }
    
    // Search functionality
    $('#subjectSearch').on('input', function() {
        const searchTerm = $(this).val().toLowerCase();
        filterSubjects(searchTerm);
    });
    
    // Department filter
    $('#filterDepartment').on('change', function() {
        filterSubjects($('#subjectSearch').val().toLowerCase());
    });
    
    // Reset subject form
    $('#resetSubjectBtn').on('click', function() {
        resetSubjectForm();
        // Clear any validation errors
        $('.validation-error').remove();
    });
    
    // Edit subject
    $(document).on('click', '.edit-subject-btn', function() {
        const id = $(this).data('id');
        const name = $(this).data('name');
        const departmentId = $(this).data('department');
        const isActive = $(this).data('active') === 'true';
        
        // Clear any validation errors
        $('.validation-error').remove();
        
        // Populate form for editing
        $('#subjectId').val(id);
        $('#subjectName').val(name);
        $('#departmentId').val(departmentId);
        $('#isActive').prop('checked', isActive);
        
        // Update submit button text
        $('#subjectSubmitBtn').html('<i class="fas fa-save"></i> Update Subject');
        
        // Change form action
        $('#subjectForm').attr('action', '/Admin/UpdateSubject');
        
        // Scroll to form
        $('html, body').animate({
            scrollTop: $('#subjectForm').offset().top - 100
        }, 500);
    });
    
    // Delete subject confirmation
    $(document).on('click', '.delete-subject-btn', function() {
        const id = $(this).data('id');
        const name = $(this).data('name');
        
        // Set modal values
        $('#deleteSubjectId').val(id);
        $('#deleteSubjectName').text(name);
        
        // Show modal
        new bootstrap.Modal($('#deleteSubjectModal')).show();
    });
    
    // Function to reset subject form
    function resetSubjectForm() {
        $('#subjectId').val('0');
        $('#subjectName').val('');
        $('#departmentId').val('');
        $('#isActive').prop('checked', true);
        
        // Reset button text
        $('#subjectSubmitBtn').html('<i class="fas fa-save"></i> Save Subject');
        
        // Reset form action
        $('#subjectForm').attr('action', '/Admin/AddSubject');
    }
    
    // Function to filter subjects
    function filterSubjects(searchTerm) {
        const departmentFilter = $('#filterDepartment').val();
        
        $('#subjectTableBody tr').each(function() {
            const row = $(this);
            const name = row.data('name') || '';
            const department = row.data('department') || '';

            // Apply filters
            const matchesSearch = name.includes(searchTerm);
            const matchesDepartment = !departmentFilter || department == departmentFilter;

            row.toggle(matchesSearch && matchesDepartment);
        });
    }
}

// ==================== Classroom Management ====================

    // Initialize classroom details page functionality
    function initClassroomDetailsPage() {
        console.log('Initializing classroom details page');

        // Toggle students list
        $('#toggleStudentsList').on('click', function () {
            $('#studentsList').slideToggle();
            $(this).find('.toggle-icon').toggleClass('fa-chevron-down fa-chevron-up');
        });

        // Edit classroom toggle
        $('#toggleEditClassroom').on('click', function () {
            console.log('Toggle edit classroom clicked');
            $('#classroomViewMode').toggle();
            $('#classroomEditMode').toggle();
        });

        // Cancel edit and return to view mode
        $('#cancelEditClassroom').on('click', function () {
            $('#classroomEditMode').hide();
            $('#classroomViewMode').show();
        });

        // Grade code validation
        $('#gradeCode').on('input', function () {
            const input = $(this).val();
            const pattern = /^\d{1,2}[A-G]$/;

            if (!pattern.test(input)) {
                $(this).addClass('is-invalid');
            } else {
                $(this).removeClass('is-invalid');
            }
        });

        // Form submit validation
        $('#editClassroomForm').on('submit', function (e) {
            const gradeCode = $('#gradeCode').val();
            const pattern = /^\d{1,2}[A-G]$/;

            if (!pattern.test(gradeCode)) {
                e.preventDefault();
                showNotification('Invalid grade code format. Use a number followed by a letter A-G (e.g., 7A)', 'danger');
                return false;
            }

            return true;
        });

        // Initialize timetable pagination
        initTimetablePagination();

        // Modal management for schedule deletion
        initScheduleDeletionModal();
    }

    // Delete schedule confirmation modal management
    function initScheduleDeletionModal() {
        if (!$('#deleteScheduleModal').length) return;

        // Store schedule data when delete button is clicked
        $('.delete-schedule').on('click', function () {
            const scheduleId = $(this).data('id');
            const classroomId = $(this).data('classroom-id');
            const dayText = $(this).closest('tr').find('td:first').text();
            const timeText = $(this).closest('tr').find('td:eq(1)').text();
            const subjectText = $(this).closest('tr').find('td:eq(2)').text();

            // Store data for form submission
            $('#deleteScheduleModal').data('schedule-id', scheduleId);
            $('#deleteScheduleModal').data('classroom-id', classroomId);

            // Display schedule info in the modal
            $('#scheduleInfoText').text(`${dayText} at ${timeText} - ${subjectText}`);

            // Ensure modal is properly shown
            $('#deleteScheduleModal').modal('show');
        });

        // Handle modal hidden event for proper cleanup
        $('#deleteScheduleModal').on('hidden.bs.modal', function () {
            // Reset the form when modal is closed
            $('#cancellationReason').val('');

            // Remove any lingering backdrops
            $('.modal-backdrop').remove();
            $('body').removeClass('modal-open').css('padding-right', '');
        });

        // Confirm delete button
        $('#confirmDeleteScheduleBtn').on('click', function () {
            const scheduleId = $('#deleteScheduleModal').data('schedule-id');
            const classroomId = $('#deleteScheduleModal').data('classroom-id');
            const reason = $('#cancellationReason').val();

            // Hide modal first to prevent UI issues
            $('#deleteScheduleModal').modal('hide');

            // Small delay to ensure modal is hidden before form submission
            setTimeout(() => {
                // Create and submit form
                const form = $('<form>')
                    .attr('method', 'post')
                    .attr('action', '/Admin/DeleteClassSchedule')
                    .append($('<input>').attr({ type: 'hidden', name: 'id', value: scheduleId }))
                    .append($('<input>').attr({ type: 'hidden', name: 'classroomId', value: classroomId }))
                    .append($('<input>').attr({ type: 'hidden', name: 'cancellationReason', value: reason }));

                // Append to body and submit
                $('body').append(form);
                form[0].submit();
            }, 300);
        });

        // Also handle ESC key and backdrop clicks
        $(document).on('click', '.modal-backdrop', function () {
            $('#deleteScheduleModal').modal('hide');
        });
    }

    // ==================== Session Management ====================

    // Session management
    function initSessionManagement() {
        // Clear saved filters when "Clear" button is clicked
        $('.clear-filters-btn').on('click', function () {
            localStorage.removeItem('sessionFilters');
        });
    }

    // Session management page initialization
    function initSessionManagePage() {
        console.log("Initializing session management page...");

        // Check if we're on a view-only page
        if ($('#sessionForm').length) {
            initSessionCancellationPage();
            return;
        }

        // Time editing functionality for edit page
        $('.edit-time-btn').on('click', function () {
            $('.time-display').hide();
            $('.time-edit').show();
        });

        $('.cancel-time-edit').on('click', function (e) {
            e.preventDefault();
            $('.time-edit').hide();
            $('.time-display').show();
        });

        // Toggle cancellation section
        $('#cancelSessionToggle').on('change', function () {
            if ($(this).is(':checked')) {
                $('#cancellationSection').removeClass('d-none');
            } else {
                $('#cancellationSection').addClass('d-none');
            }
        });
    }

    /**
     * Initialize the session cancellation page
     * This is the function for the view-only ManageSession.cshtml page 
     * that only allows cancellation
     */
    function initSessionCancellationPage() {
        console.log("Initializing session cancellation page...");

        const cancelToggle = $('#cancelSessionToggle');
        const cancelButton = $('#saveChangesBtn');
        const reasonSection = $('#cancellationSection');

        // Toggle the cancellation section when the toggle is clicked
        cancelToggle.on('change', function () {
            if ($(this).is(':checked')) {
                reasonSection.removeClass('d-none');
                cancelButton.prop('disabled', false);
            } else {
                reasonSection.addClass('d-none');
                cancelButton.prop('disabled', true);
            }
        });

        // Enable submit button if cancel is checked
        cancelButton.prop('disabled', !cancelToggle.is(':checked'));
    }

    // ==================== User Management ====================

    // User management module
    const userManagement = {
        init: function () {
            // Only initialize if we're on the ManageUsers page
            if (!$('#userTabs').length) return;

            console.log('Initializing user management module');

            // Load initial data for active tab
            const activeTabId = $('.nav-link.active').attr('id');
            if (activeTabId) {
                const role = activeTabId.split('-')[0]; // 'students', 'teachers', 'admins'
                this.loadUserData(role.substring(0, role.length - 1)); // 'student', 'teacher', 'admin'
            }

            // Set up event handlers
            this.bindEvents();

            // Load user counts
            this.loadUserCounts();
        },

        bindEvents: function () {
            // Tab change event - load data for the selected tab
            $('#userTabs button').on('click', (e) => {
                const role = $(e.target).attr('id').split('-')[0];
                this.loadUserData(role.substring(0, role.length - 1));
            });

            // Search functionality for each tab
            $('#studentSearch').on('input', () => this.filterUsers('student'));
            $('#teacherSearch').on('input', () => this.filterUsers('teacher'));
            $('#adminSearch').on('input', () => this.filterUsers('admin'));

            // Filter changes for student tab
            $('#termFilter, #classroomFilter').on('change', () => this.loadUserData('student'));

            // Filter changes for teacher tab
            $('#departmentFilter').on('change', () => this.loadUserData('teacher'));

            // Reset filters
            $('#resetStudentFilters').on('click', () => {
                $('#termFilter').val('');
                $('#classroomFilter').val('');
                $('#studentSearch').val('');
                this.loadUserData('student');
            });

            $('#resetTeacherFilters').on('click', () => {
                $('#departmentFilter').val('');
                $('#teacherSearch').val('');
                this.loadUserData('teacher');
            });

            $('#resetAdminFilters').on('click', () => {
                $('#adminSearch').val('');
                this.loadUserData('admin');
            });
        },

        loadUserCounts: function () {
            if (!$('#studentCount').length) return;

            $.ajax({
                url: '/Admin/GetUserCounts',
                type: 'GET',
                success: function (data) {
                    $('#studentCount').text(data.studentCount);
                    $('#teacherCount').text(data.teacherCount);
                    $('#adminCount').text(data.adminCount);
                },
                error: function (xhr, status, error) {
                    console.error('Error loading user counts:', error);
                }
            });
        },

        // Function to load user data based on role and filters
        loadUserData: function (role) {
            // Show loading spinner
            $(`#${role}sTableBody`).html(`
            <tr>
                <td colspan="6" class="text-center py-3">
                    <div class="spinner-border text-primary" role="status">
                        <span class="visually-hidden">Loading...</span>
                    </div>
                    <p class="mt-2">Loading ${role} data...</p>
                </td>
            </tr>
        `);

            // Get filter values
            let filters = { role: role };

            if (role === 'student') {
                filters.termId = $('#termFilter').val();
                filters.classroomId = $('#classroomFilter').val();
            } else if (role === 'teacher') {
                filters.department = $('#departmentFilter').val();
            }

            // Make the AJAX request
            $.ajax({
                url: '/Admin/GetUsersList',
                type: 'GET',
                data: filters,
                success: (data) => {
                    this.displayUserData(data, role);
                    // Apply search filter if there's any search text
                    if ($(`#${role}Search`).val().trim()) {
                        this.filterUsers(role);
                    }
                },
                error: (xhr, status, error) => {
                    $(`#${role}sTableBody`).html(`
                    <tr>
                        <td colspan="6" class="text-center py-3">
                            <div class="alert alert-danger mb-0">
                                Error loading data: ${error}
                            </div>
                        </td>
                    </tr>
                `);
                }
            });
        },

        // Function to display user data
        displayUserData: function (users, role) {
            if (!users || users.length === 0) {
                $(`#${role}sTableBody`).html(`
                <tr>
                    <td colspan="6" class="text-center py-3">
                        No ${role}s found
                    </td>
                </tr>
            `);
                return;
            }

            let html = '';
            users.forEach(function (user) {
                const statusClass = user.status === 'Active' ? 'status-active' : 'status-inactive';

                html += `
            <tr>
                <td>${user.id}</td>
                <td>${user.name}</td>
                <td>${user.email}</td>`;

                // Add role-specific column
                if (role === 'student') {
                    html += `<td>${user.grade || ''}${user.stream || ''}</td>`;
                } else if (role === 'teacher') {
                    html += `<td>${user.department || 'Not assigned'}</td>`;
                }

                html += `
                <td><span class="status-badge ${statusClass}">${user.status}</span></td>
                <td>
                    <div class="admin-btn-group">
                        <a href="/Admin/UserDetails?id=${user.id}&role=${role}" class="admin-btn admin-btn-info">
                            <i class="fas fa-eye"></i>
                        </a>
                        <a href="/Admin/EditUser?id=${user.id}&role=${role}" class="admin-btn admin-btn-primary">
                            <i class="fas fa-edit"></i>
                        </a>
                    </div>
                </td>
            </tr>`;
            });

            $(`#${role}sTableBody`).html(html);
        },

        // Function to filter users based on search text
        filterUsers: function (role) {
            const searchTerm = $(`#${role}Search`).val().toLowerCase();

            // If no search term, show all rows
            if (!searchTerm) {
                $(`#${role}sTable tbody tr:not(.no-results-row)`).show();
                $(`#${role}sTable tbody tr.no-results-row`).remove();
                return;
            }

            // Hide all rows first
            $(`#${role}sTable tbody tr:not(.no-results-row)`).hide();

            // Show rows that contain the search term
            let visibleCount = 0;
            $(`#${role}sTable tbody tr:not(.no-results-row)`).each(function () {
                const text = $(this).text().toLowerCase();
                if (text.indexOf(searchTerm) > -1) {
                    $(this).show();
                    visibleCount++;
                }
            });

            // Remove any existing no-results message
            $(`#${role}sTable tbody tr.no-results-row`).remove();

            // Show no results message if needed
            if (visibleCount === 0) {
                $(`#${role}sTableBody`).append(`
                <tr class="no-results-row">
                    <td colspan="6" class="text-center py-3">
                        No matching ${role}s found
                    </td>
                </tr>
            `);
            }
        }
    };

    // UserList module
    const userListModule = {
        init: function () {
            // Only initialize if we're on the UserList page
            if (!$('#usersTable').length) return;

            console.log('Initializing user list module');

            // Get the role from URL parameter or data attribute
            this.role = this.getRoleFromUrl() || 'student';

            // Initial load of user data
            this.loadUserData();

            // Bind events
            this.bindEvents();
        },

        getRoleFromUrl: function () {
            // Extract role from URL query parameter
            const urlParams = new URLSearchParams(window.location.search);
            return urlParams.get('role');
        },

        bindEvents: function () {
            // Search functionality
            $('#userSearch').on('input', () => {
                this.filterUsers();
            });

            // Filter event handlers for students
            $('#termFilter, #classroomFilter').on('change', () => {
                this.loadUserData();
            });

            // Filter event handlers for teachers
            $('#departmentFilter').on('change', () => {
                this.loadUserData();
            });

            // Reset filters
            $('#resetFilters').on('click', () => {
                // Reset all filter inputs
                $('#termFilter, #classroomFilter, #departmentFilter').val('');
                $('#userSearch').val('');
                this.loadUserData();
            });
        },

        loadUserData: function () {
            $('#usersTableBody').html(`
            <tr>
                <td colspan="6" class="text-center py-3">
                    <div class="spinner-border text-primary" role="status">
                        <span class="visually-hidden">Loading...</span>
                    </div>
                    <p class="mt-2">Loading ${this.role} data...</p>
                </td>
            </tr>
        `);

            // Build filter parameters
            let params = { role: this.role };

            // Add role-specific filters
            if (this.role === 'student') {
                params.termId = $('#termFilter').val();
                params.classroomId = $('#classroomFilter').val();
            } else if (this.role === 'teacher') {
                params.department = $('#departmentFilter').val();
            }

            // Make AJAX request
            $.ajax({
                url: '/Admin/GetUsersList',
                type: 'GET',
                data: params,
                success: (data) => {
                    this.displayUserData(data);
                    if ($('#userSearch').val().trim()) {
                        this.filterUsers();
                    }
                },
                error: (xhr, status, error) => {
                    $('#usersTableBody').html(`
                    <tr>
                        <td colspan="6" class="text-center py-3">
                            <div class="alert alert-danger mb-0">
                                Error loading data: ${error}
                            </div>
                        </td>
                    </tr>
                `);
                }
            });
        },

        displayUserData: function (users) {
            if (!users || users.length === 0) {
                $('#usersTableBody').html(`
                <tr>
                    <td colspan="6" class="text-center py-3">No users found</td>
                </tr>
            `);
                return;
            }

            let html = '';
            users.forEach((user) => {
                const statusClass = user.status === 'Active' ? 'status-active' : 'status-inactive';

                html += `<tr>
                <td>${user.id}</td>
                <td>${user.name}</td>
                <td>${user.email}</td>`;

                // Add role-specific column
                if (this.role === 'student') {
                    html += `<td>${user.grade || ''}${user.stream || ''}</td>`;
                } else if (this.role === 'teacher') {
                    html += `<td>${user.department || 'Not assigned'}</td>`;
                }

                html += `
                <td><span class="status-badge ${statusClass}">${user.status}</span></td>
                <td>
                    <div class="admin-btn-group">
                        <a href="/Admin/UserDetails?id=${user.id}&role=${this.role}" class="admin-btn admin-btn-info">
                            <i class="fas fa-eye"></i>
                        </a>
                        <a href="/Admin/EditUser?id=${user.id}&role=${this.role}" class="admin-btn admin-btn-primary">
                            <i class="fas fa-edit"></i>
                        </a>
                    </div>
                </td>
            </tr>`;
            });

            $('#usersTableBody').html(html);
        },

        filterUsers: function () {
            const searchTerm = $('#userSearch').val().toLowerCase();

            if (!searchTerm) {
                $('#usersTable tbody tr:not(.no-results)').show();
                $('.no-results').remove();
                return;
            }

            let visibleCount = 0;
            $('#usersTable tbody tr:not(.no-results)').each(function () {
                const text = $(this).text().toLowerCase();
                const isVisible = text.includes(searchTerm);
                $(this).toggle(isVisible);
                if (isVisible) visibleCount++;
            });

            $('.no-results').remove();

            if (visibleCount === 0) {
                $('#usersTableBody').append(`
                <tr class="no-results">
                    <td colspan="6" class="text-center py-3">
                        No matching results found
                    </td>
                </tr>
            `);
            }
        }
    };

    // Initialize EditClassSchedule page
    function initEditClassSchedulePage() {
        console.log('Initializing EditClassSchedule page');

        // Initialize time validation - reuse existing function
        validateClassTimes();

        // Initialize teacher search - reuse existing function
        initTeacherSearch();

        // Validate form submission
        $('#editScheduleForm').on('submit', function (e) {
            // First clear any previous errors
            $('#validationErrors').hide().empty();

            // Let the existing validateClassTimes function handle the basic validation
            // This is just additional validation for visual feedback

            // Check if any validation errors are shown
            if ($('.validation-error').filter(function () {
                return $(this).text().trim() !== '';
            }).length > 0) {
                showValidationErrors('Please fix the validation errors before submitting.');
                e.preventDefault();
                return false;
            }

            return true;
        });
    }

    // Helper function to show validation errors in the dedicated container
    function showValidationErrors(message) {
        // If the container doesn't exist, create it
        if ($('#validationErrors').length === 0) {
            $('<div id="validationErrors" class="alert alert-danger" style="display:none;"></div>')
                .insertBefore('form.schedule-form');
        }

        // Display the message
        $('#validationErrors')
            .show()
            .append($('<div>').html(`<i class="fa fa-exclamation-circle"></i> ${message}`));
    }

    // Enhanced teacher search function with proper error handling
    function initTeacherSearch() {
        if (!$('#teacherSearch').length) return;

        $('#searchTeacherBtn').on('click', searchTeachers);
        $('#teacherSearch').on('keypress', function (e) {
            if (e.which === 13) {
                e.preventDefault();
                searchTeachers();
            }
        });

        function searchTeachers() {
            const $input = $('#teacherSearch');
            const $results = $('#teacherSearchResults');

            if ($input.val().length < 2) {
                $results.html('<p class="text-warning">Please enter at least 2 characters</p>');
                return;
            }

            $results.html('<div class="loading">Searching...</div>');

            $.ajax({
                url: `/Admin/SearchTeachers?term=${encodeURIComponent($input.val())}`,
                type: 'GET',
                dataType: 'json',
                success: function (data) {
                    if (!data.length) {
                        $results.html('<p class="text-info">No teachers found</p>');
                    } else {
                        let html = '<ul style="list-style:none;padding:0">';
                        $.each(data, function (_, t) {
                            html += `<li class="teacher-result" data-id="${t.id}" data-name="${t.name}"
                                    style="padding:8px;margin:4px 0;border:1px solid #ddd;cursor:pointer;border-radius:4px;">
                                    ${t.name} (${t.id})</li>`;
                        });
                        html += '</ul>';
                        $results.html(html);

                        $('.teacher-result').on('click', function () {
                            $('#selectedTeacherId').val($(this).data('id'));
                            $('#selectedTeacherName').text($(this).data('name'));
                            $('#selectedTeacherId_display').text(` (${$(this).data('id')})`);
                            $('#selectedTeacherInfo').show();
                            $results.empty();
                            $input.val('');
                        });
                    }
                },
                error: function () {
                    $results.html('<p class="text-danger">Error searching teachers</p>');
                }
            });
        }
    }

function initTermSearch() {
    if (!$('#termSearch').length) return;

    $('#termSearch').on('input', function () {
        const searchTerm = $(this).val().toLowerCase();
        const $termItems = $('.term-item');

        // Filter terms based on search term
        $termItems.each(function () {
            const termName = $(this).data('name');
            $(this).toggle(termName.includes(searchTerm));
        });

        // Update filtered count
        const visibleCount = $('.term-item:visible').length;
        const totalCount = $termItems.length;
        $('#filteredCount').text(`Showing ${visibleCount} of ${totalCount} terms`);
    });

    // Initialize count
    const totalCount = $('.term-item').length;
    $('#filteredCount').text(`Showing ${totalCount} of ${totalCount} terms`);
}

// ==================== Document Ready ====================
$(function () {
    console.log("Admin features initialising...");

    // Shared bindings
    bindStudentSearch('#studentSearch', '.student-item');

    // Page-specific initializations
    initStudentRegistration();
    initSignUpStudentPage();
    initAddStudentsPage();
    initClassroomPage();
    initTeacherSearch();
    initTermSearch();
    initSubjectManagement();


    // Initialize EditClassSchedule page if we're on that page
    if ($('#editScheduleForm').length) {
        console.log('Found EditClassSchedule form, initializing EditClassSchedule page');
        initEditClassSchedulePage();
    }

    // Initialize classroom details page if we're on that page
    if ($('#toggleStudentsList').length || $('#toggleEditClassroom').length || $('#deleteScheduleModal').length) {
        console.log('Found classroom details elements, initializing classroom details page');
        initClassroomDetailsPage();
    }

    // Initialize user management if we're on the ManageUsers page
    userManagement.init();

    // Initialize user list module if we're on the UserList page
    userListModule.init();

    // Initialize time validation for class schedules
    validateClassTimes();

    // Initialize session management page if we're on that page
    if ($('#cancelSessionToggle').length) {
        initSessionManagePage();
    }

    // Initialize session management if we're on the sessions page
    if ($('#filterForm').length) {
        initSessionManagement();
    }

    // Initialize classroom details page if we're on that page
    if ($('#timetableContainer').length) {
        console.log('Found timetable container, initializing timetable pagination');
        initTimetablePagination();
    }
});
