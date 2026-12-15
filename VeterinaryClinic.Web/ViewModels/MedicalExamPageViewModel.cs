using VeterinaryClinic.Application.DTOs;

namespace VeterinaryClinic.Web.ViewModels
{
    public sealed class MedicalExamPageViewModel
    {
        public Guid VisitId { get; init; }
        public Guid AnimalId { get; init; }
        public string AnimalName { get; init; } = string.Empty;
        public bool IsDoctor { get; init; }
        public bool IsStaff { get; init; }
        public MedicalExamDto? Exam { get; init; }
        public SaveMedicalExamDto DraftForm { get; init; } = new();
        public AmendMedicalExamDto AmendForm { get; init; } = new();
    }
}
