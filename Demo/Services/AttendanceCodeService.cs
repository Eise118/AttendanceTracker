using Demo.Models;
using Microsoft.EntityFrameworkCore;

namespace Demo.Services;

public class AttendanceCodeService
{
    private readonly DB _db;
    private readonly Dictionary<string, (int SessionId, DateTime Expiration)> _codeToSession = new();

    public AttendanceCodeService(DB db)
    {
        _db = db;
        // Load any existing codes from database into memory when service starts
        LoadCodesFromDatabase();
    }

    private void LoadCodesFromDatabase()
    {
        // Get all active sessions with attendance codes
        var today = DateOnly.FromDateTime(DateTime.Now);
        var sessionsWithCodes = _db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .Where(s => s.SessionDate == today &&
                  !string.IsNullOrEmpty(s.AttendanceCode))
            .ToList();

        foreach (var session in sessionsWithCodes)
        {
            if (!string.IsNullOrEmpty(session.AttendanceCode))
            {
                // Calculate expiration time as session end time
                var expirationTime = new DateTime(
                    DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day,
                    session.ClassSchedule.EndTime.Hours,
                    session.ClassSchedule.EndTime.Minutes,
                    session.ClassSchedule.EndTime.Seconds);

                // Only add to cache if not expired
                if (DateTime.Now <= expirationTime)
                {
                    _codeToSession[session.AttendanceCode] = (session.Id, expirationTime);
                }
            }
        }
    }

    // Generate a code for a session
    public string GenerateCodeForSession(int sessionId, DateTime expiration)
    {
        // Generate a random 6-digit code
        Random random = new Random();
        string code = random.Next(100000, 999999).ToString();

        // Store the session info in memory cache
        _codeToSession[code] = (sessionId, expiration);

        // Also update the database record
        var session = _db.ClassSessions.Find(sessionId);
        if (session != null)
        {
            session.AttendanceCode = code;
            _db.SaveChanges();
        }

        return code;
    }

    // Check if a code is valid and get session info
    public bool TryValidateCode(string code, out (int SessionId, DateTime Expiration) sessionInfo)
    {
        // First try to get from in-memory cache
        if (_codeToSession.TryGetValue(code, out sessionInfo) && DateTime.Now <= sessionInfo.Expiration)
        {
            return true;
        }

        // If not in cache or expired in cache, try to get from database
        var session = _db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .FirstOrDefault(s => s.AttendanceCode == code);

        if (session != null)
        {
            // Calculate the expiration time (end of session)
            var today = DateOnly.FromDateTime(DateTime.Now);
            if (session.SessionDate == today)
            {
                var sessionEndTime = new DateTime(
                    DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day,
                    session.ClassSchedule.EndTime.Hours,
                    session.ClassSchedule.EndTime.Minutes,
                    session.ClassSchedule.EndTime.Seconds);

                // Update the sessionInfo
                sessionInfo = (session.Id, sessionEndTime);

                // Update the cache
                _codeToSession[code] = sessionInfo;

                return DateTime.Now <= sessionEndTime;
            }
        }

        // Code doesn't exist or is invalid
        sessionInfo = (0, DateTime.MinValue);
        return false;
    }

    // Check if a session has a valid code
    public bool HasValidCode(int sessionId, out string code, out DateTime expiration)
    {
        // First check the in-memory cache for performance
        foreach (var entry in _codeToSession)
        {
            if (entry.Value.SessionId == sessionId && DateTime.Now <= entry.Value.Expiration)
            {
                code = entry.Key;
                expiration = entry.Value.Expiration;
                return true;
            }
        }

        // If not found in cache, check the database
        var session = _db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .FirstOrDefault(s => s.Id == sessionId && !string.IsNullOrEmpty(s.AttendanceCode));

        if (session != null && !string.IsNullOrEmpty(session.AttendanceCode))
        {
            code = session.AttendanceCode;

            // For sessions today, check if we're still within session time
            var today = DateOnly.FromDateTime(DateTime.Now);
            if (session.SessionDate == today)
            {
                var sessionEndTime = new DateTime(
                    DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day,
                    session.ClassSchedule.EndTime.Hours,
                    session.ClassSchedule.EndTime.Minutes,
                    session.ClassSchedule.EndTime.Seconds);

                expiration = sessionEndTime;

                // Only valid if we haven't passed the expiration
                if (DateTime.Now <= expiration)
                {
                    // Update the cache
                    _codeToSession[code] = (sessionId, expiration);
                    return true;
                }
            }
        }

        // No valid code found
        code = null;
        expiration = DateTime.MinValue;
        return false;
    }
}