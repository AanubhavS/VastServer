$(document).ready(function () {
    let connection = getAPIConnection();
    var jwtToken = localStorage.getItem('jwtToken');
    var counter = 1;
    if (!jwtToken) {
        window.location.href = "/";
        return;
    }

    var page = 1; // Current page
    var pageSize = 10; // Number of users per page
    var isFetching = false; // Prevent multiple simultaneous fetches
    var hasMoreData = true; // Flag to check if more data is available
    var searchQuery = ''; // Store the search query

    // Function to fetch and display the user list
   

    function fetchUsers() {
        if (isFetching || !hasMoreData) return; // Avoid multiple simultaneous requests or fetching when no data is left

        isFetching = true;
        $.ajax({
            /*url: `https://trukastapps.augursapps.com/api/Admin/GetAllUsersAdminPagination?page=${page}&pageSize=${pageSize}&searchQuery=${searchQuery}`,*/
            url: connection + `api/Admin/GetAllUsersAdminPagination?page=${page}&pageSize=${pageSize}&searchQuery=${searchQuery}`,
            type: 'GET',
            headers: { 'Authorization': 'Bearer ' + jwtToken },
            success: function (response) {
                if (response.Status === 200) {
                    if (response.Details.length < pageSize) {
                        hasMoreData = false; // No more data if fewer than pageSize users returned
                        hideNoSongsMessage();
                    }
                    displayUsers(response.Details);
                    page++; // Increment page for the next fetch
                } else {
                    alert('Error fetching users: ' + response.Message);
                }
            },
            error: function () {
                //alert('An error occurred while fetching the data.');
                displayNoSongsMessage();
            },
            complete: function () {
                isFetching = false; // Reset fetching flag
            }
        });
    }

    function hideNoSongsMessage() {
        $('.no-songs-message').hide(); // Hide the "No user found" message
    }

    function displayNoSongsMessage() {
        $('.channel-table-body').empty(); // Clear the table
        $('.no-songs-message').show(); // Show the "No user found" message
    }

    function displayUsers(users) {
        var tableBody = $('#userTable tbody');
        //  console.log(users);

        users.forEach(function (user, index) {

            //  var serialNumber = (page - 1) * pageSize + index + 1;

            var isActive = user.IsActiveStatus === 'Active' || user.IsActiveStatus === true;
            var statusClass = isActive ? 'badge-success' : 'badge-secondary';
            var statusText = isActive ? 'Active' : 'Inactive';
            var actionIconClass = isActive ? 'typcn typcn-trash text-danger' : 'typcn typcn-refresh text-info';
            var actionTitle = isActive ? 'Deactivate User' : 'Restore User';
            let profilePic = user.ProfilePic
                ? `${connection}/${user.ProfilePic}`
                : "https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg";
            if (user.UserRole.toLowerCase() !== "admin") {
                let uRole = user.UserRole.toLowerCase() === "user" ? "User" : "Radio User";
                var row = `
                 
                <tr data-user-id="${user.UserId}" class="shadow">
                    <td>${counter}</td>
                    <td>
                        <img class="profilePic" src="${profilePic}" style="width: 50px; height: 50px;"/>
                    </td>
                    <td>${user.FirstName}</td>
                    <td>${user.UserEmail}</td>
                    <td>${uRole}</td>
                    <td><span class="shadow badge ${statusClass}">${statusText}</span></td>
                    <td width="10%" class="text-center">
                    <span data-user-id="${user.UserId}" class="updateBtn" style="color:#563D7C; cursor:pointer; filter: drop-shadow(1px 6px 6px #4444dd); margin-right: 5px;" title="Add User">
                     <i class="typcn typcn-edit" ></i>
                    </span>
                        <span data-user-id="${user.UserId}" class="view-requested-songs" style="color:#563D7C; cursor:pointer; filter: drop-shadow(1px 6px 6px #4444dd); margin-right: 5px;" title="Requested Songs">
                            
                        <i class="fa-solid fa-music fa-xs" ></i>                         
                        </span>
                      
                        <span class="${actionIconClass} edit-user" data-user-id="${user.UserId}" style="cursor:pointer; filter: drop-shadow(1px 6px 6px #ff0000)" title="${actionTitle}"></span>
                    </td>
                </tr>
            `;

                tableBody.append(row);

                counter++;
            }

        });

        $(".updateBtn").on("click", function (e) {
            var userId = $(this).data('user-id');
            localStorage.setItem("userId", userId);
            window.location.href = "/Admin/AddUser";
        });
        $("#AddUserClick").click(function () {
            // Redirect to Register page
            localStorage.setItem("userId", "");
            window.location.href = "/Admin/AddUser"; // Change this path to match your actual route
        });
        bindEvents();
    }

    function bindEvents() {
        // Bind click event to edit user status
        $('.edit-user').off('click').on('click', function () {
            var userId = $(this).data('user-id');
            var userStatus = $(this).closest('tr').find('td:eq(4)').text().trim(); // Get current user status from table

            // Update modal content based on the current status of the user
            if (userStatus === 'Active') {
                $('#userStatusModalLabel').text('Are you sure you want to set this user as Inactive?');
                $('#confirmActiveBtn').text('Inactive');
            } else {
                $('#userStatusModalLabel').text('Are you sure you want to set this user as Active?');
                $('#confirmActiveBtn').text('Active');
            }

            $('#userStatusModal').data('userId', userId).modal('show'); // Open the modal
        });

        // Handle click event for "Requested Songs" icon
        $('.view-requested-songs').off('click').on('click', function () {
            var userId = $(this).data('user-id');
            // Navigate to the RequestedSongs view with the userId
            window.location.href = `/RequestedSongs/${userId}`;
        });
    }

    // Handle Update button click in the modal
    $('#confirmActiveBtn').click(function () {
        var userId = $('#userStatusModal').data('userId');
        var isActive = $(this).text() === "Active"; // Set to Active if button text is "Active"

        $.ajax({
            /*url: 'https://trukastapps.augursapps.com/api/Admin/DeleteRestoreUserAccountAdmin',*/
            url: connection + 'api/Admin/DeleteRestoreUserAccountAdmin',
            type: 'POST',
            contentType: 'application/json',
            headers: { "Authorization": "Bearer " + jwtToken },
            data: JSON.stringify({ UserId: userId, IsActive: isActive }),
            success: function (response) {
                alert(response.Message);
                $('#userStatusModal').modal('hide'); // Close the modal
                $('#userTable tbody').empty(); // Clear the table
                page = 1; // Reset pagination
                hasMoreData = true;
                fetchUsers(); // Refresh the user list
            },
            error: function () {
                alert('An error occurred while updating the user status.');
            }
        });
    });

    // Close the modal if the Cancel button or modal close button is clicked
    $('#confirmInactiveBtn, #modalCloseBtn').click(function () {
        $('#userStatusModal').modal('hide'); // Close the modal
    });

    // Search functionality
    $('#inpSearch').on('input', function () {
        searchQuery = $(this).val().toLowerCase();
        $('#userTable tbody').empty(); // Clear the table before re-fetching
        page = 1; // Reset page to 1
        hasMoreData = true; // Allow fetching more data
        fetchUsers(); // Fetch users with the new search query
    });

    // Infinite scroll event
    $('.table-responsive').on('scroll', function () {
        var scrollTop = $(this).scrollTop();
        var scrollHeight = $(this)[0].scrollHeight;
        var containerHeight = $(this).height();

        if (scrollTop + containerHeight >= scrollHeight - 50) {
            fetchUsers(); // Fetch more users when reaching the bottom
        }
    });

    fetchUsers(); // Initial fetch
});
