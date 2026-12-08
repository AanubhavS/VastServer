$(document).ready(function () {
    let connection = getAPIConnection();
    let logoutLocation = getApplicationConnection();
    //$("#username").val("Admin")
    //$("#password").val("Password")
    localStorage.clear();
    $("#btnLogin").click(function () {
        $(".loader").fadeIn("slow");
        VerifyLogin();
    });
    $("#btnemailforotp").click(function () {
        $(".loader").fadeIn("slow");
        SendOtp();
    });
    $("#btnConfirmEmailOtp").click(function () {
        $(".loader").fadeIn("slow");
        ConfirmEmailOtp();
    });
    function isValidEmail(email) {
        // Regular expression for email validation
        var emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        return emailRegex.test(email);
    }
    function VerifyLogin() {
        // Clear any previous validation error messages
        $("#usernameError").text("");
        $("#passwordError").text("");
        $("#globalError").text("");

        var UserId = $("#username").val();
        var Password = $("#password").val();
        var hasError = false;

        // Validate Username
        if (UserId.trim() === "") {
            $("#usernameError").text("Username is required.");
            hasError = true;
        } else if (UserId.length > 50) {
            $("#usernameError").text("Username cannot exceed 50 characters.");
            hasError = true;
        }

        // Validate Password
        if (Password.trim() === "") {
            $("#passwordError").text("Password is required.");
            hasError = true;
        } else if (Password.length > 20) {
            $("#passwordError").text("Password cannot exceed 20 characters.");
            hasError = true;
        }

        // If there is any error, stop further execution
        if (hasError) {
            $(".loader").fadeOut("slow");
            return;
        }

        // If validation passes, proceed with the AJAX request
        let UserRole = "admin";
        var model = {
            UserId: UserId,
            Password: Password,
            UserRole: UserRole
        };

        $(".loader").fadeIn("slow");
        $.ajax({
            type: "POST",
            url: connection + "api/Account/VerifyLogin",
            data: JSON.stringify(model), // Serialize the model as a JSON string
            contentType: "application/json", // Set correct content type
            success: function (response) {
                $(".loader").fadeOut("slow");
                if (response.StatusCode == 200) {
                    
                    localStorage.setItem("jwtToken", response.Token);
                    localStorage.setItem("UserType", response.Details.UserType);
                    localStorage.setItem("UserRole", response.Details.UserRole);
                    localStorage.setItem("UserId", response.Details.UserId);
                    localStorage.setItem("Name", response.Details.Name);
                    localStorage.setItem("UserEmail", response.Details.UserEmail);
                    localStorage.setItem("ProfilePic", response.Details.ProfilePic);
                    window.location.href = "../Home/Dashboard";
                } else if (response.StatusCode == 201) {
                    // Incorrect Password
                    $("#globalError").text("Incorrect password. Please try again.");
                } else if (response.StatusCode == 401) {
                    // User not found
                    $("#globalError").text("User not found. Please check your username.");
                } else {
                    // Other errors
                    $("#globalError").text("An error occurred while processing your request. Please try again.");
                }
            },
            error: function (e) {
                // Display error if request fails
                $("#globalError").text("Something went wrong. Please try again.");
                $(".loader").fadeOut("slow");
            }
        });
    }

    // Attach the click event to the login button
    
    function SendOtp() {
        $(".loader").fadeOut("slow");
        var EmailId = $("#emailforotp").val();
        if (!isValidEmail(EmailId)) {
            $("#validEmailError").text("Please enter a valid email.");
            return;
        }
        var model = {};
        model.UserEmail = EmailId
        $(".loader").fadeIn("slow");
        $.ajax({
            type: "POST",
            url: connection + "api/Account/ForgotPass",
            data: JSON.stringify(model), // Serialize the model as a JSON string
            contentType: "application/json", // Set correct content type
            success: function (response) {
                $(".loader").fadeOut("slow");
                if (response.StatusCode == 200) {
                    localStorage.setItem("TempEmail", response.Details.Email);
                    window.location.href = "../Admin/VerifyOTP";
                } else if (response.StatusCode == 201) {
                    // Incorrect Password
                    $("#globalError").text("User details not found.");
                }  else {
                    // Other errors
                    $("#globalError").text("An error occurred while processing your request. Please try again.");
                }
            },
            error: function (e) {
                // Display error if request fails
                $("#globalError").text("Something went wrong. Please try again.");
                $(".loader").fadeOut("slow");
            }
        });
    }
    
    function ConfirmEmailOtp() {
        var digit1 = $("#digit1-input").val();
        var digit2 = $("#digit2-input").val();
        var digit3 = $("#digit3-input").val();
        var digit4 = $("#digit4-input").val();
        let EmailId = localStorage.getItem("EmailforOtp");
        $(".loader").fadeOut("slow");
        var enteredOtp = digit1 + digit2 + digit3 + digit4;

        var formData = new FormData();
        formData.append("UserId", EmailId);
        formData.append("OTP", enteredOtp);
        formData.append("type", "forgot");
        var request = new XMLHttpRequest();
        request.onreadystatechange = function () {
            if (request.readyState == XMLHttpRequest.DONE) {
                if (request.responseText.trim() == "") {
                    $(".loader").fadeOut("slow");
                }
                else {
                    var obj = JSON.parse(request.responseText)
                    $(".loader").fadeOut("slow");
                    if (obj.StatusCode == 200) {

                        window.location.href = "/Home/ResetPassword";
                    }
                    else
                        if (obj.StatusCode == 401) {
                            Swal.fire({
                                title: obj.message,
                                icon: "error",
                                confirmButtonColor: "#556ee6"
                            });
                        }
                        else {
                            Swal.fire({
                                title: "An error occurred while processing request",
                                icon: "warning",
                                confirmButtonColor: "#556ee6"
                            });
                        }
                }
            }
        };
        request.open("POST", connection + "api/Login/VarifyOTP");
        request.send(formData);
    }
});
