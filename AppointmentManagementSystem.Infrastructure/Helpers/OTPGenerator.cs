// AppointmentManagementSystem.Infrastructure/Helpers/OTPGenerator.cs
using System;
using System.Security.Cryptography;

namespace AppointmentManagementSystem.Infrastructure.Helpers
{
    public static class OTPGenerator
    {
        public static string GenerateOTP(int length = 6)
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var tokenData = new byte[length];
                rng.GetBytes(tokenData);

                // Convert to numeric OTP
                var result = new char[length];
                for (int i = 0; i < length; i++)
                {
                    result[i] = (char)('0' + (tokenData[i] % 10));
                }

                return new string(result);
            }
        }

        public static string GenerateAlphaNumericOTP(int length = 8)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            using (var rng = RandomNumberGenerator.Create())
            {
                var tokenData = new byte[length];
                rng.GetBytes(tokenData);

                var result = new char[length];
                for (int i = 0; i < length; i++)
                {
                    result[i] = chars[tokenData[i] % chars.Length];
                }

                return new string(result);
            }
        }

        public static DateTime GetOTPExpiry(int minutes = 5)
        {
            return DateTime.UtcNow.AddMinutes(minutes);
        }

        public static bool IsOTPExpired(DateTime expiryTime)
        {
            return DateTime.UtcNow > expiryTime;
        }
    }
}