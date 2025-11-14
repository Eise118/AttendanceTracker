/**
 * Profile Management JavaScript
 * Handles profile photo upload and password visibility
 */
$(document).ready(function () {
    // Initialize all profile page features
    initPasswordToggle();
    initPhotoUpload();
    initWebcamCapture();

    /**
     * Password visibility toggle functionality
     */
    function initPasswordToggle() {
        $('.toggle-password').on('click', function () {
            const $this = $(this);
            const targetField = $this.data('target');
            const $input = $(`input[name="${targetField}"]`);
            const $icon = $this.find('i');

            // Toggle between password and text type
            if ($input.attr('type') === 'password') {
                $input.attr('type', 'text');
                $icon.removeClass('fa-eye').addClass('fa-eye-slash');
            } else {
                $input.attr('type', 'password');
                $icon.removeClass('fa-eye-slash').addClass('fa-eye');
            }
        });
    }

    /**
     * Photo upload and preview functionality
     */
    function initPhotoUpload() {
        const $photoInput = $('input[type="file"][accept*="image"]');
        const defaultPhotoPath = "/images/icon/profile-placeholder.png";

        if (!$photoInput.length) return;

        // Create UI elements
        const $dropArea = $('<div>', {
            class: 'photo-drop-area',
            html: '<div class="drop-message"><i class="fas fa-cloud-upload-alt"></i><br>Drop image here<br>or click to browse</div>'
        }).css({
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

        // Create or find preview area
        let $previewArea = $('.photo-preview');
        if (!$previewArea.length) {
            $previewArea = $('<div>', {
                class: 'photo-preview mt-3',
                css: { display: 'none' },
                html: `
                    <img src="" alt="Preview" style="max-width:100%;border-radius:5px;box-shadow:0 2px 5px rgba(0,0,0,0.1);">
                    <div class="mt-2">
                        <button type="button" class="btn btn-sm btn-outline-danger remove-photo">Remove</button>
                    </div>
                `
            });
        }

        // Create a hidden input to store default image flag
        const $defaultPhotoFlagInput = $('<input>', {
            type: 'hidden',
            name: 'UseDefaultPhoto',
            id: 'useDefaultPhoto',
            value: 'false'
        });
        $photoInput.after($defaultPhotoFlagInput);

        // Setup UI layout
        $photoInput.before($dropArea);
        $dropArea.after($previewArea);

        // Hide the original file input
        $photoInput.css({
            'position': 'absolute',
            'width': '1px',
            'height': '1px',
            'overflow': 'hidden',
            'opacity': '0'
        });

        // Set up event handlers

        // Click handler for drop area
        $dropArea.on('click', function (e) {
            if (!$(e.target).hasClass('remove-photo')) {
                $photoInput.trigger('click');
            }
        });

        // Drag and drop handlers
        $dropArea.on({
            dragover: function (e) {
                e.preventDefault();
                e.stopPropagation();
                $(this).css({
                    'border-color': '#007bff',
                    'background-color': '#e6f2ff'
                });
            },
            dragleave: function (e) {
                e.preventDefault();
                e.stopPropagation();
                $(this).css({
                    'border-color': '#ccc',
                    'background-color': '#f9f9f9'
                });
            },
            drop: function (e) {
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
            }
        });

        // File input change handler
        $photoInput.on('change', function () {
            if (this.files && this.files.length) {
                handleFiles(this.files);
                $defaultPhotoFlagInput.val('false'); // User is uploading a new photo
            }
        });

        // Remove photo button handler
        $(document).on('click', '.remove-photo', function () {
            $photoInput.val('');
            $previewArea.hide();
            $dropArea.show();

            // Set the default photo flag
            $defaultPhotoFlagInput.val('true');

            // Show the default image in the profile preview at the top
            const $profileImage = $('.profile-image');
            if ($profileImage.length) {
                $profileImage.attr('src', defaultPhotoPath);
            }

            // Trigger change event to notify any listeners
            $photoInput.trigger('change');
        });

        // Process and validate uploaded files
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

            // Create preview with cache-busting
            const reader = new FileReader();
            reader.onload = function (e) {
                const imgSrc = e.target.result;
                // For data URLs from FileReader, don't need to add cache-busting
                $previewArea.find('img').attr('src', imgSrc);
                $previewArea.show();
                $dropArea.hide();

                // Reset default photo flag since we're using a custom photo
                $defaultPhotoFlagInput.val('false');
            };
            reader.readAsDataURL(file);

            // Ensure the file is attached to the input
            const dataTransfer = new DataTransfer();
            dataTransfer.items.add(file);
            $photoInput[0].files = dataTransfer.files;

            // Trigger validation
            $photoInput.trigger('change');
        }

        // Add cache-busting to existing photo preview
        if ($photoInput.data('current-photo')) {
            const currentPhoto = $photoInput.data('current-photo');
            const timestamp = new Date().getTime();
            // Add cache-busting parameter to URL
            const photoWithCacheBusting = currentPhoto.includes('?')
                ? currentPhoto.split('?')[0] + '?v=' + timestamp
                : currentPhoto + '?v=' + timestamp;
            $previewArea.find('img').attr('src', photoWithCacheBusting);
            $previewArea.show();
            $dropArea.hide();
        }
    }


});