// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    07/Jul/2025 12:45 PM
// Purpose:         Defines the FileOperations Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System.Linq.Expressions;
using System.Reflection;
#endregion

namespace ForekBase.Web.UIHelper
{
    /// <summary>
    /// Provides helper methods for handling file operations, such as saving/deleting uploaded files.
    /// </summary>
    public static class FileOperations
    {
        /// <summary>
        /// Uploads a file for a specific property of the view model and assigns the sanitized file name to that property.
        /// </summary>
        /// <typeparam name="T">The type of the view model.</typeparam>
        /// <param name="viewModel">The view model instance containing the file and property to update.</param>
        /// <param name="propertyExpression">An expression pointing to the string property to set with the file name (e.g., vm => vm.Logo).</param>
        /// <param name="file">The file to upload, typically an IFormFile from the view model.</param>
        /// <param name="folderName">The folder name under WebRootPath where the file should be saved (e.g., "Logos", "Documents").</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or providing an error message on failure.</returns>
        public static async Task<ValidationResponse> UploadFileAsync<T>(T viewModel, Expression<Func<T, string>> propertyExpression, IFormFile file, string folderName)
        {
            if (file == null || file.Length == 0)
            {
                string propertyName = GetPropertyName(propertyExpression);
                return new ValidationResponse($"{propertyName} file is missing or empty.");
            }

            try
            {
                var env = HostingEnvironmentHelper.WebHostEnvironment;

                string wwwRootPath = env.WebRootPath;
                string fileName = Path.GetFileNameWithoutExtension(file.FileName);
                string extension = Path.GetExtension(file.FileName);
                string originalFileName = Path.GetFileNameWithoutExtension(file.FileName);

                string sanitizedFileName = Path.GetInvalidFileNameChars().Aggregate(originalFileName,(current, c) => current.Replace(c.ToString(), ""));

                sanitizedFileName = sanitizedFileName + Guid.NewGuid() + extension;

                string path = Path.Combine(wwwRootPath, folderName, sanitizedFileName);

                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);

                    var memberSelectorExpression = propertyExpression.Body as MemberExpression;
                    if (memberSelectorExpression != null)
                    {
                        var property = memberSelectorExpression.Member as PropertyInfo;
                        if (property != null)
                        {
                            property.SetValue(viewModel, sanitizedFileName);
                        }
                    }

                    return new ValidationResponse();
                }
            }
            catch (Exception)
            {
                string propertyName = GetPropertyName(propertyExpression);
                return new ValidationResponse($"An error occurred while uploading the {propertyName}.");
            }
        }

        /// <summary>
        /// Asynchronously removes the uploaded file associated with the specified property of the view model.
        /// </summary>
        /// <typeparam name="T">The type of the view model.</typeparam>
        /// <param name="viewModel">The view model instance containing the file name property.</param>
        /// <param name="propertyExpression">An expression identifying the property that holds the file name.</param>
        /// <param name="folderName">The folder name where the file is stored, relative to the web root path.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the result of the operation. Returns success if the file is deleted or if no file exists to remove; otherwise, returns an error message.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown if the property expression does not refer to a valid property.</exception>
        public static async Task<ValidationResponse> RemoveFileAsync<T>(T viewModel,Expression<Func<T, string>> propertyExpression,string folderName)
        {
            string propertyName = GetPropertyName(propertyExpression);

            var memberSelectorExpression = propertyExpression.Body as MemberExpression;
            if (memberSelectorExpression == null)
            {
                throw new ArgumentException("The expression must be a member expression.", nameof(propertyExpression));
            }

            var property = memberSelectorExpression.Member as PropertyInfo;
            if (property == null)
            {
                throw new ArgumentException("The expression must refer to a property.", nameof(propertyExpression));
            }

            string fileName = property.GetValue(viewModel) as string;

            if (string.IsNullOrEmpty(fileName))
            {
                return new ValidationResponse();
            }

            try
            {
                var env = HostingEnvironmentHelper.WebHostEnvironment;
                string wwwRootPath = env.WebRootPath;
                string path = Path.Combine(wwwRootPath, folderName, fileName);

                await Task.Run(() => File.Delete(path));

                property.SetValue(viewModel, null);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                return new ValidationResponse($"An error occurred while deleting the {propertyName} file: {ex.Message}");
            }
        }

        /// <summary>
        /// Extracts the property name from a property expression for use in error messages.
        /// </summary>
        /// <typeparam name="T">The type of the view model.</typeparam>
        /// <param name="propertyExpression">The expression pointing to the property (e.g., vm => vm.Logo).</param>
        /// <returns>The name of the property as a string.</returns>
        private static string GetPropertyName<T>(Expression<Func<T, string>> propertyExpression)
        {
            if (propertyExpression.Body is MemberExpression memberExpression)
            {
                return memberExpression.Member.Name;
            }
            throw new ArgumentException("Invalid property expression.", nameof(propertyExpression));
        }
    }
}
