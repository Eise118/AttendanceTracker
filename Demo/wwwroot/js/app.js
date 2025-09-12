// Initiate GET request (AJAX-supported)
$(document).on('click', '[data-get]', e => {
    e.preventDefault();
    const url = e.target.dataset.get;
    location = url || location;
});

// Initiate POST request (AJAX-supported)
$(document).on('click', '[data-post]', e => {
    e.preventDefault();
    const url = e.target.dataset.post;
    const f = $('<form>').appendTo(document.body)[0];
    f.method = 'post';
    f.action = url || location;
    f.submit();
});

// Go back to previous page
$(document).on('click', '[data-back]', e => {
    e.preventDefault();
    const defaultUrl = e.target.dataset.back || '/';
    if (window.history.length > 1) {
        window.history.back();
    } else {
        window.location.href = defaultUrl;
    }
});

// Trim input
$('[data-trim]').on('change', e => {
    e.target.value = e.target.value.trim();
});

// Auto uppercase
$('[data-upper]').on('input', e => {
    const a = e.target.selectionStart;
    const b = e.target.selectionEnd;
    e.target.value = e.target.value.toUpperCase();
    e.target.setSelectionRange(a, b);
});

// RESET form
$('[type=reset]').on('click', e => {
    e.preventDefault();
    location = location;
});

// Check all checkboxes
$('[data-check]').on('click', e => {
    e.preventDefault();
    const name = e.target.dataset.check;
    $(`[name=${name}]`).prop('checked', true);
});

// Uncheck all checkboxes
$('[data-uncheck]').on('click', e => {
    e.preventDefault();
    const name = e.target.dataset.uncheck;
    $(`[name=${name}]`).prop('checked', false);
});

// Row checkable (AJAX-supported)
$(document).on('click', '[data-checkable]', e => {
    if ($(e.target).is(':input,a')) return;

    $(e.currentTarget)
        .find(':checkbox')
        .prop('checked', (i, v) => !v);
});   

// Photo preview
$('.upload input').on('change', e => {
    const f = e.target.files[0];
    const img = $(e.target).siblings('img')[0];

    img.dataset.src ??= img.src;

    if (f && f.type.startsWith('image/')) {
        img.onload = e => URL.revokeObjectURL(img.src);
        img.src = URL.createObjectURL(f);
    }
    else {
        img.src = img.dataset.src;
        e.target.value = '';
    }

    // Trigger input validation
    $(e.target).valid();
});

// Download the given URL
$('[data-download]').on('click', e => {
    e.preventDefault();
    const a = $('<a>')[0];
    a.href = e.target.dataset.download;
    a.download = "";
    a.click();
});

// Show an alert box
$('[data-alert]').on('click', e => {
    e.preventDefault();
    const text = e.target.dataset.alert;
    alert(text);
});

// Improved Print functionality that properly handles timetables and schedule details
$(document).on('click', '[data-print]', function (e) {
    e.preventDefault();

    // Get the selector(s) from data attribute - could be multiple selectors separated by comma
    const selectors = $(this).data('print').split(',').map(s => s.trim());
    const printTitle = $(this).data('print-title') || document.title;
    // Check if schedule details should be excluded
    const excludeScheduleDetails = $(this).data('print-exclude-details') === true;

    // Create a print window
    const printWindow = window.open('', '_blank', 'height=600,width=800');

    // Build HTML content for the print window
    let printContent = `
    <!DOCTYPE html>
    <html>
    <head>
        <title>${printTitle}</title>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <link rel="stylesheet" href="/css/bootstrap.min.css">
        <link rel="stylesheet" href="/css/app.css">
        <link rel="stylesheet" href="/css/TimeTableStyle.css">
        <style>
            body {
                padding: 20px;
                font-family: Arial, sans-serif;
            }
            
            .print-header {
                text-align: center;
                margin-bottom: 30px;
            }
            
            .print-date {
                font-style: italic;
                color: #666;
                margin-top: 5px;
                font-size: 14px;
            }
            
            @media print {
                body {
                    padding: 0;
                }
                
                .no-print, button, .btn {
                    display: none !important;
                }
                
                /* Force colors to print */
                * {
                    -webkit-print-color-adjust: exact !important;
                    print-color-adjust: exact !important;
                    color-adjust: exact !important;
                }
                
                /* Ensure timetable displays correctly */
                .timetable-container {
                    overflow: visible !important;
                }
                
                .timetable {
                    border: 1px solid #ccc !important;
                }
                
                .timetable-header-cell, .timetable-day-cell {
                    background-color: #f0f0f0 !important;
                    border: 1px solid #ccc !important;
                }
                
                .timetable-class {
                    color: white !important;
                    box-shadow: none !important;
                }
                
                .timetable-class-subject, 
                .timetable-class-time,
                .timetable-class-teacher,
                .timetable-class-grade {
                    color: white !important;
                }
                
                /* Schedule details table */
                .table-striped tbody tr:nth-of-type(odd) {
                    background-color: rgba(0,0,0,.05) !important;
                }
                
                .table th, .table td {
                    border: 1px solid #dee2e6 !important;
                }
                
                /* Set page orientation */
                @page {
                    size: landscape;
                }
            }
        </style>
    </head>
    <body>
        <div class="print-header">
            <h2>${printTitle}</h2>
            <div class="print-date">Printed on ${new Date().toLocaleDateString()}</div>
        </div>
        <div class="container">
    `;

    // Add each selected element to the print content
    selectors.forEach(selector => {
        const element = $(selector);
        if (element.length) {
            // If this is scheduleDetailsTable and we're excluding details, skip it
            if (excludeScheduleDetails && selector.includes('scheduleDetailsTable')) {
                return;
            }
            
            // Create a clone to avoid modifying the original
            const clone = element.clone();
            
            // Add to content
            printContent += `<div class="print-section mb-4">${clone.html()}</div>`;
        }
    });

    // Close the HTML document
    printContent += `
        </div>
        <script>
            window.onload = function() {
                // Give time for styles to load
                setTimeout(function() {
                    window.print();
                    window.onafterprint = function() {
                        window.close();
                    };
                }, 500);
            };
        </script>
    </body>
    </html>
    `;

    // Write content to the print window
    printWindow.document.open();
    printWindow.document.write(printContent);
    printWindow.document.close();

    return false;
});

