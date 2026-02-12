// AppointmentManagementSystem.Infrastructure/Helpers/QRCodeGenerator.cs
using QRCoder;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace AppointmentManagementSystem.Infrastructure.Helpers
{
    public static class QRCodeHelper
    {
        public static string GenerateQRCode(string data, string filePath = null)
        {
            using (var qrGenerator = new QRCodeGenerator())
            {
                var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
                using (var qrCode = new QRCode(qrCodeData))
                {
                    using (var qrCodeImage = qrCode.GetGraphic(20))
                    {
                        if (string.IsNullOrEmpty(filePath))
                        {
                            // Return as base64 string
                            using (var ms = new MemoryStream())
                            {
                                qrCodeImage.Save(ms, ImageFormat.Png);
                                return $"data:image/png;base64,{Convert.ToBase64String(ms.ToArray())}";
                            }
                        }
                        else
                        {
                            // Save to file
                            Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                            qrCodeImage.Save(filePath, ImageFormat.Png);
                            return filePath;
                        }
                    }
                }
            }
        }

        public static byte[] GenerateQRCodeBytes(string data)
        {
            using (var qrGenerator = new QRCodeGenerator())
            {
                var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
                using (var qrCode = new QRCode(qrCodeData))
                {
                    using (var qrCodeImage = qrCode.GetGraphic(20))
                    {
                        using (var ms = new MemoryStream())
                        {
                            qrCodeImage.Save(ms, ImageFormat.Png);
                            return ms.ToArray();
                        }
                    }
                }
            }
        }

        public static string GenerateQRCodeForCertificate(string certificateNumber, string baseUrl)
        {
            var verificationUrl = $"{baseUrl}/api/certificates/verify/{certificateNumber}";
            return GenerateQRCode(verificationUrl);
        }

        public static string GenerateQRCodeForAppointment(string appointmentNumber, string baseUrl)
        {
            var appointmentUrl = $"{baseUrl}/api/appointments/{appointmentNumber}";
            return GenerateQRCode(appointmentUrl);
        }
    }
}