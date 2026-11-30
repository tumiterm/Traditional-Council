// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Tests for the response type every service returns its refusals in.

#region Usings
using ForekBase.Domain.Entities.Common;
#endregion

namespace ForekBase.Tests.Common
{
    /// <summary>
    /// The smallest type in the application and the one that did the most damage.
    /// </summary>
    /// <remarks>
    /// <c>new ValidationResponse("message")</c> fills <c>ErrorDescription</c> and left
    /// <c>Message</c> null. Eighteen controller actions do
    /// <c>TempData["error"] = response.Message</c>, and the notification partial only raises
    /// an alert when that is not null. So every refusal built this way was silent: declined
    /// correctly, nothing written, and the user told nothing at all.
    /// <para>
    /// These tests exist so that cannot come back.
    /// </para>
    /// </remarks>
    public class ValidationResponseTests
    {
        [Fact]
        public void A_refusal_reports_itself_as_an_error()
        {
            var response = new ValidationResponse("Something was wrong");

            Assert.True(response.IsError);
        }

        [Fact]
        public void A_refusal_carries_its_reason_on_Message()
        {
            var response = new ValidationResponse("A reason is required to suspend a council");

            Assert.Equal("A reason is required to suspend a council", response.Message);
        }

        [Fact]
        public void A_refusal_carries_its_reason_on_ErrorDescription_as_well()
        {
            var response = new ValidationResponse("A reason is required to suspend a council");

            Assert.Equal("A reason is required to suspend a council", response.ErrorDescription);
        }

        [Fact]
        public void An_explicit_message_wins_over_the_error_description()
        {
            var response = new ValidationResponse("Technical detail")
            {
                Message = "Something a clerk can act on",
            };

            Assert.Equal("Something a clerk can act on", response.Message);
            Assert.Equal("Technical detail", response.ErrorDescription);
        }

        [Fact]
        public void A_success_is_not_an_error_and_says_nothing()
        {
            var response = new ValidationResponse();

            Assert.False(response.IsError);
            Assert.Null(response.Message);
        }
    }
}
