$(document).ready(function () {   
    let connection = getAPIConnection();
    let logoutLocation = getApplicationConnection();   
    let jwtToken = localStorage.getItem("jwtToken");
    window.Location.href = logoutLocation;
    var request = new XMLHttpRequest();
    var formData = new FormData();
    request.onreadystatechange = function () {
        if (request.readyState === XMLHttpRequest.DONE) {
            window.location.href = logoutLocation;
        }
    };

    request.open("POST", connection + "Logout");
    request.setRequestHeader("Authorization", "Bearer " + jwtToken);
    request.send();
});
