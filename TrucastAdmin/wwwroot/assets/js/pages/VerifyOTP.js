$(document).ready(function () {
    let connection = getAPIConnection();
    let logoutLocation = getApplicationConnection();
    
    var DelState = localStorage.getItem("TempEmail"); 
    if (DelState === undefined || DelState === '' || DelState === null) {
        alert('You are not autorized to visit the page. Please try to resend otp again.')
        window.location.href = logoutLocation+"Admin/ForgotPassword"
    }
    $("#btnConfirmEmailOtp").click(function () {
        $(".loader").fadeIn("slow");
        ConfirmEmailOtp();
    });
    $("#btnResendOTP").click(function () {
        $(".loader").fadeIn("slow");
        ResendOTP();
    });
    //$(document).on("paste", "#otp1", function (event) {
    //    var inputField = $(this);
        
    //    var pastedText = (event.originalEvent || event).clipboardData.getData('text/plain');
    //    if (pastedText.length == 4) {
    //        event.preventDefault();
    //    }
    //    else {
    //        event.preventDefault();
    //    }
    //});
    window.moveToNext = function (currentInput, nextInputId) {
        const value = currentInput.value;

        if (!/^\d$/.test(value)) {
            currentInput.value = ''; // Clear the input if it's not a number
            return;
        }
        if (currentInput.value.length === currentInput.maxLength) {
            if (nextInputId) {
                document.getElementById(nextInputId).focus();
            }
        }
    }
    function ConfirmEmailOtp() {
        $("#rglobalSuccess").text("");
        var digit1 = $("#otp1").val();
        var digit2 = $("#otp2").val();
        var digit3 = $("#otp3").val();
        var digit4 = $("#otp4").val();
        var EmailId = localStorage.getItem("TempEmail");
        $(".loader").fadeOut("slow");
        var enteredOtp = digit1 + digit2 + digit3 + digit4;
        
        var model = {};
        model.UserId= EmailId;
        model.OTP= enteredOtp;
        model.type= "forgot";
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
                        localStorage.removeItem("TempEmail");
                        localStorage.setItem("jwtToken",obj.Token);
                        window.location.href = "/Admin/ResetPassword";
                    }
                    else
                        if (obj.StatusCode == 400) {
                            
                            if (obj.Message == 'OTP is not generated for this user') {
                                window.location.href = "/Admin/ForgotPassword";
                                alert('OTP is not generated for this user. Try generate again')
                                
                            }
                            else {
                                $("#otpError").text(obj.Message);
                            }
                        }
                        else {
                            window.location.href = "/Admin/ForgotPassword";
                            alert('An error occurred while processing request. Try generate again')
                        }
                }
            }
        };
        request.open("POST", connection + "api/Account/VerifyOTP", true);
        request.setRequestHeader("Content-Type", "application/json;charset=UTF-8"); 
        request.send(JSON.stringify(model));
    }
    function ResendOTP() {
        var EmailId = localStorage.getItem("TempEmail");
        $(".loader").fadeIn("slow");
        $("#rglobalSuccess").text("");
        $("#otp1").val('');
        $("#otp2").val('');
        $("#otp3").val('');
        $("#otp4").val('');
        $("#otpError").text('');
        
        var model = {};
        model.UserId = EmailId;
        model.type = "forgot";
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
                        $("#rglobalSuccess").text("OTP Resent Please check your email.");
                        $("#otp1").val('');
                        $("#otp2").val('');
                        $("#otp3").val('');
                        $("#otp4").val('');
                        $("#otpError").text('');
                    }
                        else {
                            window.location.href = "/Admin/ForgotPassword";
                            alert('An error occurred while processing request. Try generate again')
                        }
                }
            }
        };
        request.open("POST", connection + "api/Account/ResendOTP", true);
        request.setRequestHeader("Content-Type", "application/json;charset=UTF-8");
        request.send(JSON.stringify(model));
    }
});
