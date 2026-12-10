// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/06/2025 12:24 PM
// Purpose:         Defines the InitiationSchoolController

#region Usings
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Initiation;
using ForekBase.Application.Service.Municipal;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Initiation
{
    /// <summary>
    /// Controller for the initiation schools register and the initiates placed at them.
    /// </summary>
    public class InitiationSchoolController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary>
        private readonly ILogger<InitiationSchoolController> _logger;

        /// <summary>
        /// Service for performing initiation school business logic.
        /// </summary>
        private readonly IInitiationSchoolService _initiationSchoolService;

        /// <summary>
        /// Service for performing village business logic.
        /// </summary>
        private readonly IVillageService _villageService;

        /// <summary>
        /// Service for performing municipality business logic.
        /// </summary>
        private readonly IMunicipalityService _municipalityService;

        /// <summary>
        /// Service for performing circumcision initiate business logic.
        /// </summary>
        private readonly ICircumcisionInitiateService _circumcisionInitiateService;

        /// <summary>
        /// Service for performing community member business logic.
        /// </summary>
        private readonly ICommunityMembersService _membersService;

        private readonly IWebHostEnvironment _hostEnvironment;

        /// <summary>The folder school permits are kept in, under the content root.</summary>
        private const string PermitFolder = "InitiationPermits";

        /// <summary>The folder medical examination certificates are kept in.</summary>
        /// <remarks>
        /// Separate from the permits, and for a stronger reason than tidiness: a permit is a
        /// public document about a business, and a medical certificate is a health record about
        /// a named young man.
        /// </remarks>
        private const string MedicalFolder = "MedicalExaminations";

        /// <summary>The largest file either screen accepts, in bytes.</summary>
        private const long MaxUploadBytes = 5 * 1024 * 1024;

        /// <summary>
        /// The file types an upload may be.
        /// </summary>
        /// <remarks>
        /// Neither upload had an allow-list. The extension came off the posted file name and
        /// the file was written into <c>wwwroot/Logos</c>, which the static files middleware
        /// serves to anybody who asks - so an uploaded <c>.html</c> was a page on the council's
        /// own origin, and an uploaded medical certificate was a health record on a URL that
        /// needs no sign-in at all.
        /// </remarks>
        private static readonly string[] PermittedExtensions =
            { ".pdf", ".jpg", ".jpeg", ".png", ".heic" };

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="InitiationSchoolController"/> class.
        /// </summary>
        /// <param name="initiationSchoolService">The initiation schools register.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="villageService">The village service.</param>
        /// <param name="municipalityService">The municipality service.</param>
        /// <param name="hostEnvironment">The host environment, for the upload folders.</param>
        /// <param name="circumcisionInitiateService">The initiates register.</param>
        /// <param name="membersService">The community members service.</param>
        public InitiationSchoolController(
            IInitiationSchoolService initiationSchoolService,
            ILogger<InitiationSchoolController> logger,
            IVillageService villageService,
            IMunicipalityService municipalityService,
            IWebHostEnvironment hostEnvironment,
            ICircumcisionInitiateService circumcisionInitiateService,
            ICommunityMembersService membersService)
        {
            _initiationSchoolService = initiationSchoolService ?? throw new ArgumentNullException(nameof(initiationSchoolService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _villageService = villageService ?? throw new ArgumentNullException(nameof(villageService));
            _municipalityService = municipalityService ?? throw new ArgumentNullException(nameof(municipalityService));
            _hostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
            _circumcisionInitiateService = circumcisionInitiateService ?? throw new ArgumentNullException(nameof(circumcisionInitiateService));
            _membersService = membersService ?? throw new ArgumentNullException(nameof(membersService));
        }

        /// <summary>
        /// Shows the forms for registering a school and an initiate.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            try
            {
                await PopulateSelectListsAsync(cancellationToken);

                return View();
            }
            catch (Exception ex)
            {
                // The guards here were Guard.AgainstNull on each list, which throw, and nothing
                // caught them - an empty register or a failing lookup was a 500 page.
                _logger.LogError(ex, "An error occurred while preparing the initiation school forms.");
                TempData["error"] = "An unexpected error occurred while preparing the form.";
                return View();
            }
        }

        /// <summary>
        /// Registers a new initiation school.
        /// </summary>
        /// <param name="model">The school to register.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// The upload failure path used to set <c>TempData["error"]</c> and then throw, and its
        /// own catch block overwrote the message with "An unexpected error occurred" - so a
        /// clerk who forgot the permit was told nothing about the permit.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddInitiationSchool(
            InitiationSchoolViewModel model,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogInformation("School registration refused: the form could not be read.");
                    TempData["error"] = "Some of what was entered could not be read. Check the form and try again.";
                    return RedirectToAction(nameof(Index));
                }

                var permit = await StoreUploadAsync(model.PermitFile, PermitFolder, "permit");

                if (permit.IsError)
                {
                    _logger.LogInformation("School registration refused: {Error}", permit.Message);
                    TempData["error"] = permit.Message;
                    return RedirectToAction(nameof(Index));
                }

                model.FilePath = permit.StoredName;

                var response = await _initiationSchoolService.AddInitiationSchoolAsync(model, cancellationToken);

                if (response.IsError)
                {
                    _logger.LogInformation("Failed to add initiation school: {ErrorMessage}", response.Message);
                    TempData["error"] = response.Message;
                    return RedirectToAction(nameof(Index));
                }

                TempData["success"] = "Initiation school successfully registered.";
                return RedirectToAction(nameof(GetInitiationSchools));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding an initiation school.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Corrects a registered school.
        /// </summary>
        /// <param name="model">The school, with its corrections.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInitiationSchool(
            InitiationSchoolViewModel model,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["error"] = "Some of what was entered could not be read. Check the form and try again.";
                    return RedirectToAction(nameof(GetInitiationSchools));
                }

                var response = await _initiationSchoolService.UpdateInitiationSchoolAsync(model, cancellationToken);

                TempData[response.IsError ? "error" : "success"] = response.IsError
                    ? response.Message
                    : "Initiation school successfully updated.";

                return RedirectToAction(nameof(GetInitiationSchools));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating an initiation school.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(GetInitiationSchools));
            }
        }

        /// <summary>
        /// Approves a school, turns it down, or suspends it.
        /// </summary>
        /// <param name="id">The school.</param>
        /// <param name="status">The decision.</param>
        /// <param name="adminRemarks">The reason, required when refusing or suspending.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// <paramref name="adminRemarks"/> is declared nullable deliberately, and the project
        /// has nullable reference types on. A non-nullable string parameter gets an implicit
        /// <c>[Required]</c> from MVC, which made <c>ModelState</c> invalid whenever no remarks
        /// were posted - so an approval, which needs none, was refused with "That is not an
        /// approval status." before the service's own rule was ever reached. Whether remarks
        /// are required depends on which decision this is, and that is the service's to decide.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetSchoolStatus(
            Guid id,
            eInitiationStatus status,
            string? adminRemarks,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogInformation("Approval refused: the posted status could not be read.");
                return BadRequest("That is not an approval status.");
            }

            var response = await _initiationSchoolService.SetSchoolStatusAsync(
                id,
                status,
                adminRemarks,
                cancellationToken);

            return response.IsError ? BadRequest(response.Message) : Ok();
        }

        /// <summary>
        /// Withdraws a school from the register.
        /// </summary>
        /// <param name="id">The school.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteInitiationSchool(Guid id, CancellationToken cancellationToken)
        {
            var response = await _initiationSchoolService.DeleteInitiationSchoolAsync(
                new InitiationSchoolViewModel { Id = id },
                cancellationToken);

            TempData[response.IsError ? "error" : "success"] = response.IsError
                ? response.Message
                : "Initiation school withdrawn.";

            return RedirectToAction(nameof(GetInitiationSchools));
        }

        /// <summary>
        /// Registers a resident as an initiate.
        /// </summary>
        /// <param name="model">The initiate to register.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCircumcisionInitiate(
            CircumcisionInitiateViewModel model,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogInformation("Initiate registration refused: the form could not be read.");
                    TempData["error"] = "Some of what was entered could not be read. Check the form and try again.";
                    return RedirectToAction(nameof(Index));
                }

                var certificate = await StoreUploadAsync(
                    model.MedicalExaminationFile,
                    MedicalFolder,
                    "medical examination certificate");

                if (certificate.IsError)
                {
                    _logger.LogInformation("Initiate registration refused: {Error}", certificate.Message);
                    TempData["error"] = certificate.Message;
                    return RedirectToAction(nameof(Index));
                }

                model.MedicalExaminationFilePath = certificate.StoredName;

                var response = await _circumcisionInitiateService.AddCircumcisionInitiateAsync(
                    model,
                    cancellationToken);

                if (response.IsError)
                {
                    _logger.LogInformation("Failed to register initiate: {ErrorMessage}", response.Message);
                    TempData["error"] = response.Message;
                    return RedirectToAction(nameof(Index));
                }

                TempData["success"] = "Initiate registered successfully.";
                return RedirectToAction(nameof(GetAllInitiates));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding an initiate.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Corrects an initiate's registration.
        /// </summary>
        /// <param name="model">The initiate, with his corrections.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// The error path returned <c>View(model)</c> for a view that does not exist, and the
        /// catch below it returned <c>View(nameof(Index))</c> - the Index view with none of its
        /// pickers filled, which throws in the view itself. Both go back to the register now.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInitiate(
            CircumcisionInitiateViewModel model,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["error"] = "Some of what was entered could not be read. Check the form and try again.";
                    return RedirectToAction(nameof(GetAllInitiates));
                }

                var certificate = await StoreUploadAsync(
                    model.MedicalExaminationFile,
                    MedicalFolder,
                    "medical examination certificate",
                    required: false);

                if (certificate.IsError)
                {
                    TempData["error"] = certificate.Message;
                    return RedirectToAction(nameof(GetAllInitiates));
                }

                model.MedicalExaminationFilePath = certificate.StoredName;

                var response = await _circumcisionInitiateService.UpdateCircumcisionInitiateAsync(
                    model,
                    cancellationToken);

                TempData[response.IsError ? "error" : "success"] = response.IsError
                    ? response.Message
                    : "Initiate details updated successfully.";

                return RedirectToAction(nameof(GetAllInitiates));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating an initiate.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(GetAllInitiates));
            }
        }

        /// <summary>
        /// Records how an initiation turned out.
        /// </summary>
        /// <param name="id">The initiate.</param>
        /// <param name="outcome">What happened.</param>
        /// <param name="fatalityDetail">What happened, where the outcome is a fatality.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// <paramref name="fatalityDetail"/> is nullable for the same reason as
        /// <c>SetSchoolStatus</c>'s remarks: the implicit <c>[Required]</c> MVC puts on a
        /// non-nullable string parameter refused every outcome that is not a fatality, which
        /// are exactly the ones that have nothing to describe.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetInitiateOutcome(
            Guid id,
            eInitiationOutcomes outcome,
            string? fatalityDetail,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogInformation("Outcome refused: the posted outcome could not be read.");
                return BadRequest("That is not an initiation outcome.");
            }

            var response = await _circumcisionInitiateService.SetInitiateOutcomeAsync(
                id,
                outcome,
                fatalityDetail,
                cancellationToken);

            return response.IsError ? BadRequest(response.Message) : Ok();
        }

        /// <summary>
        /// Withdraws an initiate's registration.
        /// </summary>
        /// <param name="id">The registration.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteInitiate(Guid id, CancellationToken cancellationToken)
        {
            var response = await _circumcisionInitiateService.DeleteCircumcisionInitiateAsync(
                new CircumcisionInitiateViewModel { Id = id },
                cancellationToken);

            TempData[response.IsError ? "error" : "success"] = response.IsError
                ? response.Message
                : "Registration withdrawn.";

            return RedirectToAction(nameof(GetAllInitiates));
        }

        /// <summary>
        /// Shows the initiates register.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpGet]
        public async Task<IActionResult> GetAllInitiates(CancellationToken cancellationToken)
        {
            try
            {
                await PopulateSelectListsAsync(cancellationToken);

                var initiates = await _circumcisionInitiateService.GetAllCircumcisionInitiatesAsync(
                    cancellationToken);

                return View(initiates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all initiates.");
                TempData["error"] = "An unexpected error occurred while retrieving initiates.";
                return View(Enumerable.Empty<CircumcisionInitiateViewModel>());
            }
        }

        /// <summary>
        /// Shows the initiation schools register.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpGet]
        public async Task<IActionResult> GetInitiationSchools(CancellationToken cancellationToken)
        {
            try
            {
                await PopulateSelectListsAsync(cancellationToken);

                var schools = await _initiationSchoolService.GetAllInitiationSchoolsAsync(cancellationToken);

                return View(schools);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve initiation schools.");
                TempData["error"] = "An unexpected error occurred while retrieving initiation schools.";
                return View(Enumerable.Empty<InitiationSchoolViewModel>());
            }
        }

        /// <summary>
        /// Serves a school's permit.
        /// </summary>
        /// <param name="id">The permit document.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// <para>
        /// This replaces <c>FileDownload(string filename, string folder)</c>, which built
        /// <c>Directory.GetCurrentDirectory() + "\wwwroot" + filename</c> from the query string
        /// and returned the bytes. There was no sanitising and no check that the result was
        /// still under the web root, so <c>?filename=\..\appsettings.json</c> returned the
        /// application's configuration - connection strings included - to any signed-in user.
        /// The <c>folder</c> argument it accepted was never used at all.
        /// </para>
        /// <para>
        /// A permit is asked for by its own identifier now. The document is read through the
        /// school it belongs to, so the council query filter decides whether the request is
        /// answered, and no part of the path comes from the caller.
        /// </para>
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> DownloadPermit(Guid id, CancellationToken cancellationToken)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            // The stored name is read by the service, through a school this user may see, and
            // never carried on a view model - a screen has no business holding the name of a
            // file on the council's disk.
            var storedName = await _initiationSchoolService.GetPermitStoredNameAsync(
                id,
                cancellationToken);

            return ServeStoredFile(storedName, PermitFolder, $"permit-{id}");
        }

        /// <summary>
        /// Serves an initiate's medical examination certificate.
        /// </summary>
        /// <param name="id">The initiate.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// Asked for by the initiate's identifier, and read through the council filter, so a
        /// clerk of another council is answered "not found" rather than handed a named young
        /// man's health record. The old register linked straight at the file under
        /// <c>wwwroot</c>, where no sign-in was required to fetch it.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> DownloadMedicalExamination(Guid id, CancellationToken cancellationToken)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var storedName = await _circumcisionInitiateService.GetMedicalExaminationStoredNameAsync(
                id,
                cancellationToken);

            return ServeStoredFile(storedName, MedicalFolder, $"medical-examination-{id}");
        }

        #region Private

        /// <summary>
        /// Serves a file this application stored, by its stored name.
        /// </summary>
        /// <param name="storedName">The name this application gave the file.</param>
        /// <param name="folder">The folder under the content root it is kept in.</param>
        /// <param name="downloadName">What to call the file on the way out.</param>
        /// <remarks>
        /// The stored name is checked even though it came from the database, because rows
        /// written before the upload was tightened hold whatever the uploader called the file.
        /// A name with a directory separator in it, or an extension that is not on the
        /// allow-list, is refused rather than combined into a path.
        /// </remarks>
        private IActionResult ServeStoredFile(string storedName, string folder, string downloadName)
        {
            if (string.IsNullOrWhiteSpace(storedName))
            {
                return NotFound();
            }

            var extension = Path.GetExtension(storedName)?.ToLowerInvariant();

            if (storedName != Path.GetFileName(storedName)
                || string.IsNullOrEmpty(extension)
                || !PermittedExtensions.Contains(extension))
            {
                _logger.LogWarning(
                    "Refused to serve a stored file: {StoredName} is not a name this application wrote.",
                    storedName);

                return NotFound();
            }

            var path = Path.Combine(_hostEnvironment.ContentRootPath, "Uploads", folder, storedName);

            if (!System.IO.File.Exists(path))
            {
                // Expected for rows registered before the upload folders moved out of wwwroot,
                // and for the seeded demo rows, which name a file they have no bytes for.
                return NotFound();
            }

            var contentType = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider()
                .TryGetContentType(path, out var resolved)
                    ? resolved
                    : "application/octet-stream";

            return PhysicalFile(path, contentType, downloadName + extension);
        }

        /// <summary>
        /// Stores an uploaded file outside the web root and returns the name it was given.
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <param name="folder">The folder under the content root to write it to.</param>
        /// <param name="what">What the file is, for the refusal messages.</param>
        /// <param name="required">Whether a missing file is a refusal.</param>
        /// <remarks>
        /// <para>
        /// <b>Where it goes.</b> Both uploads wrote into <c>wwwroot/Logos</c>, which
        /// <c>UseStaticFiles</c> serves without authentication. For a permit that is a document
        /// about a business on a public URL; for a medical examination certificate it is a named
        /// resident's health record on one. They go under the content root now, where nothing
        /// serves them but the download actions above.
        /// </para>
        /// <para>
        /// <b>What it is called.</b> The old code took the posted file name, stripped the
        /// characters <c>Path.GetInvalidFileNameChars</c> lists, and appended a Guid and the
        /// posted extension. The stored name is ours entirely now - an identifier and an
        /// extension checked against the allow-list - so nothing of the uploader's naming
        /// reaches the path and there is no sanitising to get wrong.
        /// </para>
        /// <para>
        /// <b>How big.</b> There was no limit, so the only limit was Kestrel's request-body
        /// default: a permit could be tens of megabytes of the council's disk per upload.
        /// </para>
        /// </remarks>
        private async Task<(bool IsError, string Message, string StoredName)> StoreUploadAsync(
            IFormFile file,
            string folder,
            string what,
            bool required = true)
        {
            if (file == null || file.Length == 0)
            {
                return required
                    ? (true, $"A {what} is required.", null)
                    : (false, null, null);
            }

            if (file.Length > MaxUploadBytes)
            {
                return (
                    true,
                    $"That {what} is {file.Length / (1024 * 1024)} MB. The largest accepted is "
                        + $"{MaxUploadBytes / (1024 * 1024)} MB.",
                    null);
            }

            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();

            if (string.IsNullOrEmpty(extension) || !PermittedExtensions.Contains(extension))
            {
                return (
                    true,
                    $"A {what} must be a PDF or a photograph ("
                        + string.Join(", ", PermittedExtensions) + ").",
                    null);
            }

            try
            {
                var directory = Path.Combine(_hostEnvironment.ContentRootPath, "Uploads", folder);

                Directory.CreateDirectory(directory);

                var storedName = $"{Guid.NewGuid():N}{extension}";

                await using var stream = new FileStream(
                    Path.Combine(directory, storedName),
                    FileMode.CreateNew);

                await file.CopyToAsync(stream);

                return (false, null, storedName);
            }
            catch (Exception ex)
            {
                // The file name is logged; the uploader's is not, and neither is the model.
                // Both add methods used to log the whole view model on failure, which for an
                // initiate is a resident's identifier and his medical certificate.
                _logger.LogError(ex, "Failed to store an uploaded {What}.", what);
                return (true, $"An error occurred while storing the {what}.", null);
            }
        }

        /// <summary>
        /// Fills the pickers both registers and both forms need.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        private async Task PopulateSelectListsAsync(CancellationToken cancellationToken)
        {
            // Each of these returns an empty collection when it finds nothing. The old code
            // asserted that with Guard.AgainstNull on all four, which throws - so a council
            // with no villages yet got a 500 instead of an empty picker.
            var villages = await _villageService.GetAllVillagesAsync(cancellationToken: cancellationToken);
            var municipalities = await _municipalityService.GetAllMunicipalities(cancellationToken: cancellationToken);
            var members = await _membersService.GetAllCommunityMembersAsync();

            ViewBag.VillageId = CreateSelectList(
                villages,
                v => v.Id.ToString(),
                v => $"({v.Code}) - {v.Name}");

            ViewBag.MunicipalityId = CreateSelectList(
                municipalities,
                m => m.Id.ToString(),
                m => $"({m.Code}) - {m.Name} Municipality");

            ViewBag.CommunityMemberId = CreateSelectList(
                members,
                cm => cm.Id.ToString(),
                cm => $"{cm.Title} {cm.FullName} {cm.LastName}");

            // Approved and active schools only. This was filled from every school on the
            // register, so a clerk placing an initiate was offered schools that had been
            // rejected, suspended or withdrawn - and nothing downstream checked the choice.
            var schools = await _initiationSchoolService.GetInitiationSchoolsForSelectAsync(cancellationToken);

            ViewBag.InitiationSchoolId = CreateSelectList(
                schools,
                s => s.Id.ToString(),
                s => s.DisplayText);
        }

        /// <summary>
        /// Creates a <see cref="SelectList"/> from a collection using value and text selectors.
        /// </summary>
        /// <typeparam name="T">The type of items in the collection.</typeparam>
        /// <param name="items">The collection to convert.</param>
        /// <param name="valueSelector">Selects the value for each item.</param>
        /// <param name="textSelector">Selects the display text for each item.</param>
        private static SelectList CreateSelectList<T>(
            IEnumerable<T> items,
            Func<T, string> valueSelector,
            Func<T, string> textSelector)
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
