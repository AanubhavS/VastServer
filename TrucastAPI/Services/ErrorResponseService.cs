using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Services
{
    public class ErrorResponseService
    {
        public CustomerErrorResponseViewModel CreateErrorResponse (int status, string error)
        {
            return new CustomerErrorResponseViewModel
            {
                Status = status,
                Error = error,
                Details = null
            };
        }
    }
}
