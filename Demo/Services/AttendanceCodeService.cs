using System;
using System.Collections.Generic;

namespace Demo.Services;

public class AttendanceCodeService
{
    // Dictionary mapping attendance codes to session info (still need this for expiration checking)
    private readonly Dictionary<string, (int SessionId, DateTime Expiration)> _codeToSession = new();

    // Generate a code for a session
    public string GenerateCodeForSession(int sessionId, DateTime expiration)
    {
        // Generate a random 6-digit code
        Random random = new Random();
        string code = random.Next(100000, 999999).ToString();

        // Store the session info
        _codeToSession[code] = (sessionId, expiration);

        return code;
    }

    // Check if a code is valid and get session info
    public bool TryValidateCode(string code, out (int SessionId, DateTime Expiration) sessionInfo)
    {
        if (_codeToSession.TryGetValue(code, out sessionInfo))
        {
            // If code exists and is not expired, it's valid
            return DateTime.Now <= sessionInfo.Expiration;
        }

        // Code doesn't exist
        sessionInfo = (0, DateTime.MinValue);
        return false;
    }
}