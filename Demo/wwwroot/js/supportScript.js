document.addEventListener('DOMContentLoaded', function () {
    console.log('Custom feature loaded');

    // Example function
    function initializeFeature() {
        // Feature initialization code
    }

    $(document).ready(function () {
        console.log('supportScript loaded');
        
        // Handle course selection change
        $('#CourseId').change(function() {
            const courseId = $(this).val();
            console.log('Course selected:', courseId);
            
            if (courseId) {
                // Show loading
                $('#studentList').show();
                $('#coursePrompt').hide();
                
                // Get students via AJAX
                $.getJSON(`/Admin/GetStudentsByCourse?courseId=${courseId}`)
                    .done(function(data) {
                        console.log('Students received:', data);
                        console.log('Number of students:', data.length);
                        
                        if (data && data.length > 0) {
                            // Build the HTML properly
                            let html = '<div><input type="text" id="studentSearch" placeholder="Search students..."></div><br>';
                            
                            data.forEach(function(student, index) {
                                console.log('Processing student ' + index + ':', student);
                                
                                html += `
                                    <div class="student-item" style="margin-bottom: 10px; padding: 5px; border: 1px solid #ddd;">
                                        <input type="checkbox" name="SelectedStudentIds" value="${student.id}" id="student_${student.id}">
                                        <label for="student_${student.id}" style="margin-left: 5px;">
                                            <strong>${student.name}</strong><br>
                                            <small>${student.email}</small>
                                </label>
                            </div>`;
                            });
                            
                            console.log('Setting HTML:', html);
                            $('#studentList').html(html);
                            
                            // Add search functionality
                            $('#studentSearch').on('keyup', function() {
                                const value = $(this).val().toLowerCase();
                                $('.student-item').each(function() {
                                    const text = $(this).text().toLowerCase();
                                    if (text.includes(value)) {
                                        $(this).show();
                                    } else {
                                        $(this).hide();
                                    }
                                });
                            });
                            
                            console.log('Student list updated successfully');
                        } else {
                            $('#studentList').html('<div style="color: red;">No students found for this course.</div>');
                        }
                    })
                    .fail(function(jqXHR, textStatus, errorThrown) {
                        console.error('AJAX Error:', textStatus, errorThrown);
                        console.error('Response Text:', jqXHR.responseText);
                        $('#studentList').html('<div style="color: red;">Error loading students: ' + textStatus + '</div>');
                    });
            } else {
                $('#studentList').hide();
                $('#coursePrompt').show();
            }
        });
        
        // Select All button
        $('#selectAll').click(function() {
            console.log('Select all clicked');
            $('input[name="SelectedStudentIds"]').prop('checked', true);
        });
        
        // Deselect All button
        $('#deselectAll').click(function() {
            console.log('Deselect all clicked');
            $('input[name="SelectedStudentIds"]').prop('checked', false);
        });
        
        // Preview Schedule button
        $('#previewSchedule').click(function() {
            console.log('Preview schedule clicked');
            
            const startDate = $('#StartDate').val();
            const classTime = $('#ClassTime').val();
            const dayOfWeek = parseInt($('#DayOfWeek').val());
            
            console.log('Schedule values:', startDate, classTime, dayOfWeek);
            
            if (!startDate || !classTime) {
                alert('Please select start date and class time');
                return;
            }
            
            if (isNaN(dayOfWeek)) {
                alert('Please select day of week');
                return;
            }
            
            // Create date calculation
            const start = new Date(startDate);
            const timeParts = classTime.split(':');
            const hours = parseInt(timeParts[0]);
            const minutes = parseInt(timeParts[1]);
            
            // Set the time
            start.setHours(hours, minutes, 0, 0);
            
            // Adjust to correct day of week
            const currentDay = start.getDay();
            const daysToAdd = (dayOfWeek - currentDay + 7) % 7;
            start.setDate(start.getDate() + daysToAdd);
            
            console.log('First class will be on:', start);
            
            // Generate 14 weeks
            let html = '';
            for (let i = 0; i < 14; i++) {
                const weekDate = new Date(start);
                weekDate.setDate(start.getDate() + (i * 7));
                
                html += `
                <tr>
                    <td>Week ${i + 1}</td>
                    <td>${weekDate.toDateString()}</td>
                    <td>${weekDate.toTimeString().substring(0, 5)}</td>
                </tr>`;
            }
            
            $('#previewTable tbody').html(html);
            $('#schedulePreview').show();
            
            console.log('Preview table updated with', 14, 'weeks');
        });
    });

    // Call your function
    initializeFeature();
});