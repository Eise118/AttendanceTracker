document.addEventListener('DOMContentLoaded', function () {
    console.log('Custom feature loaded');

    // Example function
    function initializeFeature() {
        // Feature initialization code
    }

    $(document).ready(function() {
        console.log('Support script loaded');
        
        // Grade and stream selection handler
        $('#gradeSelect, #streamSelect').on('change', function() {
            const grade = $('#gradeSelect').val();
            const stream = $('#streamSelect').val();
            
            if (grade && stream) {
                const gradeCode = grade + stream;
                $('#gradeCodeInput').val(gradeCode);
                
                // Load students based on grade and stream
                loadStudentsByGradeAndStream(grade, stream);
            }
        });
        
        // Teacher search
        $('#searchTeacherBtn').on('click', function() {
            searchTeachers();
        });
        
        $('#teacherSearch').on('keypress', function(e) {
            if (e.which === 13) { // Enter key
                e.preventDefault();
                searchTeachers();
            }
        });
        
        // Select/deselect all students
        $('#selectAll').on('click', function() {
            $('.student-checkbox').prop('checked', true);
        });
        
        $('#deselectAll').on('click', function() {
            $('.student-checkbox').prop('checked', false);
        });
        
        // Student search filter
        $(document).on('keyup', '#studentSearch', function() {
            const searchTerm = $(this).val().toLowerCase();
            $('.student-item').each(function() {
                const studentText = $(this).text().toLowerCase();
                $(this).toggle(studentText.indexOf(searchTerm) > -1);
            });
        });
        
        // Functions
        function loadStudentsByGradeAndStream(grade, stream) {
            $('#studentList').html('<div class="loading">Loading students...</div>');
            $('#studentList').show();
            $('#gradePrompt').hide();
            
            $.getJSON(`/Admin/GetStudentsByGrade?grade=${grade}&stream=${stream}`)
                .done(function(data) {
                    displayStudents(data);
                })
                .fail(function(jqXHR, textStatus, errorThrown) {
                    console.error('Error loading students:', textStatus, errorThrown);
                    $('#studentList').html(`<div class="alert alert-danger">Error: ${textStatus}</div>`);
                });
        }
        
        function displayStudents(students) {
            if (!students || students.length === 0) {
                $('#studentList').html('<div class="alert alert-info">No students found for this grade and stream</div>');
                return;
            }
            
            let html = `
                <div class="mb-3">
                    <input type="text" id="studentSearch" class="form-control" placeholder="Search students...">
                </div>
                <div class="student-items">
            `;
            
            students.forEach(function(student) {
                const enrollmentDate = student.enrollmentDate ? new Date(student.enrollmentDate).toLocaleDateString() : 'N/A';
                
                html += `
                    <div class="student-item">
                        <div class="form-check">
                            <input type="checkbox" name="SelectedStudentIds" value="${student.id}" 
                                   id="student_${student.id}" class="form-check-input student-checkbox">
                            <label for="student_${student.id}" class="form-check-label">
                                <strong>${student.name}</strong>
                                <small>${student.email || ''} | Enrolled: ${enrollmentDate}</small>
                            </label>
                        </div>
                    </div>
                `;
            });
            
            html += '</div>';
            $('#studentList').html(html);
        }
        
        function searchTeachers() {
            const searchTerm = $('#teacherSearch').val().trim();
            
            if (searchTerm.length < 2) {
                alert('Please enter at least 2 characters to search');
                return;
            }
            
            $('#teacherSearchResults').html('<div class="loading">Searching...</div>');
            
            $.getJSON(`/Admin/SearchTeachers?term=${encodeURIComponent(searchTerm)}`)
                .done(function(data) {
                    if (data && data.length > 0) {
                        let html = '';
                        data.forEach(function(teacher) {
                            html += `<div class="search-result-item" data-id="${teacher.id}" data-name="${teacher.name}">${teacher.name} (ID: ${teacher.id})</div>`;
                        });
                        
                        $('#teacherSearchResults').html(html);
                        
                        $('.search-result-item').click(function() {
                            const id = $(this).data('id');
                            const name = $(this).data('name');
                            
                            $('#selectedTeacherId').val(id);
                            $('#selectedTeacherInfo').html(`Selected: <strong>${name}</strong>`).show();
                            $('#teacherSearchResults').html('');
                            $('#teacherSearch').val('');
                        });
                    } else {
                        $('#teacherSearchResults').html('<div style="color: red;">No matching teachers found</div>');
                    }
                })
                .fail(function(jqXHR, textStatus, errorThrown) {
                    console.error('Error searching teachers:', textStatus, errorThrown);
                    $('#teacherSearchResults').html('<div style="color: red;">Error searching for teachers</div>');
                });
        });
        
        // Auto detect day of week from start date
        $('#StartDate').change(function() {
            updateDayOfWeek();
        });
        
        // Initialize day of week on page load
        updateDayOfWeek();
        
        // Function to update day of week based on selected date
        function updateDayOfWeek() {
            const startDate = $('#StartDate').val();
            
            if (startDate) {
                const date = new Date(startDate);
                const dayOfWeek = date.getDay(); // 0 = Sunday, 1 = Monday, etc.
                const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
                
                // Update the hidden input with the numeric day of week (for form submission)
                $('#detectedDayOfWeek').val(dayOfWeek);
                
                // Update the display
                $('#dayOfWeekDisplay').text(dayNames[dayOfWeek]);
                
                console.log('Detected day of week:', dayNames[dayOfWeek]);
            }
        }
        
        // Preview Schedule button
        $('#previewSchedule').click(function() {
            console.log('Preview schedule clicked');
            
            const startDate = $('#StartDate').val();
            const classTime = $('#ClassTime').val();
            
            console.log('Schedule values:', startDate, classTime);
            
            if (!startDate || !classTime) {
                alert('Please select start date and class time');
                return;
            }
            
            // Create date calculation
            const start = new Date(startDate);
            const timeParts = classTime.split(':');
            const hours = parseInt(timeParts[0]);
            const minutes = parseInt(timeParts[1]);
            
            // Set the time
            start.setHours(hours, minutes, 0, 0);
            
            // No need to adjust day of week - we use the exact date provided
            console.log('First class will be on:', start);
            
            // Generate 14 weeks of classes on the same day of week
            let html = '';
            for (let i = 0; i < 14; i++) {
                const weekDate = new Date(start);
                weekDate.setDate(start.getDate() + (i * 7)); // Add 7 days for each week
                
                html += `
                <tr>
                    <td>Week ${i + 1}</td>
                    <td>${weekDate.toDateString()}</td>
                    <td>${weekDate.toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'})}</td>
                </tr>`;
            }
            
            $('#previewTable tbody').html(html);
            $('#schedulePreview').show();
            
            console.log('Preview table updated with 14 weeks');
        });
    });

    // Call your function
    initializeFeature();
});