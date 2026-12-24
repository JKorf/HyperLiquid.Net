using HyperLiquid.Net.Enums;
using System.Text.Json.Serialization;

namespace HyperLiquid.Net.Objects.Models
{
    /// <summary>
    /// User role info
    /// </summary>
    public record HyperLiquidUserRole
    {
        /// <summary>
        /// ["<c>role</c>"] Role of the user
        /// </summary>
        [JsonPropertyName("role")]
        public UserRole Role { get; set; }
        /// <summary>
        /// ["<c>data</c>"] Role data, only set for an agent or sub account
        /// </summary>
        [JsonPropertyName("data")]
        public HyperLiquidUserRoleData? Data { get; set; }
    }

    /// <summary>
    /// User role data
    /// </summary>
    public record HyperLiquidUserRoleData
    {
        /// <summary>
        /// ["<c>user</c>"] Address of the user which approved the agent
        /// </summary>
        [JsonPropertyName("user")]
        public string? User { get; set; }
        /// <summary>
        /// ["<c>master</c>"] Address of the master account of the sub account
        /// </summary>
        [JsonPropertyName("master")]
        public string? Master { get; set; }
    }
}
