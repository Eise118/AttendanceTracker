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


/**
 * Print only the timetable section in a popup overlay
 * @param {string} elementSelector - The CSS selector for the element to print
 * @param {string} title - The title for the printed document
 */
function printElementAsPDF(elementSelector, title) {
    // Get the element to print
    const element = document.querySelector(elementSelector);
    if (!element) {
        console.error('Element not found:', elementSelector);
        return;
    }

    // Clone the element to avoid modifying the original
    const clonedElement = element.cloneNode(true);

    const scheduleDetails = clonedElement.querySelector('.schedule-list');
    if (scheduleDetails) {
        scheduleDetails.remove();
    }

    // Remove all no-print elements
    clonedElement.querySelectorAll('.no-print').forEach(el => el.remove());

    // Remove all buttons
    clonedElement.querySelectorAll('button, .btn').forEach(el => el.remove());

    // Create overlay container
    const printOverlay = document.createElement('div');
    printOverlay.id = 'print-overlay';
    printOverlay.style.position = 'fixed';
    printOverlay.style.top = '0';
    printOverlay.style.left = '0';
    printOverlay.style.width = '100%';
    printOverlay.style.height = '100%';
    printOverlay.style.backgroundColor = 'white';
    printOverlay.style.zIndex = '9999';
    printOverlay.style.padding = '20px';
    printOverlay.style.overflow = 'auto';
    printOverlay.style.boxSizing = 'border-box';

    // Create header
    const header = document.createElement('div');
    header.style.textAlign = 'center';
    header.style.marginBottom = '20px';
    header.innerHTML = `
        <h2>${title}</h2>
        <p>Printed on ${new Date().toLocaleDateString()}</p>
    `;

    // Create action buttons
    const btnContainer = document.createElement('div');
    btnContainer.style.position = 'absolute';
    btnContainer.style.top = '20px';
    btnContainer.style.right = '20px';

    const printBtn = document.createElement('button');
    printBtn.textContent = 'Print';
    printBtn.className = 'btn btn-primary btn-sm me-2';
    printBtn.onclick = () => {
        // Create print-specific styles for the timetable
        const printStyles = document.createElement('style');
        printStyles.innerHTML = `
            @media print {
                /* Hide buttons during print */
                #print-overlay-buttons { display: none !important; }
                
                /* Ensure proper page layout */
                body { margin: 0; padding: 0; overflow: visible !important; }
                #print-overlay { position: static !important; padding: 0 !important; overflow: visible !important; }
                
                /* Format timetable to fit on one page */
                .timetable-container { page-break-inside: avoid; }
                .timetable { width: 100% !important; }
                .card { box-shadow: none !important; border: none !important; }
                .card-header { background-color: #f8f9fa !important; color: #212529 !important; }
                
                /* Fix timetable cell heights to be reasonable */
                .timetable-row { min-height: 50px !important; }
                
                /* Ensure colored schedule blocks print with their colors */
                .timetable-class { 
                    print-color-adjust: exact !important;
                    -webkit-print-color-adjust: exact !important;
                }
                
                /* Landscape orientation */
                @page {
                    size: landscape;
                    margin: 0.5cm;
                }
            }
        `;
        document.head.appendChild(printStyles);

        const timetable = document.querySelector('#print-overlay .timetable');
        if (timetable) {
            // Optimize timetable layout for printing
            timetable.style.width = '100%';
            
            // Make sure each period cell has consistent width
            const periods = timetable.querySelectorAll('.timetable-period');
            periods.forEach(period => {
                period.style.width = `${100/periods.length}%`;
                period.style.boxSizing = 'border-box';
            });
            
            // Fix the class positioning
            const classes = timetable.querySelectorAll('.timetable-class');
            classes.forEach(cls => {
                // Ensure class visibility
                cls.style.overflow = 'hidden';
                cls.style.color = '#fff';
                cls.style.position = 'absolute';
                cls.style.height = 'calc(100% - 4px)';
            });
        }

        window.print();
        document.head.removeChild(printStyles);
    };

    const closeBtn = document.createElement('button');
    closeBtn.textContent = 'Close';
    closeBtn.className = 'btn btn-secondary btn-sm';
    closeBtn.onclick = () => {
        document.body.removeChild(printOverlay);
        document.body.style.overflow = '';
    };

    btnContainer.id = 'print-overlay-buttons';
    btnContainer.appendChild(printBtn);
    btnContainer.appendChild(closeBtn);

    // Extract only the timetable container - the crucial part
    const timetableOnly = clonedElement.querySelector('#timetableContainer');
    
    // Create content container
    const content = document.createElement('div');
    content.style.backgroundColor = 'white';
    content.style.padding = '15px';
    content.style.borderRadius = '5px';
    
    // If we found the timetable container, use it; otherwise use the whole element
    if (timetableOnly) {
        content.appendChild(timetableOnly);
    } else {
        content.appendChild(clonedElement);
    }

    // Add elements to overlay
    printOverlay.appendChild(header);
    printOverlay.appendChild(btnContainer);
    printOverlay.appendChild(content);

    // Prevent scrolling of main page
    document.body.style.overflow = 'hidden';

    // Add to page
    document.body.appendChild(printOverlay);
}

// Bind click handler for print buttons
$(document).on('click', '[data-print]', function (e) {
    e.preventDefault();
    const targetSelector = $(this).data('print');
    const title = $(this).data('print-title') || 'Print Document';
    printElementAsPDF(targetSelector, title);
});

// Print functionality - FIXED VERSION (replace both existing [data-print] handlers with this one)
$(document).on('click', '[data-print]', function(e) {
    e.preventDefault();
    const targetSelector = $(this).data('print');
    const printTitle = $(this).data('print-title') || document.title;
    
    // Create a new window for printing
    const printWindow = window.open('', '_blank', 'height=600,width=800');
    
    // Build the print document
    printWindow.document.write(`
        <!DOCTYPE html>
        <html>
        <head>
            <title>${printTitle}</title>
            <link rel="stylesheet" href="/css/bootstrap.min.css">
            <link rel="stylesheet" href="/css/TimeTableStyle.css">
            <style>
                body { padding: 20px; }
                @media print {
                    body { padding: 0; }
                    .no-print { display: none !important; }
                    button, .btn { display: none !important; }
                }
            </style>
        </head>
        <body>
            <h2 class="text-center mb-4">${printTitle}</h2>
            <div class="container">
                ${$(targetSelector).clone().find('.no-print, button, .btn').remove().end().html()}
            </div>
        </body>
        </html>
    `);
    
    printWindow.document.close();
    printWindow.focus();
    
    // Add small delay to ensure styles are loaded
    setTimeout(() => {
        printWindow.print();
        printWindow.onafterprint = function() {
            printWindow.close();
        };
    }, 250);
    
    return false;
});