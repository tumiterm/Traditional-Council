// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    23/06/2025 11:15 AM
// Purpose:         Defines the LevyController 

#region Usings
using AutoMapper.Execution;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Finance;
using ForekBase.Application.Service.Finance.Payfast;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Web.ReportConfigs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Finance
{
    /// <summary>
    /// Controller for managing the finance-related operations.
    /// </summary>
    public class LevyController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<LevyController> _logger;

        /// <summary>
        /// Service for performing levy-related business logic.
        /// </summary>
        private readonly ILevyService _levyService;

        /// <summary>
        /// Service for performing community-member levy-related business logic.
        /// </summary>
        private readonly ICommunityMemberLevyService _communityMemberLevyService;

        /// <summary>
        /// Service for performing community-member related business logic.
        /// </summary>
        private readonly ICommunityMembersService _communityMemberService;

        /// <summary>
        /// Service for performing payment related business logic.
        /// </summary>
        private readonly IPaymentService _paymentService;

        /// <summary>
        /// Service for performing IronPdf related business logic.
        /// </summary>
        private readonly IPdfService _pdfService;

        /// <summary>
        /// Service for performing village related business logic.
        /// </summary>
        private readonly IVillageService _villageService;

        /// <summary>
        /// Service for performing payfast related business logic.
        /// </summary>
        private readonly IPayfastService _payfastService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the LevyController class.
        /// </summary>
        /// <param name="levyService">The service for managing levy data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        public LevyController(ILevyService levyService, ILogger<LevyController> logger, ICommunityMemberLevyService communityMemberLevyService, ICommunityMembersService communityMemberService, IPaymentService paymentService, IPdfService pdfService, IVillageService villageService, IPayfastService payfastService)
        {
            _levyService = levyService ?? throw new ArgumentNullException(nameof(levyService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _communityMemberLevyService = communityMemberLevyService ?? throw new ArgumentException(nameof(communityMemberLevyService));    
            _communityMemberService = communityMemberService ?? throw new ArgumentException(nameof(communityMemberService));
            _paymentService = paymentService ?? throw new ArgumentException(nameof(paymentService));
            _pdfService = pdfService ?? throw new ArgumentException(nameof(pdfService));
            _villageService = villageService ?? throw new ArgumentException(nameof(villageService));
            _payfastService = payfastService ?? throw new ArgumentException(nameof(payfastService));
        }

        /// <summary>
        /// Handles the HTTP GET request to display the view for adding a levy.
        /// Retrieves all existing levies asynchronously and populates the view model.
        /// </summary>
        /// <returns>
        /// A <see cref="Task{TResult}"/> representing the asynchronous operation, 
        /// containing an <see cref="IActionResult"/> that renders the view with the populated <see cref="AddListLevyViewModel"/>.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> AddLevy()
        {
            var list = await _levyService.GetAllLeviessAsync();

            AddListLevyViewModel addList = new();

            addList.Levies = list.ToList();

            return View(addList);
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new LevyControllere provider.
        /// </summary>
        /// <param name="addListLevyViewModel">The view model containing the levy details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLevy(AddListLevyViewModel addListLevyViewModel)
        {
            try
            {
                var response = await _levyService.AddLevyAsync(addListLevyViewModel.Levy);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add levy: {ErrorMessage}", response.Message);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(AddLevy));
                }

                TempData["success"] = "Levy Successfully Added.";
                return RedirectToAction(nameof(AddLevy));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a levy.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(AddLevy));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all the leview.
        /// </summary>
        /// <returns>A view displaying a list of all levies.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAllLeview()
        {
            try
            {
                var levies = await _levyService.GetAllLeviessAsync();
                return View(levies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all levies.");
                TempData["error"] = "An unexpected error occurred while retrieving the levies.";
                return View(Enumerable.Empty<LevyViewModel>());
            }
        }

        /// <summary>
        /// Displays the form to add a new Community-Member Levy, 
        /// along with existing community members and levies for selection.
        /// </summary>
        /// <returns>A view containing the form to add a community-member levy.</returns>
        [HttpGet]
        public async Task<IActionResult> AddCommunityMemberLevy()
        {
            var cml = await _communityMemberLevyService.GetAllCommunityMemberLevysAsync();
            var levies = await _levyService.GetAllLeviessAsync();

            var members = await _communityMemberService.GetAllCommunityMembersAsync();

            AddListMemberLevy addListMemberLevy = new();

            addListMemberLevy.CommunityMembersLevies = cml.ToList();

            ViewBag.CommunityMemberId = CreateSelectList(members, m => m.Id.ToString(), m => $"{m.Title} - {m.FullName} {m.LastName}");
            ViewBag.LevyId = CreateSelectList(levies, l => l.Id.ToString(), l => $"{l.Name.GetDisplayName()} - (R {l.Amount})");

            return View(addListMemberLevy);
        }

        /// <summary>
        /// Handles the form submission to add a new Community-Member Levy.
        /// Validates and attempts to save the provided levy data.
        /// </summary>
        /// <param name="addListMemberLevy">The model containing community-member levy information to add.</param>
        /// <returns>A redirect to the same form with success or error feedback.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCommunityMemberLevy(AddListMemberLevy addListMemberLevy)
        {
            try
            {
                var response = await _communityMemberLevyService.AddCommunityMemberLevyAsync(addListMemberLevy.CommunityMemberLevy);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add community-member levy: {ErrorMessage}", response.Message);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(AddCommunityMemberLevy));
                }

                TempData["success"] = "Community-Member Levy Successfully Added.";
                return RedirectToAction(nameof(AddCommunityMemberLevy));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a community-member levy.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(AddCommunityMemberLevy));
            }
        }

        /// <summary>
        /// Displays the payment action form for unpaid community-member levies,
        /// allowing selection of members and associated levies for processing payments.
        /// </summary>
        /// <returns>A view to initiate levy payment actions.</returns>
        [HttpGet]
        public async Task<IActionResult> ActionPayment()
        {
            var cml = await _communityMemberLevyService.GetAllCommunityMemberLevysAsync();
            var filterCommLevies = cml.Where(c => !c.IsPaid).OrderByDescending(c => c.DueDate);

            var uniqueMembers = filterCommLevies
                                .DistinctBy(c => c.CommunityMemberId)
                                .ToList();

            ViewBag.CommunityMemberId = CreateSelectList(uniqueMembers, m => m.CommunityMemberId.ToString(), m => $"{m.CommunityMember.Title} {m.CommunityMember.FullName} - {m.CommunityMember.LastName}");
            ViewBag.CommunityMemberLevyId = CreateSelectList(filterCommLevies, l => l.Id.ToString(), l => $"{l.Levy.Name}");

            return View();
        }

        /// <summary>
        /// Handles the HTTP POST request to make a new payment.
        /// </summary>
        /// <param name="paymentViewModel">The view model containing the payment details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActionPayment(PaymentViewModel paymentViewModel)
        {
            const string HomeAction = "Default";
            const string HomeController = "Home";

            try
            {
                var response = await _paymentService.AddPaymentAsync(paymentViewModel);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add payment for reference {ReferenceNumber}: {ErrorMessage}",paymentViewModel.ReferenceNumber, response.ErrorDescription);
                    TempData["error"] = response.ErrorDescription ?? "Payment failed. Please try again.";
                    return RedirectToAction(HomeAction, HomeController);
                }

                switch (paymentViewModel.PaymentMethod)
                {
                    case ePaymentType.EFT:
                    case ePaymentType.Card:
                    case ePaymentType.Mobile:

                        var paymentReference = $"{paymentViewModel.ReferenceNumber}.{DateTime.Now.ToShortDateString()}";
                        var payfastModel = _payfastService.GeneratePaymentData(paymentReference, paymentViewModel.Amount);
                        ViewBag.PayFastUrl = _payfastService.GetPayFastUrl();

                        return View("EftOnlinePayment", payfastModel);

                    default:
                        if (response.IsSuccess)
                        {
                            TempData["success"] = "Payment Successfully Made.";
                            return RedirectToAction(nameof(DownloadProofOfPayment), new { id = paymentViewModel.Id });
                        }

                        _logger.LogError("Payment not successful for reference {ReferenceNumber}",
                            paymentViewModel.ReferenceNumber);
                        TempData["error"] = "Payment was not successful. Please try again.";
                        return RedirectToAction(HomeAction, HomeController);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing payment for reference {ReferenceNumber}",paymentViewModel.ReferenceNumber);
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(HomeAction, HomeController);
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve a list of unpaid levies for a specific community member identified by their ID.
        /// </summary>
        /// <param name="communityMemberId">The unique identifier (GUID) of the community member whose unpaid levies are to be retrieved.</param>
        /// <returns>
        /// A <see cref="Task{TResult}"/> representing the asynchronous operation, 
        /// containing an <see cref="IActionResult"/> that returns a JSON response with a list of unpaid levies, 
        /// including their IDs, display names, and amounts.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when the provided <paramref name="communityMemberId"/> is an empty GUID.</exception>
        [HttpGet]
        public async Task<IActionResult> GetUnpaidLeviesByMemberId(Guid communityMemberId)
        {
            var cml = await _communityMemberLevyService.GetAllCommunityMemberLevysAsync();
            var filtered = cml
                .Where(c => c.CommunityMemberId == communityMemberId && !c.IsPaid)
                .Select(c => new {
                    id = c.Id,
                    name = c.Levy.Name.GetDisplayName(),
                    amount = c.Levy.Amount
                })
                .ToList();

            return Json(filtered);
        }

        /// <summary>
        /// Handles the HTTP GET request to display the view for submitting proof of payment.
        /// </summary>
        /// <returns>
        /// A <see cref="Task{TResult}"/> representing the asynchronous operation, 
        /// containing an <see cref="IActionResult"/> that renders the view with a new instance of <see cref="MemberLevyPaymentViewModel"/>.
        /// </returns>
        public async Task<IActionResult> ProofOfPayment()
        {
            return View(new MemberLevyPaymentViewModel());
        }

        /// <summary>
        /// Handles the HTTP GET request to display the view for searching payments.
        /// Retrieves all community members asynchronously and populates a dropdown list in the view.
        /// </summary>
        /// <returns>
        /// A <see cref="Task{TResult}"/> representing the asynchronous operation, 
        /// containing an <see cref="IActionResult"/> that renders the view with a populated <see cref="ViewBag.CommunityMemberId"/> dropdown list.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> SearchPayments()
        {
            var communityMembers = await _communityMemberService.GetAllCommunityMembersAsync();
            ViewBag.CommunityMemberId = CreateSelectList(communityMembers, m => m.Id.ToString(), m => $"{m.Title} - {m.FullName} {m.LastName} <<{m.IDNumber}>>");

            return View();
        }

        /// <summary>
        /// Retrieves and displays payment information associated with a specific Community Member ID.
        /// </summary>
        /// <param name="communityMemberId">The unique identifier of the community member.</param>
        /// <returns>
        /// Returns a ViewResult containing the payment data if found; otherwise, returns a NotFound or BadRequest result.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> SearchPaymentByCommunityMemberId(Guid communityMemberId)
        {
            if (communityMemberId == Guid.Empty)
            {
                _logger.LogWarning("Search attempted with an empty CommunityMemberId.");
                return BadRequest("Invalid community member ID.");
            }

            try
            {
                var payments = await _paymentService.GetCommunityMemberPaymentsByIdAsync(communityMemberId);

                if (payments == null || !payments.Any())
                {
                    _logger.LogInformation("No payments found for CommunityMemberId: {CommunityMemberId}", communityMemberId);
                    return NotFound("No payment records found for the specified community member.");
                }

                return View(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving payments for CommunityMemberId: {CommunityMemberId}", communityMemberId);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to download a proof of payment PDF for a specific payment identified by its ID.
        /// </summary>
        /// <param name="id">The unique identifier (GUID) of the payment to retrieve.</param>
        /// <returns>
        /// A <see cref="Task{TResult}"/> representing the asynchronous operation, 
        /// containing an <see cref="IActionResult"/> that returns a PDF file with the proof of payment details.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when the provided <paramref name="id"/> is an empty GUID.</exception>
        /// <exception cref="NullReferenceException">Thrown when the payment, community member levy, or village data is not found.</exception>
        public async Task<IActionResult> DownloadProofOfPayment(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            var payment = await _paymentService.GetPaymentByIdAsync(id);
            Guard.AgainstNull(payment, nameof(payment));

            var memberLevy = await _communityMemberLevyService.GetCommunityMemberLevyByIdAsync(payment.CommunityMemberLevyId.Value);
            Guard.AgainstNull(memberLevy, nameof(memberLevy));
            
            var village = await _villageService.GetVillageAsync(memberLevy.CommunityMember.VillageId);
            Guard.AgainstNull(village, nameof(village));

            MemberLevyPaymentViewModel model = new()
            {
                Payment = payment,
                CML = memberLevy,
                VillageName = village.Name,
                TraditionalCouncilName = village.TraditionalCouncil.Name,
                TraditionalCouncilEmail = "info@admin.co.za",
                TraditionalCouncilPhoneNumber = "013 790 0000"
            };

            var pdf = await _pdfService.RenderViewToPdfAsync(nameof(ProofOfPayment), model);
            return File(pdf, "application/pdf", $"PaymentProof{DateTime.Now.ToShortTimeString()}.pdf");
        }

        #region Private

        /// <summary>
        /// Creates a <see cref="SelectList"/> from a generic collection using specified value and text selectors.
        /// </summary>
        /// <typeparam name="T">The type of items in the collection.</typeparam>
        /// <param name="items">The collection of items to convert into a select list.</param>
        /// <param name="valueSelector">A function that selects the value for each item.</param>
        /// <param name="textSelector">A function that selects the display text for each item.</param>
        /// <returns>
        /// A <see cref="SelectList"/> populated with <see cref="SelectListItem"/> objects,
        /// using the provided selectors for the value and display text.
        /// </returns>
        private static SelectList CreateSelectList<T>(IEnumerable<T> items, Func<T, string> valueSelector, Func<T, string> textSelector)
        {
            var selectListItems = items.Select(item => new SelectListItem
            {
                Value = valueSelector(item),
                Text = textSelector(item)
            });

            return new SelectList(selectListItems, "Value", "Text");
        }

        #endregion
    }
}
