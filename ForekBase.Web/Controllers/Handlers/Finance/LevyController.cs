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
using ForekBase.Domain.Entities.Finance.Payfast;
using ForekBase.Application.Common.Security;
using Microsoft.AspNetCore.Antiforgery;
using System.Globalization;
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
        public async Task<IActionResult> ActionPayment(PaymentViewModel paymentViewModel, CancellationToken cancellationToken)
        {
            try
            {
                // The payment is recorded first, but a gateway payment is recorded as
                // Pending and settles nothing. Previously the payment was written and the
                // levy marked paid here, *before* the payer was redirected to PayFast, so
                // abandoning the checkout left a levy recorded as settled with no money
                // received.
                var result = await _paymentService.AddPaymentAsync(paymentViewModel, cancellationToken);

                if (result.IsError)
                {
                    _logger.LogWarning(
                        "Rejected payment for reference {ReferenceNumber}: {ErrorMessage}",
                        paymentViewModel?.ReferenceNumber, result.Response.ErrorDescription);
                    TempData["error"] = result.Response.ErrorDescription ?? "Payment failed. Please try again.";
                    return RedirectToAction(nameof(ActionPayment));
                }

                if (!result.RequiresGatewayRedirect)
                {
                    // Cash: money is in hand, so the levy is already settled.
                    TempData["success"] = $"Payment {result.TransactionNumber} recorded.";
                    return RedirectToAction(nameof(DownloadProofOfPayment), new { id = result.PaymentId });
                }

                return await RedirectToPayfastAsync(result, paymentViewModel, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing a payment.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(ActionPayment));
            }
        }

        /// <summary>
        /// Receives the PayFast instant transaction notification and settles the payment.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while verifying.</param>
        /// <returns>Always 200, which is what the gateway expects.</returns>
        /// <remarks>
        /// <para>
        /// This endpoint did not exist. The configured notify URL pointed at the
        /// AddCommunityMemberLevy page, so nothing ever verified that money had arrived —
        /// a payer could reach the success page without paying.
        /// </para>
        /// <para>
        /// It is anonymous and antiforgery-exempt because PayFast calls it server to
        /// server with no session and no token. That is safe only because the
        /// notification is authenticated twice: its signature is recomputed against the
        /// merchant passphrase, and it is posted back to PayFast for confirmation. The
        /// amount must also match what was recorded.
        /// </para>
        /// </remarks>
        [HttpPost]
        [AllowAnonymousDb]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> PaymentNotify(CancellationToken cancellationToken)
        {
            // Always answer 200: a non-success tells PayFast to keep retrying.
            try
            {
                var notification = Request.Form.ToDictionary(f => f.Key, f => f.Value.ToString());

                if (!_payfastService.IsValidNotificationSignature(notification))
                {
                    _logger.LogWarning("Discarded a PayFast notification with an invalid signature.");
                    return Ok();
                }

                if (!await _payfastService.ValidateNotificationWithPayfastAsync(notification, cancellationToken))
                {
                    _logger.LogWarning("PayFast did not confirm a notification it supposedly sent. Discarded.");
                    return Ok();
                }

                if (!notification.TryGetValue("m_payment_id", out var rawPaymentId) ||
                    !Guid.TryParse(rawPaymentId, out var paymentId))
                {
                    _logger.LogWarning("PayFast notification carried no usable m_payment_id.");
                    return Ok();
                }

                notification.TryGetValue("payment_status", out var status);
                notification.TryGetValue("pf_payment_id", out var gatewayReference);
                notification.TryGetValue("amount_gross", out var rawAmount);

                if (!string.Equals(status, "COMPLETE", StringComparison.OrdinalIgnoreCase))
                {
                    await _paymentService.CloseUnsuccessfulPaymentAsync(
                        paymentId, ePaymentStatus.Failed, $"PayFast reported {status ?? "no status"}.", cancellationToken);
                    return Ok();
                }

                if (!decimal.TryParse(rawAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
                {
                    _logger.LogError(
                        "PayFast notification for payment {PaymentId} carried an unreadable amount: {Amount}",
                        paymentId, rawAmount);
                    return Ok();
                }

                await _paymentService.ConfirmPaymentAsync(paymentId, amount, gatewayReference, cancellationToken);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process a PayFast notification.");
                return Ok();
            }
        }

        /// <summary>
        /// Landing page after the payer returns from PayFast.
        /// </summary>
        /// <param name="id">The payment identifier passed through the return URL.</param>
        /// <remarks>
        /// Deliberately does not settle anything. The return URL is driven by the payer\u0027s
        /// browser and can be opened without paying; only the verified notification
        /// settles a payment.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> PaymentReturn(Guid id)
        {
            var payment = await _paymentService.GetPaymentByIdAsync(id);

            if (payment == null)
            {
                TempData["error"] = "That payment could not be found.";
                return RedirectToAction(nameof(ActionPayment));
            }

            TempData["success"] = payment.Status == ePaymentStatus.Completed
                ? $"Payment {payment.TransactionNumber} confirmed."
                : $"Payment {payment.TransactionNumber} received and awaiting confirmation from PayFast.";

            return RedirectToAction(nameof(SearchPaymentByCommunityMemberId), new { communityMemberId = payment.CommunityMemberId });
        }

        /// <summary>
        /// Landing page when the payer cancels at PayFast.
        /// </summary>
        /// <param name="id">The payment identifier passed through the cancel URL.</param>
        [HttpGet]
        public async Task<IActionResult> PaymentCancelled(Guid id, CancellationToken cancellationToken)
        {
            if (id != Guid.Empty)
            {
                await _paymentService.CloseUnsuccessfulPaymentAsync(
                    id, ePaymentStatus.Cancelled, "The payer cancelled at PayFast.", cancellationToken);
            }

            TempData["error"] = "The payment was cancelled. Nothing has been charged.";
            return RedirectToAction(nameof(ActionPayment));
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
            // Filtered in the database. This used to read every levy assignment in the
            // system on each keystroke-driven lookup and filter them in memory.
            var unpaid = await _communityMemberLevyService.GetUnpaidLeviesByMemberAsync(communityMemberId);

            var filtered = unpaid
                .Where(c => c.Levy != null)
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Levy.Name.GetDisplayName(),
                    amount = c.Levy.Amount,
                    dueDate = c.DueDate,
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

            if (payment == null)
            {
                TempData["error"] = "That payment could not be found.";
                return RedirectToAction(nameof(SearchPayments));
            }

            // CommunityMemberLevyId is nullable by design, for payments not tied to a
            // levy. It was dereferenced with .Value, so such a payment threw here.
            if (!payment.CommunityMemberLevyId.HasValue)
            {
                TempData["error"] = "That payment is not linked to a levy, so no receipt can be produced.";
                return RedirectToAction(nameof(SearchPayments));
            }

            var memberLevy = await _communityMemberLevyService.GetCommunityMemberLevyByIdAsync(payment.CommunityMemberLevyId.Value);

            if (memberLevy?.CommunityMember == null)
            {
                TempData["error"] = "The levy behind that payment could not be loaded.";
                return RedirectToAction(nameof(SearchPayments));
            }

            var village = await _villageService.GetVillageAsync(memberLevy.CommunityMember.VillageId);

            MemberLevyPaymentViewModel model = new()
            {
                Payment = payment,
                CML = memberLevy,
                VillageName = village?.Name,
                // Taken from the council record rather than the hardcoded placeholders
                // ("info@admin.co.za", "013 790 0000") that were printed on every receipt.
                TraditionalCouncilName = village?.TraditionalCouncil?.Name,
                TraditionalCouncilEmail = village?.TraditionalCouncil?.Contact?.Email,
                TraditionalCouncilPhoneNumber = village?.TraditionalCouncil?.Contact?.PhoneNumber,
            };

            var pdf = await _pdfService.RenderViewToPdfAsync(nameof(ProofOfPayment), model);

            // Named after the transaction, not the local short time, which contains a
            // colon (invalid in a filename), varies by culture, and collided for any two
            // receipts produced in the same minute.
            var fileName = $"PaymentProof-{payment.TransactionNumber ?? payment.Id.ToString("N")}.pdf";

            return File(pdf, "application/pdf", fileName);
        }

        #region Private

        /// <summary>
        /// Builds a signed PayFast request for a recorded payment and renders the checkout.
        /// </summary>
        /// <param name="result">The recorded, still-pending payment.</param>
        /// <param name="paymentViewModel">The submitted payment details.</param>
        /// <param name="cancellationToken">A token to observe while loading the payer.</param>
        /// <remarks>
        /// The return, cancel and notify URLs are built from the live request, so they are
        /// correct in every environment. They were previously hardcoded in configuration to
        /// https://localhost:7006, which no deployed instance could ever reach.
        /// </remarks>
        private async Task<IActionResult> RedirectToPayfastAsync(
            PaymentResult result,
            PaymentViewModel paymentViewModel,
            CancellationToken cancellationToken)
        {
            var member = await _communityMemberService.GetCommunityMemberByIdAsync(paymentViewModel.CommunityMemberId);

            if (member == null)
            {
                // The payment is recorded but cannot be taken, so close it off rather
                // than leaving it pending for ever.
                await _paymentService.CloseUnsuccessfulPaymentAsync(
                    result.PaymentId, ePaymentStatus.Failed, "The payer could not be loaded.", cancellationToken);

                TempData["error"] = "The community member for this payment could not be loaded.";
                return RedirectToAction(nameof(ActionPayment));
            }

            var request = new PayfastPaymentRequest
            {
                PaymentId = result.PaymentId,
                ItemName = $"Levy payment {result.TransactionNumber}",
                Amount = paymentViewModel.Amount,
                // Supplied from the member record and signed, instead of being collected
                // on the checkout form after the signature had been computed.
                BuyerFirstName = member.FullName,
                BuyerLastName = member.LastName,
                BuyerEmail = member.Email,
                ReturnUrl = Url.Action(nameof(PaymentReturn), "Levy", new { id = result.PaymentId }, Request.Scheme),
                CancelUrl = Url.Action(nameof(PaymentCancelled), "Levy", new { id = result.PaymentId }, Request.Scheme),
                NotifyUrl = Url.Action(nameof(PaymentNotify), "Levy", null, Request.Scheme),
            };

            // The returned dictionary now includes the signature. It used to be computed
            // and thrown away, and the view read a ViewBag.Signature nothing ever set.
            var payfastFields = _payfastService.CreatePaymentRequest(request);

            ViewBag.PayFastUrl = _payfastService.GetPayFastUrl();

            return View("EftOnlinePayment", payfastFields);
        }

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
