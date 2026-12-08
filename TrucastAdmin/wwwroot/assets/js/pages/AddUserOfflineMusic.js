$(document).ready(function () {
    let connection = getAPIConnection();
    let jwtToken = localStorage.getItem("jwtToken");
    let userId = [];
    $("#channelDropdown").select2({
        placeholder: " -- Select Channel --",
        allowClear: true,
        width: "100%" // ensures it stretches to container
    });
    // Initialize Select2
    $("#userDropdown").select2({
        placeholder: " -- Select Users --",
        allowClear: true,
        width: "100%" // ensures it stretches to container
    });
    $('#loader').show();
    getChannelList();
    function getUserList() {
        $.ajax({
            url: connection + 'api/Admin/GetAllUsersAdmin',
            type: "GET",
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (data) {
                const dropdown = $("#userDropdown");
                const users = Array.isArray(data.Details) ? data.Details : data;
                userId.length = 0;
                if (!users || users.length === 0) {
                    dropdown.html('<option value="">-- No users found --</option>');
                    $('#loader').hide();
                    return;
                  
                }

                dropdown.empty();
               
                $.each(users, function (i, user) {
                    if (user.UserRole === 2) {
                        dropdown.append(
                            $("<option>").val(user.UserId).text(user.FirstName)
                        );
                    }
                });

                // Refresh Select2 after loading options
                dropdown.trigger('change');
            },
            error: function (err) {
                console.error("Error loading users:", err.status, err.responseText);
                $(".UserNameError").text("Failed to load users.").show();
            }
        });
    }
    function getChannelList() {
        $.ajax({
            url: connection + 'api/Admin/GetAllChannelOfflineMusic',
            type: "GET",
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (data) {
                const dropdown = $("#channelDropdown");
                const channels = Array.isArray(data.Details) ? data.Details : data;
                if (!channels || channels.length === 0) {
                    dropdown.html('<option value="">-- No channel found --</option>');
                    $('#loader').hide();
                    return;
                   
                }

                dropdown.empty();
               
                $.each(channels, function (i, channel) {
                    dropdown.append(
                        $("<option>").val(channel.ID).text(channel.ChannelName))

                });

                // Refresh Select2 after loading options
                dropdown.trigger('change');
            },
            error: function (err) {
                console.error("Error loading channels:", err.status, err.responseText);
                $(".UserNameError").text("Failed to load channels.").show();
            }
        });
    }
   

    $("#musicUploadButton").on("click", function () {
        $("#musicFolderInput").click();
    });

    // On folder selected
    $("#musicFolderInput").on("change", function () {
        const files = Array.from(this.files);
        $("#MusicUploadError").text("");

        if (files.length === 0) {
            resetFolderInput("Please select a folder.");
            return;
        }

        const mp3Files = files.filter(file => file.name.toLowerCase().endsWith(".mp3"));

        if (mp3Files.length === 0) {
            resetFolderInput("Only .mp3 files are allowed.");
            return;
        }

        const folderName = mp3Files[0].webkitRelativePath?.split("/")?.[0] ?? "Selected Folder";

        // Set first mp3 filename into input
        $("#musicFolderName").val(mp3Files[0].name);

    });

    function resetFolderInput(message) {
        $("#musicFolderInput").val("");
        $("#musicFolderName").val("");
        $("#MusicUploadError").text(message);
    }

    $("#AddMusic").on("submit", function (e) {
        $('#loader').show();
        e.preventDefault();
        //const userId = $("#userDropdown").val();
        
        const fileInput = $("#musicFolderInput")[0];
        const files = Array.from(fileInput.files);
        const mp3Files = files.filter(f => f.name.toLowerCase().endsWith(".mp3"));

        $(".UserNameError").text("");
        $("#MusicUploadError").text("");
        $("#ChannelNameError").text("");

        if (!userId || userId.length === 0) {
            $(".UserNameError").text("Please select at least one user.");
            $('#loader').hide();
            return;
           
        }

        //if (!userId) {
        //    $("#UserNameError").text("Please select a user.");
        //    return;
        //}

        if (mp3Files.length === 0) {
            $("#MusicUploadError").text("Please upload .mp3 file.");
            $('#loader').hide();
            return;
           
        }
        const formData = new FormData();
        formData.append("UserId", JSON.stringify(userId));
        formData.append("Music", mp3Files[0]); // Send ONLY ONE file

        $.ajax({
            url: connection +"api/Admin/UserOfflineMusic",
            type: "POST",
            data: formData,
            contentType: false,
            processData: false,
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (res) {
                // Check StatusCode with lowercase fallback
                if (res.StatusCode === 200 || res.statusCode === 200) {

                    Swal.fire({
                        title: "Success",
                        text: "Music uploaded successfully",
                        icon: "success"
                    }).then(() => {
                        // After OK → redirect
                        window.location.href = 'addUserOfflineMusic';
                    });

                    // Reset form fields
                    $("#musicFolderInput").val("");
                    $("#musicFolderName").val("");
                    $("#userDropdown").val("");
                    $("#channelDropdown").val("");

                } else {
                    Swal.fire("Error", res.Message || "Upload failed", "error");
                    $('#loader').hide();
                }
            },
            error: function (xhr) {
                console.error("Upload error:", xhr);
                Swal.fire("Error", "Server error occurred", "error");
            }
        });


    });
    $(document).on('click', '#toogleChannel', function () {
        $(this).addClass('btn-primary').removeClass('btn-light');
        $('#toogleUser').removeClass('btn-primary').addClass('btn-light');
        $('#channelList').removeClass('d-none');
        $('#userList').addClass('d-none');
        $(".UserNameError").text("");
        $("#MusicUploadError").text("");
        getChannelList();
    });
    $(document).on('click', '#toogleUser', function () {
        $(this).addClass('btn-primary').removeClass('btn-light');
        $('#toogleChannel').removeClass('btn-primary').addClass('btn-light');
        $('#channelList').addClass('d-none');
        $('#userList').removeClass('d-none');
        $(".UserNameError").text("");       
        $("#MusicUploadError").text("");
        getUserList();

    })
    $(document).on('change', '#channelDropdown', function () {
        var selectChannels = $(this).val();
        userId.length = 0;
        $.ajax({
            url: connection + 'api/Admin/GetUsersByChannel', 
            type: 'POST',
            headers: {
                "Authorization": "Bearer " + jwtToken
            },
            contentType: 'application/json',
            data: JSON.stringify(selectChannels),
            success: function (response) {
               
                if (response.Details && response.Details.length > 0) {                  
                    for (var i = 0; i < response.Details.length; i++) {
                        userId.push(response.Details[i]);
                    }
                }
            },
            error: function (err) {
                console.error("Error:", err.responseText);
            }
        });
    })
    $(document).on('change', '#userDropdown', function () {
        userId.length = 0;
        userId = $(this).val();
    })
});