
$(document).ready(function () {
    let connection = getAPIConnection();
    var jwtToken = localStorage.getItem('jwtToken');
    var allUsers = []; // store all users

    // Load users on page load
    fetchUsers();
   
    // When user types in search bar
    $('#inpSearch').on('input', function () {
        const searchTerm = $(this).val().toLowerCase();
        const filteredUsers = allUsers.filter(user =>
            user.UserName && user.UserName.toLowerCase().includes(searchTerm)
        );
        displayUsers(filteredUsers);
    });

    function fetchUsers() {
        $.ajax({
            url: connection+"api/Admin/GetAllUserOfflineMusic",
            type: "GET",
            headers: {
                'Authorization': "Bearer " + jwtToken
            },
            success: function (response) {
                if (response.StatusCode === 200 && response.Details) {
                    allUsers = response.Details; // store full list
                    displayUsers(allUsers); // display all by default
                } else {
                    console.error("Error fetching user music data:", response.Message);
                }
            },
            error: function (xhr) {
                console.error("AJAX error:", xhr.responseText);
            }
        });
    }

    function displayUsers(users) {
        var tableBody = $('#userMusic tbody');
        tableBody.empty(); // clear previous content
        let counter = 1;

        users.forEach(function (user) {
            let musicUrl = user.Music
                ? user.Music
                : "https://trukastapps.augursapps.com/NoMusic.Mp3";

            var row = `
                <tr class="shadow" data-user-id="${user.UserId}">
                    <td>${counter}</td>
                    <td>${user.UserName}</td>
                    <td>
                        <audio controls style="width:100%;height: 40px;">
                            <source src="${musicUrl}" type="audio/mpeg">
                            Your browser does not support the audio element.
                        </audio>
                    </td>
                </tr>
            `;

            tableBody.append(row);
            counter++;
        });
        bindAudioHandlers();
       
    }
    function bindAudioHandlers() {
        var $audios = $("audio");
        $audios.off("play").on("play", function () {
            var currentAudio = this;
            $audios.each(function () {
                if (this !== currentAudio) {
                    this.pause();
                }
            });
        });
        $('#loader').hide();
    }
});

