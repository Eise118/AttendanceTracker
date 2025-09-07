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

// Initialize classroom details page functionality
function initClassroomDetailsPage() {
    console.log('Initializing classroom details page');

    // Toggle students list
    $('#toggleStudentsList').on('click', function () {
        $('#studentsList').slideToggle();
        $(this).find('i').toggleClass('fa-chevron-down fa-chevron-up');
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

    // Delete schedule functionality
    $('.delete-schedule').on('click', function () {
        const scheduleId = $(this).data('id');
        const classroomId = $(this).data('classroom-id');

        // Store for form submission
        $('#deleteScheduleModal').data('schedule-id', scheduleId);
        $('#deleteScheduleModal').data('classroom-id', classroomId);
    });

    // Confirm delete button
    $('#confirmDeleteScheduleBtn').on('click', function () {
        const scheduleId = $('#deleteScheduleModal').data('schedule-id');
        const classroomId = $('#deleteScheduleModal').data('classroom-id');
        const reason = $('#cancellationReason').val();

        // Create form
        const form = $('<form>')
            .attr('method', 'post')
            .attr('action', '/Admin/DeleteClassSchedule')
            .append($('<input>').attr({ type: 'hidden', name: 'id', value: scheduleId }))
            .append($('<input>').attr({ type: 'hidden', name: 'classroomId', value: classroomId }))
            .append($('<input>').attr({ type: 'hidden', name: 'cancellationReason', value: reason }));

        // Append to body and submit
        $('body').append(form);
        form[0].submit();
    });
}

// User Management Functions
function loadUserData(role) {
    $.ajax({
        url: '/Admin/GetUsersList',
        type: 'GET',
        data: { role: role },
        success: function (data) {
            populateUserTable(data, role);
        },
        error: function (xhr, status, error) {
            showErrorMessage('Error loading ' + role + ' data: ' + error);
        }
    });
}

function populateUserTable(users, role) {
    if (!users || users.length === 0) {
        $(`#${role}sTableBody`).html(`<tr><td colspan="6" class="text-center">No ${role}s found</td></tr>`);
        return;
    }

    let html = '';

    users.forEach(function (user) {
        const statusClass = user.status === 'Active' ? 'status-active' : 'status-inactive';

        html += `<tr>
            <td>${user.id}</td>
            <td>${user.name}</td>
            <td>${user.email}</td>`;

        // Add role-specific columns
        if (role === 'student') {
            html += `<td>${user.grade}${user.stream}</td>`;
        } else if (role === 'teacher') {
            html += `<td>${user.department || 'Not assigned'}</td>`;
        }

        html += `<td><span class="status-badge ${statusClass}">${user.status}</span></td>
            <td class="admin-btn-group">
                <a href="/Admin/UserDetails?id=${user.id}&role=${role}" class="admin-btn admin-btn-info">
                    <i class="fas fa-eye"></i>
                </a>
                <a href="/Admin/EditUser?id=${user.id}&role=${role}" class="admin-btn admin-btn-primary">
                    <i class="fas fa-edit"></i>
                </a>
            </td>
        </tr>`;
    });

    $(`#${role}sTableBody`).html(html);
}

function filterTable(tableId, searchTerm) {
    const searchTermLower = searchTerm.toLowerCase();

    $(`#${tableId} tbody tr`).each(function () {
        const rowText = $(this).text().toLowerCase();
        $(this).toggle(rowText.indexOf(searchTermLower) > -1);
    });
}

// Initialize users tab functionality
function initUserTabs() {
    // Load data when tab is shown
    $('#userTabs button').on('click', function (e) {
        const role = $(this).attr('id').split('-')[0]; // Extract 'students', 'teachers', 'admins'
        if (role) {
            loadUserData(role.substring(0, role.length - 1)); // Remove 's' to get 'student', 'teacher', 'admin'
        }
    });

    // Search functionality for each tab
    $('#studentSearch, #teacherSearch, #adminSearch').on('input', function () {
        const role = $(this).attr('id').replace('Search', ''); // Extract 'student', 'teacher', 'admin'
        filterTable(`${role}sTable`, $(this).val());
    });

    // Load initial data for the active tab
    const activeTabId = $('#userTabs button.active').attr('id');
    if (activeTabId) {
        const role = activeTabId.split('-')[0];
        loadUserData(role.substring(0, role.length - 1));
    }
}

// Show error message
function showErrorMessage(message) {
    const alertHtml = `
        <div class="alert alert-danger alert-dismissible fade show" role="alert">
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
        </div>
    `;

    $('#alertContainer').html(alertHtml);
}

// User Management Module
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

// UserList module - handles functionality for the UserList.cshtml page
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

// Session management
function initSessionManagement() {
    
    // Clear saved filters when "Clear" button is clicked
    $('.clear-filters-btn').on('click', function() {
        localStorage.removeItem('sessionFilters');
    });
    
}

// Session management page initialization
function initSessionManagePage() {
    console.log("Initializing session management page...");
    
    // Time editing functionality
    $('.edit-time-btn').on('click', function() {
        $('.time-display').hide();
        $('.time-edit').show();
    });
    
    $('.cancel-time-edit').on('click', function(e) {
        e.preventDefault();
        $('.time-edit').hide();
        $('.time-display').show();
    });
    
    // Toggle cancellation section
    $('#cancelSessionToggle').on('change', function() {
        if ($(this).is(':checked')) {
            $('#cancellationSection').removeClass('d-none');
        } else {
            $('#cancellationSection').addClass('d-none');
        }
    });
}

// Execute when document is ready
$(function() {
    console.log("Admin features initialising...");

    // Shared bindings
    bindStudentSearch('#studentSearch', '.student-item');

    // Page-specific initializations
    initStudentRegistration();
    initSignUpStudentPage();
    initAddStudentsPage();
    initClassroomPage();
    initTeacherSearch();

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
});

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
            alert('Class duration must be at least 30 minutes');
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
        form.addEventListener('submit', function(e) {
            if (!validateTimes()) {
                e.preventDefault();
            }
        });
    }
}

// Initialize time editing for session management
function initSessionEdit() {
    // Time editing functionality for session management
    $('.edit-time-btn').on('click', function() {
        $('.time-display').hide();
        $('.time-edit').show();
    });
    
    $('.cancel-time-edit').on('click', function(e) {
        e.preventDefault();
        $('.time-edit').hide();
        $('.time-display').show();
    });
    
    // Toggle cancellation section
    $('#cancelSessionToggle').on('change', function() {
        if ($(this).is(':checked')) {
            $('#cancellationSection').removeClass('d-none');
        } else {
            $('#cancellationSection').addClass('d-none');
        }
    });
}

