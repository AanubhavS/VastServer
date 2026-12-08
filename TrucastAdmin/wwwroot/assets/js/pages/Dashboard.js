$(document).ready(function () {
	let connection = getAPIConnection();
	let jwtToken = localStorage.getItem("jwtToken");
	GetCount();
	function GetCount() {
		isLoading = true;
		var url = connection + "api/Admin/GetUserAndChannelCounts";
		
		$.ajax({
			url: url,
			method: 'POST',
			headers: {
				'Authorization': 'Bearer ' + jwtToken
			},
			success: function (response) {
				if (response.Status === 200) {
					// Access the counts directly from the Details object
					$('#tcCount').text(response.Details.ChannelTotalCount);
					$('#tcACount').text(response.Details.ChannelActiveCount);
					$('#tcICount').text(response.Details.ChannelInactiveCount);
					$('#tuCount').text(response.Details.UserTotalCount);
					$('#tuACount').text(response.Details.UserActiveCount);
					$('#tuICount').text(response.Details.UserInactiveCount);
				} else if (response.Status === 404) {
					console.error("Counts not found");
				} else {
					console.error("Failed to retrieve channel details");
				}
			}
,
			error: function (xhr, status, error) {
				console.error("Error occurred: ", error);
			}
		});
	}
});