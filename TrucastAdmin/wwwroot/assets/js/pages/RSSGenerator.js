$(document).ready(function () {
    let connection = getAPIConnection(); // Base URL
    let jwtToken = localStorage.getItem("jwtToken");
    let channelId = localStorage.getItem("ChannelId");
    let channelName = localStorage.getItem("ChannelName");
    const urlPattern = /^(https?:\/\/)([a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(\/[^\s]*)?$/;
    $('.headingtitle').text("RSS Generator - " + channelName);
    function toggleButton(activeBtn, inactiveBtn) {
        $(activeBtn).addClass('btn-active').removeClass('btn-inactive');
        $(inactiveBtn).removeClass('btn-active').addClass('btn-inactive');
    }
    $('#btnBack').on('click', function () {
        window.location.href='/EditChannel/'+channelId;
    });
  
    $('#btnTStandard').on('click', function () {
        toggleButton('#btnTStandard', '#btnTCustom');
        $('.top').removeClass('d-none');
        $('.toprss').addClass('d-none');
    });

    $('#btnTCustom').on('click', function () {
        $('.top').addClass('d-none');
        $('.toprss').removeClass('d-none');
        toggleButton('#btnTCustom', '#btnTStandard');
    });

    $('#btnBStandard').on('click', function () {
        toggleButton('#btnBStandard', '#btnBCustom');
        $('.bottom').removeClass('d-none');
        $('.bottomrss').addClass('d-none');
    });

    $('#btnBCustom').on('click', function () {
        $('.bottom').addClass('d-none');
        $('.bottomrss').removeClass('d-none');
        toggleButton('#btnBCustom', '#btnBStandard');
    });
    $('.rssgenerator').click(function () {
        var level = $(this).attr('data-level');
        if (level == 'top') {
            var toptitle = $('#TopTitle').val();
            if (!toptitle) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Warning',
                    text: 'Please enter top RSS title.',
                    confirmButtonColor: '#d33',
                    confirmButtonText: 'OK'
                });
                return;
            }
            else {
                $.ajax({
                    url: connection + "api/ChannelDetails/GetTitle?ChannelId=" + channelId + "&isTopRss=" + true + "&isBottomRss=" + false,
                    type: "GET",
                    headers: {
                        'Authorization': 'Bearer ' + jwtToken
                    },
                    success: function (response) {
                        if (response.StatusCode === 200) {
                            var existingTitle = response.Details;
                            if (existingTitle != toptitle) {
                                Swal.fire({
                                    icon: 'warning',
                                    title: 'Warning',
                                    text: 'Firstly save the top RSS title.',
                                    confirmButtonColor: '#d33',
                                    confirmButtonText: 'OK'
                                })
                                return;
                            }
                            else if (existingTitle) {
                                $('#TopTitle').val(existingTitle);
                                localStorage.setItem('Level', level);
                                window.location.href = '/Admin/CustomRSSGenerator'
                            }
                            
                           
                        } else {
                            Swal.fire({
                                icon: 'warning',
                                title: 'Warning',
                                text: 'Firstly save the top RSS title.',
                                confirmButtonColor: '#d33',
                                confirmButtonText: 'OK'
                            })
                            return;
                        }
                    },
                    error: function (xhr, status, error) {
                        console.error("Error fetching channel details:", error);
                      
                    }
                });
            }
            
        }
        else {
          var bottomtitle = $('#BottomTitle').val();
            if (!bottomtitle) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Warning',
                    text: 'Please enter bottom RSS title.',
                    confirmButtonColor: '#d33',
                    confirmButtonText: 'OK'
                });
                return;
            }
            else {
                $.ajax({
                    url: connection + "api/ChannelDetails/GetTitle?ChannelId=" + channelId + "&isTopRss=" + false + "&isBottomRss=" + true,
                    type: "GET",
                    headers: {
                        'Authorization': 'Bearer ' + jwtToken
                    },
                    success: function (response) {
                        if (response.StatusCode === 200) {
                            var existingTitle = response.Details;
                            if (existingTitle != bottomtitle) {
                                Swal.fire({
                                    icon: 'warning',
                                    title: 'Warning',
                                    text: 'Firstly save the bottom RSS title.',
                                    confirmButtonColor: '#d33',
                                    confirmButtonText: 'OK'
                                })
                                return;
                            }
                            else if (existingTitle) {
                                $('#BottomTitle').val(existingTitle);
                                localStorage.setItem('Level', level);
                                window.location.href = '/Admin/CustomRSSGenerator'
                            }
                        } else {
                            Swal.fire({
                                icon: 'warning',
                                title: 'Warning',
                                text: 'Firstly save the bottom RSS title.',
                                confirmButtonColor: '#d33',
                                confirmButtonText: 'OK'
                            });
                            return;
                        }
                    },
                    error: function (xhr, status, error) {
                        console.error("Error fetching RSS title:", error);

                    }
                });
            }
        }
       
    })
    $(document).on('click', '#btnSaveRSS', function () {
        let formData = new FormData();
        let topTitle, topLink, bottomTitle, bottomLink,topCustomRss,bottomCustomRss;
        
        if ($('#btnTStandard').hasClass('btn-active')) {
            topTitle = $('#TopTitle').val();
            topLink = $('#TopFeed').val();

            if (topTitle || topLink) {
                if (!topTitle || !topLink) {
                    Swal.fire({
                        icon: 'warning',
                        title: 'Warning',
                        text: 'Please enter top RSS title and RSS feed.',
                        confirmButtonColor: '#d33',
                        confirmButtonText: 'OK'
                    });
                    return;
                } else {
                    if (!urlPattern.test(topLink)) {
                        Swal.fire("Warning", "Please enter a valid Link (e.g., https://www.example.com).", "warning");
                        return;
                    }
                    formData.append('TopTitle', topTitle);
                    formData.append('TopFeed', topLink);
                }
            }
        }
        else {
            topCustomRss = true;
            topTitle = $('#TopTitle').val();
            if (!topTitle) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Warning',
                    text: 'Please enter top RSS title.',
                    confirmButtonColor: '#d33',
                    confirmButtonText: 'OK'
                });
                return;
            } else {
                formData.append('TopTitle', topTitle);
            }
            formData.append('isTopCustom', topCustomRss);
        }
        if ($('#btnBStandard').hasClass('btn-active')) {
            bottomTitle = $('#BottomTitle').val();
            bottomLink = $('#BottomFeed').val();

            if (bottomTitle || bottomLink) {
                if (!bottomTitle || !bottomLink) {
                    Swal.fire({
                        icon: 'warning',
                        title: 'Warning',
                        text: 'Please enter bottom RSS title and RSS feed.',
                        confirmButtonColor: '#d33',
                        confirmButtonText: 'OK'
                    });
                    return;
                } else {
                    if (!urlPattern.test(bottomLink)) {
                        Swal.fire("Warning", "Please enter a valid Link (e.g., https://www.example.com).", "warning");
                        return;
                    }
                    formData.append('BottomTitle', bottomTitle);
                    formData.append('BottomFeed', bottomLink);
                }
            }
        } else {
            bottomCustomRss = true;
            bottomTitle = $('#BottomTitle').val();
            if (!bottomTitle) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Warning',
                    text: 'Please enter bottom RSS title.',
                    confirmButtonColor: '#d33',
                    confirmButtonText: 'OK'
                });
                return;
            } else {
                formData.append('BottomTitle', bottomTitle);
            }
            formData.append('isBottomCustom', bottomCustomRss);
        }

        formData.append('ChannelId', channelId);
        if ((topTitle == "" || topTitle == undefined) && (topLink == "" || topLink == undefined) && (bottomTitle == "" || bottomTitle == undefined) && (bottomLink == "" || bottomLink == undefined) && (topCustomRss == false || topCustomRss == undefined) && (bottomCustomRss == false || bottomCustomRss == undefined)) {
            Swal.fire({
                icon: 'warning',
                title: 'Warning',
                text: 'Please enter at least one RSS feed.',
                confirmButtonColor: '#3085d6',
                confirmButtonText: 'OK'
            });
            return;
        }
        $.ajax({
            url: connection + 'api/ChannelDetails/SaveStandardRSSFeed',
            type: "POST",
            contentType: false,
            processData: false,
            data: formData,
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (response) {
                Swal.fire({
                    icon: response.StatusCode === 200 ? 'success' : 'error',
                    title: response.StatusCode === 200 ? 'Success' : 'Error',
                    text: response.Message,
                    confirmButtonColor: response.StatusCode === 200 ? '#3085d6' : '#d33',
                    confirmButtonText: 'OK'
                });
                GetStandardRssFeed();
            },
            error: function () {
                Swal.fire({
                    icon: 'error',
                    title: 'Error',
                    text: 'An error occurred while saving RSS feeds.',
                    confirmButtonColor: '#d33',
                    confirmButtonText: 'OK'
                });
            }
        });
    });
    GetStandardRssFeed();
    function GetStandardRssFeed() {
        $.ajax({
            url: connection + 'api/ChannelDetails/GetStandardRssFeed?ChannelId='+channelId,
            type: "GET",
            contentType: false,
            processData: false,
            headers: {
                'Authorization': 'Bearer ' + jwtToken
            },
            success: function (response) {
                if (response.StatusCode === 200) {
                    if (response.Details) {
                        console.log(response.Details);
                        for (let i = 0; i < response.Details.length; i++){
                           var data=response.Details[i];
                            if (data.IsTopRss == true) {
                                if (data.IsCustomRss == true) {
                                    $('#btnTCustom').addClass('btn-active').removeClass('btn-inactive');
                                    $('#btnTStandard').removeClass('btn-active').addClass('btn-inactive');
                                    $('#TopTitle').val(data.Title);
                                    $('.top').addClass('d-none');
                                    $('.toprss').removeClass('d-none');
                                } else {
                                    $('#btnTStandard').addClass('btn-active').removeClass('btn-inactive');
                                    $('#btnTCustom').removeClass('btn-active').addClass('btn-inactive');
                                    $('.top').removeClass('d-none');
                                    $('.toprss').addClass('d-none');
                                    $('#TopTitle').val(data.Title);
                                    $('#TopFeed').val(data.RssFeed);
                                }                        }
                            if (data.IsBottomRss == true) {
                                if (data.IsCustomRss == true) {
                                    $('#btnBCustom').addClass('btn-active').removeClass('btn-inactive');
                                    $('#btnBStandard').removeClass('btn-active').addClass('btn-inactive');
                                    $('.bottom').addClass('d-none');
                                    $('.bottomrss').removeClass('d-none');
                                    $('#BottomTitle').val(data.Title);
                                } else {
                                    $('#BottomTitle').val(data.Title);
                                    $('#BottomFeed').val(data.RssFeed);
                                    $('#btnBStandard').addClass('btn-active').removeClass('btn-inactive');
                                    $('#btnBCustom').removeClass('btn-active').addClass('btn-inactive');
                                    $('.bottom').removeClass('d-none');
                                    $('.bottomrss').addClass('d-none');
                                } 
                           
                            }

                       }
                    }
                    
                }
            },
            error: function () {
                console.error('Error fetching standard RSS feed.');
            }
            });
    }
});