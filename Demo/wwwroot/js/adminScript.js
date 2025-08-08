document.addEventListener('DOMContentLoaded', function () {
    console.log('Admin features loaded');

    $(document).ready(function() {

        const $container = $('#qualifications-container');
        const $addButton = $('#add-qualification');

        if ($container.length && $addButton.length) {
            let qualificationCount = 1;

            $addButton.on('click', function() {
                const $newEntry = $('<div>').addClass('qualification-entry mt-2');
                $newEntry.html(`
                    <div class="d-flex">
                        <input type="text" name="QualificationItems[${qualificationCount}].Name" class="form-control" placeholder="Qualification name" required />
                        <input type="text" name="QualificationItems[${qualificationCount}].Institution" class="form-control" placeholder="Institution (optional)" />
                        <input type="number" name="QualificationItems[${qualificationCount}].Year" class="form-control" placeholder="Year (optional)" />    
                        <button type="button" class="btn btn-sm btn-danger remove-qualification">X</button>
                    </div>
                `);
                $container.append($newEntry);

                // Add event listener to the remove button
                $newEntry.find('.remove-qualification').on('click', function() {
                    $(this).closest('.qualification-entry').remove();
                });

                qualificationCount++;
            });
        }

        $('#ageInput').on('input', function () {
            const age = parseInt(this.value);
            const gradeInput = document.getElementById('gradeInput');

            if (age >= 13 && age <= 18) {
                gradeInput.value = age - 6;
            } else {
                gradeInput.value = ''; 
            }
        });
        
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
        
        // Auto detect day of week from start date
        $('#StartDate').change(updateDayOfWeek);
        
        // Initialize day of week on page load
        updateDayOfWeek();
        
        // Function to update day of week display when start date changes
        function updateDayOfWeek() {
            const $startDateInput = $('#StartDate');
            const $dayOfWeekDisplay = $('#dayOfWeekDisplay');
            const $dayOfWeekInput = $('#detectedDayOfWeek');
            
            if ($startDateInput.length && $startDateInput.val()) {
                const date = new Date($startDateInput.val());
                const daysOfWeek = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
                const dayName = daysOfWeek[date.getDay()];
                
                if ($dayOfWeekDisplay.length) {
                    $dayOfWeekDisplay.text(dayName);
                }
                
                if ($dayOfWeekInput.length) {
                    $dayOfWeekInput.val(dayName);
                }
            }
        }
        
        // Preview Schedule button
        $('#previewSchedule').click(function() {
            console.log('Preview schedule clicked');
            
            const startDate = $('#StartDate').val();
            const endDate = $('#EndDate').val();
            const classTime = $('#ClassTime').val();
            
            console.log('Schedule values:', startDate, endDate, classTime);
            
            if (!startDate || !endDate || !classTime) {
                alert('Please select start date, end date and class time');
                return;
            }
            
            // Create date calculation
            const start = new Date(startDate);
            const end = new Date(endDate);
            
            // Check if end date is after start date
            if (end < start) {
                alert('End date must be after start date');
                return;
            }
            
            // Calculate number of weeks
            const diffTime = Math.abs(end - start);
            const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));
            const weeks = Math.ceil(diffDays / 7);
            
            const timeParts = classTime.split(':');
            const hours = parseInt(timeParts[0]);
            const minutes = parseInt(timeParts[1]);
            
            // Set the time
            start.setHours(hours, minutes, 0, 0);
            const dayOfWeek = start.getDay(); // 0-6 (Sunday-Saturday)
            
            console.log('First class will be on:', start);
            console.log('Day of week:', dayOfWeek);
            console.log('Total weeks:', weeks);
            
            // Generate weekly classes
            let html = '';
            for (let i = 0; i < weeks; i++) {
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
            
            console.log('Preview table updated with ' + weeks + ' weeks');
            
            // Store the day of week in a hidden field
            $('#DayOfWeek').val(dayOfWeek);
        });
        
        // Add functionality for multiple schedules if needed
        $('#addSchedule').click(function() {
            const $scheduleContainer = $('#scheduleContainer');
            const scheduleCount = $('.schedule-item').length;
            
            const newSchedule = `
            <div class="schedule-item border p-3 mb-3">
                <h5>Schedule #${scheduleCount + 1}</h5>
                <div class="row">
                    <div class="col-md-6">
                        <div class="form-group">
                            <label>Day of Week</label>
                            <select name="Schedules[${scheduleCount}].DayOfWeek" class="form-control">
                                <option value="0">Sunday</option>
                                <option value="1">Monday</option>
                                <option value="2">Tuesday</option>
                                <option value="3">Wednesday</option>
                                <option value="4">Thursday</option>
                                <option value="5">Friday</option>
                                <option value="6">Saturday</option>
                            </select>
                        </div>
                    </div>
                    <div class="col-md-3">
                        <div class="form-group">
                            <label>Start Time</label>
                            <input type="time" name="Schedules[${scheduleCount}].StartTime" class="form-control" />
                        </div>
                    </div>
                    <div class="col-md-3">
                        <div class="form-group">
                            <label>Duration (minutes)</label>
                            <input type="number" name="Schedules[${scheduleCount}].DurationMinutes" class="form-control" value="60" min="15" step="15" />
                        </div>
                    </div>
                </div>
                <button type="button" class="btn btn-sm btn-danger remove-schedule">Remove</button>
            </div>
            `;
            
            $scheduleContainer.append(newSchedule);
        });
        
        // Remove schedule event
        $(document).on('click', '.remove-schedule', function() {
            $(this).closest('.schedule-item').remove();
            
            // Renumber the schedules
            $('.schedule-item h5').each(function(index) {
                $(this).text(`Schedule #${index + 1}`);
            });
        });

        // Teacher search function
        function searchTeachers() {
            const $searchInput = $('#teacherSearch');
            const $resultsContainer = $('#teacherSearchResults');
            
            if (!$searchInput.length || !$searchInput.val() || $searchInput.val().length < 2) {
                $resultsContainer.html('<p>Please enter at least 2 characters</p>');
                return;
            }
            
            $resultsContainer.html('<div class="loading">Searching...</div>');
            
            // Use jQuery's AJAX instead of fetch
            $.ajax({
                url: `/Admin/SearchTeachers?term=${encodeURIComponent($searchInput.val())}`,
                type: 'GET',
                dataType: 'json',
                success: function(data) {
                    if (!data.length) {
                        $resultsContainer.html('<p>No teachers found</p>');
                    } else {
                        let html = '<ul style="list-style: none; padding: 0;">';
                        $.each(data, function(index, teacher) {
                            html += `<li style="padding: 8px; margin: 4px 0; border: 1px solid #ddd; cursor: pointer;" 
                                   class="teacher-result" data-id="${teacher.id}" data-name="${teacher.name}">
                                   ${teacher.name} (${teacher.id})</li>`;
                        });
                        html += '</ul>';
                        $resultsContainer.html(html);
                        
                        // Attach click handler to results
                        $('.teacher-result').on('click', function() {
                            const id = $(this).data('id');
                            const name = $(this).data('name');
                            selectTeacher(id, name);
                        });
                    }
                },
                error: function(xhr, status, error) {
                    console.error('Error searching teachers:', error);
                    $resultsContainer.html('<p>Error searching teachers</p>');
                }
            });
        }
        
        // Function to select a teacher from search results
        function selectTeacher(id, name) {
            const $teacherIdInput = $('#selectedTeacherId');
            const $selectedTeacherInfo = $('#selectedTeacherInfo');
            const $selectedTeacherName = $('#selectedTeacherName');
            const $selectedTeacherIdDisplay = $('#selectedTeacherId_display');
            
            if ($teacherIdInput.length) {
                $teacherIdInput.val(id);
            }
            
            if ($selectedTeacherInfo.length && $selectedTeacherName.length && $selectedTeacherIdDisplay.length) {
                $selectedTeacherName.text(name);
                $selectedTeacherIdDisplay.text(` (${id})`);
                $selectedTeacherInfo.show();
            }
            
            // Clear search results after selection
            $('#teacherSearchResults').empty();
            $('#teacherSearch').val('');
        }
    });
});