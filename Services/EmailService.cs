// Services/EmailService.cs
using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web.Configuration;

namespace ScalaPharmacy.Services
{
    public interface IEmailService
    {
        Task SendPharmacistWelcomeEmailAsync(string email, string firstName, string lastName, string password);
        Task SendPasswordResetEmailAsync(string email, string resetLink);
    }

    public class EmailService : IEmailService
    {
        public async Task SendPharmacistWelcomeEmailAsync(string email, string firstName, string lastName, string password)
        {
            var subject = "Welcome to Scala Pharmacy - Your Pharmacist Account Created";
            var body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <style>
                        body {{
                            font-family: Arial, sans-serif;
                            line-height: 1.6;
                            color: #333;
                        }}
                        .container {{
                            max-width: 600px;
                            margin: 0 auto;
                            padding: 20px;
                            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
                            border-radius: 10px;
                        }}
                        .content {{
                            background: white;
                            padding: 30px;
                            border-radius: 10px;
                            margin-top: 20px;
                        }}
                        .header {{
                            text-align: center;
                            padding: 20px;
                            color: white;
                        }}
                        .header h1 {{
                            margin: 0;
                            font-size: 24px;
                        }}
                        .button {{
                            display: inline-block;
                            padding: 12px 24px;
                            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
                            color: white;
                            text-decoration: none;
                            border-radius: 5px;
                            margin-top: 20px;
                        }}
                        .footer {{
                            text-align: center;
                            margin-top: 20px;
                            font-size: 12px;
                            color: #666;
                        }}
                        .credentials {{
                            background: #f8f9fa;
                            padding: 15px;
                            border-radius: 5px;
                            margin: 20px 0;
                            border-left: 4px solid #667eea;
                        }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>Welcome to Scala Pharmacy!</h1>
                            <p>Your Pharmacist Account has been created</p>
                        </div>
                        <div class='content'>
                            <h2>Hello {firstName} {lastName},</h2>
                            <p>We are excited to welcome you to the Scala Pharmacy team! Your pharmacist account has been successfully created.</p>
                            
                            <div class='credentials'>
                                <strong>Your Login Credentials:</strong><br />
                                <strong>Email:</strong> {email}<br />
                                <strong>Temporary Password:</strong> <code style='background: #e9ecef; padding: 2px 6px; border-radius: 3px;'>{password}</code>
                            </div>
                            
                            <p><strong>Important:</strong> Please change your password after your first login for security purposes.</p>
                            
                            <div style='text-align: center;'>
                                <a href='http://localhost:5000/Account/Login' class='button'>Click Here to Login</a>
                            </div>
                            
                            <p>If you have any questions or need assistance, please contact the system administrator.</p>
                            
                            <p>Best regards,<br />
                            <strong>Scala Pharmacy Management Team</strong></p>
                        </div>
                        <div class='footer'>
                            <p>This is an automated message, please do not reply to this email.</p>
                            <p>&copy; @DateTime.Now.Year Scala Pharmacy. All rights reserved.</p>
                        </div>
                    </div>
                </body>
                </html>
            ";

            await SendEmailAsync(email, subject, body);
        }

        public async Task SendPasswordResetEmailAsync(string email, string resetLink)
        {
            var subject = "Password Reset Request - Scala Pharmacy";
            var body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .content {{ background: #f8f9fa; padding: 30px; border-radius: 10px; }}
                        .button {{ display: inline-block; padding: 12px 24px; background: #667eea; color: white; text-decoration: none; border-radius: 5px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='content'>
                            <h2>Password Reset Request</h2>
                            <p>We received a request to reset your password. Click the button below to create a new password:</p>
                            <div style='text-align: center;'>
                                <a href='{resetLink}' class='button'>Reset Password</a>
                            </div>
                            <p>If you didn't request this, please ignore this email.</p>
                            <p>This link will expire in 24 hours.</p>
                        </div>
                    </div>
                </body>
                </html>
            ";

            await SendEmailAsync(email, subject, body);
        }

        private async Task SendEmailAsync(string to, string subject, string body)
        {
            try
            {
                // Configure email settings - Update these with your actual SMTP settings
                var smtpHost = WebConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(WebConfigurationManager.AppSettings["SmtpPort"] ?? "587");
                var smtpUser = WebConfigurationManager.AppSettings["SmtpUser"] ?? "noreply@scalapharmacy.co.za";
                var smtpPassword = WebConfigurationManager.AppSettings["SmtpPassword"] ?? "";
                var fromEmail = WebConfigurationManager.AppSettings["FromEmail"] ?? "noreply@scalapharmacy.co.za";
                var fromName = WebConfigurationManager.AppSettings["FromName"] ?? "Scala Pharmacy";

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(smtpUser, smtpPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, fromName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };
                    mailMessage.To.Add(to);

                    await client.SendMailAsync(mailMessage);
                }
            }
            catch (Exception ex)
            {
                // Log error - for development, write to console
                System.Diagnostics.Debug.WriteLine($"Email sending failed: {ex.Message}");
                // Don't throw - we don't want to break the user flow if email fails
            }
        }
    }
}