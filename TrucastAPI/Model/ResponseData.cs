using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace TrueCastMobileAPI.Model
{
    public class ResponseData
    {
        public string Message { get; set; }
        public object Details { get; set; }
        public int StatusCode { get; set; }
        public string Token { get; set; } = string.Empty;

    }
    public class ResponseDataContest
    {
        public string Message { get; set; }
        public object Details { get; set; }
        public int StatusCode { get; set; }
        public string ContestImage { get; set; }
        public string ContestLink { get; set; }
        public string Token { get; set; } = string.Empty;

    }
    public class ResponseData1
    {
        public string Message { get; set; }
        public object Details { get; set; }
        public int StatusCode { get; set; }
        public string Token { get; set; } = string.Empty;
    }
    public class ResponseData2
    {
        public string Message { get; set; }
        public object Details { get; set; }
        public int StatusCode { get; set; }
        public int Count {  get; set; }
        public string Token { get; set; } = string.Empty;
    }
 
        public class EmailFModel
    {
        [Required(ErrorMessage = "EmailAddress is required.")]
        [MaxLength(200, ErrorMessage = "EmailAddress cannot exceed 200 characters.")]
        public string EmailAddress { get; set; }
    }
    public class MailOtpFModel
    {
        [Required(ErrorMessage = "EmailId is required.")]
        [MaxLength(200, ErrorMessage = "EmailId cannot exceed 200 characters.")]
        public string EmailId { get; set; }
        [Required(ErrorMessage = "EmailOTP is required.")]
        [MaxLength(6, ErrorMessage = "EmailOTP cannot exceed 6 characters.")]
        public string EmailOTP { get; set; }
    }

   
}
