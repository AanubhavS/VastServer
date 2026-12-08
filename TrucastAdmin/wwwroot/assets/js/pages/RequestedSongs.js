$(document).ready(function () {
    let connection = getAPIConnection();
    var jwtToken = localStorage.getItem('jwtToken');
    var userId = window.location.pathname.split('/').pop(); // Extract UserId from the URL

    if (!jwtToken) {
        alert('JWT token not found in localStorage.');
        return;
    }

    var allSongs = [];  // To store all fetched songs

    // Function to fetch and display requested songs for the user
    function fetchRequestedSongs() {
        $.ajax({
            /*url: 'https://trukastapps.augursapps.com/api/ChannelDetails/GetRequestedSongByUserId',*/
            url: connection + 'api/ChannelDetails/GetRequestedSongByUserId',
            type: 'POST',
            headers: { 'Authorization': 'Bearer ' + jwtToken },
            contentType: 'application/json',
            data: JSON.stringify({ "UserID": userId }),
            success: function (response) {
                if (response.Status === 200) {
                    if (response.Details && response.Details.length === 0) {
                        // If no requested songs, display a "No requested songs" message
                        displayNoSongsMessage();
                    } else {
                        allSongs = response.Details; // Store the songs data
                        hideNoSongsMessage();
                        // Otherwise, display the requested songs
                        displayRequestedSongs(allSongs);
                    }
                } else {
                    // Handle unsuccessful response (not 200 status)
                    alert('Error fetching requested songs: ' + response.Message);
                }
            }
        });
    }

    function displayRequestedSongs(songs) {
        var tableBody = $('.channel-table-body');
        tableBody.empty(); // Clear existing rows

        songs.forEach(function (song, index) {
            var serialNumber = index + 1;
            var audioPlayer = "";
            if (song.IsAudio) {
                audioPlayer = `
        <audio controls style="width:100%;;height: 40px;">
            <source src="${song.AudioUrl}" type="audio/mpeg">
            Your browser does not support the audio element.
        </audio>
    `;
            }

            var row = `
<tr class="shadow">
<td>${serialNumber}</td>
<td>${song.SongName}</td>
<td>${song.ChannelName}</td>
<td> ${audioPlayer}
</td>
</tr>
`;
            tableBody.append(row);
        });
    }

    function hideNoSongsMessage() {
        $('.no-songs-message').hide(); // Hide the "No requested songs" message
    }

    function displayNoSongsMessage() {
        $('.channel-table-body').empty(); // Clear the table
        $('.no-songs-message').show(); // Show the "No requested songs" message
    }

    // Search functionality to filter songs by SongName
    $('#inpSearch').on('input', function () {
        var searchQuery = $(this).val().toLowerCase(); // Get the search input value and convert it to lowercase
        var filteredSongs = allSongs.filter(function (song) {
            return song.SongName.toLowerCase().includes(searchQuery); // Filter songs based on SongName
        });

        if (filteredSongs.length === 0) {
            displayNoSongsMessage(); // Display message if no songs match the search
        } else {
            hideNoSongsMessage(); // Hide the message if there are matching songs
            displayRequestedSongs(filteredSongs); // Display the filtered songs
        }
    });

    fetchRequestedSongs(); // Call the function to fetch requested songs
});
