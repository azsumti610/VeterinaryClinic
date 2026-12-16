using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Application.DTOs;

public sealed class VisitTreatmentDto
{
    public Guid VisitId { get; init; }

    public Guid AnimalId { get; init; }

    public string AnimalName { get; init; } = string.Empty;

    public IReadOnlyList<PrescriptionDto> Prescriptions { get; init; }
        = Array.Empty<PrescriptionDto>();

    public IReadOnlyList<TreatmentAdministrationDto> Administrations { get; init; }
        = Array.Empty<TreatmentAdministrationDto>();
}

public sealed class PrescriptionDto
{
    public Guid Id { get; init; }

    public string DoctorUserName { get; init; } = string.Empty;

    public string MedicationName { get; init; } = string.Empty;

    public string Dosage { get; init; } = string.Empty;

    public string Frequency { get; init; } = string.Empty;

    public int DurationDays { get; init; }

    public string? Instructions { get; init; }

    public PrescriptionStatus Status { get; init; }

    public bool IsPublished { get; init; }

    public DateTime CreatedAtLocal { get; init; }
}

public sealed class TreatmentAdministrationDto
{
    public Guid Id { get; init; }

    public Guid? PrescriptionId { get; init; }

    public string? PrescriptionMedicationName { get; init; }

    public string AdministeredByUserName { get; init; } = string.Empty;

    public string MedicationName { get; init; } = string.Empty;

    public decimal Quantity { get; init; }

    public string Unit { get; init; } = string.Empty;

    public string BatchNumber { get; init; } = string.Empty;

    public DateTime AdministeredAtLocal { get; init; }

    public string? Notes { get; init; }

    public bool IsPublished { get; init; }
}

public sealed class CreatePrescriptionDto
{
    [Required(ErrorMessage = "Въведи препарат.")]
    [StringLength(200)]
    public string MedicationName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведи доза.")]
    [StringLength(100)]
    public string Dosage { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведи честота.")]
    [StringLength(150)]
    public string Frequency { get; set; } = string.Empty;

    [Range(1, 365, ErrorMessage = "Продължителността трябва да е между 1 и 365 дни.")]
    public int DurationDays { get; set; } = 7;

    [StringLength(2000)]
    public string? Instructions { get; set; }
}

public sealed class CreateTreatmentAdministrationDto
{
    public Guid? PrescriptionId { get; set; }

    [Required(ErrorMessage = "Въведи препарат.")]
    [StringLength(200)]
    public string MedicationName { get; set; } = string.Empty;

    [Range(0.01, 100000.0, ErrorMessage = "Количеството трябва да е положително число.")]
    public decimal Quantity { get; set; }

    [Required(ErrorMessage = "Въведи мерна единица.")]
    [StringLength(50)]
    public string Unit { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведи номер на партида.")]
    [StringLength(100)]
    public string BatchNumber { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Notes { get; set; }
}