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

// SessionAttendance page functionality
function initSessionAttendance(sessionData) {
    if (sessionData.hasActiveCode && !sessionData.isCodeExpired) {
        var expiryTime = new Date(sessionData.codeExpirationTime);
        updateTimer();
        var timerInterval = setInterval(updateTimer, 1000);
    }
    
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
    
    // Generate attendance code
    $('#generateCodeBtn').click(function() {
        var sessionId = $(this).data('session-id');
        
        $.ajax({
            url: '/Teacher/GenerateAttendanceCode',
            type: 'POST',
            data: { sessionId: sessionId },
            beforeSend: function() {
                $('#generateCodeBtn').prop('disabled', true).html('<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Generating...');
            },
            success: function(response) {
                if (response.success) {
                    // Update the UI with the new code
                    var codeHtml = `
                        <p>Students can use this code to mark themselves as present:</p>
                        <div class="code-display" id="codeDisplay">${response.code}</div>
                        <div class="code-expiry">
                            Code expires in <span id="timer"></span>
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
            error: function() {
                alert('An error occurred while generating the code.');
                $('#generateCodeBtn').prop('disabled', false).html('<i class="fas fa-key me-2"></i>Generate Attendance Code');
            }
        });
    });
    
    // Real-time attendance status update
    $('.attendance-status, .attendance-remarks').change(function() {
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
            beforeSend: function() {
                $('#loadingOverlay').fadeIn(100);
            },
            success: function(response) {
                if (response.success) {
                    // Visual indicator of success
                    $row.addClass('table-success');
                    setTimeout(function() {
                        $row.removeClass('table-success');
                    }, 1500);
                } else {
                    alert('Error updating attendance: ' + response.message);
                }
            },
            error: function() {
                alert('An error occurred while updating attendance.');
            },
            complete: function() {
                $('#loadingOverlay').fadeOut(100);
            }
        });
    });
    
    // Mark all as present button
    $('#markAllPresentBtn').click(function() {
        $('.attendance-status').val('Present').trigger('change');
    });
}