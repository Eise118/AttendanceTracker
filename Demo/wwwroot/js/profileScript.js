$(document).ready(function () {
    // Toggle password visibility
    $('.toggle-password').click(function () {
        var target = $(this).data('target');
        var input = $('input[name="' + target + '"]');
        var icon = $(this).find('i');

        if (input.attr('type') === 'password') {
            input.attr('type', 'text');
            icon.removeClass('fa-eye').addClass('fa-eye-slash');
        } else {
            input.attr('type', 'password');
            icon.removeClass('fa-eye-slash').addClass('fa-eye');
        }
    });
    
    // Photo upload preview - supporting both file input and drag & drop
    function setupPhotoUpload() {
        const photoInput = $('input[type="file"][accept*="image"]');
        const dropArea = $('<div class="photo-drop-area"><div class="drop-message"><i class="fas fa-cloud-upload-alt"></i><br>Drop image here<br>or click to browse</div></div>');
        
        if (photoInput.length) {
            // Create and style drop area
            dropArea.css({
                'border': '2px dashed #ccc',
                'border-radius': '5px',
                'padding': '25px',
                'text-align': 'center',
                'margin-bottom': '15px',
                'background': '#f9f9f9',
                'cursor': 'pointer',
                'color': '#666',
                'transition': 'all 0.3s'
            });
            
            // Insert drop area before the file input
            photoInput.before(dropArea);
            
            // Hide the original file input but keep it accessible
            photoInput.css({
                'position': 'absolute',
                'width': '1px',
                'height': '1px',
                'overflow': 'hidden',
                'opacity': '0'
            });
            
            // Create preview area if it doesn't exist
            let previewArea = $('.photo-preview');
            if (!previewArea.length) {
                previewArea = $('<div class="photo-preview mt-3" style="display:none;"><img src="" alt="Preview" style="max-width:100%;border-radius:5px;box-shadow:0 2px 5px rgba(0,0,0,0.1);"><div class="mt-2"><button type="button" class="btn btn-sm btn-outline-danger remove-photo">Remove</button></div></div>');
                dropArea.after(previewArea);
            }
            
            // Click on drop area opens file dialog
            dropArea.on('click', function(e) {
                if (!$(e.target).hasClass('remove-photo')) {
                    photoInput.click();
                }
            });
            
            // Handle drag and drop events
            dropArea.on('dragover', function(e) {
                e.preventDefault();
                e.stopPropagation();
                $(this).css({
                    'border-color': '#007bff',
                    'background-color': '#e6f2ff'
                });
            });
            
            dropArea.on('dragleave', function(e) {
                e.preventDefault();
                e.stopPropagation();
                $(this).css({
                    'border-color': '#ccc',
                    'background-color': '#f9f9f9'
                });
            });
            
            dropArea.on('drop', function(e) {
                e.preventDefault();
                e.stopPropagation();
                $(this).css({
                    'border-color': '#ccc',
                    'background-color': '#f9f9f9'
                });
                
                const dt = e.originalEvent.dataTransfer;
                if (dt && dt.files && dt.files.length) {
                    handleFiles(dt.files);
                }
            });
            
            // Handle file selection through input
            photoInput.on('change', function() {
                if (this.files && this.files.length) {
                    handleFiles(this.files);
                }
            });
            
            // Remove photo button
            $(document).on('click', '.remove-photo', function() {
                photoInput.val('');
                previewArea.hide();
                dropArea.show();
                
                // Trigger validation if needed
                photoInput.trigger('change');
            });
            
            // Function to process and preview the files
            function handleFiles(files) {
                const file = files[0]; // Just take the first file
                
                // Validate file type
                if (!file.type.match('image.*')) {
                    alert('Please select an image file (jpeg or png).');
                    return;
                }
                
                // Validate file size (1MB max)
                if (file.size > 1024 * 1024) {
                    alert('File size cannot exceed 1MB.');
                    return;
                }
                
                // Create preview
                const reader = new FileReader();
                reader.onload = function(e) {
                    previewArea.find('img').attr('src', e.target.result);
                    previewArea.show();
                    dropArea.hide();
                };
                reader.readAsDataURL(file);
                
                // Set the file to the input
                photoInput.prop('files', files);
                
                // Trigger validation if needed
                photoInput.trigger('change');
            }
            
            // Check if there's already a value (when editing)
            if (photoInput.data('current-photo')) {
                previewArea.find('img').attr('src', photoInput.data('current-photo'));
                previewArea.show();
                dropArea.hide();
            }
        }
    }
    
    // Initialize the photo upload functionality
    setupPhotoUpload();
});