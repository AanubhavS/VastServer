$(document).ready(function () {
    let connection = getAPIConnection();
    let logoutLocation = getApplicationConnection();
    let UserRole;
    let UserId = localStorage.getItem("UserId");
    let jwtToken ;
    window.validateNumber = function (e) {
        const pattern = /^[0-9]$/;
        return pattern.test(e.key);
    };
    window.ValidateEmail = function (inputText) {
        var mailformat = /^([a-zA-Z0-9_\.\-])+\@(([a-zA-Z0-9\-])+\.)+([a-zA-Z0-9]{2,4})+$/;
        return mailformat.test(inputText);
    }

    $('.navbar-toggler').on('click', function () {
        $('body').toggleClass('sidebar-icon-only');
        // Add any additional toggle logic here
    });
    const urlParams = new URLSearchParams(window.location.search);
    const urlToken = urlParams.get("token");

    if (urlToken) {
        localStorage.setItem("jwtToken", urlToken);
        jwtToken = urlToken;
    }
    else {
        jwtToken = localStorage.getItem("jwtToken");
        UserRole = localStorage.getItem("UserRole");
    }
    if (jwtToken == null || jwtToken == undefined || jwtToken == "") {
       window.location.href =  logoutLocation;
    }
   
    if (UserRole == "StreamKastUser") {
        $(".nav-item.classmenu").not(".active").not("#NavChannelList").not("#NavRequestedSongsList").hide();
        $("#NavUpDash").addClass("d-none");
        $("#NavChannelList").addClass("d-none");
        $("#NavUserMngt").addClass("d-none");
        $("#profileDropdown").css("pointer-events", "none");
        $(".brand-logo").css("pointer-events", "none");
        $('#btnAddChannel').addClass('d-none');
        $('#imgProfile').addClass('d-none');
        $("#NavRequestedSongsList").attr("href", "/Admin/RequestedSongsList?token="+jwtToken);
    }
    $('#layoutUserName').text(localStorage.getItem("Name"));
    $('#paraUserName').html(localStorage.getItem("Name"));

    $('#imgProfile').attr("src", localStorage.getItem("ProfilePic"));
    //$("#btnLogout").click(function () {
    $("#btnLogOut").on('click', function () {
       

        $.ajax({
            url: connection + 'Logout', // Adjust the URL according to your API route
            method: 'GET',
            headers: {
                'Authorization': 'Bearer ' + jwtToken // Pass the JWT token in the Authorization header
            },
            success: function (response) {
                if (response.StatusCode === 200) {
                    $(".loader").fadeOut("slow");
                    alert(response.Message);
                    window.location.href = logoutLocation;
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
    });
    $("#btnLogOutSideBar").on('click', function () {


        $.ajax({
            url: connection + 'Logout', // Adjust the URL according to your API route
            method: 'GET',
            headers: {
                'Authorization': 'Bearer ' + jwtToken // Pass the JWT token in the Authorization header
            },
            success: function (response) {
                if (response.StatusCode === 200) {
                    $(".loader").fadeOut("slow");
                    alert(response.Message);
                    localStorage.clear();
                    window.location.href = logoutLocation;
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
    });
    
});
