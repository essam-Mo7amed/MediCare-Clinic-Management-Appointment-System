namespace MediCare.Services.Operations;

public sealed class ClinicPatientService(IDeskPatientStore store)
{
    public Task<List<DeskPatient>> Search(string query, CancellationToken cancellationToken) =>
        store.Search(query, cancellationToken);

    public Task<DeskPatient> Register(RegisterProfile input, CancellationToken cancellationToken) =>
        store.Register(input, cancellationToken);
}
