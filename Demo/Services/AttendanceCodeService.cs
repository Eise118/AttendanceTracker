namespace Demo.Services;

public class AttendanceCodeService
{
    // Dictionary mapping attendance codes to session info
    private readonly Dictionary<string, (int SessionId, DateTime Expiration)> _codeToSession = new();
    
    // Dictionary mapping session IDs to their codes
    private readonly Dictionary<int, (string Code, DateTime Expiration)> _sessionToCode = new();
    
    // Generate a code for a session
    public string GenerateCodeForSession(int sessionId, DateTime expiration)
    {
        // Generate a random 6-digit code
        var random = new Random();
        var code = random.Next(100000, 999999).ToString();
        
        // Remove any existing code for this session
        RemoveCodeForSession(sessionId);
        
        // Store the new code in both dictionaries for bidirectional lookup
        _codeToSession[code] = (sessionId, expiration);
        _sessionToCode[sessionId] = (code, expiration);
        
        return code;
    }
    
    // Check if a code is valid and get session info
    public bool TryValidateCode(string code, out (int SessionId, DateTime Expiration) sessionInfo)
    {
        if (_codeToSession.TryGetValue(code, out sessionInfo))
        {
            // Check if code is still valid
            if (sessionInfo.Expiration > DateTime.Now)
            {
                return true;
            }
            else
            {
                // Remove expired code
                _codeToSession.Remove(code);
                _sessionToCode.Remove(sessionInfo.SessionId);
            }
        }
        
        sessionInfo = default;
        return false;
    }
    
    // Get code for a specific session
    public bool TryGetCodeForSession(int sessionId, out (string Code, DateTime Expiration) codeInfo)
    {
        if (_sessionToCode.TryGetValue(sessionId, out codeInfo))
        {
            // Check if code is still valid
            if (codeInfo.Expiration > DateTime.Now)
            {
                return true;
            }
            else
            {
                // Remove expired code
                _sessionToCode.Remove(sessionId);
                _codeToSession.Remove(codeInfo.Code);
            }
        }
        
        codeInfo = default;
        return false;
    }
    
    // Remove code for a session
    public void RemoveCodeForSession(int sessionId)
    {
        if (_sessionToCode.TryGetValue(sessionId, out var codeInfo))
        {
            _codeToSession.Remove(codeInfo.Code);
            _sessionToCode.Remove(sessionId);
        }
    }
}

public class SessionInfo
{
    public int SessionId { get; set; }
    public DateTime Expiration { get; set; }
}