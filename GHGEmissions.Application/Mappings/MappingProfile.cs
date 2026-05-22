using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using Mapster;
using System.Text.Json;

namespace GHGEmissions.Application.Mappings;

/// <summary>
/// Mapster mapping profile for all entity-to-DTO mappings.
/// Registered via Program.cs using TypeAdapterConfig.
/// </summary>
public static class MappingProfile
{
    /// <summary>
    /// Register all custom mappings. Call this once at startup.
    /// </summary>
    public static void RegisterMappings()
    {
        // ─── Activity → ActivityDto ─────────────────────────────────────────────
        TypeAdapterConfig<Activity, ActivityDto>.NewConfig()
            .Map(dest => dest.ScopeName,       src => src.EmissionCategory != null ? src.EmissionCategory.ScopeName       : string.Empty)
            .Map(dest => dest.CategoryName,    src => src.EmissionCategory != null ? src.EmissionCategory.CategoryName    : string.Empty)
            .Map(dest => dest.FuelName,        src => src.Fuel             != null ? src.Fuel.FuelName                    : string.Empty)
            .Map(dest => dest.Unit,            src => src.Fuel             != null ? src.Fuel.Unit                        : string.Empty)
            .Map(dest => dest.DataSourceName,  src => src.DataSource       != null ? src.DataSource.SourceName            : string.Empty)
            .Map(dest => dest.CreatedByName,   src => src.CreatedByNavigation != null ? src.CreatedByNavigation.UserName ?? string.Empty : string.Empty)
            .Map(dest => dest.UpdatedByName,   src => src.UpdatedByNavigation != null ? src.UpdatedByNavigation.UserName  : null)
            .Map(dest => dest.LocationName,    src => src.Location         != null ? src.Location.LocationName             : null)
            .Map(dest => dest.CO2eq,           src => src.CO2eq)
            .Map(dest => dest.Attachments,     src => DeserializeAttachments(src.AttachmentsJson));

        // ─── Fuel → FuelDto ─────────────────────────────────────────────────────
        TypeAdapterConfig<Fuel, FuelDto>.NewConfig()
            .Map(dest => dest.FuelId,         src => src.FuelId)
            .Map(dest => dest.FuelName,       src => src.FuelName)
            .Map(dest => dest.Unit,           src => src.Unit)
            .Map(dest => dest.EmissionFactor, src => src.EmissionFactor)
            .Map(dest => dest.SourceReference,src => src.SourceReference);

        // ─── Location → LocationDto ──────────────────────────────────────────────
        TypeAdapterConfig<Location, LocationDto>.NewConfig()
            .Map(dest => dest.LocationId,   src => src.LocationId)
            .Map(dest => dest.LocationCode, src => src.LocationCode)
            .Map(dest => dest.LocationName, src => src.LocationName)
            .Map(dest => dest.Description,  src => src.Description)
            .Map(dest => dest.Address,      src => src.Address)
            .Map(dest => dest.DisplayOrder, src => src.DisplayOrder);

        // ─── EmissionCategory → EmissionCategoryDto ─────────────────────────────
        TypeAdapterConfig<EmissionCategory, EmissionCategoryDto>.NewConfig()
            .Map(dest => dest.CategoryId,   src => src.CategoryId)
            .Map(dest => dest.CategoryName, src => src.CategoryName)
            .Map(dest => dest.ScopeName,    src => src.ScopeName)
            .Map(dest => dest.Description,  src => src.Description)
            .Map(dest => dest.Icon,         src => src.Icon);

        // ─── User → UserDto ──────────────────────────────────────────────────────
        TypeAdapterConfig<User, UserDto>.NewConfig()
            .Map(dest => dest.UserId,   src => src.Id)
            .Map(dest => dest.UserName, src => src.UserName ?? string.Empty)
            .Map(dest => dest.Email,    src => src.Email    ?? string.Empty)
            .Map(dest => dest.FullName, src => src.FullName);

        // ─── Report → ReportDto ──────────────────────────────────────────────────
        TypeAdapterConfig<Report, ReportDto>.NewConfig()
            .Map(dest => dest.ReportId,      src => src.ReportId)
            .Map(dest => dest.Title,         src => src.Title)
            .Map(dest => dest.Period,        src => src.Period)
            .Map(dest => dest.Scope,         src => src.Scope)
            .Map(dest => dest.GeneratedBy,   src => src.GeneratedBy)
            .Map(dest => dest.GeneratorName, src => src.GeneratedByNavigation != null ? src.GeneratedByNavigation.UserName ?? "Unknown" : "Unknown")
            .Map(dest => dest.FilePath,      src => src.FilePath)
            .Map(dest => dest.Format,        src => src.Format);
    }

    /// <summary>
    /// Safely deserializes the AttachmentsJson field into a list of AttachmentInfo.
    /// Returns null if the JSON is empty or malformed.
    /// </summary>
    private static List<AttachmentInfo>? DeserializeAttachments(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<List<AttachmentInfo>>(json);
        }
        catch
        {
            return null;
        }
    }
}
