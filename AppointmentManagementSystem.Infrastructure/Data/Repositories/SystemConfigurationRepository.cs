// AppointmentManagementSystem.Infrastructure/Data/Repositories/SystemConfigurationRepository.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data.Repositories
{
    public class SystemConfigurationRepository : Repository<SystemConfiguration>, ISystemConfigurationRepository
    {
        public SystemConfigurationRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<string> GetConfigValueAsync(string configKey)
        {
            var config = await _context.SystemConfigurations
                .FirstOrDefaultAsync(sc => sc.ConfigKey == configKey && sc.IsActive);

            return config?.ConfigValue;
        }

        public async Task<SystemConfiguration> GetConfigAsync(string configKey)
        {
            return await _context.SystemConfigurations
                .FirstOrDefaultAsync(sc => sc.ConfigKey == configKey && sc.IsActive);
        }

        public async Task<IEnumerable<SystemConfiguration>> GetConfigsByCategoryAsync(string category)
        {
            return await _context.SystemConfigurations
                .Where(sc => sc.Category == category && sc.IsActive)
                .OrderBy(sc => sc.ConfigKey)
                .ToListAsync();
        }

        public async Task<bool> SetConfigValueAsync(string configKey, string configValue)
        {
            var config = await GetConfigAsync(configKey);
            if (config == null)
            {
                config = new SystemConfiguration
                {
                    Id = Guid.NewGuid(),
                    ConfigKey = configKey,
                    ConfigValue = configValue,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _context.SystemConfigurations.AddAsync(config);
            }
            else
            {
                config.ConfigValue = configValue;
                config.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> GetIntConfigAsync(string configKey, int defaultValue = 0)
        {
            var value = await GetConfigValueAsync(configKey);
            if (int.TryParse(value, out int result))
                return result;
            return defaultValue;
        }

        public async Task<decimal> GetDecimalConfigAsync(string configKey, decimal defaultValue = 0)
        {
            var value = await GetConfigValueAsync(configKey);
            if (decimal.TryParse(value, out decimal result))
                return result;
            return defaultValue;
        }

        public async Task<bool> GetBoolConfigAsync(string configKey, bool defaultValue = false)
        {
            var value = await GetConfigValueAsync(configKey);
            if (bool.TryParse(value, out bool result))
                return result;
            return defaultValue;
        }
    }

    //public interface ISystemConfigurationRepository : IRepository<SystemConfiguration>
    //{
    //    Task<string> GetConfigValueAsync(string configKey);
    //    Task<SystemConfiguration> GetConfigAsync(string configKey);
    //    Task<IEnumerable<SystemConfiguration>> GetConfigsByCategoryAsync(string category);
    //    Task<bool> SetConfigValueAsync(string configKey, string configValue);
    //    Task<int> GetIntConfigAsync(string configKey, int defaultValue = 0);
    //    Task<decimal> GetDecimalConfigAsync(string configKey, decimal defaultValue = 0);
    //    Task<bool> GetBoolConfigAsync(string configKey, bool defaultValue = false);
    //}
}