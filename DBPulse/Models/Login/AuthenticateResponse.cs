namespace DBPulse.Models.Login;

public class AuthenticateResponse
{
    public int ReturnCode { get; set; }
    public string ReturnMessage { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserSurname { get; set; } = string.Empty;
    public bool IsManager { get; set; }
}
