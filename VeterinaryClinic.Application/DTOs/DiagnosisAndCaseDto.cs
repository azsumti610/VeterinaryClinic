using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs;

public sealed class VisitDiagnosesAndCasesDto
{
    public Guid VisitId { get; init; }

    public Guid AnimalId { get; init; }

    public string AnimalName { get; init; } = string.Empty;

    public IReadOnlyList<DiagnosisDto> Diagnoses { get; init; }
        = Array.Empty<DiagnosisDto>();

    public IReadOnlyList<MedicalCaseDto> AnimalCases { get; init; }
        = Array.Empty<MedicalCaseDto>();
}

public sealed class DiagnosisDto
{
    public Guid Id { get; init; }

    public Guid VisitId { get; init; }

    public Guid? MedicalCaseId { get; init; }

    public string? MedicalCaseTitle { get; init; }

    public string DoctorUserName { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public DiagnosisType Type { get; init; }

    public bool IsPrimary { get; init; }

    public string? Notes { get; init; }

    public bool IsPublished { get; init; }

    public DateTime CreatedAtLocal { get; init; }
}

public sealed class MedicalCaseDto
{
    public Guid Id { get; init; }

    public Guid AnimalId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Summary { get; init; }

    public MedicalCaseStatus Status { get; init; }

    public string OpenedByDoctorUserName { get; init; } = string.Empty;

    public DateTime OpenedAtLocal { get; init; }

    public DateTime? ClosedAtLocal { get; init; }

    public string? CloseNotes { get; init; }

    public DateTime? ReopenedAtLocal { get; init; }

    public string? ReopenReason { get; init; }

    public int LinkedVisitsCount { get; init; }

    public bool IsCurrentVisitLinked { get; init; }
}

public sealed class CreateDiagnosisDto
{
    [Display(Name = "Диагноза")]
    [Required(ErrorMessage = "Въведи диагноза.")]
    [StringLength(300)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Вид")]
    public DiagnosisType Type { get; set; } = DiagnosisType.Suspected;

    [Display(Name = "Основна диагноза")]
    public bool IsPrimary { get; set; }

    [Display(Name = "Медицински случай (по избор)")]
    public Guid? MedicalCaseId { get; set; }

    [Display(Name = "Бележки")]
    [StringLength(2000)]
    public string? Notes { get; set; }
}

public sealed class CreateMedicalCaseDto
{
    [Display(Name = "Заглавие на случая")]
    [Required(ErrorMessage = "Въведи заглавие на случая.")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [StringLength(2000)]
    public string? Summary { get; set; }
}

public sealed class MedicalOperationResult
{
    public bool Succeeded { get; init; }

    public string? Error { get; init; }

    public static MedicalOperationResult Ok()
        => new() { Succeeded = true };

    public static MedicalOperationResult Fail(string error)
        => new() { Succeeded = false, Error = error };
}