// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ImageUpload helper

#region Usings
using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Web.UIHelper
{
    /// <summary>
    /// Saves an uploaded image to a folder under the web root, with the checks the existing
    /// upload paths were missing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Written for the village logo, whose uploader dereferenced
    /// <c>village.LogoFile.FileName</c> with no null check — so creating a village without a
    /// logo threw a <see cref="NullReferenceException"/> and the request 500'd. It is shared
    /// so the tenant logo and any other image upload get the same treatment.
    /// </para>
    /// <para>
    /// <b>This is a partial fix.</b> Files still land under <c>wwwroot</c>, which
    /// <c>UseStaticFiles</c> serves directly. The extension allowlist and the content sniff
    /// below mean an uploaded <c>.html</c> or <c>.svg</c> can no longer be served back as
    /// script, but moving uploads outside the web root and serving them through a controller
    /// is still the right destination, and is tracked separately.
    /// </para>
    /// </remarks>
    public static class ImageUpload
    {
        /// <summary>Largest image accepted, in bytes.</summary>
        public const long MaxBytes = 2 * 1024 * 1024;

        /// <summary>
        /// Extensions accepted. Deliberately excludes <c>.svg</c>, which is XML and can carry
        /// script, and anything else that a browser would execute or render as markup.
        /// </summary>
        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };

        /// <summary>
        /// Leading bytes of each accepted format, so the extension alone is not trusted.
        /// </summary>
        private static readonly (string Extension, byte[] Signature)[] Signatures =
        {
            (".png",  new byte[] { 0x89, 0x50, 0x4E, 0x47 }),           // PNG
            (".jpg",  new byte[] { 0xFF, 0xD8, 0xFF }),                  // JPEG
            (".jpeg", new byte[] { 0xFF, 0xD8, 0xFF }),                  // JPEG
            (".webp", new byte[] { 0x52, 0x49, 0x46, 0x46 }),            // RIFF (WEBP)
        };

        /// <summary>
        /// Saves an uploaded image and returns the stored file name.
        /// </summary>
        /// <param name="file">The uploaded file. May be null, which is not an error.</param>
        /// <param name="folderName">Folder under the web root to save into, for example "Logos".</param>
        /// <param name="webRootPath">The application's web root path.</param>
        /// <param name="cancellationToken">A token to observe while copying.</param>
        /// <returns>
        /// The stored file name and a validation outcome. When no file was supplied the
        /// outcome is successful and the name is null, because an image is optional.
        /// </returns>
        public static async Task<(string FileName, ValidationResponse Response)> SaveAsync(
            Microsoft.AspNetCore.Http.IFormFile file,
            string folderName,
            string webRootPath,
            CancellationToken cancellationToken = default)
        {
            // No file is the normal case, not a failure. Not checking this is what made
            // creating a village without a logo throw.
            if (file == null || file.Length == 0)
            {
                return (null, new ValidationResponse());
            }

            if (file.Length > MaxBytes)
            {
                return (null, new ValidationResponse(
                    $"That image is {file.Length / 1024 / 1024}MB. The limit is {MaxBytes / 1024 / 1024}MB."));
            }

            var extension = Path.GetExtension(file.FileName);

            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                return (null, new ValidationResponse(
                    "Only PNG, JPG and WEBP images are accepted."));
            }

            if (!await HasMatchingSignatureAsync(file, extension, cancellationToken).ConfigureAwait(false))
            {
                return (null, new ValidationResponse(
                    "That file is not a valid image, whatever its name suggests."));
            }

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                return (null, new ValidationResponse("The upload location is not configured."));
            }

            // The stored name is a fresh GUID plus the validated extension. The uploader used
            // to keep the caller's own file name, which puts user-controlled text into a
            // served path.
            var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";

            var folder = Path.Combine(webRootPath, folderName);

            // The folder was assumed to exist; FileStream throws if it does not.
            Directory.CreateDirectory(folder);

            var fullPath = Path.Combine(folder, storedName);

            await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
            {
                await file.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);
            }

            return (storedName, new ValidationResponse());
        }

        /// <summary>
        /// Confirms the file's leading bytes match the format its extension claims.
        /// </summary>
        private static async Task<bool> HasMatchingSignatureAsync(
            Microsoft.AspNetCore.Http.IFormFile file,
            string extension,
            CancellationToken cancellationToken)
        {
            foreach (var (candidateExtension, signature) in Signatures)
            {
                if (!string.Equals(candidateExtension, extension, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var header = new byte[signature.Length];

                await using var stream = file.OpenReadStream();
                var read = await stream.ReadAsync(header, cancellationToken).ConfigureAwait(false);

                if (read < signature.Length)
                {
                    return false;
                }

                for (var i = 0; i < signature.Length; i++)
                {
                    if (header[i] != signature[i])
                    {
                        return false;
                    }
                }

                return true;
            }

            return false;
        }
    }
}
