using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs;

public sealed class MedicalExamDto
{
    public Guid Id { get; init; }

    public Guid VisitId { get; init; }

    public Guid AnimalId { get; init; }

    public string AnimalName { get; init; } = string.Empty;

    public string DoctorId { get; init; } = string.Empty;

    public string DoctorUserName { get; init; } = string.Empty;

    public string ChiefComplaint { get; init; } = string.Empty;

    public string? Anamnesis { get; init; }

    public string? ClinicalFindings { get; init; }

    public decimal? TemperatureC { get; init; }

    public decimal? WeightKg { get; init; }

    public int? HeartRateBpm { get; init; }

    public int? RespiratoryRateRpm { get; init; }

    public string? Conclusion { get; init; }

    public string? Recommendations { get; init; }

    public MedicalRecordStatus Status { get; init; }

    public bool IsPublished { get; init; }

    public DateTime? PublishedAtLocal { get; init; }

    public DateTime CreatedAtLocal { get; init; }

    public DateTime? FinalizedAtLocal { get; init; }

    public DateTime LastModifiedAtLocal { get; init; }

    public string LastModifiedByUserName { get; init; } = string.Empty;

    public IReadOnlyList<MedicalRecordRevisionDto> Revisions { get; init; }
        = Array.Empty<MedicalRecordRevisionDto>();
}

public sealed class MedicalRecordRevisionDto
{
    public int RevisionNumber { get; init; }

    public string Reason { get; init; } = string.Empty;

    public string ModifiedByUserName { get; init; } = string.Empty;

    public DateTime ModifiedAtLocal { get; init; }

    public string PreviousSnapshot { get; init; } = string.Empty;
}

public sealed class SaveMedicalExamDto
{
    [Display(Name = "Причина за прегледа")]
    [Required(ErrorMessage = "Въведи причина за прегледа.")]
    [StringLength(1000, ErrorMessage = "Причината може да е до 1000 символа.")]
    public string ChiefComplaint { get; set; } = string.Empty;

    [Display(Name = "Анамнеза")]
    [StringLength(4000)]
    public string? Anamnesis { get; set; }

    [Display(Name = "Клинични находки")]
    [StringLength(4000)]
    public string? ClinicalFindings { get; set; }

    [Display(Name = "Температура (°C)")]
    [Range(30.0, 45.0, ErrorMessage = "Температурата трябва да е между 30.0 и 45.0 °C.")]
    public decimal? TemperatureC { get; set; }

    [Display(Name = "Тегло (кг)")]
    [Range(0.01, 1500.0, ErrorMessage = "Теглото трябва да е между 0.01 и 1500 кг.")]
    public decimal? WeightKg { get; set; }

    [Display(Name = "Пулс (уд./мин)")]
    [Range(1, 600, ErrorMessage = "Пулсът трябва да е между 1 и 600.")]
    public int? HeartRateBpm { get; set; }

    [Display(Name = "Дишане (вдишв./мин)")]
    [Range(1, 300, ErrorMessage = "Дишането трябва да е между 1 и 300.")]
    public int? RespiratoryRateRpm { get; set; }

    [Display(Name = "Заключение")]
    [StringLength(4000)]
    public string? Conclusion { get; set; }

    [Display(Name = "Препоръки")]
    [StringLength(4000)]
    public string? Recommendations { get; set; }
}

public sealed class AmendMedicalExamDto
{
    [Display(Name = "Причина за корекцията")]
    [Required(ErrorMessage = "Причината за корекцията е задължителна.")]
    [StringLength(1000, ErrorMessage = "Причината може да е до 1000 символа.")]
    public string Reason { get; set; } = string.Empty;

    public SaveMedicalExamDto Exam { get; set; } = new();
}

public sealed class MedicalExamOperationResult
{
    public bool Succeeded { get; init; }

    public string? Error { get; init; }

    public Guid? ExamId { get; init; }

    public static MedicalExamOperationResult Ok(Guid examId)
        => new() { Succeeded = true, ExamId = examId };

    public static MedicalExamOperationResult Fail(string error)
        => new() { Succeeded = false, Error = error };
}