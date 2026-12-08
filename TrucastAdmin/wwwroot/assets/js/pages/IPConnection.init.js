
function getAPIConnection() {
    if (window.location.hostname === "localhost" || window.location.hostname === "127.0.0.1") {
        return "https://localhost:7022/";
    }
    else if (window.location.hostname == "trukastadmin.augursapps.com") {
        return "https://trukastapps.augursapps.com/"
    }
    else if (window.location.hostname == "api.trucastserver.com") {
        return "https://api.trucastserver.com/"
    }
    else {
        return "https://api.trucastserver.com/";
    }
}

function getApplicationConnection() {
    if (window.location.hostname === "localhost" || window.location.hostname === "127.0.0.1") {
        return "https://localhost:7163/";
    } 
    else if (window.location.hostname == "trukastadmin.augursapps.com") {
            return "https://trukastadmin.augursapps.com/"
    }
    else if (window.location.hostname == "admin.trucastserver.com") {
        return "https://admin.trucastserver.com/"
    }
    else {
        return "https://admin.trucastserver.com/";
    }


}
