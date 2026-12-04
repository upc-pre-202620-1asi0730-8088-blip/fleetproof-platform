namespace FleetProof.ReportManagement;

// Report Management asks for registration without depending on Vehicle entities.
internal interface IReportVehicleRegistration
{
    Task<Guid> Register(Guid accountId, string plate, string type, string site, string owner, CancellationToken ct);
}
