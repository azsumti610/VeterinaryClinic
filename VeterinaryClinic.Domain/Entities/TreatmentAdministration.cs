using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public class TreatmentAdministration
    {
        public Guid Id { get; private set; }
        public Guid VisitId { get; private set; }
        public Guid AnimalId { get; private set; }
        public Guid? PrescriptionId { get; private set; }
        public string AdministeredByDoctorId { get; private set; } = string.Empty;
        public string MedicationName { get; private set; } = string.Empty;
        public decimal Quantity { get; private set; }
        public string Unit { get; private set; } = string.Empty;
        public string BatchNumber { get; private set; } = string.Empty;
        public DateTimeOffset AdministeredAtUtc { get; private set; }
        public string? Notes { get; private set; }
        public bool IsPublished { get; private set; }
        private TreatmentAdministration()
        {
        }
        public TreatmentAdministration(
            Guid visitId,
            Guid animalId,
            Guid? prescriptionId,
            string administeredByDoctorId,
            string medicationName,
            decimal quantity,
            string unit,
            string batchNumber,
            DateTimeOffset administeredAtUtc,
            string? notes)
        {
            if (visitId == Guid.Empty || animalId == Guid.Empty)
            {
                throw new ArgumentException("Посещението и животното са задължителни.");
            }
            if (string.IsNullOrWhiteSpace(administeredByDoctorId) || administeredByDoctorId.Length > 450)
            {
                throw new ArgumentException("Невалиден идентификатор на лекаря.");
            }
            if (string.IsNullOrWhiteSpace(medicationName) || medicationName.Trim().Length > 200)
            {
                throw new ArgumentException("Препаратът е задължителен (до 200 символа).");
            }
            if (quantity <= 0m || quantity > 100000m)
            {
                throw new ArgumentException("Количеството трябва да е положително число.");
            }
            if (string.IsNullOrWhiteSpace(unit) || unit.Trim().Length > 50)
            {
                throw new ArgumentException("Мерната единица е задължителна (до 50 символа).");
            }
            if (string.IsNullOrWhiteSpace(batchNumber) || batchNumber.Trim().Length > 100)
            {
                throw new ArgumentException("Номерът на партидата е задължителен (до 100 символа).");
            }
            var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (trimmedNotes is not null && trimmedNotes.Length > 2000)
            {
                throw new ArgumentException("Бележките могат да са до 2000 символа.");
            }
            Id = Guid.NewGuid();
            VisitId = visitId;
            AnimalId = animalId;
            PrescriptionId = prescriptionId;
            AdministeredByDoctorId = administeredByDoctorId;
            MedicationName = medicationName.Trim();
            Quantity = quantity;
            Unit = unit.Trim();
            BatchNumber = batchNumber.Trim();
            AdministeredAtUtc = administeredAtUtc.ToUniversalTime();
            Notes = trimmedNotes;
            IsPublished = false;
        }
        public void SetPublished(bool isPublished)
        {
            IsPublished = isPublished;
        }
    }
}
