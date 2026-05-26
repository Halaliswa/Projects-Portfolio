// Services/QRCodeService.cs
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using QRCoder;

namespace ScalaPharmacy.Services
{
    public interface IQRCodeService
    {
        string GenerateQRCode(string data);
        string GenerateShiftQRCode(int shiftId, int employeeId, DateTime shiftDate);
        string GenerateAccessCode(int shiftId, int employeeId, DateTime shiftDate);
        bool ValidateQRCode(string qrCodeData, int shiftId, int employeeId);
        bool ValidateAccessCode(string accessCode, int shiftId, int employeeId);
    }

    public class QRCodeService : IQRCodeService
    {
        private readonly Random _random = new Random();

        public string GenerateQRCode(string data)
        {
            using (var qrGenerator = new QRCodeGenerator())
            {
                var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
                using (var qrCode = new QRCode(qrCodeData))
                {
                    using (var bitmap = qrCode.GetGraphic(20))
                    {
                        using (var stream = new MemoryStream())
                        {
                            bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                            return Convert.ToBase64String(stream.ToArray());
                        }
                    }
                }
            }
        }

        public string GenerateShiftQRCode(int shiftId, int employeeId, DateTime shiftDate)
        {
            // Create unique token for this shift
            var token = $"{shiftId}|{employeeId}|{shiftDate:yyyyMMdd}|{Guid.NewGuid().ToString().Substring(0, 8)}";
            var encryptedToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));
            return GenerateQRCode(encryptedToken);
        }

        public string GenerateAccessCode(int shiftId, int employeeId, DateTime shiftDate)
        {
            // Generate a 6-digit code based on shift and employee IDs
            var hash = (shiftId * 7919 + employeeId * 7019 + shiftDate.Day * 6089) % 1000000;
            var code = hash.ToString("D6");

            // Add a check digit for validation
            var checkDigit = (code.Sum(c => int.Parse(c.ToString())) % 10).ToString();
            var fullCode = code + checkDigit;

            return fullCode;
        }

        public bool ValidateQRCode(string qrCodeData, int shiftId, int employeeId)
        {
            try
            {
                // Decode the QR code data
                var decodedBytes = Convert.FromBase64String(qrCodeData);
                var decodedString = System.Text.Encoding.UTF8.GetString(decodedBytes);
                var parts = decodedString.Split('|');

                if (parts.Length >= 3)
                {
                    var parsedShiftId = int.Parse(parts[0]);
                    var parsedEmployeeId = int.Parse(parts[1]);
                    var shiftDate = DateTime.ParseExact(parts[2], "yyyyMMdd", null);

                    return parsedShiftId == shiftId &&
                           parsedEmployeeId == employeeId &&
                           shiftDate.Date == DateTime.Today;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        public bool ValidateAccessCode(string accessCode, int shiftId, int employeeId)
        {
            if (string.IsNullOrEmpty(accessCode) || accessCode.Length != 7)
                return false;

            var code = accessCode.Substring(0, 6);
            var providedCheckDigit = accessCode.Substring(6, 1);

            // Regenerate the expected code
            var expectedHash = (shiftId * 7919 + employeeId * 7019 + DateTime.Today.Day * 6089) % 1000000;
            var expectedCode = expectedHash.ToString("D6");
            var expectedCheckDigit = (expectedCode.Sum(c => int.Parse(c.ToString())) % 10).ToString();

            return code == expectedCode && providedCheckDigit == expectedCheckDigit;
        }
    }
}