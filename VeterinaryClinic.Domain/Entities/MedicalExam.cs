using System;

namespace VeterinaryClinic.Domain.Entities;

public class MedicalExam
{
    public Guid Id { get; private set; }

    public Guid VisitId { get; private set; }

    public Guid AnimalId { get; private set; }

    public string DoctorId { get; private set; } = string.Empty;

    public string ChiefComplaint { get; private set; } = string.Empty;

    public string? Anamnesis { get; private set; }

    public string? ClinicalFindings { get; private set; }

    public decimal? TemperatureC { get; private set; }

    public decimal? WeightKg { get; private set; }

    public int? HeartRateBpm { get; private set; }

    public int? RespiratoryRateRpm { get; private set; }

    public string? Conclusion { get; private set; }

    public string? Recommendations { get; private set; }

    public MedicalRecordStatus Status { get; private set; }

    public bool IsPublished { get; private set; }

    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? FinalizedAtUtc { get; private set; }

    public DateTimeOffset LastModifiedAtUtc { get; private set; }

    public string LastModifiedByUserId { get; private set; } = string.Empty;

    private MedicalExam()
    {
    }

    public MedicalExam(
        Guid visitId,
        Guid animalId,
        string doctorId,
        string chiefComplaint,
        string? anamnesis,
        string? clinicalFindings,
        decimal? temperatureC,
        decimal? weightKg,
        int? heartRateBpm,
        int? respiratoryRateRpm,
        string? conclusion,
        string? recommendations,
        DateTimeOffset nowUtc)
    {
        if (visitId == Guid.Empty)
        {
            throw new ArgumentException("Посещението е задължително.");
        }

        if (animalId == Guid.Empty)
        {
            throw new ArgumentException("Животното е задължително.");
        }

        if (string.IsNullOrWhiteSpace(doctorId) || doctorId.Length > 450)
        {
            throw new ArgumentException("Невалиден идентификатор на лекаря.");
        }

        Id = Guid.NewGuid();
        VisitId = visitId;
        AnimalId = animalId;
        DoctorId = doctorId;
        Status = MedicalRecordStatus.Draft;
        IsPublished = false;
        CreatedAtUtc = nowUtc.ToUniversalTime();

        ApplyFields(
            chiefComplaint,
            anamnesis,
            clinicalFindings,
            temperatureC,
            weightKg,
            heartRateBpm,
            respiratoryRateRpm,
            conclusion,
            recommendations,
            doctorId,
            nowUtc);
    }

    public void UpdateDraft(
        string chiefComplaint,
        string? anamnesis,
        string? clinicalFindings,
        decimal? temperatureC,
        decimal? weightKg,
        int? heartRateBpm,
        int? respiratoryRateRpm,
        string? conclusion,
        string? recommendations,
        string actingDoctorId,
        DateTimeOffset nowUtc)
    {
        if (Status != MedicalRecordStatus.Draft)
        {
            throw new InvalidOperationException(
                "Финализиран преглед не може да се редактира като чернова. Използвай корекция с причина.");
        }

        ApplyFields(
            chiefComplaint,
            anamnesis,
            clinicalFindings,
            temperatureC,
            weightKg,
            heartRateBpm,
            respiratoryRateRpm,
            conclusion,
            recommendations,
            actingDoctorId,
            nowUtc);
    }

    public void FinalizeExam(string actingDoctorId, DateTimeOffset nowUtc)
    {
        if (Status == MedicalRecordStatus.Finalized)
        {
            throw new InvalidOperationException("Прегледът вече е финализиран.");
        }

        if (string.IsNullOrWhiteSpace(Conclusion))
        {
            throw new InvalidOperationException(
                "За финализиране на прегледа е необходимо попълнено заключение.");
        }

        var utc = nowUtc.ToUniversalTime();
        Status = MedicalRecordStatus.Finalized;
        FinalizedAtUtc = utc;
        LastModifiedAtUtc = utc;
        LastModifiedByUserId = actingDoctorId;
    }

    public void ApplyAmendment(
        string chiefComplaint,
        string? anamnesis,
        string? clinicalFindings,
        decimal? temperatureC,
        decimal? weightKg,
        int? heartRateBpm,
        int? respiratoryRateRpm,
        string? conclusion,
        string? recommendations,
        string actingDoctorId,
        DateTimeOffset nowUtc)
    {
        if (Status != MedicalRecordStatus.Finalized)
        {
            throw new InvalidOperationException(
                "Само финализиран преглед подлежи на корекция с версия.");
        }

        if (string.IsNullOrWhiteSpace(conclusion))
        {
            throw new ArgumentException("Заключението е задължително за финализиран преглед.");
        }

        ApplyFields(
            chiefComplaint,
            anamnesis,
            clinicalFindings,
            temperatureC,
            weightKg,
            heartRateBpm,
            respiratoryRateRpm,
            conclusion,
            recommendations,
            actingDoctorId,
            nowUtc);
    }

    public void Publish(string actingDoctorId, DateTimeOffset nowUtc)
    {
        if (Status != MedicalRecordStatus.Finalized)
        {
            throw new InvalidOperationException(
                "Може да се публикува само финализиран преглед.");
        }

        var utc = nowUtc.ToUniversalTime();
        IsPublished = true;
        PublishedAtUtc = utc;
        LastModifiedAtUtc = utc;
        LastModifiedByUserId = actingDoctorId;
    }

    public void Unpublish(string actingDoctorId, DateTimeOffset nowUtc)
    {
        if (!IsPublished)
        {
            return;
        }

        var utc = nowUtc.ToUniversalTime();
        IsPublished = false;
        PublishedAtUtc = null;
        LastModifiedAtUtc = utc;
        LastModifiedByUserId = actingDoctorId;
    }

    private void ApplyFields(
        string chiefComplaint,
        string? anamnesis,
        string? clinicalFindings,
        decimal? temperatureC,
        decimal? weightKg,
        int? heartRateBpm,
        int? respiratoryRateRpm,
        string? conclusion,
        string? recommendations,
        string actingUserId,
        DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(chiefComplaint) || chiefComplaint.Trim().Length > 1000)
        {
            throw new ArgumentException("Причината за прегледа е задължителна (до 1000 символа).");
        }

        if (temperatureC.HasValue && (temperatureC.Value < 30m || temperatureC.Value > 45m))
        {
            throw new ArgumentException("Температурата трябва да е между 30.0 и 45.0 °C.");
        }

        if (weightKg.HasValue && (weightKg.Value <= 0m || weightKg.Value > 1500m))
        {
            throw new ArgumentException("Теглото трябва да е по-голямо от 0 и до 1500 кг.");
        }

        if (heartRateBpm.HasValue && (heartRateBpm.Value <= 0 || heartRateBpm.Value > 600))
        {
            throw new ArgumentException("Пулсът трябва да е между 1 и 600 удара/мин.");
        }

        if (respiratoryRateRpm.HasValue && (respiratoryRateRpm.Value <= 0 || respiratoryRateRpm.Value > 300))
        {
            throw new ArgumentException("Дихателната честота трябва да е между 1 и 300 вдишвания/мин.");
        }

        ChiefComplaint = chiefComplaint.Trim();
        Anamnesis = NormalizeOptional(anamnesis, 4000, "Анамнезата");
        ClinicalFindings = NormalizeOptional(clinicalFindings, 4000, "Клиничните находки");
        TemperatureC = temperatureC;
        WeightKg = weightKg;
        HeartRateBpm = heartRateBpm;
        RespiratoryRateRpm = respiratoryRateRpm;
        Conclusion = NormalizeOptional(conclusion, 4000, "Заключението");
        Recommendations = NormalizeOptional(recommendations, 4000, "Препоръките");
        LastModifiedAtUtc = nowUtc.ToUniversalTime();
        LastModifiedByUserId = actingUserId;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{fieldName} може да е до {maxLength} символа.");
        }

        return trimmed;
    }
}