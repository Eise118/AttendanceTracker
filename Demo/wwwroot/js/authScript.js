document.addEventListener('DOMContentLoaded', function () {
    console.log('Auth features loaded');

    $(document).ready(function() {
        
        // Enhance login form behavior if needed
        $('#loginForm').on('submit', function() {
            // Add any pre-submission validation or UI feedback here
            $('#loginButton').prop('disabled', true).text('Logging in...');
        });
        
        // Password visibility toggle
        $('#togglePassword').on('click', function() {
            const passwordInput = $('#Password');
            const icon = $(this).find('i');
            
            if (passwordInput.attr('type') === 'password') {
                passwordInput.attr('type', 'text');
                icon.removeClass('fa-eye').addClass('fa-eye-slash');
            } else {
                passwordInput.attr('type', 'password');
                icon.removeClass('fa-eye-slash').addClass('fa-eye');
            }
        });
        
        // Remember me checkbox styling
        $('#RememberMe').on('change', function() {
            if ($(this).is(':checked')) {
                $(this).closest('label').addClass('text-primary');
            } else {
                $(this).closest('label').removeClass('text-primary');
            }
        });
    });
});