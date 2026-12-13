using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MyApp1.Models;

namespace MyApp1.Services
{
    public class PasswordResetTokenProviderService : DataProtectorTokenProvider<UserM>
    {
        public PasswordResetTokenProviderService(
                IDataProtectionProvider provider,
                IOptions<PasswordResetTokenProviderServiceOptions> options,
                ILogger<DataProtectorTokenProvider<UserM>> logger
            ) : base(provider, options, logger)
        { 
        }
    }

    public class PasswordResetTokenProviderServiceOptions : DataProtectionTokenProviderOptions
    {
    }
}
