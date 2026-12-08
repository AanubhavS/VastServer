$(document).ready(function () {
    let connection = getAPIConnection();
    let jwtToken = localStorage.getItem("jwtToken");
    let UserType = localStorage.getItem("UserType");
    let DefaultImage = "https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg";
    GetDefaultImage();
    function GetDefaultImage() {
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
                    $('#AddLogo').attr('src', DefaultImage);
                    $('#AddBanner').attr('src', DefaultImage);
                    $('#EditPlayer').attr('src', DefaultImage);
                    $('#EditRightBanner').attr('src', DefaultImage);
                }
                else {
                    $('#ContestImg').attr('src', DefaultImage);
                    $('#AddLogo').attr('src', DefaultImage);
                    $('#AddBanner').attr('src', DefaultImage);
                    $('#EditPlayer').attr('src', DefaultImage);
                    $('#EditRightBanner').attr('src', DefaultImage);
                }
            },
            error: function (xhr, status, error) {
                console.error("Error fetching default image:", error);
            }
        })
    }
    console.log(DefaultImage);

    $("#AddLogoUploadButton").click(function () {
        $("#AddfileInputLogo").click();
    });

    $("#AddfileInputLogo").change(function () {
        $("#AddLogoError").text('');
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#AddLogofileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#AddLogo").attr('src', e.target.result);
            }
            reader.readAsDataURL(this.files[0]);
        }
        else {
            // Show an alert or message if the file type is invalid
            $("#AddLogoError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#AddLogofileName").val("");
        }
    });
    $("#ContestUploadButton").click(function () {
        $("#ContestfileInputImage").click();
    });
    $("#ContestfileInputImage").change(function () {
        $("#ContestError").text('')
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#ContestfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#ContestImg").attr('src', e.target.result);
            }
            reader.readAsDataURL(this.files[0]);
        }
        else {
            // Show an alert or message if the file type is invalid
            $("#ContestError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#ContestfileName").val("");
        }


    });
    // Add event listener for banner upload button
    $("#AddBannerUploadButton").click(function () {
        $("#AddfileInputBanner").click();
    });

    $("#AddfileInputBanner").change(function () {
        $("#AddBannerError").text('');
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        $("#AddBannerError").text('');
        // Check if the selected file is a valid image type
        if (file && validImageTypes.includes(file.type)) {
            $("#AddBannerfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#AddBanner").attr('src', e.target.result);
            }
            reader.readAsDataURL(file);
        } else {
            // Show an alert or message if the file type is invalid
            $("#AddBannerError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            // Optionally clear the input if the file is not valid
            $(this).val("");
            $("#AddBannerfileName").val("");
        }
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

    $("#EditPlayerUploadButton").click(function () {
        $("#EditfileInputPlayer").click();
    });
    $("#EditLeftBannerUploadButton").click(function () {
        $("#EditfileInputLeftBanner").click();
    });

    $("#EditRightBannerUploadButton").click(function () {
        $("#EditfileInputRightBanner").click();
    });

    // Prevent double submission and validate fields before submission
    $("#btnAddChannel").click(function (event) {
        event.preventDefault(); // Prevent form submission
        let isValid = true;
        const submitButton = $(this);

        // Prevent double submission
        if (submitButton.prop("disabled")) {
            return false;
        }

        // Validate fields
        if ($("#AddChannelName").val().trim() === "") {
            $("#AddpNameError").text("Channel Name is required.");
            isValid = false;
        } else {
            $("#AddpNameError").text("");
        }


        // Check if Link is provided
        if ($("#AddLink").val().trim() === "") {
            $("#PhoneError").text("Link is required.");
            isValid = false;
        } else {
            $("#PhoneError").text("");
        }

        if ($("#AddfileInputLogo")[0].files.length === 0) {
            $("#AddLogoError").text("Logo is required.");
            isValid = false;
        } else {
            $("#AddLogoError").text("");  // Clear the error
        }

        // Check if Banner is uploaded (if the file input has a file)
        if ($("#AddfileInputBanner")[0].files.length === 0) {
            $("#AddBannerError").text("Banner is required.");
            isValid = false;
        } else {
            $("#AddBannerError").text(""); // Clear the error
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
        // Submit the form if valid
        if (isValid) {
            submitButton.prop("disabled", true); // Disable the button
            submitButton.text("Submitting..."); // Add a loading indicator

            const formData = new FormData();
            formData.append("ChannelName", $("#AddChannelName").val());
            formData.append("Description", $("#AddDescription").val());
            formData.append("Link", $("#AddLink").val());
            formData.append("YoutubeLink", $("#AddYLink").val());
            formData.append("InstagramLink", $("#AddILink").val());
            formData.append("SnapchatLink", $("#AddSLink").val());
            formData.append("TwitterLink", $("#AddTLink").val());
            formData.append("FacebookLink", $("#AddFLink").val());
            formData.append("StreamId", $("#StreamId").val());
            formData.append("AdLink", $("#AdLink").val());
            formData.append("CallLetters", $("#callLetters").val());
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
            // var isDeleteAddBanner = $("#iseDeleteAddBanner").val();
            formData.append("RssFeedLink", $("#RssLink").val());

            formData.append("PingId", $("#PingId").val());
            // Append files if any
            const logoFile = $("#AddfileInputLogo")[0].files[0];
            if (logoFile) formData.append("Logo", logoFile);
            else formData.append("Logo", $("#AddLogo").attr("src"));

            const bannerFile = $("#AddfileInputBanner")[0].files[0];
            if (bannerFile) formData.append("Banner", bannerFile);
            else formData.append("Banner", $("#AddBanner").attr("src"));
            const playerFile = $("#EditfileInputPlayer")[0].files[0];
            if (playerFile) formData.append("PlayerLogo", playerFile);
            else formData.append("PlayerLogo", playerSrc);

            //const LeftBannerFile = $("#EditfileInputLeftBanner")[0].files[0];
            //if (LeftBannerFile) formData.append("AdBannerLeft", LeftBannerFile);
            //else formData.append("AdBannerLeft", null);
            const RightBannerFile = $("#EditfileInputRightBanner")[0].files[0];
            if (RightBannerFile) formData.append("AdBannerRight", RightBannerFile);
            else formData.append("AdBannerRight", null);

            const ContestBannerFile = $("#ContestfileInputImage")[0].files[0];
            if (ContestBannerFile) formData.append("ContestBanner", ContestBannerFile);
            else formData.append("ContestBanner", null);
            formData.append("ContestEmail", $("#ContestEmail").val().trim());
            formData.append("ContestLink", $("#ContestLink").val().trim());

            formData.append("isDeleteAddBanner", isDeleteAddBanner);
            formData.append("iseDeleteContest", iseDeleteContestImg);
            $.ajax({
                url: connection + 'api/ChannelDetails/CreateChannelDetails',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false,
                headers: {
                    'Authorization': 'Bearer ' + jwtToken // Pass the JWT token in the Authorization header
                },
                success: function (response) {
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
                            window.location.href = "../Admin/ChannelList";
                        });
                    }
                },
                error: function (xhr) {
                    Swal.fire({
                        icon: 'error',
                        title: 'Error',
                        text: 'An error occurred while creating the channel.',
                        confirmButtonColor: '#d33',
                        confirmButtonText: 'OK'
                    }).then(() => {
                        window.location.href = "../Admin/ChannelList";
                    });
                },
                complete: function () {
                    submitButton.prop("disabled", false); // Re-enable the button after the request
                    submitButton.text("Submit"); // Restore button text
                }
            });
        }
    });
    $("#RemoveBanner").click(function () {
        const RightBannerSrc = $("#EditRightBanner").attr("src");
        const flBanner = $("#iseDeleteAddBanner").val();
        let filename = RightBannerSrc.split('/').pop();
        if (filename != 'avatar-default.jpg' && flBanner == 'false') {
            $("#EditfileInputRightBanner").val('');
            $("#iseDeleteAddBanner").val(true);
            $("#EditRightBannerfileName").val('');
            $("#EditRightBanner").attr('src', DefaultImage);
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
        const flBanner = $("#iseDeleteContest").val();
        let filename = RightBannerSrc.split('/').pop();
        if (filename != 'avatar-default.jpg' && flBanner == 'false') {
            $("#ContestfileInputImage").val('');
            $("#iseDeleteContest").val(true);
            $("#ContestfileName").val('');
            $("#ContestEmail").val('');
            $("#ContestLink").val('');
            $("#ContestError").text("");
            $("#ContestEmailError").text("");
            $("#ContestLinkError").text("");
            $("#ContestImg").attr('src', DefaultImage);
            Swal.fire({
                icon: 'success',
                title: 'Removed!',
                text: 'Contest removed successfully. Please update to save changes.',
                confirmButtonColor: '#3085d6',
                confirmButtonText: 'OK'
            });
        }
    });
});
