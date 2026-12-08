$(document).ready(function () {
    debugger;
    let connection = getAPIConnection();
    console.log(connection);
    let jwtToken;
    const tbody = $('#channel-table-body');
    let currentPage = 1;
    let isLoading = false;
    let UserRole = localStorage.getItem("UserRole");
    const urlParams = new URLSearchParams(window.location.search);
    const urlToken = urlParams.get("token");

    if (urlToken) {
        localStorage.setItem("jwtToken", urlToken);
        jwtToken = urlToken;
        //GetExternalUserRole()
    }
    else {
        jwtToken = localStorage.getItem("jwtToken");
    }
    if (!jwtToken) {
        alert("JWT token not found.");
    }
    // Trigger Add Channel button
    $('#btnAddChannel').on('click', function () {
        window.location.href = "../Admin/AddChannel";
    });
    //function GetExternalUserRole() {
    //    $.ajax({
    //        url: connection + 'api/ChannelDetails/GetTokenRole',
    //        type: "GET",
    //        headers: {
    //            'Authorization': 'Bearer ' + jwtToken
    //        },
    //        success: function (response) {
    //            localStorage.setItem("UserRole", response);
    //            UserRole = localStorage.getItem("UserRole");
    //            if (UserRole == "StreamKastUser") {
    //                $(".nav-item.classmenu:not(.active)").hide();
    //                $("#NavUpDash").addClass("d-none");
    //                $("#NavChannelList").addClass("d-none");
    //                $("#NavUserMngt").addClass("d-none");
    //                $("#profileDropdown").css("pointer-events", "none");
    //                $(".brand-logo").css("pointer-events", "none");
    //                $('#btnAddChannel').addClass('d-none');
    //            }
    //        },
    //        error: function (xhr) {
    //            console.error("AJAX error:", xhr.responseText);
    //            window.location.href = logoutLocation;
    //        }

    //    })
    //}
    // Load initial data
    loadChannelData(true);

    // Infinite scrolling in the table container
    $('.fixed-header-table').scroll(function () {
        if ($(this).scrollTop() + $(this).innerHeight() >= this.scrollHeight - 50) {
            if (!isLoading) {
                currentPage++;
                loadChannelData(false);
            }
        }
    });

    // Search functionality
    $('#inpSearch').on('keyup', function () {
        currentPage = 1;
        loadChannelData(true);
    });
    $('#spnSearch').on('click', function () {
        currentPage = 1;
        loadChannelData(true);
    });
    $(document).on('click', '.typcn-trash', function () {
        const channelId = $(this).data('channel-id');
        // Store the channel ID in the modal for later use
        $('#confirmActiveBtn').data('channel-id', channelId);
        // Open the modal
        $('#userStatusModal').modal('show');
    });

    // Delete button inside the modal
    $('#confirmActiveBtn').on('click', function () {
        const button = $(this); // Reference the Delete button
        const channelId = button.data('channel-id');
        var model = { ID: parseInt(channelId) };


        // Disable the button to prevent multiple clicks
        button.prop('disabled', true);

        $.ajax({
            url: connection + `api/ChannelDetails/DeleteChannelDetailsById`,
            data: JSON.stringify(model),
            method: 'POST',
            contentType: "application/json",
            headers: { 'Authorization': 'Bearer ' + jwtToken },
            success: function (response) {
                if (response.Status === 200) {
                    alert('Channel deleted successfully');
                    currentPage = 1;
                    loadChannelData(true);
                    $('#userStatusModal').modal('hide');
                } else if (response.Status === 404) {
                    console.error("Channel not found");
                } else {
                    console.error("Failed to delete channel");
                }
            },
            error: function (xhr, status, error) {
                console.error("Error occurred:", error);
                currentPage = 1;
                loadChannelData(true);
            },
            complete: function () {
                // Enable the button again after the request completes
                button.prop('disabled', false);
            }
        });
    });
  
    // Load channel data with pagination
    function loadChannelData(isClear) {
        isLoading = true;
        let url = connection + `api/ChannelDetails/GetChannelDetailsWithScroll?pageNumber=${currentPage}&pageSize=10`;

        if ($('#inpSearch').val().trim().length > 0) {
            url = connection + `api/ChannelDetails/GetChannelDetailsWithScroll?filterItem=${$('#inpSearch').val().trim()}&pageNumber=${currentPage}&pageSize=10`;
        }

        $.ajax({
            url: url,
            method: 'POST',
            headers: { 'Authorization': 'Bearer ' + jwtToken },
            success: function (response) {
                if (response.Status === 200) {
                    let rawHTML = '';
                    let counter = (currentPage - 1) * 10;                    
                    response.Details.forEach((channel, index) => {
                        rawHTML += `
                            <tr class="shadow">
                                <td width="5%">${index + counter + 1}</td>
                                <td width="35%">
                                    <a href="/EditChannel/${channel.ID}" style="text-decoration: underline;">${channel.ChannelName}</a>
                                </td>
                                <td width="45%">${channel.Description || ""}</td>
                                <td width="15%">
                                    <a href="/EditChannel/${channel.ID}" class="typcn typcn-edit text-info" title="Edit" style="color:black; filter: drop-shadow(1px 6px 6px #4444dd); margin-right: 5px;"></a>
                                    <a href="javascript:void(0)" class="typcn typcn-trash text-danger" title="Delete" data-channel-id="${channel.ID}" style="color:black; filter: drop-shadow(1px 6px 6px #ff0000);"></a>
                                </td>
                            </tr>`;
                    });
                    var role = response.Role;
                    if (role == "StreamKastUser") {
                        localStorage.setItem("UserRole", "StreamKastUser");
                        var userName = response.UserName;
                        $(".nav-item.classmenu").not(".active").not("#NavChannelList").not("#NavRequestedSongsList").hide();
                        $("#NavUpDash").addClass("d-none");
                        $("#NavChannelList").addClass("d-none");
                        $("#NavUserMngt").addClass("d-none");
                        $("#profileDropdown").css("pointer-events", "none");
                        $(".brand-logo").css("pointer-events", "none");
                        $('#btnAddChannel').addClass('d-none');
                        $('#imgProfile').addClass('d-none');
                        $('#layoutUserName').text(userName);
                        $('#paraUserName').text(userName);
                        localStorage.setItem("Name", userName);
                        $("#NavRequestedSongsList a")
                            .attr("href", "/Admin/RequestedSongsList?token=" + jwtToken);
                        $("#NavChannelList a")
                            .attr("href", "/Admin/ChannelList?token=" + jwtToken);

                    }
                    // If it's a new search or first load, clear existing content
                    if (isClear) {
                        tbody.html('');
                    }

                    tbody.append(rawHTML);
                    isLoading = false;
                } else if (response.Status === 404) {
                    if (isClear) {
                        tbody.html('<tr><td colspan="4">No Data Available</td></tr>');
                    }
                    isLoading = false;
                } else {
                    console.error("Failed to retrieve channel details");
                }
            },
            error: function (xhr, status, error) {
                console.error("Error occurred:", error);
            }
        });
    }
});
