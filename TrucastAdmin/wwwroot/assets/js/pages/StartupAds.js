$(document).ready(function () {
    let connection = getAPIConnection();
    let jwtToken = localStorage.getItem("jwtToken");
    let currentAdId = null; // track ad id if exists

    // Fetch existing ad (if any)
    $.ajax({
        url: connection + `api/OpenAccess/GetStartupAd`,
        method: 'GET',
        headers: {
            'Authorization': 'Bearer ' + jwtToken
        },
        success: function (response) {
            if (response.StatusCode === 200 && response.Details) {
                const ad = response.Details;
                currentAdId = ad.ID;

                $('#AdLink').val(ad.AdLink);

                const fileName = ad.AdBannerUrl.split('/').pop();
                $('#EditRightBannerfileName').val(fileName);

                $('#EditRightBanner').attr('src', ad.AdBannerUrl || 'https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg');

                $('#btnAddStartupAd').text('Update Startup Ad');

                // Show delete button
                $('#btnDeleteStartupAd').removeClass('d-none');
            } else {
                // No record found → it's add case
                $('#btnAddStartupAd').text('Add Startup Ad');
                $('#btnDeleteStartupAd').addClass('d-none');
            }
        },
        error: function (xhr, status, error) {
            console.error('Error loading ad details:', error);
        }
    });

    // Upload trigger
    $("#EditRightBannerUploadButton").click(function () {
        $("#EditfileInputRightBanner").click();
    });

    // On file select
    $("#EditfileInputRightBanner").change(function () {
        $("#EditRightBannerError").text('');
        const file = this.files[0];
        const fileName = $(this).val().split('\\').pop();
        const validImageTypes = ["image/jpeg", "image/png", "image/webp"];
        if (file && validImageTypes.includes(file.type)) {
            $("#EditRightBannerfileName").val(fileName);
            const reader = new FileReader();
            reader.onload = function (e) {
                $("#EditRightBanner").attr('src', e.target.result);
            }
            reader.readAsDataURL(file);
            $("#iseDeleteAddBanner").val(false);
        } else {
            $("#EditRightBannerError").text("Please upload a valid image file (JPEG, PNG or WebP).");
            $(this).val("");
            $("#EditRightBannerfileName").val("");
        }
    });

    // Submit (Insert/Update)
    $("#btnAddStartupAd").click(function (event) {
        event.preventDefault();
        let isValid = true;
        const submitButton = $(this);

        if (submitButton.prop("disabled")) return false;

        const bannerFile = $("#EditfileInputRightBanner")[0].files[0];
        const bannerRemoved = $("#iseDeleteAddBanner").val() === "true";

        $("#EditRightBannerError").text("");
        $("#AdLinkError").text("");

        // Validation
        if (!currentAdId) {
            if (!bannerFile) {
                isValid = false;
                $("#EditRightBannerError").text("Please upload a banner image.");
            }
        } else {
            if (bannerRemoved && !bannerFile) {
                isValid = false;
                $("#EditRightBannerError").text("Please upload a new banner image (previous one removed).");
            }
        }

        if ($("#AdLink").val().trim() === "") {
            $("#AdLinkError").text("Ad Link is required.");
            isValid = false;
        }

        if (isValid) {
            submitButton.prop("disabled", true).text("Submitting...");

            const formData = new FormData();
            formData.append("AdLink", $("#AdLink").val());

            if (bannerFile) {
                formData.append("AdBanner", bannerFile);
            } else if (currentAdId && !bannerRemoved) {
                formData.append("ExistingAdBanner", $("#EditRightBanner").attr("src"));
            }

            if (currentAdId) {
                formData.append("Id", currentAdId);
            }

            $.ajax({
                url: connection + 'api/ChannelDetails/SaveStartupAd',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false,
                headers: { 'Authorization': 'Bearer ' + jwtToken },
                success: function (response) {
                    Swal.fire({
                        icon: 'success',
                        title: 'Success!',
                        text: response.Message || "Startup Ad saved successfully!",
                        confirmButtonColor: '#3085d6',
                        confirmButtonText: 'OK'
                    }).then(() => {
                        window.location.reload();
                    });
                },
                error: function (xhr) {
                    console.error("Save error:", xhr.status, xhr.responseText);
                    Swal.fire({
                        icon: 'error',
                        title: 'Error',
                        text: xhr.responseText || "An error occurred while saving the ad.",
                        confirmButtonColor: '#d33',
                        confirmButtonText: 'OK'
                    });
                },
                complete: function () {
                    submitButton.prop("disabled", false)
                        .text(currentAdId ? "Update Startup Ad" : "Add Startup Ad");
                }
            });
        }
    });

    // Remove banner
    $("#RemoveBanner").click(function () {
        const RightBannerSrc = $("#EditRightBanner").attr("src");
        const flBanner = $("#iseDeleteAddBanner").val();
        let filename = RightBannerSrc.split('/').pop();
        if (filename !== 'avatar-default.jpg' && flBanner === 'false') {
            $("#EditfileInputRightBanner").val('');
            $("#iseDeleteAddBanner").val(true);
            $("#EditRightBannerfileName").val('');
            $("#EditRightBanner").attr('src', 'https://trukastapps.augursapps.com/Documents/Users/Images/avatar-default.jpg');
            Swal.fire({
                icon: 'success',
                title: 'Removed!',
                text: 'Ad Banner Removed Successfully. Please update to save changes.',
                confirmButtonColor: '#3085d6',
                confirmButtonText: 'OK'
            });
        }
    });

    // Delete button
    $("#btnDeleteStartupAd").click(function () {
        if (!currentAdId) return;

        Swal.fire({
            title: 'Are you sure?',
            text: "Do you really want to delete this ad?",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'Yes, delete it!',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: connection + `api/ChannelDetails/DeleteStartupAdById`,
                    type: 'POST',
                    data: JSON.stringify({ ID: currentAdId }),
                    contentType: "application/json",
                    headers: { 'Authorization': 'Bearer ' + jwtToken },
                    success: function (response) {
                        if (response.Status === 200) {
                            Swal.fire({
                                icon: 'success',
                                title: 'Deleted!',
                                text: 'Startup Ad deleted successfully!',
                                confirmButtonColor: '#3085d6',
                                confirmButtonText: 'OK'
                            }).then(() => {
                                window.location.reload();
                            });
                        } else {
                            Swal.fire({
                                icon: 'error',
                                title: 'Failed',
                                text: 'Failed to delete ad.',
                                confirmButtonColor: '#d33',
                                confirmButtonText: 'OK'
                            });
                        }
                    },
                    error: function () {
                        Swal.fire({
                            icon: 'error',
                            title: 'Error',
                            text: 'Error deleting ad.',
                            confirmButtonColor: '#d33',
                            confirmButtonText: 'OK'
                        });
                    }
                });
            }
        });
    });
});
