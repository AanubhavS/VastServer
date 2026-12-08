$(document).ready(function () {
    let connection = getAPIConnection();
    let logoutLocation = getApplicationConnection();
    
    var DelState = localStorage.getItem("jwtToken"); 
    if (DelState === undefined || DelState === '' || DelState === null) {
        alert('You are not autorized to visit the page.')
        window.location.href = logoutLocation;
    }
    $("#btnresetpassword").click(function () {
        $(".loader").fadeIn("slow");
        ResetPassword();
    });
    $("#btnchangepassword").click(function () {
        $(".loader").fadeIn("slow");
        ChangePassword();
    });
    $(document).on("keypress", "#confirmpassword,#newpassword,#Forgotnewpassword,#Forgotconfirmpassword", function (event) {
        var currentValue = $(this).val();
        if (currentValue.length >= 50) {
            event.preventDefault();
        }
    });
    $(document).on("paste", "#confirmpassword,#newpassword,#Forgotnewpassword,#Forgotconfirmpassword", function (event) {
        event.preventDefault();

    });
    function ResetPassword() {

        let jwtToken = localStorage.getItem("jwtToken");
        var newPassword = $("#Forgotnewpassword").val().trim();
        var confirmPassword = $("#Forgotconfirmpassword").val().trim();
        $(".loader").fadeOut("slow");
        if (newPassword.length < 8) {
            $("#SpnForgotNewPassword").html('Password length must be 8 or more')
            //Swal.fire({
            //    title: "Password length must be 8",
            //    icon: "warning",
            //    confirmButtonColor: "#556ee6"
            //});
            return;
        }
        else
            if (newPassword === confirmPassword) {
                var model = new FormData();
                model.NewPassword = newPassword;
                model.type = "forgot"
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
                                window.location.href = logoutLocation
                                alert('Password Reset successfully. Login with your credentials');
                               
                            }
                            else
                                if (obj.StatusCode == 201) {
                                    $("#ResetglobalError").text(obj.message);

                                }
                                else {
                                    $("#ResetglobalError").text("An error occurred while processing request");
                                 }
                        }
                    }
                };
                request.open("POST", connection + "api/User/ChangeUserPassword");
                request.setRequestHeader("Authorization", "Bearer " + jwtToken);
                request.setRequestHeader("Content-Type", "application/json;charset=UTF-8");
                request.send(JSON.stringify(model));
            } else {
                $("#ResetglobalError").text('The new password and confirm password do not match. Please try again.');
            }
    }
    function ChangePassword()
 {

        let jwtToken = localStorage.getItem("jwtToken");
        var currPassword = $("#currpassword").val().trim();
        var newPassword = $("#newpassword").val().trim();
        var confirmPassword = $("#confirmpassword").val().trim();
        $("#ChangeglobalError").text('');
        $("#ChangeglobalSuccess").text('');
        $("#currpassword").next().html('')
        $("#SpnNewPassword").html('')
        $(".loader").fadeOut("slow");
        if (currPassword === undefined || currPassword === '' || currPassword === null) {
            $("#currpassword").next().html('Please enter current password');
            return;
        }
else if (newPassword.length < 8) {
            $("#SpnNewPassword").html('Password length must be 8 or more');
            return;
        }
        else
            if (newPassword === confirmPassword) {
                var model = new FormData();
                model.CurrentPassword = currPassword;
                model.NewPassword = newPassword;
                model.type = ""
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
                                $("#ChangeglobalSuccess").text('Password changed successfully.');
                            }
                            else {
                                if (obj.StatusCode == 201) {
                                    $("#ChangeglobalError").text(obj.Message);

                                }

                                else {
                                    if (obj.StatusCode == 404) {
                                        $("#ChangeglobalError").text(obj.Message);

                                    }
                                    else
                                    {
                                        $("#ChangeglobalError").text("An error occurred while processing request");
                                    }
                                    //Swal.fire({
                                    //    title: "An error occurred while processing request",
                                    //    icon: "warning",
                                    //    confirmButtonColor: "#556ee6"
                                    //});
                                }
                            }
                        }
                    }
                };
                request.open("POST", connection + "api/User/ChangeUserPassword");
                request.setRequestHeader("Authorization", "Bearer " + jwtToken);
                request.setRequestHeader("Content-Type", "application/json;charset=UTF-8");
                request.send(JSON.stringify(model));
            } else {
                $("#ChangeglobalError").text('The new password and confirm password do not match. Please try again.');
            }
    }
});
