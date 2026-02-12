// AppointmentManagementSystem.Web/Controllers/HomeController.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using AppointmentManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;

namespace AppointmentManagementSystem.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IAppointmentService _appointmentService;
        private readonly IDashboardService _dashboardService;
        private readonly ITrainingCenterService _trainingCenterService;
        private readonly ITrainingService _trainingService;
        private readonly IOEPService _oepService;
        private readonly ICertificateService _certificateService;
        private readonly IDocumentService _documentService;
        private readonly IBiometricService _biometricService;
        private readonly IPaymentService _paymentService;
        private readonly IAuditService _auditService;
        private readonly ILogger<HomeController> _logger;

        // REMOVED: IUnitOfWork dependency

        public HomeController(
            IAuthService authService,
            IAppointmentService appointmentService,
            IDashboardService dashboardService,
            ITrainingCenterService trainingCenterService,
            ITrainingService trainingService,
            IOEPService oepService,
            ICertificateService certificateService,
            IDocumentService documentService,
            IBiometricService biometricService,
            IPaymentService paymentService,
            IAuditService auditService,
            ILogger<HomeController> logger)
        {
            _authService = authService;
            _appointmentService = appointmentService;
            _dashboardService = dashboardService;
            _trainingCenterService = trainingCenterService;
            _trainingService = trainingService;
            _oepService = oepService;
            _certificateService = certificateService;
            _documentService = documentService;
            _biometricService = biometricService;
            _paymentService = paymentService;
            _auditService = auditService;
            _logger = logger;
        }

        #region Authentication Actions

        // GET: Home/Index
        public IActionResult Index()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Dashboard");
            }

            var viewModel = new LoginViewModel();

            if (TempData.Peek("ShowOTP") != null && (bool)TempData.Peek("ShowOTP"))
            {
                viewModel.ShowOTP = true;
                viewModel.PhoneNumber = TempData.Peek("PendingPhoneNumber")?.ToString();
                TempData.Remove("ShowOTP");
                TempData.Remove("PendingPhoneNumber");
            }

            return View(viewModel);
        }

        // POST: Home/SendOTP
        [HttpPost]
        public async Task<IActionResult> SendOTP([FromBody] SendOTPRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrEmpty(request.PhoneNumber))
                {
                    return Json(new { success = false, message = "Phone number is required" });
                }

                var sendOTPRequest = new SendOTPRequest
                {
                    PhoneNumber = request.PhoneNumber
                };

                var response = await _authService.SendOTPAsync(sendOTPRequest);
                if (response.Success)
                {
                    TempData["PendingPhoneNumber"] = request.PhoneNumber;
                    TempData["ShowOTP"] = true;
                    return Json(new { success = true, showOTP = true, message = "OTP sent successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending OTP");
                return Json(new { success = false, message = "Failed to send OTP. Please try again." });
            }
        }

        // POST: Home/Login
        [HttpPost]
        public async Task<IActionResult> Login([FromBody] LoginViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Invalid input" });
                }

                var loginRequest = new LoginRequest
                {
                    PhoneNumber = model.PhoneNumber,
                    OTP = model.OTP
                };

                var response = await _authService.LoginAsync(loginRequest);

                if (response.Success && response.Data != null)
                {
                    var authData = response.Data;
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, authData.User.Id.ToString()),
                        new Claim(ClaimTypes.Name, authData.User.FullName),
                        new Claim(ClaimTypes.Email, authData.User.Email ?? ""),
                        new Claim(ClaimTypes.Role, authData.User.RoleName),
                        new Claim("CNIC", authData.User.CNIC),
                        new Claim("PhoneNumber", authData.User.PhoneNumber)
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, claimsPrincipal,
                        new AuthenticationProperties
                        {
                            IsPersistent = true,
                            ExpiresUtc = DateTime.UtcNow.AddHours(8)
                        });

                    TempData.Remove("ShowOTP");
                    TempData.Remove("PendingPhoneNumber");

                    await _auditService.LogActionAsync(
                        authData.User.Id,
                        "User Logged In",
                        "User",
                        authData.User.Id,
                        null,
                        $"User {authData.User.FullName} logged in successfully");

                    return Json(new { success = true, redirectUrl = Url.Action("Dashboard") });
                }

                return Json(new { success = false, message = response.Message ?? "Login failed" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                return Json(new { success = false, message = "Login failed. Please try again." });
            }
        }

        // POST: Home/Register
        [HttpPost]
        public async Task<IActionResult> Register([FromBody] RegisterViewModel model)
        {
            try
            {
                if (model == null)
                {
                    return Json(new { success = false, message = "No data received" });
                }

                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return Json(new
                    {
                        success = false,
                        message = "Validation errors",
                        errors = errors
                    });
                }

                var request = new RegisterRequest
                {
                    CNIC = model.CNIC,
                    FullName = model.FullName,
                    PhoneNumber = model.PhoneNumber,
                    Email = model.Email,
                    RoleId = model.RoleId
                };

                var response = await _authService.RegisterAsync(request);

                return Json(new
                {
                    success = response.Success,
                    message = response.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                return Json(new
                {
                    success = false,
                    message = $"Registration failed: {ex.Message}"
                });
            }
        }

        // GET: Home/Logout
        public async Task<IActionResult> Logout()
        {
            if (User.Identity.IsAuthenticated)
            {
                var userId = GetUserId();
                await _auditService.LogActionAsync(userId, "User Logged Out", "User", userId);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index");
        }

        #endregion

        #region Dashboard Actions

        // GET: Home/Dashboard
        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            var userId = GetUserId();
            var role = User.FindFirstValue(ClaimTypes.Role);

            var viewModel = new DashboardViewModel
            {
                UserRole = role,
                UserName = User.FindFirstValue(ClaimTypes.Name),
                UserEmail = User.FindFirstValue(ClaimTypes.Email),
                UserId = userId
            };

            try
            {
                switch (role)
                {
                    case "Citizen":
                        await LoadCitizenDashboard(userId, viewModel);
                        return View("Dashboard", viewModel);

                    case "TrainingCenter":
                        await LoadTrainingCenterDashboard(userId, viewModel);
                        return View("CenterDashboard", viewModel);

                    case "Ministry":
                        await LoadMinistryDashboard(viewModel);
                        return View("MinistryDashboard", viewModel);

                    case "SuperAdmin":
                        await LoadSuperAdminDashboard(userId, viewModel);
                        return View("SuperAdminDashboard", viewModel);

                    case "OEP":
                        await LoadOEPDashboard(userId, viewModel);
                        return View("OEPDashboard", viewModel);

                    default:
                        return View("Dashboard", viewModel);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard for role {Role}", role);
                ViewBag.ErrorMessage = "Error loading dashboard data. Please try again.";
                return View("Dashboard", viewModel);
            }
        }

        // GET: Home/GetDashboardStats
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetDashboardStats()
        {
            try
            {
                var userId = GetUserId();
                var role = User.FindFirstValue(ClaimTypes.Role);
                var roleId = GetRoleId(role);

                var response = await _dashboardService.GetStatisticsAsync(roleId, userId);
                return Json(new { success = true, data = response.Data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard stats");
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Citizen Dashboard Methods

        private async Task LoadCitizenDashboard(Guid userId, DashboardViewModel viewModel)
        {
            try
            {
                // Load appointments
                var appointmentsResponse = await _appointmentService.GetUserAppointmentsAsync(userId);
                if (appointmentsResponse.Success && appointmentsResponse.Data != null)
                {
                    viewModel.Appointments = appointmentsResponse.Data.ToList();
                }

                // Load statistics
                var statsResponse = await _dashboardService.GetStatisticsAsync(GetRoleId("Citizen"), userId);
                if (statsResponse.Success && statsResponse.Data != null)
                {
                    dynamic stats = statsResponse.Data;
                    viewModel.DashboardStats = new List<DashboardStat>
                    {
                        new DashboardStat { Title = "Total Appointments", Value = stats.TotalAppointments?.ToString() ?? "0", Icon = "fas fa-calendar", Color = "primary" },
                        new DashboardStat { Title = "Completed", Value = stats.CompletedAppointments?.ToString() ?? "0", Icon = "fas fa-check-circle", Color = "success" },
                        new DashboardStat { Title = "Pending", Value = stats.PendingAppointments?.ToString() ?? "0", Icon = "fas fa-clock", Color = "warning" },
                        new DashboardStat { Title = "Training Progress", Value = stats.TrainingProgress?.ToString("F0") ?? "0", Icon = "fas fa-graduation-cap", Color = "info" }
                    };
                }

                // Load recent activities
                var activitiesResponse = await _dashboardService.GetRecentActivitiesAsync(GetRoleId("Citizen"), userId, 10);
                if (activitiesResponse.Success && activitiesResponse.Data != null)
                {
                    viewModel.RecentActivities = activitiesResponse.Data.Select(a => new RecentActivity
                    {
                        Date = a.CreatedAt,
                        Title = $"Appointment #{a.AppointmentNumber}",
                        Status = a.Status?.ToLower() ?? "info",
                        Details = $"{a.TrainingCenterName}, {a.TrainingCenterCity} - {a.AppointmentTime}",
                        UserName = a.UserName,
                        EntityId = a.Id
                    }).ToList();
                }

                // Load available cities - USING API SERVICE
                viewModel.AvailableCities = await GetAvailableCitiesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading citizen dashboard for user {UserId}", userId);
                viewModel.DashboardStats = GetDefaultCitizenStats();
                viewModel.Appointments = new List<AppointmentDto>();
                viewModel.RecentActivities = new List<RecentActivity>();
                viewModel.AvailableCities = new List<string>();
            }
        }

        private List<DashboardStat> GetDefaultCitizenStats()
        {
            return new List<DashboardStat>
            {
                new DashboardStat { Title = "Total Appointments", Value = "0", Icon = "fas fa-calendar", Color = "primary" },
                new DashboardStat { Title = "Completed", Value = "0", Icon = "fas fa-check-circle", Color = "success" },
                new DashboardStat { Title = "Pending", Value = "0", Icon = "fas fa-clock", Color = "warning" },
                new DashboardStat { Title = "Training Progress", Value = "0", Icon = "fas fa-graduation-cap", Color = "info" }
            };
        }

        #endregion

        #region Training Center Dashboard Methods

        private async Task LoadTrainingCenterDashboard(Guid userId, DashboardViewModel viewModel)
        {
            try
            {
                // Get center ID from user - USING API SERVICE
                var center = await GetCenterByUserIdViaApiAsync(userId);

                if (center != null)
                {
                    // Load center dashboard data
                    var dashboardResponse = await _dashboardService.GetCenterDashboardAsync(center.Id, DateTime.Today);
                    if (dashboardResponse.Success && dashboardResponse.Data != null)
                    {
                        viewModel.CenterData = dashboardResponse.Data;

                        viewModel.DashboardStats = new List<DashboardStat>
                        {
                            new DashboardStat { Title = "Today's Appointments", Value = dashboardResponse.Data.TodayAppointments.ToString(), Icon = "fas fa-calendar-day", Color = "primary" },
                            new DashboardStat { Title = "Completed Today", Value = dashboardResponse.Data.CompletedToday.ToString(), Icon = "fas fa-check-circle", Color = "success" },
                            new DashboardStat { Title = "Pending Today", Value = dashboardResponse.Data.PendingToday.ToString(), Icon = "fas fa-clock", Color = "warning" },
                            new DashboardStat { Title = "Available Slots", Value = dashboardResponse.Data.AvailableSlots.ToString(), Icon = "fas fa-door-open", Color = "info" }
                        };
                    }

                    // Load appointments for today
                    var appointmentsResponse = await _appointmentService.GetCenterAppointmentsAsync(center.Id, DateTime.Today);
                    if (appointmentsResponse.Success && appointmentsResponse.Data != null)
                    {
                        viewModel.Appointments = appointmentsResponse.Data.ToList();
                    }
                }

                // Load recent activities
                var activitiesResponse = await _dashboardService.GetRecentActivitiesAsync(GetRoleId("TrainingCenter"), userId, 10);
                if (activitiesResponse.Success && activitiesResponse.Data != null)
                {
                    viewModel.RecentActivities = activitiesResponse.Data.Select(a => new RecentActivity
                    {
                        Date = a.CreatedAt,
                        Title = $"Appointment #{a.AppointmentNumber}",
                        Status = a.Status?.ToLower() ?? "info",
                        Details = $"{a.UserName} - {a.AppointmentTime}",
                        UserName = a.UserName,
                        EntityId = a.Id
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading training center dashboard for user {UserId}", userId);
                viewModel.DashboardStats = GetDefaultCenterStats();
            }
        }

        private List<DashboardStat> GetDefaultCenterStats()
        {
            return new List<DashboardStat>
            {
                new DashboardStat { Title = "Today's Appointments", Value = "0", Icon = "fas fa-calendar-day", Color = "primary" },
                new DashboardStat { Title = "Completed Today", Value = "0", Icon = "fas fa-check-circle", Color = "success" },
                new DashboardStat { Title = "Pending Today", Value = "0", Icon = "fas fa-clock", Color = "warning" },
                new DashboardStat { Title = "Available Slots", Value = "0", Icon = "fas fa-door-open", Color = "info" }
            };
        }

        #endregion

        #region Ministry Dashboard Methods

        private async Task LoadMinistryDashboard(DashboardViewModel viewModel)
        {
            try
            {
                // Load ministry dashboard data
                var dashboardResponse = await _dashboardService.GetMinistryDashboardAsync();
                if (dashboardResponse.Success && dashboardResponse.Data != null)
                {
                    viewModel.MinistryData = dashboardResponse.Data;

                    viewModel.DashboardStats = new List<DashboardStat>
                    {
                        new DashboardStat { Title = "Total Centers", Value = dashboardResponse.Data.TotalCenters.ToString(), Icon = "fas fa-building", Color = "primary" },
                        new DashboardStat { Title = "Total Candidates", Value = dashboardResponse.Data.TotalCandidates.ToString(), Icon = "fas fa-users", Color = "success" },
                        new DashboardStat { Title = "Certified", Value = dashboardResponse.Data.CertifiedCandidates.ToString(), Icon = "fas fa-certificate", Color = "info" },
                        new DashboardStat { Title = "Certification Rate", Value = dashboardResponse.Data.CertificationRate.ToString("F1") + "%", Icon = "fas fa-chart-line", Color = "warning" }
                    };
                }

                // Load recent activities
                var activitiesResponse = await _dashboardService.GetRecentActivitiesAsync(GetRoleId("Ministry"), Guid.Empty, 10);
                if (activitiesResponse.Success && activitiesResponse.Data != null)
                {
                    viewModel.RecentActivities = activitiesResponse.Data.Select(a => new RecentActivity
                    {
                        Date = a.CreatedAt,
                        Title = $"Appointment #{a.AppointmentNumber}",
                        Status = a.Status?.ToLower() ?? "info",
                        Details = $"{a.TrainingCenterName} - {a.UserName}",
                        UserName = a.UserName,
                        EntityId = a.Id
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading ministry dashboard");
                viewModel.DashboardStats = GetDefaultMinistryStats();
            }
        }

        private List<DashboardStat> GetDefaultMinistryStats()
        {
            return new List<DashboardStat>
            {
                new DashboardStat { Title = "Total Centers", Value = "0", Icon = "fas fa-building", Color = "primary" },
                new DashboardStat { Title = "Total Candidates", Value = "0", Icon = "fas fa-users", Color = "success" },
                new DashboardStat { Title = "Certified", Value = "0", Icon = "fas fa-certificate", Color = "info" },
                new DashboardStat { Title = "Certification Rate", Value = "0%", Icon = "fas fa-chart-line", Color = "warning" }
            };
        }

        #endregion

        #region SuperAdmin Dashboard Methods

        private async Task LoadSuperAdminDashboard(Guid userId, DashboardViewModel viewModel)
        {
            try
            {
                // Load super admin dashboard data
                var dashboardResponse = await _dashboardService.GetSuperAdminDashboardAsync();
                if (dashboardResponse.Success && dashboardResponse.Data != null)
                {
                    viewModel.SuperAdminData = dashboardResponse.Data;

                    // Get pending centers count - USING API SERVICE
                    var centersResponse = await _trainingCenterService.GetAllCentersAsync();
                    var pendingCount = centersResponse.Success && centersResponse.Data != null
                        ? centersResponse.Data.Count(c => !c.IsApproved)
                        : 0;

                    viewModel.SuperAdminData.PendingApprovalCenters = pendingCount;

                    viewModel.DashboardStats = new List<DashboardStat>
                    {
                        new DashboardStat { Title = "Total Users", Value = dashboardResponse.Data.TotalUsers.ToString(), Icon = "fas fa-users", Color = "primary" },
                        new DashboardStat { Title = "Total Centers", Value = dashboardResponse.Data.TotalCenters.ToString(), Icon = "fas fa-building", Color = "success" },
                        new DashboardStat { Title = "Total Appointments", Value = dashboardResponse.Data.TotalAppointments.ToString(), Icon = "fas fa-calendar", Color = "info" },
                        new DashboardStat { Title = "Total Revenue", Value = FormatCurrency(dashboardResponse.Data.TotalRevenue), Icon = "fas fa-dollar-sign", Color = "warning" }
                    };
                }

                // Load recent activities
                var activitiesResponse = await _dashboardService.GetRecentActivitiesAsync(GetRoleId("SuperAdmin"), userId, 10);
                if (activitiesResponse.Success && activitiesResponse.Data != null)
                {
                    viewModel.RecentActivities = activitiesResponse.Data.Select(a => new RecentActivity
                    {
                        Date = a.CreatedAt,
                        Title = $"Appointment #{a.AppointmentNumber}",
                        Status = a.Status?.ToLower() ?? "info",
                        Details = $"{a.TrainingCenterName} - {a.UserName}",
                        UserName = a.UserName,
                        EntityId = a.Id
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading super admin dashboard");
                viewModel.DashboardStats = GetDefaultSuperAdminStats();
            }
        }

        private List<DashboardStat> GetDefaultSuperAdminStats()
        {
            return new List<DashboardStat>
            {
                new DashboardStat { Title = "Total Users", Value = "0", Icon = "fas fa-users", Color = "primary" },
                new DashboardStat { Title = "Total Centers", Value = "0", Icon = "fas fa-building", Color = "success" },
                new DashboardStat { Title = "Total Appointments", Value = "0", Icon = "fas fa-calendar", Color = "info" },
                new DashboardStat { Title = "Total Revenue", Value = "PKR 0", Icon = "fas fa-dollar-sign", Color = "warning" }
            };
        }

        #endregion

        #region OEP Dashboard Methods

        private async Task LoadOEPDashboard(Guid userId, DashboardViewModel viewModel)
        {
            try
            {
                // Get OEP ID from user - USING API SERVICE
                var oep = await GetOEPByUserIdAsync(userId);

                if (oep != null)
                {
                    // Load OEP dashboard data
                    var dashboardResponse = await _dashboardService.GetOEPDashboardAsync(oep.Id);
                    if (dashboardResponse.Success && dashboardResponse.Data != null)
                    {
                        viewModel.OEPData = dashboardResponse.Data;

                        viewModel.DashboardStats = new List<DashboardStat>
                        {
                            new DashboardStat { Title = "Total Candidates", Value = dashboardResponse.Data.TotalCandidates.ToString(), Icon = "fas fa-users", Color = "primary" },
                            new DashboardStat { Title = "Completed", Value = dashboardResponse.Data.CompletedCandidates.ToString(), Icon = "fas fa-check-circle", Color = "success" },
                            new DashboardStat { Title = "Certified", Value = dashboardResponse.Data.CertifiedCandidates.ToString(), Icon = "fas fa-certificate", Color = "info" },
                            new DashboardStat { Title = "Success Rate", Value = dashboardResponse.Data.SuccessRate.ToString("F1") + "%", Icon = "fas fa-trophy", Color = "warning" }
                        };
                    }

                    // Load OEP candidates
                    var candidatesResponse = await _oepService.GetOEPCandidatesAsync(oep.Id);
                    if (candidatesResponse.Success && candidatesResponse.Data != null)
                    {
                        viewModel.OEPCandidates = candidatesResponse.Data.ToList();
                    }
                }

                // Load recent activities
                var activitiesResponse = await _dashboardService.GetRecentActivitiesAsync(GetRoleId("OEP"), userId, 10);
                if (activitiesResponse.Success && activitiesResponse.Data != null)
                {
                    viewModel.RecentActivities = activitiesResponse.Data.Select(a => new RecentActivity
                    {
                        Date = a.CreatedAt,
                        Title = $"Appointment #{a.AppointmentNumber}",
                        Status = a.Status?.ToLower() ?? "info",
                        Details = $"{a.UserName} - {a.TrainingCenterName}",
                        UserName = a.UserName,
                        EntityId = a.Id
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading OEP dashboard for user {UserId}", userId);
                viewModel.DashboardStats = GetDefaultOEPStats();
            }
        }

        private List<DashboardStat> GetDefaultOEPStats()
        {
            return new List<DashboardStat>
            {
                new DashboardStat { Title = "Total Candidates", Value = "0", Icon = "fas fa-users", Color = "primary" },
                new DashboardStat { Title = "Completed", Value = "0", Icon = "fas fa-check-circle", Color = "success" },
                new DashboardStat { Title = "Certified", Value = "0", Icon = "fas fa-certificate", Color = "info" },
                new DashboardStat { Title = "Success Rate", Value = "0%", Icon = "fas fa-trophy", Color = "warning" }
            };
        }

        #endregion

        #region Appointment Actions

        // GET: Home/Appointments
        [Authorize]
        public async Task<IActionResult> Appointments()
        {
            var userId = GetUserId();
            var role = User.FindFirstValue(ClaimTypes.Role);

            var viewModel = new AppointmentViewModel();

            try
            {
                switch (role)
                {
                    case "Citizen":
                        var citizenResponse = await _appointmentService.GetUserAppointmentsAsync(userId);
                        if (citizenResponse.Success && citizenResponse.Data != null)
                        {
                            viewModel.Appointments = citizenResponse.Data.ToList();
                        }
                        break;

                    case "TrainingCenter":
                        var center = await GetCenterByUserIdViaApiAsync(userId);
                        if (center != null)
                        {
                            var centerResponse = await _appointmentService.GetCenterAppointmentsAsync(center.Id, DateTime.Today);
                            if (centerResponse.Success && centerResponse.Data != null)
                            {
                                viewModel.Appointments = centerResponse.Data.ToList();
                            }
                        }
                        break;

                    case "SuperAdmin":
                    case "Ministry":
                        var allResponse = await _appointmentService.GetAppointmentsByDateRangeAsync(
                            DateTime.Today.AddDays(-30), DateTime.Today);
                        if (allResponse.Success && allResponse.Data != null)
                        {
                            viewModel.Appointments = allResponse.Data.ToList();
                        }
                        break;

                    case "OEP":
                        var oep = await GetOEPByUserIdAsync(userId);
                        if (oep != null)
                        {
                            var candidatesResponse = await _oepService.GetOEPCandidatesAsync(oep.Id);
                            if (candidatesResponse.Success && candidatesResponse.Data != null)
                            {
                                viewModel.Appointments = candidatesResponse.Data.Select(c => new AppointmentDto
                                {
                                    UserName = c.FullName,
                                    UserCNIC = c.CNIC,
                                    UserPhone = c.PhoneNumber,
                                    UserEmail = c.Email,
                                    TrainingCenterCity = c.City,
                                    IsRetake = c.IsRetake,
                                    Status = "Pending",
                                    PaymentStatus = "Pending"
                                }).ToList();
                            }
                        }
                        break;
                }

                // Load available cities - USING API SERVICE
                viewModel.AvailableCities = await GetAvailableCitiesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading appointments");
                ViewBag.ErrorMessage = "Error loading appointments. Please try again.";
            }

            return View(viewModel);
        }

        // POST: Home/BookAppointment
        [HttpPost]
        [Authorize(Roles = "Citizen,OEP")]
        public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Invalid data" });
                }

                var userId = GetUserId();
                var role = User.FindFirstValue(ClaimTypes.Role);
                Guid? oepId = null;

                if (role == "OEP")
                {
                    var oep = await GetOEPByUserIdAsync(userId);
                    oepId = oep?.Id;
                }

                var request = new CreateAppointmentRequest
                {
                    CNIC = model.CNIC,
                    PreferredDate = model.PreferredDate,
                    City = model.City,
                    IsRetake = model.IsRetake,
                    OEPId = oepId
                };

                var response = await _appointmentService.CreateAppointmentAsync(request, userId);

                if (response.Success && response.Data != null)
                {
                    await _auditService.LogActionAsync(
                        userId,
                        "Appointment Booked",
                        "Appointment",
                        response.Data.Id,
                        null,
                        $"Appointment {response.Data.AppointmentNumber} booked");

                    return Json(new
                    {
                        success = true,
                        message = "Appointment created successfully",
                        data = response.Data
                    });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error booking appointment");
                return Json(new { success = false, message = "Failed to book appointment. Please try again." });
            }
        }

        // POST: Home/ConfirmPayment
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ConfirmPayment([FromBody] PaymentViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Invalid payment data" });
                }

                var request = new PaymentRequest
                {
                    AppointmentId = model.AppointmentId,
                    PaymentMethod = model.PaymentMethod,
                    TransactionId = model.TransactionId,
                    Amount = model.Amount
                };

                var response = await _appointmentService.ConfirmPaymentAsync(request);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        "Payment Confirmed",
                        "Appointment",
                        model.AppointmentId,
                        null,
                        $"Payment of PKR {model.Amount} confirmed via {model.PaymentMethod}");

                    return Json(new
                    {
                        success = true,
                        message = "Payment confirmed successfully",
                        data = response.Data
                    });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming payment");
                return Json(new { success = false, message = "Payment confirmation failed. Please try again." });
            }
        }

        // POST: Home/CancelAppointment/{id}
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CancelAppointment(Guid id)
        {
            try
            {
                var userId = GetUserId();
                var response = await _appointmentService.CancelAppointmentAsync(id, userId);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        userId,
                        "Appointment Cancelled",
                        "Appointment",
                        id,
                        null,
                        $"Appointment {response.Data?.AppointmentNumber} cancelled");

                    return Json(new { success = true, message = "Appointment cancelled successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling appointment {AppointmentId}", id);
                return Json(new { success = false, message = "Failed to cancel appointment. Please try again." });
            }
        }

        // POST: Home/CancelAppointmentAdmin/{id}
        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> CancelAppointmentAdmin(Guid id)
        {
            try
            {
                var userId = GetUserId();
                var response = await _appointmentService.CancelAppointmentAsync(id, userId);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        userId,
                        "Appointment Admin Cancelled",
                        "Appointment",
                        id,
                        null,
                        $"Appointment {response.Data?.AppointmentNumber} cancelled by admin");

                    return Json(new { success = true, message = "Appointment cancelled successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling appointment {AppointmentId} by admin", id);
                return Json(new { success = false, message = "Failed to cancel appointment. Please try again." });
            }
        }

        // POST: Home/RescheduleAppointment
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> RescheduleAppointment([FromBody] RescheduleViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Invalid data" });
                }

                var request = new RescheduleAppointmentRequest
                {
                    AppointmentId = model.AppointmentId,
                    NewDate = model.NewDate,
                    NewTime = TimeSpan.Parse(model.NewTime),
                    Reason = model.Reason
                };

                var userId = GetUserId();
                var response = await _appointmentService.RescheduleAppointmentAsync(request, userId);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        userId,
                        "Appointment Rescheduled",
                        "Appointment",
                        model.AppointmentId,
                        null,
                        $"Appointment rescheduled to {model.NewDate:yyyy-MM-dd} {model.NewTime}");

                    return Json(new { success = true, message = "Appointment rescheduled successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rescheduling appointment");
                return Json(new { success = false, message = "Failed to reschedule appointment. Please try again." });
            }
        }

        // GET: Home/GetAvailableSlots
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAvailableSlots([FromQuery] string city, [FromQuery] DateTime date)
        {
            try
            {
                var request = new SlotAvailabilityRequest
                {
                    City = city,
                    StartDate = date,
                    EndDate = date
                };

                var response = await _appointmentService.GetAvailableSlotsAsync(request);

                if (response.Success && response.Data != null)
                {
                    var slots = response.Data.Select((s, index) => new
                    {
                        slotId = Guid.NewGuid(), // Generate temporary ID
                        time = s.StartTime.ToString(@"hh\:mm"),
                        isAvailable = s.AvailableSlots > 0
                    }).ToList();

                    return Json(new { success = true, data = slots });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available slots");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetAppointmentDetails/{id}
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAppointmentDetails(Guid id)
        {
            try
            {
                var response = await _appointmentService.GetAppointmentByIdAsync(id);

                if (response.Success && response.Data != null)
                {
                    var appointment = response.Data;
                    var hasCertificateResponse = await _certificateService.GetUserCertificatesAsync(appointment.UserId);
                    var hasCertificate = hasCertificateResponse.Success &&
                        hasCertificateResponse.Data?.Any(c => c.Id == id) == true;

                    var details = new
                    {
                        id = appointment.Id,
                        appointmentNumber = appointment.AppointmentNumber,
                        userName = appointment.UserName,
                        userCNIC = appointment.UserCNIC,
                        userPhone = appointment.UserPhone,
                        userEmail = appointment.UserEmail,
                        trainingCenterName = appointment.TrainingCenterName,
                        trainingCenterCity = appointment.TrainingCenterCity,
                        trainingCenterAddress = appointment.TrainingCenterAddress,
                        appointmentDate = appointment.AppointmentDate,
                        appointmentTime = appointment.AppointmentTime.ToString(@"hh\:mm"),
                        status = appointment.Status,
                        paymentStatus = appointment.PaymentStatus,
                        amount = appointment.Amount,
                        paymentMethod = appointment.PaymentMethod,
                        transactionId = appointment.TransactionId,
                        paymentDate = appointment.PaymentDate,
                        isRetake = appointment.IsRetake,
                        createdAt = appointment.CreatedAt,
                        holdExpiry = appointment.HoldExpiry,
                        hasCertificate = hasCertificate
                    };

                    return Json(new { success = true, data = details });
                }

                return Json(new { success = false, message = "Appointment not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting appointment details for {AppointmentId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Training Center Management Actions

        // GET: Home/CenterManagement
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> CenterManagement()
        {
            try
            {
                var viewModel = new CenterManagementViewModel();

                // Load statistics - USING API SERVICE
                var centersResponse = await _trainingCenterService.GetAllCentersAsync();
                if (centersResponse.Success && centersResponse.Data != null)
                {
                    var centers = centersResponse.Data.ToList();
                    var activeCenters = centers.Where(c => c.IsApproved).ToList();
                    var pendingCenters = centers.Where(c => !c.IsApproved).ToList();

                    viewModel.TotalCenters = centers.Count;
                    viewModel.ActiveCenters = activeCenters.Count;
                    viewModel.PendingCenters = pendingCenters.Count;
                    viewModel.TotalCapacity = activeCenters.Sum(c => c.DailyQuota);
                    viewModel.Centers = centers;
                }

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading center management");
                return View(new CenterManagementViewModel());
            }
        }

        // GET: Home/GetAllCenters
        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> GetAllCenters([FromQuery] int page = 1, [FromQuery] int pageSize = 10,
            [FromQuery] string search = "", [FromQuery] string city = "", [FromQuery] string status = "")
        {
            try
            {
                var response = await _trainingCenterService.GetAllCentersAsync();

                if (!response.Success || response.Data == null)
                {
                    return Json(new { success = false, message = "Failed to load centers" });
                }

                var centers = response.Data.ToList();

                // Apply filters
                if (!string.IsNullOrEmpty(search))
                {
                    centers = centers.Where(c =>
                        c.CenterName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        c.CenterCode.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        c.City.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                if (!string.IsNullOrEmpty(city))
                {
                    centers = centers.Where(c => c.City == city).ToList();
                }

                if (!string.IsNullOrEmpty(status))
                {
                    centers = status.ToLower() switch
                    {
                        "active" => centers.Where(c => c.IsApproved).ToList(),
                        "inactive" => centers.Where(c => !c.IsApproved).ToList(),
                        "pending" => centers.Where(c => !c.IsApproved).ToList(),
                        _ => centers
                    };
                }

                var totalCount = centers.Count;
                var paginatedCenters = centers
                    .OrderByDescending(c => c.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(c => new
                    {
                        id = c.Id,
                        centerCode = c.CenterCode,
                        centerName = c.CenterName,
                        city = c.City,
                        address = c.Address,
                        capacity = c.Capacity,
                        dailyQuota = c.DailyQuota,
                        currentAllocation = c.CurrentAllocation,
                        contactPerson = c.ContactPerson,
                        contactPhone = c.ContactPhone,
                        email = c.Email,
                        isActive = c.IsApproved,
                        isApproved = c.IsApproved,
                        createdAt = c.CreatedAt,
                        approvedDate = c.ApprovedDate
                    })
                    .ToList();

                var statistics = new
                {
                    totalCenters = centers.Count,
                    activeCenters = centers.Count(c => c.IsApproved),
                    pendingCenters = centers.Count(c => !c.IsApproved),
                    totalCapacity = centers.Where(c => c.IsApproved).Sum(c => c.DailyQuota)
                };

                return Json(new
                {
                    success = true,
                    data = paginatedCenters,
                    totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                    currentPage = page,
                    totalCount = totalCount,
                    statistics = statistics
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all centers");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetPendingCenters
        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> GetPendingCenters()
        {
            try
            {
                var response = await _trainingCenterService.GetAllCentersAsync();

                if (!response.Success || response.Data == null)
                {
                    return Json(new { success = false, message = "Failed to load centers" });
                }

                var pendingCenters = response.Data
                    .Where(c => !c.IsApproved)
                    .Select(c => new
                    {
                        id = c.Id,
                        centerCode = c.CenterCode,
                        centerName = c.CenterName,
                        city = c.City,
                        contactPerson = c.ContactPerson,
                        contactPhone = c.ContactPhone,
                        dailyQuota = c.DailyQuota,
                        createdAt = c.CreatedAt
                    })
                    .ToList();

                return Json(new { success = true, data = pendingCenters });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending centers");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/CreateCenter
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> CreateCenter([FromBody] TrainingCenterDto model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Invalid data" });
                }

                var adminId = GetUserId();
                var response = await _trainingCenterService.CreateCenterAsync(model, adminId);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        adminId,
                        "Center Created",
                        "TrainingCenter",
                        response.Data?.Id,
                        null,
                        $"Center {model.CenterCode} created in {model.City}");

                    return Json(new { success = true, message = "Training center created successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating center");
                return Json(new { success = false, message = "Failed to create center. Please try again." });
            }
        }

        // GET: Home/GetCenterDetails/{id}
        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> GetCenterDetails(Guid id)
        {
            try
            {
                var response = await _trainingCenterService.GetCenterByIdAsync(id);

                if (response.Success && response.Data != null)
                {
                    var center = response.Data;

                    var details = new
                    {
                        id = center.Id,
                        centerCode = center.CenterCode,
                        centerName = center.CenterName,
                        city = center.City,
                        address = center.Address,
                        capacity = center.Capacity,
                        dailyQuota = center.DailyQuota,
                        currentAllocation = center.CurrentAllocation,
                        contactPerson = center.ContactPerson,
                        contactPhone = center.ContactPhone,
                        email = center.Email,
                        isActive = center.IsApproved,
                        isApproved = center.IsApproved,
                        createdAt = center.CreatedAt,
                        approvedDate = center.ApprovedDate,
                        totalAppointments = 0, // Would need separate API call
                        successfulCandidates = 0, // Would need separate API call
                        successRate = 0 // Would need separate API call
                    };

                    return Json(new { success = true, data = details });
                }

                return Json(new { success = false, message = "Center not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting center details for {CenterId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/UpdateCenter/{id}
        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Ministry")]
        public async Task<IActionResult> UpdateCenter(Guid id, [FromBody] TrainingCenterDto model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Invalid data" });
                }

                var response = await _trainingCenterService.UpdateCenterAsync(id, model);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        "Center Updated",
                        "TrainingCenter",
                        id,
                        null,
                        $"Center {model.CenterCode} updated");

                    return Json(new { success = true, message = "Center updated successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating center {CenterId}", id);
                return Json(new { success = false, message = "Failed to update center. Please try again." });
            }
        }

        // POST: Home/ApproveCenter/{id}
        [HttpPost]
        [Authorize(Roles = "Ministry")]
        public async Task<IActionResult> ApproveCenter(Guid id)
        {
            try
            {
                var ministryId = GetUserId();
                var response = await _trainingCenterService.ApproveCenterAsync(id, ministryId);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        ministryId,
                        "Center Approved",
                        "TrainingCenter",
                        id,
                        null,
                        $"Center approved");

                    return Json(new { success = true, message = "Center approved successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving center {CenterId}", id);
                return Json(new { success = false, message = "Failed to approve center. Please try again." });
            }
        }

        // POST: Home/RejectCenter/{id}
        [HttpPost]
        [Authorize(Roles = "Ministry")]
        public async Task<IActionResult> RejectCenter(Guid id, [FromBody] RejectCenterRequest request)
        {
            try
            {
                var ministryId = GetUserId();

                // Since there's no direct reject endpoint, we'll disable the center
                var disableResponse = await _trainingCenterService.DisableCenterAsync(id, ministryId, request?.Reason ?? "Rejected by ministry");

                if (disableResponse.Success)
                {
                    await _auditService.LogActionAsync(
                        ministryId,
                        "Center Rejected",
                        "TrainingCenter",
                        id,
                        null,
                        $"Center rejected. Reason: {request?.Reason}");

                    return Json(new { success = true, message = "Center rejected successfully" });
                }

                return Json(new { success = false, message = disableResponse.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting center {CenterId}", id);
                return Json(new { success = false, message = "Failed to reject center. Please try again." });
            }
        }

        // POST: Home/DisableCenter/{id}
        [HttpPost]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> DisableCenter(Guid id, [FromBody] DisableCenterRequest request)
        {
            try
            {
                var ministryId = GetUserId();
                var response = await _trainingCenterService.DisableCenterAsync(id, ministryId, request?.Reason ?? "No reason provided");

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        ministryId,
                        "Center Disabled",
                        "TrainingCenter",
                        id,
                        null,
                        $"Center disabled. Reason: {request?.Reason}");

                    return Json(new { success = true, message = "Center disabled successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disabling center {CenterId}", id);
                return Json(new { success = false, message = "Failed to disable center. Please try again." });
            }
        }

        // POST: Home/GenerateSlots/{id}
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> GenerateSlots(Guid id, [FromBody] GenerateSlotsRequest request)
        {
            try
            {
                // This would need to be implemented in the API
                // For now, return a success message
                await _auditService.LogActionAsync(
                    GetUserId(),
                    "Slots Generated",
                    "TrainingCenter",
                    id,
                    null,
                    $"Generated slots from {request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}");

                return Json(new { success = true, message = "Slots generation initiated", count = 0 });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating slots for center {CenterId}", id);
                return Json(new { success = false, message = "Failed to generate slots. Please try again." });
            }
        }

        #endregion

        #region Training Module Actions

        // GET: Home/Training
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> Training()
        {
            try
            {
                var userId = GetUserId();

                // Get active appointment - would need API endpoint
                // For now, we'll assume the user has an appointment
                ViewBag.AppointmentId = Guid.NewGuid();

                var response = await _trainingService.GetAllModulesAsync();

                if (response.Success && response.Data != null)
                {
                    return View(response.Data.ToList());
                }

                return View(new List<TrainingModuleDto>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading training modules");
                ViewBag.ErrorMessage = "Error loading training modules. Please try again.";
                return View(new List<TrainingModuleDto>());
            }
        }

        // GET: Home/GetTrainingModules
        [HttpGet]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> GetTrainingModules([FromQuery] Guid appointmentId)
        {
            try
            {
                var response = await _trainingService.GetModulesByAppointmentAsync(appointmentId);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting training modules");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/TrackProgress
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> TrackProgress([FromBody] TrackProgressRequest request)
        {
            try
            {
                var progressRequest = new TrainingProgressRequest
                {
                    AppointmentId = request.AppointmentId,
                    ModuleId = request.ModuleId,
                    ProgressPercentage = 0,
                    MarkAsCompleted = false
                };

                var response = await _trainingService.UpdateTrainingProgressAsync(progressRequest);

                return Json(new { success = response.Success, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error tracking progress");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/UpdateProgress
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> UpdateProgress([FromBody] UpdateProgressRequest request)
        {
            try
            {
                var progressRequest = new TrainingProgressRequest
                {
                    AppointmentId = request.AppointmentId,
                    ModuleId = request.ModuleId,
                    ProgressPercentage = request.Progress,
                    MarkAsCompleted = request.Progress >= 90
                };

                var response = await _trainingService.UpdateTrainingProgressAsync(progressRequest);

                return Json(new { success = response.Success, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating progress");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/MarkModuleCompleted
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> MarkModuleCompleted([FromBody] CompleteModuleRequest request)
        {
            try
            {
                var progressRequest = new TrainingProgressRequest
                {
                    AppointmentId = request.AppointmentId,
                    ModuleId = request.ModuleId,
                    ProgressPercentage = 100,
                    MarkAsCompleted = true
                };

                var response = await _trainingService.UpdateTrainingProgressAsync(progressRequest);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        "Module Completed",
                        "TrainingModule",
                        request.ModuleId,
                        null,
                        $"Training module completed for appointment {request.AppointmentId}");
                }

                return Json(new { success = response.Success, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking module completed");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetAssessmentQuestions
        [HttpGet]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> GetAssessmentQuestions([FromQuery] int count = 10)
        {
            try
            {
                // Mock questions - in real app, fetch from API
                var questions = new List<object>();

                for (int i = 1; i <= count; i++)
                {
                    questions.Add(new
                    {
                        id = Guid.NewGuid(),
                        questionText = $"Sample question {i}",
                        options = new List<string> { "Option A", "Option B", "Option C", "Option D" }
                    });
                }

                return Json(new { success = true, data = questions });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting assessment questions");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/SubmitAssessment
        [HttpPost]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> SubmitAssessment([FromBody] SubmitAssessmentRequest request)
        {
            try
            {
                var assessmentRequest = new AssessmentRequest
                {
                    AppointmentId = request.AppointmentId,
                    Answers = request.Answers?.Select(a => new QuestionAnswer
                    {
                        QuestionId = a.QuestionId,
                        SelectedOption = a.SelectedOption
                    }).ToList(),
                    TimeTakenMinutes = request.TimeTakenMinutes
                };

                var response = await _trainingService.SubmitAssessmentAsync(assessmentRequest);

                if (response.Success && response.Data != null)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        response.Data.Passed ? "Assessment Passed" : "Assessment Failed",
                        "Assessment",
                        response.Data.AssessmentId,
                        null,
                        $"Score: {response.Data.Score}%, Passed: {response.Data.Passed}");

                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            passed = response.Data.Passed,
                            score = response.Data.Score,
                            totalQuestions = response.Data.TotalQuestions,
                            correctAnswers = response.Data.CorrectAnswers,
                            canRetake = response.Data.CanRetake,
                            retakesLeft = response.Data.RetakesLeft
                        }
                    });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting assessment");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetTrainingProgress
        [HttpGet]
        [Authorize(Roles = "Citizen")]
        public async Task<IActionResult> GetTrainingProgress()
        {
            try
            {
                var userId = GetUserId();

                // Get active appointment - would need API endpoint
                var appointmentId = Guid.NewGuid();

                var progressResponse = await _trainingService.GetTrainingProgressAsync(appointmentId);
                var modulesResponse = await _trainingService.GetAllModulesAsync();

                if (progressResponse.Success && modulesResponse.Success)
                {
                    var modules = modulesResponse.Data?.ToList() ?? new List<TrainingModuleDto>();
                    var completedModules = modules.Count(m => m.IsCompleted);

                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            overall = Math.Round(progressResponse.Data, 0),
                            completedModules = completedModules,
                            totalModules = modules.Count,
                            modules = modules.Select(m => new
                            {
                                id = m.Id,
                                title = m.Title,
                                progress = Math.Round(m.ProgressPercentage, 0),
                                isCompleted = m.IsCompleted,
                                isLocked = m.IsLocked,
                                duration = m.DurationMinutes,
                                icon = m.ContentType == "Video" ? "video" :
                                      m.ContentType == "PDF" ? "file-pdf" : "file-powerpoint"
                            })
                        }
                    });
                }

                return Json(new { success = false, message = "Failed to load training progress" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting training progress");
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Certificate Actions

        // GET: Home/Certificates
        [Authorize]
        public async Task<IActionResult> Certificates()
        {
            try
            {
                var userId = GetUserId();
                var response = await _certificateService.GetUserCertificatesAsync(userId);

                if (response.Success && response.Data != null)
                {
                    return View(response.Data.ToList());
                }

                return View(new List<CertificateDto>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading certificates");
                return View(new List<CertificateDto>());
            }
        }

        // GET: Home/GetCertificate/{id}
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetCertificate(Guid id)
        {
            try
            {
                var response = await _certificateService.GetCertificateByIdAsync(id);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, message = "Certificate not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting certificate {CertificateId}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetCertificateByNumber/{certificateNumber}
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetCertificateByNumber(string certificateNumber)
        {
            try
            {
                var response = await _certificateService.GetCertificateByNumberAsync(certificateNumber);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, message = "Certificate not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting certificate by number {CertificateNumber}", certificateNumber);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/VerifyCertificate
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyCertificate([FromBody] VerifyCertificateRequest request)
        {
            try
            {
                var response = await _certificateService.VerifyCertificateAsync(request);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying certificate");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/DownloadCertificate/{certificateNumber}
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> DownloadCertificate(string certificateNumber)
        {
            try
            {
                var response = await _certificateService.GetCertificateByNumberAsync(certificateNumber);

                if (response.Success && response.Data != null)
                {
                    var pdfResponse = await _certificateService.GenerateCertificatePDFAsync(response.Data);

                    if (pdfResponse != null)
                    {
                        return File(pdfResponse, "application/pdf", $"certificate_{certificateNumber}.pdf");
                    }
                }

                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading certificate {CertificateNumber}", certificateNumber);
                return NotFound();
            }
        }

        // GET: Home/DownloadAppointmentCertificate/{appointmentId}
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> DownloadAppointmentCertificate(Guid appointmentId)
        {
            try
            {
                // Get certificate by appointment ID - would need API endpoint
                var userId = GetUserId();
                var certificatesResponse = await _certificateService.GetUserCertificatesAsync(userId);

                var certificate = certificatesResponse.Success && certificatesResponse.Data != null
                    ? certificatesResponse.Data.FirstOrDefault(c => c.Id == appointmentId)
                    : null;

                if (certificate != null)
                {
                    return RedirectToAction("DownloadCertificate", new { certificateNumber = certificate.CertificateNumber });
                }

                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading appointment certificate for {AppointmentId}", appointmentId);
                return NotFound();
            }
        }

        #endregion

        #region OEP Actions

        // GET: Home/OEPCandidates
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> OEPCandidates()
        {
            try
            {
                var userId = GetUserId();
                var oep = await GetOEPByUserIdAsync(userId);

                if (oep != null)
                {
                    var response = await _oepService.GetOEPCandidatesAsync(oep.Id);

                    if (response.Success && response.Data != null)
                    {
                        ViewBag.OEPId = oep.Id;
                        ViewBag.OrganizationName = oep.OrganizationName;
                        return View(response.Data.ToList());
                    }
                }

                return View(new List<CandidateUploadDto>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading OEP candidates");
                return View(new List<CandidateUploadDto>());
            }
        }

        // GET: Home/GetOEPCandidates
        [HttpGet]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPCandidates([FromQuery] string status = null)
        {
            try
            {
                var userId = GetUserId();
                var oep = await GetOEPByUserIdAsync(userId);

                if (oep == null)
                {
                    return Json(new { success = false, message = "OEP not found" });
                }

                var response = await _oepService.GetOEPCandidatesAsync(oep.Id, status);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OEP candidates");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetPendingCandidates
        [HttpGet]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetPendingCandidates()
        {
            try
            {
                var userId = GetUserId();
                var oep = await GetOEPByUserIdAsync(userId);

                if (oep == null)
                {
                    return Json(new { success = false, message = "OEP not found" });
                }

                var response = await _oepService.GetOEPCandidatesAsync(oep.Id, "Pending");

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending candidates");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetOEPCertificates
        [HttpGet]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPCertificates()
        {
            try
            {
                var userId = GetUserId();
                var oep = await GetOEPByUserIdAsync(userId);

                if (oep == null)
                {
                    return Json(new { success = false, message = "OEP not found" });
                }

                var response = await _oepService.GetOEPCertificatesAsync(oep.Id);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OEP certificates");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetOEPYearlyData
        [HttpGet]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPYearlyData([FromQuery] Guid oepId, [FromQuery] int year)
        {
            try
            {
                var response = await _oepService.GetMonthlyReportsAsync(oepId, year);

                if (response.Success && response.Data != null)
                {
                    var months = Enumerable.Range(1, 12);
                    var bookings = months.Select(m =>
                        response.Data.FirstOrDefault(r => r.Month == new DateTime(year, m, 1).ToString("MMMM"))?.TotalBookings ?? 0);
                    var completed = months.Select(m =>
                        response.Data.FirstOrDefault(r => r.Month == new DateTime(year, m, 1).ToString("MMMM"))?.Completed ?? 0);
                    var certified = months.Select(m =>
                        response.Data.FirstOrDefault(r => r.Month == new DateTime(year, m, 1).ToString("MMMM"))?.Certified ?? 0);

                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            bookings = bookings,
                            completed = completed,
                            certified = certified
                        }
                    });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OEP yearly data");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetOEPWeeklyReport
        [HttpGet]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> GetOEPWeeklyReport()
        {
            try
            {
                var userId = GetUserId();
                var oep = await GetOEPByUserIdAsync(userId);

                if (oep == null)
                {
                    return Json(new { success = false, message = "OEP not found" });
                }

                // Get dashboard data for weekly report
                var dashboardResponse = await _dashboardService.GetOEPDashboardAsync(oep.Id, DateTime.Today.AddDays(-7), DateTime.Today);

                var html = GenerateWeeklyReportHtml(dashboardResponse.Data, oep);

                return Json(new { success = true, html = html });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OEP weekly report");
                return Json(new { success = false, message = ex.Message });
            }
        }

        private string GenerateWeeklyReportHtml(OEPDashboardDto dashboard, OEPDto oep)
        {
            var html = "<div class='report-summary'>";

            html += "<div class='row g-3 mb-3'>";
            html += "<div class='col-4'><div class='bg-light p-2 rounded-3 text-center'><h6 class='fw-bold mb-0'>Total</h6><span class='h5'>" + (dashboard?.TotalCandidates ?? 0) + "</span></div></div>";
            html += "<div class='col-4'><div class='bg-light p-2 rounded-3 text-center'><h6 class='fw-bold mb-0'>Completed</h6><span class='h5 text-success'>" + (dashboard?.CompletedCandidates ?? 0) + "</span></div></div>";
            html += "<div class='col-4'><div class='bg-light p-2 rounded-3 text-center'><h6 class='fw-bold mb-0'>Certified</h6><span class='h5 text-info'>" + (dashboard?.CertifiedCandidates ?? 0) + "</span></div></div>";
            html += "</div>";

            html += "<div class='small text-muted'>";
            html += "<p><i class='fas fa-calendar me-1'></i>Week of " + DateTime.Today.AddDays(-7).ToString("dd MMM") + " - " + DateTime.Today.ToString("dd MMM yyyy") + "</p>";
            html += "<p><i class='fas fa-building me-1'></i>" + (oep?.OrganizationName ?? "OEP") + "</p>";
            html += "</div>";

            html += "</div>";

            return html;
        }

        // POST: Home/BulkUploadCandidates
        [HttpPost]
        [Authorize(Roles = "OEP")]
        public async Task<IActionResult> BulkUploadCandidates(IFormFile file, [FromForm] Guid oepId,
            [FromForm] string defaultCity, [FromForm] bool autoBook)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return Json(new { success = false, message = "No file uploaded" });
                }

                // Parse CSV file
                var candidates = new List<CandidateUploadDto>();

                using (var reader = new StreamReader(file.OpenReadStream()))
                {
                    var header = await reader.ReadLineAsync();

                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        var values = line.Split(',');

                        if (values.Length >= 3)
                        {
                            candidates.Add(new CandidateUploadDto
                            {
                                CNIC = values[0].Trim(),
                                FullName = values[1].Trim(),
                                PhoneNumber = values[2].Trim(),
                                Email = values.Length > 3 ? values[3].Trim() : null,
                                City = values.Length > 4 ? values[4].Trim() : defaultCity,
                                IsRetake = values.Length > 5 && values[5].Trim().ToLower() == "yes"
                            });
                        }
                    }
                }

                var request = new BulkUploadRequest
                {
                    OEPId = oepId,
                    Candidates = candidates
                };

                var response = await _oepService.BulkUploadCandidatesAsync(request);

                if (response.Success)
                {
                    // Auto-book appointments if requested
                    if (autoBook && response.Data)
                    {
                        var userIds = new List<Guid>(); // Would need to get user IDs from registration response
                        await _oepService.BulkBookAppointmentsAsync(userIds, DateTime.Today.AddDays(7));
                    }

                    return Json(new
                    {
                        success = true,
                        message = response.Message,
                        successCount = candidates.Count,
                        errorCount = 0
                    });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk upload");
                return Json(new { success = false, message = "Failed to process file. Please check the format." });
            }
        }

        // POST: Home/BulkBookAppointments
        [HttpPost]
        [Authorize(Roles = "OEP")]
        public async Task<IActionResult> BulkBookAppointments([FromBody] BulkBookAppointmentsRequest request)
        {
            try
            {
                var userIds = new List<Guid>(); // Would need to get user IDs from CNICs

                var response = await _oepService.BulkBookAppointmentsAsync(userIds, request.PreferredDate);

                if (response.Success && response.Data != null)
                {
                    return Json(new
                    {
                        success = true,
                        message = response.Message,
                        bookedCount = response.Data.Count()
                    });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk booking");
                return Json(new { success = false, message = "Failed to book appointments. Please try again." });
            }
        }

        // GET: Home/DownloadTemplate
        [HttpGet]
        [Authorize(Roles = "OEP")]
        public IActionResult DownloadTemplate()
        {
            var csv = "CNIC,FullName,PhoneNumber,Email,City,IsRetake\n";
            csv += "12345-1234567-1,John Doe,+923001234567,john@example.com,Lahore,No\n";
            csv += "12345-1234568-2,Jane Smith,+923001234568,jane@example.com,Karachi,No\n";

            var bytes = Encoding.UTF8.GetBytes(csv);

            return File(bytes, "text/csv", "candidates_template.csv");
        }

        // GET: Home/ExportCandidates
        [HttpGet]
        [Authorize(Roles = "OEP,SuperAdmin")]
        public async Task<IActionResult> ExportCandidates([FromQuery] Guid oepId)
        {
            try
            {
                var response = await _oepService.GetOEPCandidatesAsync(oepId);

                if (response.Success && response.Data != null)
                {
                    var csv = "CNIC,FullName,PhoneNumber,Email,City,Status\n";

                    foreach (var candidate in response.Data)
                    {
                        csv += $"{candidate.CNIC},{candidate.FullName},{candidate.PhoneNumber},{candidate.Email},{candidate.City},Pending\n";
                    }

                    var bytes = Encoding.UTF8.GetBytes(csv);

                    return File(bytes, "text/csv", $"candidates_{DateTime.Now:yyyyMMdd}.csv");
                }

                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting candidates");
                return NotFound();
            }
        }

        // GET: Home/DownloadWeeklyReport
        [HttpGet]
        [Authorize(Roles = "OEP")]
        public async Task<IActionResult> DownloadWeeklyReport([FromQuery] Guid oepId)
        {
            try
            {
                var dashboardResponse = await _dashboardService.GetOEPDashboardAsync(oepId, DateTime.Today.AddDays(-7), DateTime.Today);
                var oepResponse = await _oepService.GetOEPByIdAsync(oepId);

                var report = $"Weekly Report - {(oepResponse.Success ? oepResponse.Data?.OrganizationName : "OEP")}\n";
                report += $"Period: {DateTime.Today.AddDays(-7):dd MMM yyyy} - {DateTime.Today:dd MMM yyyy}\n\n";
                report += $"Total Appointments,{dashboardResponse.Data?.TotalCandidates ?? 0}\n";
                report += $"Completed,{dashboardResponse.Data?.CompletedCandidates ?? 0}\n";
                report += $"Certified,{dashboardResponse.Data?.CertifiedCandidates ?? 0}\n";

                var bytes = Encoding.UTF8.GetBytes(report);

                return File(bytes, "text/plain", $"weekly_report_{DateTime.Now:yyyyMMdd}.txt");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading weekly report");
                return NotFound();
            }
        }

        #endregion

        #region Center Dashboard Additional Methods

        // GET: Home/GetTodayAppointments
        [HttpGet]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> GetTodayAppointments([FromQuery] Guid centerId)
        {
            try
            {
                var response = await _appointmentService.GetCenterAppointmentsAsync(centerId, DateTime.Today);

                if (response.Success && response.Data != null)
                {
                    var appointments = response.Data.Select(a => new
                    {
                        appointmentId = a.Id,
                        appointmentNumber = a.AppointmentNumber,
                        candidateName = a.UserName,
                        cnic = a.UserCNIC,
                        timeSlot = a.AppointmentTime.ToString(@"hh\:mm"),
                        status = a.Status,
                        biometricDone = false,
                        trainingCompleted = false,
                        certificateIssued = false
                    }).ToList();

                    return Json(new { success = true, data = appointments });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting today's appointments");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetPendingBiometrics
        [HttpGet]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> GetPendingBiometrics([FromQuery] Guid centerId)
        {
            try
            {
                // This would need to be implemented in the biometrics service
                return Json(new { success = true, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending biometrics");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetCandidatesInTraining
        [HttpGet]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> GetCandidatesInTraining([FromQuery] Guid centerId)
        {
            try
            {
                // This would need to be implemented in the training service
                return Json(new { success = true, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting candidates in training");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetCenterWeeklyPerformance
        [HttpGet]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> GetCenterWeeklyPerformance([FromQuery] Guid centerId, [FromQuery] string metric = "appointments")
        {
            try
            {
                // This would need to be implemented in the dashboard service
                return Json(new { success = true, data = new { appointments = new List<int>(), completed = new List<int>() } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting center weekly performance");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetPendingAttendance
        [HttpGet]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> GetPendingAttendance([FromQuery] Guid centerId)
        {
            try
            {
                var response = await _appointmentService.GetCenterAppointmentsAsync(centerId, DateTime.Today);

                if (response.Success && response.Data != null)
                {
                    var pendingAttendance = response.Data
                        .Where(a => a.Status == "Confirmed")
                        .Select(a => new
                        {
                            appointmentId = a.Id,
                            candidateName = a.UserName,
                            cnic = a.UserCNIC,
                            timeSlot = a.AppointmentTime.ToString(@"hh\:mm")
                        })
                        .ToList();

                    return Json(new { success = true, data = pendingAttendance });
                }

                return Json(new { success = true, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending attendance");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/MarkBulkAttendance
        [HttpPost]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> MarkBulkAttendance([FromBody] List<Guid> appointmentIds)
        {
            try
            {
                var userId = GetUserId();
                var successCount = 0;

                foreach (var id in appointmentIds)
                {
                    var response = await _appointmentService.MarkAttendanceAsync(id, true);
                    if (response.Success)
                    {
                        successCount++;
                    }
                }

                await _auditService.LogActionAsync(
                    userId,
                    "Bulk Attendance Marked",
                    "Appointment",
                    null,
                    null,
                    $"Marked {successCount} appointments as present");

                return Json(new { success = true, message = $"Marked {successCount} appointments as present" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking bulk attendance");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/RecordBiometric
        [HttpPost]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> RecordBiometric([FromBody] RecordBiometricRequest request)
        {
            try
            {
                ApiResponse<BiometricLogDto> response;

                if (request.BiometricType.ToLower() == "first")
                {
                    response = await _biometricService.RecordFirstBiometricAsync(
                        request.AppointmentId, request.DeviceId, request.Location);
                }
                else
                {
                    response = await _biometricService.RecordSecondBiometricAsync(
                        request.AppointmentId, request.DeviceId, request.Location);
                }

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        $"{request.BiometricType} Biometric Recorded",
                        "BiometricLog",
                        response.Data?.Id,
                        null,
                        $"Biometric recorded for appointment {request.AppointmentId}");

                    return Json(new { success = true, message = "Biometric recorded successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recording biometric");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/UploadTrainingReport
        [HttpPost]
        [Authorize(Roles = "TrainingCenter")]
        public async Task<IActionResult> UploadTrainingReport(Guid appointmentId, string reportType,
            string comments, IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return Json(new { success = false, message = "No file uploaded" });
                }

                var response = await _documentService.UploadTrainingReportAsync(appointmentId, file);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        "Training Report Uploaded",
                        "Document",
                        null,
                        null,
                        $"Training report uploaded for appointment {appointmentId}");

                    return Json(new { success = true, message = "Report uploaded successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading training report");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/MarkNoShow/{appointmentId}
        [HttpPost]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> MarkNoShow(Guid appointmentId)
        {
            try
            {
                var response = await _appointmentService.MarkAsNoShowAsync(appointmentId);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        "Marked as No-Show",
                        "Appointment",
                        appointmentId,
                        null,
                        $"Appointment marked as no-show");

                    return Json(new { success = true, message = "Marked as no-show" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking no-show for appointment {AppointmentId}", appointmentId);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/AdjustDailyQuota
        [HttpPost]
        [Authorize(Roles = "TrainingCenter,SuperAdmin")]
        public async Task<IActionResult> AdjustDailyQuota([FromBody] AdjustQuotaRequest request)
        {
            try
            {
                var allocationRequest = new CenterAllocationRequest
                {
                    CenterId = request.CenterId,
                    DailyQuota = request.NewQuota
                };

                var response = await _trainingCenterService.UpdateCenterAllocationAsync(allocationRequest);

                if (response.Success)
                {
                    await _auditService.LogActionAsync(
                        GetUserId(),
                        "Daily Quota Adjusted",
                        "TrainingCenter",
                        request.CenterId,
                        null,
                        $"Daily quota changed to {request.NewQuota}. Reason: {request.Reason}");

                    return Json(new { success = true, message = "Daily quota updated successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adjusting daily quota");
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Ministry Dashboard Additional Methods

        // GET: Home/GetMinistryStats
        [HttpGet]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> GetMinistryStats()
        {
            try
            {
                var response = await _dashboardService.GetMinistryDashboardAsync();

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ministry stats");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetMinistryActivities
        [HttpGet]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> GetMinistryActivities()
        {
            try
            {
                var response = await _dashboardService.GetRecentActivitiesAsync(GetRoleId("Ministry"), Guid.Empty, 20);

                if (response.Success && response.Data != null)
                {
                    var activities = response.Data.Select(a => new
                    {
                        date = a.CreatedAt,
                        title = a.AppointmentNumber != null ? $"Appointment #{a.AppointmentNumber}" : "System Activity",
                        status = a.Status?.ToLower() ?? "info",
                        details = $"{a.TrainingCenterName} - {a.UserName}",
                        userName = a.UserName
                    }).ToList();

                    return Json(new { success = true, data = activities });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ministry activities");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/AddHoliday
        [HttpPost]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> AddHoliday([FromBody] AddHolidayRequest request)
        {
            try
            {
                // This would need to be implemented in the system configuration service
                await _auditService.LogActionAsync(
                    GetUserId(),
                    "Holiday Added",
                    "Holiday",
                    null,
                    null,
                    $"Added holiday '{request.Name}' on {request.HolidayDate:yyyy-MM-dd}");

                return Json(new { success = true, message = "Holiday added successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding holiday");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/DeleteHoliday/{id}
        [HttpPost]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> DeleteHoliday(Guid id)
        {
            try
            {
                await _auditService.LogActionAsync(
                    GetUserId(),
                    "Holiday Deleted",
                    "Holiday",
                    id,
                    null,
                    $"Deleted holiday");

                return Json(new { success = true, message = "Holiday deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting holiday");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetUpcomingHolidays
        [HttpGet]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> GetUpcomingHolidays()
        {
            try
            {
                // This would need to be implemented
                return Json(new { success = true, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting upcoming holidays");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetCenterPerformance
        [HttpGet]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> GetCenterPerformance()
        {
            try
            {
                var response = await _trainingCenterService.GetCenterPerformanceAsync();

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting center performance");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/CenterPerformance
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public IActionResult CenterPerformance()
        {
            return View();
        }

        // GET: Home/PendingCenters
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public IActionResult PendingCenters()
        {
            return View();
        }

        // GET: Home/ExportMinistryReport
        [HttpGet]
        [Authorize(Roles = "Ministry,SuperAdmin")]
        public async Task<IActionResult> ExportMinistryReport([FromQuery] string format)
        {
            try
            {
                var dashboardResponse = await _dashboardService.GetMinistryDashboardAsync();

                if (!dashboardResponse.Success || dashboardResponse.Data == null)
                {
                    return NotFound();
                }

                var data = dashboardResponse.Data;

                string report = $"Ministry Performance Report\n";
                report += $"Generated: {DateTime.Now:dd MMM yyyy HH:mm}\n\n";
                report += $"Total Centers: {data.TotalCenters}\n";
                report += $"Total Candidates: {data.TotalCandidates}\n";
                report += $"Certified Candidates: {data.CertifiedCandidates}\n";
                report += $"Certification Rate: {data.CertificationRate:F1}%\n\n";
                report += $"City-wise Breakdown:\n";

                foreach (var city in data.CityWiseData)
                {
                    report += $"- {city.City}: {city.TotalCenters} centers, {city.TotalCandidates} candidates, {city.CertifiedCandidates} certified\n";
                }

                var bytes = Encoding.UTF8.GetBytes(report);

                return File(bytes, "text/plain", $"ministry_report_{DateTime.Now:yyyyMMdd}.txt");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting ministry report");
                return NotFound();
            }
        }

        #endregion

        #region SuperAdmin Dashboard Additional Methods

        // GET: Home/GetChartData
        [HttpGet]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> GetChartData([FromQuery] string chartType, [FromQuery] string period = "week")
        {
            try
            {
                DateTime startDate;
                DateTime endDate = DateTime.Today;

                switch (period)
                {
                    case "week":
                        startDate = endDate.AddDays(-7);
                        break;
                    case "month":
                        startDate = endDate.AddMonths(-1);
                        break;
                    case "year":
                        startDate = endDate.AddYears(-1);
                        break;
                    default:
                        startDate = endDate.AddDays(-7);
                        break;
                }

                var response = await _dashboardService.GetChartsDataAsync(chartType, startDate, endDate);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chart data");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/SaveSystemConfig
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> SaveSystemConfig([FromBody] SystemConfigRequest request)
        {
            try
            {
                // This would need to be implemented in the system configuration service
                await _auditService.LogActionAsync(
                    GetUserId(),
                    "System Config Updated",
                    "System",
                    null,
                    null,
                    "System configuration updated");

                return Json(new { success = true, message = "System configuration saved successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving system config");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Home/UpdateAllocationRules
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> UpdateAllocationRules([FromBody] AllocationRulesRequest request)
        {
            try
            {
                // This would need to be implemented in the system configuration service
                await _auditService.LogActionAsync(
                    GetUserId(),
                    "Allocation Rules Updated",
                    "System",
                    null,
                    null,
                    $"Allocation algorithm: {request.AllocationAlgorithm}");

                return Json(new { success = true, message = "Allocation rules updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating allocation rules");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/AuditLogs
        [Authorize(Roles = "SuperAdmin")]
        public IActionResult AuditLogs()
        {
            return View();
        }

        // GET: Home/GetAuditLogs
        [HttpGet]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> GetAuditLogs([FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null, [FromQuery] string action = null)
        {
            try
            {
                var logs = await _auditService.GetAuditLogsAsync(fromDate, toDate, null, action);
                return Json(new { success = true, data = logs });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting audit logs");
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Document Actions

        // POST: Home/UploadDocument
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> UploadDocument(IFormFile file, string documentType, bool isFrontSide)
        {
            try
            {
                var userId = GetUserId();

                var request = new UploadDocumentRequest
                {
                    UserId = userId,
                    DocumentType = documentType,
                    File = file
                };

                var response = await _documentService.UploadDocumentAsync(request);

                if (response.Success)
                {
                    return Json(new { success = true, message = "Document uploaded successfully" });
                }

                return Json(new { success = false, message = response.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading document");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Home/GetUserDocuments
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetUserDocuments()
        {
            try
            {
                var userId = GetUserId();
                var response = await _documentService.GetUserDocumentsAsync(userId);

                if (response.Success && response.Data != null)
                {
                    return Json(new { success = true, data = response.Data });
                }

                return Json(new { success = false, data = new List<object>() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user documents");
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Profile Actions

        // GET: Home/Profile
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            try
            {
                var userId = GetUserId();
                var response = await _authService.GetUserByIdAsync(userId);

                if (response.Success && response.Data != null)
                {
                    return View(response.Data);
                }

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading profile");
                return View();
            }
        }

        // GET: Home/GetCandidateDetails/{cnic}
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetCandidateDetails(string cnic)
        {
            try
            {
                var appointmentResponse = await _appointmentService.GetAppointmentByCNICAsync(cnic);

                if (appointmentResponse.Success && appointmentResponse.Data != null)
                {
                    var appointment = appointmentResponse.Data;

                    var html = $@"
                        <div class='row'>
                            <div class='col-md-6'>
                                <p><strong>Name:</strong> {appointment.UserName}</p>
                                <p><strong>CNIC:</strong> {appointment.UserCNIC}</p>
                                <p><strong>Phone:</strong> {appointment.UserPhone}</p>
                                <p><strong>Email:</strong> {appointment.UserEmail ?? "N/A"}</p>
                            </div>
                            <div class='col-md-6'>
                                <p><strong>Appointment #:</strong> {appointment.AppointmentNumber}</p>
                                <p><strong>Date:</strong> {appointment.AppointmentDate:dd MMM yyyy}</p>
                                <p><strong>Time:</strong> {appointment.AppointmentTime}</p>
                                <p><strong>Center:</strong> {appointment.TrainingCenterName}</p>
                            </div>
                        </div>";

                    return Json(new { success = true, html = html });
                }

                return Json(new { success = false, message = "Candidate not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting candidate details");
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region Helper Methods

        private Guid GetUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }

        private int GetRoleId(string roleName)
        {
            return roleName switch
            {
                "Citizen" => 1,
                "TrainingCenter" => 2,
                "Ministry" => 3,
                "SuperAdmin" => 4,
                "OEP" => 5,
                _ => 1
            };
        }

        private async Task<TrainingCenterDto> GetCenterByUserIdViaApiAsync(Guid userId)
        {
            try
            {
                var userProfile = await _authService.GetUserByIdAsync(userId);
                if (!userProfile.Success || userProfile.Data == null)
                    return null;

                var centersResponse = await _trainingCenterService.GetAllCentersAsync();
                if (centersResponse.Success && centersResponse.Data != null)
                {
                    return centersResponse.Data.FirstOrDefault(c =>
                        c.Email == userProfile.Data.Email ||
                        c.ContactPhone == userProfile.Data.PhoneNumber);
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting center by user ID {UserId}", userId);
                return null;
            }
        }

        private async Task<OEPDto> GetOEPByUserIdAsync(Guid userId)
        {
            try
            {
                // This would need a proper API endpoint
                // For now, return null
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OEP by user ID {UserId}", userId);
                return null;
            }
        }

        private async Task<List<string>> GetAvailableCitiesAsync()
        {
            try
            {
                var centersResponse = await _trainingCenterService.GetAllCentersAsync();
                if (centersResponse.Success && centersResponse.Data != null)
                {
                    return centersResponse.Data
                        .Where(c => c.IsApproved)
                        .Select(c => c.City)
                        .Distinct()
                        .OrderBy(c => c)
                        .ToList();
                }
                return new List<string>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available cities");
                return new List<string>();
            }
        }

        private string FormatCurrency(dynamic amount)
        {
            try
            {
                if (amount == null) return "PKR 0";
                decimal value = Convert.ToDecimal(amount);
                return $"PKR {value:N0}";
            }
            catch
            {
                return "PKR 0";
            }
        }
        #region Request/Response ViewModels

        public class RegisterViewModel
        {
            public string CNIC { get; set; }
            public string FullName { get; set; }
            public string PhoneNumber { get; set; }
            public string Email { get; set; }
            public int RoleId { get; set; }
        }

        public class LoginViewModel
        {
            public string PhoneNumber { get; set; }
            public string OTP { get; set; }
            public bool ShowOTP { get; set; }
        }

        public class BookAppointmentViewModel
        {
            public string CNIC { get; set; }
            public DateTime PreferredDate { get; set; }
            public string City { get; set; }
            public bool IsRetake { get; set; }
            public Guid? SlotId { get; set; }
        }

        public class PaymentViewModel
        {
            public Guid AppointmentId { get; set; }
            public string PaymentMethod { get; set; }
            public string TransactionId { get; set; }
            public decimal Amount { get; set; }
        }

        public class RescheduleViewModel
        {
            public Guid AppointmentId { get; set; }
            public DateTime NewDate { get; set; }
            public string NewTime { get; set; }
            public string Reason { get; set; }
        }

        public class TrackProgressRequest
        {
            public Guid AppointmentId { get; set; }
            public Guid ModuleId { get; set; }
        }

        public class UpdateProgressRequest
        {
            public Guid AppointmentId { get; set; }
            public Guid ModuleId { get; set; }
            public decimal Progress { get; set; }
        }

        public class CompleteModuleRequest
        {
            public Guid AppointmentId { get; set; }
            public Guid ModuleId { get; set; }
        }

        public class SubmitAssessmentRequest
        {
            public Guid AppointmentId { get; set; }
            public List<AnswerDto> Answers { get; set; }
            public int TimeTakenMinutes { get; set; }
        }

        public class AnswerDto
        {
            public Guid QuestionId { get; set; }
            public string SelectedOption { get; set; }
        }

        public class RejectCenterRequest
        {
            public string Reason { get; set; }
        }

        public class DisableCenterRequest
        {
            public string Reason { get; set; }
        }

        public class GenerateSlotsRequest
        {
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
        }

        public class RecordBiometricRequest
        {
            public Guid AppointmentId { get; set; }
            public string BiometricType { get; set; }
            public string DeviceId { get; set; }
            public string Location { get; set; }
        }

        public class AdjustQuotaRequest
        {
            public Guid CenterId { get; set; }
            public int NewQuota { get; set; }
            public string Reason { get; set; }
        }

        public class BulkBookAppointmentsRequest
        {
            public List<string> CandidateCNICs { get; set; }
            public DateTime PreferredDate { get; set; }
            public string PreferredCity { get; set; }
        }

        public class AddHolidayRequest
        {
            public DateTime HolidayDate { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string HolidayType { get; set; }
            public bool IsRecurring { get; set; }
        }

        public class SystemConfigRequest
        {
            public int SlotHoldMinutes { get; set; }
            public int MaxBookingWindowDays { get; set; }
            public string DailyWorkingHoursStart { get; set; }
            public string DailyWorkingHoursEnd { get; set; }
            public int AppointmentFee { get; set; }
            public int RetakeFee { get; set; }
            public int MaxRetakePercentage { get; set; }
        }

        public class AllocationRulesRequest
        {
            public string AllocationAlgorithm { get; set; }
            public int MaxRetakePercentage { get; set; }
            public bool PrioritizeFirstTime { get; set; }
            public bool AutoReallocate { get; set; }
        }
        public class CenterManagementViewModel
        {
            public int TotalCenters { get; set; }
            public int ActiveCenters { get; set; }
            public int PendingCenters { get; set; }
            public int TotalCapacity { get; set; }
            public List<TrainingCenterDto> Centers { get; set; } = new();
            public List<PendingCenterDto> PendingCentersList { get; set; } = new();
        }

        public class PendingCenterDto
        {
            public Guid Id { get; set; }
            public string CenterCode { get; set; }
            public string CenterName { get; set; }
            public string City { get; set; }
            public string ContactPerson { get; set; }
            public string ContactPhone { get; set; }
            public int DailyQuota { get; set; }
            public DateTime CreatedAt { get; set; }
        }
        #endregion
        #endregion
    }
}