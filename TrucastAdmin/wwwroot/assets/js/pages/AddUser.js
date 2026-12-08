$(document).ready(function () {
    let jwtToken = localStorage.getItem("jwtToken");
    let connection = getAPIConnection();
    var userID = localStorage.getItem("userId");

    if (userID != null && userID !== undefined) {
        var formData = new FormData();
        formData.append("userID", userID);

        $.ajax({

            url: connection + 'api/Stream/GetUserData',
            type: "POST",
            contentType: false,
            processData: false,
            data: formData,
            success: function (response) {
                if (response.StatusCode === 200 && response.Details) {
                    const user = response.Details;

                    $("#Name").val(user.Name);
                    $("#userEmaildata").val(user.EmailAddress);
                    $("#PhoneNumber").val(user.PhoneNumber);
                    $("#UserAddress").val(user.Address);
                    $("#userPassworddetail").hide();
                    $("#UserfileName").val(user.ProfilePicPath);

                    const profilePicPath = user.ProfilePicPath
                        ? connection + '/' + user.ProfilePicPath
                        : "https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg";

                    $('#UserProfilePic').attr('src', profilePicPath);
                    $("#UserfileName").val(user.ProfilePicPath ? user.ProfilePicPath.split('/').pop() : "");
                    $("#existingProfilePicPath").val(user.ProfilePicPath || "");
                } else {
                    console.warn("User not found or invalid response:", response.Message);
                }
            },
            error: function (xhr) {
                console.error("Error fetching user data:", xhr.responseText || xhr.status);
                if (xhr.status === 401) {
                    alert("Unauthorized. Please log in again.");
                }
            }
        });
    }

    // Clear email and password fields on page load
    $("#userEmaildata").val("");
    $("#userPassworddata").val("");

    // Back button click handler
    $("#backListBtn").on("click", function () {
        window.location.href = "/Admin/GetAllUsersAdmin";
    });

    // Trigger hidden file input when upload button clicked
    $('#userUploadButton').on('click', function () {
        $('#fileInputUser').click();
    });

    // File input change validation & preview
    $("#fileInputUser").change(function () {
        $("#AddPicError").text('');
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#UserfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#UserProfilePic").attr('src', e.target.result);
            };
            reader.readAsDataURL(file);
        } else {
            $("#AddPicError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            $(this).val("");
            $("#UserfileName").val("");
        }
    });

    // Form submit handler
    $("#AddUser").on("submit", function (e) {
        e.preventDefault();

        // Clear previous errors
        $(".loginError, .text-danger").text("");

        // Get field values
        const name = $("#Name").val().trim();
        const email = $("#userEmaildata").val().trim();
        const phone = $("#PhoneNumber").val().trim();
        const password = $("#userPassworddata").val();
        const address = $("#UserAddress").val().trim();
        const profilePic = $("#fileInputUser")[0].files[0];
        const imageTypes = ["image/jpeg", "image/png", "image/webp"];
        const userID = localStorage.getItem("userId");

        let isValid = true;

        // Name validation
        if (!name) {
            $("#UserNameError").text("User name is required.");
            isValid = false;
        } else {
            $("#UserNameError").text("");
        }

        // Phone validation (basic numeric check)
        const phoneRegex = /^[0-9]{10,15}$/;
        if (!phone) {
            $("#UserPhoneError").text("Phone number is required.");
            isValid = false;
        } else if (!phoneRegex.test(phone)) {
            $("#UserPhoneError").text("Enter a valid phone number (10–15 digits).");
            isValid = false;
        }

        if (!userID) {
            // Password validation
            if (!password || password.length < 8) {
                $("#UserPasswordError").text("Password must be at least 8 characters.");
                isValid = false;
            } else {
                $("#UserPasswordError").text("");
            }
        }

        // Address validation
        if (!address) {
            $("#UserAddressError").text("Address is required.");

            isValid = false;
        } else {
            $("#UserAddressError").text("");
        }

        const emailError = validateEmail(email);
        if (emailError) {
            $("#UserEmailError").text(emailError);

            isValid = false;
        } else {
            $("#UserEmailError").text("");
        }
        if (!userID) {
            if (!profilePic) {
                $("#AddPicError").text("Image is required.");
                isValid = false;
            } else if (!imageTypes.includes(profilePic.type)) {
                $("#AddPicError").text("Only JPEG, PNG, and WebP images are allowed.");
                isValid = false;
            } else {
                $("#AddPicError").text("");
            }
        }
        if (!isValid) return;

        // Prepare form data
        const formData = new FormData();
        formData.append("Name", name);
        formData.append("EmailAddress", email);
        formData.append("PhoneNumber", phone);
        formData.append("Address", address);
        formData.append("UserRole", "User");
        formData.append("Password", password);
        formData.append("UserPic", profilePic);
        if (userID) {
            // Update existing user
            formData.append("UserId", userID);
            const selectedFile = $("#fileInputUser")[0].files[0];
            // Only append if user selected a new file
            if (selectedFile) {
                formData.append("UserPic", selectedFile);
            }
            $.ajax({

                url: connection + 'api/Stream/UpdateUserProfile',
                type: "POST",
                contentType: false,
                processData: false,
                data: formData,
                success: function () {
                    Swal.fire({
                        icon: 'success',
                        title: 'Success!',
                        text: 'User updated successfully.',
                        confirmButtonColor: '#3085d6',
                        confirmButtonText: 'OK'
                    }).then(() => {
                        $("#AddUser")[0].reset();
                        $('#UserProfilePic').attr('src', 'https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg');
                        window.location.href = "/Admin/GetAllUsersAdmin";
                    });
                },
                error: function (xhr, status, error) {
                    console.error("Update Failed:", xhr.responseText || error);
                    alert("Failed to update user profile.");
                }
            });
        }
        else {


            $.ajax({
                url: connection + 'api/Stream/CreateNewUserStream',
                type: "POST",
                contentType: false,
                processData: false,
                data: formData,
                success: function () {
                    validateEmail(email)
                    Swal.fire({
                        icon: 'success',
                        title: 'Success',
                        text: 'User created successfully.',
                        confirmButtonColor: '#3085d6',
                        confirmButtonText: 'OK'
                    }).then(() => {
                        $("#AddUser")[0].reset();
                        $('#UserProfilePic').attr('src', 'https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg');
                        $("#UserEmailError").text(""); // Clear any previous email error
                    });
                },
                error: function (xhr, status, error) {
                    let responseMessage = "";
                    try {
                        const response = JSON.parse(xhr.responseText);
                        responseMessage = response.message || "";
                    } catch (_) {
                        responseMessage = xhr.responseText;
                    }

                    if (xhr.status === 409 || responseMessage.includes("Email")) {
                        $("#UserEmailError").text("Email already exists.");
                    } else {
                        console.error("Creation Failed:", xhr.responseText || error);
                        alert("Failed to create user.");
                    }
                }
            });
        }
    });

  


});
function validateEmail(email) {
    if (!email) return "Email is required.";
    if (!email.includes("@")) return "Email must contain '@' symbol.";

    // Basic regex to check general email pattern
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!emailRegex.test(email)) {
        return "Invalid email format.";
    }

    return ""; // no error
}