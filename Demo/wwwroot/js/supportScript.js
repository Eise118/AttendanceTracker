document.addEventListener('DOMContentLoaded', function () {
    console.log('Custom feature loaded');

    // Example function
    function initializeFeature() {
        // Feature initialization code
    }

    $(document).ready(function() {
        console.log('Support script loaded');
        
        // Grade and stream selection handler
        $('#gradeSelect, #streamSelect').on('change', function() {``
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
        
        // Function to update day of week display when start date changes
        function updateDayOfWeek() {
            const startDateInput = document.getElementById('StartDate');
            const dayOfWeekDisplay = document.getElementById('dayOfWeekDisplay');
            const dayOfWeekInput = document.getElementById('detectedDayOfWeek');
            
            if (startDateInput && startDateInput.value) {
                const date = new Date(startDateInput.value);
                const daysOfWeek = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
                const dayName = daysOfWeek[date.getDay()];
                
                if (dayOfWeekDisplay) {
                    dayOfWeekDisplay.textContent = dayName;
                }
                
                if (dayOfWeekInput) {
                    dayOfWeekInput.value = dayName;
                }
            }
        }
        
        // Function to generate preview of 14-week schedule
        function generateSchedulePreview() {
            const startDateInput = document.getElementById('StartDate');
            const classTimeInput = document.getElementById('ClassTime');
            const previewTable = document.getElementById('previewTable').getElementsByTagName('tbody')[0];
            const schedulePreview = document.getElementById('schedulePreview');
            
            if (startDateInput && startDateInput.value && classTimeInput && classTimeInput.value) {
                // Clear previous preview
                previewTable.innerHTML = '';
                
                const startDate = new Date(startDateInput.value);
                const classTime = classTimeInput.value;
                
                // Generate 14 weeks of classes
                for (let i = 0; i < 14; i++) {
                    const classDate = new Date(startDate);
                    classDate.setDate(classDate.getDate() + (i * 7)); // Add weeks
                    
                    const row = previewTable.insertRow();
                    
                    // Week number
                    const weekCell = row.insertCell(0);
                    weekCell.textContent = (i + 1);
                    
                    // Date
                    const dateCell = row.insertCell(1);
                    dateCell.textContent = classDate.toLocaleDateString();
                    
                    // Time
                    const timeCell = row.insertCell(2);
                    timeCell.textContent = classTime;
                }
                
                // Show preview
                schedulePreview.style.display = 'block';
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
            const dayOfWeek = start.getDay(); // 0-6 (Sunday-Saturday)
            
            console.log('First class will be on:', start);
            console.log('Day of week:', dayOfWeek);
            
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
            
            // Store the day of week in a hidden field
            $('#DayOfWeek').val(dayOfWeek);
        });
        
        // Add functionality for multiple schedules if needed
        $('#addSchedule').click(function() {
            const scheduleContainer = $('#scheduleContainer');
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
            
            scheduleContainer.append(newSchedule);
        });
        
        // Remove schedule event
        $(document).on('click', '.remove-schedule', function() {
            $(this).closest('.schedule-item').remove();
            
            // Renumber the schedules
            $('.schedule-item h5').each(function(index) {
                $(this).text(`Schedule #${index + 1}`);
            });
        });
        
        // Rest of existing code...
    });

    // Call your function
    initializeFeature();
});

// Teacher search function
function searchTeachers() {
    const searchInput = document.getElementById('teacherSearch');
    const resultsContainer = document.getElementById('teacherSearchResults');
    
    if (!searchInput || !searchInput.value || searchInput.value.length < 2) {
        if (resultsContainer) {
            resultsContainer.innerHTML = '<p>Please enter at least 2 characters</p>';
        }
        return;
    }
    
    // Perform AJAX request to search teachers
    fetch(`/Admin/SearchTeachers?term=${encodeURIComponent(searchInput.value)}`)
        .then(response => response.json())
        .then(data => {
            if (resultsContainer) {
                if (data.length === 0) {
                    resultsContainer.innerHTML = '<p>No teachers found</p>';
                } else {
                    let html = '<ul style="list-style: none; padding: 0;">';
                    data.forEach(teacher => {
                        html += `<li style="padding: 8px; margin: 4px 0; border: 1px solid #ddd; cursor: pointer;" 
                                 onclick="selectTeacher('${teacher.id}', '${teacher.name}')">${teacher.name} (${teacher.id})</li>`;
                    });
                    html += '</ul>';
                    resultsContainer.innerHTML = html;
                }
            }
        })
        .catch(error => {
            console.error('Error searching teachers:', error);
            if (resultsContainer) {
                resultsContainer.innerHTML = '<p>Error searching teachers</p>';
            }
        });
}

// Function to select a teacher from search results
function selectTeacher(id, name) {
    const teacherIdInput = document.getElementById('selectedTeacherId');
    const selectedTeacherInfo = document.getElementById('selectedTeacherInfo');
    const selectedTeacherName = document.getElementById('selectedTeacherName');
    const selectedTeacherId_display = document.getElementById('selectedTeacherId_display');
    
    if (teacherIdInput) {
        teacherIdInput.value = id;
    }
    
    if (selectedTeacherInfo && selectedTeacherName && selectedTeacherId_display) {
        selectedTeacherName.textContent = name;
        selectedTeacherId_display.textContent = ` (${id})`;
        selectedTeacherInfo.style.display = 'block';
    }
    
    // Clear search results after selection
    const resultsContainer = document.getElementById('teacherSearchResults');
    if (resultsContainer) {
        resultsContainer.innerHTML = '';
    }
}