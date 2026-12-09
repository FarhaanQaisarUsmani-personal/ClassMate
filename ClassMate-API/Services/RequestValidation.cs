using System.ComponentModel.DataAnnotations;

namespace ClassMate_API.Services
{
    // Reuse standard Data Annotations when a teammate calls a service outside MVC model binding.
    internal static class RequestValidation
    {
        public static void Validate(object request)
        {
            Validator.ValidateObject(request, new ValidationContext(request), true);
        }

        public static string Text(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Text must not be blank.");
            }
            return value.Trim();
        }
    }
}
