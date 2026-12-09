using System.Linq.Expressions;
using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Data.Persistence;
using MediCare.Services.Directory;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Directory;

public sealed class DoctorRepository(DepiDbContext context)
    : EfReadRepository<DoctorFilter, DoctorListResponse>, IDoctorRepository
{
    private IQueryable<Doctor> Visible => context.Doctors.Where(d =>
        d.ApprovalStatus == DoctorApprovalStatus.Approved && d.IsActive && d.User.IsActive && d.Specialization.IsActive);

    private static readonly Expression<Func<Doctor, DoctorListResponse>> Summary = d => new DoctorListResponse
    {
        DoctorId = d.DoctorId,
        DisplayName = d.DisplayName,
        SpecializationName = d.Specialization.Name,
        City = d.City,
        ProfileImageKey = d.ProfileImageKey
    };

    protected override IQueryable<DoctorListResponse> Project(DoctorFilter filter)
    {
        var doctors = Visible;
        if (filter.SpecializationId is int specialization)
            doctors = doctors.Where(d => d.SpecializationId == specialization);
        if (filter.Name is string name)
            doctors = doctors.Where(d => d.DisplayName.Contains(name));
        if (filter.City is string city)
            doctors = doctors.Where(d => d.City.Contains(city));
        return doctors.Select(Summary);
    }

    public Task<DoctorListResponse?> FindAsync(int id, CancellationToken cancellationToken) =>
        Visible.Where(d => d.DoctorId == id).Select(Summary).FirstOrDefaultAsync(cancellationToken);

}
