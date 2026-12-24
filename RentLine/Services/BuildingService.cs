using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class BuildingService : IBuildingService
{
    private readonly IBuildingRepository _buildings;
    private readonly IAuthService _auth;
    private readonly BuildingOwnerRule _ownerRule;
    private readonly BuildingValidator _validator;
    private readonly BuildingFlatQuery _flatQuery;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public BuildingService(
        IBuildingRepository buildings,
        IAuthService auth,
        BuildingOwnerRule ownerRule,
        BuildingValidator validator,
        BuildingFlatQuery flatQuery,
        NoticeDispatch notices,
        IClock clock)
    {
        _buildings = buildings;
        _auth = auth;
        _ownerRule = ownerRule;
        _validator = validator;
        _flatQuery = flatQuery;
        _notices = notices;
        _clock = clock;
    }

    public BuildingDataResult Get(string? search, string? createdFrom, string? createdTo, string? sort)
    {
        var refused = RequireOwner();
        if (refused != null) return BuildingDataResult.Fail(refused);

        var invalidDates = _flatQuery.ValidateDates(createdFrom, createdTo, out var from, out var to);
        if (invalidDates != null) return BuildingDataResult.Fail(invalidDates);

        var building = _buildings.GetBuilding();
        if (building == null) return BuildingDataResult.Success(null, [], 0);

        var allFlats = _buildings.GetFlats(building.Id);
        var flats = _flatQuery.Apply(allFlats, search, from, to, sort);
        return BuildingDataResult.Success(ToView(building), flats.Select(ToView).ToList(), allFlats.Count);
    }

    public CommandResult CreateBuilding(BuildingRequest request)
    {
        var refused = RequireOwner();
        if (refused != null) return refused;
        var invalid = _validator.Validate(request);
        if (invalid != null) return invalid;
        if (_buildings.GetBuilding() != null) return CommandResult.Refused("A building already exists. Edit its settings instead.");

        var now = Timestamp();
        _buildings.InsertBuilding(new Building
        {
            Name = request.Name.Trim(), TimeZone = request.TimeZone.Trim(), DueDay = request.DueDay,
            GraceDays = request.GraceDays, FeeType = request.FeeType, FeeAmount = request.FeeAmount,
            CreatedAt = now, ModifiedAt = now
        }, _auth.GetCurrentUser()!.Email);
        return NoticeSaved.Result("Building created.", NotifyBuilding("created", request.Name.Trim(), _auth.GetCurrentUser()!.Email));
    }

    public CommandResult UpdateBuilding(int id, BuildingRequest request)
    {
        var refused = RequireOwner();
        if (refused != null) return refused;
        var invalid = _validator.Validate(request);
        if (invalid != null) return invalid;
        var building = _buildings.GetBuilding();
        if (building == null || building.Id != id) return CommandResult.Invalid("Building was not found.");

        _buildings.UpdateBuilding(new Building
        {
            Id = id, Name = request.Name.Trim(), TimeZone = request.TimeZone.Trim(), DueDay = request.DueDay,
            GraceDays = request.GraceDays, FeeType = request.FeeType, FeeAmount = request.FeeAmount,
            CreatedAt = building.CreatedAt, ModifiedAt = Timestamp()
        }, _auth.GetCurrentUser()!.Email);
        return NoticeSaved.Result("Building settings updated.", NotifyBuilding("updated", request.Name.Trim(), _auth.GetCurrentUser()!.Email));
    }

    public CommandResult DeleteBuilding(int id)
    {
        var refused = RequireOwner();
        if (refused != null) return refused;
        var building = _buildings.GetBuilding();
        if (building == null || building.Id != id) return CommandResult.Invalid("Building was not found.");
        if (_buildings.GetFlats(id).Count > 0) return CommandResult.Refused("Delete all flats before deleting the building.");
        _buildings.DeleteBuilding(id);
        return NoticeSaved.Result("Building deleted.", NotifyBuilding("deleted", building.Name, _auth.GetCurrentUser()!.Email));
    }

    public CommandResult CreateFlat(FlatRequest request)
    {
        var refused = RequireOwner();
        if (refused != null) return refused;
        var invalid = _validator.Validate(request);
        if (invalid != null) return invalid;
        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("Create the building before adding flats.");
        var number = request.Number.Trim();
        if (_buildings.FlatNumberExists(building.Id, number)) return CommandResult.Invalid("That flat number already exists.");

        var now = Timestamp();
        _buildings.InsertFlat(new Flat
        {
            BuildingId = building.Id, Floor = request.Floor.Trim(), Number = number,
            MonthlyRent = request.MonthlyRent, Furnishing = request.Furnishing,
            Description = request.Description?.Trim() ?? "", CreatedAt = now, ModifiedAt = now
        }, _auth.GetCurrentUser()!.Email);
        return NoticeSaved.Result("Flat added.", NotifyBuilding("flat added", number, _auth.GetCurrentUser()!.Email));
    }

    public CommandResult UpdateFlat(int id, FlatRequest request)
    {
        var refused = RequireOwner();
        if (refused != null) return refused;
        var invalid = _validator.Validate(request);
        if (invalid != null) return invalid;
        var flat = _buildings.GetFlat(id);
        if (flat == null) return CommandResult.Invalid("Flat was not found.");
        var number = request.Number.Trim();
        if (_buildings.FlatNumberExists(flat.BuildingId, number, id)) return CommandResult.Invalid("That flat number already exists.");

        _buildings.UpdateFlat(new Flat
        {
            Id = id, BuildingId = flat.BuildingId, Floor = request.Floor.Trim(), Number = number,
            MonthlyRent = request.MonthlyRent, Furnishing = request.Furnishing,
            Description = request.Description?.Trim() ?? "", CreatedAt = flat.CreatedAt, ModifiedAt = Timestamp()
        }, _auth.GetCurrentUser()!.Email);
        return NoticeSaved.Result("Flat updated.", NotifyBuilding("flat updated", number, _auth.GetCurrentUser()!.Email));
    }

    public CommandResult DeleteFlat(int id)
    {
        var refused = RequireOwner();
        if (refused != null) return refused;
        if (_buildings.GetFlat(id) == null) return CommandResult.Invalid("Flat was not found.");
        if (_buildings.HasFlatHistory(id)) return CommandResult.Refused("A flat with occupancy or activity history cannot be deleted.");
        var flat = _buildings.GetFlat(id)!;
        _buildings.DeleteFlat(id);
        return NoticeSaved.Result("Flat deleted.", NotifyBuilding("flat deleted", flat.Number, _auth.GetCurrentUser()!.Email));
    }

    private bool NotifyBuilding(string action, string detail, string actorEmail)
    {
        var subject = BuildingNotice.Subject(action);
        var body = BuildingNotice.Body(action, detail);
        var sent = _notices.SendOwners(subject, body, 0, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, 0, actorEmail);
        return sent;
    }

    private CommandResult? RequireOwner() => _ownerRule.Check(_auth.GetCurrentUser());
    private string Timestamp() => _clock.UtcNow.ToString("O");

    private static BuildingView ToView(Building building) => new()
    {
        Id = building.Id, Name = building.Name, TimeZone = building.TimeZone, DueDay = building.DueDay,
        GraceDays = building.GraceDays, FeeType = building.FeeType, FeeAmount = building.FeeAmount,
        CreatedAt = building.CreatedAt, ModifiedAt = building.ModifiedAt
    };

    private static FlatView ToView(Flat flat) => new()
    {
        Id = flat.Id, Floor = flat.Floor, Number = flat.Number, MonthlyRent = flat.MonthlyRent,
        Furnishing = flat.Furnishing, Description = flat.Description,
        CreatedAt = flat.CreatedAt, ModifiedAt = flat.ModifiedAt
    };
}
