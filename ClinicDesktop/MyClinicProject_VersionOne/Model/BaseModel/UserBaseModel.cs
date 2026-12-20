using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.BaseModel
{
    public class UserBaseModel
    {
        [JsonPropertyName("UserFullName")]
        public string UserFullName { get; set; } = string.Empty;

        [JsonPropertyName("UserPhone")]
        public string UserPhone { get; set; } = string.Empty;

        [JsonPropertyName("UserEmail")]
        public string UserEmail { get; set; } = string.Empty;

        [JsonPropertyName("Username")]
        public string UserName { get; set; } = string.Empty;

        [JsonPropertyName("Password")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? UserPassword { get; set; }

        [JsonPropertyName("RoleId")]
        public int RoleId { get; set; }

        [JsonPropertyName("gender")]
        public string Gender { get; set; } = "Male";

        [JsonPropertyName("birth_date")]
        public string? BirthDate { get; set; }

        [JsonPropertyName("UserAddress")]
        public string? UserAdress { get; set; }
    }
}