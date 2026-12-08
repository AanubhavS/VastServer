$(document).ready(function () {
    let connection = getAPIConnection(); // Base URL
    let jwtToken = localStorage.getItem("jwtToken");
    // Function to get the channel ID from the URL
    function getChannelIdFromUrl() {
        const urlParts = window.location.pathname.split('/');
        const id = urlParts[urlParts.length - 1]; // Assuming the ID is the last part of the URL
        return parseInt(id, 10); // Convert to integer
    }
    let DefaultImage = "https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg";

    var channelId = getChannelIdFromUrl();
    GetDefaultImage(channelId);
    function GetDefaultImage(channelId) {
        $.ajax({
            url: connection + 'api/ChannelDetails/GetDefaultImageUrl',
            method: 'GET',
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (response) {
                if (response.StatusCode === 200) {
                    DefaultImage = response.Details;
                    console.log(DefaultImage);
                    $('#ContestImg').attr('src', DefaultImage);
                    $('#EditLogo').attr('src', DefaultImage);
                    $('#EditBanner').attr('src', DefaultImage);
                    $('#EditPlayer').attr('src', DefaultImage);
                    $('#EditRightBanner').attr('src', DefaultImage);
                    GetChannelDetails(channelId);
                }
                else {
                    GetChannelDetails(channelId);
                }
            },
            error: function (xhr, status, error) {
                console.error("Error fetching default image:", error);
                GetChannelDetails(channelId);
            }
        })
    }

    console.log(DefaultImage);
    function GetChannelDetails(id) {
        var request = {};
        request.ID = parseInt(id);

        $.ajax({
            type: "POST",
            url: connection + "api/ChannelDetails/GetChannelDetailById",
            data: JSON.stringify(request), // Serialize the model as a JSON string
            contentType: "application/json", // Set correct content type
            headers: {
                'Authorization': 'Bearer ' + jwtToken // Pass the JWT token in the Authorization header
            },
            success: function (response) {
                if (response.Status === 200) {
                    populateForm(response.Details);
                } else {
                    Swal.fire({
                        icon: 'info',
                        title: 'Notice',
                        text: response.Message,
                        confirmButtonColor: '#3085d6',
                        confirmButtonText: 'OK'
                    });
                }
            },
            error: function (xhr, status, error) {
                console.error("Error fetching channel details:", error);
                Swal.fire({
                    icon: 'error',
                    title: 'Error',
                    text: 'Failed to fetch channel details. Please try again.',
                    confirmButtonColor: '#d33',
                    confirmButtonText: 'OK'
                });
            }
        });
    }

    function populateForm(details) {
        console.log(details);
        $('#EditChannelName').val(details.ChannelName || ""); // Default to empty string if null
        $('#EditDescription').val(details.Description || ""); // Default to empty string if null
        $('#EditLink').val(details.Link || ""); // Default to empty string if null
        $('#EditYLink').val(details.YoutubeLink || ""); // Default to empty string if null
        $('#EditILink').val(details.InstagramLink || ""); // Default to empty string if null
        $('#EditSLink').val(details.SnapchatLink || ""); // Default to empty string if null
        $('#EditTLink').val(details.TwitterLink || ""); // Default to empty string if null
        $('#EditFLink').val(details.FacebookLink || ""); // Default to empty string if null
        //$('#EditArtistName').val(details.ArtistName || ""); // Default to empty string if null
        //$('#EditTitleName').val(details.TitleName || ""); // Default to empty string if null

        // Set logo and banner image previews
        $('#EditLogo').attr('src', details.LogoUrl || DefaultImage); // Use empty string if null
        $('#EditBanner').attr('src', details.BannerUrl || DefaultImage); // Use empty string if null
        $('#EditPlayer').attr('src', details.PlayerLogoUrl || DefaultImage);
        $('#EditLeftBanner').attr('src', details.AdBannerLeftUrl || DefaultImage);// Use empty string if null
        $('#EditRightBanner').attr('src', details.AdBannerRightUrl || DefaultImage);
        $('#StreamId').val(details.StreamId || "");
        $('#AdLink').val(details.AdLink || "");
        $('#callLetters').val(details.CallLetters || "");
        $('#ContestImg').attr('src', details.ContestBannerUrl || DefaultImage);
        $('#ContestEmail').val(details.ContestEmail || "");
        $('#ContestLink').val(details.ContestLink || "");
        $('#TopBarColor').val(details.TopBarColor || "#310525");
        $('#FooterColor').val(details.FooterColor || "#27001D");
        $('#BodyColor1').val(details.BodyColor1 || "#E20190");
        $('#BodyColor2').val(details.BodyColor2 || "#0093DA");
        $('#ArtistBG').val(details.ArtistBG || "#000000");
        $('#AdBG').val(details.AdBG || "#000000");
        $("#AlbumFontColor").val(details.AlbumFontColor || '#FFFFFF');
        $("#ArtistFontColor").val(details.ArtistFontColor || '#FFFFFF');
        $("#ListHeadingColor").val(details.ListHeadingColor || '#FFFFFF');
        $("#ListColor").val(details.ListColor || '#414da1');
        $("#TikTokLink").val(details.TikTokLink || "");
        $("#PlayerBackColor").val(details.PlayerBackColor || '#191b22');
        $("#PlayerAlbumColor").val(details.PlayerAlbumColor || '#3BAEFA');
        $("#PlayerArtistColor").val(details.PlayerArtistColor || '#FFFFFF');
        $("#TopBarIconColor").val(details.TopBarIconColor || '#FFFFFF');
        $('#ZipCode').val(details.ZipCode || "");
        $('#RssLink').val(details.RssFeedLink || "");
        $('#PingId').val(details.PingId || "");
        $("#AppBackgroundColor").val(details.AppBackgroundColor || '#FFFFFF');
        $('#RequestSongEmail').val(details.RequestSongEmail || "");
    }
    function isValidZipCode(zip) {
        return /^\d{5}(-\d{4})?$/.test(zip);
    }

    $("#EditLogoUploadButton").click(function () {
        $("#EditfileInputLogo").click();
    });
    $("#EditBannerUploadButton").click(function () {
        $("#EditfileInputBanner").click();
    });
    $("#EditPlayerUploadButton").click(function () {
        $("#EditfileInputPlayer").click();
    });
    $("#EditLeftBannerUploadButton").click(function () {
        $("#EditfileInputLeftBanner").click();
    });

    $("#EditRightBannerUploadButton").click(function () {
        $("#EditfileInputRightBanner").click();
    });


    $("#EditfileInputLogo").change(function () {
        $("#EditLogoError").text('')
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#EditLogofileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#EditLogo").attr('src', e.target.result);
            }
            reader.readAsDataURL(this.files[0]);
        }
        else {
            // Show an alert or message if the file type is invalid
            $("#EditLogoError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#EditLogofileName").val("");
        }


    });

    // Function to handle banner upload


    $("#EditfileInputBanner").change(function () {
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        $("#EditBannerError").text('');
        // Check if the selected file is a valid image type
        if (file && validImageTypes.includes(file.type)) {
            $("#EditBannerfileName").val(fileName);

            const reader = new FileReader();
            reader.onload = function (e) {
                $("#EditBanner").attr('src', e.target.result);
            }
            reader.readAsDataURL(file);
        } else {
            // Show an alert or message if the file type is invalid
            $("#EditBannerError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#EditBannerfileName").val("");
        }
    });

    $("#EditfileInputPlayer").change(function () {
        $("#EditPlayerError").text('')
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#EditPlayerfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#EditPlayer").attr('src', e.target.result);
            }
            reader.readAsDataURL(this.files[0]);
        }
        else {
            // Show an alert or message if the file type is invalid
            $("#EditPlayerError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#EditPlayerfileName").val("");
        }


    });
    $("#EditfileInputLeftBanner").change(function () {
        $("#EditLeftBannerError").text('')
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#EditLeftBannerfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#EditLeftBanner").attr('src', e.target.result);
            }
            reader.readAsDataURL(this.files[0]);
        }
        else {
            // Show an alert or message if the file type is invalid
            $("#EditLeftBannerError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#EditLeftBannerfileName").val("");
        }


    });
    $("#EditfileInputRightBanner").change(function () {
        $("#EditRightBannerError").text('')
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#EditRightBannerfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#EditRightBanner").attr('src', e.target.result);
            }
            reader.readAsDataURL(this.files[0]);
            $("#iseDeleteAddBanner").val(false);
        }
        else {
            // Show an alert or message if the file type is invalid
            $("#EditRightBannerError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#EditRightBannerfileName").val("");
        }


    });
    // Validate required fields before form submission

    $("#ContestUploadButton").click(function () {
        $("#ContestfileInputImage").click();
    });
    $("#ContestfileInputImage").change(function () {
        $("#ContestError").text('');
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        $("#ContestError").text('');

        if (file && validImageTypes.includes(file.type)) {
            $("#ContestfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#ContestImg").attr('src', e.target.result);
            }
            reader.readAsDataURL(file);
            $('#iseDeleteContest').val(false);
        } else {
            $("#ContestError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            $(this).val("");
            $("#ContestfileName").val("");
        }
    });
    $("#btnUpdateChannel").click(function (event) {
        event.preventDefault(); // Prevent form from submitting
        let isValid = true;
        $('.loader').show();
        const submitButton = $(this);

        // Prevent double submission
        if (submitButton.prop("disabled")) {
            return false;
        }

        // Check if Channel Name is provided
        if ($("#EditChannelName").val().trim() === "") {
            $("#EditpNameError").text("Channel Name is required.");
            isValid = false;
        } else {
            $("#EditpNameError").text("");
        }


        // Check if Link is provided
        if ($("#EditLink").val().trim() === "") {
            $("#PhoneError").text("Link is required.");
            isValid = false;
        } else {
            $("#PhoneError").text("");
        }
        const logoSrc = $("#EditLogo").attr("src");

        if ($("#EditfileInputLogo")[0].files.length === 0 && logoSrc == DefaultImage) {
            $("#EditLogoError").text("Logo is required.");
            isValid = false;
        } else {
            $("#EditLogoError").text(""); // Clear the error
        }
        const bannerSrc = $("#EditBanner").attr("src");
        // Check if Banner is uploaded (if the file input has a file)
        if ($("#EditfileInputBanner")[0].files.length === 0 && bannerSrc == DefaultImage) {
            $("#EditBannerError").text("Banner is required.");
            isValid = false;
        } else {
            $("#EditBannerError").text(""); // Clear the error
        }

        const playerSrc = $("#EditPlayer").attr("src");

        if ($("#EditfileInputPlayer")[0].files.length === 0 && playerSrc == DefaultImage) {
            $("#EditPlayerError").text("Player Logo is required.");
            isValid = false;
        } else {
            $("#EditPlayerError").text(""); // Clear the error
        }
        var zipcode = $("#ZipCode").val().trim();
        var zipRegex = /^\d{5}(-\d{4})?$/; // U.S. ZIP Code pattern

        if (zipcode) {
            if (zipRegex.test(zipcode)) {

            } else {
                $("#ZipCodeError").text("Please enter a valid ZIP code.");
                isValid = false;
            }
        }

        var requestSongEmail = $("#RequestSongEmail").val().trim();
        var emailRegexRequest = /^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$/;

        if (requestSongEmail !== "") {
            if (!emailRegexRequest.test(requestSongEmail)) {
                $("#RequestSongEmailError").text("Please enter a valid email address.");
                isValid = false;
            } else {
                $("#RequestSongEmailError").text("");
            }
        } else {
            $("#RequestSongEmailError").text("");
        }
        var isDeleteAddBanner = $("#iseDeleteAddBanner").val();
        var iseDeleteContestImg = $("#iseDeleteContest").val();
        const contestSrc = $("#ContestImg").attr("src");
        if (iseDeleteContestImg == 'false' && contestSrc != DefaultImage) {
            var contestEmail = $("#ContestEmail").val().trim();
            var contestLink = $("#ContestLink").val().trim();
            var emailRegex = /^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$/;
            var emailvalid = false;
            var linkvalid = false;
            if (contestEmail == '') {
                $("#ContestEmailError").text("Please enter email.");
                emailvalid = false;
            }
            else {
                if (emailRegex.test(contestEmail) == false) {
                    $("#ContestEmailError").text("Please enter valid email.");
                    emailvalid = false;
                }
                else {
                    $("#ContestEmailError").text("");
                    emailvalid = true;
                }
            }
            if (contestLink == '') {
                $("#ContestLinkError").text("Please enter link.");
                linkvalid = false;
            } else {
                $("#ContestLinkError").text("");
                linkvalid = true;
            }
            if (linkvalid && emailvalid) {
                isValid = true;
            }
            else {
                isValid = false;
            }
        }

        if (isValid) {

            submitButton.prop("disabled", true); // Disable the button
            submitButton.text("Updating..."); // Add a loading indicator

            const formData = new FormData();
            formData.append("ID", channelId); // Include the channel ID
            formData.append("ChannelName", $("#EditChannelName").val());
            formData.append("Description", $("#EditDescription").val());
            formData.append("Link", $("#EditLink").val());
            formData.append("YoutubeLink", $("#EditYLink").val());
            formData.append("InstagramLink", $("#EditILink").val());
            formData.append("SnapchatLink", $("#EditSLink").val());
            formData.append("TwitterLink", $("#EditTLink").val());
            formData.append("FacebookLink", $("#EditFLink").val());
            formData.append("CallLetters", $("#callLetters").val());
            formData.append("StreamId", $("#StreamId").val());
            formData.append("AdLink", $("#AdLink").val());
            formData.append("TopBarColor", $("#TopBarColor").val());
            formData.append("FooterColor", $("#FooterColor").val());
            formData.append("BodyColor1", $("#BodyColor1").val());
            formData.append("BodyColor2", $("#BodyColor2").val());
            formData.append("ArtistBG", $("#ArtistBG").val());
            formData.append("AdBG", $("#AdBG").val());
            formData.append("AlbumFontColor", $("#AlbumFontColor").val());
            formData.append("ArtistFontColor", $("#ArtistFontColor").val());
            formData.append("ListHeadingColor", $("#ListHeadingColor").val());
            formData.append("ListColor", $("#ListColor").val());
            formData.append("TikTokLink", $("#TikTokLink").val());
            formData.append("PlayerBackColor", $("#PlayerBackColor").val());
            formData.append("PlayerAlbumColor", $("#PlayerAlbumColor").val());
            formData.append("PlayerArtistColor", $("#PlayerArtistColor").val());
            formData.append("TopBarIconColor", $("#TopBarIconColor").val());
            formData.append("AppBackgroundColor", $("#AppBackgroundColor").val());
            formData.append("RequestSongEmail", requestSongEmail);
            if (zipcode) {
                formData.append("ZipCode", zipcode);
            }
            formData.append("RssFeedLink", $("#RssLink").val());
            formData.append("PingId", $("#PingId").val());

            const logoFile = $("#EditfileInputLogo")[0].files[0];
            if (logoFile) formData.append("Logo", logoFile);
            else formData.append("Logo", logoSrc)

            const bannerFile = $("#EditfileInputBanner")[0].files[0];
            if (bannerFile) formData.append("Banner", bannerFile);
            else formData.append("Banner", bannerSrc);

            const playerFile = $("#EditfileInputPlayer")[0].files[0];
            if (playerFile) formData.append("PlayerLogo", playerFile);
            else formData.append("PlayerLogo", playerSrc);

            //const LeftBannerFile = $("#EditfileInputLeftBanner")[0].files[0];
            //if (LeftBannerFile) formData.append("AdBannerLeft", LeftBannerFile);

            const RightBannerFile = $("#EditfileInputRightBanner")[0].files[0];
            if (RightBannerFile) formData.append("AdBannerRight", RightBannerFile);

            const ContestBannerFile = $("#ContestfileInputImage")[0].files[0];
            if (ContestBannerFile) formData.append("ContestBanner", ContestBannerFile);
            else formData.append("ContestBanner", null);
            formData.append("ContestEmail", $("#ContestEmail").val().trim());
            formData.append("ContestLink", $("#ContestLink").val().trim());
            formData.append("iseDeleteContest", iseDeleteContestImg);

            formData.append("isDeleteAddBanner", isDeleteAddBanner);
            $.ajax({
                url: connection + 'api/ChannelDetails/UpdateChannelDetailsById',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false,
                headers: {
                    'Authorization': 'Bearer ' + jwtToken // Pass the JWT token in the Authorization header
                },
                success: function (response) {
                    // Handle success
                    if (response.Status === 204) {
                        Swal.fire({
                            icon: 'warning',
                            title: 'Duplicate Channel',
                            text: 'Channel name already exists. Please try another name.',
                            confirmButtonColor: '#3085d6',
                            confirmButtonText: 'OK'
                        });
                    } else {
                        Swal.fire({
                            icon: 'success',
                            title: 'Success!',
                            text: response.Message,
                            confirmButtonColor: '#3085d6',
                            confirmButtonText: 'OK'
                        }).then(() => {
                            GetChannelDetails(channelId);
                        });
                    }

                },
                error: function (xhr) {
                    // Handle error
                    //alert(xhr.responseJSON.Message);
                    Swal.fire({
                        icon: 'success',
                        title: 'Success!',
                        text: 'Channel updated successfully.',
                        confirmButtonColor: '#3085d6',
                        confirmButtonText: 'OK'
                    }).then(() => {
                        window.location.href = "../Admin/ChannelList";
                    });
                },
                complete: function () {
                    submitButton.prop("disabled", false); // Re-enable the button after the request
                    submitButton.text("Update"); // Restore button text
                    $('.loader').hide();
                }
            });
        }
        else {
            $('.loader').hide();
        }
    });
    $("#RemoveBanner").click(function () {
        const RightBannerSrc = $("#EditRightBanner").attr("src");
        const flBanner = $("#iseDeleteAddBanner").val();
        let filename = RightBannerSrc.split('/').pop();
        if (filename != 'avatar-default.jpg' && flBanner == 'false') {
            $("#EditfileInputRightBanner").val('');
            $("#iseDeleteAddBanner").val(true);
            $("#EditRightBanner").attr('src', DefaultImage);
            $("#EditRightBannerfileName").val('');
            Swal.fire({
                icon: 'success',
                title: 'Removed!',
                text: 'Ad Banner removed successfully. Please update to save changes.',
                confirmButtonColor: '#3085d6',
                confirmButtonText: 'OK'
            });
        }
    });
    $("#RemoveContest").click(function () {
        const RightBannerSrc = $("#ContestImg").attr("src");
        const flBanner = $("#iseDeleteAddBanner").val();
        let filename = RightBannerSrc.split('/').pop();
        if (filename != 'avatar-default.jpg' && flBanner == 'false') {
            $("#ContestfileInputImage").val('');
            $("#iseDeleteContest").val(true);
            $("#ContestfileName").val('');
            $("#ContestEmail").val('');
            $("#ContestLink").val('');
            $("#ContestImg").attr('src', DefaultImage);
            $("#ContestError").text("");
            $("#ContestEmailError").text("");
            $("#ContestLinkError").text("")
            Swal.fire({
                icon: 'success',
                title: 'Removed!',
                text: 'Contest removed successfully. Please update to save changes.',
                confirmButtonColor: '#3085d6',
                confirmButtonText: 'OK'
            });
        }
    });
    $('.rssgenerator').click(function () {
        var channelName = $('#EditChannelName').val();
        window.location.href = "/Admin/RSSGenerator";
        localStorage.setItem("ChannelId", channelId);
        localStorage.setItem("ChannelName", channelName);
    });
});
