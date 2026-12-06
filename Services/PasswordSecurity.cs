using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using MiniLoyalty.Models;

namespace MiniLoyalty.Services;

/// <summary>
/// Hỗ trợ băm và xác thực mật khẩu Sys_User tương thích ASP.NET Core Identity PasswordHasher,
/// đồng thời hỗ trợ tương thích ngược cho tài khoản mẫu chưa băm và tự động nâng cấp lên hash khi đăng nhập.
/// </summary>
public static class PasswordSecurity
{
    private static readonly PasswordHasher<SysUserEntity> Hasher = new();

    public static string Hash(SysUserEntity user, string plaintext)
        => Hasher.HashPassword(user, plaintext);

    public static bool Verify(SysUserEntity user, string providedPassword, out bool needsRehash)
    {
        needsRehash = false;
        var stored = user.UserPassword;
        if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(providedPassword))
            return false;

        if (stored.StartsWith("AQAAAA", StringComparison.Ordinal))
        {
            try
            {
                var res = Hasher.VerifyHashedPassword(user, stored, providedPassword);
                if (res == PasswordVerificationResult.Success) return true;
                if (res == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    needsRehash = true;
                    return true;
                }
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Tương thích tài khoản legacy/seed lưu plaintext, so sánh constant-time và đánh dấu nâng cấp sang hash.
        var a = Encoding.UTF8.GetBytes(stored);
        var b = Encoding.UTF8.GetBytes(providedPassword);
        if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b))
            return false;

        needsRehash = true;
        return true;
    }
}
