document.addEventListener('DOMContentLoaded', function () {

    console.log('Teacher features loaded');

    $(document).ready(function() {
        console.log('Teacher script loaded');
        
        // Attendance management features could go here
        // Class management features could go here
        
        // For now, this is a placeholder for teacher-specific functionality
    });
});



$(document).ready(function() {
    console.log('Teacher features loaded');
    
    // Attendance management
    $('#attendanceDate').on('change', function() {
        loadClassAttendance();
    });
    
    $('#classSelector').on('change', function() {
        loadClassAttendance();
    });
    
    // Mark all buttons
    $('#markAllPresent').on('click', function() {
        $('.attendance-status-select').val('Present');
    });
    
    $('#markAllAbsent').on('click', function() {
        $('.attendance-status-select').val('Absent');
    });
    
    // Save attendance
    $('#saveAttendance').on('click', function() {
        $(this).prop('disabled', true).text('Saving...');
        
        const attendanceData = [];
        $('.student-attendance-row').each(function() {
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
            success: function(response) {
                $('#saveAttendance').prop('disabled', false).text('Save Attendance');
                showSuccessMessage('Attendance saved successfully!');
            },
            error: function(error) {
                $('#saveAttendance').prop('disabled', false).text('Save Attendance');
                showErrorMessage('Error saving attendance. Please try again.');
                console.error('Error saving attendance:', error);
            }
        });
    });
    
    function loadClassAttendance() {
        const classId = $('#classSelector').val();
        const date = $('#attendanceDate').val();
        
        if (!classId || !date) return;
        
        $('#attendanceTable').html('<tr><td colspan="4" class="text-center">Loading...</td></tr>');
        
        $.ajax({
            url: `/Teacher/GetClassAttendance?classId=${classId}&date=${date}`,
            type: 'GET',
            success: function(data) {
                displayAttendanceTable(data);
            },
            error: function(error) {
                $('#attendanceTable').html('<tr><td colspan="4" class="text-center text-danger">Error loading attendance data</td></tr>');
                console.error('Error loading attendance:', error);
            }
        });
    }
    
    function displayAttendanceTable(data) {
        if (!data || data.length === 0) {
            $('#attendanceTable').html('<tr><td colspan="4" class="text-center">No students found for this class</td></tr>');
            return;
        }
        
        let html = '';
        $.each(data, function(index, student) {
            html += `
                <tr class="student-attendance-row" data-student-id="${student.id}">
                    <td>${student.id}</td>
                    <td>${student.name}</td>
                    <td>
                        <select class="form-control attendance-status-select">
                            <option value="Present" ${student.status === 'Present' ? 'selected' : ''}>Present</option>
                            <option value="Absent" ${student.status === 'Absent' ? 'selected' : ''}>Absent</option>
                            <option value="Late" ${student.status === 'Late' ? 'selected' : ''}>Late</option>
                            <option value="Excused" ${student.status === 'Excused' ? 'selected' : ''}>Excused</option>
                        </select>
                    </td>
                    <td>
                        <input type="text" class="form-control attendance-notes" value="${student.notes || ''}">
                    </td>
                </tr>
            `;
        });
        
        $('#attendanceTable').html(html);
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
        setTimeout(function() {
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