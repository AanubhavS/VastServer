using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using TrueCastMobileAPI.Data;

namespace TrueCastMobileAPI.Services
{
	public class FirebaseMessagingService
	{
		public async Task<List<string>> SendNotificationAsync(
			List<string> fcmDeviceTokens,
			string title,
			string message,
			TruCastContext _dbContext,
			string projectName // <-- new parameter
		)
		{
			var validTokens = new List<string>();

			// Get the FirebaseMessaging instance for the specified project
			var messaging = FirebaseMessaging.GetMessaging(FirebaseApp.GetInstance(projectName));

			foreach (var token in fcmDeviceTokens)
			{

				if (projectName == "RadioStation" && token == "cFub2923SsqZ5EhmcyKr4z:APA91bFirMjYikmz0oLbGVaFapPyD4x0czh3sCBCJKJIo1GkDsx_gvZjH_MdRW0MNC9I0YAqbDcFdL-zMyAiZGBTfGbWAYqmwM9DseyLXS6Gv-XP1RZkSf0")
				{
					int a = 11;
				}
				try
				{
					var messageToSend = new Message
					{
						Token = token,
						Notification = new Notification
						{
							Title = title,
							Body = message
						}
					};

					string response = await messaging.SendAsync(messageToSend);
					Console.WriteLine($"Notification sent to {token} via {projectName}: {response}");
					validTokens.Add(token);
				}
				catch (FirebaseMessagingException ex)
				{
					if (ex.MessagingErrorCode == MessagingErrorCode.Unregistered)
					{
						Console.WriteLine($"Invalid token for {projectName}: {token}");
						var userDeviceToken = await _dbContext.UserDeviceTokens
															  .FirstOrDefaultAsync(x => x.FcmDeviceToken == token);
						if (userDeviceToken != null)
						{
							userDeviceToken.IsActive = false;
							_dbContext.UserDeviceTokens.Update(userDeviceToken);
							await _dbContext.SaveChangesAsync();
						}
					}
					else
					{
						Console.WriteLine($"Error sending via {projectName} to {token}: {ex.Message}");
					}
				}
			}

			return validTokens;
		}

		public async Task TestendNotificationAsync(

		)
		{
			var validTokens = new List<string>();

			// Get the FirebaseMessaging instance for the specified project
			var messaging = FirebaseMessaging.GetMessaging(FirebaseApp.GetInstance("RadioStation"));

			try
			{
				var messageToSend = new Message
				{
					Token = "favMS1LmMUdFgu539EL5Fj:APA91bGwXLxZ6L0ayJNY6Jiq1NX0dZuIDuDg9DhRBE37oZnUGx7eH2Aw0hmPc4yhQtSATRSCnNlPbUueQlmaTFDnjaed4guOuCNST5xiMjHlqsPE1YMApr4",
					//Token = "fXfuQSONh0-oolx1oWfawq:APA91bEAWgY9ToU_uAq2FZiuy_0mcBhZ7Y-FD-Gxc5bJQeMuTnT0eYzXS7_7_4mewBNOFnoK2lbwppfdu4nNcYc1xZ5bk4U9lcPNd9zkV4jhTAhdegcZCrU",
					Notification = new Notification
					{
						Title = "Test Notification",
						Body = "Hello test"
					}
				};

				string response = await messaging.SendAsync(messageToSend);
				Console.WriteLine($"Notification sent");
				//	validTokens.Add(token);
			}
			catch (FirebaseMessagingException ex)
			{
				//if (ex.MessagingErrorCode == MessagingErrorCode.Unregistered)
				//{
				//	Console.WriteLine($"Invalid token for {projectName}: {token}");
				//	var userDeviceToken = await _dbContext.UserDeviceTokens
				//										  .FirstOrDefaultAsync(x => x.FcmDeviceToken == token);
				//	if (userDeviceToken != null)
				//	{
				//		userDeviceToken.IsActive = false;
				//		_dbContext.UserDeviceTokens.Update(userDeviceToken);
				//		await _dbContext.SaveChangesAsync();
				//	}
				//}
				//else
				//{
				//	Console.WriteLine($"Error sending via {projectName} to {token}: {ex.Message}");
				//}
			}

			//return validTokens;
		}
	}
}
