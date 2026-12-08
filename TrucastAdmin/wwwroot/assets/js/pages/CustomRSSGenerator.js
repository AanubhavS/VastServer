$(document).ready(function () {
    let connection = getAPIConnection(); // Base URL
    let jwtToken = localStorage.getItem("jwtToken");
    let channelId = localStorage.getItem("ChannelId");
    let channelName = localStorage.getItem("ChannelName");
    let rsslevel = localStorage.getItem("Level");
    let validImageTypes = ["jpg", "jpeg", "png", "webp"];
    const urlPattern = /^(https?:\/\/)([a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(\/[^\s]*)?$/;
    $('.headingtitle').text("Custom RSS Generator - " + channelName);

    $(document).on('click', '#AddImageUploadButton', function () {
        $('#AddfileInputImage').click();
    });
    $("#AddfileInputImage").change(function () {
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#AddImagefileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#AddImage").attr('src', e.target.result);
            }
            reader.readAsDataURL(this.files[0]);
        }
        else {
            Swal.fire("Warning", "Please upload a valid image file (JPEG, PNG or WebP).", "warning");
            $(this).val("");
            $("#AddImagefileName").val("");
        }
    });
    $(document).on('click', '#btnSaveSetting', function () {
        let isValid = true;
        let title = $("#title").val();
        let headline = $("#Headline").val();
        let description = $("#Description").val();
        let image = $("#AddfileInputImage")[0]?.files[0];
        let link = $("#Link").val();
        let published = $("#Published").val();
        let channel = channelId;
        let isTop;
        let isBottom;
        if (rsslevel == "top") {
            isBottom = false;
            isTop = true;
        } else {
            isBottom = true;
            isTop = false;
        }
       
        if (!image) {
            Swal.fire("Warning", "Please enter image.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (image) {
            const extension = image.name.split('.').pop().toLowerCase();
            if (!validImageTypes.includes(extension)) {
                Swal.fire("Warning", "Please upload a valid image file (JPEG, PNG, or WebP).", "warning");
                return;
            }
        }
        
        if (title == "") {
            Swal.fire("Warning", "Please enter title.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (headline == "") {
            Swal.fire("Warning", "Please enter headline.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (description == "") {
            Swal.fire("Warning", "Please enter description.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (link == "") {
            Swal.fire("Warning", "Please enter link.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (published == "") {
            Swal.fire("Warning", "Please enter published date.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (!urlPattern.test(link)) {
            Swal.fire("Warning", "Please enter a valid Link (e.g., https://www.example.com).", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (published) {
            const selectedDate = new Date(published);
            const today = new Date();

            selectedDate.setHours(0, 0, 0, 0);
            today.setHours(0, 0, 0, 0);

            if (selectedDate < today) {
                Swal.fire("Warning", "Publish date must not be before today.", "warning");
                isValid = false;
                return;
            } else {
                isValid = true;
            }
        }
        if (isValid) {
            var formData = new FormData();
            formData.append("Title", title);
            formData.append("Headline", headline);
            formData.append("Description", description);
            formData.append("Image", image);
            formData.append("Link", link);
            formData.append("PublishedDate", published);
            formData.append("ChannelId", channel);
            formData.append("IsTop", isTop);
            formData.append("IsBottom", isBottom);
            $.ajax({
                url: connection + "api/ChannelDetails/SaveCustomRSSFeed",
                type: "POST",
                contentType: false,
                processData: false,
                data: formData,
                headers: {
                    'Authorization': 'Bearer ' + jwtToken
                },
                success: function (response) {
                    if (response.StatusCode == 200) {
                        Swal.fire("Success", response.Message, "success");
                        $('#title').val('');
                        $('#Headline').val('');
                        $('#Description').val('');
                        $('#Link').val('');
                        $('#Published').val('');
                        $('#AddImagefileName').val('');
                        $('#AddImage').attr('src', 'https://www.shutterstock.com/image-vector/image-icon-trendy-flat-style-600nw-643080895.jpg');
  $('#AddfileInputImage').val('');
                    }
                    else {
                        Swal.fire("Error", response.Message, "error");
                    }
                    GetAllRssFeeds();
                },
                error: function (error) {
                    Swal.fire("Error", "An error occurred while saving the RSS feed.", "error");
                    console.log(error);
                }
            });
        }
    })
    function GetAllRssFeeds() {
        var isTop = (rsslevel === "top") ?? false;

        $.ajax({
            url: connection + "api/ChannelDetails/GetCustomRssFeed?channelId=" + channelId + "&isTopRss=" + isTop,
            type: "GET",
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (response) {
                if (response.StatusCode === 200 && response.Details.length > 0) {
                    $('#rsstablebody').empty();

                    for (let i = 0; i < response.Details.length; i++) {
                        const data = response.Details[i];

                        const row = `
        <tr>
            <td>${i + 1}</td>
            <td><img src="${data.RssImage}" alt="RSS Image" width="60" height="60"></td>
            <td>${data.Title || ''}</td>
            <td>${data.Headline || ''}</td>
            <td>${data.RssDescription || ''}</td>
            <td><a href="${data.Link}" target="_blank">${data.Link}</a></td>
            <td>${data.PublishedDate || ''}</td>
            <td>
                <a href="javascript:void(0)"
                   class="typcn typcn-edit text-info" 
                   title="Edit" data-id="${data.Id}" 
                   style="color:black; margin-right: 5px;">
                </a>
                <a href="javascript:void(0)" 
                   class="typcn typcn-trash text-danger" 
                   title="Delete" 
                   data-id="${data.Id}" 
                   style="color:black; ">
                </a>
            </td>
        </tr>`;
                        $('#rsstablebody').append(row);
                    }
                } else {
                    $('#rsstablebody').empty();
                    
                }
            },
            error: function (error) {
                console.error("Error fetching RSS feeds:", error);
                $('#rsstablebody').html('<tr><td colspan="8" class="text-danger text-center">Failed to load RSS feeds.</td></tr>');
            }
        });
    }

    GetAllRssFeeds();
    $(document).on('click', '.typcn-edit', function () {
        $('#btnSaveSetting').addClass('d-none');
        $('#btnUpdateSetting').removeClass('d-none');
        $('#btnCancel').removeClass('d-none');
        var id = $(this).data('id');

        $.ajax({
            url: connection + "api/ChannelDetails/GetCustomRssFeedById?id=" + id,
            type: "GET",
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (response) {
                if (response.StatusCode === 200 && response.Details) {
                    const data = response.Details
                    $('#title').val(data.Title);
                    $('#Headline').val(data.Headline);
                    $('#Description').val(data.RssDescription);
                    $('#Link').val(data.Link);
                    $('#Published').val(data.PublishedDate);
                    $('#AddImage').attr('src', data.RssImage);
                    $('#btnUpdateSetting').attr('data-id', data.Id);
                }
                else {
                    Swal.fire("Error", "Failed to fetch RSS feed details.", "error");
                }
            },
            error: function (error) {
                console.error("Error fetching RSS feed:", error);
                Swal.fire("Error", "An error occurred while fetching RSS feed details.", "error");
            }
        });
    });
    $(document).on('click', '.typcn-trash', function () {
        var id = $(this).data('id');
        Swal.fire({
            title: 'Are you sure?',
            text: "You won't be able to revert this!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#3085d6',
            cancelButtonColor: '#d33',
            confirmButtonText: 'Yes, delete it!'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: connection + "api/ChannelDetails/DeleteCustomRssFeed?id=" + id,
                    type: "POST",
                    headers: {
                        'Authorization': 'Bearer ' + jwtToken
                    },
                    success: function (response) {
                        if (response.StatusCode === 200) {
                            Swal.fire("Deleted!", response.Message, "success");
                            $('#btnSaveSetting').removeClass('d-none');
                            $('#btnUpdateSetting').addClass('d-none');
                            $('#btnCancel').addClass('d-none');
                            $('#title').val('');
                            $('#Headline').val('');
                            $('#Description').val('');
                            $('#Link').val('');
                            $('#Published').val('');
                            $('#AddImagefileName').val('');
                            $('#AddImage').attr('src', 'https://www.shutterstock.com/image-vector/image-icon-trendy-flat-style-600nw-643080895.jpg');
                            $('#btnUpdateSetting').attr('data-id', '');
                        } else {
                            Swal.fire("Error", response.Message, "error");
                        }
                        GetAllRssFeeds();
                    },
                    error: function (error) {
                        console.error("Error deleting RSS feed:", error);
                        Swal.fire("Error", "An error occurred while deleting the RSS feed.", "error");
                    }
                });
            }
        });
    });
    $(document).on('click', '#btnCancel', function () {
        $('#btnSaveSetting').removeClass('d-none');
        $('#btnUpdateSetting').addClass('d-none');
        $('#btnCancel').addClass('d-none');
        $('#title').val('');
        $('#Headline').val('');
        $('#Description').val('');
        $('#Link').val('');
        $('#Published').val('');
        $('#AddImagefileName').val('');
        $('#AddImage').attr('src', 'https://www.shutterstock.com/image-vector/image-icon-trendy-flat-style-600nw-643080895.jpg');
        $('#btnUpdateSetting').attr('data-id', '');
    })
    $(document).on('click', '#btnUpdateSetting', function () {
        var id = $(this).attr('data-id');
        let title = $("#title").val();
        let headline = $("#Headline").val();
        let description = $("#Description").val();
        let image = $("#AddfileInputImage")[0]?.files[0];
        let link = $("#Link").val();
        let published = $("#Published").val();
        let isValid = true;
       
        if (image) {
            const extension = image.name.split('.').pop().toLowerCase();
            if (!validImageTypes.includes(extension)) {
                Swal.fire("Warning", "Please upload a valid image file (JPEG, PNG, or WebP).", "warning");
                return;
            }
        }

        if (title == "") {
            Swal.fire("Warning", "Please enter title.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (headline == "") {
            Swal.fire("Warning", "Please enter headline.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (description == "") {
            Swal.fire("Warning", "Please enter description.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (link == "") {
            Swal.fire("Warning", "Please enter link.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (published == "") {
            Swal.fire("Warning", "Please enter published date.", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (!urlPattern.test(link)) {
            Swal.fire("Warning", "Please enter a valid URL (e.g., https://www.example.com).", "warning");
            isValid = false;
            return;
        } else {
            isValid = true;
        }
        if (published) {
            const selectedDate = new Date(published);
            const today = new Date();

            selectedDate.setHours(0, 0, 0, 0);
            today.setHours(0, 0, 0, 0);

            if (selectedDate < today) {
                Swal.fire("Warning", "Publish date must not be before today.", "warning");
                isValid = false;
                return;
            } else {
                isValid = true;
            }
        }
        if (isValid) {
            var formData = new FormData();
            formData.append("Title", title);
            formData.append("Headline", headline);
            formData.append("Description", description);
            if (image) formData.append("Image", image);
            formData.append("Link", link);
            formData.append("PublishedDate", published);
            formData.append("Id", id);
            $.ajax({
                url: connection + "api/ChannelDetails/UpdateCustomRssFeed",
                type: "POST",
                contentType: false,
                processData: false,
                data: formData,
                headers: {
                    'Authorization': 'Bearer ' + jwtToken
                },
                success: function (response) {
                    if (response.StatusCode == 200) {
                        Swal.fire("Success", response.Message, "success");
                        $('#btnSaveSetting').removeClass('d-none');
                        $('#btnUpdateSetting').addClass('d-none');
                        $('#btnCancel').addClass('d-none');
                        $('#title').val('');
                        $('#Headline').val('');
                        $('#Description').val('');
                        $('#Link').val('');
                        $('#Published').val('');
                        $('#AddImagefileName').val('');
                        $('#AddImage').attr('src', 'https://www.shutterstock.com/image-vector/image-icon-trendy-flat-style-600nw-643080895.jpg');
                        $('#btnUpdateSetting').attr('data-id', '');
                        GetAllRssFeeds();
                    }
                    else {
                        Swal.fire("Error", response.Message, "error");
                    }
                    GetAllRssFeeds();
                },
                error: function (error) {
                    console.error("Error updating RSS feed:", error);
                    Swal.fire("Error", "An error occurred while updating the RSS feed.", "error");
                }
            });
        }
       
       
    })
  
});