document.addEventListener('DOMContentLoaded', function () {
    $(document).ready(function() {
        console.log('Student features loaded');
        
        // Attendance code formatting and validation
        $('#AttendanceCode').on('input', function() {
            // Convert to uppercase
            $(this).val($(this).val().toUpperCase());
            
            // Remove non-alphanumeric characters
            $(this).val($(this).val().replace(/[^A-Z0-9]/g, ''));
            
            // Limit to 6 characters
            if ($(this).val().length > 6) {
                $(this).val($(this).val().substring(0, 6));
            }
        });
        
        // Attendance marking features
        $('#markAttendanceForm').on('submit', function(e) {
            const status = $('input[name="status"]:checked').val();
            if (!status) {
                e.preventDefault();
                alert('Please select an attendance status');
                return false;
            }
            
            // If absence reason is required for certain statuses
            if ((status === 'Absent' || status === 'Late') && $('#reason').val().trim() === '') {
                e.preventDefault();
                alert('Please provide a reason for your ' + status.toLowerCase() + ' status');
                return false;
            }
            
            return true;
        });
        
        // Attendance history filter
        $('#filterStatus').on('change', function() {
            const filterValue = $(this).val();
            
            if (filterValue === 'all') {
                $('.attendance-record').show();
            } else {
                $('.attendance-record').hide();
                $(`.attendance-record[data-status="${filterValue}"]`).show();
            }
        });

        // Calendar view for attendance history
        if ($('#attendanceCalendar').length) {
            initializeAttendanceCalendar();
        }

        // Toggle reason field based on status
        $('input[name="status"]').on('change', function() {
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

        function initializeAttendanceCalendar() {
            // This would be a more complex implementation using a jQuery calendar plugin
            console.log('Calendar view initialized');
            
            // Example implementation with a hypothetical calendar plugin:
            // $('#attendanceCalendar').calendar({
            //     events: attendanceEvents,
            //     onDayClick: function(date) {
            //         showAttendanceDetails(date);
            //     }
            // });
        }
    });
});