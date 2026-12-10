namespace MediCare.Services.Operations;

public interface IDeskPatientStore
{
    Task<List<DeskPatient>> Search(string query, CancellationToken cancellationToken);
    Task<DeskPatient> Register(RegisterProfile input, CancellationToken cancellationToken);
}
