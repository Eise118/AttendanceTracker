//document.addEventListener('DOMContentLoaded', function () {
//    console.log('Admin features loaded - waiting for jQuery');

//    // Make sure jQuery is fully loaded
//    function checkJQuery() {
//        if (window.jQuery) {
//            console.log('jQuery loaded, initializing application');
//            initializeApp();
//        } else {
//            console.log('jQuery not loaded yet, waiting...');
//            setTimeout(checkJQuery, 100);
//        }
//    }

//    checkJQuery();

//    function initializeApp() {
//        console.log('Initializing admin application');
//        $(document).ready(function() {
//            console.log('jQuery document ready triggered');

//            // *** Schedule form toggle in AddClasses.cshtml ***
//            $('#addScheduleNow').change(function() {
//                if($(this).is(':checked')) {
//                    $('#scheduleForm').slideDown();
//                } else {
//                    $('#scheduleForm').slideUp();
//                }
//            });

//            // Grade and stream selection handler
//            $('#gradeSelect, #streamSelect').on('change', function() {
//                const grade = $('#gradeSelect').val();
//                const stream = $('#streamSelect').val();

//                if (grade && stream) {
//                    const gradeCode = grade + stream;
//                    $('#gradeCodeInput').val(gradeCode);

//                    // Load students based on grade and stream
//                    loadStudentsByGradeAndStream(grade, stream);
//                }
//            });

//            // Add this to your existing initializeApp function in adminScript.js
//            function initializeSignUpStudentPage() {
//                console.log('Initializing SignUp Student page');

//                // Handle age input changes to automatically calculate grade
//                $('#ageInput').on('input change', function () {
//                    const age = parseInt($(this).val()) || 0;
//                    let grade = 0;

//                    // Calculation logic: map age to grade
//                    if (age >= 13 && age <= 18) {
//                        // Age 13 = Grade 7, Age 14 = Grade 8, etc.
//                        grade = age - 6;
//                    } else if (age > 18) {
//                        grade = 12; // Maximum grade
//                    } else {
//                        grade = 7; // Minimum grade
//                    }

//                    // Set the calculated grade in the grade input field
//                    $('#gradeInput').val(grade);
//                });

//                // Trigger the calculation on page load if age is already filled
//                if ($('#ageInput').length && $('#ageInput').val()) {
//                    $('#ageInput').trigger('change');
//                }
//            }

//            // Add this to the document ready function to detect if we're on the SignUpStudent page
//            if ($('#ageInput').length && $('#gradeInput').length) {
//                initializeSignUpStudentPage();
//            }

//            // *** ViewClasses.cshtml functionality ***
//            if ($('.classroom-table').length) {
//                initializeClassroomTable();
//                initializeStudentModalHandlers();
//            }

//            function initializeClassroomTable() {
//                // Classroom schedule filtering
//                $('.schedule-filter').on('change', function() {
//                    const dayFilter = $('#dayFilter').val();
//                    const subjectFilter = $('#subjectFilter').val();

//                    $('.classroom-row').each(function() {
//                        const $row = $(this);
//                        let show = true;

//                        if (dayFilter && dayFilter !== 'all') {
//                            const hasDayMatch = $row.find('.schedule-day').toArray().some(el =>
//                                $(el).text().toLowerCase() === dayFilter.toLowerCase()
//                            );
//                            show = show && hasDayMatch;
//                        }

//                        if (subjectFilter && subjectFilter !== 'all') {
//                            const hasSubjectMatch = $row.find('.schedule-subject').toArray().some(el =>
//                                $(el).text().toLowerCase().includes(subjectFilter.toLowerCase())
//                            );
//                            show = show && hasSubjectMatch;
//                        }

//                        $row.toggle(show);
//                    });

//                    updateFilteredCount();
//                });

//                // Search functionality for classrooms
//                $('#classroomSearch').on('input', function() {
//                    const searchTerm = $(this).val().toLowerCase();

//                    $('.classroom-row').each(function() {
//                        const $row = $(this);
//                        const text = $row.text().toLowerCase();
//                        const matches = text.includes(searchTerm);
//                        $row.toggle(matches);
//                    });

//                    updateFilteredCount();
//                });

//                function updateFilteredCount() {
//                    const total = $('.classroom-row').length;
//                    const visible = $('.classroom-row:visible').length;
//                    $('#filteredCount').text(`Showing ${visible} of ${total} classrooms`);
//                }

//                // Initialize tooltips and popovers if using Bootstrap
//                if (typeof $().tooltip === 'function') {
//                    $('[data-bs-toggle="tooltip"]').tooltip();
//                    $('[data-bs-toggle="popover"]').popover();
//                }

//                // Schedule details toggle
//                $('.toggle-schedules').on('click', function(e) {
//                    e.preventDefault();
//                    const targetId = $(this).data('target');
//                    $(targetId).slideToggle();

//                    // Toggle icon
//                    const $icon = $(this).find('i');
//                    if ($icon.hasClass('fa-chevron-down')) {
//                        $icon.removeClass('fa-chevron-down').addClass('fa-chevron-up');
//                    } else {
//                        $icon.removeClass('fa-chevron-up').addClass('fa-chevron-down');
//                    }
//                });

//                // Export to CSV functionality if needed
//                $('#exportClassrooms').on('click', function() {
//                    exportTableToCSV('classrooms.csv');
//                });

//                function exportTableToCSV(filename) {
//                    const csv = [];
//                    const rows = document.querySelectorAll('.classroom-table tr:visible');

//                    for (let i = 0; i < rows.length; i++) {
//                        const row = [], cols = rows[i].querySelectorAll('td, th');

//                        for (let j = 0; j < cols.length; j++) {
//                            // Replace any commas in the cell text with a space to avoid CSV issues
//                            let text = cols[j].innerText.replace(/,/g, ' ');
//                            // Remove any new lines
//                            text = text.replace(/\n/g, ' ');
//                            // Add the cell text in quotes
//                            row.push('"' + text + '"');
//                        }

//                        csv.push(row.join(','));
//                    }

//                    // Download CSV file
//                    downloadCSV(csv.join('\n'), filename);
//                }

//                function downloadCSV(csv, filename) {
//                    const csvFile = new Blob([csv], {type: 'text/csv'});
//                    const downloadLink = document.createElement('a');

//                    downloadLink.download = filename;
//                    downloadLink.href = window.URL.createObjectURL(csvFile);
//                    downloadLink.style.display = 'none';

//                    document.body.appendChild(downloadLink);
//                    downloadLink.click();
//                    document.body.removeChild(downloadLink);
//                }
//            }

//            // *** Add Students to Classroom Modal functionality ***
//            function initializeStudentModalHandlers() {
//                // When Add Students button is clicked
//                $('.add-students-btn').on('click', function() {
//                    const classroomId = $(this).data('classroom-id');
//                    const gradeCode = $(this).data('grade-code');

//                    // Update modal with classroom info
//                    $('#selectedClassroomId').val(classroomId);
//                    $('#modalGradeCode').text('Adding students to ' + gradeCode);

//                    // Load students matching the grade code
//                    loadStudentsByGradeAndStream(null, null, gradeCode, true);
//                });

//                // Update selected count when checkboxes change
//                $(document).on('change', '.student-checkbox', function() {
//                    updateSelectedStudentsCount();
//                });

//                // Save button click handler
//                $('#saveStudentsBtn').on('click', function() {
//                    saveSelectedStudentsToClassroom();
//                });
//            }

//            function updateSelectedStudentsCount() {
//                const selectedCount = $('.student-checkbox:checked').length;
//                $('#selectedCount').text(selectedCount + ' students selected');
//            }

//            function saveSelectedStudentsToClassroom() {
//                const classroomId = $('#selectedClassroomId').val();
//                const selectedStudentIds = [];

//                // Collect all selected student IDs
//                $('.student-checkbox:checked').each(function() {
//                    selectedStudentIds.push($(this).val());
//                });

//                if (selectedStudentIds.length === 0) {
//                    alert('Please select at least one student');
//                    return;
//                }

//                // Submit data via AJAX
//                $.ajax({
//                    url: '/Admin/AddStudentsToClassroom',
//                    type: 'POST',
//                    data: {
//                        classroomId: classroomId,
//                        studentIds: selectedStudentIds
//                    },
//                    traditional: true, // Important for arrays
//                    success: function(response) {
//                        if (response.success) {
//                            // Close modal
//                            $('#addStudentsModal').modal('hide');

//                            // Show success message
//                            showNotification(response.message, 'success');

//                            // Update the student count in the table
//                            setTimeout(function() {
//                                window.location.reload();
//                            }, 1500);
//                        } else {
//                            alert('Error: ' + response.message);
//                        }
//                    },
//                    error: function() {
//                        alert('Error adding students to classroom');
//                    }
//                });
//            }

//            function showNotification(message, type = 'info') {
//                const notificationId = 'notification-' + Date.now();
//                const notification = `
//                    <div id="${notificationId}" class="alert alert-${type} alert-dismissible fade show position-fixed top-0 end-0 m-3" style="z-index:1051">
//                        ${message}
//                        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
//                    </div>`;

//                $('body').append(notification);

//                // Auto-dismiss after 5 seconds
//                setTimeout(function() {
//                    $(`#${notificationId}`).alert('close');
//                }, 5000);
//            }

//            // Teacher search
//            $('#searchTeacherBtn').on('click', function() {
//                searchTeachers();
//            });

//            $('#teacherSearch').on('keypress', function(e) {
//                if (e.which === 13) { // Enter key
//                    e.preventDefault();
//                    searchTeachers();
//                }
//            });

//            // Select/deselect all students
//            $('#selectAll').on('click', function() {
//                $('.student-checkbox').prop('checked', true);
//                updateSelectedStudentsCount();
//            });

//            $('#deselectAll').on('click', function() {
//                $('.student-checkbox').prop('checked', false);
//                updateSelectedStudentsCount();
//            });

//            // Student search filter
//            $(document).on('keyup', '#studentSearch', function() {
//                const searchTerm = $(this).val().toLowerCase();
//                $('.student-item').each(function() {
//                    const studentText = $(this).text().toLowerCase();
//                    $(this).toggle(studentText.indexOf(searchTerm) > -1);
//                });
//            });

//            // Grade code parsing to load students
//            $('#GradeCode').on('change', function() {
//                console.log('GradeCode changed:', $(this).val());
//                const gradeCode = $(this).val().trim();
//                if (gradeCode && gradeCode.length >= 2) {
//                    console.log('Loading students for grade code:', gradeCode);
//                    // Use the partial view approach
//                    loadStudentsByGradeAndStream(null, null, gradeCode, true);
//                } else {
//                    console.log('Clearing student list - invalid grade code');
//                    $('#studentList').html('');
//                }
//            });

//            // Also trigger search on Enter key
//            $('#GradeCode').on('keyup', function(e) {
//                if (e.key === 'Enter' || e.keyCode === 13) {
//                    console.log('Enter key pressed in GradeCode field');
//                    $(this).trigger('change');
//                }
//            });

//            // Functions
//            function loadStudentsByGradeAndStream(grade, stream, gradeCode, usePartialView = true) {
//                console.log(`Loading students with grade=${grade}, stream=${stream}, gradeCode=${gradeCode}, usePartialView=${usePartialView}`);

//                $('#studentList').html('<div class="loading">Loading students...</div>');
//                $('#studentList').show();
//                $('#gradePrompt').hide();

//                let url = '';
//                if (gradeCode) {
//                    url = `/Admin/GetStudentsByGrade?gradeCode=${encodeURIComponent(gradeCode)}`;
//                } else if (grade && stream) {
//                    url = `/Admin/GetStudentsByGrade?grade=${encodeURIComponent(grade)}&stream=${encodeURIComponent(stream)}`;
//                } else {
//                    console.error('Missing required parameters for loading students');
//                    $('#studentList').html('<div class="alert alert-warning">Invalid grade information</div>');
//                    return;
//                }

//                console.log('Making AJAX request to:', url);

//                // Add the partial view parameter
//                if (usePartialView) {
//                    url += '&usePartialView=true';

//                    $.ajax({
//                        url: url,
//                        type: 'GET',
//                        success: function(data) {
//                            console.log('AJAX successful, updating student list with received HTML');
//                            $('#studentList').html(data);

//                            // Initialize any event handlers needed for the loaded content
//                            initializeStudentListHandlers();

//                            // Update the selected count if in modal context
//                            updateSelectedCount();
//                        },
//                        error: function(jqXHR, textStatus, errorThrown) {
//                            console.error('Error loading students:', textStatus, errorThrown);
//                            console.error('Response:', jqXHR.responseText);
//                            $('#studentList').html(`
//                                <div class="alert alert-danger">
//                                    <strong>Error loading students:</strong> ${textStatus}<br>
//                                    ${errorThrown || ''}
//                                </div>
//                            `);
//                        }
//                    });
//                }
//            }

//            // Helper function to initialize event handlers after loading student list
//            function initializeStudentListHandlers() {
//                // Reattach any event handlers needed for the student list content
//                $('#studentSearch').on('keyup', function() {
//                    const searchTerm = $(this).val().toLowerCase();
//                    $('.student-item').each(function() {
//                        const studentText = $(this).text().toLowerCase();
//                        $(this).toggle(studentText.indexOf(searchTerm) > -1);
//                    });
//                });
//            }

//            // Auto detect day of week from start date
//            $('#StartDate').change(updateDayOfWeek);

//            // Initialize day of week on page load
//            updateDayOfWeek();

//            // Function to update day of week display when start date changes
//            function updateDayOfWeek() {
//                const $startDateInput = $('#StartDate');
//                const $dayOfWeekDisplay = $('#dayOfWeekDisplay');
//                const $dayOfWeekInput = $('#detectedDayOfWeek');

//                if ($startDateInput.length && $startDateInput.val()) {
//                    const date = new Date($startDateInput.val());
//                    const daysOfWeek = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
//                    const dayName = daysOfWeek[date.getDay()];

//                    if ($dayOfWeekDisplay.length) {
//                        $dayOfWeekDisplay.text(dayName);
//                    }

//                    if ($dayOfWeekInput.length) {
//                        $dayOfWeekInput.val(dayName);
//                    }
//                }
//            }

//            // Preview Schedule button
//            $('#previewSchedule').click(function() {
//                console.log('Preview schedule clicked');

//                const startDate = $('#StartDate').val();
//                const endDate = $('#EndDate').val();
//                const classTime = $('#ClassTime').val();

//                console.log('Schedule values:', startDate, endDate, classTime);

//                if (!startDate || !endDate || !classTime) {
//                    alert('Please select start date, end date and class time');
//                    return;
//                }

//                // Create date calculation
//                const start = new Date(startDate);
//                const end = new Date(endDate);

//                // Check if end date is after start date
//                if (end < start) {
//                    alert('End date must be after start date');
//                    return;
//                }

//                // Calculate number of weeks
//                const diffTime = Math.abs(end - start);
//                const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));
//                const weeks = Math.ceil(diffDays / 7);

//                const timeParts = classTime.split(':');
//                const hours = parseInt(timeParts[0]);
//                const minutes = parseInt(timeParts[1]);

//                // Set the time
//                start.setHours(hours, minutes, 0, 0);
//                const dayOfWeek = start.getDay(); // 0-6 (Sunday-Saturday)

//                console.log('First class will be on:', start);
//                console.log('Day of week:', dayOfWeek);
//                console.log('Total weeks:', weeks);

//                // Generate weekly classes
//                let html = '';
//                for (let i = 0; i < weeks; i++) {
//                    const weekDate = new Date(start);
//                    weekDate.setDate(start.getDate() + (i * 7)); // Add 7 days for each week

//                    html += `
//                    <tr>
//                        <td>Week ${i + 1}</td>
//                        <td>${weekDate.toDateString()}</td>
//                        <td>${weekDate.toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'})}</td>
//                    </tr>`;
//                }

//                $('#previewTable tbody').html(html);
//                $('#schedulePreview').show();

//                console.log('Preview table updated with ' + weeks + ' weeks');

//                // Store the day of week in a hidden field
//                $('#DayOfWeek').val(dayOfWeek);
//            });

//            // Teacher search function
//            function searchTeachers() {
//                const $searchInput = $('#teacherSearch');
//                const $resultsContainer = $('#teacherSearchResults');

//                if (!$searchInput.length || !$searchInput.val() || $searchInput.val().length < 2) {
//                    $resultsContainer.html('<p>Please enter at least 2 characters</p>');
//                    return;
//                }

//                $resultsContainer.html('<div class="loading">Searching...</div>');

//                // Use jQuery's AJAX instead of fetch
//                $.ajax({
//                    url: `/Admin/SearchTeachers?term=${encodeURIComponent($searchInput.val())}`,
//                    type: 'GET',
//                    dataType: 'json',
//                    success: function(data) {
//                        if (!data.length) {
//                            $resultsContainer.html('<p>No teachers found</p>');
//                        } else {
//                            let html = '<ul style="list-style: none; padding: 0;">';
//                            $.each(data, function(index, teacher) {
//                                html += `<li style="padding: 8px; margin: 4px 0; border: 1px solid #ddd; cursor: pointer;"
//                                       class="teacher-result" data-id="${teacher.id}" data-name="${teacher.name}">
//                                       ${teacher.name} (${teacher.id})</li>`;
//                            });
//                            html += '</ul>';
//                            $resultsContainer.html(html);

//                            // Attach click handler to results
//                            $('.teacher-result').on('click', function() {
//                                const id = $(this).data('id');
//                                const name = $(this).data('name');
//                                selectTeacher(id, name);
//                            });
//                        }
//                    },
//                    error: function(xhr, status, error) {
//                        console.error('Error searching teachers:', error);
//                        $resultsContainer.html('<p>Error searching teachers</p>');
//                    }
//                });
//            }

//            // Function to select a teacher from search results
//            function selectTeacher(id, name) {
//                const $teacherIdInput = $('#selectedTeacherId');
//                const $selectedTeacherInfo = $('#selectedTeacherInfo');
//                const $selectedTeacherName = $('#selectedTeacherName');
//                const $selectedTeacherIdDisplay = $('#selectedTeacherId_display');

//                if ($teacherIdInput.length) {
//                    $teacherIdInput.val(id);
//                }

//                if ($selectedTeacherInfo.length && $selectedTeacherName.length && $selectedTeacherIdDisplay.length) {
//                    $selectedTeacherName.text(name);
//                    $selectedTeacherIdDisplay.text(` (${id})`);
//                    $selectedTeacherInfo.show();
//                }

//                // Clear search results after selection
//                $('#teacherSearchResults').empty();
//                $('#teacherSearch').val('');
//            }

//            // Initialize all event handlers on document ready
//            function initializeEventHandlers() {
//                console.log('Initializing event handlers');

//                // Re-bind the GradeCode change handler
//                $('#GradeCode').off('change').on('change', function() {
//                    console.log('GradeCode changed:', $(this).val());
//                    const gradeCode = $(this).val().trim();
//                    if (gradeCode && gradeCode.length >= 2) {
//                        console.log('Loading students for grade code:', gradeCode);
//                        loadStudentsByGradeAndStream(null, null, gradeCode, true);
//                    } else {
//                        console.log('Clearing student list - invalid grade code');
//                        $('#studentList').html('');
//                    }
//                });

//                // For initial page load, if grade code already has a value, trigger the change event
//                if ($('#GradeCode').length && $('#GradeCode').val().trim().length >= 2) {
//                    console.log('Grade code found on page load, triggering change event');
//                    $('#GradeCode').trigger('change');
//                }
//            }

//            // Call initialization
//            initializeEventHandlers();

//            // Check if we're on the AddStudentsToClass page
//            if ($('#addStudentsForm').length) {
//                initializeAddStudentsPage();
//            }

//            function initializeAddStudentsPage() {
//                console.log('Initializing Add Classes page');

//                // Handle grade code change to load students
//                $('#GradeCode').on('change', function() {
//                    const gradeCode = $(this).val().trim();
//                    if (gradeCode && gradeCode.length >= 2) {
//                        // Use the helper function from adminScript.js to load students
//                        window.loadStudentsByGradeAndStream(null, null, gradeCode, true);
//                        $('#selectedCount').text('0 students selected');
//                    } else {
//                        $('#studentList').html('').hide();
//                        $('#gradePrompt').show();
//                    }
//                });

//                // Handle select/deselect all buttons
//                $('#selectAll').on('click', function() {
//                    $('.student-checkbox').prop('checked', true);
//                    updateSelectedCount();
//                });

//                $('#deselectAll').on('click', function() {
//                    $('.student-checkbox').prop('checked', false);
//                    updateSelectedCount();
//                });

//                // Update count when checkboxes are clicked
//                $(document).on('change', '.student-checkbox', function() {
//                    updateSelectedCount();
//                });

//                function updateSelectedCount() {
//                    const selectedCount = $('.student-checkbox:checked').length;
//                    $('#selectedCount').text(selectedCount + ' students selected');
//                }

//                // If grade code is already filled on page load, trigger change event
//                if ($('#GradeCode').val().trim().length >= 2) {
//                    $('#GradeCode').trigger('change');
//                }
//            }

//    // Add this to your existing code that checks for specific pages
//    if ($('#addClassroomForm').length) {
//        initializeAddClassesPage();
//    }
//});
//});

//// Initialize the student registration form functionality
//function initializeStudentRegistrationForm() {
//    console.log('Initializing student registration form');

//    // Function to calculate grade based on age
//    function calculateGrade(age) {
//        // Convert to number to ensure proper calculation
//        age = parseInt(age);

//        // Simple formula: Grade = Age - 6 (maps age 13 to grade 7, etc.)
//        let grade = age - 6;

//        // Ensure grade is within valid range (7-12)
//        if (grade < 7) grade = 7;
//        if (grade > 12) grade = 12;

//        return grade;
//    }

//    // Update grade when age changes
//    $('#ageInput').on('change input', function() {
//        const age = $(this).val();
//        if (age) {
//            const grade = calculateGrade(age);
//            $('#gradeInput').val(grade);
//            console.log(`Age changed to ${age}, calculated grade: ${grade}`);
//        }
//    });

//    // Trigger the calculation on page load
//    if ($('#ageInput').length && $('#ageInput').val()) {
//        $('#ageInput').trigger('change');
//    } else {
//        // Set a default grade if no age is set
//        $('#gradeInput').val(7);
//    }
//}

//// Check if we're on the student registration page
//if ($('#ageInput').length && $('#gradeInput').length) {
//    initializeStudentRegistrationForm();
//}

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
    $('#ageInput').on('input change', function() {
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

// Add Students to Classroom Page
function initAddStudentsPage() {
    if (!$('#addStudentsForm').length) return;

    bindGradeCodeChange('#GradeCode', gradeCode => {
        loadStudentsByGradeAndStream(null, null, gradeCode, true);
        $('#selectedCount').text('0 students selected');
    });

    $('#selectAll').on('click', () => {
        $('.student-checkbox').prop('checked', true).trigger('change');
    });
    $('#deselectAll').on('click', () => {
        $('.student-checkbox').prop('checked', false).trigger('change');
    });

    $(document).on('change', '.student-checkbox', () => {
        $('#selectedCount').text($('.student-checkbox:checked').length + ' students selected');
    });

    if ($('#GradeCode').val().trim().length >= 2) {
        $('#GradeCode').trigger('change');
    }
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
            $(this).toggle($(this).text().toLowerCase().includes(searchTerm));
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

    // Export CSV
    $('#exportClassrooms').on('click', function () {
        const csv = [];
        $('.classroom-table tr:visible').each(function () {
            const row = [];
            $(this).find('td, th').each(function () {
                let text = $(this).text().replace(/,/g, ' ').replace(/\n/g, ' ');
                row.push('"' + text + '"');
            });
            csv.push(row.join(','));
        });
        const blob = new Blob([csv.join('\n')], { type: 'text/csv' });
        const link = document.createElement('a');
        link.href = URL.createObjectURL(blob);
        link.download = 'classrooms.csv';
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
    });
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
            $results.html('<p>Please enter at least 2 characters</p>');
            return;
        }

        $results.html('<div class="loading">Searching...</div>');

        $.ajax({
            url: `/Admin/SearchTeachers?term=${encodeURIComponent($input.val())}`,
            type: 'GET',
            dataType: 'json',
            success: function (data) {
                if (!data.length) {
                    $results.html('<p>No teachers found</p>');
                } else {
                    let html = '<ul style="list-style:none;padding:0">';
                    $.each(data, function (_, t) {
                        html += `<li class="teacher-result" data-id="${t.id}" data-name="${t.name}"
                                    style="padding:8px;margin:4px 0;border:1px solid #ddd;cursor:pointer;">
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
                $results.html('<p>Error searching teachers</p>');
            }
        });
    }
}

// ==================== Main Entry ====================
$(function () {
    console.log("Admin features initialising...");

    // Shared bindings
    bindStudentSearch('#studentSearch', '.student-item');

    // Page-specific
    initStudentRegistration();
    initSignUpStudentPage();
    initAddStudentsPage();
    initClassroomPage();
    initTeacherSearch();
});
