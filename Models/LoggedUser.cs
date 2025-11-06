namespace GolfStore.Models
{
    public class LoggedUser
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public int? AccesslevelId { get; set; }
        public string? Token { get; set; }
    }
}
