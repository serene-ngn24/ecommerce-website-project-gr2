namespace IchigoPrinting.Models;

public class UserAddress
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public required string RecipientName { get; set; }
    public required string PhoneNumber { get; set; }
    public required string ProvinceOrCity { get; set; }
    public required string Ward { get; set; }
    public required string AddressLine { get; set; }
    public bool IsDefault { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
