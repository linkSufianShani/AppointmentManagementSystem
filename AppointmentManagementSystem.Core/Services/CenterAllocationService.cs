// AppointmentManagementSystem.Core/Services/CenterAllocationService.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public interface ICenterAllocationService
    {
        Task<Guid?> AllocateCenterAsync(Guid userId, string city, bool isRetake);
        Task ReallocateCentersAsync(string city = null);
        Task<Dictionary<string, int>> GetAllocationDistributionAsync(string city);
        Task UpdateAllocationWeightsAsync(Dictionary<Guid, int> weights);
    }

    public class CenterAllocationService : ICenterAllocationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CenterAllocationService> _logger;
        private readonly IConfiguration _configuration;

        public CenterAllocationService(
            IUnitOfWork unitOfWork,
            ILogger<CenterAllocationService> logger,
            IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<Guid?> AllocateCenterAsync(Guid userId, string city, bool isRetake)
        {
            try
            {
                // Get all active and approved centers in the specified city
                var centers = (await _unitOfWork.TrainingCenters.GetCentersByCityAsync(city))
                    .Where(c => c.IsActive && c.IsApproved)
                    .ToList();

                if (!centers.Any())
                    return null;

                // Get retake limit percentage from configuration
                var retakePercentage = await _unitOfWork.SystemConfigurations.GetIntConfigAsync("MaxRetakePercentage", 10);

                // Separate retake and first-time slots
                var retakeCenters = new List<TrainingCenter>();
                var firstTimeCenters = new List<TrainingCenter>();

                foreach (var center in centers)
                {
                    // Calculate available slots
                    var availableSlots = center.DailyQuota - center.CurrentAllocation;

                    if (availableSlots <= 0)
                        continue;

                    // Calculate retake slots for this center
                    var retakeSlots = (int)Math.Floor(center.DailyQuota * (retakePercentage / 100m));
                    var currentRetakes = await GetCurrentRetakeCountAsync(center.Id, DateTime.Today);
                    var availableRetakeSlots = Math.Max(0, retakeSlots - currentRetakes);

                    if (isRetake)
                    {
                        if (availableRetakeSlots > 0)
                            retakeCenters.Add(center);
                    }
                    else
                    {
                        if (availableSlots - currentRetakes > 0)
                            firstTimeCenters.Add(center);
                    }
                }

                // Select center based on allocation algorithm
                TrainingCenter selectedCenter = null;

                if (isRetake && retakeCenters.Any())
                {
                    selectedCenter = await SelectCenterByLoadBalancingAsync(retakeCenters, true);
                }
                else if (!isRetake && firstTimeCenters.Any())
                {
                    selectedCenter = await SelectCenterByLoadBalancingAsync(firstTimeCenters, false);
                }

                if (selectedCenter == null)
                {
                    // Try any available slot if specific type not available
                    var allAvailable = centers
                        .Where(c => c.CurrentAllocation < c.DailyQuota)
                        .ToList();

                    selectedCenter = await SelectCenterByLoadBalancingAsync(allAvailable, isRetake);
                }

                if (selectedCenter != null)
                {
                    // Increment allocation
                    selectedCenter.CurrentAllocation++;
                    await _unitOfWork.TrainingCenters.UpdateAsync(selectedCenter);
                    await _unitOfWork.CompleteAsync();

                    _logger.LogInformation($"Allocated center {selectedCenter.CenterCode} to user {userId} in {city}");
                    return selectedCenter.Id;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error allocating center for user {userId} in {city}");
                return null;
            }
        }

        public async Task ReallocateCentersAsync(string city = null)
        {
            try
            {
                var centers = string.IsNullOrEmpty(city)
                    ? await _unitOfWork.TrainingCenters.GetApprovedCentersAsync()
                    : await _unitOfWork.TrainingCenters.GetCentersByCityAsync(city);

                foreach (var center in centers)
                {
                    // Reset daily allocation
                    center.CurrentAllocation = 0;
                    await _unitOfWork.TrainingCenters.UpdateAsync(center);

                    // Generate appointment slots for today
                    await GenerateDailySlotsAsync(center.Id, DateTime.Today);
                }

                await _unitOfWork.CompleteAsync();
                _logger.LogInformation($"Reallocated centers for city: {city ?? "all"}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error reallocating centers for city: {city ?? "all"}");
            }
        }

        public async Task<Dictionary<string, int>> GetAllocationDistributionAsync(string city)
        {
            var distribution = new Dictionary<string, int>();

            var centers = await _unitOfWork.TrainingCenters.GetCentersByCityAsync(city);

            foreach (var center in centers)
            {
                var utilization = center.DailyQuota > 0
                    ? (int)Math.Round((decimal)center.CurrentAllocation / center.DailyQuota * 100)
                    : 0;

                distribution.Add(center.CenterName, utilization);
            }

            return distribution;
        }

        public async Task UpdateAllocationWeightsAsync(Dictionary<Guid, int> weights)
        {
            foreach (var (centerId, weight) in weights)
            {
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
                if (center != null)
                {
                    // Store weight in system configurations or a dedicated table
                    await _unitOfWork.SystemConfigurations.SetConfigValueAsync(
                        $"CenterWeight_{centerId}",
                        weight.ToString());
                }
            }
        }

        private async Task<TrainingCenter> SelectCenterByLoadBalancingAsync(List<TrainingCenter> centers, bool isRetake)
        {
            if (!centers.Any())
                return null;

            // Get custom weights if configured
            var weightedCenters = new List<(TrainingCenter Center, double Weight)>();

            foreach (var center in centers)
            {
                var weight = await GetCenterWeightAsync(center.Id);
                var availableSlots = center.DailyQuota - center.CurrentAllocation;

                // Adjust weight based on available slots
                var slotWeight = (double)availableSlots / center.DailyQuota;
                var finalWeight = weight * (1 + slotWeight);

                weightedCenters.Add((center, finalWeight));
            }

            // Random weighted selection
            var totalWeight = weightedCenters.Sum(w => w.Weight);
            var randomValue = new Random().NextDouble() * totalWeight;
            var currentSum = 0.0;

            foreach (var (center, weight) in weightedCenters.OrderByDescending(w => w.Weight))
            {
                currentSum += weight;
                if (currentSum >= randomValue)
                    return center;
            }

            return weightedCenters.FirstOrDefault().Center;
        }

        private async Task<double> GetCenterWeightAsync(Guid centerId)
        {
            var weightStr = await _unitOfWork.SystemConfigurations.GetConfigValueAsync($"CenterWeight_{centerId}");

            if (double.TryParse(weightStr, out double weight))
                return weight;

            return 1.0; // Default weight
        }

        private async Task<int> GetCurrentRetakeCountAsync(Guid centerId, DateTime date)
        {
            var appointments = await _unitOfWork.Appointments.FindAsync(a =>
                a.TrainingCenterId == centerId &&
                a.AppointmentDate == date &&
                a.IsRetake);

            return appointments.Count();
        }

        private async Task GenerateDailySlotsAsync(Guid centerId, DateTime date)
        {
            // Check if slots already exist for this date
            var existingSlots = await _unitOfWork.AppointmentSlots.GetSlotsByCenterAndDateAsync(centerId, date);
            if (existingSlots.Any())
                return;

            var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
            if (center == null)
                return;

            // Get configuration
            var startTime = TimeSpan.Parse(await _unitOfWork.SystemConfigurations.GetConfigValueAsync("DailyWorkingHoursStart") ?? "09:00");
            var endTime = TimeSpan.Parse(await _unitOfWork.SystemConfigurations.GetConfigValueAsync("DailyWorkingHoursEnd") ?? "17:00");
            var sessionDuration = await _unitOfWork.SystemConfigurations.GetIntConfigAsync("SessionDurationMinutes", 60);

            // Generate slots
            var currentTime = startTime;
            var slots = new List<AppointmentSlot>();

            while (currentTime < endTime)
            {
                slots.Add(new AppointmentSlot
                {
                    Id = Guid.NewGuid(),
                    TrainingCenterId = centerId,
                    SlotDate = date,
                    StartTime = currentTime,
                    EndTime = currentTime.Add(TimeSpan.FromMinutes(sessionDuration)),
                    MaxCapacity = 1, // One person per slot
                    BookedCount = 0,
                    IsActive = true,
                    IsHoliday = false,
                    CreatedAt = DateTime.UtcNow
                });

                currentTime = currentTime.Add(TimeSpan.FromMinutes(sessionDuration));
            }

            foreach (var slot in slots)
            {
                await _unitOfWork.AppointmentSlots.AddAsync(slot);
            }
        }
    }
}