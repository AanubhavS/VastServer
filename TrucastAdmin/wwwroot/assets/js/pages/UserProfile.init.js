$(document).ready(function () {
    let connection = getAPIConnection();
    let jwtToken = localStorage.getItem("jwtToken");
    let UserType = localStorage.getItem("UserType");
    var UserId = getUserIdFromUrl();
    GetUserDetails(connection, jwtToken);
    function getUserIdFromUrl() {
        const urlParts = window.location.pathname.split('/');
        const id = urlParts[urlParts.length - 1]; // Assuming the ID is the last part of the URL
        return id; // Convert to integer
    }
    
    $(document).on("keypress", "#UserName", function (event) {
        var char = String.fromCharCode(event.which);
        var inputField = $(this);
        if (!/^[a-zA-Z]$/.test(char) || inputField.val().length >= 50) {
            event.preventDefault();
        }
    });

    $(document).on("paste", "#UserName", function (event) {
        var inputField = $(this);
        var pastedText = (event.originalEvent || event).clipboardData.getData('text/plain');
        if (!/^[a-zA-Z]+$/.test(pastedText) || inputField.val().length + pastedText.length > 50) {
            event.preventDefault();
        }
    });
    $(document).on("keypress", "#UserAddress", function (event) {
        var inputField = $(this);
        if (inputField.val().length >= 200) {
            event.preventDefault();
        }
    });

    $(document).on("paste", "#UserAddress", function (event) {
        var inputField = $(this);
        var pastedText = (event.originalEvent || event).clipboardData.getData('text/plain');
        if (inputField.val().length + pastedText.length > 200) {
            event.preventDefault();
        }
    });
    $(document).on("keypress", "#UserPhone", function (event) {
        var char = String.fromCharCode(event.which);
        var inputField = $(this);
        if (!/^\d$/.test(char) || (inputField.val().length >= 13)) {
            event.preventDefault();
        }
    });

    $(document).on("paste", "#UserPhone", function (event) {
        var inputField = $(this);
        var pastedText = (event.originalEvent || event).clipboardData.getData('text/plain');
        if (!/^\d+$/.test(pastedText) || (inputField.val().length + pastedText.length >= 13)) {
            event.preventDefault();
        }
    });

    $("#btnUserUpdateProfile").click(function () {
        $(".loader").fadeIn("slow");
        UpdateUserProfile();
        $(".loader").fadeOut("slow");
    });

    function UpdateUserProfile() {
        $(".loader").fadeIn("slow");
        var apiurl;
        $("#UserEmail").next().html('');
        $("#UserPhone").next().html('');
        $("#UserName").next().html('');
        var FirstName = $("#UserName").val();
        var EmailAddress = $("#UserEmail").val();
        var pattern = /^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$/;
        if (!pattern.test(EmailAddress)) {
            $("#UserEmail").next().html('Please enter valid email');
            return;
        }
        var PhoneNumber = $("#UserPhone").val().trim();
        var Address = $("#UserAddress").val().trim();
        var file = $('#fileInputUser').prop('files')[0];
        var isFailed = false;
        var noProfilePic = false;
        var patternNum = /^[0-9]$/;;
        if (PhoneNumber === "") {
            $("#UserPhone").next().html('Please enter phone number')
            return;
        }
        if (PhoneNumber.length < 10 || PhoneNumber.length > 13) {
            $("#UserPhone").next().html('Phone number length should be 10 to 13.')
            return;
        }
        if (FirstName.trim() === "") {
            $("#UserName").next().html('Please enter name')
            isFailed = true;
        }

        if (isFailed) {
            return false
        }
        var formData = new FormData();
        formData.append("UserId", UserId);
        formData.append("Name", FirstName);
        formData.append("EmailAddress", EmailAddress);
        formData.append("PhoneNumber", PhoneNumber);
        formData.append("UserRole", "admin");
        formData.append("Address", Address);


        // Generate a unique filename
        if (file) {
            //var uniqueFileName = UserId + "_" + generateGuid() + "." + getFileExtension(file.name);
            formData.append('profilePic', file, file.name);
        }
        $.ajax({
            url: connection + 'api/admin/UpdateUserProfileAdmin',
            method: 'POST',
            data: formData,
            processData: false, // Prevent jQuery from automatically transforming the data into a query string
            contentType: false, // Prevent jQuery from overriding the content type
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (response) {
                if (response.StatusCode === 200) {
                    alert(response.Message); // Notify user of success
                    GetUserDetails(connection, jwtToken)
                    // Optionally refresh user details or redirect
                } else {
                    alert("Error: " + response.Message); // Display error message
                }
            },
            error: function (xhr, status, error) {
                console.error("Error occurred: ", error);
                alert("An error occurred while updating the profile.");
            }
        });
    }
    function GetUserDetails(connection, jwtToken) {
        var token = jwtToken;
        var formData = new FormData();
        formData.append("UserId", UserId);
        $.ajax({
            url: connection + 'api/admin/GetUserDetailsAdmin', // Adjust the URL according to your API route
            method: 'POST',
            data: formData,
            processData: false, // Important: prevent jQuery from processing the data
            contentType: false, // Important: prevent jQuery from setting the content type
            headers: {
                'Authorization': 'Bearer ' + token // Pass the JWT token in the Authorization header
            },
            success: function (response) {
                if (response.StatusCode === 200) {
                    var user = response.Details;

                    // If user has profile pic, display it
                    if (user.ProfilePic) {
                        $('#UserProfilePic').attr('src', user.ProfilePic);
                    }

                    // Display user name or other details
                    $('#UserName').val(user.FirstName);
                    $('#UserEmail').val(user.UserEmail);
                    $('#UserPhone').val(user.PhoneNumber);
                    $('#UserAddress').val(user.Address);

                } else {
                    console.error("Failed to retrieve user details");
                }
            },
            error: function (xhr, status, error) {
                console.error("Error occurred: ", error);
            }
        });

    }
});
// When the upload button is clicked, trigger the file input
$('#userUploadButton').on('click', function () {
    $('#fileInputUser').click();

});

// When a file is selected, display its name in the text input field
$('#fileInputUser').on('change', function () {
    var fileName = $(this).val().split('\\').pop();
    $('#UserfileName').val(fileName);

    // You can also display the image preview
    var reader = new FileReader();
    reader.onload = function (e) {
        $('#UserProfilePic').attr('src', e.target.result);
    };
    reader.readAsDataURL(this.files[0]);
});
