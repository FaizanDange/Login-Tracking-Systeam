namespace WebApplication1.Models
{
    public class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }

        // We’ll parse this manually
        public string LoginTime { get; set; }
    }

}
