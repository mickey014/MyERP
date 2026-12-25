using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Common;
using MyERP.Domain.Enums;

namespace MyERP.Web.Extensions
{
    /// <summary>
    /// Shared helpers that turn the outcome of a command (<see cref="Result"/>)
    /// into feedback for the user. Available on every controller.
    /// </summary>
    public static class ControllerResultExtensions
    {
        public const string DefaultErrorMessage = "The request could not be completed.";

        /// <summary>
        /// Adds a failed command's error to ModelState so the form shows it.
        /// A <see cref="ErrorKind.Conflict"/> (e.g. duplicate name) is attached to
        /// <paramref name="conflictField"/> so it shows next to that input; every
        /// other error is shown at the top of the form.
        /// </summary>
        public static void AddResultError(
            this Controller controller,
            ErrorKind kind,
            string? error,
            string? conflictField = null)
        {
            var key = kind == ErrorKind.Conflict && !string.IsNullOrEmpty(conflictField)
                ? conflictField
                : string.Empty;

            controller.ModelState.AddModelError(key, error ?? DefaultErrorMessage);
        }

        /// <summary>
        /// Stores a one-time message for the next page: the success text when the
        /// command succeeded, otherwise its error.
        /// </summary>
        public static void SetFlashMessage(
            this Controller controller,
            Result result,
            string successMessage)
        {
            if (result.Succeeded)
            {
                controller.TempData["Success"] = successMessage;
            }
            else
            {
                controller.TempData["Error"] = result.Error ?? DefaultErrorMessage;
            }
        }
    }
}
