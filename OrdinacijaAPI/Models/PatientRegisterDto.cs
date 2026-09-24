namespace OrdinacijaAPI.Models
{
    public class PatientRegisterDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Embg { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string Password { get; set; } = string.Empty;
    }
}