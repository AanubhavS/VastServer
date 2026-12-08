$(document).ready(function () {
    let connection = getAPIConnection();
    let jwtToken = localStorage.getItem("jwtToken");
    let UserType = localStorage.getItem("UserType");
    GetUserDetails(connection, jwtToken);
    $(document).on("keypress", "#AdminName", function (event) {
        var char = String.fromCharCode(event.which);
        var inputField = $(this);
        if (!/^[a-zA-Z]$/.test(char) || inputField.val().length >= 50) {
            event.preventDefault();
        }
    });

    $(document).on("paste", "#AdminName", function (event) {
        var inputField = $(this);
        var pastedText = (event.originalEvent || event).clipboardData.getData('text/plain');
        if (!/^[a-zA-Z]+$/.test(pastedText) || inputField.val().length + pastedText.length > 50) {
            event.preventDefault();
        }
    });
    $(document).on("keypress", "#AdminAddress", function (event) {
        var inputField = $(this);
        if (inputField.val().length >= 200) {
            event.preventDefault();
        }
    });

    $(document).on("paste", "#AdminAddress", function (event) {
        var inputField = $(this);
        var pastedText = (event.originalEvent || event).clipboardData.getData('text/plain');
        if (inputField.val().length + pastedText.length > 200) {
            event.preventDefault();
        }
    });
    $(document).on("keypress", "#AdminPhone", function (event) {
        var char = String.fromCharCode(event.which);
        var inputField = $(this);
        if (!/^\d$/.test(char) || (inputField.val().length >= 13)) {
            event.preventDefault();
        }
    });

    $(document).on("paste", "#AdminPhone", function (event) {
        var inputField = $(this);
        var pastedText = (event.originalEvent || event).clipboardData.getData('text/plain');
        if (!/^\d+$/.test(pastedText) || (inputField.val().length + pastedText.length >= 13)) {
            event.preventDefault();
        }
    });

    $("#btnUpdateProfile").click(function () {
        $(".loader").fadeIn("slow");
        UpdateUserProfile();
        $(".loader").fadeOut("slow");
    });

    function UpdateUserProfile() {
        $(".loader").fadeIn("slow");
        var apiurl;
        $("#AdminEmail").next().html('');
        $("#AdminPhone").next().html('');
        $("#AdminName").next().html('');
        var FirstName = $("#AdminName").val();
        var EmailAddress = $("#AdminEmail").val();
        var pattern = /^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$/;
        if (!pattern.test(EmailAddress)) {
            $("#AdminEmail").next().html('Please enter valid email');
            return;
        }
        var PhoneNumber = $("#AdminPhone").val().trim();
        var Address = $("#AdminAddress").val().trim();
        var file = $('#fileInput').prop('files')[0];
        var isFailed = false;
        var noProfilePic = false;
        var patternNum = /^[0-9]$/;;
        if (PhoneNumber === "") {
            $("#AdminPhone").next().html('Please enter phone number')
            return;
        }
        if (PhoneNumber.length < 10 || PhoneNumber.length>13) {
            $("#AdminPhone").next().html('Phone number length should be 10 to 13.')
            return;
        }
        if (FirstName.trim() === "") {
            $("#AdminName").next().html('Please enter name')
            isFailed = true;
        }

        if (isFailed) {
            return false
        }
        var formData = new FormData();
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
            url: connection + 'api/User/UpdateUserProfile', // Adjust the URL according to your API route
            method: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            headers: {
                'Authorization': 'Bearer ' + jwtToken // Pass the JWT token in the Authorization header
            },
            success: function (response) {
                if (response.StatusCode === 200) {
                    $("#AdminEmail").next().html('');
                    $("#AdminPhone").next().html('');
                    $("#AdminName").next().html('');
                    $(".loader").fadeOut("slow");
                    GetUserDetails(connection, jwtToken);
                    alert(response.Message);
                } else {
                    alert("Failed to retrieve user details");
                    console.error("Failed to retrieve user details");
                }
            },
            error: function (xhr, status, error) {
                alert("Something went wrong. Please try again in sometime");
                console.error("Error occurred: ", error);
            }
        });
    }
});
// When the upload button is clicked, trigger the file input
$('#uploadButton').on('click', function () {
    $('#fileInput').click();

});
function GetUserDetails(connection, jwtToken) {
    var token = jwtToken;
    $.ajax({
        url: connection+'api/user/GetUserDetails', // Adjust the URL according to your API route
        method: 'POST',
        headers: {
            'Authorization': 'Bearer ' + token // Pass the JWT token in the Authorization header
        },
        success: function (response) {
            if (response.StatusCode === 200) {
                var user = response.Details;

                // If user has profile pic, display it
                if (user.ProfilePic) {
                    $('#EditProfilePic').attr('src', user.ProfilePic);
                }

                // Display user name or other details
                $('#AdminName').val(user.FirstName);
                $('#AdminEmail').val(user.UserEmail);
                $('#AdminPhone').val(user.PhoneNumber);
                $('#AdminAddress').val(user.Address);

                    localStorage.setItem("Name", user.FirstName);
                    localStorage.setItem("ProfilePic", user.ProfilePic);
                    $('#layoutUserName').text(localStorage.getItem("Name"));
                    $('#paraUserName').html(localStorage.getItem("Name"));
                    $('#imgProfile').attr("src", localStorage.getItem("ProfilePic"));

            } else {
                console.error("Failed to retrieve user details");
            }
        },
        error: function (xhr, status, error) {
            console.error("Error occurred: ", error);
        }
    });

}
// When a file is selected, display its name in the text input field
$('#fileInput').on('change', function () {
    var fileName = $(this).val().split('\\').pop();
    $('#fileName').val(fileName);

    // You can also display the image preview
    var reader = new FileReader();
    reader.onload = function (e) {
        $('#EditProfilePic').attr('src', e.target.result);
    };
    reader.readAsDataURL(this.files[0]);
});
