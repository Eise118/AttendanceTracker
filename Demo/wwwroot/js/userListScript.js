$(document).ready(function () {
    // Store role to be used in API calls
    const config = window.userListConfig;
    const role = config.role;

    // Initial load
    loadUserData();

    // Search functionality
    $('#userSearch').on('input', filterUsers);

    // Filter changes - student specific
    if (config.isStudent) {
        $('#termFilter, #classroomFilter').on('change', loadUserData);
    }

    // Filter changes - teacher specific
    if (config.isTeacher) {
        $('#departmentFilter').on('change', loadUserData);
    }

    // Reset filters
    $('#resetFilters').on('click', function () {
        if (config.isStudent) {
            $('#termFilter').val('');
            $('#classroomFilter').val('');
        }
        if (config.isTeacher) {
            $('#departmentFilter').val('');
        }
        $('#userSearch').val('');
        loadUserData();
    });

    // Function to load user data based on filters
    function loadUserData() {
        // Show loading spinner
        $('#usersTableBody').html(`
            <tr>
                <td colspan="6" class="text-center py-3">
                    <div class="spinner-border text-primary" role="status"></div>
                    <p class="mt-2">Loading ${role} data...</p>
                </td>
            </tr>
        `);

        // Get filter values
        const filters = { role: role };
        if (config.isStudent) {
            filters.termId = $('#termFilter').val();
            filters.classroomId = $('#classroomFilter').val();
        }
        if (config.isTeacher) {
            filters.department = $('#departmentFilter').val();
        }

        // Make the AJAX request
        $.ajax({
            url: '/Admin/GetUsersList',
            type: 'GET',
            data: filters,
            success: function (data) {
                displayUserData(data);

                // Apply search filter if there's any search text
                if ($('#userSearch').val().trim()) filterUsers();
            },
            error: function (xhr, status, error) {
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
    }

    // Function to display user data
    function displayUserData(users) {
        if (!users || users.length === 0) {
            $('#usersTableBody').html(`
                <tr>
                    <td colspan="6" class="text-center py-3">
                        No ${role}s found
                    </td>
                </tr>
            `);

            return;
        }

        let html = '';
        users.forEach(user => {
            const statusClass = user.status === 'Active' ? 'status-active' : 'status-inactive';
            html += `
            <tr>
                <td>${user.id}</td>
                <td>${user.name}</td>
                <td>${user.email}</td>
            `;

            if (config.isStudent) {
                html += `<td>${user.grade || ''}${user.stream || ''}</td>`;
            }
            if (config.isTeacher) {
                html += `<td>${user.department || 'Not assigned'}</td>`;
            }

            html += `
                <td><span class="status-badge ${statusClass}">${user.status}</span></td>
                <td>
                    <div class="admin-btn-group">

                        <button type="button"
                                class="admin-btn admin-btn-info"
                                data-get="/Admin/UserDetails?id=${user.id}&role=${role}">
                            <i class="fas fa-eye"></i>
                        </button>
                        
                        <button type="button"
                                class="admin-btn admin-btn-primary"
                                data-get="/Admin/EditUser?id=${user.id}&role=${role}">
                            <i class="fas fa-edit"></i>
                        </button>

                        <button type="button"
                                class="admin-btn admin-btn-delete"
                                data-post="/Admin/DeleteUser?id=${user.id}&role=${role}">
                            <i class="fas fa-trash"></i>
                        </button>
                    </div>
                </td>
            </tr>`;
        });

        $('#usersTableBody').html(html);
    }

    // Search filter
    function filterUsers() {
        const searchTerm = $('#userSearch').val().toLowerCase();
        const rows = $('#usersTable tbody tr');
        rows.hide().filter(function () {
            return $(this).text().toLowerCase().includes(searchTerm);
        }).show();

        // Show "no results" message
        if ($('#usersTable tbody tr:visible').length === 0) {
            $('#usersTableBody').append(`
                <tr class="no-results-row">
                    <td colspan="6" class="text-center py-3">
                        No matching ${role}s found
                    </td>
                </tr>
            `);
        } else {
            $('#usersTable tbody tr.no-results-row').remove();
        }
    }
});