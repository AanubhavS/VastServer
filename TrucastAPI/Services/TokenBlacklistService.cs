using System.Collections.Concurrent;

namespace TrueCastMobileAPI.Services
{
    public class TokenBlacklistService
    {
        private readonly HashSet<string> _revokedTokens = new HashSet<string>();

        public bool RevokeToken(string token)
        {
            return _revokedTokens.Add(token);
        }

        public bool IsTokenRevoked(string token)
        {
            return _revokedTokens.Contains(token);
        }
    }
}
