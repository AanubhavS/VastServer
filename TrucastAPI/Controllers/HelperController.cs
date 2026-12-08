using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.Json;
using TrueCastMobileAPI.Model;

namespace TrueCastMobileAPI.Controllers
{
    public class HelperController : ControllerBase
    {
        [NonAction]
        public SQLResponse ReadProcResponse(string response)
        {
            if (string.IsNullOrEmpty(response))
            {
                return new SQLResponse()
                {
                    Status = 0
                };
            }

            return JsonSerializer.Deserialize<SQLResponse>(response);
        }

        [NonAction]
        public SqlParameter SQLParameter(string parameterName, object value, System.Data.DbType dbType)
        {
            return new SqlParameter()
            {
                ParameterName = $"@{parameterName}",
                DbType = dbType,
                Value = value
            };
        }

        [NonAction]
        public SqlParameter SQLParameter(string parameterName, Guid value)
        {
            return new SqlParameter()
            {
                ParameterName = $"@{parameterName}",
                DbType = System.Data.DbType.Guid,
                Value = value
            };
        }

        [NonAction]
        public SqlParameter SQLParameter(string parameterName, string value, int length, System.Data.ParameterDirection direction = System.Data.ParameterDirection.Input)
        {
            return new SqlParameter()
            {
                ParameterName = $"@{parameterName}",
                DbType = System.Data.DbType.String,
                Size = length,
                Direction = direction,
                Value = value
            };
        }

        [NonAction]
        public SqlParameter SQLParameter(string parameterName, string? value, int length)
        {
            return new SqlParameter()
            {
                ParameterName = $"@{parameterName}",
                DbType = System.Data.DbType.String,
                Size = length,
                Value = value
            };
        }
        [NonAction]
        public SqlParameter SQLParameter(string parameterName, string value)
        {
            return new SqlParameter()
            {
                ParameterName = $"@{parameterName}",
                DbType = System.Data.DbType.String,
                Value = value
            };
        }
        [NonAction]
        public SqlParameter SQLParameter(string parameterName, int value)
        {
            return new SqlParameter()
            {
                ParameterName = $"@{parameterName}",
                DbType = System.Data.DbType.Int32,
                Value = value
            };
        }

        [NonAction]
        public SqlParameter SQLParameter(string parameterName, DateTime? value)
        {
            return new SqlParameter()
            {
                ParameterName = $"@{parameterName}",
                DbType = System.Data.DbType.DateTime,
                Value = value ?? (object)DBNull.Value
            };
        }
    }
}
